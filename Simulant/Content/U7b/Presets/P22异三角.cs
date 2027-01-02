using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.Mechanics;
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
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(2.2)]
    internal sealed class P22异三角 : U7bPreset
    {
        internal enum Side
        {
            [RandomEnum(Left, Right)]
            Random,
            Left,
            Right
        }

        public override string Name => "P2-2 异三角";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 29);
        public override PhaseData Phase => Scene.P2_2;
        public override string Description => null;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Wing), "单翅膀", Side.Random,
                (Side.Random, "随机"), (Side.Left, "左刀"), (Side.Right, "右刀")),
            Choice(nameof(Clockwise), "双 T 寻找首轮三角的方向", false,
                (false, "从正北逆时针找第一个"), (true, "从正北顺时针找第一个")),
            Choice(nameof(MtNear), "双 T 远近分工", true,
                (true, "MT 近、ST 远"), (false, "ST 近、MT 远"))
        };

        public Side Wing { get; set; }
        public bool Clockwise { get; set; }
        public bool MtNear { get; set; } = true;

        private double _mtBusterHeading;

        // 第三轮九个爆点后紧接两次破坏之翼。
        protected override int HelperCount => 11;

        public override IReadOnlyList<ushort?> InitialMapEffects
        {
            get
            {
                var effects = Phase.MapEffectFlags.ToArray();
                effects[0x11] = 1;
                effects[0x12] = 1;
                return effects;
            }
        }

        protected override string FormatFailure(MechanicError error) => TimedFailure("异三角", error);

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Clockwise = options.Read(nameof(Clockwise), false);
            MtNear = options.Read(nameof(MtNear), true);
            Wing = Side.Random.ResolveRandom(Random);
        }

        protected override void OnStart()
        {
            Scene.PrepareForsakenCasters(cloneCount: 0);
            PositionParty(InitialPosition, Scene.Center);
            StartCombat(Scene.StartForsakenCombat, BeginExercise);
        }

        internal SimPosition InitialPosition(int slot)
            => slot < 2
                ? SimPosition.Ellipse(Scene.Center + new Vector2(0, -6), slot == 0 ? 1 : 1.5f)
                : SimPosition.Ellipse(Scene.Center, Scene.ForsakenCasters[0].Entity.HitboxRadius);

        private void BeginExercise()
        {
            Scene.ForsakenCasters[0].FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            BeginTimeline();
            PlayFromOrigin(BuildExercise());
        }

        private SimTimeline BuildExercise()
        {
            var timeline = BuildMechanic(_ => Complete());
            timeline.At(0, () => MoveAll(InitialPosition, (1.5, 4.8), 6.2), "双 T 在北侧保持首领面向");
            return timeline;
        }

        private void MoveForTwinArms()
        {
            var boss = Scene.ForsakenCasters[0];
            var radius = boss.Entity.HitboxRadius;
            var direction = UnitVector(_mtBusterHeading);
            var tanks = SimPosition.Ellipse(boss.Pos + direction * (radius + 2), 1);
            var party = SimPosition.Ellipse(boss.Pos - direction * (radius / 2), radius / 2);
            MoveAll(slot => slot < 2 ? tanks : party, (20.6, 26.6), 27.6, straight: true);
        }

        internal SimTimeline BuildMechanic(Action<CheckResult> succeeded = null)
        {
            var boss = Scene.ForsakenCasters[0];
            var timeline = new SimTimeline();

            // 外侧异三角的朝向固定，中心的左右随机（同 O8s）：
            //    ▶
            // ◀     ◀
            // ▶     ▶
            //    ◀
            var isCenterLeft = Random.Next(2) == 0;

            // 三角出现顺序完全随机：
            var outerDir6s = Random.Shuffled(0, 1, 2, 3, 4, 5);
            var firstDir6s = outerDir6s.Take(3).ToArray();
            var routes = Routes(firstDir6s, isCenterLeft, Clockwise, MtNear);

            // 外围六个三角分三批出现，场中与最后两个外围三角同时出现。
            timeline.At(0, () => boss.Cast(Actions.异三角_读条), "异三角读条");
            foreach (var dir6 in firstDir6s)
                timeline.At(3.99, 异三角.Build(this, dir6, isCenterLeft));
            timeline.At(5.84, AutoAttack, "第一次普攻");
            timeline.At(5.99, 异三角.Build(this, outerDir6s[3], isCenterLeft));
            timeline.At(6.14, () => CastSingleWing(boss), "破坏之翼单翼");
            timeline.At(7.99, 异三角.Build(this, null, isCenterLeft));
            foreach (var dir6 in outerDir6s.Skip(4))
                timeline.At(7.99, 异三角.Build(this, dir6, isCenterLeft));

            timeline.At(10.35, () => MoveAll(slot => routes[slot].Start, (12.2, 15.2), 17), "到首轮三角内侧待机");
            timeline.At(12.90, AutoAttack, "第二次普攻");
            timeline.At(13.19, FoldWings, "收起单翼");
            timeline.At(15.92, AutoAttack, "第三次普攻");
            timeline.At(16.32, () =>
            {
                boss.Cast(Actions.破坏之翼_双翼);
                boss.ActorControl(ActorControlCategory.SetAnimationState, 0, 3);
            }, "破坏之翼双翼");
            timeline.At(17, () => MoveAll(slot => routes[slot].End, (17, 19.5), 20.6, straight: true), "穿过首轮爆点，分开引导远近死刑");
            timeline.At(20.37, () => ResolveDoubleWing(boss), "破坏之翼远近死刑");
            timeline.At(20.60, MoveForTwinArms, "双 T 沿 MT 死刑方向集合");
            timeline.At(22.27, FoldWings, "收起双翼");
            timeline.At(22.27, () => 终末双腕.Cast(this, boss, succeeded), "终末双腕点名一仇");
            return timeline;

            void AutoAttack() => boss.Execute(Actions.AutoAttack_通用, boss.GetPartyEnmityOrder()[0]);
            void FoldWings() => boss.ActorControl(ActorControlCategory.SetAnimationState, 0, 0);
        }

        private void CastSingleWing(SimActor boss)
        {
            var left = Wing == Side.Left;
            var action = left ? Actions.破坏之翼_左 : Actions.破坏之翼_右;
            var name = left ? "破坏之翼（左翼）" : "破坏之翼（右翼）";
            var heading = boss.Heading;
            var center = boss.Pos;
            var sideHeading = heading + (left ? π / 2 : -π / 2);
            var side = UnitVector(sideHeading);
            // 80 × 40 米矩形沿本体面向展开，起点在身后 40 米、攻击侧 20 米。
            var origin = center - Polar(40, heading) + side * 20;
            var area = action.Area;
            boss.Cast(action, heading: heading, omenPosition: new Vector3(origin, 0)).OnHit(Resolve);
            boss.ActorControl(ActorControlCategory.SetAnimationState, 0, left ? 2u : 1u);
            MoveAll(Dodge, (8.2, 9.6), 10.4, straight: true);

            SimPosition Dodge(int slot)
            {
                var position = Scene.Party[slot].Pos;
                if (!area.Contains(position, origin, heading))
                    return position;

                // 保持前后位置，只横移到刀线外 0.5–1 米。
                var distance = Vector2.Dot(position - center, side);
                return SimPosition.Rectangle(position - side * (distance + 0.75f), 0.25f, 0, sideHeading);
            }

            void Resolve(ActionResult hit)
            {
                Scene.Run(new AreaCheck(name, hit)
                {
                    MaxPlayers = 0,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Failed = result => Report(result.DescribeFailure(name, Array.Empty<int>())
                        .WithAttribution(result.Participants.Select(member => member.Slot)), result)
                });
            }
        }

        private void ResolveDoubleWing(SimActor boss)
        {
            var snapshot = Scene.Snapshot();
            _mtBusterHeading = boss.Pos.HeadingTo(snapshot.Get(0).Position);
            // 同一批取距离序列的两端，即使全员等距也由两名不同的队员引导。
            var players = snapshot.Alive().Nearest(boss.Pos, 8);
            if (players.Count > 0)
                Hit("破坏之翼（最近）", players[0].Slot, MtNear ? 0 : 1);
            if (players.Count > 1)
                Hit("破坏之翼（最远）", players[players.Count - 1].Slot, MtNear ? 1 : 0);

            void Hit(string name, int target, int expected)
            {
                var check = new AreaCheck(name, Actions.破坏之翼_远近, centerSlot: target)
                {
                    Failed = result => Report(result.DescribeBaitFailure(name, expected, target), result)
                };
                Scene.Run(check.RequireSlots(expected).FromDummy(Scene, Scene.Party[target], new Vector2(100, 90), 0));
            }
        }

        /// <summary>从北起找首轮三角，双 T 取第一个，人群优先取与双 T 不相邻的第一个（分工与点位参考宝宝椅触发器）。</summary>
        internal static (SimPosition Start, SimPosition End)[] Routes(int[] firstDir6s, bool isCenterLeft, bool clockwise, bool mtNear)
        {
            var sorted = firstDir6s.OrderBy(dir6 => clockwise ? (6 - dir6) % 6 : dir6).ToArray();
            var tankDir6 = sorted[0];
            var partyDir6 = Adjacent(sorted[1]) ? sorted[2] : sorted[1];
            // 首轮正北、西北、东北全亮时，人群去场中三角尖端的反侧。
            if (Adjacent(partyDir6))
                partyDir6 = isCenterLeft ? 5 : 1;
            return AllSlots.Select(Route).ToArray();

            bool Adjacent(int dir6) => Math.Abs(dir6 - tankDir6) == 1 || Math.Abs(dir6 - tankDir6) == 5;

            (SimPosition, SimPosition) Route(int slot)
            {
                // 面向目标三角，偏向侧的邻位也在第一轮时，两块安全区相通。
                var dir6 = slot < 2 ? tankDir6 : partyDir6;
                var left = (dir6 % 2 == 0) == isCenterLeft;
                var wide = firstDir6s.Contains((dir6 + (left ? 1 : 5)) % 6);
                // 半径 2 米的起跑区贴近首轮爆点。小区向反侧偏 0.7 米，给近 T 直穿时留出二炸余量。
                var start = wide ? Point(1.15f, 2, 2) : Point(-0.7f, 1.9f, 2);
                // 人群最远距场中约 17.01 米，远 T 最近距场中 17.25 米。
                if (slot >= 2)
                    return (start, wide ? Point(7.50f, 13, 2) : Point(0, 15, 2));
                if (slot == (mtNear ? 0 : 1))
                    return (start, wide ? Point(4, 7, 1) : Point(2.6f, 9.5f, 1));
                return (start, wide ? Point(9.25f, 16, 1) : Point(0, 18.25f, 1));

                SimPosition Point(float x, float y, float radius)
                    => SimPosition.Ellipse(Scene.Center + new Vector2(left ? -x : x, -y).RotateDir(dir6, 6), radius);
            }
        }
    }
}
