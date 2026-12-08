using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.2)]
    internal sealed class P52癫狂交响曲 : P5Preset
    {
        public override string Name => "P5-2 癫狂交响曲";
        public override Type SimLogicType => typeof(癫狂交响曲Logic);
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            PlayerOption(),
            SpreadOption(),
            new CheckBoxOption(nameof(癫狂交响曲Logic.SecondOrchestra), "练习第二次癫狂（MT 开无敌）", false)
        };

        internal static ComboBoxOption<OrchestraSpread> SpreadOption()
            => new ComboBoxOption<OrchestraSpread>(nameof(癫狂交响曲Logic.Spread), "八方站位",
                OrchestraSpread.Eden, new Map<OrchestraSpread>
                {
                    [OrchestraSpread.Eden] = "绝伊甸 P1 雾龙站位（正八方）",
                    [OrchestraSpread.Omega] = "绝欧米茄 P1 分散站位（斜八方）"
                });
    }

    internal enum OrchestraSpread
    {
        Eden,
        Omega
    }

    internal sealed class 癫狂交响曲Logic : P5ExerciseLogic
    {
        [SimOption] public OrchestraSpread Spread { get; set; }
        [SimOption] public bool SecondOrchestra { get; set; }

        protected override int InitialMainTank => SecondOrchestra ? 1 : 0;
        protected override Vector2 InitialPartyPosition(int slot) => OrchestraRound.Position(Spread, slot);

        public 癫狂交响曲Logic(PluginHost host, SimPresetBase preset) : base(host, preset, 5)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new OrchestraRound(this, 0, Spread, InitialMainTank).Build();
            AddRoleStacks(timeline, SecondOrchestra ? new[] { 17.16, 20.29, 23.42 } : new[] { 17.16, 20.29 },
                SecondOrchestra ? 0 : 1, invulnerableTank: true);
            Finish(timeline, SecondOrchestra ? 25 : 22);
            return timeline;
        }
    }

    internal abstract partial class P5ExerciseLogic
    {
        protected sealed class OrchestraRound
        {
            // 宝宝椅从正北逆时针计数，每格 22.5 度。
            private static readonly int[] EdenDirections = { 0, 14, 4, 8, 6, 10, 2, 12 };
            private static readonly int[] OmegaDirections = { 1, 15, 5, 11, 7, 9, 3, 13 };

            private readonly P5ExerciseLogic _fight;
            private readonly double _offset;
            private readonly OrchestraSpread _spread;
            private readonly int _opener;

            internal OrchestraRound(P5ExerciseLogic fight, double offset, OrchestraSpread spread, int opener)
            {
                _fight = fight;
                _offset = offset;
                _spread = spread;
                _opener = opener;
            }

            internal SimTimeline Build()
            {
                var timeline = new SimTimeline();
                var firstHoly = AllSlots.Skip(2).OrderBy(_ => _fight.Random.Next()).Take(3).ToArray();
                var secondHoly = AllSlots.Skip(2).Except(firstHoly).ToArray();
                var flare = _opener;
                var holy = 1 - _opener;
                var tankSide = Vector2.Normalize(Direction(_spread, 0) + Direction(_spread, 1));
                var tankStack = Center + tankSide * 11.5f;
                var edge = Center + tankSide * 18.7f;
                var crowd = Center - tankSide * 12.0f;
                timeline.At(0, () =>
                {
                    _fight.CastBoss(ActionId.癫狂交响曲_读条, 4.7f);
                    _fight.PlayBossVoiceLine(19496, 8206501);
                    for (var slot = 0; slot < 8; slot++)
                        _fight.Move(slot, Position(_spread, slot), _offset + 5.55, _offset + 5.95);
                }, "癫狂交响曲读条与八方分散");
                timeline.At(4.99, () => _fight.BossEffect(ActionId.癫狂交响曲_读条), "癫狂交响曲起手");
                timeline.At(5.89, () =>
                {
                    var enmity = _fight.EntityManager.GetPartyEnmityOrder(_fight.Boss);
                    if (enmity.Length >= 2)
                    {
                        flare = _fight.Party.IndexOf(enmity[0]);
                        holy = _fight.Party.IndexOf(enmity[1]);
                    }
                    var snapshot = PartySnapshot.Capture(_fight.Party);
                    _fight.Resolve(new[] { flare, holy }.Concat(firstHoly).Select((slot, index) =>
                        _fight.Targeted(snapshot, slot < 2 ? "癫狂交响曲／核爆点名" : "癫狂交响曲／第一轮神圣",
                            slot == flare || slot == holy ? ActionId.核爆 : ActionId.神圣, index, slot, new[] { slot },
                            after: result => ApplyMagicVulnerability(result, index, slot == flare || slot == holy ? 2.5f : 12f))));
                }, "核爆与三人神圣分散结算");
                timeline.At(6.04, () =>
                {
                    for (var slot = 0; slot < 8; slot++)
                    {
                        // 相邻引导者相差 45 度，两人的取样区都必须避开对方半径 5 米的神圣。
                        var point = slot < 2 ? tankStack : Center + Direction(_spread, slot) * (firstHoly.Contains(slot) ? 14.5f : 7.5f);
                        _fight.Move(slot, point, _offset + 8.88, _offset + 9.12, urgent: true);
                    }
                }, "双坦集合，首轮神圣后退，另一组三人引导");
                timeline.At(6.49, () =>
                {
                    _fight.Party[flare].SetStatus(StatusId.顺手加个核爆, 6, 0, _fight.Boss);
                    _fight.Party[holy].SetStatus(StatusId.顺手加个神圣, 6, 0, _fight.Boss);
                }, "施加顺手加个核爆与神圣");
                timeline.At(8.16, () => _fight.BossEffect(ActionId.癫狂交响曲_起手), "癫狂交响曲追加演出");
                timeline.At(9.06, () =>
                {
                    var snapshot = PartySnapshot.Capture(_fight.Party);
                    var closest = snapshot.Nearest(_fight.Boss.Pos, 3).Select(member => member.Slot).ToArray();
                    var mechanics = new List<SimMechanic>
                    {
                        _fight.Targeted(snapshot, "癫狂交响曲／混沌核爆", ActionId.混沌核爆_分摊, 3, flare, Tanks)
                    };
                    mechanics.AddRange(closest.Select((slot, index) =>
                        _fight.Targeted(snapshot, "癫狂交响曲／第二轮神圣", ActionId.神圣, index, slot, new[] { slot },
                            after: result => ApplyMagicVulnerability(result, index, 12))));
                    _fight.Resolve(mechanics);
                    if (!closest.OrderBy(slot => slot).SequenceEqual(secondHoly.OrderBy(slot => slot)))
                    {
                        var error = MechanicError.Fixed("癫狂交响曲／第二轮神圣引导", secondHoly, closest,
                            "实际目标是离凯夫卡最近的三人，首轮吃过神圣的队员应后退。");
                        _fight.Report(error);
                        throw new SimMechanicFailedException("癫狂交响曲／第二轮神圣引导", null, true);
                    }
                }, "混沌核爆与最近三人神圣结算");
                timeline.At(9.15, () =>
                {
                    // 宝宝椅按神圣坦接一仇、开无敌单吃，核爆坦独自往场边处理。
                    if (holy != _fight._self)
                        _fight.EntityManager.UsePartyEnmityAction(_fight.Party[holy], provoke: true, target: _fight.Boss);
                    _fight.Move(flare, edge, _offset + 12.20, _offset + 12.7, urgent: true);
                    _fight.Move(holy, tankStack - tankSide * 3.5f, _offset + 12.20, _offset + 12.7, urgent: true);
                    for (var slot = 2; slot < 8; slot++)
                        _fight.Move(slot, crowd, _offset + 12.20, _offset + 12.7, 0.4f, urgent: true);
                }, "核爆坦去场边，神圣坦接仇恨，大团远离核爆");
                timeline.At(11.25, () =>
                {
                    if (holy != _fight._self)
                        _fight.EntityManager.UseInvulnerability(_fight.Party[holy]);
                }, "模拟神圣坦开无敌");
                timeline.At(12.56, () =>
                {
                    var snapshot = PartySnapshot.Capture(_fight.Party);
                    var protectedTank = _fight.Party[holy].JudgementInvulnerable;
                    var flareExpected = protectedTank && snapshot.InArea(ActionArea.FromAction(ActionId.核爆扩散),
                        snapshot.Get(flare).Position).Any(member => member.Slot == holy) ? new[] { flare, holy } : new[] { flare };
                    var holyExpected = protectedTank ? new[] { holy } : firstHoly.Concat(new[] { holy }).ToArray();
                    _fight.Resolve(new[]
                    {
                        _fight.Targeted(snapshot, "癫狂交响曲／核爆扩散", ActionId.核爆扩散, 0, flare, flareExpected),
                        _fight.Targeted(snapshot, "癫狂交响曲／混沌神圣", ActionId.混沌神圣_分摊, 1, holy, holyExpected)
                    });
                    _fight.Party[flare].RemoveStatus(StatusId.顺手加个核爆);
                    _fight.Party[holy].RemoveStatus(StatusId.顺手加个神圣);

                    var top = _fight.EntityManager.GetPartyEnmityOrder(_fight.Boss).FirstOrDefault();
                    if (top != _fight.Party[holy])
                    {
                        var actual = _fight.Party.IndexOf(top);
                        var error = MechanicError.Bait("癫狂交响曲／交换一仇", new[] { holy }, actual < 0 ? Array.Empty<int>() : new[] { actual },
                            holy, actual < 0 ? (int?)null : actual, reason: "神圣坦应在核爆扩散前接走一仇。");
                        _fight.Report(error);
                        throw new SimMechanicFailedException("癫狂交响曲／交换一仇", null, true);
                    }
                }, "核爆扩散、神圣分摊与一仇检查");
                return timeline;
            }

            private static Vector2 Direction(OrchestraSpread spread, int slot)
                => NorthVector(-(spread == OrchestraSpread.Eden ? EdenDirections : OmegaDirections)[slot] * Math.PI / 8);

            internal static Vector2 Position(OrchestraSpread spread, int slot)
                => Center + Direction(spread, slot) * (slot < 2 ? 9 : 8.5f);

            private void ApplyMagicVulnerability(MechanicResult result, int source, float duration)
            {
                foreach (var player in result.Participants)
                {
                    player.Actor.RemoveStatus(StatusId.魔法受伤加重);
                    player.Actor.SetStatus(StatusId.魔法受伤加重, duration, 0, _fight.Helpers[source]);
                }
            }
        }
    }
}
