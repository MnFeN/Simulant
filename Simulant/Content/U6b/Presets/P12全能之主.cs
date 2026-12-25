using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal enum FlameRotation
    {
        [RandomEnum(Clockwise, Counterclockwise)]
        Random,
        Clockwise,
        Counterclockwise
    }

    [PhaseSelectionOrder(1.2)]
    internal sealed class P12全能之主 : U6bPreset
    {
        public override PhaseData Phase => Scene.P1;
        public override string Name => "P1-2 全能之主";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 25);
        public override string Description =>
            "为防止练习者误以为自己放错的圈没问题，假队友躲避黄圈逻辑没有写得很智能。请遵循交规，从脚下放圈，贴边返回，不要让自己的圈明显领先队友，以免误伤。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            PriorityOption(),
            NumberOption(),
            EqualGroupsOption(),
            Choice(nameof(Rotation), "火炎放射方向", FlameRotation.Random,
                (FlameRotation.Random, "随机"),
                (FlameRotation.Clockwise, "顺时针"),
                (FlameRotation.Counterclockwise, "逆时针")),
            Choice(nameof(ChaseFire), "人群跑法", false, (false, "火追人群"), (true, "人群追火"))
        };

        internal FlameRotation Rotation { get; set; }
        internal bool ChaseFire { get; set; }
        protected override int HelperCount => 32;

        /// <summary>MT 在正北调整首领朝向，其他队员到场中集合。</summary>
        internal override SimPosition InitialPartyPosition(int slot)
            => slot == 0 ? Center + Polar(9, π) : SimPosition.Ellipse(Center, 6);

        public override IReadOnlyList<ushort?> InitialMapEffects
        {
            get
            {
                var effects = Phase.MapEffectFlags.ToArray();
                effects[9] = 1; // 循环程序期间开启北侧隧道特效。
                return effects;
            }
        }

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            base.LoadSubPresetOptions(options);
            Rotation = FlameRotation.Random.ResolveRandom(Random);
            ChaseFire = options.Read(nameof(ChaseFire), false);
        }

        internal override SimTimeline BuildExercise()
        {
            var timeline = BuildMechanic();
            timeline.At(End, Complete, "全能之主结束");
            return timeline;
        }

        private const double End = 53.83;
        private static readonly int[] Tanks = { 0, 1 };

        private int[] _numbers;
        private int[][] _pairs;
        private double _firstFlame;
        private double _highSide;
        private int Turn => Rotation == FlameRotation.Clockwise ? -1 : 1;

        internal SimTimeline BuildMechanic()
        {
            (_numbers, _pairs) = DrawNumbers();
            var timeline = new SimTimeline();
            timeline.At(0.00, StartCast, "全能之主读条");
            timeline.At(5.00, AssignNumbers, "全能之主附加序号、跟踪导弹和大功率波动炮");
            timeline.At(5.46, ChangeModel, "欧米茄展开武器");
            timeline.Repeat(7.10, 2.00, 14, CastFlames, "火炎放射");
            timeline.At(7.10, MoveToSides, "根据首个扇形分组");
            timeline.At(9.10, PrepareFirstMissiles, "全队准备放第一轮黄圈");
            timeline.At(11.25, () => MoveParty(0), "开始绕场移动");
            timeline.Repeat(14.60, 2.00, 10, DropMissiles, "导弹命中P 记录落点");
            // 32.60 秒取最后一批黄圈，4 号仍和前三轮一样向场边移动，躲避这批黄圈和最后一次火炎放射。
            timeline.AtEach(Enumerable.Range(1, 11), step => DepartureTime(step, ChaseFire), MoveParty, _ => "绕场躲避导弹和火炎放射");
            timeline.At(37.25, Spread, "坦克去正北，其余队员分散");
            timeline.At(42.80, UseInvulnerability, "坦克使用无敌");

            var spreadTargets = Random.Shuffled(2, 3, 4, 5, 6, 7);
            var first = spreadTargets.Take(3).ToArray();
            var second = spreadTargets.Skip(3).ToArray();
            timeline.At(38.68, () => Mark(first), "第一轮分散点名");
            timeline.At(43.79, () => ResolveSpread(first, 1), "第一轮分散激光");
            timeline.At(47.72, () => Mark(second), "第二轮分散点名");
            timeline.At(52.83, () => ResolveSpread(second, 2), "第二轮分散激光");
            var tankHits = new[] { 43.79, 45.87, 47.95, 50.02, 52.10 };
            timeline.AtEach(Enumerable.Range(0, tankHits.Length), i => tankHits[i], ResolveTankBusters, i => $"第 {i + 1} 轮扩散波动炮");
            return timeline;
        }

        private void StartCast()
        {
            var boss = Scene.OmegaP1;
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            boss.Cast(Actions.全能之主);
            LogGroups("全能之主", _pairs);
            MoveAll(SimPosition.Ellipse(boss.Pos, 2), 5.00, 7.10);

            // 首个扇形相对欧米茄朝向偏转 30° 的整数倍。高优先级组取 105°～285° 一侧的安全方向（数据源：宝宝椅触发器）。
            _firstFlame = boss.Heading + Random.Next(6) * 30.Deg();
            _highSide = Mod(_firstFlame + 90.Deg(), π, 105.Deg());
        }

        private void AssignNumbers()
        {
            // 同轮先结算两侧的跟踪导弹，再结算两侧的波动炮，各自按高、低优先级依次施加。
            var slots = _pairs.SelectMany(pair => pair);
            foreach (var slot in slots)
            {
                var actor = Scene.Party[slot];
                var number = _numbers[slot];
                actor.SetStatus(Statuses.跟踪导弹P_分散[number].OnExpire(ResolveMissile));
                actor.SetStatus(Statuses.目标序号[number]);
            }
            foreach (var slot in slots)
                Scene.Party[slot].SetStatus(Statuses.大功率波动炮P_分摊[CannonRound(slot)].OnExpire(ResolveCannon));
        }

        /// <summary> 背部不断发射火箭的模型状态。 </summary>
        private void ChangeModel()
        {
            Scene.OmegaP1.SetModelState(5);
            Scene.OmegaP1.ActorControl(ActorControlCategory.SetAnimationState, 0, 1);
        }

        private void CastFlames(int wave)
        {
            var action = wave == 0 ? Actions.火炎放射_初始读条 : Actions.火炎放射_后续旋转;
            var angle = _firstFlame + Turn * wave * 30.Deg();
            for (var side = 0; side < 2; side++)
            {
                var heading = (float)Mod(angle + side * π, π2, -π);
                Scene.NextDummy(Scene.OmegaP1.Pos, heading).Cast(action, omenDelay: wave == 0 ? 0 : 2.00f)
                    .OnHit(hit => CheckAvoidance($"第 {wave + 1} 轮火炎放射", hit));
            }
        }

        private void DropMissiles(int wave)
        {
            // 同一轮八个圆同时取点，重合的落点仍分别结算。
            foreach (var member in Scene.Snapshot().Members)
                Scene.NextDummy(member.Position).CastUntargeted(Actions.导弹命中P_黄圈, new Vector3(member.Position, 0))
                    .OnHit(hit => CheckAvoidance($"第 {wave + 1} 轮 {Roles[member.Slot]} 脚下的导弹", hit));
        }

        private int SideIndex(int slot) => _pairs[_numbers[slot]][0] == slot ? 0 : 1;
        private double Side(int slot) => _highSide + SideIndex(slot) * π;

        private void MoveToSides()
        {
            var center = Scene.OmegaP1.Pos;
            MoveAll(slot => SimPosition.Ellipse(center + Polar(4, Side(slot)), 1.25f), 9.10, 9.10);
        }

        private void PrepareFirstMissiles()
        {
            // 确认旋转方向后，1 号在内侧偏转 45°，其余人同时向外走。
            var center = Scene.OmegaP1.Pos;
            var offset = Turn * (ChaseFire ? -45 : 45).Deg();
            MoveAll(slot => _numbers[slot] == 0
                ? SimPosition.Ellipse(center + Polar(4, Side(slot) + offset), 0.80f)
                : SimPosition.Ellipse(center + Polar(10, Side(slot)), 1.50f), 10.75, 11.25, urgent: true);
        }

        private void MoveParty(int step)
        {
            var center = Scene.OmegaP1.Pos;
            var arrive = 14.60 + 2.00 * step;
            var hold = step == 11 ? 37.25 : arrive + 2.00;
            MoveAll(slot => RunningPosition(center, Side(slot), Turn, ChaseFire, _numbers[slot], step),
                arrive, hold, urgent: true);
        }

        private void Mark(int[] targets)
        {
            foreach (var slot in targets)
                Icon(slot, 0x17);
        }

        private void ResolveSpread(int[] targets, int round)
        {
            foreach (var slot in targets)
                Scene.Run(AimedAt($"第 {round} 轮波动炮分散", Actions.波动炮P_六人激光, slot, slot));
        }

        private void UseInvulnerability()
        {
            foreach (var slot in Tanks)
                if (slot != Self)
                    Scene.Party[slot].UseInvulnerability();
        }

        private void CheckAvoidance(string name, ActionResult hit)
        {
            if (hit.Hits.Count == 0)
                return;
            Scene.Run(new AreaCheck(name, hit)
            {
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Failed = result => Report(result.DescribeFailure(name, Array.Empty<int>())
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result)
            });
        }

        private void ResolveMissile(SimActor holder)
        {
            var slot = Scene.Party.IndexOf(holder);
            var round = _numbers[slot];
            holder.RemoveStatus(Statuses.目标序号[round]);
            Scene.Run(new AreaCheck($"第 {round + 1} 轮跟踪导弹", Actions.跟踪导弹P_分散圆形, centerSlot: slot)
                .RequireSlots(slot).ReportTo(this, slot).FromDummy(Scene, holder, Scene.OmegaP1.Pos));
        }

        // 波动炮依次指向 3、4、1、2 号，由同侧未被跟踪导弹点名的三人分摊。
        private int CannonRound(int slot) => (_numbers[slot] + 2) % 4;

        private void ResolveCannon(SimActor holder)
        {
            var target = Scene.Party.IndexOf(holder);
            var round = CannonRound(target);
            var side = SideIndex(target);
            var group = _pairs.Select(pair => pair[side]).Where(slot => slot != _pairs[round][side]).ToArray();
            Scene.Run(AimedAt($"第 {round + 1} 轮大功率波动炮分摊", Actions.大功率波动炮P_分摊激光, target, group));
        }

        private AreaCheck AimedAt(string name, ActionDef action, int target, params int[] expected)
        {
            var origin = Scene.OmegaP1.Pos;
            return new AreaCheck(name, action, origin)
            {
                HeadingAtResolve = snapshot => (float)origin.HeadingTo(snapshot.Get(target).Position)
            }.RequireSlots(expected).ReportTo(this, target).FromDummy(Scene);
        }

        private void ResolveTankBusters(int round)
        {
            // 五轮都按判定时距欧米茄最远的两人引导。正北的两名坦克要用无敌同时承受两个扇形。
            var name = $"第 {round + 1} 轮扩散波动炮";
            var center = Scene.OmegaP1.Pos;
            var targets = Scene.Snapshot().Members.OrderByDescending(member => Vector2.DistanceSquared(member.Position, center))
                .Take(2).Select(member => member.Slot).ToArray();
            foreach (var slot in targets)
                Scene.Run(AimedAt(name, Actions.扩散波动炮P_扇形死刑, slot, Tanks));

            if (targets.Any(slot => slot >= 2))
                Fail(MechanicError.Fixed(name, Tanks, targets, "应由两名坦克站在最远处引导。"));
            var exposed = Tanks.Where(slot => !Scene.Party[slot].JudgementInvulnerable).ToArray();
            if (exposed.Length > 0)
                Fail(MechanicError.Rule(name, exposed, "坦克的无敌没有覆盖本次判定。").WithAttribution(exposed));
        }

        private void Spread()
        {
            var center = Scene.OmegaP1.Pos;
            
            // 突出玩家径向站位的错误：

            // 自己是坦克时，让随机 HD 站在 11.9 米处，自己进圈就会漏掉死刑。
            // 自己是治疗或 DPS 时，让随机 T 站在 12.1 米处，自己出圈就会引到死刑。
            var fixedSlot = Self < 2 ? Random.Next(2, 8) : Random.Next(2);

            // 从正南向两侧依次为近战、治疗、远程。远程向北偏 10° 就会压到死刑边缘，预留 0.5°。
            var angles = new[] { 180, 180, -63, 63, -21, 21, -105, 105 };
            foreach (var slot in AllSlots)
            {
                var tank = slot < 2;
                var radius = tank ? 14.50f : 10f;
                var radial = tank ? 1.25f : 1.90f;
                if (slot == fixedSlot)
                {
                    radius = tank ? 12.10f : 11.90f;
                    radial = 0;
                }

                var area = SimPosition.AnnularSector(center, radius, angles[slot].Deg(), radial, (tank ? 5 : 9.5).Deg());
                Move(slot, area, 42.80, End);
            }
        }

        internal static double DepartureTime(int step, bool chaseFire)
        {
            var drop = 14.60 + 2.00 * (step - 1);
            if (chaseFire)
                return step % 3 == 2 ? drop + 0.10 : drop;

            // 火追人群时只在场中放圈后稍等，避开火和对侧的黄圈。火边取点后全队立即出发。
            return step % 3 == 1 ? drop + 0.34 : drop;
        }

        internal static SimPosition RunningPosition(Vector2 center, double side, int turn, bool chaseFire, int number, int step)
        {
            // 每两秒转 30°。从本轮后方的火边开始，沿旋转方向量到各自的站位。
            var edge = side + turn * step * 30.Deg();
            var stage = step - 3 * number;
            switch (stage)
            {
                case 0:
                    // 和人群一起放完黄圈后，穿到场中放下一个。1 号直接从场中起步。
                    return chaseFire ? At(5.10, 76, 0.85f) : Sector(3.40f, 75, 1.30f, 11);
                case 1:
                    // 火追人群时贴前方火边放圈。人群追火时，在人群后方偏外侧分散。
                    return chaseFire ? At(18.45, 35, 0.80f) : At(11.75, 107, 1.30f);
                case 2:
                    // 向场边移动途中判定跟踪导弹，前三轮再从外侧绕回人群。
                    return chaseFire ? Sector(18.75f, 45.75, 0.55f, 1.75) : Sector(18.95f, 48, 0.50f, 3.50);
            }

            if (step % 3 == 1)
            {
                // 分摊激光指向点名者，点名者靠近人群中线，两侧队友可以更分散
                var angle = number == (step / 3 + 2) % 4 ? 1.50 : 4.50;
                return chaseFire ? Sector(12, 62, 1, angle) : Sector(12.25f, 11, 1.50f, angle);
            }

            if (chaseFire)
                return Sector(12, 60, 1.50f, 4);
            if (step % 3 == 0)
                return Sector(11.75f, 8.50, 1.50f, 4.50);

            // 下一轮要穿场的人靠内站，留出两秒内跑到场中的距离。
            return stage == -1 ? Sector(11.80f, 12, 0.90f, 4) : Sector(12.75f, 12, 1.75f, 5);

            SimPosition At(double radius, double degrees, float tolerance)
                => SimPosition.Ellipse(center + Polar(radius, edge + turn * degrees.Deg()), tolerance);

            SimPosition Sector(float radius, double degrees, float radial, double angular)
                => SimPosition.AnnularSector(center, radius, edge + turn * degrees.Deg(), radial, angular.Deg());
        }
    }
}
