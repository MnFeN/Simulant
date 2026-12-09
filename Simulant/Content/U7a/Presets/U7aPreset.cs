using Simulant.Content.U7a.Abilities;
using Simulant.Content.U7a.Entities;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;

namespace Simulant.Content.U7a.Presets
{
    /// <summary>绝伊甸练习共用的小队、场景和判定演出；机制各自定义选项、解法与时间轴。</summary>
    internal abstract class U7aPreset : SimPresetBase
    {
        public sealed override int TerritoryId => 1238;
        public sealed override int Level => 100;
        public override WaymarkLayout Waymarks => Scene.Waymarks;

        protected const StatusId MagicVulnerability = StatusId.魔法受伤加重;
        protected const StatusId DamageDown = StatusId.伤害降低;
        protected const ushort SpiritTakerKnockbackRow = 173;
        protected static Vector2 Center => Scene.Center;
        protected static readonly string[] Roles = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };
        internal readonly SimActor[] Helpers;
        internal override SimScene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        internal Scene Eden => (Scene)CurrentScene;
        protected SimActor Boss { get; private set; }
        protected SimActor Shiva => Eden.Shiva;
        protected SimActor Wyrm => Eden.Wyrm;
        protected 未来的碎片 Crystal => Eden.Crystal;
        internal double Origin;
        internal double Now => Scheduler.ElapsedSeconds - Origin;
        internal int Self => Solo ? 0 : (int)PlayerSlot - 1;
        internal virtual bool Solo => false;
        protected virtual bool IsP4 => false;
        protected uint HelperNameId { get; }
        protected virtual double OpeningAdvance => 0;
        protected virtual double OpeningLeadIn => 0;
        private readonly HashSet<int> _marked = new HashSet<int>();
        private readonly HashSet<MarkerType> _partyMarks = new HashSet<MarkerType>();
        private int _partyMarksWorld;
        private bool _failedSelf;
        private bool _complete;

        [SimOption(Optional = true)]
        public ExerciseRole PlayerSlot { get; set; } = ExerciseRole.MT;

        protected U7aPreset(int helperCount = 11, uint helperNameId = 0)
        {
            HelperNameId = helperNameId;
            Helpers = new SimActor[helperCount];
        }

        protected sealed override void BuildTimeline(SimTimeline timeline)
        {
            _marked.Clear();
            _failedSelf = false;
            _complete = false;
            PrepareExercise();
            timeline.At(0, () =>
            {
                if (Solo)
                {
                    CurrentScene.PrepareSoloParty();
                    PrepareScene();
                }
                else
                    Eden.GeneratePartyMembers((int)PlayerSlot, PrepareScene);
            }, "准备模拟小队和场景");
        }

        protected virtual void PrepareExercise()
        {
        }

        protected abstract SimTimeline BuildExercise();
        protected virtual SimPosition InitialPartyPosition(int slot) => Spot(Center, 5);
        protected virtual void PrepareAdditionalActors(Action ready) => ready();
        protected virtual void SchedulePrelude()
        {
        }

        private void PrepareScene()
        {
            for (var slot = 0; !Solo && slot < Eden.Party.Count; slot++)
            {
                Eden.Party[slot].Pos = InitialPartyPosition(slot).Sample(Random);
                Eden.Party[slot].Heading = (float)Math.PI;
            }

            var actorReady = SimScene.WhenAllActorsReady(Helpers.Length + 1, () =>
                PrepareAdditionalActors(() => Scheduler.ScheduleAfter(2, BeginExercise, "场景就绪后开始机制")));
            PrepareBosses(actor =>
            {
                Boss = actor;
                actorReady();
            });
            Eden.SpawnHelpers(Helpers, new Vector3(Center, 0), actorReady, HelperNameId);
        }

        /// <summary>准备本段开场的首领。所需实体全部就绪后，将主首领交给 ready。</summary>
        protected abstract void PrepareBosses(Action<SimActor> ready);

        private void BeginExercise()
        {
            var start = Scheduler.ElapsedSeconds;
            Origin = start + OpeningLeadIn - OpeningAdvance;
            Eden.EntityManager.SetCombatTarget(IsP4 ? Shiva : Boss);
            if (IsP4)
                Map(0x2E, 2);
            if (!Solo)
                CheckArena();
            SchedulePrelude();
            Scheduler.PlayAt(BuildExercise(), Origin, notBefore: start);
        }

        internal static Vector2 Direction(double angle) => new Vector2((float)Math.Sin(angle), (float)Math.Cos(angle));
        internal static float Heading(Vector2 direction) => (float)Math.Atan2(direction.X, direction.Y);
        protected static SimPosition Spot(Vector2 position, float radius = 0.8f) => SimPosition.Ellipse(position, radius);

