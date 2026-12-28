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
        protected virtual double OpeningLeadIn => 0;
        protected override bool Passed => !WasMarkedWrong(Scene.Party[Self]);
        private readonly HashSet<MarkerType> _partyMarks = new HashSet<MarkerType>();

        protected sealed override void OnStart()
        {
            PrepareExercise();
            PrepareBosses();
            PositionParty(InitialPartyPosition);

            StartCombat(() =>
            {
                SetOpeningEnmity();
                Play(Scene.Opening);
            }, BeginExercise);
        }

        protected virtual void SetOpeningEnmity()
        {
            if (Phase == Scene.P1)
                Scene.SetTankTarget(Scene.Fatebreaker);
            else if (Phase == Scene.P2)
                Scene.SetTankTarget(Scene.ShivaP2);
            else if (Phase == Scene.P3)
                Scene.SetCombatTarget(Scene.OracleP3);
            else if (Phase == Scene.P5)
                Scene.Pandora.SetPartyEnmity(IsSolo ? new[] { 100 } : new[] { 100, 32, 2, 2, 4, 4, 3, 3 });
        }

        protected virtual void PrepareExercise()
        {
        }

        protected virtual SimPosition InitialPartyPosition(int slot) => Spot(Center, 5);
        protected abstract void PrepareBosses();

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

        internal static SimPosition Spot(Vector2 position, float radius = 0.8f) => SimPosition.Ellipse(position, radius);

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
        internal AreaCheck Targeted(string name, ActionDef action, int target, int[] expected,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
            => CheckTarget(new AreaCheck(name, action, centerSlot: target) { FailureSeverity = severity }
                .RequireSlots(expected).FromDummy(Scene, Scene.Party[target]), target, expected);

        /// <summary>按点名分工分析失误并检查水晶，保留判定自身的人数和名单规则。</summary>
        internal AreaCheck CheckTarget(AreaCheck check, int target, IEnumerable<int> expected, string hint = null)
        {
            check.Failed = result => ReportTargetFailure(check.Name, result, expected, target, hint);
            return ProtectCrystal(check, target);
        }

        /// <summary>以点名者为中心检查分散，结算时播放技能并检查水晶。</summary>
        internal AreaCheck Spread(string name, int target, ActionDef action,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
            => CheckSpread(new AreaCheck(name, action, centerSlot: target) { FailureSeverity = severity }
                .FromDummy(Scene, Scene.Party[target]), target);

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

        protected void ApplyDamageDown(ActionResult result, SimActor source = null, double delay = 0)
        {
            foreach (var hit in result.Hits)
                hit.Actor.RefreshStatus(Statuses.伤害降低.Delay(delay), 0xA6, source ?? result.Caster);
        }

        /// <summary>连锁爆印起读时锁定一仇，另一名坦克按预设时间换仇。到期时点名者和最近的队员各引导一次爆炸。</summary>
        protected void AddPowderMark(SimTimeline timeline, double provokeAt)
        {
            var target = -1;
            timeline.At(0, StartCast, "连锁爆印铭刻读条");
            timeline.At(provokeAt, () =>
            {
                if (target == 0 || target == 1)
                    Provoke(Scene.Fatebreaker, 1 - target);
            }, "另一名坦克挑衅");

            void StartCast()
            {
                var actor = Scene.Fatebreaker.GetPartyEnmityOrder()[0];
                target = Scene.Party.IndexOf(actor);
                Icon(target, 0xDA);
                Scene.Fatebreaker.Cast(Actions.连锁爆印铭刻, actor).OnHit(ApplyMark);
            }

            void ApplyMark(ActionResult hit)
            {
                Scene.Fatebreaker.PlayVoice(8202401);
                foreach (var member in hit.HitActors)
                    member.SetStatus(Statuses.连锁爆印.OnExpire(Explode), source: Scene.Fatebreaker);
                if (target >= 2)
                    Report(MechanicError.Rule("连锁爆印铭刻", new[] { target }, "应由坦克保持一仇接死刑。"));
            }

            void Explode(SimActor holder)
            {
                var snapshot = Scene.Snapshot();
                var nearest = snapshot.Nearest(snapshot.PositionOf(holder), 1, holder)[0].Slot;
                var other = target < 2 ? 1 - target : nearest;

                // 爆印由假人在两处自放，点名者与引导者仅决定落点。
                var mark = new AreaCheck("爆印（点名）", Actions.爆印, target)
                {
                    FailureSeverity = MechanicFailureSeverity.Warning
                };
                Scene.Run(CheckSpread(mark.FromDummy(Scene), target));

                var bait = new AreaCheck("爆印（最近引导）", Actions.爆印, nearest)
                {
                    FailureSeverity = MechanicFailureSeverity.Warning
                };
                bait.Failed = ReportBait;
                Scene.Run(bait.RequireSlots(other).FromDummy(Scene));

                void ReportBait(CheckResult result)
                {
                    var error = result.DescribeBaitFailure(bait.Name, new[] { other }, other, nearest, target);
                    ReportSelf(result, error, error.IsMismatch(Self) || Self == nearest || (Self == target && nearest != other));
                }
            }
        }

        /// <summary>换坦时仅由尚未接到一仇的模拟队友挑衅，玩家自行操作。</summary>
        protected void Provoke(SimActor boss, int slot)
        {
            if (slot != Self && boss.GetPartyEnmityOrder()[0] != Scene.Party[slot])
                Scene.Party[slot].Provoke(boss);
        }

        internal static SimActor AttackTopEnmity(SimActor caster, ActionDef action)
        {
            var target = caster.GetPartyEnmityOrder()[0];
            caster.Execute(action, target);
            return target;
        }

        /// <summary>以角色当前的位置和朝向判定躲避，不移动施法者。</summary>
        internal AreaCheck AvoidFrom(string name, ActionDef action, SimActor caster,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Warning)
        {
            var heading = caster.Heading;
            return AvoidArea(name, action, caster.Pos, heading, severity)
                .From(caster, heading: heading);
        }

        /// <summary>按指定名单判定固定范围，漏接或多接时默认提示并继续。</summary>
        internal AreaCheck AssignedArea(string name, ActionDef action, Vector2 center, int[] expected, float heading = 0,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Warning)
            => AssignedArea(new AreaCheck(name, action, center) { Heading = heading }, expected, severity);

        protected AreaCheck AssignedArea(AreaCheck hit, int[] expected, MechanicFailureSeverity severity = MechanicFailureSeverity.Warning)
        {
            hit.FailureSeverity = severity;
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
