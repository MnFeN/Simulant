using Simulant.Content.U7a.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    /// <summary>绝伊甸练习共用的小队、场景和判定演出；机制各自定义选项、解法与时间轴。</summary>
    internal abstract class U7aPreset : SimPresetBase<Scene>
    {
        public sealed override int TerritoryId => 1238;
        public sealed override int Level => 100;
        public override WaymarkLayout Waymarks => Scene.Waymarks;

        protected const ushort SpiritTakerKnockbackRow = 173;
        protected static Vector2 Center => Scene.Center;
        // 钻石星尘开场、光之失控灰九开场和后段强放逐共用的正八方，按 MT、ST、H1、H2、D1、D2、D3、D4 排列。
        protected static readonly IReadOnlyList<int> P2SpreadDir8 = new[] { 0, 6, 2, 4, 3, 5, 1, 7 };
        private readonly int _helperCount;
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        internal SimActor Boss { get; private set; }
        protected virtual double SceneReadyDelay => 2;
        protected virtual double OpeningLeadIn => 0;
        private readonly HashSet<MarkerType> _partyMarks = new HashSet<MarkerType>();
        private int _partyMarksWorld;
        private bool _complete;

        protected U7aPreset(int helperCount = 11)
        {
            _helperCount = helperCount;
        }

        protected sealed override void OnStart()
        {
            PrepareExercise();
            PrepareParty();
            PlaceParty(InitialPartyPosition);
            Boss = PrepareBosses();
            Scene.SpawnHelpers(_helperCount, new Vector3(Center, 0), Scene.HelperNameId);
            PrepareAdditionalActors();

            Play(Scene.Opening.After(SceneReadyDelay, BeginExercise, "场景就绪后开始机制"));
        }

        protected virtual void PrepareExercise()
        {
        }

        protected virtual SimPosition InitialPartyPosition(int slot) => Spot(Center, 5);
        protected abstract SimActor PrepareBosses();
        protected virtual void PrepareAdditionalActors()
        {
        }

        protected virtual void BeforeMainTimeline()
        {
        }

        protected abstract SimTimeline BuildExercise();

        private void BeginExercise()
        {
            BeginTimeline(OpeningLeadIn);
            Scene.SetCombatTarget(Phase == Scene.P4 ? Scene.Shiva : Boss);
            if (Phase == Scene.P4)
                Scene.PlayMapEffect(0x2E, 2);
            if (!IsSolo)
                Poll(0.1, CheckArena, "电网检查");
            BeforeMainTimeline();
            PlayFromOrigin(BuildExercise());
        }

        internal static SimPosition Spot(Vector2 position, float radius = 0.8f) => SimPosition.Ellipse(position, radius);

        protected void Status(int slot, StatusDef status, ushort param = 0)
            => Scene.Party[slot].SetStatus(status, param, Boss);

        protected void ClearStatus(int slot, StatusDef status) => Scene.Party[slot].RemoveStatus(status);

        internal void Icon(int slot, uint icon) => Scene.Party[slot].ActorControl(ActorControlCategory.TargetIcon, icon, Scene.Party[slot].Id);

        protected void MarkPartyMember(int slot, MarkerType markType)
        {
            // 写入前登记标记，调用失败后仍可在停止时清除。
            if (_partyMarks.Count == 0)
                _partyMarksWorld = _host.WorldGeneration;
            _partyMarks.Add(markType);
            Scene.Mark(markType, Scene.Party[slot]);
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
                    Scene.ClearMark(markType);
                    _partyMarks.Remove(markType);
                }
                catch (Exception ex)
                {
                    failures.Add(ex);
                }
            if (failures.Count != 0)
                throw new AggregateException("清除小队头标失败。", failures);
        }

        /// <summary>按点名者的结算位置核对分工，保留水晶和个人失误判定。</summary>
        protected AreaCheck Targeted(string name, ActionDef action, int target, int[] expected)
            => CheckTarget(new AreaCheck(name, action, centerSlot: target).RequireSlots(expected)
                .FromDummy(Scene, Scene.Party[target]), target, expected);

        /// <summary>按点名分工分析失误并检查水晶，保留判定自身的人数和名单规则。</summary>
        internal AreaCheck CheckTarget(AreaCheck check, int target, IEnumerable<int> expected, string hint = null)
        {
            check.Failed = result => ReportTargetFailure(check.Name, result, expected, target, hint);
            return ProtectCrystal(check, target);
        }

        /// <summary>以点名者为中心检查分散，结算时播放技能并检查水晶。</summary>
        protected AreaCheck Spread(string name, int target, ActionDef action)
            => CheckSpread(new AreaCheck(name, action, centerSlot: target).FromDummy(Scene, Scene.Party[target]), target);

        internal AreaCheck CheckSpread(AreaCheck hit, int target)
        {
            hit.MaxPlayers = 1;
            return CheckTarget(hit, target, new[] { target }, "可能是自身站歪了");
        }

        private void ReportTargetFailure(string name, CheckResult result, IEnumerable<int> expected, int target, string hint)
        {
            var error = result.DescribeFailure(name, expected, target);
            var responsible = target == Self || error.IsMismatch(Self);
            ReportSelf(result, error, responsible, hint ?? (target == Self ? "可能是自身站歪了" : null));
        }

        internal AreaCheck ProtectCrystal(AreaCheck check, int target)
            => Scene.Crystal?.Protect(check, target, Self, Report) ?? check;

        internal static Vector2 JumpLanding(SimActor actor, Vector2 target)
        {
            actor.Pos.MoveTowards(target, actor.Entity.HitboxRadius, out var landing);
            return landing;
        }

        private bool CheckArena()
        {
            if (_complete)
                return false;
            var outside = Enumerable.Range(0, Scene.Party.Count).Where(i => Vector2.DistanceSquared(Scene.Party[i].JudgementPosition, Center) > 400).ToArray();
            foreach (var slot in outside)
                Report(MechanicError.Boundary("电网", slot));
            if (outside.Length != 0)
                throw new SimMechanicFailedException("电网", "有人触碰了场外电网。", alreadyReported: true);
            return true;
        }

        protected override void OnStop() => ClearPartyMarks();

        protected override string FormatFailure(MechanicError error) => TimedFailure(_preset.Name, error);

        /// <summary>分工仅用于失败分析，只有自己漏接或多接时标记自己。</summary>
        protected void ReportSelfMismatch(CheckResult result, string name, IEnumerable<int> expected)
        {
            var error = result.DescribeFailure(name, expected);
            ReportSelf(result, error, error.IsMismatch(Self));
        }

        /// <summary>仅在本人应负责时标记自己，保留完整的失败原因。</summary>
        internal void ReportSelf(CheckResult result, MechanicError error, bool responsible, string hint = null)
            => Report(error.WithAttribution(responsible ? new[] { Self } : Array.Empty<int>(), hint), result);

        protected void Complete()
        {
            _complete = true;
            var self = Scene.Party[Self];
            if (!WasMarkedWrong(self))
                MarkCorrect(self);
            _host.LogSim("本轮机制已结束，可停止或重新开始模拟。");
        }

        protected void ApplyDamageDown(ActionResult result, SimActor source = null)
        {
            foreach (var hit in result.Hits)
                hit.Actor.RefreshStatus(Statuses.伤害降低, 0xA6, source ?? result.Caster);
        }

        protected void AttackTopEnmity(ActionDef action)
        {
            var target = Boss.GetPartyEnmityOrder().FirstOrDefault();
            if (target != null)
                Boss.Execute(action, target);
        }

        /// <summary>以角色当前的位置和朝向判定躲避，不移动施法者。</summary>
        protected AreaCheck AvoidFrom(string name, ActionDef action, SimActor caster)
        {
            var heading = caster.Heading;
            return AvoidArea(name, action, caster.Pos, heading, MechanicFailureSeverity.Warning)
                .From(caster, heading: heading);
        }

        /// <summary>按指定名单判定固定范围，漏接或多接时提示并继续。</summary>
        internal AreaCheck AssignedArea(string name, ActionDef action, Vector2 center, int[] expected, float heading = 0)
            => new AreaCheck(name, action, center)
            {
                Heading = heading,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Failed = result => ReportAssignment(name, expected, result)
            }.RequireSlots(expected);

        private void ReportAssignment(string name, int[] expected, CheckResult result)
        {
            var error = result.DescribeFailure(name, expected);
            Report(error.WithAttribution(error.Missing.Concat(error.Extra)), result);
        }

        /// <summary>在锁定的落点结算地面技能，按同一份站位检查参与者。</summary>
        internal AreaCheck GroundHit(string name, ActionDef action, Vector2 center, params int[] expected)
        {
            var hit = AssignedArea(name, action, center, expected);
            hit.Visual = result => result.ApplyAt(Scene.NextDummy(center), action, Scene.Ground(center));
            return hit;
        }

        /// <summary>按快照朝引导目标锁定方向，最多允许命中一人。</summary>
        internal AreaCheck Bait(string name, ActionDef action, Vector2 center, PartyMemberSnapshot target)
        {
            var heading = (float)center.HeadingTo(target.Position);
            return new AreaCheck(name, action, center)
            {
                Heading = heading,
                MaxPlayers = 1,
                Failed = result => ReportTargetFailure(name, result, new[] { target.Slot }, target.Slot, "可能是自身站歪了")
            }.FromDummy(Scene);
        }
    }
}
