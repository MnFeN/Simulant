using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U7a.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>四轮光暗直线与余波按挡枪顺序换边，读条时锁定每侧最近的队员。</summary>
    internal sealed class 星灵之剑
    {
        private const int RoundCount = 4;
        private const double RoundInterval = 4.645;
        private static double BossCastAt(int round) => round == 0 ? 0 : 8.675 + RoundInterval * (round - 1);
        private static double BossHitAt(int round) => 6.514 + RoundInterval * round;
        private static double BeamCastAt(int round) => 6.598 + RoundInterval * round;
        private static double BeamHitAt(int round) => 7.096 + RoundInterval * round;
        private static double AftershockAt(int round) => 9.204 + RoundInterval * round;
        private static readonly ActionDef[] Beams = { Actions.光之波涛_直线, Actions.暗之波涛_直线 };
        private static readonly ActionDef[] Aftershocks = { Actions.光之波涛_余波, Actions.暗之波涛_余波 };
        private static readonly StatusDef[] ResistanceDown = { Statuses.光属性耐性大幅降低, Statuses.暗属性耐性大幅降低 };
        private static readonly string[] Colors = { "光", "暗" };

        private readonly U7aPreset _preset;
        private Scene Scene => _preset.Scene;
        private readonly PolarizingOrder _order;
        private float? _facing;
        private readonly (SimActor Caster, int? Target, float Heading)[] _beams = new (SimActor, int?, float)[2];

        internal 星灵之剑(U7aPreset preset, PolarizingOrder order, float? facing)
        {
            _preset = preset;
            _order = order;
            _facing = facing;
        }

        // 所有挡枪顺序都由双坦在首轮挡枪。
        internal static SimPosition InitialPosition(int slot, float facing) => Stack(facing, slot & 1, slot < 2);

        internal static SimTimeline Build(U7aPreset preset, int occurrence, PolarizingOrder order, float? facing = null)
        {
            var scene = preset.Scene;
            var strikes = new 星灵之剑(preset, order, facing);
            var timeline = new SimTimeline();
            timeline.At(0, strikes.StartStrikes, "就位并放置挡枪标点");
            for (var round = 0; round < RoundCount; round++)
                strikes.AddStrike(timeline, round);

            if (occurrence == 1)
            {
                timeline.At(19.279, () => scene.ShowDialogue(preset.Self, 41, Npcs.盖娅), "盖娅的星灵之剑台词");
                timeline.At(24.286, () => scene.ShowDialogue(preset.Self, 42, Npcs.琳), "琳的星灵之剑台词");
                timeline.At(25.784, 潘多拉普攻.Build(scene));
            }
            timeline.At(22.599, 潘多拉普攻.Build(scene));
            timeline.At(22.78, () => scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly, "星灵之剑结束后跟随一仇转向");
            return timeline;
        }

        /// <summary>单练按选项转向并放标点，完整阶段沿用此刻潘多拉的面向。</summary>
        private void StartStrikes()
        {
            var facing = _facing ?? Scene.PandoraHeading;
            Scene.LockPandoraFacing();
            if (_facing.HasValue)
            {
                Scene.FacePandora(facing);
                GameMarkers.PlaceWaymarks(WaymarkLayout.Center(100, 100).Rotate(facing)
                    .At("A", -5, 5).At("1", -7, 7).At("3", -9, 9)
                    .At("B", 5, 5).At("2", 7, 7).At("4", 9, 9)
                    .At("C", 0, 8).At("D", 0, 10.5));
            }
            _facing = facing;
            _preset.MoveAll(slot => InitialPosition(slot, facing), BeamCastAt(0) - 0.35, BeamHitAt(0));
        }

        private void AddStrike(SimTimeline timeline, int round)
        {
            var action = round == 0 ? Actions.星灵之剑_首轮 : Actions.星灵之剑_后续;
            timeline.At(BossCastAt(round), () => Scene.Pandora.BeginCast(action, Scene.PandoraHeading), $"第 {round + 1} 轮星灵之剑读条");
            timeline.At(BossHitAt(round), () => PrepareBeams(action), $"第 {round + 1} 轮星灵之剑结算");
            timeline.At(BeamCastAt(round), CastBeams, $"第 {round + 1} 轮光暗分摊锁定及读条");
            timeline.At(BeamHitAt(round), () => ResolveBeams(round), $"第 {round + 1} 轮光暗分摊结算");
            timeline.At(AftershockAt(round), () => ResolveAftershocks(round), $"第 {round + 1} 轮光暗无目标余波");
        }

        /// <summary>本体结算时按当前站位预置两侧假人，直到余波结束都使用同一对施法者。</summary>
        private void PrepareBeams(ActionDef action)
        {
            Scene.Pandora.Execute(action, heading: Scene.PandoraHeading);
            var snapshot = Scene.Snapshot();
            for (var side = 0; side < Beams.Length; side++)
                _beams[side].Caster = Scene.NextDummy(Center, SelectBeam(snapshot, side).Heading);
        }

        /// <summary>直线开始读条时重新选取本侧最近队员，锁定挡枪者和余波朝向。</summary>
        private void CastBeams()
        {
            var snapshot = Scene.Snapshot();
            for (var side = 0; side < Beams.Length; side++)
            {
                var (target, heading) = SelectBeam(snapshot, side);
                var caster = _beams[side].Caster;
                _beams[side] = (caster, target, heading);
                caster.ActorSetPos(new Vector3(Center, 0), heading);
                caster.BeginCast(Beams[side], heading);
            }
        }

        private (int? Target, float Heading) SelectBeam(PartySnapshot snapshot, int side)
        {
            var closest = snapshot.Members.Where(member => Side(member.Position) == side)
                .OrderBy(member => Vector2.DistanceSquared(member.Position, Center))
                .Select(member => (PartyMemberSnapshot?)member).FirstOrDefault();
            var heading = closest.HasValue && closest.Value.Position != Center
                ? (float)Center.HeadingTo(closest.Value.Position) : (float)LineHeading(_facing.Value, side);
            return (closest?.Slot, heading);
        }

        private void ResolveBeams(int round)
        {
            var snapshot = Scene.Snapshot();
            var light = BeamHit(0);
            var dark = BeamHit(1);
            var overlap = light.Hits.Select(m => m.Slot).Intersect(dark.Hits.Select(m => m.Slot)).ToArray();
            Scene.Run(snapshot, BeamStack(round, 0, light, overlap), BeamStack(round, 1, dark, overlap));
            var aftershock = AftershockAt(round);
            _preset.MoveAll(Dodge, aftershock - 0.25, aftershock, true);

            ActionResult BeamHit(int side)
            {
                var (caster, _, heading) = _beams[side];
                return caster.LockHit(Beams[side], Center, heading, snapshot);
            }
        }

        /// <summary>按命中时的站位校验分摊，只有实际被击中的挡枪者获得对应耐性降低。</summary>
        private AreaCheck BeamStack(int round, int side, ActionResult hit, int[] overlap)
        {
            var name = $"第 {round + 1} 轮{Colors[side]}之波涛";
            var front = Front(round, side);
            var target = _beams[side].Target;
            var expected = Enumerable.Range(0, 8).Where(slot => Side(round, slot) == side).ToArray();
            var blocked = hit.Hits.Where(member => member.Actor.HasStatus(ResistanceDown[side]))
                .Select(member => member.Slot).ToArray();

            return new AreaCheck(name, hit)
            {
                RequiredPlayers = 4,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Rule = CheckStack,
                Visual = HitStack,
                Failed = ReportStack
            };

            string CheckStack(IReadOnlyList<PartyMemberSnapshot> _)
            {
                if (overlap.Length != 0)
                    return "有队员同时站在光暗两道直线内。";
                if (blocked.Length != 0)
                    return "有队员带着同属性耐性降低参加分摊。";
                return target == front ? null : "本轮最前方应由指定职能挡枪。";
            }

            void HitStack(CheckResult result)
            {
                hit.Apply();
                if (target.HasValue && result.Contains(target.Value))
                    Scene.Party[target.Value].SetStatus(ResistanceDown[side], source: hit.Caster);
            }

            void ReportStack(CheckResult result)
            {
                var self = _preset.Self;
                var inLine = result.Contains(self);
                var ownBait = target != front && (target == self || front == self);
                var ownPosition = inLine
                    ? blocked.Contains(self) || overlap.Contains(self) || !expected.Contains(self) && result.Participants.Count > 4
                    : expected.Contains(self) && result.Participants.Count < 4;
                _preset.ReportSelf(result, result.DescribeBaitFailure(name, expected, front, target), ownBait || ownPosition);
            }
        }

        private void ResolveAftershocks(int round)
        {
            Scene.Run(Scene.Snapshot(), Aftershock(0), Aftershock(1));
            if (round + 1 < RoundCount)
                _preset.MoveAll(slot => Stack(round + 1, slot), BeamCastAt(round + 1) - 0.28, BeamHitAt(round + 1), true);

            AreaCheck Aftershock(int side)
            {
                var name = $"第 {round + 1} 轮{Colors[side]}之波涛余波";
                var (caster, _, heading) = _beams[side];
                return _preset.Avoid(name, Aftershocks[side], Center, heading, caster, MechanicFailureSeverity.Warning);
            }
        }

        internal int Side(int round, int slot)
        {
            var first = FirstBait(slot);
            return (slot & 1) ^ (round > first ? 1 : 0);
        }

        internal int Front(int round, int side)
            => Enumerable.Range(0, 8).First(slot => Side(round, slot) == side &&
                (FirstBait(slot) == round || (_order == PolarizingOrder.TMRT && round == 3 && slot < 2)));

        internal int Side(Vector2 position)
            => (position - Center).Project(_facing.Value).Right < 0 ? 0 : 1;

        private static double LineHeading(float facing, int side) => facing + (side == 0 ? 135 : -135).Deg();

        internal SimPosition Stack(int round, int slot)
        {
            var side = Side(round, slot);
            return Stack(_facing.Value, side, Front(round, side) == slot);
        }

        // 两个径向区间不相交。最外侧队员与挡枪者角度最多相差 14°，仍在宽 6 米的直线内。
        private static SimPosition Stack(float facing, int side, bool front)
            => SimPosition.AnnularSector(Center, front ? 5.65f : 9.9f, LineHeading(facing, side), front ? 0.65f : 1.1f, 7.Deg());

        internal SimPosition Dodge(int slot)
            => SimPosition.AnnularSector(Center, slot < 4 ? 8.3f : 10.5f, _facing.Value + π, 1.1f, 9.Deg());

        private int FirstBait(int slot)
        {
            var role = slot / 2;
            if (_order == PolarizingOrder.THMR || role == 0)
                return role;
            if (role == 1)
                return _order == PolarizingOrder.TMRT ? 4 : 3;
            return role - 1;
        }
    }
}
