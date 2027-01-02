using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P52二运
    {
        private const double TowerAt = 39.85;

        // 每项是该方向的踩塔人数，0 表示无塔。以 M 为北逆时针排列，整组可旋转 180°。
        // 远线从正北起，中线从北偏西 22.5° 起。
        private static readonly int[] FarTowers = { 2, 0, 1, 2, 0, 2, 1, 0 };
        private static readonly int[] MidTowers = { 1, 2, 0, 1, 1, 0, 2, 1 };
        private readonly List<(int Dir16, int Count, 记忆污染塔 Tower)> _towers = new List<(int, int, 记忆污染塔)>();
        private readonly int[] _towerDir16 = new int[8];

        /// <summary>分散位置对应斜八方。远线看相邻两座正八方塔，中线看两侧各 45° 的斜八方塔，去容量更大的一座。</summary>
        private void SpawnTowers()
        {
            var pattern = Far ? FarTowers : MidTowers;
            var startDir16 = _maleDir8 * 2 + Random.Next(2) * 8 + (Far ? 0 : 1);
            var capacity = new int[16];
            for (var i = 0; i < 8; i++)
            {
                var dir16 = (startDir16 + 2 * i) % 16;
                capacity[dir16] = pattern[i];
            }

            var delta = Far ? 1 : 2;
            for (var i = 0; i < 8; i++)
            {
                var dir16 = DiagonalDir16(i);
                var cw = Mod(dir16 - delta, 16);
                var ccw = Mod(dir16 + delta, 16);
                _towerDir16[i] = capacity[cw] > capacity[ccw] ? cw : ccw;
            }

            for (var dir16 = 0; dir16 < capacity.Length; dir16++)
            {
                var count = capacity[dir16];
                if (count == 0)
                    continue;
                var position = TowerCenter(dir16);
                var tower = new 记忆污染塔(this, 20 + 2 * _towers.Count, position, count == 2);
                _towers.Add((dir16, count, tower));
            }
        }

        private static Vector2 TowerCenter(int dir16) => Center + PolarDir(17, dir16, 16);

        /// <summary>先对准分配的塔吃击退，允许落在塔外。落地后再进塔并调整故障距离。</summary>
        private void BuildTowers(SimTimeline timeline)
        {
            timeline.At(29.85, SpawnTowers, "西格玛记忆污染塔出现");
            timeline.At(31, PrepareKnockback, "回中后对准击退方向");
            timeline.At(35.9, Knockback, "能量放出");
            timeline.At(35.9, AssignWorld, "按照潜能量分配二传");
            timeline.At(TowerAt, ResolveTowers, "西格玛踩塔");
            Sony.AddGlitchChecks(this, timeline, TowerAt, _pairs, Far, "踩塔");
        }

        private void PrepareKnockback()
        {
            for (var index = 0; index < 8; index++)
            {
                var angle = _towerDir16[index].DirToRad(16);
                var origin = SimPosition.AnnularSector(Center, 4, angle, 2, 15.Deg());
                Move(_spread[index], origin, (31, 35), TowerAt);
            }
        }

        private void Knockback()
        {
            Scene.OmegaM.Execute(Actions.能量放出.OnForcedMovement(ApproachTowers));

            void ApproachTowers()
            {
                for (var i = 0; i < 8; i++)
                {
                    var slot = _spread[i];
                    if (IsPartner(slot))
                        FollowInTower(i);
                    else
                        Move(slot, TowerPosition(i), (37.9, 39.35), TowerAt);
                }
            }
        }

        /// <summary>击退落地后，搭档以两塔中心连线的垂直平分线为轴镜像本机。出塔时收至塔边内侧 0.1 米。</summary>
        private void FollowInTower(int index)
        {
            var player = Scene.Party[Self];
            var partner = Scene.Party[_spread[index]];
            var from = TowerCenter(_towerDir16[Array.IndexOf(_spread, Self)]);
            var to = TowerCenter(_towerDir16[index]);
            var normal = Polar(1, from.HeadingTo(to));
            var radius = Actions.清除记忆污染.Row.EffectRange;
            partner.FollowForMechanic(Target, TimelineOrigin + TowerAt);

            SimPosition Target()
            {
                // 先镜像相对塔心的偏移，再平移到搭档的塔心。塔内不加随机偏移，保留本机走位误差。
                var offset = Vector2.Reflect(player.Pos - from, normal);
                if (offset.LengthSquared() > radius * radius)
                    offset = Vector2.Normalize(offset) * (radius - 0.1f);
                return to + offset;
            }
        }

        /// <summary>沿两塔角平分线拉长椭圆，限制连线方向上的偏差。远线两人各向外偏 3°，保持间距超过 35 米。</summary>
        private SimPosition TowerPosition(int index)
        {
            var heading = _towerDir16[index].DirToRad(16);
            var partner = _towerDir16[index ^ 1].DirToRad(16);
            var towardPartner = heading.RelAngleTo(partner);
            var axis = heading + towardPartner / 2;
            if (!Far)
                return SimPosition.Ellipse(Center + Polar(16.25, heading), 2.2f, 1.35f, axis);

            var offset = Math.Sign(towardPartner) * 3.Deg();
            return SimPosition.Ellipse(Center + Polar(19.2, heading - offset), 1.25f, 0.5f, axis);
        }

        private void ResolveTowers()
        {
            // 塔的演出同时消失，随后按顺序判定并消耗循环程序。
            foreach (var tower in _towers)
                tower.Tower.Remove();
            ResolveTower(0);
        }

        /// <summary>塔按各自实际范围和循环程序检查人数。预定分配只用来报告缺少或多出的成员。</summary>
        private void ResolveTower(int index)
        {
            var tower = _towers[index];
            var snapshot = Scene.Snapshot();
            var candidates = new PartySnapshot(snapshot.Members.Where(member => member.Actor.HasStatus(Statuses.循环程序)));
            var action = tower.Count == 1 ? Actions.清除记忆污染 : Actions.清除记忆污染_双人;
            var expected = AllSlots.Where(i => _towerDir16[i] == tower.Dir16).Select(i => _spread[i]).ToArray();
            var name = $"西格玛 {tower.Count} 人塔（正北逆时针 {tower.Dir16 * 22.5}°）";
            var check = new AreaCheck(name, action, tower.Tower.Position)
            {
                RequiredPlayers = tower.Count,
                Visual = PlayTower,
                Failed = result => Report(result.DescribeFailure(name, expected), result)
            };
            // 上一座塔结算并移除循环程序后，下一座塔再读取踩塔资格。漏塔也继续结算。
            if (index + 1 < _towers.Count)
                check.Resolved = _ => ResolveTower(index + 1);
            else
                check.Resolved = _ => ReturnFromTowers();
            Scene.Run(candidates, check);

            void PlayTower(CheckResult result)
            {
                var helper = Scene.NextDummy(result.Center);
                if (result.Participants.Count < tower.Count)
                {
                    记忆污染塔.Detonate(helper, snapshot);
                    return;
                }

                helper.Execute(action, result: result);
                foreach (var member in result.Participants)
                {
                    member.Actor.RemoveStatus(Statuses.循环程序);
                    ApplyDoom(member.Actor, helper, 11);
                }
            }
        }

        /// <summary>所有塔判定后，沿各自踩塔时的方向回中，等背环激光提示。</summary>
        private void ReturnFromTowers()
        {
            foreach (var slot in AllSlots)
            {
                var point = Center + Polar(8, Center.HeadingTo(Scene.Party[slot].Pos));
                MoveViaInside(slot, SimPosition.Ellipse(point, 5), (TowerAt, 42), 44.15);
            }
        }
    }
}
