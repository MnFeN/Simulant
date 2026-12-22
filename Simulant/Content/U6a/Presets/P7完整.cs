using Simulant.Content.U6a.EntityDefs;
using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Mechanics;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Presets
{
    [PhaseSelectionOrder(7.9)]
    internal sealed class P7完整 : U6aPreset
    {
        public override string Name => "P7 完整阶段";
        public override string Description => "连续练习 P7 完整机制。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(BaitOrder), "三剑一体接刀顺序", TrinityOrder.MeleeRangedHealers,
                (TrinityOrder.MeleeRangedHealers, "轮流：D12 - D34 - H12"),
                (TrinityOrder.HealersMeleeRanged, "轮流：H12 - D12 - D34"),
                (TrinityOrder.MeleeRanged, "轮流：D12 - D34")),
            Choice(nameof(TowerOrder), "三塔轮次", BackTower.MT,
                "后两轮选择 116 时，双 T 按所选顺序轮流开无敌单踩后塔。",
                (BackTower.MT, "332 - 116 - 116（MT 先无敌）"),
                (BackTower.ST, "332 - 116 - 116（ST 先无敌）"),
                (BackTower.Shared, "每轮 332")),
            new CheckBoxOption(nameof(SkipTransition), "跳过 P6 转场", true, "跳过转场时会从异史终结判定前开始，否则播放完整转场。\n（异史终结需要保留为时间轴起点，不可再缩短）"),
            new CheckBoxOption(nameof(PlayEnrage), "直至无尽顿悟剑狂暴结算", false)
        };

        private const uint TotemItemId = 36810;

        // 本体血量曲线以异史终结结算为零点。
        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0, Npcs.龙威骑神托尔丹.MaxHp), (9.970, 12175509), (21.977, 11321577), (33.991, 10623101),
            (46.029, 10061470), (58.155, 9390511), (70.181, 8935917), (82.256, 7953291),
            (94.281, 6728817), (106.391, 6166753), (118.752, 5671416), (130.877, 5101518),
            (143.000, 4522207), (155.104, 3954732), (167.116, 3351555), (179.289, 2715641),
            (191.332, 2191144), (203.357, 1213326), (215.450, 373061), (222.554, 8005));

        public TrinityOrder BaitOrder { get; set; }
        public BackTower TowerOrder { get; set; }
        public bool SkipTransition { get; set; } = true;
        public bool PlayEnrage { get; set; }

        private static readonly Vector2 InitialBossPosition = Center + new Vector2(0, -12);

        protected override (int MT, int ST) InitialTankEnmity => (99, 100);
        protected override int HelperCount => P71百京核爆剑.ExaflareHelperCount;

        // 以异史终结为零点，两条转场动作同时起播。
        private const double TransitionStart = -24.738;
        private const ushort ThordanP7Timeline = 0x11DD;
        private const ushort PreviousThordanTimeline = 0x11DE;

        protected override void OnStart()
        {
            var previous = Scene.PrepareThordanTransition(InitialBossPosition);

            // 由于碎屏动画属于一段 30 多秒动作，所以正常模拟时通过时间轴调度器调节，只播放最后两秒
            // 此外也支持完整转场的时间轴，用于衔接其他阶段
            if (SkipTransition)
            {
                PreparePhase(π);
                // 在旧形态第 725 帧和新形态第 738 帧的斩击特效之前接入。
                var startFrame = (float)((Elapsed - TransitionStart) * 30);
                Scene.ThordanP7.PlayTimelineFromFrame(ThordanP7Timeline, startFrame);
                previous.PlayTimelineFromFrame(PreviousThordanTimeline, startFrame);
            }
            else
            {
                SetEnvironment(Scene.P6);
                var (alphinaud, estinien, leftEye, rightEye) = Scene.PrepareDragonEyes();
                PreparePhase(π, 26.690);
                PlayTransition(previous, alphinaud, estinien, leftEye, rightEye);
            }
            ScheduleAtOrNow(-1.166, () => SetBgm(1), "异史终结前音乐停止");
            ScheduleAtOrNow(-0.101, PositionCaster, "异史终结施法者就位");
            ScheduleAtOrNow(6.192, previous.Despawn, "骑神托尔丹退场");
        }

        private void PositionCaster() => Scene.Helpers[2].ActorSetPos(new Vector3(InitialBossPosition, 0), 0);

        private void PlayTransition(SimActor previous, SimActor alphinaud, SimActor estinien, SimActor leftEye, SimActor rightEye)
        {
            leftEye.TetherTo(estinien, 0xB2);
            rightEye.TetherTo(estinien, 0xB3);
            alphinaud.BeginCast(Actions.阿尔菲诺_龙眼, target: leftEye, omenPosition: leftEye.Pos3D);
            ScheduleAtOrNow(TransitionStart, () =>
            {
                // 双人动作由客户端同时起播，不额外生成两条单人动作日志。
                Scene.ThordanP7.Entity.PlayBlendTimeline(ThordanP7Timeline);
                previous.Entity.PlayBlendTimeline(PreviousThordanTimeline);
                alphinaud.Execute(Actions.阿尔菲诺_龙眼, leftEye);
            }, "骑神托尔丹开始转场");
            ScheduleAtOrNow(-22.418, () => alphinaud.FaceNetwork(-157.6f.Deg()), "阿尔菲诺转身");
            ScheduleAtOrNow(-22.136, () => alphinaud.FaceNetwork(-138.8f.Deg()), "阿尔菲诺面向骑神");
            ScheduleAtOrNow(-21.635, () => Scene.EntityManager.CombatLog?.BattleTalk(previous.Id, _host.ZoneService.ContentDirectorId,
                (ushort)Npcs.骑神托尔丹_转场.BNpcNameId, 0x7F67, 4000, 0, 2, 0, 0), "记录骑神托尔丹转场对白");
            ScheduleAtOrNow(-19.616, () => Yell(0x3513), "阿尔菲诺第一次喊话");
            ScheduleAtOrNow(-19.432, () => alphinaud.PlayTimeline(0x296A), "阿尔菲诺转场动作");
            ScheduleAtOrNow(-15.828, () =>
            {
                SetWeather(Scene.P6转场.Weather, 3);
                alphinaud.SetModelState(Npcs.阿尔菲诺受冲击);
                estinien.SetModelState(Npcs.埃斯蒂尼安受冲击);
                PositionCaster();
            }, "冲击波前切换转场天气");
            ScheduleAtOrNow(-15.729, () =>
            {
                Scene.Helpers[2].Execute(Actions.冲击波);
                estinien.PlayTimeline(0x290C);
                alphinaud.PlayTimeline(0x22FC);
            }, "冲击波");
            AbsorbEyes(previous, leftEye, rightEye);
            ScheduleAtOrNow(-14.261, () => Yell(0x3517), "阿尔菲诺第二次喊话");
            ScheduleAtOrNow(-12.179, () =>
            {
                alphinaud.Entity.PlayBlendTimeline(0x1E42);
                estinien.Entity.PlayBlendTimeline(0x1E39);
            }, "阿尔菲诺与埃斯蒂尼安转场动作");
            ScheduleAtOrNow(-10.146, () => Yell(0x351D), "阿尔菲诺第三次喊话");
            ScheduleAtOrNow(0.932, () => SetWeather(Phase.Weather, 0), "切换至 P7 天气");
            ScheduleAtOrNow(2.168, alphinaud.Despawn, "阿尔菲诺退场");
            ScheduleAtOrNow(2.168, estinien.Despawn, "埃斯蒂尼安退场");

            void Yell(ushort text) => Scene.LogNpcYell(alphinaud.Id, (ushort)Npcs.阿尔菲诺.BNpcNameId, text);
        }

        private void AbsorbEyes(SimActor previous, SimActor leftEye, SimActor rightEye)
        {
            ScheduleAtOrNow(-15.462, () =>
            {
                Scene.EntityManager.SpawnNetworkBNpc(Npcs.龙眼_转场.At(new Vector2(104, 122), πf),
                    eye => Absorb(eye, Actions.龙眼吸收_第二颗, πf, -13.645, -10.063, -9.028));
                Scene.EntityManager.SpawnNetworkBNpc(Npcs.龙眼_转场.At(new Vector2(105, 120.5f), πf),
                    eye => Absorb(eye, Actions.龙眼吸收_第一颗, πf, -13.729, -10.329, -9.028));
            }, "场南龙眼出现");
            ScheduleAtOrNow(-15.012, () => leftEye.FaceNetwork(-64.4f.Deg()), "邪龙左眼转身");
            ScheduleAtOrNow(-15.012, () => rightEye.FaceNetwork(64.1f.Deg()), "邪龙右眼转身");
            ScheduleAtOrNow(-14.095, () => leftEye.FaceNetwork(-96.8f.Deg()), "邪龙左眼转向骑神");
            ScheduleAtOrNow(-14.012, () => leftEye.CancelTether(), "邪龙左眼断线");
            ScheduleAtOrNow(-13.828, () => rightEye.FaceNetwork(127.5f.Deg()), "邪龙右眼转向骑神");
            ScheduleAtOrNow(-13.729, () => rightEye.CancelTether(), "邪龙右眼断线");
            ScheduleAtOrNow(-13.729, () => leftEye.FaceNetwork(-140.2f.Deg()), "邪龙左眼面向骑神");
            ScheduleAtOrNow(-13.545, () => rightEye.FaceNetwork(140.2f.Deg()), "邪龙右眼面向骑神");
            Absorb(leftEye, Actions.邪龙之眼吸收, -140.2f.Deg(), -13.929, -10.945, -9.862);
            Absorb(rightEye, Actions.邪龙之眼吸收, 140.2f.Deg(), -13.729, -10.713, -9.411);

            void Absorb(SimActor eye, ActionDef action, float heading, double hit, double fade, double exit)
            {
                ScheduleAtOrNow(hit, () => eye.Execute(action, previous, heading), "骑神吸收龙眼");
                ScheduleAtOrNow(fade, () => eye.ActorControl(ActorControlCategory.ActorVisualControl, eye.Id, 1, 0, 100), "龙眼淡出");
                ScheduleAtOrNow(exit, eye.Despawn, "龙眼退场");
            }
        }

        internal override int BaitSlot(int group)
        {
            switch (BaitOrder)
            {
                case TrinityOrder.HealersMeleeRanged:
                    return 2 + 2 * (group % 3);
                case TrinityOrder.MeleeRanged:
                    return group % 2 == 0 ? 4 : 6;
                default:
                    return 2 + 2 * ((group + 1) % 3);
            }
        }

        private BackTower TowerForRound(int occurrence)
        {
            if (occurrence == 1 || TowerOrder == BackTower.Shared)
                return BackTower.Shared;
            if (occurrence == 2)
                return TowerOrder;
            return TowerOrder == BackTower.MT ? BackTower.ST : BackTower.MT;
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            if (!PlayEnrage)
                timeline.At(0, () => HpTrack.Play(Scene.ThordanP7, Origin), "开始回放本体血量");

            timeline.At(0, () => Scene.Helpers[2].Execute(Actions.异史终结), "异史终结");
            // 0x11DD 在第 820 帧隐去本体，第 860 帧继续播放碎屏特效。回中时保留动作自身的显隐。
            timeline.At(4.939, () => Scene.ThordanP7.ActorSetPos(new Vector3(Center, 0), 0), "龙威骑神托尔丹回中");
            timeline.At(5.991, () => Scene.EntityManager.CombatLog?.BattleTalk(0, _host.ZoneService.ContentDirectorId,
                0x118E, 0x7F72, 5000, 0, 0x702, 0, 0), "记录诗人开场对白");
            const double targetableAt = 8.992;
            timeline.At(targetableAt, () => Scene.ThordanP7.SetTargetable(true), "龙威骑神托尔丹可选中");
            timeline.At(9.074, () => Scene.ThordanP7.PlayTimeline(0x1E43), "阶段开场演出");
            if (PlayerSlot != Role8.MT)
                timeline.At(targetableAt + 1, () => Scene.MT.Provoke(Scene.ThordanP7), "开场 MT 挑衅");
            timeline.At(12.059, () => SetBgm(Phase.BGM), "切换至 P7 战斗音乐");
            timeline.At(13.208, () => LogThordanTalk(0x7F69), "记录百京核爆剑对白");
            timeline.At(34.321, () => LogThordanTalk(0x7F6A), "记录死亡轮回剑对白");
            timeline.At(58.865, () => LogThordanTalk(0x7F6B), "记录十亿核爆剑对白");
            timeline.At(219.727, () => LogThordanTalk(0x7F6C), "记录无尽顿悟剑对白");

            var starts = new[] { 13.275, 34.404, 58.966, 92.133, 113.388, 138.839, 172.075, 193.222 };
            var trinity = new[] { 28.461, 52.980, 86.118, 107.314, 132.849, 165.985, 187.217, 213.755 };
            const double enrage = 219.828;
            timeline.At(0, () =>
            {
                var north = OutsideHitbox(Scene.ThordanP7.Entity.HitboxRadius, π);
                MoveAll(slot => slot < 2 ? north : Scene.Party[slot].Pos, 0, starts[0], urgent: true);
            }, "保持地火起始站位");
            for (var i = 0; i < starts.Length; i++)
            {
                var start = starts[i];
                var occurrence = i / 3 + 1;
                var nextCast = i + 1 < starts.Length ? starts[i + 1] : enrage;
                var nextTank = 0;
                timeline.At(trinity[i] + 三剑一体.SecondHitDelay + 0.12, HoldCardinal, $"第 {i + 1} 组三剑一体后保持正点");
                if (i + 1 < starts.Length)
                    timeline.At(nextCast + 0.1, SwapTanks, $"第 {i + 1} 组三剑一体后换坦");

                void HoldCardinal()
                {
                    var order = Scene.EnmitySlots();
                    nextTank = order.Second;
                    var heading = Center.HeadingTo(Scene.Party[order.First].Pos).RadToDir4().Dir4ToRad();
                    Move(order.First, OutsideHitbox(Scene.ThordanP7.Entity.HitboxRadius, heading),
                        nextCast - 0.12, nextCast, urgent: true);
                }

                void SwapTanks()
                {
                    // 等下一轮读条锁定正面，再由上一组的二仇挑衅。已经换过仇恨时保持现状。
                    if (nextTank < 2 && nextTank != Self && Scene.EnmitySlots().Second == nextTank)
                        Scene.Party[nextTank].Provoke(Scene.ThordanP7);
                }

                switch (i % 3)
                {
                    case 0:
                        var group = i;
                        timeline.At(start, () => Play(P71百京核爆剑.Build(this, group, trinity[group] - start)),
                            $"第 {occurrence} 轮百京核爆剑");
                        continue;
                    case 1:
                        timeline.At(start - 0.1, () => Scene.ThordanP7.SetModelState(Npcs.托尔丹举剑),
                            $"第 {occurrence} 轮死亡轮回剑举剑");
                        timeline.At(start, () => Play(P72死亡轮回剑.Build(this, occurrence, TowerForRound(occurrence))),
                            $"第 {occurrence} 轮死亡轮回剑");
                        break;
                    case 2:
                        var firstHit = trinity[i] - start;
                        timeline.At(start, () => Play(P73十亿核爆剑.Build(this, occurrence, firstHit)),
                            $"第 {occurrence} 轮十亿核爆剑");
                        break;
                }
                timeline.At(trinity[i] - 三剑一体.Lead, 三剑一体.Build(this, i));
            }

            timeline.At(enrage, () => Play(BuildEnrage()), "无尽顿悟剑");
            if (PlayEnrage)
                return timeline;
            timeline.At(222.722, () =>
            {
                Scene.ThordanP7.StopCasting();
                Scene.DefeatBoss(Scene.ThordanP7);
            }, "击败龙威骑神托尔丹");
            timeline.At(222.775, () =>
            {
                for (var i = 0; i < 3; i++)
                    Scene.Helpers[i].StopCasting();
                Scene.LogDutyComplete();
            }, "取消无尽顿悟剑三塔并记录过本");
            timeline.At(222.821, () => SetEnvironment(Scene.Complete, 2), "切换至过本场景");
            const double completeAt = 224;
            timeline.At(completeAt, Complete, "完成练习");
            timeline.At(completeAt + 1, () => Scene.Party[Self].ShowItemGain(TotemItemId, 1), "获得龙诗图腾");
            timeline.At(230.807, () => Scene.ThordanP7.ActorControl(ActorControlCategory.DeadFadeOut), "龙威骑神托尔丹死亡淡出");
            timeline.At(232.343, () => Scene.ThordanP7.Despawn(), "回收龙威骑神托尔丹");
            return timeline;
        }

        private void LogThordanTalk(ushort text)
            => Scene.EntityManager.CombatLog?.BattleTalk(Scene.ThordanP7.Id, _host.ZoneService.ContentDirectorId,
                (ushort)Npcs.龙威骑神托尔丹.BNpcNameId, text, 4000, 0, 2, 0, 0);

        private SimTimeline BuildEnrage()
        {
            var timeline = new SimTimeline();
            var front = Scene.MainTankDirection;
            var heading = (float)front.Heading();
            var directions = P7SwordDirections(front);
            var centers = directions.Select(SwordCenter).ToArray();
            var actions = new[] { Actions.无尽顿悟剑_左塔, Actions.无尽顿悟剑_右塔, Actions.无尽顿悟剑_后塔 };
            timeline.At(0, () =>
            {
                Scene.ThordanP7.BeginCast(Actions.无尽顿悟剑_读条, heading);
                for (var i = 0; i < 3; i++)
                    Scene.CastAt(i, actions[i], centers[i], 0, omenDelay: TowerOmenDelays[i]);
            }, "无尽顿悟剑读条");
            if (!PlayEnrage)
                return timeline;

            var positions = directions.Select(direction => TowerPosition(direction, inside: true)).ToArray();
            var firstSoakers = new[] { 2, 3, 4 };
            var secondSoakers = new[] { 5, 6, 7 };
            var spent = new HashSet<SimActor>();

            timeline.At(0.93, () =>
            {
                for (var i = 0; i < firstSoakers.Length; i++)
                    Move(firstSoakers[i], positions[i], 10.44, 10.90);
                foreach (var slot in AllSlots.Except(firstSoakers))
                    Move(slot, SimPosition.Ellipse(Center, 0.22f), 10.44, 13.92);
            }, "无尽顿悟剑安排三座单人塔");
            timeline.At(9.99, () => Scene.ThordanP7.Execute(Actions.无尽顿悟剑_读条, heading: heading), "无尽顿悟剑起手");
            timeline.At(10.69, () =>
            {
                var snapshot = Survivors();
                for (var i = 0; i < centers.Length; i++)
                    HitEnrageTower(snapshot, i, actions[i]);
            }, "无尽顿悟剑三塔结算");
            timeline.At(10.8, () =>
            {
                for (var i = 0; i < secondSoakers.Length; i++)
                    Move(secondSoakers[i], positions[i], 13.68, 13.98);
            }, "无尽顿悟剑安排后续踩塔");
            var pulses = new[] { (Swing: 13.11, Hit: 13.92, Blast: 14.99), (Swing: 16.16, Hit: 16.97, Blast: 18.05) };
            for (var pulse = 0; pulse < pulses.Length; pulse++)
            {
                var timing = pulses[pulse];
                var final = pulse == pulses.Length - 1;
                var empty = new List<int>();
                timeline.At(timing.Swing, () => Scene.ThordanP7.Execute(Actions.无尽顿悟剑_挥剑, heading: heading), "无尽顿悟剑挥剑");
                timeline.At(timing.Hit, () =>
                {
                    var snapshot = Survivors();
                    for (var i = 0; i < centers.Length; i++)
                        if (!HitEnrageTower(snapshot, i, Actions.无尽顿悟剑_塔内攻击))
                            empty.Add(i);
                }, "无尽顿悟剑塔内攻击");
                timeline.At(timing.Blast, ResolveMissedTowers, "无尽顿悟剑漏塔结算");

                void ResolveMissedTowers()
                {
                    if (empty.Count != 0)
                    {
                        var snapshot = Survivors();
                        foreach (var i in empty)
                            HitEnrageTower(snapshot, i, Actions.无尽顿悟剑_狂暴);
                    }
                    if (final)
                        throw new SimMechanicFailedException("无尽顿悟剑狂暴");
                }
            }
            return timeline;

            // 倒下的队员不计入后续波次，保留其他队员原有的槽位。
            PartySnapshot Survivors()
                => PartySnapshot.Capture(Scene.Party.Select(actor => spent.Contains(actor) ? null : actor));

            bool HitEnrageTower(PartySnapshot snapshot, int tower, ActionDef action)
            {
                var result = Scene.Helpers[tower].ExecuteFrom(action, centers[tower], 0, snapshot: snapshot);
                spent.UnionWith(result.HitActors.Where(actor => !actor.JudgementInvulnerable));
                return result.Hits.Count != 0;
            }
        }
    }

    internal enum TrinityOrder
    {
        MeleeRangedHealers,
        HealersMeleeRanged,
        MeleeRanged
    }
}
