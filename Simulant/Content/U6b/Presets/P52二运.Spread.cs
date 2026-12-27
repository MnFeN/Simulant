using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P52二运
    {
        // 每两个相邻位置是一对索尼线。下标 0、2 是不带波动炮的两名 1 号，分别引导左右手臂。
        // 斜米以 M 为北，左侧从北到南为攻击 1～4，右侧为锁链 1～3 和方块。
        private static readonly MarkerType[] DiagonalMarks =
        {
            MarkerType.Attack1, MarkerType.Square, MarkerType.Bind1, MarkerType.Attack4,
            MarkerType.Attack2, MarkerType.Bind3, MarkerType.Bind2, MarkerType.Attack3
        };
        private static readonly MarkerType[] StraightMarks =
        {
            MarkerType.Attack1, MarkerType.Bind3, MarkerType.Bind1, MarkerType.Attack3,
            MarkerType.Attack2, MarkerType.Bind2, MarkerType.Stop1, MarkerType.Stop2
        };
        private static readonly double[] DiagonalDegrees = { -154, 22, 154, -22, -110, 66, 110, -66 };
        private static readonly double[] StraightDegrees = { -135, 45, 135, -45, -90, 90, 180, 0 };
        private MarkerType[] SpreadMarks => Diagonal ? DiagonalMarks : StraightMarks;
        private double[] SpreadDegrees => Diagonal ? DiagonalDegrees : StraightDegrees;

        // 连线和六人波动炮在分配头标前已经锁定。外部改标只能调整分散、引导与踩塔的站位。
        private int[] _pairs;
        private int[] _spread;
        private int[] _lineSources;

        /// <summary>单练将本机换到指定组的随机头标，再按最终顺序发线和点名。完整阶段保留八人洗牌结果。</summary>
        private void DrawPairs()
        {
            _pairs = Random.Shuffled(AllSlots);
            if (SelfNumber != TargetNumber.Random)
            {
                var current = Array.IndexOf(_pairs, Self);
                var target = Array.IndexOf(SpreadMarks, DrawSelfMarker());
                (_pairs[current], _pairs[target]) = (_pairs[target], _pairs[current]);
            }
            _spread = _pairs;
            // 无点名的两人都在连线的目标端，索尼标按 416～419 顺次分给四对。
            _lineSources = Random.Shuffled(1, 3, 4 + Random.Next(2), 6 + Random.Next(2));
        }

        private MarkerType DrawSelfMarker()
        {
            switch (SelfNumber)
            {
                case TargetNumber.First:
                    return Pick(MarkerType.Attack1, MarkerType.Bind1);
                case TargetNumber.Second:
                    return Pick(MarkerType.Attack2, MarkerType.Bind2);
                case TargetNumber.Third:
                    return Pick(MarkerType.Attack3, MarkerType.Bind3);
                default:
                    return Diagonal ? Pick(MarkerType.Attack4, MarkerType.Square) : Pick(MarkerType.Stop1, MarkerType.Stop2);
            }

            MarkerType Pick(MarkerType first, MarkerType second) => Random.Next(2) == 0 ? first : second;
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
            timeline.At(27.35, RegroupForTowers, "八方判定后沿斜米回中");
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

        private static bool IsArmBait(int index) => index == 0 || index == 2;

        private void MarkSpread()
        {
            for (var i = 0; i < 8; i++)
                if (!IsArmBait(i))
                    Icon(_pairs[i], 244);
            MarkGroup(SpreadMarks, _spread);
        }

        /// <summary>外部头标齐全时由标记种类辨认正米或斜米，踩塔沿用这次分散的顺序。</summary>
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

            // 斜米每对的前者（1、2 号）练激光，后者（3、4 号）和正米全员练远线贴边。
            var self = Array.IndexOf(_spread, Self);
            var insetPartner = Far && (!Diagonal || self % 2 == 1) ? Array.FindIndex(_spread, IsPartner) : -1;
            for (var i = 0; i < 8; i++)
                Move(_spread[i], SpreadPosition(i, insetPartner), (22.3, 26.3), 27.35);
        }

        // 外部头标可以改变站位，索尼搭档始终由发线时的配对决定。
        private bool IsPartner(int slot) => _pairs[Array.IndexOf(_pairs, slot) ^ 1] == Self;

        /// <summary>远线搭档内收至 16.8 米，正对的本机须站到 18.2 米以外。</summary>
        private SimPosition SpreadPosition(int index, int insetPartner)
        {
            var mark = SpreadMarks[index];
            var angle = SpreadDegrees[index].Deg().ToWorldHeading(MaleNorth);
            if (index == insetPartner)
                return Inset();

            // 1 号内收时，同侧 2 号和正米的禁止 1 也要让出最远引导。
            if (IsArmBait(insetPartner))
            {
                var second = insetPartner == 0 ? MarkerType.Attack2 : MarkerType.Bind2;
                if (mark == second || mark == MarkerType.Stop1)
                    return Diagonal ? Inset() : Sector(17.3, 18.3);
            }

            if (!Diagonal)
                return Far ? Sector(18.25, 19.75) : Sector(10.9, 12.1);

            // 斜米同侧 1、2 号的下标相差 4。本机是其中一人时，另一人固定在斜八方，压缩激光容错。
            switch (mark)
            {
                case MarkerType.Attack1:
                case MarkerType.Bind1:
                    if (_spread[index + 4] == Self)
                        return FixedDiagonal(Far ? 18.3 : 10.8);
                    return Far ? Sector(18.5, 19.8) : Sector(11.75, 13.25);
                case MarkerType.Attack2:
                case MarkerType.Bind2:
                    if (_spread[index - 4] == Self)
                        return FixedDiagonal(Far ? 19.2 : 11.7);
                    return Far ? Sector(16.9, 18.2) : Sector(10.2, 11.25);
                case MarkerType.Attack3:
                case MarkerType.Bind3:
                    return Far ? Sector(18.5, 19.8) : Sector(11, 12);
                default:
                    return Far ? Sector(16.9, 19.8) : Sector(11, 12);
            }

            SimPosition Inset() => Center + Polar(16.8, angle);
            SimPosition FixedDiagonal(double radius) => Center + PolarDir(radius, angle.RadToDir(16), 16);
            SimPosition Sector(double inner, double outer)
                => SimPosition.AnnularSector(Center, (float)((inner + outer) / 2), angle,
                    (float)((outer - inner) / 2), (Diagonal ? 3 : 3.25).Deg());
        }

        private void ApplyLooper()
        {
            foreach (var actor in Scene.Party)
                actor.SetStatus(Statuses.循环程序.Duration(18));
        }

        /// <summary>按原始点名逐个瞄准，外部改标不会把波动炮转给新的站位者。</summary>
        private void FireCannons()
        {
            for (var index = 0; index < 8; index++)
            {
                if (IsArmBait(index))
                    continue;
                var target = _pairs[index];
                var check = new AreaCheck("西格玛波动炮", Actions.西格玛波动炮, Center)
                {
                    HeadingAtResolve = party => (float)Center.HeadingTo(party.Get(target).Position)
                };
                Scene.Run(check.RequireSlots(target).ReportTo(this, target).FromDummy(Scene));
            }
        }

        // 正米顺时针偏转 22.5°，回中和查塔共用同一个斜米方向。
        private int DiagonalDir16(int index)
            => SpreadDegrees[index].Deg().ToWorldHeading(MaleNorth).RadToDir(16) - (Diagonal ? 0 : 1);

        private void RegroupForTowers()
        {
            for (var i = 0; i < 8; i++)
            {
                var point = Center + PolarDir(8, DiagonalDir16(i), 16);
                MoveViaInside(_spread[i], SimPosition.Ellipse(point, 3), (27.35, 31), 31);
            }
        }

        private void ClearSpreadMarks() => ClearGroup(SpreadMarks);
    }
}
