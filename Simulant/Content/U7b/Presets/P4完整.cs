using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.EntityDefs;
using Simulant.Content.U7b.Mechanics;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(4.9)]
    internal sealed partial class P4完整 : SimPresetBase<Scene>
    {
        internal enum Element
        {
            [RandomEnum(ShortLightning, LongLightning, ShortWater, LongWater)]
            Random,
            ShortLightning, LongLightning, ShortWater, LongWater
        }

        internal enum Bomb
        {
            [RandomEnum(Short, Long)]
            Random,
            Short, Long
        }

        internal enum EyeMotion
        {
            [RandomEnum(RealEye, FakeEye, NoEyeStill, NoEyeMoving)]
            Random,
            RealEye, FakeEye, NoEyeStill, NoEyeMoving
        }

        internal enum Chaos
        {
            [RandomEnum(Steel, Donut)]
            Random,
            Steel, Donut
        }

        internal enum Direction
        {
            [RandomEnum(N, NW, W, SW, S, SE, E, NE)]
            Random = -1,
            N, NW, W, SW, S, SE, E, NE
        }

        public override int TerritoryId => 1363;
        public override string Name => "P4 完整阶段";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 29);
        public override PhaseData Phase => Scene.P34;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 100;
        public override string Description => "国服野队解法。第一轮石化眼在场中雷安全区的对称轴方向处理，第二轮在正南处理；石化眼点名 TH 在左 DPS 在右（面向 Boss）。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(SelfElement), "自身雷水", Element.Random,
                "短雷水在第一轮结算，长雷水在第二轮结算。分散或分摊由获得雷水时的大十字真假决定。",
                (Element.Random, "随机"), (Element.ShortLightning, "短雷"), (Element.LongLightning, "长雷"),
                (Element.ShortWater, "短水"), (Element.LongWater, "长水")),
            Choice(nameof(SelfBomb), "自身炸弹", Bomb.Random,
                "短炸弹在第一轮结算，长炸弹在第二轮结算。有眼时，石化眼与炸弹在同一轮结算。",
                (Bomb.Random, "随机"), (Bomb.Short, "短炸弹"), (Bomb.Long, "长炸弹")),
            Choice(nameof(SelfEyeMotion), "自身石化眼与动静", EyeMotion.Random,
                "真眼背对，假眼面对。动静指自身加速度炸弹的要求，无眼时仍需观察队友的石化眼。",
                (EyeMotion.Random, "随机"), (EyeMotion.RealEye, "真眼＋静"), (EyeMotion.FakeEye, "假眼＋动"),
                (EyeMotion.NoEyeStill, "无眼＋静"), (EyeMotion.NoEyeMoving, "无眼＋动")),
            Choice(nameof(FirstChaos), "第一次钢铁/月环（混沌之炎）", Chaos.Random,
                (Chaos.Random, "随机"), (Chaos.Steel, "钢铁"), (Chaos.Donut, "月环")),
            Choice(nameof(SecondChaos), "第二次钢铁/月环（混沌之水）", Chaos.Random,
                (Chaos.Random, "随机"), (Chaos.Steel, "钢铁"), (Chaos.Donut, "月环")),
            Choice(nameof(ExdeathDirection), "无之泛滥时艾克斯迪司的位置", Direction.Random,
                "艾克斯迪司在西南时，以他为北，左半场向中线偏移 1 米。中线右侧 1–2 米也会同时命中两色。",
                (Direction.Random, "随机"), (Direction.N, "北"), (Direction.NW, "西北"),
                (Direction.W, "西"), (Direction.SW, "西南"), (Direction.S, "南"),
                (Direction.SE, "东南"), (Direction.E, "东"), (Direction.NE, "东北"))
        };

        public Element SelfElement { get; set; }
        public Bomb SelfBomb { get; set; }
        public EyeMotion SelfEyeMotion { get; set; }
        public Chaos FirstChaos { get; set; }
        public Chaos SecondChaos { get; set; }
        public Direction ExdeathDirection { get; set; } = Direction.Random;

        // 以闹哄哄魂击起读为机制时间轴零点。
        protected override double StartDelay => 8.23;

        // 魔法放出时，八个水圈和最多八个冰雷读条重叠。
        protected override int HelperCount => 16;

        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0, 40330366), (9.812, 35879316), (18.759, 33147418), (30.727, 29090694),
            (39.707, 26575744), (48.678, 24812663), (60.582, 22201142), (69.521, 19948756),
            (80.208, 18026054), (90.217, 15687516), (99.513, 14014816), (109.539, 11919522),
            (120.422, 7360251), (125.685, 5726346));

        private SimActor _kefka;
        private SimActor _exdeath;
        private SimActor _chaos;
        private 真假机制 _magic;

        // 前三组同时施放，第四组分开储存，第五组按魔法放出的头标反转或保留储存的真假。
        private readonly int[] _iceDir8 = new int[5];
        private readonly int[] _outerBoltDirN4 = new int[5];
        private readonly bool[] _iceReal = new bool[5];
        private readonly bool[] _boltReal = new bool[5];

        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        protected override string FormatFailure(MechanicError error) => TimedFailure("P4", error);

        protected override void OnStart()
        {
            _kefka = Scene.SpawnEnemy(Npcs.凯夫卡_真假魔法, Scene.Center, πf);
            _magic = new 真假机制(this);
            PositionParty(InitialPosition, Scene.Center);
            StartCombat(Opening, BeginExercise);
        }

        private void Opening()
        {
            const double targetableAt = 3.05;
            var timeline = new SimTimeline();
            timeline.At(0.92, () => ShowDialogue(0x2E, _kefka), "凯夫卡登场对白");
            timeline.At(1, () => _kefka.PlayTimeline(0x1E43), "凯夫卡在场中显现");
            timeline.At(1.16, SpawnCasters, "生成艾克斯迪司和卡奥斯");
            timeline.At(targetableAt, Engage, "凯夫卡可选中");
            timeline.At(3.86, () => _kefka.FollowTopEnmity = EnmityFollowMode.FacingOnly, "凯夫卡面向一仇");
            timeline.At(5.12, AutoAttack, "凯夫卡普攻");
            timeline.At(8.15, () => ShowDialogue(0x1F, _kefka), "魂击前对白");
            timeline.At(8.15, AutoAttack, "凯夫卡普攻");
            Play(timeline);

            void SpawnCasters()
            {
                // 两人先生成在东西两侧（隐藏），魂击结束时移到斜角，播放各自的登场动作。
                Scene.EntityManager.SpawnNetworkBNpc(Npcs.新生艾克斯迪司.At(new Vector2(120, 100), -πf / 2),
                    actor => _exdeath = actor);
                Scene.EntityManager.SpawnNetworkBNpc(Npcs.卡奥斯.At(new Vector2(82, 100), πf / 2),
                    actor => _chaos = actor);
            }

            void Engage()
            {
                _kefka.SetTargetable(true);
                _kefka.SetPartyEnmity(100, 90, 30, 30, 50, 50, 50, 50);
                new SimHpTrack((0, Npcs.凯夫卡_真假魔法.MaxHp), (StartDelay - targetableAt, HpTrack.HpAt(0)))
                    .Play(_kefka, Scheduler.ElapsedSeconds);
            }
        }

        private void BeginExercise()
        {
            for (var i = 0; i < 5; i++)
            {
                _iceDir8[i] = Random.Next(2) * 2 + 1;
                _outerBoltDirN4[i] = Random.Next(4);
                _iceReal[i] = Random.Next(2) == 0;
                _boltReal[i] = Random.Next(2) == 0;
            }
            AssignCrosses();
            BeginTimeline();
            var timeline = BuildExercise();
            BuildMovement(timeline);
            PlayFromOrigin(timeline);
        }

        private SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => HpTrack.Play(_kefka, Origin), "凯夫卡血量");
            timeline.At(0, () => _kefka.Cast(Actions.闹哄哄魂击), "闹哄哄魂击");
            timeline.At(4.92, () => MoveToEdge(_exdeath, 7, 20), "艾克斯迪司移至东北");
            timeline.At(4.94, () => MoveToEdge(_chaos, 1, 18), "卡奥斯移至西北");
            timeline.At(5.02, () => _exdeath.PlayTimeline(0x11D1), "艾克斯迪司登场");
            timeline.At(5.02, () => _chaos.PlayTimeline(0x1E43), "卡奥斯登场");
            timeline.At(8.15, Recenter, "凯夫卡回场中");
            Combined(0, 9.59);
            GrandCross(0, 9.97, 18.93, 20.35);
            StoreChaos(0, 15.08);
            Combined(1, 24.54);
            GrandCross(1, 24.95, 33.91, 35.30);
            StoreChaos(1, 30.02);
            Combined(2, 39.70);
            GrandCross(2, 39.91, 50.29, 50.29);
            timeline.At(42.08, () => _chaos.PlayTimeline(0x1E39), "卡奥斯退场");

            timeline.At(47.85, () => CastNorth(Actions.真假魔法_隐身), "凯夫卡切换形态");
            timeline.At(51.64, () => _kefka.SetModelState(4), "凯夫卡形态 4");
            timeline.At(51.95, () => _exdeath.PlayTimeline(0x1E39), "艾克斯迪司退场");
            timeline.At(53.91, () => MoveToEdge(_exdeath, _potDir8, 20), "艾克斯迪司移至无之泛滥位置");
            timeline.At(54, () => _exdeath.PlayTimeline(0x11D1), "艾克斯迪司在场边重新出现");
            timeline.At(55.95, () => _exdeath.SetStatus(_exReal[3] ? Statuses.真艾 : Statuses.假艾), "无之泛滥真假");
            timeline.At(56.05, () => _magic.无之泛滥(_exdeath, _potDir8, _exReal[3], _purpleLeft, ResolveHalf), "无之泛滥");
            timeline.At(61.68, () => _exdeath.RemoveStatus(Statuses.真假特效), "无之泛滥特效结束");
            timeline.At(64.18, () => _exdeath.PlayTimeline(0x1E39), "艾克斯迪司退场");
            timeline.At(64.70, () => _kefka.Execute(Actions.真假魔法_现身), "凯夫卡恢复形态");
            timeline.At(65.26, ResolveFields, "清除生死状态，锁定亚拉戈领域");
            timeline.At(65.50, () => _kefka.SetModelState(0), "凯夫卡形态复原");

            timeline.At(66.79, () => _kefka.Cast(Actions.魔法储存), "魔法储存");
            ResolveCross(0, 70, 79);
            timeline.At(72.93, () =>
            {
                _kefka.SetStatus(Statuses.储存暴雷);
                BoltIcon(3);
            }, "储存暴雷");
            timeline.At(73, () =>
            {
                CastNorth(Actions.劈啪啪暴雷_本体);
                _magic.雷(_outerBoltDirN4[3], _boltReal[3]);
            }, "劈啪啪暴雷");
            timeline.At(83.18, () => _kefka.Cast(Actions.扑腾腾究极), "第一次扑腾腾究极");
            timeline.At(85.88, () => _magic.水火(true, FirstChaos == Chaos.Steel), "混沌之炎锁定脚下");
            timeline.At(90.92, () =>
            {
                _kefka.SetStatus(Statuses.储存冰封);
                IceIcon(3);
            }, "储存冰封");
            timeline.At(91, () =>
            {
                CastNorth(Actions.扩大大冰封_本体);
                _magic.冰(_iceDir8[3] == 1, _iceReal[3]);
            }, "扩大大冰封");
            ResolveCross(1, 95, 103);
            timeline.At(96.75, () => _kefka.RemoveStatus(Statuses.魔法储存), "储存结束，保留冰封和暴雷");
            timeline.At(102.31, () => ShowIcons(4), "魔法放出头标");
            timeline.At(102.42, () => CastNorth(Actions.魔法放出), "魔法放出");
            timeline.At(108.70, () => _magic.水火(false, SecondChaos == Chaos.Donut), "混沌之水锁定脚下");
            timeline.At(109.45, () =>
            {
                _magic.雷(_outerBoltDirN4[4], _boltReal[3] == _boltReal[4]);
                _magic.冰(_iceDir8[4] == 1, _iceReal[3] == _iceReal[4]);
            }, "按储存与放出的两次真假结算冰雷");
            timeline.At(110.20, () =>
            {
                _kefka.RemoveStatus(Statuses.储存冰封);
                _kefka.RemoveStatus(Statuses.储存暴雷);
            }, "消耗冰封和暴雷");
            timeline.At(120.77, Recenter, "凯夫卡回场中");
            timeline.At(122.21, () => _kefka.Cast(Actions.扑腾腾究极).OnHit(Finish), "第二次扑腾腾究极");

            foreach (var time in new[] { 7.99, 16.04, 19.07, 22.10, 30.15, 33.20, 36.21, 39.24, 47.31,
                66.69, 72.75, 80.82, 88.88, 96.93, 99.97, 110.00, 113.04, 116.08, 119.12 })
                timeline.At(time, AutoAttack, "凯夫卡普攻");
            return timeline;

            void Combined(int round, double cast)
            {
                timeline.At(cast - 0.1, () => ShowIcons(round), "玄乎乎魔法头标");
                timeline.At(cast, () =>
                {
                    CastNorth(Actions.玄乎乎魔法);
                    _magic.雷(_outerBoltDirN4[round], _boltReal[round]);
                    _magic.冰(_iceDir8[round] == 1, _iceReal[round]);
                }, $"第 {round + 1} 次玄乎乎魔法");
            }

            void GrandCross(int wave, double cast, double apply, double clear)
            {
                timeline.At(cast - 0.08, () => _exdeath.SetStatus(_exReal[wave] ? Statuses.真艾 : Statuses.假艾), "大十字真假");
                timeline.At(cast, () => _exdeath.Cast(Actions.大十字), $"第 {wave + 1} 次大十字");
                timeline.At(apply, () => ApplyCross(wave), $"第 {wave + 1} 次大十字附加状态");
                timeline.At(clear, () => _exdeath.RemoveStatus(Statuses.真假特效), "大十字特效结束");
            }

            void StoreChaos(int wave, double cast)
            {
                var fire = (wave == 0) == _fireFirst;
                var real = fire ? FirstChaos == Chaos.Steel : SecondChaos == Chaos.Donut;
                timeline.At(cast - 0.1, () => _chaos.SetStatus(real ? Statuses.真卡 : Statuses.假卡), "卡奥斯真假");
                timeline.At(cast, () =>
                {
                    _chaos.Cast(fire ? Actions.烈焰_读条 : Actions.海啸_读条);
                    Scene.NextDummy(Scene.Center).Cast(fire ? Actions.烈焰_伤害 : Actions.海啸_伤害);
                }, fire ? "烈焰" : "海啸");
                timeline.At(cast + 9.8, () => _chaos.RemoveStatus(Statuses.真假特效), "卡奥斯特效结束");
                var status = fire ? Statuses.混沌之炎_P4 : Statuses.混沌之水_P4;
                var seconds = fire ? (wave == 0 ? 60 : 45) : (wave == 0 ? 84 : 69);
                timeline.At((fire ? 85.8 : 108.62) - seconds, () =>
                {
                    foreach (var actor in Scene.Party)
                        actor.SetStatus(status.Duration(seconds));
                }, "全员储存" + (fire ? "混沌之炎" : "混沌之水"));
            }

            void ResolveCross(int round, double spread, double gaze)
            {
                timeline.At(0, () => CheckBombs(round, spread), $"第 {round + 1} 轮加速度炸弹判定");
                foreach (var slot in _elements[round])
                    timeline.At(spread, () => ResolveElement(round, slot), $"第 {round + 1} 轮雷水");
                foreach (var slot in _eyes[round])
                    timeline.At(gaze, () => _magic.死亡尖叫(round, slot, !_faceEyes[round]), $"第 {round + 1} 轮死亡尖叫");
            }
        }

        private static void MoveToEdge(SimActor actor, int dir8, float radius)
        {
            var position = Scene.Center + PolarDir8(radius, dir8);
            actor.ActorSetPos(new Vector3(position, 0), (float)(dir8 + 4).DirToRad(8));
        }

        private void IceIcon(int round)
            => _kefka.ActorControl(ActorControlCategory.TargetIcon, _iceReal[round] ? 0x2A4u : 0x2A3u, _kefka.Id);

        private void BoltIcon(int round)
            => _kefka.ActorControl(ActorControlCategory.TargetIcon, _boltReal[round] ? 0x2A6u : 0x2A5u, _kefka.Id);

        private void ShowIcons(int round)
        {
            IceIcon(round);
            BoltIcon(round);
        }

        private void CastNorth(ActionDef action)
        {
            _kefka.ActorMove(_kefka.Pos3D, πf, 0);
            _kefka.Cast(action, heading: πf);
        }

        private void Recenter() => _kefka.ExecuteAt(Actions.真假魔法_归中, new Vector3(Scene.Center, 0), _kefka.Heading);

        private void AutoAttack() => _kefka.Execute(Actions.AutoAttack_通用, _kefka.GetPartyEnmityOrder()[0]);

        private void Finish(ActionResult hit)
        {
            _kefka.SetTargetable(false);
            Complete();
        }
    }
}
