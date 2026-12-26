using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Game;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P52二运
    {
        // 锁链 1、2，禁止 1、2，攻击 1～4。远世界传给攻击 1、2，近世界传给攻击 3、4。
        private int[] _world;

        /// <summary>先排远近世界，再选潜能量层数最高的两人引导右臂。剩余四人重新按小队优先级分配。</summary>
        private void AssignWorld()
        {
            var others = AllSlots.Where(slot => slot != _farWorld && slot != _nearWorld)
                .OrderByDescending(Energy).ThenBy(slot => slot).ToArray();
            _world = new[] { _farWorld, _nearWorld, others[0], others[1] }
                .Concat(others.Skip(2).OrderBy(slot => slot)).ToArray();
            MarkEnergyGroup(_world);
        }

        /// <summary>F 在半径 10 米处现身，尾部组以场中为轴旋转。两只右臂与世界首跳相隔约 0.2 秒。</summary>
        private void BuildSecondWorld(SimTimeline timeline)
        {
            var boss = Scene.OmegaM;
            var inward = NormalizeRad(FemaleNorth + π);
            timeline.At(42.15, ShowFemale, "欧米茄 F、尾部组和右臂出现");
            timeline.At(42.85, TrackArms, "二传超能脉冲连线");
            timeline.At(44.15, ShowRotation, "背环激光旋转提示");
            timeline.At(51.25, () => _tail.BeginCast(Actions.背环激光, heading: (float)inward), "背环激光读条");
            timeline.Repeat(54.25, 0.58, 14, RotateLaser, "背环激光");
            if (Sword)
                timeline.At(55.5, EnterLane, "穿过背环激光躲避剑连击");
            timeline.At(55.9, () => OmegaMF.WeaponCastF(this, boss, Sword, "二传"), "二传欧米茄 F 范围攻击");
            timeline.At(57.55, FollowLaser, "跟随背环激光旋转");
            timeline.At(60.45, () => boss.PlayTimeline(7737), "欧米茄 F 退场");
            timeline.At(61.95, FinishRotation, "旋转结束后就位");
            timeline.At(62.4, () => _tail.PlayTimeline(7737), "尾部组退场");
            timeline.At(62.5, ResetFemale, "还原欧米茄 F 模型");
            timeline.At(64.15, World, "二传远近世界结算");
            timeline.At(64.3, () => FireArms(_world[2], _world[3], "二传"), "二传超能脉冲");
            timeline.At(65.55, ReturnFemale, "欧米茄 F 回到场中");
            timeline.At(65.9, ClearEnergyGroup, "清除二传标记");
            timeline.At(66.35, HideArms, "右臂退场");
            timeline.At(68.65, ReturnToCombat, "恢复欧米茄 F 可选中");

            void ShowFemale()
            {
                _world = ReadEnergyGroup() ?? _world;
                boss.ActorSetPos(new Vector3(Center + Polar(10, FemaleNorth), 0), (float)inward);
                if (Sword)
                    OmegaMF.DrawWeapon(boss);
                boss.PlayTimeline(7747);
                _tail.ActorSetPos(new Vector3(Center, 0), (float)inward);
                _tail.PlayTimeline(7747);
                PlaceArms(FemaleNorth, 20);
            }

            void ShowRotation()
            {
                _tail.ActorControl(ActorControlCategory.TargetIcon, Clockwise ? 156u : 157u, _tail.Id);
                for (var index = 0; index < 8; index++)
                    Move(_world[index], WaitingPosition(index), (48.5, 53.5), Sword ? 55.5 : 57.55);
            }

            void ResetFemale()
            {
                if (!Sword)
                    return;
                boss.SetModelAttributes(50);
                boss.SetModelState(0);
            }

            void World() => 远近世界.Resolve(this, _nearWorld, _farWorld, _world[6], _world[7], _world[4], _world[5]);

            void ReturnFemale()
            {
                boss.ActorSetPos(new Vector3(Center, 0), πf);
                boss.PlayTimeline(7747);
            }

            void ReturnToCombat()
            {
                boss.SetTargetable(true);
                boss.FollowTopEnmity = EnmityFollowMode.FacingOnly;
            }
        }

        /// <summary>每 0.58 秒旋转 9°。激光沿中心线前后两侧同时命中，单次技能共用一份名单。</summary>
        private void RotateLaser(int index)
        {
            var heading = (float)NormalizeRad(FemaleNorth + π + (index * (Clockwise ? -9 : 9)).Deg());
            if (index != 0)
                _tail.ActorSetPos(new Vector3(Center, 0), heading);
            var action = index == 0 ? Actions.背环激光 : Actions.背环激光_旋转;
            // 表中矩形长 50 米、宽 12 米。以场中为中点，起点退到场外。
            var check = AvoidArea($"背环激光第 {index + 1} 次", action, Center - Polar(25, heading), heading,
                MechanicFailureSeverity.Warning);
            Scene.Run(check.From(_tail, heading: heading));
        }

        /// <summary>攻击 1 和两名禁止在 F 一侧，其余人在对面。面朝场外，顺时针时靠左，逆时针时靠右。</summary>
        private SimPosition WaitingPosition(int index)
        {
            var top = index >= 2 && index <= 4;
            var angle = (Clockwise ? -156 : 156).Deg() + (top ? 0 : π);
            return SimPosition.Ellipse(Center + Polar(18, angle.ToWorldHeading(FemaleNorth)), 0.85f);
        }

        /// <summary>剑连击两侧留下宽 8 米的通道，等初始激光转过 18° 后再进入。</summary>
        private void EnterLane()
        {
            for (var index = 0; index < 8; index++)
            {
                var side = index >= 2 && index <= 4 ? 1 : -1;
                var lane = Relative(side * (Clockwise ? -2 : 2), side * -18, 0.85f);
                Move(_world[index], lane, 57, 57.55, urgent: true);
            }
        }

        /// <summary>远世界与两名接远者先到左右两侧。末发激光会扫到一名禁止的终点，先留在起点一侧。</summary>
        private void FollowLaser()
        {
            var sign = Clockwise ? 1 : -1;
            for (var index = 0; index < 8; index++)
            {
                SimPosition destination;
                if (index == 0 || index == 5)
                    destination = Relative(-15 * sign, 9, 0.6f);
                else if (index == 4)
                    destination = Relative(15 * sign, -9, 0.6f);
                else if (index == (Clockwise ? 2 : 3))
                    destination = WaitingPosition(index);
                else
                    destination = WorldPosition(index);
                Move(_world[index], destination, 61.6, 66.4, urgent: true);
            }
        }

        /// <summary>最后一道激光消失后，远世界进半径中点，攻击 1、2 到东西场边，等待的禁止到斜角。</summary>
        private void FinishRotation()
        {
            foreach (var index in new[] { 0, 4, 5, Clockwise ? 2 : 3 })
                Move(_world[index], WorldPosition(index), 63.65, 66.4, urgent: true);
        }

        /// <summary>二传点位以 F 为正北。仅远世界和攻击 1、2 随激光方向镜像（宝宝椅）。</summary>
        private SimPosition WorldPosition(int index)
        {
            var sign = Clockwise ? 1 : -1;
            switch (index)
            {
                case 0:
                    return Relative(-8.5f * sign, 0);
                case 1:
                    return Relative(-7.13f, 17.61f);
                case 2:
                    return Relative(-13.44f, -13.44f);
                case 3:
                    return Relative(13.44f, -13.44f);
                case 4:
                    return Relative(19 * sign, 0);
                case 5:
                    return Relative(-19 * sign, 0);
                case 6:
                    return Relative(2, 12);
                default:
                    return Relative(6, 18);
            }
        }

        private SimPosition Relative(float x, float y, float tolerance = 0.5f)
            => SimPosition.Ellipse(Center + new Vector2(x, y).RotateDir(_femaleDir8, 8), tolerance);
    }
}
