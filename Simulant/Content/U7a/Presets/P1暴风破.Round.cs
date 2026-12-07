using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    internal sealed partial class P1FullLogic
    {
        // 本体：#42534 起读 6.2 秒，#43237 读条结算，#43347 首段诱导，#44072、#44447、#44739 后三段。
        private static readonly CycloneTiming BossCyclone = new CycloneTiming
        {
            Cast = 562852, CastTime = 6.2f, CastEffect = 569348, PreBait = 565184,
            Cones = new[] { 569977, 572076, 574150, 576197 }
        };

        // 幻影：#46952 移到场中，#46963 现身，#47103 起读 6.7 秒，#47866 读条结算，#47912 起四段扇形，#48609 消失。
        private static readonly CycloneTiming ImageCyclone = new CycloneTiming
        {
            Set = 603324, Appear = 603411, Cast = 604530, CastTime = 6.7f, CastEffect = 611520, PreBait = 610284,
            Cones = new[] { 612142, 614243, 616283, 618329 }, Vanish = 614983
        };

        private sealed class CycloneTiming
        {
            internal int Set, Appear, Cast, CastEffect, PreBait, Vanish;
            internal float CastTime;
            internal int[] Cones;
            internal bool Image => Set != 0;
        }

        private sealed class CycloneRound
        {
            // 扇形半径与张角来自 BossMod FRU P1CyclonicBreakCone（±11.5 度）；分散、双人分摊半径 6 同出处。
            private static readonly ActionArea Cone = ActionArea.Cone(60, 23);
            private const float SpreadRadius = 6;
            private const float ConeStep = (float)(Math.PI / 8);
            private const float ConeVulnerability = 1.38f; // #43529 物理受伤加重
            private const float SpreadVulnerability = 1.33f; // #44160 魔法受伤加重

            private readonly P1FullLogic _fight;
            private readonly CycloneTiming _t;
            private readonly bool _pairs;
            private readonly float[] _headings = new float[8];

            internal CycloneRound(P1FullLogic fight, CycloneTiming timing, bool pairs)
            {
                _fight = fight;
                _t = timing;
                _pairs = pairs;
            }

            internal void AddTo(SimTimeline timeline, SimActor caster)
            {
                var cast = _t.Image ? _pairs ? ActionId.暴风破_幻影分摊读条 : ActionId.暴风破_幻影分散读条
                    : _pairs ? ActionId.暴风破_读条 : ActionId.暴风破_分散读条;
                if (_t.Image)
                    timeline
                        .At(At(_t.Set), () => caster.ActorSetPos(new Vector3(Center, 0), 0), "幻影移到场中")
                        .At(At(_t.Appear), () => Play(caster, 7747), "幻影现身")
                        .At(At(_t.Vanish), () => Play(caster, 7737), "幻影消失");
                timeline
                    .At(At(_t.Cast), () => CastFrom(caster, cast, _t.CastTime), _t.Image ? "幻影暴风破起读" : "暴风破起读")
                    .At(At(_t.CastEffect), () => caster.ExecuteActionEffect(cast, caster, null, null, 1, 0.6f), "暴风破读条结算")
                    .At(At(_t.PreBait) - 3, () => _fight.MoveAll(slot => Spot(P1Plan.CyclonePre(slot, _pairs), 0.2f), At(_t.PreBait), At(_t.Cones[0]) - 1.5),
                        "暴风破就位")
                    .At(At(_t.Cones[0]) - 1.5, () => MoveTo(BaitSpot, At(_t.Cones[0])), "暴风破拉开诱导")
                    .At(At(_t.Cones[0]), () => Bait(caster.Pos), "暴风破首段诱导")
                    .At(At(_t.Cones[0]) + 0.15, () => MoveTo(DodgeSpot, At(_t.Cones[1])), "暴风破躲避第二段")
                    .At(At(_t.Cones[1]), () => Rest(caster.Pos, 0), "暴风破第二段")
                    .At(At(_t.Cones[1]), _pairs ? (Action)ResolvePairs : ResolveSpread, _pairs ? "暴风破双人分摊" : "暴风破分散")
                    .At(At(_t.Cones[1]) + 0.15, () => MoveTo(_t.Image ? P1Plan.ImageThird : (Func<int, Vector2>)BaitSpot, At(_t.Cones[2])),
                        "暴风破躲避第三段")
                    .At(At(_t.Cones[2]), () => Rest(caster.Pos, 1), "暴风破第三段")
                    .At(At(_t.Cones[2]) + 0.15, () => MoveTo(_t.Image ? P1Plan.ImageFourth : (Func<int, Vector2>)DodgeSpot, At(_t.Cones[3])),
                        "暴风破躲避第四段")
                    .At(At(_t.Cones[3]), () => Rest(caster.Pos, 2), "暴风破第四段");
            }

            private Vector2 BaitSpot(int slot) => P1Plan.CycloneBait(slot, _pairs);
            private Vector2 DodgeSpot(int slot) => P1Plan.CycloneDodge(slot, _pairs);

            private void MoveTo(Func<int, Vector2> spot, double hitAt)
                => _fight.MoveAll(slot => Spot(spot(slot), 0.2f), hitAt - 0.3, hitAt + 0.15, urgent: true);

            private void Bait(Vector2 origin)
            {
                var snapshot = PartySnapshot.Capture(_fight.Party);
                _fight.Run(Enumerable.Range(0, 8).Select(slot =>
                {
                    var heading = _headings[slot] = Heading(snapshot.Get(slot).Position - origin);
                    var cone = _fight.HitArea("暴风破首段", Cone, origin, heading, result =>
                    {
                        var helper = _fight.Helper(ConeHelper + slot, origin, heading);
                        helper.ExecuteActionEffect(ActionId.暴风破_首段, _fight.Party[slot], heading, result.HitActors, 1, 2.1f);
                        foreach (var player in result.Participants)
                            _fight.RefreshStatus(player.Slot, StatusId.物理受伤加重, ConeVulnerability, helper);
                    }, new[] { slot });
                    cone.LockedSnapshot = snapshot;
                    return (SimMechanic)cone;
                }));
            }

            /// <summary>后三段从首段方向起，依次原地、顺时针 22.5 度、45 度（#44072、#44447、#44739 的朝向）。</summary>
            private void Rest(Vector2 origin, int step)
            {
                var snapshot = PartySnapshot.Capture(_fight.Party);
                _fight.Run(Enumerable.Range(0, 8).Select(slot =>
                {
                    var heading = _headings[slot] - step * ConeStep;
                    var cone = _fight.Danger("暴风破扇形", Cone, origin, heading, result =>
                    {
                        var helper = _fight.Helper(ConeHelper + slot, origin, heading);
                        helper.ExecuteActionEffect(ActionId.暴风破_后续, helper, heading, result.HitActors, 8, 2.1f);
                    });
                    cone.FailureSeverity = MechanicFailureSeverity.Warning;
                    cone.LockedSnapshot = snapshot;
                    return (SimMechanic)cone;
                }));
            }

            private void ResolveSpread()
                => _fight.Run(Enumerable.Range(0, 8).Select(slot => (SimMechanic)_fight.OnPlayer("暴风破分散", slot, SpreadRadius,
                    new[] { slot }, ActionId.罪雷_暴风破, slot, SpreadVulnerability)));

            /// <summary>罪炎落在四名 DPS 身上（#48525–48528 的首个目标），搭档是同方向会合的 T、H。</summary>
            private void ResolvePairs()
                => _fight.Run(Enumerable.Range(4, 4).Select(slot => (SimMechanic)_fight.OnPlayer("暴风破双人分摊", slot, SpreadRadius,
                    new[] { slot, (slot + 2) % 4 }, ActionId.罪炎_开场, slot, SpreadVulnerability)));
        }
    }
}
