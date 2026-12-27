using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P52二运
    {
        // 按 M 为北、逆时针排列，整组还可以旋转 180°。远线从正北起，中线从北偏西 22.5° 起。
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
                var spreadDir16 = SpreadDegrees[i].Deg().ToWorldHeading(MaleNorth).RadToDir(16);
                // 正米分散按顺时针偏转 22.5° 后的斜米方向查塔。
                var dir16 = spreadDir16 - (Diagonal ? 0 : 1);
                var cw = Mod(dir16 - delta, 16);
                var ccw = Mod(dir16 + delta, 16);
                _towerDir16[i] = capacity[cw] > capacity[ccw] ? cw : ccw;
            }

            for (var dir16 = 0; dir16 < capacity.Length; dir16++)
            {
                var count = capacity[dir16];
                if (count == 0)
                    continue;
                var position = Center + PolarDir(17, dir16, 16);
                var tower = new 记忆污染塔(this, 20 + 2 * _towers.Count, position, count == 2);
                _towers.Add((dir16, count, tower));
            }
            PrepareKnockback();
        }

        /// <summary>先看塔找击退起点，落地后在踩塔前微调到满足故障距离的区域。</summary>
        private void BuildTowers(SimTimeline timeline)
        {
            timeline.At(29.85, SpawnTowers, "西格玛记忆污染塔出现");
            timeline.At(35.9, Knockback, "能量放出");
            timeline.At(35.9, AssignWorld, "按照潜能量分配二传");
            timeline.At(39.85, ResolveTowers, "西格玛踩塔");
            Sony.AddGlitchChecks(this, timeline, 39.85, _pairs, Far, "踩塔");
        }

        private void PrepareKnockback()
        {
            for (var index = 0; index < 8; index++)
            {
                var angle = _towerDir16[index].DirToRad(16);
                var origin = SimPosition.AnnularSector(Center, Far ? 5.8f : 4, angle, 0.6f, (Far ? 4 : 6).Deg());
                Move(_spread[index], origin, (32.6, 35.3), 40.1);
            }
        }

        private void Knockback()
        {
            Scene.OmegaM.Execute(Actions.能量放出.OnKnockback(ApproachTowers));

            void ApproachTowers()
            {
                for (var i = 0; i < 8; i++)
                    Move(_spread[i], TowerPosition(i), (37.9, 39.35), 40.1);
            }
        }

        /// <summary>中线两塔相差 90°，站塔心。远线相差 135°，两人向外各偏 4°，避开距离不足 35 米的内侧。</summary>
        private SimPosition TowerPosition(int index)
        {
            var heading = _towerDir16[index].DirToRad(16);
            if (!Far)
                return SimPosition.Ellipse(Center + Polar(17, heading), 0.85f);

            var partner = _towerDir16[index ^ 1].DirToRad(16);
            var offset = Math.Sign(partner.RelAngleTo(heading)) * 4.Deg();
            return SimPosition.Ellipse(Center + Polar(19.1, heading + offset), 0.5f);
        }

        private void ResolveTowers()
        {
            // 塔同时消失。判定回调尚未清理时不能回收下一座塔的场地物件。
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
    }
}
