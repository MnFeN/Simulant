using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    internal abstract partial class P5ExerciseLogic : SimLogicBase
    {
        protected static readonly Vector2 Center = new Vector2(100, 100);
        private static readonly string[] Roles = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };
        private static readonly int[] AllSlots = Enumerable.Range(0, 8).ToArray();
        private static readonly int[] Tanks = { 0, 1 };
        private static readonly int[] Healers = { 2, 3 };
        private static readonly int[] DamageDealers = { 4, 5, 6, 7 };
        private const uint BossNameId = 7131;
        protected const uint BossMaxHp = 5694_3803;
        private int _self;
        private bool _failed;

        [SimOption] public int PlayerSlot { get; set; }

        protected SimActor Boss { get; private set; }
        protected SimActor[] Helpers { get; }
        protected double Origin { get; private set; }
        protected virtual bool Solo => false;
        protected virtual int InitialMainTank => 0;
        protected virtual Vector2 InitialPartyPosition(int slot) => RoleStackPosition(slot);
        private int LocalSlot => Solo ? 0 : _self;
        private IEnumerable<int> Slots => Solo ? new[] { 0 } : AllSlots;

        protected P5ExerciseLogic(PluginHost host, SimPresetBase preset, int helperCount) : base(host, preset)
        {
            Helpers = new SimActor[helperCount];
        }

        protected sealed override void BuildTimeline(SimTimeline timeline)
        {
            var player = _host.EntityProvider.GetMyself();
            if (player == null || !player.IsAlive)
                throw new InvalidOperationException("未找到可进入 P5 练习的本机角色。");

            var role = JobsByRole.FirstOrDefault(group => group.Value.Contains(player.Job)).Key;
            _self = PlayerSlot == 0 ? DefaultSlot(role) : PlayerSlot - 1;
            timeline.At(0, () =>
            {
                if (Solo)
                {
                    Party.Add(EntityManager.Attach(player));
                    PrepareActors();
                }
                else
                    GeneratePartyMembers(_self + 1, PrepareActors);
            }, "准备绝妖星 P5 小队");
        }

        private static int DefaultSlot(JobRole role)
        {
            switch (role)
            {
                case JobRole.Tank:
                    return 0;
                case JobRole.Healer:
                    return 2;
                case JobRole.PhysicalRanged:
                    return 6;
                case JobRole.MagicalRanged:
                    return 7;
                default:
                    return 4;
            }
        }

        private void PrepareActors()
        {
            var ready = WhenAllActorsReady(Helpers.Length + 1, () =>
                Scheduler.ScheduleAfter(2, BeginExercise, "凯夫卡与演出实体就绪"));
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 19511,
                BNpcNameId = BossNameId,
                MaxHealthPoints = BossMaxHp,
                Level = 100,
                Pos = new Vector3(Center, 0),
                Heading = (float)Math.PI
            }, actor =>
            {
                Boss = actor;
                Boss.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                ready();
            });
            SpawnHelpers(Helpers, new Vector3(Center, 0), ready, BossNameId);
        }

        private void BeginExercise()
        {
            var enmity = new[] { 100, 90, 12, 12, 15, 15, 15, 15 };
            enmity[InitialMainTank] = 100;
            enmity[1 - InitialMainTank] = 90;
            EntityManager.SetPartyEnmity(Boss, Solo ? new[] { 100 } : enmity);
            EntityManager.SetCombatTarget(Boss);

            if (!Solo)
            {
                foreach (var slot in AllSlots)
                {
                    Party[slot].Pos = Spot(InitialPartyPosition(slot), 0.22f).Sample(Random);
                    Party[slot].Heading = Heading(Center - Party[slot].Pos);
                }
            }

            var timeline = BuildExercise();
            Origin = Scheduler.ElapsedSeconds;
            Scheduler.PlayAt(timeline, Origin, Origin);
        }

        protected abstract SimTimeline BuildExercise();

        protected void Finish(SimTimeline timeline, double at)
        {
            timeline.At(at, () =>
            {
                if (!_failed)
                    VfxManager.ShowLockOn(Party[LocalSlot].Address, "m0489trg_a0c");
                _host.LogSim($"［绝妖星］{_preset.Name}练习完成。");
            }, "完成练习");
            timeline.At(at + 3, FinishTimeline, "回收绝妖星 P5 模拟实体与场地");
        }

        protected void AddRoleStacks(SimTimeline timeline, double[] hits, int tank, bool invulnerableTank = false)
        {
            timeline.At(Math.Max(0, hits[0] - 4), () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    Move(slot, RoleStackPosition(slot), hits[0] - 0.12, hits[hits.Length - 1] + 0.1, urgent: true);
            }, "按职能集合准备魔击");

            for (var i = 0; i < hits.Length; i++)
            {
                var number = i + 1;
                var healer = Healers[Random.Next(Healers.Length)];
                var damage = DamageDealers[Random.Next(DamageDealers.Length)];
                timeline.At(hits[i] - 0.8, () => BossEffect(ActionId.魔击_起手), "魔击起手");
                timeline.At(hits[i], () =>
                {
                    var first = Party.IndexOf(EntityManager.GetPartyEnmityOrder(Boss).FirstOrDefault());
                    if (first < 0)
                        first = tank;
                    var solo = invulnerableTank && Party[first].JudgementInvulnerable;
                    var tankGroup = solo ? new[] { first } : Tanks;
                    var snapshot = PartySnapshot.Capture(Party);
                    Resolve(new[]
                    {
                        Targeted(snapshot, $"第 {number} 次魔击（坦克）", ActionId.魔击_坦克, 0, first, tankGroup, exact: !solo),
                        Targeted(snapshot, $"第 {number} 次魔击（治疗）", ActionId.魔击_治疗, 1, healer, Healers),
                        Targeted(snapshot, $"第 {number} 次魔击（输出）", ActionId.魔击_输出, 2, damage, DamageDealers)
                    });
                }, "三项职能分摊结算");
            }
        }

        private static Vector2 RoleStackPosition(int slot)
        {
            var angle = slot < 2 ? 0 : slot < 4 ? 2 * Math.PI / 3 : 4 * Math.PI / 3;
            return Center + NorthVector(angle) * 8;
        }

        private void Move(int slot, Vector2 position, double arrive, double hold, float tolerance = 0.24f, bool urgent = false)
        {
            if (!Solo && slot != _self)
                Party[slot].MoveForMechanic(Spot(position, tolerance), Origin + arrive, Origin + hold, urgent);
        }

        private void MoveParty(Vector2 position, double arrive, double hold, float tolerance = 0.24f, bool urgent = false)
        {
            foreach (var slot in Slots)
                Move(slot, position, arrive, hold, tolerance, urgent);
        }

        private static SimPosition Spot(Vector2 center, float radius) => SimPosition.Ellipse(center, radius);
        private static Vector2 NorthVector(double clockwise) => new Vector2((float)Math.Sin(clockwise), -(float)Math.Cos(clockwise));
        private static float Heading(Vector2 direction) => (float)Math.Atan2(direction.X, direction.Y);

        protected SimActor Helper(int index, Vector2 position, float heading = 0)
        {
            var helper = Helpers[index];
            helper.ActorSetPos(new Vector3(position, 0), heading);
            return helper;
        }

        protected void CastBoss(ActionId action, float seconds)
            => Boss.Cast(action, target: Boss, castTime: seconds, executeOnFinish: false, omenHeading: Boss.Heading);

        protected void BossEffect(ActionId action, IEnumerable<SimActor> targets = null)
            => Boss.ExecuteActionEffect(action, Boss, hitTargets: targets, packetTargetCapacity: targets == null ? 1 : 8);

        private void CastAt(int helper, ActionId action, Vector2 position, float heading, float seconds, Vector2? omenPosition = null)
        {
            var actor = Helper(helper, position, heading);
            actor.Cast(action, target: actor, omenPosition: new Vector3(omenPosition ?? position, 0), omenHeading: heading,
                castTime: seconds, executeOnFinish: false);
        }

        private AreaMechanic Ground(string name, ActionId action, int helper, Vector2 position, float heading = 0,
            ActionArea? area = null, MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal, Vector2? casterPosition = null)
        {
            return new AreaMechanic(name, area ?? ActionArea.FromAction(action), position)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = severity,
                Visual = result =>
                {
                    var actor = Helper(helper, casterPosition ?? position, heading);
                    actor.ExecuteActionEffect(action, actor, heading, result.HitActors, 8);
                },
                Failed = result => Report(result.DescribeFailure(name, Array.Empty<int>())
                    .WithAttribution(result.Participants.Select(hit => hit.Slot)), result)
            };
        }

        private AreaMechanic Targeted(PartySnapshot snapshot, string name, ActionId action, int helper, int target,
            int[] expected, bool exact = true, Action<MechanicResult> after = null)
        {
            var position = snapshot.Get(target).Position;
            return new AreaMechanic(name, ActionArea.FromAction(action), position)
            {
                LockedSnapshot = snapshot,
                Check = players => exact ? AreaMechanic.CheckPartyAssignment(players, expected)
                    : expected.All(slot => players.Any(player => player.Slot == slot)) ? null : "必要的分摊成员未在范围内。",
                Visual = result =>
                {
                    var caster = action == ActionId.混沌涡旋_分散 || action == ActionId.遗弃末狱
                        ? Helpers[helper] : Helper(helper, Center, Boss.Heading);
                    caster.ExecuteActionEffect(action, Party[target], hitTargets: result.HitActors, packetTargetCapacity: 8);
                    after?.Invoke(result);
                },
                Failed = result => Report(result.DescribeFailure(name, expected, target), result)
            };
        }

        private void Resolve(IEnumerable<SimMechanic> mechanics)
            => EntityManager.RunMechanic(new MechanicGroup(mechanics) { Name = "绝妖星 P5" });

        private void Report(MechanicError error, MechanicResult result = null)
        {
            _failed = true;
            var message = error.Format(LocalSlot, slot => Roles[Solo ? _self : slot]);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            foreach (var slot in error.Offenders)
            {
                if (Party[slot].IsActive)
                    VfxManager.ShowLockOn(Party[slot].Address, "m0489trg_b0c");
            }
            if (result != null)
                result.FailureReported = true;
        }

        // 国服 7.58 回放中，凯夫卡的 NpcYell 与原生语音成对出现。
        private void PlayBossVoiceLine(ushort npcYell, uint voiceLine)
        {
            LogNpcYell(Boss.Id, (ushort)BossNameId, npcYell);
            Boss.ActorControl(ActorControlCategory.PlayVoiceLine, voiceLine);
        }

        protected override void OnStop() => VfxManager.Remove(this);
    }
}