        internal void Move(int slot, SimPosition position, double arrive, double hold, bool urgent = false, bool gapClose = false)
        {
            if (slot != Self)
                Eden.Party[slot].MoveForMechanic(position, Origin + arrive, Origin + hold, urgent, gapClose: gapClose);
        }

        internal void MoveAll(Func<int, SimPosition> destination, double arrive, double hold, bool urgent = false, bool gapClose = false)
        {
            for (var slot = 0; slot < 8; slot++)
                Move(slot, destination(slot), arrive, hold, urgent, gapClose);
        }

        protected void Status(int slot, StatusId status, float seconds, ushort param = 0)
            => Eden.Party[slot].SetStatus(status, seconds, param, Boss);

        protected void ClearStatus(int slot, StatusId status) => Eden.Party[slot].RemoveStatus(status);

        protected void Icon(int slot, uint icon) => Eden.Party[slot].ActorControl(ActorControlCategory.TargetIcon, icon, Eden.Party[slot].Id);

        protected void ApplyDelayedDarkWater(int slot, float duration, float markerDuration)
        {
            Status(slot, StatusId.延迟咏唱黑暗狂水, duration);
            // 无名状态的循环特效在最终分摊头标出现前显示延迟水。
            Status(slot, StatusId.黑暗狂水_头标, markerDuration);
        }

        protected void ShowDarkWaterStackMarker(int slot)
        {
            ClearStatus(slot, StatusId.黑暗狂水_头标);
            Icon(slot, 184);
        }

        protected void MarkPartyMember(int slot, MarkerType markType)
        {
            // 写入前登记标记，调用失败后仍可在停止时清除。
            if (_partyMarks.Count == 0)
                _partyMarksWorld = _host.WorldGeneration;
            _partyMarks.Add(markType);
            Eden.EntityManager.Mark(markType, Eden.Party[slot].Id);
        }

        protected void ClearPartyMarks()
        {
            if (_partyMarksWorld != _host.WorldGeneration)
            {
                _partyMarks.Clear();
                return;
            }

            var failures = new List<Exception>();
            foreach (var markType in _partyMarks.ToArray())
                try
                {
                    Eden.EntityManager.Mark(markType, SimCombatLog.NoTarget);
                    _partyMarks.Remove(markType);
                }
                catch (Exception ex)
                {
                    failures.Add(ex);
                }
            if (failures.Count != 0)
                throw new AggregateException("清除小队头标失败。", failures);
        }

        internal SimActor Helper(int index, Vector2 position, float heading = 0)
        {
            var actor = Helpers[index];
            // 辅助施法者只承载瞬时特效；原生瞬移同步位置和显示朝向，不能等插值移动后再播放。
            actor.ActorSetPos(new Vector3(position, 0), heading);
            return actor;
        }

        protected void PointEffect(int helper, ActionId action, Vector2 position, float heading = 0,
            IEnumerable<SimActor> hitTargets = null)
        {
            var actor = Helper(helper, position, heading);
            actor.ExecuteActionEffect(action, actor, heading, hitTargets);
        }

        protected void TargetEffect(int helper, ActionId action, int target, IEnumerable<SimActor> hitTargets = null)
            => Helper(helper, Eden.Party[target].Pos).ExecuteActionEffect(action, Eden.Party[target], hitTargets: hitTargets);

        internal void GroundEffect(int helper, ActionId action, Vector2 position, IEnumerable<SimActor> hit = null, float duration = 2.1f)
            => Helper(helper, position).ExecuteActionEffectAt(action, new Vector3(position, -0.0153f), 0, duration, hit, 8);

        internal void Run(SimMechanic mechanic) => Eden.EntityManager.RunMechanic(mechanic);

        internal void Run(IEnumerable<SimMechanic> mechanics)
        {
            var group = mechanics as IReadOnlyList<SimMechanic> ?? mechanics.ToArray();
            if (group.Count != 0)
                Run(group.Count == 1 ? group[0] : new MechanicGroup(group));
        }

