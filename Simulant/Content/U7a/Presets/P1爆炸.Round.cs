using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    internal sealed partial class P1FullLogic
    {
        private const int TowerCast = 691155;               // #56430 燃烧击 6.2 秒，#56431–56434 三座塔 10.2 秒与火燃爆 8.2 秒同刻
        private const int TowerWaitMove = 691655;           // R2 第三把 +136.0 秒起离开首领身边
        private const int TowerLine = 697613;               // #57211；R1 雷版 #17363 相对起读 +6.467
        private const int TowerBlastburn = 699618;          // #57409 八人击退；R1 雷版宽线 #17445 相对起读 +8.163
        private const int TowerBurnoutOffset = 8163;
        private const double TowerKnockbackDelay = 0.42;    // 本人 #57409 后 0.42 秒开始位移
        private const int TowerExplosion = 701618;          // #57591
        private const int TowerSettle = 702734;             // R2 第三把 +147.0 秒起离开塔
        private const int TowerAfterPositionsAt = 707684;   // +152.0 秒的站位

        // 雷版第一列、火版第二列，下标为人数减一。火版 #56431–56433、R2 第一把 #16529–16531；雷版 R1 #16525–16527。
        private static readonly ActionId[,] TowerActions =
        {
            { ActionId.爆炸_雷一人塔, ActionId.爆炸_塔首段 },
            { ActionId.爆炸_雷二人塔, ActionId.爆炸_火二人塔 },
            { ActionId.爆炸_雷三人塔, ActionId.爆炸_火三人塔 },
            { ActionId.爆炸_雷四人塔, ActionId.爆炸_塔后续 }
        };

        // 塔后回到首领身边，R2 第三把 +152.0 秒，x 以塔所在一侧为正。
        private static readonly Vector2[] AfterTowerOffsets =
        {
            new Vector2(-2.0f, -13.7f), new Vector2(-8.2f, 8.6f), new Vector2(8.8f, -4.8f), new Vector2(8.8f, -4.6f),
            new Vector2(2.7f, 1.2f), new Vector2(2.3f, 2.9f), new Vector2(4.6f, -3.0f), new Vector2(14.9f, 6.3f)
        };

        private sealed class TowerRound
        {
            // 直线宽 10、雷版余波宽 20、塔半径 4，来自 BossMod FRU P1Explosion。
            private static readonly ActionArea NarrowLine = ActionArea.Rectangle(80, 10);
            private static readonly ActionArea WideLine = ActionArea.Rectangle(80, 20);
            private static readonly ActionArea TowerArea = ActionArea.Circle(4);
            private static readonly Vector2 LineOrigin = new Vector2(100, 140);  // #56430 读条落点
            private const float LineHeading = (float)Math.PI;

            private readonly P1FullLogic _fight;
            private readonly P1Plan _plan;

            internal TowerRound(P1FullLogic fight)
            {
                _fight = fight;
                _plan = fight._plan;
            }

            internal void AddTo(SimTimeline timeline)
            {
                var lightning = _plan.TowerLightning;
                var strike = lightning ? ActionId.燃烧击_雷 : ActionId.燃烧击;
                var follow = lightning ? ActionId.雷燃爆_塔 : ActionId.火燃爆_塔;
                var followAt = lightning ? TowerCast + TowerBurnoutOffset : TowerBlastburn;
                var oracle = _fight.Oracle;
                timeline
                    .At(At(TowerCast), () =>
                    {
                        CastFrom(oracle, strike, 6.2f, LineHeading, LineOrigin);
                        CastFrom(_fight.Helpers[LongCastHelper], follow, lightning ? 7.9f : 8.2f, LineHeading, LineOrigin);
                        for (var i = 0; i < 3; i++)
                            CastFrom(_fight.Helper(ConeHelper + i, _plan.Tower(i)), TowerActions[_plan.TowerCounts[i] - 1, lightning ? 0 : 1], 10.2f);
                    }, "燃烧击起读")
                    .At(At(TowerWaitMove), () =>
                    {
                        for (var slot = 0; slot < 8; slot++)
                            _fight.Move(slot, Spot(_plan.TowerWaitSpot(slot), lightning && slot >= 2 ? 1.0f : 0.3f), At(TowerCast) + 4.0,
                                lightning && slot >= 2 ? At(TowerSettle) : At(TowerLine) + 0.4);
                    }, "塔前等待")
                    .At(At(TowerLine), () => Line("燃烧击", NarrowLine,
                        hits => oracle.ExecuteActionEffect(strike, oracle, LineHeading, hits, 8, 2.1f)), "燃烧击直线")
                    .At(At(followAt), lightning ? (Action)(() => Line("雷燃爆", WideLine, hits =>
                    {
                        var helper = _fight.Helpers[LongCastHelper];
                        helper.ExecuteActionEffect(follow, helper, LineHeading, hits, 8, 2.1f);
                    })) : KnockBack, lightning ? "塔前宽线" : "塔前击退")
                    .At(At(TowerExplosion), ResolveTowers, "爆炸塔")
                    .At(At(TowerSettle), () => _fight.MoveAll(slot => Spot(_plan.AfterTower(slot), 0.4f),
                        At(TowerAfterPositionsAt), At(BossDeath)), "塔后回到首领身边");

                if (lightning)
                    timeline
                        .At(At(TowerLine) + 0.1, () =>
                        {
                            for (var tank = 0; tank < 2; tank++)
                                _fight.Move(tank, Spot(_plan.TankLightningOut(tank), 0.3f), At(followAt) - 0.3, At(followAt) + 0.1, urgent: true);
                        }, "两 T 退出宽线")
                        .At(At(followAt) + 0.1, () =>
                        {
                            for (var tank = 0; tank < 2; tank++)
                                _fight.Move(tank, Spot(_plan.TowerSoak(tank), 0.3f), At(TowerExplosion) - 0.6, At(TowerSettle));
                        }, "两 T 回到首领身边");
                else
                    timeline.At(At(TowerLine) + 0.3, () => _fight.MoveAll(slot => Spot(_plan.TowerKnockSpot(slot), 0.2f),
                        At(TowerBlastburn) - 0.2, At(TowerBlastburn) + TowerKnockbackDelay, urgent: true), "贴近直线等击退");
            }

            private void Line(string name, ActionArea area, Action<IEnumerable<SimActor>> visual)
                => _fight.Run(_fight.Danger(name, area, LineOrigin, LineHeading, result => visual(result.HitActors)));

            private void KnockBack()
            {
                var helper = _fight.Helpers[LongCastHelper];
                helper.ExecuteActionEffect(ActionId.火燃爆_塔, helper, LineHeading, _fight.Party, 8, 2.1f, damageHits: false);
                _fight.Knockback(Enumerable.Range(0, 8), LineOrigin, LineHeading, At(TowerBlastburn) + TowerKnockbackDelay, () =>
                {
                    for (var slot = 0; slot < 8; slot++)
                        _fight.Move(slot, Spot(_plan.TowerSoak(slot), slot < 2 ? 0.3f : 1.0f),
                            At(TowerExplosion) - 0.4, At(TowerSettle), urgent: true);
                }, "燃烧击横向击退");
            }

            private void ResolveTowers()
            {
                var snapshot = PartySnapshot.Capture(_fight.Party);
                var lightning = _plan.TowerLightning;
                _fight.Run(Enumerable.Range(0, 3).Select(i =>
                {
                    var position = _plan.Tower(i);
                    var action = TowerActions[_plan.TowerCounts[i] - 1, lightning ? 0 : 1];
                    var soakers = Enumerable.Range(0, 8).Where(slot => _plan.TowerOf[slot] == i).ToArray();
                    var tower = _fight.HitArea("爆炸塔", TowerArea, position, 0, result =>
                    {
                        var helper = _fight.Helpers[ConeHelper + i];
                        helper.ExecuteActionEffect(action, helper, null, result.HitActors, 8, 2.1f);
                    }, soakers, MechanicFailureSeverity.Fatal);
                    tower.LockedSnapshot = snapshot;
                    return (SimMechanic)tower;
                }));
            }
        }
    }
}
