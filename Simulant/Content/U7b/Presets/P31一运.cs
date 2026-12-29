using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.EntityDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U7b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(3.1)]
    internal sealed partial class P31一运 : SimPresetBase<Scene>
    {
        internal enum ThunderOrder
        {
            MTMT, STST, MTST, STMT
        }

        internal enum Element
        {
            [RandomEnum(Fire, Water, Free, Free)]
            Random,
            Fire, Water, Free
        }

        internal enum Wind
        {
            [RandomEnum(Forward, Reverse)]
            Random,
            Forward, Reverse
        }

        internal enum Order
        {
            [RandomEnum(FireFirst, WaterFirst)]
            Random,
            FireFirst, WaterFirst
        }

        internal enum MahjongOffset
        {
            Follow, Clockwise, Counterclockwise
        }

        internal enum MahjongNumber
        {
            [RandomEnum(One, Two, Three, Four, Five, Six, Seven, Eight)]
            Random = -1,
            One, Two, Three, Four, Five, Six, Seven, Eight
        }

        public override int TerritoryId => 1363;
        public override string Name => "P3-1 一运";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 29);
        public override PhaseData Phase => Scene.P34;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 100;
        public override string Description =>
            "从 P3 开场至 2 暴雷结束。国服野队逃课火解法。\n" +
            "ST、H1、D1、D2 左，MT、H2、D3、D4 右。\n" +
            "火点名面向场外 TH 左 D 右，D3 超级跳。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(BaitOffset), "麻将引导位置偏向", MahjongOffset.Follow,
                "从自己对应的直条分身正对面偏转 22.5°。跟随时按第二轮分身发射的旋转方向偏转。",
                (MahjongOffset.Follow, "跟随第二轮转向（国服）"), 
                (MahjongOffset.Clockwise, "固定偏顺时针"),
                (MahjongOffset.Counterclockwise, "固定偏逆时针")),
            ThunderOption(nameof(Thunder1), 1, ThunderOrder.MTMT),
            ThunderOption(nameof(Thunder2), 2, ThunderOrder.MTST),
            Choice(nameof(SelfElement), "自身水火", Element.Random,
                (Element.Random, "随机"), 
                (Element.Fire, "火"), 
                (Element.Water, "水"), 
                (Element.Free, "闲人")),
            Choice(nameof(SelfWind), "自身风", Wind.Random,
                (Wind.Random, "随机"), 
                (Wind.Forward, "顺风（背对）"), 
                (Wind.Reverse, "逆风（面对）")),
            Choice(nameof(SelfMahjong), "自身麻将序号", MahjongNumber.Random,
                (MahjongNumber.Random, "随机"), 
                (MahjongNumber.One, "1"), 
                (MahjongNumber.Two, "2"),
                (MahjongNumber.Three, "3"), 
                (MahjongNumber.Four, "4"), 
                (MahjongNumber.Five, "5"),
                (MahjongNumber.Six, "6"), 
                (MahjongNumber.Seven, "7"), 
                (MahjongNumber.Eight, "8")),
            Choice(nameof(First), "水火顺序", Order.Random,
                (Order.Random, "随机"), 
                (Order.FireFirst, "先火"), 
                (Order.WaterFirst, "先水"))
        };

        public MahjongOffset BaitOffset { get; set; } = MahjongOffset.Follow;
        public ThunderOrder Thunder1 { get; set; } = ThunderOrder.MTMT;
        public ThunderOrder Thunder2 { get; set; } = ThunderOrder.MTST;
        public Element SelfElement { get; set; }
        public Wind SelfWind { get; set; }
        public MahjongNumber SelfMahjong { get; set; } = MahjongNumber.Random;
        public Order First { get; set; }

        protected override int HelperCount => 9;
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        protected override string FormatFailure(MechanicError error) => TimedFailure("一运", error);

        internal override void OnPlayerAbility(PlayerActionResult result)
        {
            // 只看主动攻击主目标在结算时的结果，不因范围技能波及另一名首领而报警。
            if (result.IsAutoAttack || result.PrimaryAttackResolution != PlayerAbilityResolution.Ineffective)
                return;

            var self = new[] { Self };
            var target = result.PrimaryAttackTarget.Id == _chaos.Id ? "艾克斯迪司" : "卡奥斯";
            Report(MechanicError.Rule("决战", self, $"本次攻击无效，请切换到{target}。")
                .WithAttribution(self, "自身攻击了应战状态屏蔽的目标"));
        }

        private SimActor _kefka;
        private SimActor _chaos;
        private SimActor _exdeath;
        private SimActor _statue;
        private SimActor[] _clones;
        private readonly Element[] _elements = new Element[8];
        private readonly bool[] _reverse = new bool[8];
        private int _fireDirN4;

        private static ComboBoxOption<ThunderOrder> ThunderOption(string property, int round, ThunderOrder order)
            => Choice(property, $"第 {round} 轮暴雷", order,
                "每发命中离艾克斯迪司最近的人。换人时，首发命中后让另一名坦克靠近。",
                (ThunderOrder.MTMT, "MT 无敌"), (ThunderOrder.STST, "ST 无敌"),
                (ThunderOrder.MTST, "MT → ST"), (ThunderOrder.STMT, "ST → MT"));

        private static readonly SimHpTrack ChaosHp = new SimHpTrack(
            (7, 37552669), (10.10, 37049275), (20.76, 35035503), (29.63, 34045126), (39.15, 33176847),
            (50.56, 31728553), (59.52, 30119293), (71.50, 25460375), (80.32, 22613084), (89.44, 20330776), (98.40, 19891827),
            (99.23, 19761024), (99.50, 22852412), (103.93, 22532037), (107.34, 22259558),
            (110.38, 21890213), (113.38, 21560676), (116.30, 20989797), (118.97, 20592356));
        private static readonly SimHpTrack ExdeathHp = new SimHpTrack(
            (7, 37552669), (10.10, 37236491), (20.76, 35969436), (29.63, 34823959), (41.31, 33565496),
            (50.56, 32937793), (59.52, 32517663), (71.11, 30711318), (80.48, 28421343), (89.44, 27296914), (98.40, 26228906),
            (99.23, 26228906), (99.50, 22852413), (104.43, 22428552), (107.34, 22112242),
            (110.38, 21829601), (113.38, 21747760), (116.30, 21623450), (118.97, 21340416));

        protected override void OnStart()
        {
            _kefka = Scene.SpawnEnemy(Npcs.凯夫卡_重构, Center, 0);
            _chaos = Scene.SpawnEnemy(Npcs.卡奥斯_决战, new Vector2(92, 100), 0);
            _exdeath = Scene.SpawnEnemy(Npcs.艾克斯迪司, new Vector2(108, 100), 0);
            _statue = Scene.EntityManager.PrepareNpc(Npcs.众神之像.At(new Vector3(100, 52.5f, 10.7f)));
            _clones = Scene.EntityManager.PrepareNpcs(Enumerable.Range(0, 8).Select(_ => Npcs.凯夫卡_究极冲击波.At(Center)).ToArray());
            PositionParty(InitialPosition, Center);
            Scene.EntityManager.ShowLimitBreakGauge(Scene.Party[Self], 3, 30000);
            StartCombat(() => Scheduler.ScheduleAfter(StartDelay - 0.16,
                () => ShowDialogue(0x14, _kefka), "凯夫卡重构前对白"), BeginExercise);
        }

        private void BeginExercise()
        {
            BeginTimeline();
            var timeline = BuildMechanic();
            timeline.At(119.05, Complete, "一运结束");
            PlayFromOrigin(timeline);
        }

        internal SimTimeline BuildMechanic()
        {
            AssignElements();
            var timeline = new SimTimeline();
            timeline.At(0, () => _kefka.Cast(Actions.重构), "重构");
            timeline.At(4.94, () => _exdeath.PlayTimeline(7747), "艾克斯迪司出现");
            timeline.At(4.94, () => _chaos.PlayTimeline(7747), "卡奥斯出现");
            timeline.At(7, Engage, "双首领可选中");
            timeline.At(7, () => ShowDialogue(0x15, _kefka), "决战对白");
            timeline.At(7.08, () => _kefka.PlayTimeline(7737), "凯夫卡消失");
            timeline.At(7.10, () => _chaos.Cast(Actions.决战_卡).OnHit(Duel), "决战 α");
            timeline.At(7.10, () => _exdeath.Cast(Actions.决战_艾), "决战 β");
            timeline.At(9.07, () => ShowDialogue(0x16, _kefka), "凯夫卡登场对白");
            timeline.At(9.07, () => _kefka.ActorSetPos(new Vector3(100, 90, 0), 0), "凯夫卡移到北侧");
            timeline.At(9.15, () => _kefka.PlayTimeline(7747), "凯夫卡出现");
            timeline.At(11.34, () => _kefka.Cast(Actions.真假魔法_隐身), "凯夫卡隐身");
            timeline.At(15.08, () => _kefka.SetModelState(4), "隐藏凯夫卡模型");

            timeline.At(24.40, () => _chaos.Cast(Actions.深层痛楚).OnHit(ApplyElements), "深层痛楚");
            AddCircles(timeline);
            timeline.At(41.23, () => Scene.PlayMapEffect(0x22, 2), "众神之像发光");
            timeline.At(41.40, EndDuel, "解除决战分组");
            timeline.At(41.47, CastSteel, "艾克斯迪司连线众神之像，暴雷钢铁");
            timeline.At(52.42, () => Scene.PlayMapEffect(0x22, 8), "众神之像复原");
            AddThunder(timeline, 1, 52.56, Thunder1);

            timeline.At(63.25, () => _kefka.Execute(Actions.真假魔法_现身), "凯夫卡现身");
            timeline.At(64.07, () => _kefka.SetModelState(0), "显示凯夫卡模型");
            timeline.At(65.36, () => _kefka.Cast(Actions.幻化), "幻化");
            timeline.At(65.44, CastImplosion, "经纬聚爆");
            timeline.At(69.43, () => Transform(Npcs.凯夫卡_幻化), "凯夫卡变身");
            timeline.At(70.58, () => ShowDialogue(0x17, _kefka), "幻化对白");
            timeline.At(74.40, () => _kefka.ActorControl(ActorControlCategory.SetAnimationState, 0, 1), "凯夫卡抬手");
            timeline.At(79.50, () => ShowDialogue(0x18, _kefka), "究极冲击波对白");
            timeline.At(84.36, () => Transform(Npcs.凯夫卡_放大), "凯夫卡放大");
            timeline.At(86.32, () => _kefka.ActorControl(ActorControlCategory.SetAnimationState, 0, 0), "凯夫卡收手");
            timeline.At(85.55, Jump, "本影爆碎锁定最远玩家");
            timeline.At(85.63, () => _exdeath.Cast(Actions.真空波).OnHit(VacuumWave), "真空波");
            timeline.At(98.72, () => _exdeath.Execute(Actions.以太连接_艾), "艾克斯迪司以太连接");
            timeline.At(98.72, () => _chaos.Execute(Actions.以太连接_卡), "卡奥斯以太连接");
            timeline.At(108.39, () => ShowDialogue(0x19, _kefka), "究极冲击波发动对白");
            AddMahjong(timeline);
            AddThunder(timeline, 2, 110.85, Thunder2);
            AddAutoAttacks(timeline);
            BuildMovement(timeline);
            return timeline;

            void Transform(EntityDef form)
            {
                _kefka.BeginFormChange(form);
                _kefka.SetFormStatus(form);
            }
        }

        private void Engage()
        {
            _chaos.SetTargetable(true);
            _exdeath.SetTargetable(true);
            _chaos.SetPartyEnmity(false, 90, 100, 30, 30, 50, 50, 50, 50);
            _exdeath.SetPartyEnmity(false, 100, 90, 30, 30, 50, 50, 50, 50);
            _chaos.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            _exdeath.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            ChaosHp.Play(_chaos, Origin);
            ExdeathHp.Play(_exdeath, Origin);
        }

        private void AddAutoAttacks(SimTimeline timeline)
        {
            foreach (var at in new[] { 13.14, 16.15, 19.19, 22.23, 30.17, 33.24, 36.25, 39.22, 42.23, 45.30, 48.28,
                51.27, 54.31, 57.35, 60.31, 63.33, 71.41, 74.40, 77.43, 80.48, 83.44, 91.46, 95.52, 98.57, 101.60, 104.58, 107.57,
                110.58, 113.69, 116.61 })
                timeline.At(at, () => _chaos.Execute(Actions.AutoAttack_通用, _chaos.GetPartyEnmityOrder()[0]), "卡奥斯普攻");
            foreach (var at in new[] { 13.22, 16.18, 19.27, 22.23, 25.20, 28.22, 31.26, 34.27, 37.31, 40.30, 60.54,
                64.58, 67.62, 70.66, 73.64, 76.66, 79.70, 82.73, 93.73, 96.69, 99.78, 102.77, 105.79, 108.77, 116.79 })
                timeline.At(at, () => _exdeath.Execute(Actions.AutoAttack_艾, _exdeath.GetPartyEnmityOrder()[0]), "艾克斯迪司普攻");
        }

        private void Duel(ActionResult _)
        {
            // 按距卡奥斯从近到远分配 1T、1H、2D，其余人按同一距离顺序获得应战 β。
            var quota = new[] { 1, 1, 2 };
            var alpha = new List<int>(4);
            var beta = new List<int>(4);
            foreach (var member in Scene.Snapshot().Nearest(_chaos.Pos, 8))
            {
                var slot = member.Slot;
                var role = slot < 2 ? 0 : slot < 4 ? 1 : 2;
                if (quota[role] > 0)
                {
                    quota[role]--;
                    alpha.Add(slot);
                }
                else
                    beta.Add(slot);
            }

            _chaos.SetStatus(Statuses.求战α);
            Assign(alpha, Statuses.应战α, _chaos);
            _exdeath.SetStatus(Statuses.求战β);
            Assign(beta, Statuses.应战β, _exdeath);
            if (!alpha.OrderBy(i => i).SequenceEqual(West))
                Report(MechanicError.Fixed("决战 · 西侧应战α", West, alpha, "卡奥斯选取离自己最近的 1T、1H、2D。"));

            void Assign(List<int> slots, StatusDef status, SimActor boss)
            {
                foreach (var slot in slots)
                {
                    Scene.Party[slot].SetStatus(status);
                    Scene.SetCombatTarget(slot, boss);
                }
            }
        }

        private void EndDuel()
        {
            _chaos.RemoveStatus(Statuses.求战α);
            _exdeath.RemoveStatus(Statuses.求战β);
            foreach (var actor in Scene.Party)
            {
                actor.RemoveStatus(Statuses.应战α);
                actor.RemoveStatus(Statuses.应战β);
            }
            Scene.SetCombatTarget(_chaos);
        }
    }
}
