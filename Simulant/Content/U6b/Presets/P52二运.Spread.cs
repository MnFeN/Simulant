using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P52二运
    {
        // 分散序号按「高优先无点名、搭档、低优先无点名、搭档、另两对」排列（宝宝椅）。
        private static readonly MarkerType[] DiagonalMarks =
        {
            MarkerType.Attack1, MarkerType.Square, MarkerType.Bind1, MarkerType.Attack4,
            MarkerType.Attack2, MarkerType.Bind3, MarkerType.Attack3, MarkerType.Bind2
        };
        private static readonly MarkerType[] StraightMarks =
        {
            MarkerType.Attack1, MarkerType.Bind3, MarkerType.Bind1, MarkerType.Attack3,
            MarkerType.Attack2, MarkerType.Bind2, MarkerType.Stop1, MarkerType.Stop2
        };
        private static readonly double[] DiagonalDegrees = { -154.5, 22.5, 154.5, -22.5, -109.5, 64.5, 109.5, -64.5 };
        private static readonly double[] StraightDegrees = { -135, 45, 135, -45, -90, 90, 180, 0 };
        private MarkerType[] SpreadMarks => Diagonal ? DiagonalMarks : StraightMarks;
        private double[] SpreadDegrees => Diagonal ? DiagonalDegrees : StraightDegrees;
        // 连线和六人波动炮在分配头标前已经锁定。外部改标只能调整分散、引导与踩塔的站位。
        private int[] _pairs;
        private int[] _spread;
        private int[] _lineSources;

        /// <summary>四对索尼线随机配对。两名未被波动炮点到的队员来自不同连线，另两对按各组最高优先级排序。</summary>
        private void DrawPairs()
        {
            _spread = Random.Shuffled(AllSlots);
            if (_spread[0] > _spread[2])
                SwapPairs(0, 2);
            for (var index = 4; index < 8; index += 2)
                if (_spread[index] > _spread[index + 1])
                    (_spread[index], _spread[index + 1]) = (_spread[index + 1], _spread[index]);
            if (_spread[4] > _spread[6])
                SwapPairs(4, 6);

            _pairs = _spread;
            // 无点名的两人都在连线的目标端，索尼标按 416～419 顺次分给四对。
            _lineSources = Random.Shuffled(1, 3, 4 + Random.Next(2), 6 + Random.Next(2));

            void SwapPairs(int a, int b)
            {
                (_spread[a], _spread[b]) = (_spread[b], _spread[a]);
                (_spread[a + 1], _spread[b + 1]) = (_spread[b + 1], _spread[a + 1]);
            }
        }

        /// <summary>六个波动炮头标决定两人引导手臂，其余六人各自引导场中的扇形。</summary>
        private void BuildSpread(SimTimeline timeline)
        {
            timeline.At(8, LinkPairs, "故障和索尼连线");
            timeline.At(8, () => PlaceArms(MaleNorth, 10), "分散两侧右臂出现");
            timeline.At(8.7, TrackArms, "分散超能脉冲连线");
            timeline.At(18.2, MarkSpread, "六人波动炮点名与分散标记");
            timeline.At(AutoMark ? 18.2 : 19.2, SpreadForCannons, "按头标分散");
            timeline.At(18.3, () => _body.Cast(Actions.西格玛波动炮读条), "波动炮读条");
            timeline.At(23.8, () => _clone.Execute(Actions.西格玛循环程序), "欧米茄分身施放循环程序");
            timeline.At(24.55, ApplyLooper, "全队循环程序");
            timeline.At(27.1, () => FireArms(_spread[0], _spread[2], "分散"), "分散超能脉冲");
            timeline.At(27.3, FireCannons, "六人扇形波动炮");
            Sony.AddGlitchChecks(this, timeline, 27.3, _pairs, Far, "分散");
            timeline.At(27.9, ClearSpreadMarks, "清除分散标记");
            timeline.At(29.2, HideArms, "右臂退场");
        }

        /// <summary>在相对南的两侧各放一只右臂，分别瞄准相对北的左、右引导者。</summary>
        private void PlaceArms(double north, double radius)
        {
            for (var side = 0; side < 2; side++)
            {
                var heading = (side == 0 ? 45 : -45).Deg().ToWorldHeading(north);
                _arms[side].ActorSetPos(new Vector3(Center + Polar(radius, heading), 0), (float)NormalizeRad(heading + π));
                _arms[side].PlayTimeline(7747);
            }
        }

        private void TrackArms()
        {
            foreach (var arm in _arms)
                超能脉冲_远引导.Track(this, arm);
        }

        private void FireArms(int left, int right, string step)
        {
            超能脉冲_远引导.Fire(this, _arms[0], left, step + "超能脉冲（左侧引导）");
            超能脉冲_远引导.Fire(this, _arms[1], right, step + "超能脉冲（右侧引导）");
        }

        private void HideArms()
        {
            foreach (var arm in _arms)
                arm.PlayTimeline(7737);
        }

        private void LinkPairs()
        {
            for (var i = 0; i < _lineSources.Length; i++)
            {
                var first = _pairs[_lineSources[i]];
                var second = _pairs[_lineSources[i] ^ 1];
                Sony.Link(this, Scene.Party[first], Scene.Party[second], i, Far, 32);
            }
        }

        private void MarkSpread()
        {
            for (var i = 0; i < 8; i++)
                if (i != 0 && i != 2)
                    Icon(_pairs[i], 244);
            MarkGroup(SpreadMarks, _spread);
        }

        private void SpreadForCannons()
        {
            if (!AutoMark)
            {
                var diagonal = Scene.ReadPartyMarkers(DiagonalMarks);
                var straight = diagonal == null ? Scene.ReadPartyMarkers(StraightMarks) : null;
                if (diagonal != null || straight != null)
                {
                    Diagonal = diagonal != null;
                    _spread = diagonal ?? straight;
                }
            }
            for (var i = 0; i < 8; i++)
                Move(_spread[i], SpreadPosition(i), (22.3, 26.3), 27.45);
        }

        /// <summary>斜米组按宝宝椅标点错开半径。最小相邻夹角为 42°，两人各偏 1.75° 后仍大于扇形半角 37.5°。</summary>
        private SimPosition SpreadPosition(int index)
        {
            var radius = Far ? 19 : 11.5f;
            if (Diagonal)
            {
                if (Far)
                    radius = index == 4 || index == 6 ? 17.5f : 19;
                else
                    radius = index == 0 || index == 2 || index == 5 || index == 7 ? 12.5f : 10.5f;
            }
            var angle = SpreadDegrees[index].Deg().ToWorldHeading(MaleNorth);
            return SimPosition.AnnularSector(Center, radius, angle, Far ? 0.6f : 0.7f, 1.75.Deg());
        }

        private void ApplyLooper()
        {
            foreach (var actor in Scene.Party)
                actor.SetStatus(Statuses.循环程序.Duration(18));
        }

        private void FireCannons()
        {
            for (var index = 0; index < 8; index++)
            {
                if (index == 0 || index == 2)
                    continue;
                var target = _pairs[index];
                var check = new AreaCheck("西格玛波动炮", Actions.西格玛波动炮, Center)
                {
                    HeadingAtResolve = party => (float)Center.HeadingTo(party.Get(target).Position)
                };
                Scene.Run(check.RequireSlots(target).ReportTo(this, target).FromDummy(Scene));
            }
        }

        private void ClearSpreadMarks() => ClearGroup(SpreadMarks);
    }
}
