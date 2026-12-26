using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>从欧米茄系统关闭开始，处理三轮波动炮和两次速射式波动炮，至蓝屏结算。</summary>
    [PhaseSelectionOrder(4)]
    internal sealed class P4蓝屏 : U6bPreset
    {
        public override PhaseData Phase => Scene.P4;
        public override string Name => "P4 蓝屏";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 26);
        public override string Description =>
            "国服解法：由北向南 T 远 H 近；同侧双点名时，靠南的点名者与对侧近战换位分摊。\n" +
            "T 可以北侧单吃分摊。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option()
        };

        // 单练沿用 P4 天气，场地效果从 P3 末尾开始，先关闭 0x14，等系统关闭后再播放。
        public override IReadOnlyList<ushort?> InitialMapEffects => Scene.P3.MapEffectFlags;
        protected override bool KeepPlayerPosition => true;
        protected override double StartDelay => 0;

        // 八束追击读条期间另有八束分散，第三轮还会同时开始速射式波动炮。
        protected override int HelperCount => 20;

        private const double RestartAt = 7.1;
        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0, Npcs.欧米茄_P4.MaxHp), (4.671, 4490598), (9.129, 4177938), (14.842, 3720682),
            (19.251, 3313462), (24.786, 2984563), (29.770, 2733067), (34.863, 2424939),
            (39.838, 2169012), (44.939, 1692131), (49.789, 1239772), (54.978, 744517));

        /// <summary>按 MT、ST、H1、H2、D1～D4 的小队槽位记录分散方向。</summary>
        private static readonly int[] SpreadDir16BySlot = { 3, 13, 5, 11, 6, 10, 4, 12 };

        /// <summary>
        /// 0、1 是左、右分摊位，2、3 是各自南北镜像的坦克单吃位。
        /// </summary>
        private static readonly int[] StackDir16s = { 7, 9, 1, 15 };

        protected override void PrepareBosses() => Scene.PrepareP4Omega();

        internal override SimPosition InitialPartyPosition(int slot) => SimPosition.Ellipse(Center, 10);

        protected override void SetOpeningEnmity() => Scene.StartP34Combat();

        internal override SimTimeline BuildExercise()
        {
            var timeline = BuildMechanic();
            timeline.At(RestartAt, () => HpTrack.Play(Scene.OmegaP34, Origin + RestartAt), "重启后开始回放血量");
            timeline.At(63.5, Complete, "蓝屏结束");
            return timeline;
        }

        /// <summary>以 7B47 为零点。停机、重启和蓝屏使用同一具欧米茄本体。</summary>
        internal SimTimeline BuildMechanic()
        {
            var boss = Scene.OmegaP34;
            var timeline = new SimTimeline();
            timeline.At(0, ShutDown, "系统关闭");
            timeline.At(0, () => MoveAll(SpreadPosition, (2.1, RestartAt), 22.15), "波动炮八方分散");
            timeline.At(0.8, () => boss.SetModelState(4), "欧米茄停机");
            timeline.At(1.9, ChangeArena, "切换 P4 场地");
            timeline.At(RestartAt, Restart, "强制重启");
            timeline.At(7.9, () => boss.SetModelState(11), "解除限制");
            timeline.At(15.25, () => boss.ExecuteAt(Actions.调整面向, new Vector3(Center, 0), boss.Heading,
                hits: new[] { boss }), "欧米茄调整面向");
            timeline.At(16.4, StartCannon, "波动炮读条");
            timeline.At(26.55, () => boss.Execute(Actions.波动炮_连续发射), "第一轮波动炮分摊演出");
            timeline.At(31.7, () => boss.Execute(Actions.波动炮_连续发射), "第二轮波动炮分散演出");
            timeline.At(36.85, () => boss.Execute(Actions.波动炮_强化), "第二轮波动炮分摊演出");
            timeline.At(37.6, () => boss.SetModelState(5), "欧米茄强化");
            timeline.At(41.9, () => boss.BattleTalk(35813, 4000), "已超越硬件耐久极限");
            timeline.At(41.9, () => boss.Execute(Actions.波动炮_超负荷), "第三轮波动炮分散演出");
            timeline.At(47.05, () => boss.Execute(Actions.波动炮_崩溃), "第三轮波动炮分摊演出");
            timeline.At(47.85, () => boss.SetModelState(6), "欧米茄硬件崩溃");
            timeline.At(54.15, StartBlueScreen, "蓝屏读条");

            AddWave(timeline, 1, 19);
            AddWave(timeline, 2, 29.15);
            AddWave(timeline, 3, 39.35);
            timeline.At(24.5, 速射式波动炮.Build(this, 1));
            timeline.At(41.9, 速射式波动炮.Build(this, 2));
            return timeline;

            void ShutDown()
            {
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                boss.SetHp(1);
                boss.SetTargetable(false);
                boss.BattleTalk(35810, 5000);
                boss.Execute(Actions.系统关闭);
            }

            void ChangeArena()
            {
                Scene.PlayMapEffect(0x14, 2);
                if (_preset.Phase.Weather != Scene.P4.Weather)
                    SetWeather(Scene.P4.Weather, 2);
            }

            void Restart()
            {
                boss.BattleTalk(35811, 6000);
                boss.Execute(Actions.强制重启);
                boss.SetStatus(Statuses.超越界限);
                boss.SetTargetable(true);
                boss.SetHp(Npcs.欧米茄_P4.MaxHp);
            }

            void StartCannon()
            {
                boss.ActorMove(boss.Pos3D, πf, 0);
                boss.BattleTalk(35812, 6000);
                boss.Cast(Actions.波动炮_P4读条, heading: πf);
            }

            void StartBlueScreen()
            {
                boss.BattleTalk(35814, 6000);
                boss.Cast(Actions.蓝屏_读条).OnHit(BlueScreen);
            }
        }

        /// <summary>本体隐去后，场中木人另读一次蓝屏，按转阶段成功的全场伤害结算。</summary>
        private void BlueScreen(ActionResult hit)
        {
            hit.Caster.SetTargetable(false);
            // 蓝屏清除 HW 疫苗。上溢通常已在「严重错误」结算时消耗。
            foreach (var actor in Scene.Party)
            {
                actor.RemoveStatus(Statuses.修复错误_同步);
                actor.RemoveStatus(Statuses.修复错误_上溢);
                actor.RemoveStatus(Statuses.修复错误_下溢);
                actor.RemoveStatus(Statuses.修复错误_性能);
            }
            Scene.NextDummy(Center, πf).Cast(Actions.蓝屏);
        }

        /// <summary>每轮双分摊的点名、判定、走位。同侧双点名时，靠南者与对侧第四排近战只交换本轮分摊组。</summary>
        private void AddWave(SimTimeline timeline, int round, double markAt)
        {
            timeline.At(markAt, 波动炮P4.Build(this, round, out var targets));
            var groups = SpreadDir16BySlot.Select(dir16 => dir16 < 8 ? 0 : 1).ToArray();
            if (groups[targets[0]] == groups[targets[1]])
            {
                var lower = targets.OrderBy(slot => Math.Abs(SpreadDir16BySlot[slot] - 8)).First();
                var melee = groups[lower] == 0 ? 5 : 4;
                (groups[lower], groups[melee]) = (groups[melee], groups[lower]);
            }

            // 先完成同侧换位，再让被点名的假 T 抽 50% 概率去北边单吃。单吃只改变坦克本人的去向。
            foreach (var slot in targets)
                if (slot < 2 && slot != Self && MovementRandom.Next(2) == 0)
                    groups[slot] += 2;

            var stackAt = markAt + 7.45;
            if (round == 2)
                timeline.At(markAt + 3.15, CrossRing, "分散后沿内圈往分摊方向走");
            timeline.At(markAt + (round == 2 ? 4.55 : 3.15), Stack, $"第 {round} 轮波动炮分摊就位");
            if (round == 1)
                timeline.At(markAt + 8.1, ReturnOutside, "沿外侧回分散位");
            else if (round == 2)
                timeline.At(markAt + 8.1, () => MoveAll(SpreadPosition, 41.5, 42.5, urgent: true), "直线回分散位");
            else
            {
                // 末轮只抽一次。分摊结算后再看本机是否仍在南侧，北上单吃时队友不抢跑。
                if (MovementRandom.Next(2) == 0)
                {
                    var self = Self;
                    var runner = MovementRandom.Shuffled(AllSlots).First(slot => slot != self && groups[slot] == groups[self]);
                    timeline.At(markAt + 8.05, () =>
                    {
                        if (Scene.Party[self].Pos.Y > Center.Y)
                            FalseStart(runner);
                    }, "末轮分摊后抢跑折返");
                }

                // 第二圈在 48.96 秒结算，第三圈在 51.02 秒结算。错开起步，避免全队同时跑向场中提示穿圈。
                foreach (var slot in AllSlots)
                    timeline.At(49.75 + MovementRandom.NextDouble() * 0.4, () => StepInside(slot), "末轮分摊后向内微调");
            }

            // 第二轮朝本轮分摊方向斜切 15° 穿到二环内，然后从半径 9.5～10.5 米处开始走弧线去自己分摊方向。
            void CrossRing()
            {
                foreach (var slot in AllSlots)
                {
                    if (slot == Self)
                        continue;

                    var actor = Scene.Party[slot];
                    var from = actor.Pos - Center;
                    var stack = Spot(StackDir16s[groups[slot]]).Pos;
                    var turn = Math.Sign(from.RelAngleTo(stack - Center));
                    var entry = Center + from.Rotate(turn * 15.Deg());
                    var arc = SimPath.ArcWaypoints(Center, entry, stack, 9.5f + (float)MovementRandom.NextDouble());
                    actor.MoveForMechanic(arc.Last(), arc.Take(arc.Count - 1).ToArray(), TimelineOrigin + stackAt);
                }
            }

            void Stack()
            {
                // 第二轮 12～18 米环在 33.62 秒结算。33.70 秒直接从当前位置转去分摊，无需走完前一段路线。
                var holdUntil = round == 3 ? 50.15 : markAt + 8.1;
                MoveAll(slot => Spot(StackDir16s[groups[slot]]), stackAt, holdUntil, urgent: round == 2);
            }
        }

        /// <summary>分摊判定后立即冲向场中，沿原路折返，停在第二圈外 0.3 米。</summary>
        private void FalseStart(int slot)
        {
            var actor = Scene.Party[slot];
            var from = actor.Pos;
            var heading = Center.HeadingTo(from);
            // 47.40 至 48.96 秒，给移动更新和坐标同步留 0.46 秒，其余时间按冲刺速度走满。
            // 去程和回程共用这段路程，起点越靠外，折返点也相应外移。
            const double distance = 7.8 * 1.1;
            const double returnRadius = 12.3;
            var turnRadius = (Distance(Center, from) + returnRadius - distance) / 2;
            var turn = Center + Polar(turnRadius, heading);
            actor.MoveForMechanic(Center + Polar(returnRadius, heading), new[] { turn },
                TimelineOrigin + 48.85, TimelineOrigin + 50.15);
        }

        /// <summary>沿径向向内走 0.5～3.5 米，保持到 53.08 秒最外环结算后恢复空闲走动。</summary>
        private void StepInside(int slot)
        {
            var heading = Center.HeadingTo(Scene.Party[slot].Pos);
            Move(slot, SimPosition.AnnularSector(Center, 11.25f, heading, 0.5f, 0), 50.95, 53.1, urgent: true);
        }

        /// <summary>分散与分摊位比标点向外偏 0.25 米。容差 1 米时，相邻 22.5° 的激光侧边仍有约 0.13 米余量。</summary>
        private static SimPosition Spot(int dir16) => SimPosition.Ellipse(Center + PolarDir16(13.25, dir16), 1);

        private static SimPosition SpreadPosition(int slot) => Spot(SpreadDir16BySlot[slot]);

        /// <summary>第一轮分摊后沿半径 13 米的短弧返回，避开从场中依次炸开的前两圈。</summary>
        private void ReturnOutside()
        {
            foreach (var slot in AllSlots)
            {
                if (slot == Self)
                    continue;

                var actor = Scene.Party[slot];
                var destination = SpreadPosition(slot).Sample(MovementRandom);
                var arc = SimPath.ArcWaypoints(Center, actor.Pos, destination, 13);
                actor.MoveForMechanic(destination, arc, TimelineOrigin + 31.3, TimelineOrigin + 32.3);
            }
        }
    }
}
