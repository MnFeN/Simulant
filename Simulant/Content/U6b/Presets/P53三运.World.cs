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
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;
using Monitor = Simulant.Content.U6b.Presets.P32屏幕探测.Monitor;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P53三运
    {
        private readonly (int Far, int Near)[] _holders = new (int, int)[2];
        private readonly int[][] _worldGroups = new int[2][];
        private SimTether[] _lines;

        /// <summary>单练模拟前两传的十二层潜能量，连续练习保留队员实有层数。</summary>
        protected override void SeedEnergy()
        {
            if (!ThirdMark.HasValue && !FourthMark.HasValue)
            {
                var order = Random.Shuffled(AllSlots);
                for (var i = 0; i < 8; i++)
                    SetEnergy(order[i], i < 4 ? 2 : 1);
                return;
            }

            // 先安排指定的那一轮，另一轮避开重复的锁链和禁止。两轮共四名禁止各少接一次世界。
            var first = ThirdMark.HasValue ? 0 : 1;
            _worldGroups[first] = PracticeWorldGroup(ThirdMark ?? FourthMark);
            _worldGroups[1 - first] = PracticeWorldGroup(first == 0 ? FourthMark : ThirdMark, _worldGroups[first]);
            foreach (var slot in AllSlots)
                SetEnergy(slot, _worldGroups.Any(group => group[2] == slot || group[3] == slot) ? 2 : 1);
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
            timeline.At(56.4, ResolveLines, "四传冲击波");
            timeline.At(58, () => ClearNumbers(1), "二号目标消失");
            timeline.At(58.1, () => ResolveJumps(1), "四传远近世界");
            timeline.At(59.5, () => _beetle.PlayTimeline(7737), "欧米茄分身退场");
            timeline.At(60.7, ClearEnergyGroup, "清除四传头标");
            timeline.At(61.7, () => _beetle.Despawn(), "回收欧米茄分身");
        }

        /// <summary>一次抽出四名不同的世界持有者，一号在三传结算，二号在四传结算。</summary>
        private void MarkWorlds()
        {
            if (_worldGroups[0] == null)
            {
                var draws = Random.Shuffled(AllSlots);
                _holders[0] = (draws[0], draws[1]);
                _holders[1] = (draws[2], draws[3]);
            }
            else
            {
                for (var i = 0; i < 2; i++)
                    _holders[i] = (_worldGroups[i][0], _worldGroups[i][1]);
            }

            for (var i = 0; i < 2; i++)
            {
                var (far, near) = _holders[i];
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

        /// <summary>三传给二号世界持有者预留一层，优先让预计满层者引导屏幕。四传按实际层数选接线人。</summary>
        private void AssignWorld(int round)
        {
            var (far, near) = _holders[round];
            _worldGroups[round] = _worldGroups[round] ?? DrawWorldGroup(far, near, Priority);
            MarkEnergyGroup(_worldGroups[round]);

            int Priority(int slot)
            {
                var stacks = Energy(slot);
                if (round == 0 && stacks == 2 && (slot == _holders[1].Far || slot == _holders[1].Near))
                    return 3;
                return stacks;
            }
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

        /// <summary>三传以屏幕侧为北，四传以分身为北。各点位包含宝宝椅对应的标记点。</summary>
        private static SimPosition WorldSpot(int round, int index, int dir4)
        {
            // 四传两名禁止贴近场边，仍须比攻击 2 更靠近锁链 1，避免抢走远世界首跳。
            switch (index)
            {
                case 0:
                    return Sector(7.8f, -80.5, 1.8f, 5);
                case 2:
                case 3:
                    // 禁止 1、2 在三传各吃一个 7 米屏幕，四传拉开两个 15 米冲击波。
                    var side = index == 2 ? -1 : 1;
                    return round == 0 ? Sector(13.5f, side * 150, 3.3f, 9) : Sector(18.25f, side * 150.5, 0.85f, 3.25);
                case 4:
                    return Sector(19, -82, 0.8f, 7);
                case 5:
                    return Sector(19.25f, 82, 0.55f, 6.5);
                default:
                    return NearWorldSpot(index, dir4.Dir4ToRad());
            }

            // 相对南为 0°，正角向相对东偏转。
            SimPosition Sector(float radius, double angle, float radialTolerance, double angleTolerance)
                => SimPosition.AnnularSector(Center, radius, StepToRad(dir4, 4) + angle.Deg(), radialTolerance, angleTolerance.Deg());
        }

        private void StartFourthWorld()
        {
            _worldGroups[1] = ReadEnergyGroup() ?? _worldGroups[1];
            var group = _worldGroups[1];
            var anchor = _beetle.Pos;
            var inward = anchor.HeadingTo(Center);
            for (var i = 0; i < 8; i++)
            {
                if (i == 2 || i == 3)
                {
                    // 发线前先分左右靠近分身，避免两人挤在同一个接线点。
                    var angle = inward + (i == 2 ? -25 : 25).Deg();
                    Move(group[i], SimPosition.AnnularSector(anchor, 10, angle, 0.6f, 4.Deg()), 44.15, 44.15, urgent: true);
                }
                else
                    MoveViaInside(group[i], WorldSpot(1, i, _beetleDir4), (46.8, 50.5), 60.5);
            }
        }

        /// <summary>先随机连两名不同队员，禁止 1、2 须实际接线。两根线在结算前都能再次转移。</summary>
        private void ConnectLines()
        {
            _lines = DrawLivingSlots(2)
                .Select(slot => Scene.Party[slot].TetherTo(_beetle, 89).AllowPickup(TetherEnd.Source))
                .ToArray();
            if (_lines.Length < 2)
                return;
            FollowLine(2);
            FollowLine(3);
        }

        /// <summary>禁止 1 接左线，禁止 2 接右线。拿到任意一根就直接拉开，线被接走时重新找空线。</summary>
        private void FollowLine(int index)
        {
            var group = _worldGroups[1];
            if (group[index] == Self)
                return;

            var actor = Scene.Party[group[index]];
            var partner = Scene.Party[group[index ^ 1]];
            var left = index == 2;
            var anchor = _beetle.Pos;
            var inward = anchor.HeadingTo(Center);
            var destination = WorldSpot(1, index, _beetleDir4);
            actor.FollowForMechanic(Target, TimelineOrigin + 60.5);

            SimPosition Target()
            {
                var a = _lines[0].Source;
                var b = _lines[1].Source;
                if (a == actor || b == actor)
                    return destination;

                var first = inward.RelAngleTo(anchor.HeadingTo(a.Pos));
                var second = inward.RelAngleTo(anchor.HeadingTo(b.Pos));
                double angle;
                if (a == partner)
                    angle = second;
                else if (b == partner)
                    angle = first;
                else
                    angle = left ? Math.Min(first, second) : Math.Max(first, second);

                // 各向外侧偏 1～4 度，横向偏移不超过 0.74 米。短线贴边时限制方向，
                // 距分身 10.6 米、偏离场中方向 73.5 度的最外角仍在电网内。
                var turn = angle + (left ? -2.5 : 2.5).Deg();
                turn = Math.Max(-72.Deg(), Math.Min(72.Deg(), turn));
                return SimPosition.AnnularSector(anchor, 10, inward + turn, 0.6f, 1.5.Deg());
            }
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
