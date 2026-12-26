using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;
using Monitor = Simulant.Content.U6b.Presets.P32屏幕探测.Monitor;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P53三运
    {
        // 两轮均按锁链 1、2，禁止 1、2，攻击 1～4 排列。三传以屏幕侧为北，四传以分身为北（数据源：宝宝椅触发器）。
        private static readonly Vector2[][] WorldSpots =
        {
            new[]
            {
                new Vector2(-8.5f, 1), new Vector2(-7.13f, 17.61f), new Vector2(-5, -9), new Vector2(5, -9),
                new Vector2(-18.97f, 1), new Vector2(18.97f, 1), new Vector2(2, 12), new Vector2(6, 18)
            },
            new[]
            {
                new Vector2(-8, 2), new Vector2(-7.13f, 17.61f), new Vector2(-8.5f, -17), new Vector2(8.5f, -17),
                new Vector2(-18.89f, 2), new Vector2(18.89f, 2), new Vector2(2, 12), new Vector2(6, 18)
            }
        };

        private readonly (int Far, int Near)[] _holders = new (int, int)[2];
        private readonly int[][] _worldGroups = new int[2][];
        private SimTether[] _lines;

        /// <summary>单练模拟前两传的十二层潜能量，连续练习保留队员实有层数。</summary>
        protected override void SeedEnergy()
        {
            var order = Random.Shuffled(AllSlots);
            for (var i = 0; i < 8; i++)
                SetEnergy(order[i], i < 4 ? 2 : 1);
        }

        private void AddWorlds(SimTimeline timeline)
        {
            timeline.At(26.8, () => AssignWorld(0), "三传分配头标");
            timeline.At(30.55, StartMonitor, "三传探测式波动炮读条与站位");
            timeline.At(40, () => ClearNumbers(0), "一号目标消失");
            timeline.At(40.1, () => ResolveJumps(0), "三传远近世界");
            timeline.At(40.1, () => _beetle.PlayTimeline(7747), "欧米茄分身出现");
            timeline.At(40.8, ClearEnergyGroup, "清除三传头标");
            timeline.At(42.7, () => AssignWorld(1), "四传分配头标");
            timeline.At(AutoMark ? 42.7 : 43.6, StartFourthWorld, "四传按头标接线走位");
            timeline.At(43.65, () => _body.PlayTimeline(7737), "欧米茄本体退场");
            timeline.At(44.15, ConnectLines, "四传冲击波连线");
            timeline.At(44.25, () => _beetle.Cast(Actions.冲击波_四传读条), "四传冲击波读条");
            timeline.At(46.05, () => _body.Despawn(), "回收欧米茄本体");
            timeline.At(51.5, SpreadLines, "四传两根连线分开");
            timeline.At(56.4, ResolveLines, "四传冲击波");
            timeline.At(58, () => ClearNumbers(1), "二号目标消失");
            timeline.At(58.1, () => ResolveJumps(1), "四传远近世界");
            timeline.At(59.5, () => _beetle.PlayTimeline(7737), "欧米茄分身退场");
            timeline.At(60.7, ClearEnergyGroup, "清除四传头标");
            timeline.At(61.7, () => _beetle.Despawn(), "回收欧米茄分身");
        }

        private void MarkWorlds()
        {
            var pool = new[] { World.Far1, World.Near1, World.Far2, World.Near2, World.None, World.None, World.None, World.None };
            var draws = SelfWorld == World.Random
                ? AssignmentRandom.EqualDraw(pool, Random)
                : AssignmentRandom.EqualDraw(pool, Random, Self, world => world == SelfWorld);

            for (var i = 0; i < 2; i++)
            {
                var far = Array.IndexOf(draws, i == 0 ? World.Far1 : World.Far2);
                var near = Array.IndexOf(draws, i == 0 ? World.Near1 : World.Near2);
                _holders[i] = (far, near);
                远近世界.Mark(this, near, far, i == 0 ? 32 : 50);
                Scene.Party[near].SetStatus(Statuses.目标序号[i]);
                Scene.Party[far].SetStatus(Statuses.目标序号[i]);
            }
        }

        private void ClearNumbers(int round)
        {
            var holders = _holders[round];
            Scene.Party[holders.Far].RemoveStatus(Statuses.目标序号[round]);
            Scene.Party[holders.Near].RemoveStatus(Statuses.目标序号[round]);
        }

        /// <summary>三传为二号远近世界预留一层。满层者优先不接传递，其次是已有两层的候补。四传直接按实有三层选接线人。</summary>
        private void AssignWorld(int round)
        {
            var marks = new[] { _holders[round].Far, _holders[round].Near };
            var rest = AllSlots.Except(marks)
                .OrderByDescending(slot => Energy(slot) + (round == 0 && (_holders[1].Far == slot || _holders[1].Near == slot) ? 1 : 0) >= 3)
                .ThenByDescending(slot => round == 0 && Energy(slot) == 2)
                .ThenBy(slot => slot)
                .ToArray();

            // 禁止和攻击各组内部重新按 MT、ST、H1、H2、D1～D4 排列。
            Array.Sort(rest, 0, 2);
            Array.Sort(rest, 2, 4);
            _worldGroups[round] = marks.Concat(rest).ToArray();
            MarkEnergyGroup(_worldGroups[round]);
        }

        private void ResolveJumps(int round)
        {
            // 近世界从锁链 2 传给攻击 3、4，远世界从锁链 1 传给攻击 2、1。
            var group = _worldGroups[round];
            远近世界.Resolve(this, _holders[round].Near, _holders[round].Far, group[6], group[7], group[5], group[4]);
        }

        private void StartMonitor()
        {
            var right = BossMonitor == Monitor.Right;
            _worldGroups[0] = ReadEnergyGroup() ?? _worldGroups[0];
            var group = _worldGroups[0];
            var action = right ? Actions.探测式波动炮_P5右 : Actions.探测式波动炮_P5左;
            var expected = new[] { group[2], group[3] };
            _body.Cast(action, heading: πf)
                .OnHit(hit => 探测式波动炮.Scan(this, _body, hit.Center, hit.Heading, right, expected));
            for (var i = 0; i < 8; i++)
                Move(group[i], WorldSpot(0, i, right ? 3 : 1), (34.3, 38.8), 42.7);
        }

        // 四传远世界首跳最紧。三人都在半径 0.55 米内移动时，攻击 2 仍比禁止 2 远至少 0.16 米。
        private static SimPosition WorldSpot(int round, int index, int dir4)
            => SimPosition.Ellipse(Center + WorldSpots[round][index].RotateDir(dir4, 4), 0.55f);

        private void StartFourthWorld()
        {
            _worldGroups[1] = ReadEnergyGroup() ?? _worldGroups[1];
            // 距分身 1.2 米时，离端点排除区 0.2 米，最斜的线距接线边界约 0.19 米。
            var pickup = SimPosition.Ellipse(Center + PolarDir(18.8, _beetleDir4, 4), 0.15f);
            var group = _worldGroups[1];
            for (var i = 0; i < 8; i++)
            {
                if (i == 2 || i == 3)
                    Move(group[i], pickup, 50.5, 51.5, urgent: true);
                else
                    Move(group[i], WorldSpot(1, i, _beetleDir4), (46.8, 50.5), 60.5);
            }
        }

        private void ConnectLines()
        {
            _lines = Random.Shuffled(AllSlots).Take(2)
                .Select(slot => Scene.Party[slot].TetherTo(_beetle, 89).AllowPickup(TetherEnd.Source))
                .ToArray();
        }

        private void SpreadLines()
        {
            for (var i = 2; i <= 3; i++)
                Move(_worldGroups[1][i], WorldSpot(1, i, _beetleDir4), (53.5, 54.8), 60.5);
        }

        private void ResolveLines()
        {
            var holders = _lines.Select(line => Scene.Party.IndexOf(line.Source)).ToArray();
            foreach (var line in _lines)
                line.Cancel();

            _beetle.Execute(Actions.冲击波_四传);
            foreach (var holder in holders)
                Blast(holder);

            // 即使漏接也先按实际持线人放两次冲击波。
            var error = MechanicError.Fixed("四传冲击波（禁止 1、2 接线）", _worldGroups[1].Skip(2).Take(2), holders);
            if (error.Missing.Count != 0)
                Fail(error);
        }

        private void Blast(int holder)
        {
            var name = $"四传冲击波（{Roles[holder]} 持线）";
            var action = Actions.冲击波_四传连线;
            Scene.Run(new AreaCheck(name, action, centerSlot: holder)
            {
                Visual = ApplyBlast
            }.RequireSlots(holder).ReportTo(this, holder));

            void ApplyBlast(CheckResult result)
            {
                var helper = Scene.NextDummy(_beetle.Pos, _beetle.Heading);
                var hit = helper.Execute(action, Scene.Party[holder], _beetle.Heading, result: result);
                foreach (var actor in hit.HitActors)
                {
                    ApplyDoom(actor, helper, 11);
                    actor.RefreshStatus(Statuses.体力衰减.Duration(3), source: helper);
                }
            }
        }
    }
}