        protected AreaMechanic Avoid(string name, ActionId action, Vector2 center, int? helper = null, ActionArea? area = null, float heading = 0,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
            => new AreaMechanic(name, area ?? ActionArea.FromAction(action), center)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = severity,
                Visual = result =>
                {
                    if (helper.HasValue)
                        PointEffect(helper.Value, action, center, heading, result.HitActors);
                    else
                        Eden.Dummy(new Vector3(center, 0), heading,
                            actor => actor.ExecuteActionEffectAt(action, new Vector3(center, 0), heading, hitTargets: result.HitActors));
                },
                Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(p => p.Slot))
                    .WithAttribution(result.Participants.Select(p => p.Slot)), result)
            };

        protected AreaMechanic DarkWaterStack(string name, int target, IEnumerable<int> expected)
            => WithStackEffects(黑暗狂水.CreateStack(Eden.EntityManager, name, target, expected),
                ActionId.黑暗狂水_分摊, target, expected);

        protected AreaMechanic Stack(string name, int target, int minimum, IEnumerable<int> expected, ActionId action)
            => WithStackEffects(new AreaMechanic(name, ActionArea.FromAction(action), centerSlot: target)
            {
                MinPlayers = minimum
            }, action, target, expected);

        private AreaMechanic WithStackEffects(AreaMechanic stack, ActionId action, int target, IEnumerable<int> expected)
        {
            stack.FailureSeverity = MechanicFailureSeverity.Warning;
            stack.Visual = result =>
            {
                TargetEffect(target, action, target, result.HitActors);
                if (action == ActionId.黑暗狂水_分摊 || action == ActionId.黑暗神圣)
                    死亡刻印.ApplyIfUnderfilled(result, stack.RequiredPlayers ?? stack.MinPlayers.Value, Boss);
            };
            stack.Failed = result => Report(result.DescribeFailure(stack.Name, expected, target)
                .WithAttribution(Responsible(result, expected, target), target == Self ? "可能是自身站歪了" : null), result);
            return ProtectCrystal(stack, target);
        }

        protected AreaMechanic Spread(string name, int target, ActionId action = ActionId.暗炎喷发_结算, bool protectCrystal = true, ActionArea? area = null)
        {
            var mechanic = new AreaMechanic(name, area ?? ActionArea.FromAction(action), centerSlot: target)
            {
                MaxPlayers = 1,
                Visual = result => TargetEffect(target, action, target, result.HitActors),
                Failed = result => Report(result.DescribeFailure(name, new[] { target }, target)
                    .WithAttribution(Responsible(result, new[] { target }, target), "可能是自身站歪了"), result)
            };
            return protectCrystal ? ProtectCrystal(mechanic, target) : mechanic;
        }

        private int[] Responsible(MechanicResult result, IEnumerable<int> expected, int target)
            => target == Self || expected.Contains(Self) != result.Participants.Any(p => p.Slot == Self)
                ? new[] { Self } : Array.Empty<int>();

        protected AreaMechanic ProtectCrystal(AreaMechanic mechanic, int target)
            => Crystal?.Protect(mechanic, target, Self, Report) ?? mechanic;

        protected static Vector2 JumpLanding(SimActor actor, Vector2 target)
        {
            var offset = actor.Pos - target;
            return offset.LengthSquared() < 0.0001f ? target :
                target + Vector2.Normalize(offset) * Math.Min(actor.Entity.HitboxRadius, offset.Length());
        }

        protected void ResolveSpiritTaker(SimActor source)
        {
            var hit = new 碎灵一击(Eden.EntityManager, Self, Crystal, Random);
            var target = hit.Target;
            var landing = JumpLanding(source, target.Position);
            var heading = Heading(target.Position - source.Pos);
            var mechanic = Spread(碎灵一击.Name, target.Slot, ActionId.碎灵一击_结算, protectCrystal: false, area: hit.Area);
            mechanic.Started = _ =>
            {
                source.ActorMove(source.Entity.Pos3D, heading, 0);
                source.ExecuteActionEffect(ActionId.碎灵一击_结算, target.Actor, heading);
                Scheduler.ScheduleRelativeToNode(0.716, () =>
                {
                    if (source.IsActive)
                        source.ActorMove(new Vector3(landing, 0), heading, 0);
                }, "碎灵一击落点同步", finishOnMechanicFailure: true);
            };
            mechanic.Visual = hit.KnockbackFrom(target.Position);
            hit.Resolve(ProtectCrystal(mechanic, target.Slot));
        }

        private void CheckArena()
        {
            if (_complete)
                return;
            var outside = Enumerable.Range(0, Eden.Party.Count).Where(i => Vector2.DistanceSquared(Eden.Party[i].JudgementPosition, Center) > 400).ToArray();
            foreach (var slot in outside)
                Report(MechanicError.Boundary("电网", slot));
            if (outside.Length != 0)
                throw new SimMechanicFailedException("电网", "有人触碰了场外电网。", alreadyReported: true);
            Scheduler.ScheduleAfter(0.1, CheckArena, "电网检查");
        }

        internal void Map(uint index, ushort playTimelineMask, ushort? saveTimelineMask = null)
            => Eden.PlayMapEffect(index, playTimelineMask, saveTimelineMask);

        protected override void OnStop() => ClearPartyMarks();

        protected void MarkOffender(int slot)
        {
            _failedSelf |= slot == Self;
            if (_marked.Add(slot))
                VfxManager.ShowLockOn(Eden.Party[slot].Address, "m0489trg_b0c");
        }

        internal void Report(MechanicError error, MechanicResult result = null)
        {
            foreach (var slot in error.Offenders)
                MarkOffender(slot);
            var message = FormattableString.Invariant($"[{_preset.Name}] {Now:0.000} 秒：") + error.Format(Self, s => Roles[s]);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            if (result != null)
                result.FailureReported = true;
        }

        protected void Complete()
        {
            _complete = true;
            if (!_failedSelf)
                VfxManager.ShowLockOn(Eden.Party[Self].Address, "m0489trg_a0c");
            _host.LogSim("本轮机制已结束，可停止或重新开始模拟。");
        }

        protected void SpawnMechanicActor(uint id, uint name, ushort model, uint layout, Vector2 position, float heading,
            Action<SimActor> ready, bool visibleInEnemyList = false)
            => Eden.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = id,
                BNpcNameId = name,
                ModelCharaId = model,
                LayoutId = layout,
                Pos = new Vector3(position, 0),
                Heading = heading,
                Level = 100,
                Targetable = false,
                EnemyListVisibility = visibleInEnemyList
            }, ready);

        internal static void CastFrom(SimActor actor, ActionId action, float duration, float? heading = null, Vector2? ground = null)
            => actor.Cast(action, target: ground.HasValue ? null : actor, castTime: duration, omenHeading: heading,
                omenPosition: ground.HasValue ? new Vector3(ground.Value, 0) : (Vector3?)null, executeOnFinish: false);

        protected static void Play(SimActor actor, uint timeline) => actor.ActorControl(ActorControlCategory.PlayActionTimeline, timeline);
        internal static void Voice(SimActor actor, uint voice) => actor.ActorControl(ActorControlCategory.PlayVoiceLine, voice);
        protected void BeforeOpening(double relativeTime, Action action, string name)
            => Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, Origin + relativeTime), action, name);

        internal void RefreshStatus(MechanicResult result, StatusId id, float duration, SimActor source, double delay = 0)
        {
            void Apply()
            {
                foreach (var member in result.Participants)
                    RefreshStatus(member.Slot, id, duration, source);
            }

            if (delay > 0)
                Scheduler.ScheduleRelativeToNode(delay, Apply, "结算机制状态", finishOnMechanicFailure: true);
            else
                Apply();
        }

        internal void RefreshStatus(int slot, StatusId id, float duration, SimActor source, ushort param = 0)
        {
            ClearStatus(slot, id);
            Eden.Party[slot].SetStatus(id, duration, param, source);
        }

        internal void Vulnerability(MechanicResult result, SimActor source, float duration)
        {
            foreach (var player in result.Participants)
                RefreshStatus(player.Slot, MagicVulnerability, duration, source);
        }

        protected void ApplyDamageDown(IEnumerable<int> hit, SimActor source)
        {
            foreach (var slot in hit)
                RefreshStatus(slot, DamageDown, 180, source, 0xA6);
        }

        protected void AttackTopEnmity(ActionId action)
        {
            var target = Eden.EntityManager.GetPartyEnmityOrder(Boss).FirstOrDefault();
            if (target != null)
                Boss.ExecuteActionEffect(action, target, null, null, 1, 0.1f);
        }

        internal AreaMechanic HitArea(string name, ActionArea area, Vector2 position, float heading, Action<MechanicResult> visual,
            int[] expected, MechanicFailureSeverity severity = MechanicFailureSeverity.Warning)
            => new AreaMechanic(name, area, position)
            {
                Heading = heading,
                RequiredPlayers = expected.Length,
                FailureSeverity = severity,
                Check = players => AreaMechanic.CheckPartyAssignment(players, expected),
                Visual = visual,
                Failed = result => Report(result.DescribeFailure(name, expected)
                    .WithAttribution(expected.Except(result.Participants.Select(p => p.Slot))
                        .Concat(result.Participants.Select(p => p.Slot).Except(expected))), result)
            };

        internal static int[] Nearest(PartySnapshot snapshot, Vector2 point, int count, Func<int, bool> eligible = null)
            => snapshot.Members.Where(p => eligible == null || eligible(p.Slot))
                .OrderBy(p => Vector2.DistanceSquared(p.Position, point)).ThenBy(p => p.Slot)
                .Take(count).Select(p => p.Slot).ToArray();
    }
}
