using Simulant.ACT;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Simulation
{
    public abstract class SimLogicBase
    {
        protected readonly PluginHost _host;
        protected readonly SimPresetBase _preset;
        internal Action<byte, float> StageWeatherWrite { get; set; }
        /// <summary>起跑场景就绪后等待编排层倒计时，阶段交界沿用各自的时刻。</summary>
        internal Action<Action> StageOpeningCountdown { get; set; }

        internal SimEntityManager EntityManager { get; set; }
        internal SimScheduler Scheduler { get; set; }
        /// <summary>持有本场模拟的结果和全局表现资源。</summary>
        internal SimSession Session { get; set; }
        /// <summary>由挑战编排开启，独立练习沿用各自的开始和结束方式。</summary>
        internal bool IsStage { get; set; }
        /// <summary>将阶段信号交给当前挑战编排。</summary>
        internal Func<SimStageSignal, bool> StageSignal { get; set; }
        /// <summary>停止后还要重试的逻辑层资源清理。</summary>
        internal virtual bool HasPendingCleanup => false;
        internal virtual void OnTerminalFailure() { }
        /// <summary>正常结束时间轴，并由会话统一回收实体和复原场地。</summary>
        internal Action FinishTimeline { get; set; }

        /// <summary>本场模拟的机制随机源。在加载选项、构建时间轴和执行节点时可用。</summary>
        protected internal Random Random { get; internal set; }

        // 如果修改构造函数传参，需要同步修改 SimSession 构造函数中的 CreateInstance 调用参数
        public SimLogicBase(PluginHost host, SimPresetBase preset)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _preset = preset ?? throw new ArgumentNullException(nameof(preset));
        }

        /// <summary>写入本段天气，由当前尝试负责停止时复原。</summary>
        protected void SetPhaseWeather(byte weatherId, float transitionSeconds = 1)
        {
            if (StageWeatherWrite != null)
                StageWeatherWrite(weatherId, transitionSeconds);
            else
                Session.SetPhaseWeather(Scheduler, weatherId, transitionSeconds);
        }

        /// <summary>提交当前模拟的场地动画。保存掩码未指定时取播放掩码右移一位，最小为 1。</summary>
        protected void PlayMapEffect(uint slot, ushort playTimelineMask, ushort? saveTimelineMask = null)
        {
            if (IsStage && !Session.IsCurrentAttempt(Scheduler))
                return;

            var directorId = _host.ZoneService.ContentDirectorId;
            var saveMask = saveTimelineMask ?? (ushort)Math.Max(1, playTimelineMask >> 1);
            _host.EnvironmentService.PlayMapEffect(directorId, slot, playTimelineMask, saveMask);

            EntityManager.CombatLog?.MapEffect(directorId, slot, saveMask, playTimelineMask);
        }

        /// <summary>为模拟中已有的 NPC 喊话事件生成 10A 行，使用 BNpcName 和 NpcYell 的编号。</summary>
        protected void LogNpcYell(uint actor, ushort npcName, ushort npcYell)
            => EntityManager.CombatLog?.NpcYell(actor, npcName, npcYell);

        /// <summary>为模拟中已有的 BattleTalk2 演出生成 10B 行，保留原包文本编号、时长和参数。</summary>
        protected void LogBattleTalk(uint actor, ushort npcName, ushort text, uint milliseconds,
            uint a1 = 0, uint a2 = 0, uint a3 = 0, uint a4 = 0)
            => EntityManager.CombatLog?.BattleTalk(actor, _host.ZoneService.ContentDirectorId, npcName, text, milliseconds, a1, a2, a3, a4);

        internal void Prepare()
        {
            _host.LogSim($"正在开始模拟：{_preset.Name}（{_preset.Phase.Name}）");
            LoadOptions();
        }

        /// <summary>启动前加载本次逻辑的选项。</summary>
        protected virtual void LoadOptions() => LoadOptionsFrom(_preset.Options);

        internal void Start()
        {
            if (!IsStage)
                EntityManager.Attach(_host.EntityProvider.GetMyself());
            var timeline = new SimTimeline();
            BuildTimeline(timeline);
            // 准备入口从当前时刻开始；网络实体的后续机制由就绪回调排入。
            Scheduler.ScheduleAfter(0, () => Play(timeline), "开始时间轴");
            _host.LogSim("模拟已开始。");
        }

        internal void Stop()
        {
            try
            {
                _host.LogSim($"正在停止模拟：{_preset.Name}（{_preset.Phase.Name}）");
                OnStop();
            }
            catch (Exception ex)
            {
                _host.LogError($"模拟停止失败：{ex}");
            }
            finally
            {
                _preparingParty = false;
                EntityManager.Clear();
                _host.LogSim("模拟已停止。");
            }
        }

        /// <summary>在调度线程上定义准备节点；网络实体就绪后再排入机制时间轴。时间单位为秒，节点应为短同步动作。</summary>
        protected abstract void BuildTimeline(SimTimeline timeline);
        protected virtual void OnStop()
        {
        }

        /// <summary>执行阶段脚本的退场钩子，保留会话和共享小队。</summary>
        internal void ExitStage() => OnStop();

        /// <summary>返回编排层是否接受该信号。</summary>
        protected bool Signal(SimStageSignal signal) => StageSignal?.Invoke(signal) ?? true;

        /// <summary>以本会话的名义使用全局黑屏。</summary>
        protected void FadeScreen(bool toBlack, uint frames)
            => _host.EnvironmentService.FadeScreen(toBlack, frames, Session);

        /// <summary>子轴以当前节点的计划时间为原点，因此父节点迟到不会逐层积累漂移。</summary>
        protected void Play(SimTimeline timeline, double delaySeconds = 0)
            => Scheduler.Play(timeline, delaySeconds);

        /// <summary>把一次机制接入子时间轴；开始、判定和清理由当前会话管理。</summary>
        protected SimTimeline Mechanic(SimMechanic mechanic)
        {
            if (mechanic == null)
                throw new ArgumentNullException(nameof(mechanic));

            return new SimTimeline().At(0, () => EntityManager.RunMechanic(mechanic), mechanic.Name);
        }

        internal void LoadOptionsFrom(IEnumerable<SimOptionBase> options)
        {
            // 传入的所有 UI 选项构建为字典，过滤掉非 SimOption<T> 子类（没有 PropertyName）
            var dict = (options ?? Enumerable.Empty<SimOptionBase>())
                .Where(o => !string.IsNullOrEmpty(o.PropertyName))
                .ToDictionary(o => o.PropertyName);

            // 当前 SimLogicBase 子类中所有标记 SimOptionAttribute 的属性
            var simOptionProps = GetType()
                .GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(p => p.GetCustomAttribute<SimOptionAttribute>() != null);

            foreach (var prop in simOptionProps)
            {
                if (!dict.TryGetValue(prop.Name, out var option))
                {
                    if (prop.GetCustomAttribute<SimOptionAttribute>().Optional)
                        continue;
                    throw new InvalidOperationException($"配置选项 {GetType().Name} 的标记属性 {prop.Name} 在界面中未找到对应选项。");
                }

                option.ApplyTo(this, Random);

                var optionValue = prop.GetValue(this);
                _host.LogSim(FormattableString.Invariant($"应用当前模拟选项：{prop.Name} = {optionValue}"));
            }
        }

        #region Party / Roles
        protected List<SimActor> Party => EntityManager.Party;
        protected virtual SimActor MT => EntityManager.GetPartyMember(1);
        protected virtual SimActor ST => EntityManager.GetPartyMember(2);
        protected virtual SimActor H1 => EntityManager.GetPartyMember(3);
        protected virtual SimActor H2 => EntityManager.GetPartyMember(4);
        protected virtual SimActor D1 => EntityManager.GetPartyMember(5);
        protected virtual SimActor D2 => EntityManager.GetPartyMember(6);
        protected virtual SimActor D3 => EntityManager.GetPartyMember(7);
        protected virtual SimActor D4 => EntityManager.GetPartyMember(8);

        protected enum JobRole
        {
            None,
            Tank,
            Healer,
            Melee,
            PhysicalRanged,
            MagicalRanged
        }

        protected Dictionary<JobRole, List<Job>> JobsByRole = new Dictionary<JobRole, List<Job>>()
        {
            [JobRole.None] = new List<Job>(),
            [JobRole.Tank] = new List<Job>
            {
                Job.PLD,
                Job.WAR,
                Job.DRK,
                Job.GNB
            },
            [JobRole.Healer] = new List<Job>
            {
                Job.WHM,
                Job.AST,
                Job.SGE,
                Job.SCH
            },
            [JobRole.Melee] = new List<Job>
            {
                Job.MNK,
                Job.DRG,
                Job.NIN,
                Job.SAM,
                Job.RPR,
                Job.VPR
            },
            [JobRole.PhysicalRanged] = new List<Job>
            {
                Job.BRD,
                Job.MCH,
                Job.DNC
            },
            [JobRole.MagicalRanged] = new List<Job>
            {
                Job.BLM,
                Job.SMN,
                Job.RDM,
                Job.PCT
            },
        };

        protected struct AutoRole
        {
            internal JobRole Role;
            internal Job Job;
            /// <summary>
            /// 自动分配职能时，从对应职能的职业列表中选择职业的顺序。
            /// </summary>
            internal bool IsAscending;
            internal bool IsFixedJob;

            public static AutoRole Asc(JobRole role)
                => new AutoRole
                {
                    Role = role,
                    IsAscending = true,
                    IsFixedJob = false
                };

            public static AutoRole Desc(JobRole role)
                => new AutoRole
                {
                    Role = role,
                    IsAscending = false,
                    IsFixedJob = false
                };

            public static AutoRole Fixed(Job job)
                => new AutoRole
                {
                    Role = JobRole.None,
                    Job = job,
                    IsFixedJob = true
                };
        }

        /// <summary>
        /// 默认为 MT ST H1 H2 D1 D2 D3 D4 的常规小队配置，子类可重写以实现不同的队伍构成和职业分配顺序。
        /// </summary>
        protected virtual List<AutoRole> PartyRoles() => new List<AutoRole>()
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

        private bool _preparingParty;

        /// <summary>按职能顺序准备网络玩家，全部就绪后在调度线程继续；自己只借用，不重复生成。</summary>
        protected void GeneratePartyMembers(int myPartyIdx, Action onReady)
        {
            SimTimeline.ValidateAction(onReady, nameof(onReady));

            if (IsStage)
            {
                var player = _host.EntityProvider.GetMyself();
                if (myPartyIdx < 1 || myPartyIdx > 8 || Party.Count != 8 || Party.Any(actor => !actor.IsActive) ||
                    player == null || !player.IsAlive || Party[myPartyIdx - 1].Entity.Identity != player.Identity)
                    throw new InvalidOperationException("阶段借用小队失败：队员未就绪，或自身玩家的职能槽位不一致。");

                onReady();
                return;
            }

            if (_preparingParty || Party.Count != 0)
                throw new InvalidOperationException("本次模拟已准备小队，不能重复追加队员；请停止并完成清理后重新开始。");

            var partyRoles = PartyRoles();

            var isOutOfRange = myPartyIdx < 1 || myPartyIdx > partyRoles.Count;

            if (isOutOfRange)
                throw new ArgumentOutOfRangeException(nameof(myPartyIdx), $"小队职能序号必须在小队范围内（1-{partyRoles.Count}）。");

            var myself = _host.EntityProvider.GetMyself();

            if (myself == null || !myself.IsAlive)
                throw new InvalidOperationException("未找到有效的自身玩家，无法准备模拟小队。");

            var myJob = myself.Job;
            var usedJobs = new HashSet<Job>
            {
                myJob
            };

            List<Job?> jobs = new List<Job?>();

            for (int partyIdx = 1; partyIdx <= partyRoles.Count; partyIdx++)
            {
                if (partyIdx == myPartyIdx)
                {
                    jobs.Add(null);
                    continue;
                }

                var autoRole = partyRoles[partyIdx - 1];

                if (autoRole.IsFixedJob)
                {
                    jobs.Add(autoRole.Job);
                    usedJobs.Add(autoRole.Job);
                    continue;
                }

                var role = autoRole.Role;
                var jobList = JobsByRole[role].Cast<Job?>().ToList();

                Job? job = null;

                if (autoRole.IsAscending)
                    job = jobList.FirstOrDefault(j => j.HasValue && !usedJobs.Contains(j.Value))
                        ?? jobList.FirstOrDefault();
                else
                    job = jobList.LastOrDefault(j => j.HasValue && !usedJobs.Contains(j.Value))
                        ?? jobList.LastOrDefault();

                _ = job ?? throw new InvalidOperationException($"无法为队员 # {partyIdx} 的职能 {role} 分配合适的职业。");

                jobs.Add(job);
                usedJobs.Add(job.Value);
            }

            var partyJobs = jobs.Select(job => job ?? myJob).ToArray();
            var partyNames = partyJobs.Select((job, slot) => SimPartyNames.Get(slot + 1, job)).ToArray();
            var position = myself.Pos3D;
            var heading = myself.Heading;
            var members = new SimActor[jobs.Count];
            members[myPartyIdx - 1] = EntityManager.Attach(myself);
            EntityManager.SetTemporaryName(members[myPartyIdx - 1], partyNames[myPartyIdx - 1]);
            _preparingParty = true;

            void CompleteParty()
            {
                Party.AddRange(members);

                if (members.Length > 1)
                    EntityManager.ShowParty(_host.PartyService);

                _preparingParty = false;
                onReady();
            }

            if (members.Length == 1)
            {
                CompleteParty();
                return;
            }

            var actorReady = WhenAllActorsReady(members.Length - 1, CompleteParty);
            var specs = new NetworkPlayerSpawnSpec[jobs.Count];
            for (var i = 0; i < jobs.Count; i++)
                if (jobs[i].HasValue)
                    specs[i] = new NetworkPlayerSpawnSpec
                    {
                        Job = partyJobs[i],
                        Name = partyNames[i],
                        AppearanceSource = myself,
                        Pos = position,
                        Heading = heading,
                    };

            EntityManager.SpawnNetworkParty(specs, ids =>
            {
                ids[myPartyIdx - 1] = myself.Id;
                TriggernometryPartyVariables.Write(ids, partyNames, partyJobs, myPartyIdx, _host.LogWarning);
            }, (slot, player) =>
            {
                members[slot] = player;
                actorReady();
            });
        }

        #endregion Party / Roles
        /// <summary>每个实体完成准备后调用一次返回的回调，最后一个就绪时执行后续步骤。</summary>
        protected static Action WhenAllActorsReady(int remaining, Action onAllReady)
            => () =>
            {
                if (--remaining == 0)
                    onAllReady();
            };

        protected void Dummy(Vector3 pos, float heading, Action<SimActor> onReady)
            => Dummy(pos, heading, onReady, 0);

        protected void Dummy(Vector3 pos, float heading, Action<SimActor> onReady, uint nameId)
        {
            // 不可见模型仍承载技能特效；就绪时只关闭选中能力，不关闭游戏绘制。
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 9020,
                BNpcNameId = nameId,
                Level = 100,
                Pos = pos,
                Heading = heading,
                Targetable = false,
                EnemyListVisibility = false,
            }, onReady);
        }

        protected void SpawnHelpers(SimActor[] helpers, Vector3 position, Action onHelperReady, uint nameId = 0)
        {
            for (var i = 0; i < helpers.Length; i++)
            {
                var index = i;
                Dummy(position, 0, actor =>
                {
                    helpers[index] = actor;
                    onHelperReady();
                }, nameId);
            }
        }

        protected void DummyCast<TActionEnum>(Vector3 pos, float heading, TActionEnum abilityId, float despawnSeconds,
            float omenDelay = 0, Action onCast = null)
            where TActionEnum : struct, Enum
            => DummyCast(pos, heading, Convert.ToUInt32(abilityId), despawnSeconds, omenDelay, onCast);

        protected void DummyCast(Vector3 pos, float heading, uint abilityId, float despawnSeconds,
            float omenDelay = 0, Action onCast = null)
        {
            ValidateLifetime(despawnSeconds);

            if (onCast != null)
                SimTimeline.ValidateAction(onCast, nameof(onCast));

            Dummy(pos, heading, dummy =>
            {
                dummy.Cast(abilityId, omenDelay);
                Scheduler.ScheduleAfter(despawnSeconds, () => EntityManager.Delete(dummy), "回收读条假人");
                onCast?.Invoke();
            });
        }

        protected void DummyExecute<TActionEnum>(Vector3 pos, float heading, TActionEnum abilityId,
            float despawnSeconds, Action onExecuted = null)
            where TActionEnum : struct, Enum
            => DummyExecute(pos, heading, Convert.ToUInt32(abilityId), despawnSeconds, onExecuted);

        protected void DummyExecute(Vector3 pos, float heading, uint abilityId, float despawnSeconds, Action onExecuted = null)
        {
            ValidateLifetime(despawnSeconds);

            if (onExecuted != null)
                SimTimeline.ValidateAction(onExecuted, nameof(onExecuted));

            Dummy(pos, heading, dummy =>
            {
                dummy.Execute(abilityId);
                Scheduler.ScheduleAfter(despawnSeconds, () => EntityManager.Delete(dummy), "回收技能假人");
                onExecuted?.Invoke();
            });
        }

        private static void ValidateLifetime(float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(seconds));
        }

    }

    [AttributeUsage(AttributeTargets.Property)]
    public sealed class SimOptionAttribute : Attribute
    {
        public bool Optional { get; set; }
    }
}
