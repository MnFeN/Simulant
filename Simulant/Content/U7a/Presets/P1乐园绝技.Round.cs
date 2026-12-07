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
        private const int UtopianImagesSet = 593738;        // #46153 八只分身移到半径 20 的八方，面向场中
        private const int UtopianImagesAppear = 593826;     // #46195 7747 现身
        private const int UtopianReveal = 595889;           // #46282 三只危险分身 ModelState 4
        private const int UtopianZoneCast = 595971;         // #46295 场中辅助起读 40158，9.7 秒
        private const int UtopianImagesFade = 599080;       // #46512 危险分身 4576、其余 4575
        private const int UtopianResolveMove = 596984;      // R2 第三把 +41.3 秒起非安全轴的人离开初始点
        private const int UtopianLines = 605014;            // #47121 40157
        private const int UtopianReset = 605777;            // #47130 ModelState 0
        private const int UtopianStack = 605823;            // #47142 罪爆炎
        private const int UtopianZoneEffect = 605954;       // #47153
        private const int UtopianClear = 607376;            // #47345 天气 2（3 秒过渡）
        private const int UtopianVanish = 607427;           // #47359 7737

        private sealed class UtopianRound
        {
            // 直线范围来自 BossMod FRU P1UtopianSkyBlastingZone：从分身起 50 米、宽 16 米；分摊半径 6、分散半径 5 同出处。
            private static readonly ActionArea Zone = ActionArea.Rectangle(50, 16);
            private const float StackRadius = 6;
            private const float SpreadRadius = 5;
            private const float Vulnerability = 1.38f; // #47195

            private readonly P1FullLogic _fight;
            private readonly P1Plan _plan;
            private readonly int[] _danger;

            internal UtopianRound(P1FullLogic fight)
            {
                _fight = fight;
                _plan = fight._plan;
                _danger = _plan.DangerSpots();
            }

            /// <summary>幻影暴风破借用一只非危险分身。</summary>
            internal static int ImageIndex(P1Plan plan)
                => Enumerable.Range(0, 8).First(spot => !plan.DangerSpots().Contains(spot));

            internal void AddTo(SimTimeline timeline)
            {
                var cast = _plan.UtopianSpread ? ActionId.乐园绝技_分散 : ActionId.乐园绝技;
                var oracle = _fight.Oracle;
                timeline
                    .At(At(UtopianCast), () => CastFrom(oracle, cast, 3.7f), "乐园绝技起读")
                    .At(At(UtopianEffect), () => oracle.ExecuteActionEffect(cast, oracle, null, null, 1, 0.6f), "乐园绝技结算")
                    .At(At(UtopianEffect), () => oracle.SetTargetable(false), "绝命战士进入禁选")
                    .At(At(UtopianEffect), () => _fight.SetFog(true), "雾天")
                    .At(At(UtopianEffect), () => _fight.MoveAll(slot => Spot(P1Plan.UtopianStart(slot), 0.3f),
                        38.5, At(UtopianResolveMove)), "乐园绝技八方站位")
                    .At(At(UtopianImagesSet), PlaceImages, "分身移到八方")
                    .At(At(UtopianImagesAppear), () => EachImage(image => Play(image, 7747)), "分身现身")
                    .At(At(UtopianReveal), () => EachDanger(image => image.ActorControl(ActorControlCategory.SetModelState, 4)), "危险分身显形")
                    .At(At(UtopianZoneCast), () =>
                    {
                        for (var i = 0; i < 3; i++)
                            CastFrom(_fight.Helper(ConeHelper + i, Center), ActionId.雾龙读条, 9.7f);
                    }, "雾龙读条")
                    .At(At(UtopianImagesFade), () =>
                    {
                        for (var spot = 0; spot < 8; spot++)
                            Play(_fight._images[spot], _danger.Contains(spot) ? 4576u : 4575u);
                    }, "分身隐入雾中")
                    .At(At(UtopianResolveMove), MoveToSafeAxis, "去安全轴两端")
                    .At(At(UtopianLines), ResolveLines, "雾龙直线")
                    .At(At(UtopianReset), () => EachDanger(image => image.ActorControl(ActorControlCategory.SetModelState, 0)), "危险分身复原")
                    .At(At(UtopianStack), _plan.UtopianSpread ? (Action)ResolveSpread : ResolveStacks,
                        _plan.UtopianSpread ? "乐园绝技分散" : "罪爆炎分摊")
                    .At(At(UtopianZoneEffect), () =>
                    {
                        for (var i = 0; i < 3; i++)
                        {
                            var helper = _fight.Helpers[ConeHelper + i];
                            helper.ExecuteActionEffect(ActionId.雾龙读条, helper, null, null, 1, 0.6f);
                        }
                    }, "雾龙读条结算")
                    .At(At(UtopianClear), () => _fight.SetFog(false), "雾散")
                    .At(At(UtopianVanish), () => EachDanger(image => Play(image, 7737)), "危险分身消失");
            }

            private static Vector2 ImagePosition(int spot) => Compass(45 * spot, 20);

            private void PlaceImages()
            {
                for (var spot = 0; spot < 8; spot++)
                {
                    var position = ImagePosition(spot);
                    _fight._images[spot].ActorSetPos(new Vector3(position, 0), Heading(Center - position));
                }
            }

            private void EachImage(Action<SimActor> action)
            {
                foreach (var image in _fight._images)
                    action(image);
            }

            private void EachDanger(Action<SimActor> action)
            {
                foreach (var spot in _danger)
                    action(_fight._images[spot]);
            }

            private void MoveToSafeAxis()
                => _fight.MoveAll(slot => Spot(_plan.UtopianFinish(slot), 0.3f), 46.5, At(UtopianStack) + 0.2);

            private void ResolveLines()
            {
                var snapshot = PartySnapshot.Capture(_fight.Party);
                _fight.Run(_danger.Select(spot =>
                {
                    var image = _fight._images[spot];
                    var position = ImagePosition(spot);
                    var heading = Heading(Center - position);
                    var line = _fight.Danger("雾龙直线", Zone, position, heading,
                        result => image.ExecuteActionEffect(ActionId.雾龙直线, image, heading, result.HitActors, 8, 2.1f));
                    line.LockedSnapshot = snapshot;
                    return (SimMechanic)line;
                }));
            }

            /// <summary>罪爆炎落在两名治疗身上（三把回放 #47142、R1 #6552、R2 第一把 #6529），各带本组四人。</summary>
            private void ResolveStacks()
                => _fight.Run(new[] { 2, 3 }.Select(healer => (SimMechanic)_fight.OnPlayer("罪爆炎", healer, StackRadius,
                    Enumerable.Range(0, 8).Where(slot => UtopianGroup(slot) == UtopianGroup(healer)).ToArray(),
                    ActionId.罪爆炎, healer, Vulnerability)));

            private void ResolveSpread()
                => _fight.Run(Enumerable.Range(0, 8).Select(slot => (SimMechanic)_fight.OnPlayer("乐园绝技分散", slot, SpreadRadius,
                    new[] { slot }, ActionId.罪雷_乐园绝技, slot, Vulnerability)));
        }
    }
}
