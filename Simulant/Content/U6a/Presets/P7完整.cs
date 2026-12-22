using Simulant.Content.U6a.EntityDefs;
using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Mechanics;
using Simulant.Core;
using Simulant.Core.Environment;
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
        public override string Description => "从异史终结开始，连续练习百京核爆剑、死亡轮回剑、十亿核爆剑及八组三剑一体。各段采用对应单练保存的解法与接刀顺序。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new CheckBoxOption(nameof(PlayEnrage), "直至无尽顿悟剑狂暴结算", false)
        };

        // 本体血量曲线以异史终结结算为零点。
        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0, Npcs.龙威骑神托尔丹.MaxHp), (9.970, 12175509), (21.977, 11321577), (33.991, 10623101),
            (46.029, 10061470), (58.155, 9390511), (70.181, 8935917), (82.256, 7953291),
            (94.281, 6728817), (106.391, 6166753), (118.752, 5671416), (130.877, 5101518),
            (143.000, 4522207), (155.104, 3954732), (167.116, 3351555), (179.289, 2715641),
            (191.332, 2191144), (203.357, 1213326), (215.450, 373061), (222.554, 8005));
        private int _world;
        private bool _openingMusic;

        public bool PlayEnrage { get; set; }

        protected override Vector2 InitialBossPosition => Center + new Vector2(0, -12);
        protected override bool InitialBossTargetable => false;

        protected override int HelperCount => 10;

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            if (!PlayEnrage)
                timeline.At(0, () => HpTrack.Play(Scene.ThordanP7, Origin), "开始回放本体血量");

            // 时间轴从异史终结结算开始。
            timeline.At(0, () =>
            {
                _world = _host.WorldGeneration;
                _openingMusic = true;
                _host.EnvironmentService.SetBgm(1);
                Scene.Helpers[2].ExecuteFrom(Actions.异史终结, InitialBossPosition, 0);
            }, "异史终结");
            timeline.At(4.939, () => Scene.ThordanP7.ActorSetPos(new Vector3(Center, 0), 0), "龙威骑神托尔丹回中");
            timeline.At(8.992, () => Scene.ThordanP7.SetTargetable(true), "龙威骑神托尔丹可选中");
            timeline.At(9.074, () => Scene.ThordanP7.PlayTimeline(0x1E43), "阶段开场演出");
            timeline.At(12.059, RestoreOpeningMusic, "切换至 P7 战斗音乐");

            var configuration = _host.Configuration;
            var exaflare = configuration.OptionsFor<P71百京核爆剑>();
            var akhMorn = configuration.OptionsFor<P72死亡轮回剑>();
            var gigaflare = configuration.OptionsFor<P73十亿核爆剑>();
            var fireStrategy = exaflare.Read(nameof(P71百京核爆剑.FireStrategy), P71百京核爆剑.DefaultFireStrategy);
            var towerGroups = akhMorn.Read(nameof(P72死亡轮回剑.TowerGroups), P72死亡轮回剑.DefaultTowerGroups);
            var baitOrders = new[]
            {
                exaflare.Read(nameof(BaitOrder), DefaultBaitOrder),
                akhMorn.Read(nameof(BaitOrder), DefaultBaitOrder),
                gigaflare.Read(nameof(BaitOrder), DefaultBaitOrder)
            };

            var starts = new[] { 13.275, 34.404, 58.966, 92.133, 113.388, 138.839, 172.075, 193.222 };
            var trinity = new[] { 28.461, 52.980, 86.118, 107.314, 132.849, 165.985, 187.217, 213.755 };
            for (var i = 0; i < starts.Length; i++)
            {
                var start = starts[i];
                var occurrence = i / 3 + 1;
                switch (i % 3)
                {
                    case 0:
                        timeline.At(start, () => Play(P71百京核爆剑.Build(this, occurrence, fireStrategy)),
                            $"第 {occurrence} 轮百京核爆剑");
                        break;
                    case 1:
                        timeline.At(start, () => Play(P72死亡轮回剑.Build(this, occurrence, towerGroups)),
                            $"第 {occurrence} 轮死亡轮回剑");
                        break;
                    case 2:
                        timeline.At(start, () => Play(P73十亿核爆剑.Build(this, occurrence)),
                            $"第 {occurrence} 轮十亿核爆剑");
                        break;
                }
                var prepare = i % 3 == 0 ? start + 12.64 : trinity[i] - 三剑一体.Lead;
                timeline.At(prepare, 三剑一体.Build(this, baitOrders[i % 3], i, trinity[i] - prepare));
            }

            timeline.At(219.828, () => Play(BuildEnrage()), "无尽顿悟剑");
            if (PlayEnrage)
                return timeline;
            timeline.At(222.722, () =>
            {
                Scene.ThordanP7.StopCasting();
                for (var i = 0; i < 3; i++)
                    Scene.Helpers[i].StopCasting();
                Scene.DefeatBoss(Scene.ThordanP7);
            }, "击败龙威骑神托尔丹");
            return Finish(timeline, 224);
        }

        private SimTimeline BuildEnrage()
        {
            var timeline = new SimTimeline();
            var front = Scene.MainTankDirection;
            var heading = (float)front.Heading();
            var centers = P7SwordDirections(front).Select(SwordCenter).ToArray();
            var actions = new[] { Actions.无尽顿悟剑_左塔, Actions.无尽顿悟剑_右塔, Actions.无尽顿悟剑_后塔 };
            timeline.At(0, () =>
            {
                Scene.ThordanP7.BeginCast(Actions.无尽顿悟剑_读条, heading);
                for (var i = 0; i < 3; i++)
                    Scene.CastAt(i, actions[i], centers[i], 0);
            }, "无尽顿悟剑读条");
            if (!PlayEnrage)
                return timeline;

            var firstSoakers = new[] { 2, 3, 4 };
            var secondSoakers = new[] { 5, 6, 7 };
            var spent = new HashSet<SimActor>();

            timeline.At(0.93, () =>
            {
                for (var i = 0; i < firstSoakers.Length; i++)
                    Move(firstSoakers[i], SimPosition.Ellipse(centers[i], 0.22f), 10.44, 10.90);
                foreach (var slot in Slots.Except(firstSoakers))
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
                    Move(secondSoakers[i], SimPosition.Ellipse(centers[i], 0.22f), 13.68, 13.98);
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

        private void RestoreOpeningMusic()
        {
            if (_openingMusic && _world == _host.WorldGeneration)
                _host.EnvironmentService.SetBgm(Scene.P7.BGM);
            _openingMusic = false;
        }

        protected override void OnStop() => RestoreOpeningMusic();
    }
}
