using Simulant.Content.U7a.ActionDefs;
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
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        internal SimActor Boss { get; private set; }
        protected virtual double OpeningLeadIn => 0;
        protected override bool Passed => !WasMarkedWrong(Scene.Party[Self]);
        private readonly HashSet<MarkerType> _partyMarks = new HashSet<MarkerType>();

        protected sealed override void OnStart()
        {
            PrepareExercise();
            Boss = PrepareBosses();
            PrepareAdditionalActors();
            PositionParty(InitialPartyPosition);

            StartCombat(() =>
            {
                SetOpeningEnmity();
                Play(Scene.Opening);
            }, BeginExercise);
        }

        protected virtual void SetOpeningEnmity()
        {
            if (Phase == Scene.P1 || Phase == Scene.P2)
                Scene.SetTankTarget(Boss);
            else if (Phase == Scene.P5)
                Boss.SetPartyEnmity(IsSolo ? new[] { 100 } : new[] { 100, 32, 2, 2, 4, 4, 3, 3 });
            else
                Scene.SetCombatTarget(Boss);
        }

        protected virtual void PrepareExercise()
        {
        }

        protected virtual SimPosition InitialPartyPosition(int slot) => SimPosition.Ellipse(Center, 5);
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
            if (Phase == Scene.P4)
                Scene.PlayMapEffect(0x2E, 2);
            if (!IsSolo)
                Poll(0.1, CheckArena, "电网检查");
            BeforeMainTimeline();
            PlayFromOrigin(BuildExercise());
        }

        protected void Status(int slot, StatusDef status, ushort? param = null)
            => Scene.Party[slot].SetStatus(status, param, Boss);

        protected void ClearStatus(int slot, StatusDef status) => Scene.Party[slot].RemoveStatus(status);

        protected void MarkParty((SimActor Target, MarkerType Marker)[] marks)
        {
            // 本机制结束时只撤销这批标记。停止模拟时由会话统一清理全队头标。
            _partyMarks.UnionWith(marks.Select(mark => mark.Marker));
            Scene.MarkParty(marks);
        }

        protected void ClearPartyMarks()
        {
            if (!IsCurrentWorld)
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
            var outside = Enumerable.Range(0, Scene.Party.Count).Where(i => Vector2.DistanceSquared(Scene.Party[i].JudgementPosition, Center) > 400).ToArray();
            foreach (var slot in outside)
                Report(MechanicError.Boundary("电网", slot));
            if (outside.Length != 0)
                throw new SimMechanicFailedException("电网", "有人触碰了场外电网。", alreadyReported: true);
            return true;
        }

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

        /// <summary>过量光命中时立即叠层，随后逐人刷新倒计时，刷新时不再增加层数。</summary>
        protected void GrantLightStacks(ActionResult result)
        {
            var light = result.Action.Id == Actions.光之波动_引导.Id ? Statuses.过量光.Duration(12) : Statuses.过量光;
            var refresh = light.Delay(0.63, 0.0444);
            for (var i = 0; i < result.Hits.Count; i++)
            {
                var player = result.Hits[i];
                if (player.Actor.StatusStacks(light) >= 5)
                    continue;
                if (player.Actor.AdjustStatusStacks(light, 1, result.Caster) == 5)
                {
                    Scene.NextDummy(player.Position).Execute(Actions.过量光, player.Actor, 0);
                    Report(MechanicError.Rule("过量光", new[] { player.Slot }, "过量光叠到五层，以该玩家为中心爆炸。"));
                }
                refresh.Apply(Scheduler, () => player.Actor.AdjustStatusStacks(light, 0), i);
            }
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
            => AssignedArea(new AreaCheck(name, action, center) { Heading = heading }, expected);

        protected AreaCheck AssignedArea(AreaCheck hit, int[] expected)
        {
            hit.FailureSeverity = MechanicFailureSeverity.Warning;
            hit.Failed = ReportAssignment;
            return hit.RequireSlots(expected);

            void ReportAssignment(CheckResult result)
            {
                var error = result.DescribeFailure(hit.Name, expected);
                Report(error.WithAttribution(error.Missing.Concat(error.Extra)), result);
            }
        }

        /// <summary>按点名者结算时的位置判定地面技能，演出沿用本次落点。</summary>
        internal AreaCheck GroundHit(string name, ActionDef action, int centerSlot, params int[] expected)
        {
            var hit = AssignedArea(new AreaCheck(name, action, centerSlot), expected);
            hit.Visual = result => Scene.NextDummy(result.Center).ExecuteAt(action, Scene.Ground(result.Center), result: result);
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
