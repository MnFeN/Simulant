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
        private const int HeavensImagesSet = 611340;        // #47856 西侧横线分身 (80,100)、召唤分身 (100,92.5)
        private const int HeavensImagesAppear = 611436;     // #47863
        private const int HeavensCast = 612544;             // #48014 光轮召唤 6.7 秒；#48015 40163 与 #48016 40164 同刻
        private const int HeavensCasterVanish = 621984;     // #49531
        private const int FireImageSet = 617348;            // #48892 北侧纵线分身 (100,80)
        private const int FireImageAppear = 617438;         // #48903
        private const int FireCast = 618556;                // #49083 40161 7.7 秒；#49084 40162 9.7 秒
        private const int BoundImagesSet = 619348;          // #49162 东南、西南两只
        private const int BoundImagesAppear = 619440;       // #49190
        private const int HeavensEffect = 619532;           // #49209
        private const int HalosSpawn = 619666;              // #49224–49231
        private const int BoundTethers = 620508;            // #49373 连线 249
        private const int LightningLine = 620508;           // #49379
        private const int BoundCast = 620563;               // #49384 40165 9.7 秒
        private const int Burnout = 622208;                 // #49546
        private const int HalosCast = 622652;               // #49628 7.7 秒
        private const int LightningImageVanish = 624608;    // #49891
        private const int FireLine = 626524;                // #50210
        private const int Blastburn = 628524;               // #50361 八人击退
        private const double KnockbackDelay = 0.41;         // 本人 #50361 后 0.41 秒开始位移，0.5 秒移动 15 米
        private const int BoundEffect = 630537;             // #50579
        private const int HalosEffect = 630620;             // #50591
        private const int BoundRelease = 631118;            // #50651 取消连线
        private const int BoundFetters = 631166;            // #50664 40171
        private const int BoundLock = 631644;               // #50743 ModelState 28，#50744 浮游拘束 3.51 秒
        private const int HalosFade = 632672;               // #50794 ActorVisualControl
        private const int BoundCharge = 633216;             // #50814 40166
        private const int HalosDespawn = 634099;            // #50862
        private const int BoundStack = 634545;              // #50914 罪炎
        private const int BoundReset = 634671;              // #50933
        private const int BoundVanish = 636282;             // #51169

        private sealed class HeavensRound
        {
            // 两道细线宽 10、横线余波宽 20、光环半径 5 与 10，来自 BossMod FRU P1BoundOfFaith；分摊半径 6 同出处。
            private static readonly ActionArea NarrowLine = ActionArea.Rectangle(80, 10);
            private static readonly ActionArea WideLine = ActionArea.Rectangle(80, 20);
            private static readonly Vector2 LightningOrigin = new Vector2(40, 100);  // #48015 读条落点
            private static readonly Vector2 FireOrigin = new Vector2(100, 40);       // #49083
            private static readonly Vector2[] BoundPositions = { new Vector2(85.858f, 114.142f), new Vector2(114.142f, 114.142f) };
            private const float LightningHeading = (float)(Math.PI / 2);
            private const float FireHeading = 0;
            private const float FettersSeconds = 3.51f;
            private const float StackRadius = 6;
            private const float Vulnerability = 1.38f;

            private readonly P1FullLogic _fight;
            private readonly P1Plan _plan;
            private readonly SimActor _caster, _lightningImage, _fireImage;
            private readonly SimActor[] _boundImages;

            internal HeavensRound(P1FullLogic fight)
            {
                _fight = fight;
                _plan = fight._plan;
                var free = Enumerable.Range(0, 8).Where(i => i != UtopianRound.ImageIndex(_plan)).Select(i => fight._images[i]).ToArray();
                _caster = free[0];
                _lightningImage = free[1];
                _fireImage = free[2];
                _boundImages = new[] { free[3], free[4] };
            }

            private bool LargeHalo(int index) => _plan.FlameHalo(index) == _plan.HeavensFire;

            internal void AddTo(SimTimeline timeline)
            {
                var heavens = _plan.HeavensFire ? ActionId.光轮召唤_火 : ActionId.光轮召唤_雷;
                timeline
                    .At(At(HeavensImagesSet), () =>
                    {
                        _lightningImage.ActorSetPos(new Vector3(80, 100, 0), LightningHeading);
                        _caster.ActorSetPos(new Vector3(100, 92.5f, 0), 0);
                    }, "光轮召唤分身就位")
                    .At(At(HeavensImagesAppear), () =>
                    {
                        Play(_lightningImage, 7747);
                        Play(_caster, 7747);
                    }, "光轮召唤分身现身")
                    .At(At(HeavensCast), () =>
                    {
                        CastFrom(_caster, heavens, 6.7f);
                        CastFrom(_lightningImage, ActionId.燃烧击_光轮雷, 7.7f, LightningHeading, LightningOrigin);
                        CastFrom(_fight.Helpers[LongCastHelper], ActionId.雷燃爆, 9.4f, LightningHeading, LightningOrigin);
                    }, "光轮召唤与雷燃爆起读")
                    .At(At(FireImageSet), () => _fireImage.ActorSetPos(new Vector3(100, 80, 0), FireHeading), "纵线分身就位")
                    .At(At(FireImageAppear), () => Play(_fireImage, 7747), "纵线分身现身")
                    .At(At(FireCast), () =>
                    {
                        CastFrom(_fireImage, ActionId.燃烧击_光轮火, 7.7f, FireHeading, FireOrigin);
                        CastFrom(_fight.Helpers[LongCastHelper + 1], ActionId.火燃爆_光轮, 9.7f, FireHeading, FireOrigin);
                    }, "火燃爆起读")
                    .At(At(BoundImagesSet), () =>
                    {
                        for (var i = 0; i < 2; i++)
                            _boundImages[i].ActorSetPos(new Vector3(BoundPositions[i], 0), Heading(Center - BoundPositions[i]));
                    }, "分摊分身就位")
                    .At(At(BoundImagesAppear), () => Array.ForEach(_boundImages, image => Play(image, 7747)), "分摊分身现身")
                    .At(At(HeavensEffect), () =>
                    {
                        _caster.ExecuteActionEffect(heavens, _caster, null, null, 1, 0.6f);
                        Voice(_caster, 0x7D28A6); // R2 #49210，同一只召唤分身。
                    }, "光轮召唤结算")
                    .At(At(HalosSpawn), SpawnHalos, "生成光环")
                    .At(At(BoundTethers), () =>
                    {
                        for (var i = 0; i < 2; i++)
                            _boundImages[i].TetherTo(_fight.Party[_plan.Tethered[i]], 249);
                    }, "分摊连线")
                    .At(At(LightningLine), () => Line("雷燃爆细线", NarrowLine, LightningOrigin, LightningHeading,
                        hits => _lightningImage.ExecuteActionEffect(ActionId.燃烧击_光轮雷, _lightningImage, LightningHeading, hits, 8, 2.1f)),
                        "横向细线")
                    .At(At(BoundCast), () => Array.ForEach(_boundImages, image => CastFrom(image, ActionId.罪之连线_光轮, 9.7f)), "分摊读条")
                    .At(At(HeavensCasterVanish), () => Play(_caster, 7737), "召唤分身消失")
                    .At(At(Burnout), () => Line("雷燃爆", WideLine, LightningOrigin, LightningHeading, hits =>
                    {
                        var helper = _fight.Helpers[LongCastHelper];
                        helper.ExecuteActionEffect(ActionId.雷燃爆, helper, LightningHeading, hits, 8, 2.1f);
                    }), "横向宽线")
                    .At(At(LightningImageVanish), () => Play(_lightningImage, 7737), "横线分身消失")
                    .At(At(FireLine), () => Line("火燃爆细线", NarrowLine, FireOrigin, FireHeading,
                        hits => _fireImage.ExecuteActionEffect(ActionId.燃烧击_光轮火, _fireImage, FireHeading, hits, 8, 2.1f)), "纵向细线")
                    .At(At(Blastburn), KnockBack, "火燃爆击退")
                    .At(At(BoundEffect), () => Array.ForEach(_boundImages, image =>
                        image.ExecuteActionEffect(ActionId.罪之连线_光轮, image, null, null, 1, 0.6f)), "分摊读条结算")
                    .At(At(HalosEffect), ResolveHalos, "光环爆炸")
                    .At(At(HalosEffect), () => Play(_fireImage, 7737), "纵线分身消失")
                    .At(At(BoundRelease), () => Array.ForEach(_boundImages, image => image.CancelTether()), "分摊连线消失")
                    .At(At(BoundFetters), Fetters, "浮游拘束")
                    .At(At(BoundCharge), () =>
                    {
                        for (var i = 0; i < 2; i++)
                            _boundImages[i].ExecuteActionEffect(ActionId.急冲刺_光轮, _fight.Party[_plan.Tethered[i]], null, null, 1, 1.1f);
                    }, "分摊冲锋")
                    .At(At(BoundStack), ResolveStacks, "罪炎分摊")
                    .At(At(BoundReset), () => Array.ForEach(_boundImages, image => image.ActorControl(ActorControlCategory.SetModelState, 0)),
                        "分摊分身复原")
                    .At(At(BoundVanish), () => Array.ForEach(_boundImages, image => Play(image, 7737)), "分摊分身消失");

                timeline
                    .At(At(ImageCyclone.Cones[3]) + 0.2, () => _fight.MoveAll(slot => Spot(_plan.OnHeavensSafeSide(HeavensBandPositions[slot]), 0.3f),
                        At(Burnout) - 0.6, At(Burnout) + 0.1), "横线前南北站位")
                    .At(At(Burnout) + 0.1, () => _fight.MoveAll(slot => Spot(BoundPosition(slot, BoundWaitX), 0.3f),
                        At(FireLine) - 1, At(FireLine) + 1.2), "分摊两道就位")
                    .At(At(FireLine) + 1.2, () => _fight.MoveAll(slot => BoundPosition(slot, BoundKnockX),
                        At(Blastburn) - 0.1, At(Blastburn) + KnockbackDelay, urgent: true), "贴近纵线等击退");
            }

            private Vector2 BoundPosition(int slot, float x)
                => _plan.OnHeavensSafeSide(new Vector2(x, _plan.BoundLane(slot)));

            private void Line(string name, ActionArea area, Vector2 origin, float heading, Action<IEnumerable<SimActor>> visual)
                => _fight.Run(_fight.Danger(name, area, origin, heading, result => visual(result.HitActors)));

            private void KnockBack()
            {
                var helper = _fight.Helpers[LongCastHelper + 1];
                helper.ExecuteActionEffect(ActionId.火燃爆_光轮, helper, FireHeading, _fight.Party, 8, 2.1f, damageHits: false);
                _fight.Knockback(Enumerable.Range(0, 8), FireOrigin, FireHeading, At(Blastburn) + KnockbackDelay,
                    () => _fight.MoveAll(slot => _plan.OnHeavensSafeSide(_plan.BoundStack(slot)),
                        At(BoundLock) - 0.3, At(BoundStack) + 0.2, urgent: true), "火燃爆横向击退");
            }

            private void SpawnHalos()
            {
                for (var i = 0; i < HaloPositions.Length; i++)
                {
                    var index = i;
                    var flame = _plan.FlameHalo(i);
                    var position = HaloPositions[i];
                    _fight.SpawnMechanicActor(flame ? 17821u : 17822u, flame ? 9710u : 9711u, (ushort)(flame ? 3095 : 3096),
                        flame ? 0xA55BF6u : 0xA55BF7u, position, Heading(Center - position), halo => ScheduleHalo(halo, index));
                }
            }

            private void ScheduleHalo(SimActor halo, int index)
            {
                var action = LargeHalo(index) ? ActionId.光环_大 : ActionId.光环_小;
                var scheduler = _fight.Scheduler;
                scheduler.Schedule(_fight.Origin + At(HalosCast), () => CastFrom(halo, action, 7.7f), "光环读条");
                scheduler.Schedule(_fight.Origin + At(HalosEffect), () => halo.ExecuteActionEffect(action, halo, null, null, 8, 0.6f), "光环结算");
                scheduler.Schedule(_fight.Origin + At(HalosFade), () => halo.ActorControl(ActorControlCategory.ActorVisualControl, halo.Id, 1, 0, 0x64),
                    "光环淡出");
                scheduler.Schedule(_fight.Origin + At(HalosDespawn), () => _fight.EntityManager.Delete(halo), "回收光环");
            }

            private void ResolveHalos()
            {
                var snapshot = PartySnapshot.Capture(_fight.Party);
                _fight.Run(HaloPositions.Select((position, i) =>
                {
                    var halo = _fight.Danger("光环", ActionArea.Circle(LargeHalo(i) ? 10 : 5), position, 0,
                        result => _fight.EntityManager.ResolveDamageHits(result.HitActors));
                    halo.LockedSnapshot = snapshot;
                    return (SimMechanic)halo;
                }));
            }

            private void Fetters()
            {
                for (var i = 0; i < 2; i++)
                {
                    var image = _boundImages[i];
                    var player = _fight.Party[_plan.Tethered[i]];
                    var heading = Heading(player.Pos - image.Pos);
                    image.ExecuteActionEffect(ActionId.浮游拘束, player, heading, null, 1, 2.1f);
                    _fight.Scheduler.Schedule(_fight.Origin + At(BoundLock), () =>
                    {
                        image.ActorControl(ActorControlCategory.SetModelState, 28);
                        // 与罪壤断相同，状态 2304 本身不锁移动，由拘束分支负责。
                        _fight.EntityManager.SetMovementLockStatus(player, (ushort)StatusId.浮游拘束, FettersSeconds, 0xC8, image);
                        player.SuspendBehavior(FettersSeconds);
                    }, "浮游拘束附加");
                }
            }

            private void ResolveStacks()
                => _fight.Run(Enumerable.Range(0, 2).Select(i =>
                {
                    var target = _plan.Tethered[i];
                    var group = Enumerable.Range(0, 8).Where(slot => _plan.BoundGroup[slot] == _plan.BoundGroup[target]).ToArray();
                    return (SimMechanic)_fight.OnPlayer("罪炎分摊", target, StackRadius, group, ActionId.罪炎_光轮, i, Vulnerability);
                }));
        }
    }
}
