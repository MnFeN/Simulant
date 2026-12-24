using Simulant.Content.U7a.Abilities;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(4.1)]
    internal sealed class P41光与暗的龙诗 : SimPresetBase
    {
        public override int TerritoryId => 1238;
        public override string Name => "P4-1 光与暗的龙诗";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 16);
        public override PhaseData Phase => U7a.P4;
        public override int Level => 100;
        public override Type SimLogicType => typeof(DarklitLogic);
        public override WaymarkLayout Waymarks => U7a.Waymarks;
        public override string Description => "处理光之锁、双塔、近点扇形、碎灵一击、半场刀与分摊，再引导先远后近的真夜舞蹈。坦克可用 /e sim ac 无敌，或使用本职业无敌的快捷栏按键。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player(),
            new ComboBoxOption<DarklitSolution>(nameof(DarklitLogic.Solution), "攻略解法", DarklitSolution.RopeTHMR, new Map<DarklitSolution>
            {
                [DarklitSolution.RopeTHMR] = "国服翻绳（MT ST H1 H2 | D1-4）",
                [DarklitSolution.RopeHTMR] = "日服翻绳（H1 H2 MT ST | D1-4）",
                [DarklitSolution.RopeHTRM] = "美服翻绳（H1 H2 MT ST | D3 D4 D1 D2）"
            }),
            new ComboBoxOption<DiagonalSwap>(nameof(DarklitLogic.HourglassSwap), "沙漏换位", DiagonalSwap.Anti, new Map<DiagonalSwap>
            {
                [DiagonalSwap.Main] = "主斜向（左上↔右下）", [DiagonalSwap.Anti] = "副斜向（右上↔左下）国/日/美服"
            }),
            new ComboBoxOption<SideSwap>(nameof(DarklitLogic.SquareSwap), "方形换位", SideSwap.Left, new Map<SideSwap>
            {
                [SideSwap.Left] = "左侧（左上↔左下）国服", [SideSwap.Right] = "右侧（右上↔右下）美/日"
            }),
            new ComboBoxOption<SomberDanceBait>(nameof(DarklitLogic.TankBait), "死刑跳跃引导", SomberDanceBait.MTInvulnerable, new Map<SomberDanceBait>
            {
                [SomberDanceBait.MTInvulnerable] = "MT 无敌两次", [SomberDanceBait.STInvulnerable] = "ST 无敌两次",
                [SomberDanceBait.MTThenST] = "MT → ST", [SomberDanceBait.STThenMT] = "ST → MT"
            }),
            new ComboBoxOption<DarklitDebuff>(nameof(DarklitLogic.Initial), "初始点名", DarklitDebuff.Random, new Map<DarklitDebuff>
            {
                [DarklitDebuff.Random] = "全随机", [DarklitDebuff.ChainWater] = "连线 + 水分摊", [DarklitDebuff.Chain] = "连线，无水分摊",
                [DarklitDebuff.ProteanWater] = "无连线 + 水分摊", [DarklitDebuff.Protean] = "无连线，无水分摊"
            }),
            new ComboBoxOption<WingSide>(nameof(DarklitLogic.Wing), "神圣之翼", WingSide.Random, new Map<WingSide>
            {
                [WingSide.Random] = "随机", [WingSide.Left] = "左侧刀（右侧安全）", [WingSide.Right] = "右侧刀（左侧安全）"
            }),
            U7aExerciseOptions.FastOpeningOption()
        };
    }

    internal sealed class DarklitLogic : U7aExerciseLogic
    {
        [SimOption] public DarklitSolution Solution { get; set; }
        [SimOption] public DiagonalSwap HourglassSwap { get; set; }
        [SimOption] public SideSwap SquareSwap { get; set; }
        [SimOption] public SomberDanceBait TankBait { get; set; }
        [SimOption] public DarklitDebuff Initial { get; set; }
        [SimOption] public WingSide Wing { get; set; }
        [SimOption] public bool FastOpening { get; set; }
        protected override bool IsP4 => true;
        protected override double OpeningAdvance => FastOpening ? 3.7 : 0;
        private P41光与暗的龙诗Plan _plan;
        private int _firstHit = -1;
        private const int TowerPlayers = 2;
        private static readonly ActionArea TowerArea = ActionArea.Circle(4);
        private readonly int[] _towerStates = { -1, -1 };

        public DarklitLogic(PluginHost host, SimPresetBase preset) : base(host, preset)
        {
        }

        protected override void PreparePlan() => _plan = new P41光与暗的龙诗Plan(Self, Initial, Solution, HourglassSwap,
            SquareSwap, TankBait, Wing, Random);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                EntityManager.SetSecondaryBossEnmity(Oracle);
                Oracle.FaceNetwork(0);
                Shiva.FaceNetwork((float)Math.PI);
                Oracle.Entity.SetNetworkTarget(Oracle.Entity);
                Shiva.Entity.SetNetworkTarget(Shiva.Entity);
                Oracle.Cast(ActionId.光与暗的龙诗_暗, target: Oracle, castTime: FastOpening ? 1 : 4.7f);
                Shiva.Cast(ActionId.光与暗的龙诗_光, target: Shiva, castTime: FastOpening ? 1 : 4.7f);
                foreach (var slot in _plan.Waters)
                    Icon(slot, 62);
                MoveAll(_plan.Initial, 5.4, 5.8);
            }, "光与暗的龙诗双读条");
            timeline.At(5, () =>
            {
                foreach (var slot in _plan.Waters)
                    ApplyDelayedDarkWater(slot, 19.1f, 14.015f);
            }, "给予两组延迟水分摊");
            timeline.At(5.79, () =>
            {
                for (var i = 0; i < 8; i++)
                    Status(i, StatusId.过量光, 600, 3);
                Tethers(110);
                MoveAll(_plan.TowerOrBait, 14.9, 17.15);
            }, "光之锁连线、换位与双塔");
            timeline.At(8.06, () =>
            {
                Map(0x2A, 2);
                Map(0x2B, 2);
                Map(0x2C, 1);
                Map(0x2D, 1);
                RefreshTowerPreview();
            }, "双塔与光之波动场地预兆");
            timeline.At(16.1, () =>
            {
                Map(0x2A, 8);
                Map(0x2B, 8);
            }, "双塔场地预兆结束");
            timeline.At(8.13, () => Shiva.Cast(ActionId.光之波动_双塔读条, target: Shiva, castTime: 7.7f), "光之波动读条与双塔预兆");
            timeline.At(12.76, () => Tethers(111), "转为无尽光之束缚");
            timeline.At(16.2, ResolveTowers, "南北双人塔判定");
            timeline.At(16.2, () => Oracle.Cast(ActionId.碎灵一击_读条, executeOnFinish: false), "碎灵一击读条");
            timeline.At(17.04, ResolveProteans, "四近点光之波动判定");
            timeline.At(17.15, () => MoveAll(_plan.Spread, 19.15, 20.55, true), "后退分散，避开北侧水晶");
            timeline.At(19.015, () =>
            {
                foreach (var slot in _plan.Waters)
                    ShowDarkWaterStackMarker(slot);
            }, "黑暗狂水分摊标记");
            timeline.At(19.3, () =>
            {
                Shiva.Cast(_plan.WingAction, omenPosition: new Vector3(_plan.WingOrigin, 0),
                    omenHeading: (float)Math.PI, castTime: 4.7f, executeOnFinish: false);
            }, "希瓦神圣之翼半场刀");
            timeline.At(19.2, () => Oracle.ExecuteActionEffect(ActionId.碎灵一击_读条, Oracle), "碎灵一击读条结束演出");
            timeline.At(19.47, () => ResolveSpiritTaker(Oracle), "碎灵一击锁定与跳跃");
            timeline.At(20.55, () =>
            {
                var safeDistance = Crystal.HitboxRadius + GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Action>().GetRow((uint)ActionId.黑暗狂水_分摊).EffectRange;
                MoveAll(slot => _plan.Stack(slot, Crystal.Pos, safeDistance), 23.55, 24.3, true);
            }, "穿到安全半场，南北四人分摊");
            timeline.At(22.35, () => Oracle.Cast(ActionId.真夜舞蹈_读条, castTime: 4.7f, executeOnFinish: false), "真夜舞蹈读条");
            timeline.At(24.12, () =>
            {
                foreach (var target in _plan.Waters)
                    Run(DarkWaterStack(Roles[target] + "的黑暗狂水", target, _plan.Group(_plan.Quadrants[target])));
            }, "两组黑暗狂水判定");
            timeline.At(24.2, () =>
            {
                var wing = Avoid("神圣之翼", _plan.WingAction, _plan.WingOrigin,
                    area: ActionArea.FromAction(_plan.WingAction), heading: (float)Math.PI);
                wing.Visual = result => Shiva.ExecuteActionEffect(_plan.WingAction, Shiva, (float)Math.PI, result.HitActors);
                Run(wing);
            }, "半场刀判定");
            timeline.At(24.35, () => MoveAll(_plan.FirstBait, 27.25, 27.9, true), "指定坦克引导最远死刑");
            timeline.At(26.3, () =>
            {
                if (_plan.NeedsInvulnerability && _plan.FirstTank != Self)
                    EntityManager.UseInvulnerability(Party[_plan.FirstTank]);
            }, "假坦克开启本职业无敌");
            timeline.At(27.3, () =>
            {
                foreach (var slot in _plan.Cycle)
                {
                    Party[slot].CancelTether();
                    ClearStatus(slot, StatusId.光之束缚);
                }
                for (var slot = 0; slot < 8; slot++)
                    ClearStatus(slot, StatusId.过量光);
            }, "光之锁解除");
            timeline.At(27.27, () => Oracle.ExecuteActionEffect(ActionId.真夜舞蹈_读条, Oracle), "真夜舞蹈读条结束演出");
            timeline.At(27.78, () => ResolveDance(false), "真夜舞蹈最远死刑");
            timeline.At(31.02, () => ResolveDance(true), "真夜舞蹈最近死刑");
            timeline.At(33, Complete, "完成光与暗的龙诗练习");
            return timeline;
        }

        private void RefreshTowerPreview()
        {
            if (Now >= 16.1)
                return;
            var snapshot = PartySnapshot.Capture(Party);
            for (var tower = 0; tower < 2; tower++)
            {
                var state = snapshot.InArea(TowerArea, _plan.Tower(tower)).Count == TowerPlayers ? 0x80 : 0x20;
                if (_towerStates[tower] != state)
                {
                    Map((uint)(0x2A + tower), (ushort)state);
                    _towerStates[tower] = state;
                }
            }
            Scheduler.ScheduleAfter(0.1, RefreshTowerPreview, "更新双人塔人数提示");
        }

        private void Tethers(uint id)
        {
            for (var index = 0; index < 4; index++)
            {
                var slot = _plan.Cycle[index];
                Party[slot].CancelTether();
                if (id == 111)
                    ClearStatus(slot, StatusId.光之锁);
                Status(slot, id == 110 ? StatusId.光之锁 : StatusId.光之束缚, id == 110 ? 7 : 14.6f);
                Party[slot].TetherTo(Party[_plan.Cycle[(index + 1) % 4]], id);
            }
        }

        private void ResolveTowers()
        {
            var towers = new List<SimMechanic>();
            for (var half = 0; half < 2; half++)
            {
                var expected = _plan.Soakers.Skip(half * TowerPlayers).Take(TowerPlayers).ToArray();
                var point = _plan.Tower(half);
                var helper = half;
                towers.Add(new AreaMechanic(half == 0 ? "北侧双人塔" : "南侧双人塔", TowerArea, point)
                {
                    RequiredPlayers = TowerPlayers,
                    Check = members => members.Any(p => !_plan.Cycle.Contains(p.Slot)) ? "无连线玩家不应踩塔。" : null,
                    Visual = result => PointEffect(helper, ActionId.侵蚀光, point, hitTargets: result.HitActors),
                    Failed = result => Report(result.DescribeFailure("双人塔", expected)
                        .WithAttribution(expected.Contains(Self) != result.Participants.Any(p => p.Slot == Self)
                            ? new[] { Self } : Array.Empty<int>()), result)
                });
            }
            Run(towers);
        }

        private void ResolveProteans()
        {
            var snapshot = PartySnapshot.Capture(Party);
            var mechanics = new List<SimMechanic>();
            foreach (var target in snapshot.Nearest(Center, 4))
            {
                var heading = Heading(target.Position - Center);
                var bait = Avoid(Roles[target.Slot] + "引导的光之波动", ActionId.光之波动_引导, Center, target.Slot,
                    ActionArea.Cone(60, 60), heading);
                bait.LockedSnapshot = snapshot;
                bait.MaxPlayers = 1;
                bait.Check = _ => _plan.Cycle.Contains(target.Slot) ? "连线玩家不应引导光之波动。" : null;
                bait.Failed = result => Report(result.DescribeFailure("光之波动扇形", new[] { target.Slot }, target.Slot)
                    .WithAttribution(target.Slot == Self || result.Participants.Any(p => p.Slot == Self)
                        ? new[] { Self } : Array.Empty<int>(), "可能是自身站歪了"), result);
                mechanics.Add(bait);
            }
            Run(mechanics);
        }

        private void ResolveDance(bool second)
        {
            var snapshot = PartySnapshot.Capture(Party);
            var target = second ? snapshot.Nearest(Oracle.Pos).Value.Slot :
                snapshot.Members.OrderByDescending(p => Vector2.DistanceSquared(p.Position, Oracle.Pos)).First().Slot;
            var expected = second ? _plan.SecondTank : _plan.FirstTank;
            var targetPosition = snapshot.Get(target).Position;
            var landing = JumpLanding(Oracle, targetPosition);
            var heading = Heading(targetPosition - Oracle.Pos);
            var invulnerable = Party[target].JudgementInvulnerable;
            var mechanic = Spread(second ? "真夜舞蹈最近死刑" : "真夜舞蹈最远死刑", target,
                second ? ActionId.真夜舞蹈_最近 : ActionId.真夜舞蹈_最远, false);
            mechanic.LockedSnapshot = snapshot;
            mechanic.Check = _ => target != expected ? "未由约定坦克引导跳跃。" :
                second && target == _firstHit && !invulnerable ? "连续承受两次死刑，需要本职业无敌。" : null;
            mechanic.Visual = result =>
            {
                Oracle.ActorMove(Oracle.Entity.Pos3D, heading, 0);
                Oracle.ExecuteActionEffect(second ? ActionId.真夜舞蹈_最近 : ActionId.真夜舞蹈_最远, Party[target], heading, result.HitActors);
                // 尚无真夜舞蹈波及队员的样本，模拟借用同阶段碎灵一击（40289）的击退距离和速度。
                SimKnockback.Resolve(Scheduler, result.HitActors, KnockbackEffect.RadialFromRow(targetPosition, SpiritTakerKnockbackRow),
                    movementAt: Scheduler.ElapsedSeconds + 1.05, exclude: Party[target],
                    beforeMovement: () => Oracle.ActorMove(new Vector3(landing, 0), heading, 0), name: "真夜舞蹈落点与击退");
                Status(target, StatusId.暗属性耐性大幅降低, 10);
                if (!second)
                    _firstHit = target;
            };
            mechanic.Failed = result => Report(result.DescribeFailure(mechanic.Name, new[] { expected }, target)
                .WithAttribution(target == Self || expected == Self || result.Participants.Any(p => p.Slot == Self)
                    ? new[] { Self } : Array.Empty<int>(), "自身引导位置或无敌时机不正确"), result);
            Run(ProtectCrystal(mechanic, target));
            if (!second)
                MoveAll(slot => _plan.SecondBait(slot, landing), 30.3, 31.2, true);
        }
    }
}
