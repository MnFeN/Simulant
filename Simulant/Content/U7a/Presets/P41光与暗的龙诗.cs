using Simulant.Content.U7a.Abilities;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game.Data;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    internal enum DarklitSolution
    {
        RopeTHMR, RopeHTMR, RopeHTRM
    }

    internal enum DiagonalSwap
    {
        Main, Anti
    }

    internal enum SideSwap
    {
        Left, Right
    }

    internal enum SomberDanceBait
    {
        MTInvulnerable, STInvulnerable, MTThenST, STThenMT
    }

    internal enum DarklitDebuff
    {
        // 连线、无线各四人，其中各一人带水；按实际人数分布随机自身点名。
        [RandomEnum(ChainWater, Chain, Chain, Chain, ProteanWater, Protean, Protean, Protean)]
        Random,
        ChainWater, Chain, ProteanWater, Protean
    }

    internal enum WingSide
    {
        [RandomEnum(Left, Right)]
        Random,
        Left, Right
    }

    internal enum RopeShape
    {
        Butterfly, Square, Hourglass
    }

    [PhaseSelectionOrder(4.1)]
    internal sealed class P41光与暗的龙诗 : U7aPreset
    {
        public override string Name => "P4-1 光与暗的龙诗";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 16);
        public override PhaseData Phase => Scene.P4;
        public override string Description => "处理光之锁、双塔、近点扇形、碎灵一击、半场刀与分摊，再引导先远后近的真夜舞蹈。坦克可用 /e sim ac 无敌，或使用本职业无敌的快捷栏按键。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<DarklitSolution>(nameof(Solution), "攻略解法", DarklitSolution.RopeTHMR, new Map<DarklitSolution>
            {
                [DarklitSolution.RopeTHMR] = "国服翻绳（MT ST H1 H2 | D1-4）",
                [DarklitSolution.RopeHTMR] = "日服翻绳（H1 H2 MT ST | D1-4）",
                [DarklitSolution.RopeHTRM] = "美服翻绳（H1 H2 MT ST | D3 D4 D1 D2）"
            }),
            new ComboBoxOption<DiagonalSwap>(nameof(HourglassSwap), "沙漏换位", DiagonalSwap.Anti, new Map<DiagonalSwap>
            {
                [DiagonalSwap.Main] = "主斜向（左上↔右下）", [DiagonalSwap.Anti] = "副斜向（右上↔左下）国/日/美服"
            }),
            new ComboBoxOption<SideSwap>(nameof(SquareSwap), "方形换位", SideSwap.Left, new Map<SideSwap>
            {
                [SideSwap.Left] = "左侧（左上↔左下）国服", [SideSwap.Right] = "右侧（右上↔右下）美/日"
            }),
            new ComboBoxOption<SomberDanceBait>(nameof(TankBait), "死刑跳跃引导", SomberDanceBait.MTInvulnerable, new Map<SomberDanceBait>
            {
                [SomberDanceBait.MTInvulnerable] = "MT 无敌两次", [SomberDanceBait.STInvulnerable] = "ST 无敌两次",
                [SomberDanceBait.MTThenST] = "MT → ST", [SomberDanceBait.STThenMT] = "ST → MT"
            }),
            new ComboBoxOption<DarklitDebuff>(nameof(Initial), "初始点名", DarklitDebuff.Random, new Map<DarklitDebuff>
            {
                [DarklitDebuff.Random] = "全随机", [DarklitDebuff.ChainWater] = "连线 + 水分摊", [DarklitDebuff.Chain] = "连线，无水分摊",
                [DarklitDebuff.ProteanWater] = "无连线 + 水分摊", [DarklitDebuff.Protean] = "无连线，无水分摊"
            }),
            new ComboBoxOption<WingSide>(nameof(Wing), "神圣之翼", WingSide.Random, new Map<WingSide>
            {
                [WingSide.Random] = "随机", [WingSide.Left] = "左侧刀（右侧安全）", [WingSide.Right] = "右侧刀（左侧安全）"
            }),
            U7aExerciseOptions.FastOpeningOption()
        };

        [SimOption] public DarklitSolution Solution { get; set; }
        [SimOption] public DiagonalSwap HourglassSwap { get; set; }
        [SimOption] public SideSwap SquareSwap { get; set; }
        [SimOption] public SomberDanceBait TankBait { get; set; }
        [SimOption] public DarklitDebuff Initial { get; set; }
        [SimOption] public WingSide Wing { get; set; }
        [SimOption] public bool FastOpening { get; set; }
        protected override bool IsP4 => true;
        protected override void PrepareBosses(Action<SimActor> ready) => scene.PrepareDarklit(ready);
        protected override double OpeningAdvance => FastOpening ? 3.7 : 0;
        private int _firstHit = -1;
        private const int TowerPlayers = 2;
        private static readonly ActionArea TowerArea = ActionArea.Circle(4);
        private readonly int[] _towerStates = { -1, -1 };

        protected override void PrepareExercise() => AssignPositions(Self, Initial, Solution, HourglassSwap,
            SquareSwap, TankBait, Wing, Random);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                scene.EntityManager.SetSecondaryBossEnmity(scene.Oracle);
                scene.Oracle.FaceNetwork(0);
                scene.Shiva.FaceNetwork(πf);
                scene.Oracle.Entity.SetNetworkTarget(scene.Oracle.Entity);
                scene.Shiva.Entity.SetNetworkTarget(scene.Shiva.Entity);
                scene.Oracle.Cast(ActionId.光与暗的龙诗_暗, target: scene.Oracle, castTime: FastOpening ? 1 : 4.7f);
                scene.Shiva.Cast(ActionId.光与暗的龙诗_光, target: scene.Shiva, castTime: FastOpening ? 1 : 4.7f);
                foreach (var slot in Waters)
                    Icon(slot, 62);
                MoveAll(InitialPosition, 5.4, 5.8);
            }, "光与暗的龙诗双读条");
            timeline.At(5, () =>
            {
                foreach (var slot in Waters)
                    ApplyDelayedDarkWater(slot, 19.1f, 14.015f);
            }, "给予两组延迟水分摊");
            timeline.At(5.79, () =>
            {
                for (var i = 0; i < 8; i++)
                    Status(i, StatusId.过量光, 600, 3);
                Tethers(110);
                MoveAll(TowerOrBait, 14.9, 17.15);
            }, "光之锁连线、换位与双塔");
            timeline.At(8.06, () =>
            {
                scene.PlayMapEffect(0x2A, 2);
                scene.PlayMapEffect(0x2B, 2);
                scene.PlayMapEffect(0x2C, 1);
                scene.PlayMapEffect(0x2D, 1);
                RefreshTowerPreview();
            }, "双塔与光之波动场地预兆");
            timeline.At(16.1, () =>
            {
                scene.PlayMapEffect(0x2A, 8);
                scene.PlayMapEffect(0x2B, 8);
            }, "双塔场地预兆结束");
            timeline.At(8.13, () => scene.Shiva.Cast(ActionId.光之波动_双塔读条, target: scene.Shiva, castTime: 7.7f), "光之波动读条与双塔预兆");
            timeline.At(12.76, () => Tethers(111), "转为无尽光之束缚");
            timeline.At(16.2, ResolveTowers, "南北双人塔判定");
            timeline.At(16.2, () => scene.Oracle.Cast(ActionId.碎灵一击_读条, executeOnFinish: false), "碎灵一击读条");
            timeline.At(17.04, ResolveProteans, "四近点光之波动判定");
            timeline.At(17.15, () => MoveAll(Spread, 19.15, 20.55, true), "后退分散，避开北侧水晶");
            timeline.At(19.015, () =>
            {
                foreach (var slot in Waters)
                    ShowDarkWaterStackMarker(slot);
            }, "黑暗狂水分摊标记");
            timeline.At(19.3, () =>
            {
                scene.Shiva.Cast(WingAction, omenPosition: new Vector3(WingOrigin, 0),
                    omenHeading: πf, castTime: 4.7f, executeOnFinish: false);
            }, "希瓦神圣之翼半场刀");
            timeline.At(19.2, () => scene.Oracle.ExecuteActionEffect(ActionId.碎灵一击_读条, scene.Oracle), "碎灵一击读条结束演出");
            timeline.At(19.47, () => ResolveSpiritTaker(scene.Oracle), "碎灵一击锁定与跳跃");
            timeline.At(20.55, () =>
            {
                var safeDistance = scene.Crystal.HitboxRadius + GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Action>().GetRow((uint)ActionId.黑暗狂水_分摊).EffectRange;
                MoveAll(slot => Stack(slot, scene.Crystal.Pos, safeDistance), 23.55, 24.3, true);
            }, "穿到安全半场，南北四人分摊");
            timeline.At(22.35, () => scene.Oracle.Cast(ActionId.真夜舞蹈_读条, castTime: 4.7f, executeOnFinish: false), "真夜舞蹈读条");
            timeline.At(24.12, () =>
            {
                foreach (var target in Waters)
                    scene.Run(DarkWaterStack(Roles[target] + "的黑暗狂水", target, Group(Quadrants[target])));
            }, "两组黑暗狂水判定");
            timeline.At(24.2, () =>
            {
                var wing = Avoid("神圣之翼", WingAction, WingOrigin,
                    area: ActionArea.FromAction(WingAction), heading: πf);
                wing.Visual = result => scene.Shiva.ExecuteActionEffect(WingAction, scene.Shiva, πf, result.HitActors);
                scene.Run(wing);
            }, "半场刀判定");
            timeline.At(24.35, () => MoveAll(FirstBait, 27.25, 27.9, true), "指定坦克引导最远死刑");
            timeline.At(26.3, () =>
            {
                if (NeedsInvulnerability && FirstTank != Self)
                    scene.EntityManager.UseInvulnerability(scene.Party[FirstTank]);
            }, "假坦克开启本职业无敌");
            timeline.At(27.3, () =>
            {
                foreach (var slot in Cycle)
                {
                    scene.Party[slot].CancelTether();
                    ClearStatus(slot, StatusId.光之束缚);
                }
                for (var slot = 0; slot < 8; slot++)
                    ClearStatus(slot, StatusId.过量光);
            }, "光之锁解除");
            timeline.At(27.27, () => scene.Oracle.ExecuteActionEffect(ActionId.真夜舞蹈_读条, scene.Oracle), "真夜舞蹈读条结束演出");
            timeline.At(27.78, () => ResolveDance(false), "真夜舞蹈最远死刑");
            timeline.At(31.02, () => ResolveDance(true), "真夜舞蹈最近死刑");
            timeline.At(33, Complete, "完成光与暗的龙诗练习");
            return timeline;
        }

        private void RefreshTowerPreview()
        {
            if (Now >= 16.1)
                return;
            var snapshot = PartySnapshot.Capture(scene.Party);
            for (var tower = 0; tower < 2; tower++)
            {
                var state = snapshot.InArea(TowerArea, Tower(tower)).Count == TowerPlayers ? 0x80 : 0x20;
                if (_towerStates[tower] != state)
                {
                    scene.PlayMapEffect((uint)(0x2A + tower), (ushort)state);
                    _towerStates[tower] = state;
                }
            }
            Scheduler.ScheduleAfter(0.1, RefreshTowerPreview, "更新双人塔人数提示");
        }

        private void Tethers(uint id)
        {
            for (var index = 0; index < 4; index++)
            {
                var slot = Cycle[index];
                scene.Party[slot].CancelTether();
                if (id == 111)
                    ClearStatus(slot, StatusId.光之锁);
                Status(slot, id == 110 ? StatusId.光之锁 : StatusId.光之束缚, id == 110 ? 7 : 14.6f);
                scene.Party[slot].TetherTo(scene.Party[Cycle[(index + 1) % 4]], id);
            }
        }

        private void ResolveTowers()
        {
            var towers = new List<SimMechanic>();
            for (var half = 0; half < 2; half++)
            {
                var expected = Soakers.Skip(half * TowerPlayers).Take(TowerPlayers).ToArray();
                var point = Tower(half);
                var helper = half;
                towers.Add(new AreaMechanic(half == 0 ? "北侧双人塔" : "南侧双人塔", TowerArea, point)
                {
                    RequiredPlayers = TowerPlayers,
                    Check = members => members.Any(p => !Cycle.Contains(p.Slot)) ? "无连线玩家不应踩塔。" : null,
                    Visual = result => scene.PointEffect(helper, ActionId.侵蚀光, point, hitTargets: result.HitActors),
                    Failed = result => Report(result.DescribeFailure("双人塔", expected)
                        .WithAttribution(expected.Contains(Self) != result.Participants.Any(p => p.Slot == Self)
                            ? new[] { Self } : Array.Empty<int>()), result)
                });
            }
            scene.Run(towers);
        }

        private void ResolveProteans()
        {
            var snapshot = PartySnapshot.Capture(scene.Party);
            var mechanics = new List<SimMechanic>();
            foreach (var target in snapshot.Nearest(Center, 4))
            {
                var heading = (float)Center.HeadingTo(target.Position);
                var bait = Avoid(Roles[target.Slot] + "引导的光之波动", ActionId.光之波动_引导, Center, target.Slot,
                    ActionArea.Cone(60, 60), heading);
                bait.LockedSnapshot = snapshot;
                bait.MaxPlayers = 1;
                bait.Check = _ => Cycle.Contains(target.Slot) ? "连线玩家不应引导光之波动。" : null;
                bait.Failed = result => Report(result.DescribeFailure("光之波动扇形", new[] { target.Slot }, target.Slot)
                    .WithAttribution(target.Slot == Self || result.Participants.Any(p => p.Slot == Self)
                        ? new[] { Self } : Array.Empty<int>(), "可能是自身站歪了"), result);
                mechanics.Add(bait);
            }
            scene.Run(mechanics);
        }

        private void ResolveDance(bool second)
        {
            var snapshot = PartySnapshot.Capture(scene.Party);
            var target = second ? snapshot.Nearest(scene.Oracle.Pos).Value.Slot :
                snapshot.Members.OrderByDescending(p => Vector2.DistanceSquared(p.Position, scene.Oracle.Pos)).First().Slot;
            var expected = second ? SecondTank : FirstTank;
            var targetPosition = snapshot.Get(target).Position;
            var landing = JumpLanding(scene.Oracle, targetPosition);
            var heading = (float)scene.Oracle.Pos.HeadingTo(targetPosition);
            var invulnerable = scene.Party[target].JudgementInvulnerable;
            var mechanic = Spread(second ? "真夜舞蹈最近死刑" : "真夜舞蹈最远死刑", target,
                second ? ActionId.真夜舞蹈_最近 : ActionId.真夜舞蹈_最远, false);
            mechanic.LockedSnapshot = snapshot;
            mechanic.Check = _ => target != expected ? "未由约定坦克引导跳跃。" :
                second && target == _firstHit && !invulnerable ? "连续承受两次死刑，需要本职业无敌。" : null;
            mechanic.Visual = result =>
            {
                scene.Oracle.ActorMove(scene.Oracle.Entity.Pos3D, heading, 0);
                scene.Oracle.ExecuteActionEffect(second ? ActionId.真夜舞蹈_最近 : ActionId.真夜舞蹈_最远, scene.Party[target], heading, result.HitActors);
                // 真夜舞蹈波及队员时，模拟沿用碎灵一击的击退距离和速度。
                SimKnockback.Resolve(Scheduler, result.HitActors, KnockbackEffect.RadialFromRow(targetPosition, SpiritTakerKnockbackRow),
                    movementAt: Scheduler.ElapsedSeconds + 1.05, exclude: scene.Party[target],
                    beforeMovement: () => scene.Oracle.ActorMove(new Vector3(landing, 0), heading, 0), name: "真夜舞蹈落点与击退");
                Status(target, StatusId.暗属性耐性大幅降低, 10);
                if (!second)
                    _firstHit = target;
            };
            mechanic.Failed = result => Report(result.DescribeFailure(mechanic.Name, new[] { expected }, target)
                .WithAttribution(target == Self || expected == Self || result.Participants.Any(p => p.Slot == Self)
                    ? new[] { Self } : Array.Empty<int>(), "自身引导位置或无敌时机不正确"), result);
            scene.Run(ProtectCrystal(mechanic, target));
            if (!second)
                MoveAll(slot => SecondBait(slot, landing), 30.3, 31.2, true);
        }

        internal int[] Cycle;
        internal int[] Waters;
        // 均按左上、右上、左下、右下排列。
        internal int[] Soakers;
        internal int[] Baiters;
        internal readonly int[] Quadrants = new int[8];
        internal int[] Priority;
        internal int FirstTank;
        internal int SecondTank;
        internal bool NeedsInvulnerability;
        internal bool RightSafe;
        internal RopeShape Shape;
        private int[] _lineup;
        internal ActionId WingAction => RightSafe ? ActionId.神圣之翼_左 : ActionId.神圣之翼_右;
        // 半场刀读条包中的技能坐标；希瓦本体始终留在场中。
        internal Vector2 WingOrigin => Center + new Vector2(RightSafe ? -20 : 20, 40);

        internal void AssignPositions(int self, DarklitDebuff initial, DarklitSolution solution, DiagonalSwap diagonal,
            SideSwap side, SomberDanceBait tanks, WingSide wing, Random random)
        {
            initial = initial.ResolveRandom(random);
            var chained = initial == DarklitDebuff.Chain || initial == DarklitDebuff.ChainWater;
            var water = initial == DarklitDebuff.ChainWater || initial == DarklitDebuff.ProteanWater;
            int[] Pick(int start, int count, int take)
            {
                var candidates = Enumerable.Range(start, count).Where(i => i != self).OrderBy(_ => random.Next()).ToList();
                if (chained && self >= start && self < start + count)
                    candidates.Insert(0, self);
                return candidates.Take(take).ToArray();
            }
            // 连线固定一坦、一奶、两名输出；分摊各点一名连线和无连线玩家。
            Cycle = Pick(0, 2, 1).Concat(Pick(2, 2, 1)).Concat(Pick(4, 4, 2)).OrderBy(_ => random.Next()).ToArray();
            var unchained = Enumerable.Range(0, 8).Where(i => !Cycle.Contains(i)).ToArray();
            Waters = new[]
            {
                chained && water ? self : Cycle.Where(i => i != self).OrderBy(_ => random.Next()).First(),
                !chained && water ? self : unchained.Where(i => i != self).OrderBy(_ => random.Next()).First()
            };
            Priority = solution == DarklitSolution.RopeHTMR ? new[] { 2, 3, 0, 1, 4, 5, 6, 7 } :
                solution == DarklitSolution.RopeHTRM ? new[] { 2, 3, 0, 1, 6, 7, 4, 5 } : Enumerable.Range(0, 8).ToArray();
            _lineup = Enumerable.Range(0, 8).OrderBy(i => Priority[i]).ToArray();
            var anchor = Cycle.OrderBy(i => Priority[i]).First();
            var offset = Array.IndexOf(Cycle, anchor);
            var ring = Enumerable.Range(0, 4).Select(i => Cycle[(offset + i) % 4]).ToArray();
            if (Priority[ring[1]] > Priority[ring[3]])
                ring = new[] { ring[0], ring[3], ring[2], ring[1] };
            Shape = Priority[ring[1]] > Priority[ring[2]] ? RopeShape.Butterfly :
                Priority[ring[2]] > Priority[ring[3]] ? RopeShape.Square : RopeShape.Hourglass;
            int[] mapping;
            if (Shape == RopeShape.Butterfly)
                mapping = new[] { 0, 2, 1, 3 };
            else if (Shape == RopeShape.Square)
                mapping = side == SideSwap.Left ? new[] { 3, 1, 0, 2 } : new[] { 0, 2, 3, 1 };
            else
                mapping = diagonal == DiagonalSwap.Main ? new[] { 3, 1, 2, 0 } : new[] { 0, 2, 1, 3 };
            Soakers = mapping.Select(i => ring[i]).ToArray();
            Baiters = _lineup.Where(i => !Cycle.Contains(i)).ToArray();
            var waterQuadrant = Array.IndexOf(Baiters, Waters[1]);
            if ((Array.IndexOf(Soakers, Waters[0]) < 2) == (waterQuadrant < 2))
                (Baiters[waterQuadrant], Baiters[waterQuadrant ^ 2]) = (Baiters[waterQuadrant ^ 2], Baiters[waterQuadrant]);
            for (var i = 0; i < 4; i++)
            {
                Quadrants[Soakers[i]] = i;
                Quadrants[Baiters[i]] = i;
            }
            FirstTank = tanks == SomberDanceBait.STInvulnerable || tanks == SomberDanceBait.STThenMT ? 1 : 0;
            SecondTank = tanks == SomberDanceBait.MTThenST ? 1 : tanks == SomberDanceBait.STThenMT ? 0 : FirstTank;
            NeedsInvulnerability = FirstTank == SecondTank;
            RightSafe = wing.ResolveRandom(random) == WingSide.Left;
        }

        internal int[] Group(int quadrant) => Enumerable.Range(0, 8).Where(i => Quadrants[i] / 2 == quadrant / 2).ToArray();
        internal Vector2 Tower(int northSouth) => Center + new Vector2(0, northSouth == 0 ? -8 : 8);
        internal SimPosition InitialPosition(int slot)
        {
            var index = Array.IndexOf(_lineup, slot);
            return SimPosition.Ellipse(Center + new Vector2((index % 4 - 1.5f) * 2.5f, index < 4 ? -5 : 5), 0.5f);
        }

        internal SimPosition TowerOrBait(int slot)
        {
            var quadrant = Quadrants[slot];
            var signX = quadrant % 2 == 0 ? -1 : 1;
            var signY = quadrant < 2 ? -1 : 1;
            return SimPosition.Ellipse(Center + (Cycle.Contains(slot) ? new Vector2(signX * 2, signY * 10)
                : new Vector2(signX * 4.53154f, signY * 2.11309f)), Cycle.Contains(slot) ? 0.45f : 0.12f);
        }

        internal SimPosition Spread(int slot)
        {
            var q = Quadrants[slot];
            var x = (q % 2 == 0 ? -1 : 1) * (Cycle.Contains(slot) ? 3.4f : 8.2f);
            var y = (q < 2 ? -1 : 1) * (Cycle.Contains(slot) ? q < 2 ? 7.1f : 8.2f : 3.4f);
            return SimPosition.Ellipse(Center + new Vector2(x, y), 0.25f);
        }

        internal SimPosition Stack(int slot, Vector2 crystal, float safeDistance)
        {
            if (Quadrants[slot] >= 2)
                return SimPosition.Ellipse(Center + new Vector2(RightSafe ? 2.5f : -2.5f, 9), 2);

            // 北侧点名者必须比队友更靠场中；跟着队友站位会使分摊波及水晶。
            var targeted = Waters.Contains(slot);
            return SimPosition.AnnularSector(crystal, safeDistance + (targeted ? 1.05f : -1),
                (RightSafe ? 15 : -15).Deg(), targeted ? 0.95f : 1, (targeted ? 5 : 13).Deg());
        }
        internal SimPosition FirstBait(int slot) => SimPosition.Ellipse(Center +
            (slot == FirstTank ? new Vector2(RightSafe ? 15 : -15, 11) : new Vector2(RightSafe ? 2 : -2, 0)), 0.45f);
        internal SimPosition SecondBait(int slot, Vector2 landing) => SimPosition.Ellipse(
            slot == SecondTank ? landing + Vector2.Normalize(Center - landing) * 1.5f : Center, slot == SecondTank ? 0.3f : 1.1f);
    }
}
