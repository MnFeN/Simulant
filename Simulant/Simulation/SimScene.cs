using Simulant.ACT;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Simulation
{
    /// <summary>一轮模拟的场景。通过本轮实体管理器准备小队和访问场地，所有预设读取同一份队员名单。</summary>
    public class SimScene
    {
        /// <summary>提供本机场地、小队和实体服务。</summary>
        protected readonly PluginHost _host;
        /// <summary>持有本轮生成及借用的实体并执行会话清理。</summary>
        internal SimEntityManager EntityManager { get; }

        /// <summary>按职能顺序排列的本轮小队，网络队员全部就绪后一次填入。</summary>
        internal List<SimActor> Party => EntityManager.Party;

        /// <summary>锁定当前小队站位，供同一批判定共用。</summary>
        internal PartySnapshot Snapshot() => PartySnapshot.Capture(Party);

        // 所有演出助手统一使用「木人」的名字，避免空名实体被解析插件忽略。
        private static readonly EntityDef Dummy = new EntityDef(9020, 541, 100)
        {
            Targetable = false,
            EnemyListVisibility = false
        };

        private SimActor[] _dummies = Array.Empty<SimActor>();
        private int _nextDummy;

        internal SimActor MT => Party[0];
        internal SimActor ST => Party[1];

        internal SimScene(PluginHost host, SimEntityManager entities)
        {
            _host = host;
            EntityManager = entities;
        }

        /// <summary>单人练习借用本机角色作为唯一队员。</summary>
        internal void PrepareSoloParty() => Party.Add(EntityManager.Attach(_host.EntityProvider.GetMyself()));

        /// <summary>统一设置全队假玩家的战斗目标，覆盖之前的单人设置。传 null 清空。</summary>
        internal void SetCombatTarget(SimActor target) => EntityManager.SetCombatTarget(target);

        /// <summary>只设置该队伍槽位的假玩家目标，传 null 清空。本机角色自行选择目标。</summary>
        internal void SetCombatTarget(int slot, SimActor target) => EntityManager.SetCombatTarget(slot, target);

        /// <summary>取消首领和所有木人的读条及待执行的自动结算，再播放死亡演出并清除攻击目标。</summary>
        internal void DefeatBoss(SimActor boss, uint deathAnimation = 0, bool resetTimeline = false)
        {
            boss.StopCasting();
            foreach (var dummy in _dummies)
                dummy.StopCasting();

            boss.Entity.SetNetworkVitals(0);
            if (resetTimeline)
                boss.ActorControl(ActorControlCategory.ResetActionTimeline);
            boss.ActorControl(ActorControlCategory.DeathAnimation, deathAnimation);
            boss.ActorControl(ActorControlCategory.SetCharacterMode, 2);
            boss.SetTargetable(false);
            SetCombatTarget(null);
        }

        internal void StartEnemyListLettersAt(char letter) => EntityManager.EnemyList?.StartLettersAt(letter);

        internal EventObject SpawnEObj(EventObjectSpawnSpec spec) => EntityManager.SpawnEObj(spec);
        internal EventObject SpawnEObj(ushort index, uint baseId, Vector3 pos, float heading = 0)
            => EntityManager.SpawnEObj(index, baseId, pos, heading);

        internal void RemoveEObj(EventObject entity) => EntityManager.Delete(entity);

        /// <summary>先播放场地物件的退场状态，按实际显示时间回收。</summary>
        internal void RemoveEObj(EventObject entity, byte exitState, double duration, string name)
        {
            entity.SetEventState(exitState);
            EntityManager.Scheduler.ScheduleAfter(duration, () => RemoveEObj(entity), name);
        }

        internal void PlayEObjAnimation(EventObject entity, ushort sharedTimelineState, ushort bitMask)
        {
            const ActorControlCategory category = ActorControlCategory.EObjAnimation;
            entity.ActorControl(category, sharedTimelineState, bitMask);
            EntityManager.CombatLog?.ActorControl(entity.Id, category, sharedTimelineState, bitMask, 0, 0);
        }

        private readonly Dictionary<MarkerType, uint> _markers = new Dictionary<MarkerType, uint>();

        internal void Mark(MarkerType marker, SimActor target) => SetMarker(marker, target.Id);
        internal void ClearMark(MarkerType marker) => SetMarker(marker, SimCombatLog.NoTarget);

        /// <summary>一批头标在请求后约 0.25 秒开始显示，之后每隔 50 毫秒标一人，八人首尾相隔约 0.35 秒。</summary>
        internal void MarkParty(params (SimActor Target, MarkerType Marker)[] marks)
        {
            if (marks.Length == 0)
                return;

            var scheduler = EntityManager.Scheduler;
            var index = 0;
            scheduler.ScheduleAfter(0.25, MarkNext, "小队头标");

            void MarkNext()
            {
                var (target, marker) = marks[index++];
                Mark(marker, target);
                // 从实际写入时刻起算，避免调度稍晚时把多枚头标一次补齐。
                if (index < marks.Length)
                    scheduler.ScheduleAfter(0.05, MarkNext, "小队头标");
            }
        }

        /// <summary>按给定头标顺序读取客户端的实际队员下标。缺标、重复或标在队外时不采用这组分工。</summary>
        internal int[] ReadPartyMarkers(MarkerType[] markers)
        {
            var targets = GameMarkers.ReadTargetMarkers();
            var slots = new int[markers.Length];
            for (var i = 0; i < markers.Length; i++)
            {
                var id = targets[(int)markers[i]];
                var slot = Party.FindIndex(actor => actor.Id == id);
                if (slot < 0 || Array.IndexOf(slots, slot, 0, i) >= 0)
                    return null;
                slots[i] = slot;
            }
            return slots;
        }

        private void SetMarker(MarkerType marker, uint entityId)
        {
            var source = _host.EntityProvider.GetMyself();
            GameMarkers.Mark(marker, entityId, source?.Id ?? MarkingController.NoTarget);
            if (_markers.TryGetValue(marker, out var previous) && previous != entityId)
                EntityManager.CombatLog?.Mark(false, (int)marker, source, previous, EntityManager.FindLogActor(previous));

            if (entityId == SimCombatLog.NoTarget)
                _markers.Remove(marker);
            else if (previous != entityId)
            {
                _markers[marker] = entityId;
                EntityManager.CombatLog?.Mark(true, (int)marker, source, entityId, EntityManager.FindLogActor(entityId));
            }
        }

        /// <summary>
        /// 按通关顺序记录副本胜利和两次启用投票的命令，不触发游戏内通关演出。
        /// ACT 日志: Director 0x21，子命令依次为 0x40000003、0x40000007、0x40000007。
        /// 客户端不会因此生成聊天日志。
        /// </summary>
        internal void LogDutyComplete()
        {
            EntityManager.LogDirector(DirectorCommand.DutyVictory);
            EntityManager.LogDirector(DirectorCommand.EnableVote);
            EntityManager.LogDirector(DirectorCommand.EnableVote, 1);
        }

        /// <summary>
        /// 按 LogMessage 的 DisplayFlags 显示当前副本的无参数系统提示。
        /// ACT 日志: SystemLogMessage 0x29。
        /// 客户端按提示类型自动生成聊天日志，绝伊甸的时间压缩和魔盒提示均为 ChatLog 00:0839。
        /// </summary>
        internal void SystemLogMessage(uint messageId)
        {
            var directorId = EntityManager.DirectorId;
            PacketDispatcher.HandleSystemLogMessagePacket(directorId, messageId);
            EntityManager.CombatLog?.SystemLogMessage(directorId, messageId);
        }

        /// <summary>提交当前模拟的场地动画。保存掩码未指定时取播放掩码右移一位，最小为 1。</summary>
        internal void PlayMapEffect(uint slot, ushort playTimelineMask, ushort? saveTimelineMask = null)
        {
            var directorId = EntityManager.DirectorId;
            var saveMask = saveTimelineMask ?? (ushort)Math.Max(1, playTimelineMask >> 1);
            _host.EnvironmentService.PlayMapEffect(directorId, slot, playTimelineMask, saveMask);

            EntityManager.CombatLog?.MapEffect(directorId, slot, saveMask, playTimelineMask);
        }

        /// <summary>开场生成敌人，网络角色就绪后返回。</summary>
        internal SimActor SpawnEnemy(EntityDef definition, Vector2 position, float heading, bool? targetable = null)
            => EntityManager.PrepareNpc(definition.At(position, heading, targetable: targetable));

        internal void SpawnHelpers(int count)
            => _dummies = EntityManager.PrepareNpcs(Enumerable.Range(0, count).Select(_ => Dummy.At(Vector3.Zero)).ToArray());

        /// <summary>为当前动作按顺序轮换木人，后续节点执行时重新取用。</summary>
        internal SimActor NextDummy(Vector2 position, float heading = 0)
            => NextDummy(new Vector3(position, 0), heading);

        /// <summary>按给定高度和朝向放置本次演出的木人。</summary>
        internal SimActor NextDummy(Vector3 position, float heading = 0)
        {
            var actor = _dummies[_nextDummy];
            _nextDummy = (_nextDummy + 1) % _dummies.Length;
            actor.ActorSetPos(position, heading);
            return actor;
        }

        /// <summary>调度一次判定。同刻按入队顺序逐项结算并施加效果。</summary>
        internal void Run(SimCheck check) => EntityManager.RunCheck(check);

        /// <summary>沿用本次选人或引导时的站位完成这一次判定。</summary>
        internal void Run(PartySnapshot snapshot, SimCheck check)
        {
            check.LockedSnapshot = snapshot;
            Run(check);
        }

        private static readonly AutoRole[] DefaultPartyRoles =
        {
            AutoRole.Asc(JobRole.Tank),
            AutoRole.Desc(JobRole.Tank),
            AutoRole.Asc(JobRole.Healer),
            AutoRole.Desc(JobRole.Healer),
            AutoRole.Asc(JobRole.Melee),
            AutoRole.Desc(JobRole.Melee),
            AutoRole.Asc(JobRole.PhysicalRanged),
            AutoRole.Asc(JobRole.MagicalRanged),
        };

        /// <summary>按职能顺序准备网络玩家，全部就绪后一次登记小队。自己只借用。</summary>
        internal void GeneratePartyMembers(int myPartyIdx, byte level, IReadOnlyList<AutoRole> partyRoles = null)
        {
            if (Party.Count != 0)
                throw new InvalidOperationException("本次模拟已准备小队，不能重复追加队员；请停止并完成清理后重新开始。");

            partyRoles = partyRoles ?? DefaultPartyRoles;
            if (myPartyIdx < 1 || myPartyIdx > partyRoles.Count)
                throw new ArgumentOutOfRangeException(nameof(myPartyIdx), $"小队职能序号必须在小队范围内（1-{partyRoles.Count}）。");

            var myself = _host.EntityProvider.GetMyself();

            if (myself == null || !myself.IsAlive)
                throw new InvalidOperationException("未找到有效的自身玩家，无法准备模拟小队。");

            var myJob = myself.Job;
            var usedJobs = new HashSet<Job>
            {
                myJob
            };

            var partyJobs = new Job[partyRoles.Count];
            for (var slot = 0; slot < partyJobs.Length; slot++)
            {
                var job = slot == myPartyIdx - 1 ? myJob : partyRoles[slot].ChooseJob(usedJobs, slot + 1);
                partyJobs[slot] = job;
                usedJobs.Add(job);
            }

            var partyNames = partyJobs.Select((job, slot) => SimPartyNames.Get(slot + 1, job, partyJobs.Length)).ToArray();
            var position = myself.Pos3D;
            var heading = myself.Heading;
            var self = myPartyIdx - 1;
            var player = EntityManager.Attach(myself);
            EntityManager.SetTemporaryName(player, partyNames[self]);

            if (partyJobs.Length == 1)
            {
                Party.Add(player);
                return;
            }

            var specs = new NetworkPlayerSpawnSpec[partyJobs.Length];
            for (var i = 0; i < partyJobs.Length; i++)
                if (i != self)
                    specs[i] = new NetworkPlayerSpawnSpec
                    {
                        Job = partyJobs[i],
                        Level = level,
                        Name = partyNames[i],
                        AppearanceSource = myself,
                        Pos = position,
                        Heading = heading,
                    };

            var members = EntityManager.PrepareNetworkParty(specs, SyncPartyIds);
            members[self] = player;
            Party.AddRange(members);
            EntityManager.ShowParty(_host.PartyService);

            void SyncPartyIds(uint[] ids)
            {
                ids[self] = myself.Id;
                TriggernometryInterop.WritePartyVariables(ids, partyNames, partyJobs, myPartyIdx);
            }
        }
    }

    /// <summary>分配模拟队员职业时使用的职能。</summary>
    public enum JobRole
    {
        None,
        Tank,
        Healer,
        Melee,
        PhysicalRanged,
        MagicalRanged
    }

    /// <summary>一个队伍位置的职业选择规则，可指定固定职业或按职能顺序选择。</summary>
    public struct AutoRole
    {
        private static readonly Dictionary<JobRole, Job[]> JobsByRole = new Dictionary<JobRole, Job[]>()
        {
            [JobRole.None] = Array.Empty<Job>(),
            [JobRole.Tank] = new[]
            {
                Job.PLD,
                Job.WAR,
                Job.DRK,
                Job.GNB
            },
            [JobRole.Healer] = new[]
            {
                Job.WHM,
                Job.AST,
                Job.SGE,
                Job.SCH
            },
            [JobRole.Melee] = new[]
            {
                Job.MNK,
                Job.DRG,
                Job.NIN,
                Job.SAM,
                Job.RPR,
                Job.VPR
            },
            [JobRole.PhysicalRanged] = new[]
            {
                Job.BRD,
                Job.MCH,
                Job.DNC
            },
            [JobRole.MagicalRanged] = new[]
            {
                Job.BLM,
                Job.SMN,
                Job.RDM,
                Job.PCT
            },
        };

        private JobRole _role;
        private Job? _fixedJob;
        private bool _ascending;

        public static AutoRole Asc(JobRole role)
            => new AutoRole
            {
                _role = role,
                _ascending = true
            };

        public static AutoRole Desc(JobRole role)
            => new AutoRole
            {
                _role = role
            };

        public static AutoRole Fixed(Job job)
            => new AutoRole
            {
                _fixedJob = job
            };

        internal Job ChooseJob(HashSet<Job> usedJobs, int partyIndex)
        {
            if (_fixedJob.HasValue)
                return _fixedJob.Value;

            var jobs = JobsByRole[_role];
            if (jobs.Length == 0)
                throw new InvalidOperationException($"无法为队员 # {partyIndex} 的职能 {_role} 分配合适的职业。");

            var available = jobs.Where(job => !usedJobs.Contains(job));
            return _ascending
                ? available.DefaultIfEmpty(jobs[0]).First()
                : available.DefaultIfEmpty(jobs[jobs.Length - 1]).Last();
        }
    }
}
