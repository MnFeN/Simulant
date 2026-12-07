using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    /// <summary>P1 首领、小队准备与罪壤断轮次的共用宿主。</summary>
    internal abstract class U7aP1ExerciseLogic : U7aEarlyExerciseLogic
    {
        private readonly FallOfFaithRound _fallOfFaith;

        protected override uint BossBaseId => 17819;
        protected override uint BossNameId => 9707;
        protected override uint BossLayoutId => 0xA55BF4;
        protected override ushort? BossModel => 3021;
        /// <summary>罪壤断改为奇数线去西、偶数线去东，开场两列随之改为南北两行。</summary>
        protected virtual bool FallOfFaithEastWest => false;

        protected U7aP1ExerciseLogic(PluginHost host, SimPresetBase preset, double fallOfFaithOffset, int helperCount = 4)
            : base(host, preset, helperCount)
            => _fallOfFaith = new FallOfFaithRound(this, fallOfFaithOffset);

        protected override void PreparePlan() => _fallOfFaith.PreparePlan();

        protected override SimPosition InitialPartyPosition(int slot) => FallOfFaithRound.QueuePosition(slot, FallOfFaithEastWest);

        protected override void PrepareAdditionalActors(Action ready) => _fallOfFaith.PrepareActors(ready);

        protected override void SchedulePrelude() => _fallOfFaith.ScheduleFirstLink();

        protected void AddFallOfFaith(SimTimeline timeline) => _fallOfFaith.AddTo(timeline);

        private sealed class FallOfFaithRound
        {
            private const StatusId Fetters = StatusId.浮游拘束;
            private const float FettersDuration = 3.956f;
            private const double FirstCloneEntrance = 1.9;
            private const double CloneInterval = 2.51;
            private const double FirstLinkAt = -0.130;
            private static readonly int[] WestPriority = { 2, 3, 0, 1 }; // H1、H2、MT、ST
            private static readonly int[] EastPriority = { 4, 5, 6, 7 }; // D1、D2、D3、D4

            private readonly U7aP1ExerciseLogic _fight;
            private readonly double _offset;
            private readonly SimActor[] _clones = new SimActor[3];
            private readonly Vector2[] _lockedPositions = new Vector2[4];
            private readonly float[] _chargeHeadings = new float[4];
            private int[] _targets;
            private int[] _free;
            private bool[] _fire;

            internal FallOfFaithRound(U7aP1ExerciseLogic fight, double offset)
            {
                _fight = fight;
                _offset = offset;
            }

            internal void PreparePlan()
            {
                var slots = Enumerable.Range(0, 8).OrderBy(_ => _fight.Random.Next()).ToArray();
                _targets = slots.Take(4).ToArray();
                var unlinked = slots.Skip(4).ToArray();
                // 西列（东西分组时为北行）优先补奇数线，东列（南行）优先补偶数线。
                var north = WestPriority.Where(unlinked.Contains).ToArray();
                var south = EastPriority.Where(unlinked.Contains);
                var southFill = Math.Max(0, north.Length - 2);
                _free = north.Skip(southFill).Concat(south).Concat(north.Take(southFill)).ToArray();
                _fire = Enumerable.Range(0, 4).Select(_ => _fight.Random.Next(2) == 0).ToArray();
            }

            internal void PrepareActors(Action ready)
            {
                var actorReady = WhenAllActorsReady(_clones.Length, ready);
                for (var i = 0; i < _clones.Length; i++)
                {
                    var index = i;
                    _fight.SpawnMechanicActor(17820, 9708, 3021, 0xA55BF5, Center + new Vector2(0, -30), 0, actor =>
                    {
                        _clones[index] = actor;
                        actorReady();
                    });
                }
            }

            internal void ScheduleFirstLink()
            {
                _fight.BeforeOpening(_offset - 3.7, () => _fight.MoveAll(slot => QueuePosition(slot, EastWest),
                    _offset + FirstLinkAt, _offset + 9, urgent: true), "罪壤断全队先排两列");
                _fight.BeforeOpening(_offset + FirstLinkAt, () => Link(0, _fight.Oracle, FirstLinkAt), "罪壤断第一道连线");
            }

            internal void AddTo(SimTimeline timeline)
            {
                var round = new SimTimeline().At(0, BuildFallOfFaith(_fight.Oracle, 0, 0));
                for (var i = 0; i < _clones.Length; i++)
                {
                    var entrance = FirstCloneEntrance + CloneInterval * i;
                    round.At(entrance, BuildCloneFallOfFaith(_clones[i], i + 1, entrance));
                }

                round.At(13.56, () => PositionSide(2, 14.92, 19.1), "奇数线换位");
                round.At(16.69, () => PositionSide(3, 17.45, 21.6), "偶数线换位");
                timeline.At(_offset, round);
            }

            private SimTimeline BuildCloneFallOfFaith(SimActor clone, int wave, double entrance)
            {
                const double appearAt = 0.1;
                const double tetherAt = appearAt + 1.035;
                var point = Center + Direction(Math.PI + (2 - wave) * Math.PI / 4) * 20;
                return new SimTimeline()
                    .At(0, () => clone.ActorSetPos(new Vector3(point, 0), Heading(Center - point)), "分身移至入场位置")
                    .At(appearAt, () =>
                    {
                        Play(clone, 7747);
                        _fight.EntityManager.SetEnemyListVisibility(clone, true);
                    }, "绝命战士分身现身")
                    .At(tetherAt, () => Link(wave, clone, entrance + tetherAt), "罪壤断连线")
                    .At(tetherAt + 0.055, BuildFallOfFaith(clone, wave, entrance + tetherAt + 0.055));
            }

            private SimTimeline BuildFallOfFaith(SimActor caster, int wave, double castAt)
            {
                const double castDuration = 8.7;
                const double castEffectAt = castDuration + 0.3;
                const double lockAt = castEffectAt + 0.58;
                const double chargeAt = lockAt + 2.055;
                const double hitDelay = 1.37;
                const double hitAt = chargeAt + hitDelay;
                var fire = _fire[wave];
                var castAction = fire ? ActionId.罪壤断_火读条 : ActionId.罪壤断_雷读条;
                var chargeAction = fire ? ActionId.急冲刺_火 : ActionId.急冲刺_雷;
                var timeline = new SimTimeline()
                    .At(0, () => CastFrom(caster, castAction, (float)castDuration), "罪壤断读条")
                    .At(castEffectAt, () => caster.ExecuteActionEffect(castAction, caster, null, null, 1, 0.6f), "罪壤断读条结算")
                    .At(lockAt, () => Lock(wave, caster), "解除连线并施加浮空拘束")
                    .After(0.52, () => caster.ActorControl(ActorControlCategory.SetModelState, 28), "施法者蓄力姿态")
                    .At(chargeAt, () => caster.ExecuteActionEffect(chargeAction, _fight.Party[_targets[wave]], _chargeHeadings[wave], null, 1, 3.1f),
                        "雷火冲锋")
                    .After(hitDelay, () => ResolveHit(wave), "火线分摊或雷线点名结算")
                    .After(0.12, () => caster.ActorControl(ActorControlCategory.SetModelState, 0), "施法者恢复姿态");

                if (!fire)
                {
                    timeline.At(lockAt, () => PositionSide(wave, castAt + hitAt - 0.2, castAt + hitAt + 0.45, spread: true),
                        "雷线队尾向两侧分散");
                    timeline.At(hitAt + 0.33, () => ResolveLightningCones(wave), "雷线三道扇形结算");
                }
                if (wave != 0)
                {
                    timeline.At(hitAt + 1.72, () => Play(caster, 7737), "绝命战士分身退场")
                        .After(1.1, () => _fight.EntityManager.SetEnemyListVisibility(caster, false), "分身退出敌对列表")
                        .After(0.4, () => _fight.EntityManager.Delete(caster), "回收分身");
                }
                return timeline;
            }

            private bool EastWest => _fight.FallOfFaithEastWest;

            internal static SimPosition QueuePosition(int slot, bool eastWest)
            {
                var west = slot < 4;
                var index = Array.IndexOf(west ? WestPriority : EastPriority, slot);
                return Spot(Center + Orient(new Vector2(west ? -7 : 7, (index - 1.5f) * 3), eastWest), 0.2f);
            }

            /// <summary>南北分组的站位沿对角线翻转即为东西分组。</summary>
            private static Vector2 Orient(Vector2 offset, bool eastWest) => eastWest ? new Vector2(offset.Y, offset.X) : offset;

            private void Link(int wave, SimActor actor, double at)
            {
                actor.TetherTo(_fight.Party[_targets[wave]], _fire[wave] ? 249u : 287u);
                var side = wave % 2;
                var hold = side == 0 ? 13.4 : 16.5;
                MoveInLine(_targets[wave], side, wave / 2, at + 3, hold, stack: true);
                if (wave != _targets.Length - 1)
                    return;

                // 四条线全部可见后，未点名者才知道是否要跨侧补位。
                for (var i = 0; i < _free.Length; i++)
                    MoveInLine(_free[i], i / 2, 2 + i % 2, at + 3, i < 2 ? 13.4 : 16.5, stack: true);
            }

            private int[] Group(int wave)
            {
                var side = wave % 2;
                return new[] { _targets[wave], _targets[wave ^ 2], _free[side * 2], _free[side * 2 + 1] };
            }

            private void PositionSide(int wave, double arrive, double hold, bool spread = false)
            {
                var group = Group(wave);
                for (var i = spread ? 2 : 0; i < group.Length; i++)
                    MoveInLine(group[i], wave, i, arrive, hold, stack: !spread);
            }

            private void MoveInLine(int slot, int wave, int index, double arrive, double hold, bool stack)
                => _fight.Move(slot, Spot(Center + Orient(Position(wave, index, stack), EastWest), 0.2f),
                    _offset + arrive, _offset + hold, urgent: true);

            private static Vector2 Position(int wave, int index, bool stack)
            {
                var axis = new Vector2(0, wave % 2 == 0 ? -1 : 1);
                if (index == 0)
                    return axis * 5;
                if (index == 1)
                    return axis * 8;
                var across = new Vector2(index == 2 ? -axis.Y : axis.Y, 0);
                return stack ? axis * 9 + across * 0.75f : axis * 5 + across * 2.8f;
            }

            private void Lock(int wave, SimActor actor)
            {
                var slot = _targets[wave];
                var player = _fight.Party[slot];
                _lockedPositions[wave] = player.JudgementPosition;
                _chargeHeadings[wave] = Heading(_lockedPositions[wave] - actor.Pos);
                actor.CancelTether();
                actor.ActorMove(actor.Pos3D, _chargeHeadings[wave], 0);
                actor.ExecuteActionEffect(ActionId.浮游拘束, player, _chargeHeadings[wave], null, 1, 2.1f);
                // 回放 A 的首次拘束另有拉向当前位置的单体效果，落点仍用拘束快照。
                if (wave == 0)
                    _fight.Helper(0, _lockedPositions[wave]).ExecuteActionEffect(ActionId.浮游拘束_追加, player, 0, null, 1, 1.1f);
                // 原生效果中另有拘束分支；Status 2304 本身没有 LockMovement 位。
                _fight.EntityManager.SetMovementLockStatus(player, (ushort)Fetters, FettersDuration, 0xC8, actor);
                player.SuspendBehavior(FettersDuration);
            }

            private void ResolveHit(int wave)
            {
                var target = _targets[wave];
                var position = _lockedPositions[wave];
                if (!_fire[wave])
                {
                    var helper = _fight.Helper(0, position);
                    var actor = _fight.Party[target];
                    helper.ExecuteActionEffect(ActionId.罪雷, actor, 0, new[] { actor }, 1, 3.1f);
                    _fight.RefreshStatus(target, MagicVulnerability, 3.955f, helper);
                    return;
                }

                var snapshot = PartySnapshot.Capture(_fight.Party);
                var nearest = Nearest(snapshot, position, 1, slot => slot != target)[0];
                var heading = Heading(snapshot.Get(nearest).Position - position);
                var mechanic = _fight.HitArea("火线四人分摊", ActionArea.Cone(60, 90), position, heading, result =>
                {
                    var helper = _fight.Helper(0, position, heading);
                    helper.ExecuteActionEffect(ActionId.罪烈焰, helper, heading, result.HitActors, 8, 0.6f);
                    _fight.Vulnerability(result, helper, 3.955f);
                }, Group(wave));
                mechanic.LockedSnapshot = snapshot;
                _fight.Run(mechanic);
            }

            private void ResolveLightningCones(int wave)
            {
                var snapshot = PartySnapshot.Capture(_fight.Party);
                var target = _targets[wave];
                var position = _lockedPositions[wave];
                var group = Group(wave);
                _fight.Run(Nearest(snapshot, position, 3, slot => slot != target).Select((slot, i) =>
                {
                    var heading = Heading(snapshot.Get(slot).Position - position);
                    var cone = _fight.HitArea("雷线扇形", ActionArea.Cone(60, 120), position, heading, result =>
                    {
                        var helper = _fight.Helper(i + 1, position, heading);
                        helper.ExecuteActionEffect(ActionId.弓形冲波, helper, heading, result.HitActors, 1, 0.6f);
                        _fight.Vulnerability(result, helper, 3.955f);
                    }, group.Contains(slot) ? new[] { slot } : Array.Empty<int>());
                    cone.Exclude = _fight.Party[target];
                    cone.LockedSnapshot = snapshot;
                    return (SimMechanic)cone;
                }));
            }
        }
    }
}
