using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation;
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
    /// <summary>从西格玛潜能量起读到欧米茄 F 回场，依次处理故障、波动炮、击退踩塔与第二次远近世界。</summary>
    [PhaseSelectionOrder(5.2)]
    internal sealed partial class P52二运 : P5DynamisPresetBase
    {
        internal enum TailDirection
        {
            [RandomEnum(Clockwise, Counterclockwise)]
            Random,
            Clockwise,
            Counterclockwise
        }

        public override string Name => "P5-2 二运（西格玛）";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 31);
        public override string Description =>
            "国服野队解法，可改用正米。斜米 1/2 号需注意偏下半场，且 1 靠外、2 靠内，假队友会故意降低此容错。为确保可练习全部情况，远近世界点名全随机，无优先级。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new CheckBoxOption(nameof(Diagonal), "斜米分散", true, "关闭后使用正米分散和对应头标。"),
            Choice(nameof(SelfNumber), "初始点名", TargetNumber.Random,
                "1～3 号随机获得同号攻击或锁链。第四组斜米为攻击 4 或方块，正米为禁止 1 或禁止 2。",
                (TargetNumber.Random, "随机"), 
                (TargetNumber.First, "1 号"), 
                (TargetNumber.Second, "2 号"), 
                (TargetNumber.Third, "3 号"),
                (TargetNumber.Fourth, "4 号（斜米）/ 禁止（正米）")),
            Choice<MarkerType?>(nameof(WorldMark), "后续点名", null,
                (null, "随机"),
                (MarkerType.Attack1, "攻击 1（远传 1）"),
                (MarkerType.Attack2, "攻击 2（远传 2）"),
                (MarkerType.Attack3, "攻击 3（近传 1）"),
                (MarkerType.Attack4, "攻击 4（近传 2）"),
                (MarkerType.Bind1, "锁链 1（远世界）"),
                (MarkerType.Bind2, "锁链 2（近世界）"),
                (MarkerType.Stop1, "禁止 1（闲人，引导远激光）"),
                (MarkerType.Stop2, "禁止 2（闲人，引导远激光）")),
            GlitchLinkDistanceOption(),
            WeaponTypeOptionF(),
            Choice(nameof(Turn), "背环激光", TailDirection.Random,
                (TailDirection.Random, "随机"), 
                (TailDirection.Clockwise, "顺时针"), 
                (TailDirection.Counterclockwise, "逆时针"))
        };

        internal bool Diagonal { get; set; } = true;
        internal MarkerType? WorldMark { get; set; }
        internal TailDirection Turn { get; set; }
        protected override int Operation => 2;
        protected override double EndAt => 70;
        protected override int HelperCount => 12;

        private bool Clockwise => Turn == TailDirection.Clockwise;
        private int _maleDir8;
        private int _femaleDir8;
        private double MaleNorth => _maleDir8.Dir8ToRad();
        private double FemaleNorth => _femaleDir8.Dir8ToRad();
        private SimActor _clone;
        private SimActor _body;
        private SimActor _tail;
        private readonly SimActor[] _arms = new SimActor[2];
        private int _nearWorld;
        private int _farWorld;

        /// <summary>一运结束时六人各有一层。二传两名禁止不接世界，指定分工时须让两人都带一层。</summary>
        protected override void SeedEnergy()
        {
            if (WorldMark.HasValue)
                _world = PracticeWorldGroup(WorldMark);
            var order = Random.Shuffled(AllSlots).OrderByDescending(slot => _world != null && (slot == _world[2] || slot == _world[3]));
            foreach (var slot in order.Take(6))
                SetEnergy(slot, 1);
        }

        /// <summary>完整阶段沿用分散解法，开场头标、故障、女刀和激光方向均随机。</summary>
        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Diagonal = options.Read(nameof(Diagonal), true);
            SelfNumber = TargetNumber.Random;
            LinkDistance = Glitch.Random.ResolveRandom(Random);
            WeaponF = WeaponTypeF.Random.ResolveRandom(Random);
            Turn = TailDirection.Random.ResolveRandom(Random);
        }

        /// <summary>所有时刻从 8014 起读算起。前半以 M 为北，后半重新抽取 F 的方位。</summary>
        internal override SimTimeline BuildMechanic()
        {
            var timeline = base.BuildMechanic();
            _maleDir8 = Random.Next(8);
            _femaleDir8 = Random.Next(8);
            var worlds = _world ?? Random.Shuffled(AllSlots);
            _farWorld = worlds[0];
            _nearWorld = worlds[1];
            DrawPairs();

            timeline.At(0.35, SpawnParts, "生成欧米茄本体、分身和部件");
            timeline.At(8, () => 远近世界.Mark(this, _nearWorld, _farWorld, 56), "二传远近世界");
            BuildTransformation(timeline);
            BuildSpread(timeline);
            BuildTowers(timeline);
            BuildSecondWorld(timeline);
            return timeline;
        }

        /// <summary>分身先于 M 出现在其对侧，场中的本体朝向分身。两只右臂在分散和二传时重复使用。</summary>
        private void SpawnParts()
        {
            var manager = Scene.EntityManager;
            var opposite = (float)NormalizeRad(MaleNorth + π);
            manager.SpawnNetworkBNpc(Npcs.欧米茄分身.At(Center + Polar(20, opposite), (float)MaleNorth), actor => _clone = actor);
            manager.SpawnNetworkBNpc(Npcs.欧米茄本体.At(Center, opposite), actor => _body = actor);
            manager.SpawnNetworkBNpc(Npcs.右臂.At(Center, πf), actor => _arms[0] = actor);
            manager.SpawnNetworkBNpc(Npcs.右臂.At(Center, πf), actor => _arms[1] = actor);
            manager.SpawnNetworkBNpc(Npcs.尾部组.At(Center, πf), actor => _tail = actor);
        }

        /// <summary>同一首领由 M 经液态变成 F。变形演出在场边，击退前返回场中。</summary>
        private void BuildTransformation(SimTimeline timeline)
        {
            var boss = Scene.OmegaM;
            var inward = (float)NormalizeRad(MaleNorth + π);
            timeline.At(8, Leave, "欧米茄 M 退场");
            timeline.At(10.15, ShowMale, "欧米茄 M 在场边出现");
            timeline.At(13.1, () => _body.PlayTimeline(7747), "场中本体出现");
            timeline.At(16.1, () => _clone.PlayTimeline(7747), "欧米茄分身出现");
            timeline.At(22.35, () => boss.Execute(Actions.变形F), "变形 F");
            timeline.At(23.35, () => Scene.NextDummy(boss.Pos, inward).Execute(Actions.变形演出1), "液态变形特效");
            timeline.At(23.4, () => OmegaMF.Liquid(boss, true, p2: false), "欧米茄进入液态");
            timeline.At(24.45, () => boss.Execute(Actions.变形演出2), "液态变形动作");
            timeline.At(24.95, () => boss.SetModelState(11), "液态待机");
            timeline.At(26.9, () => _clone.PlayTimeline(7737), "欧米茄分身退场");
            timeline.At(28.55, () => boss.Execute(Actions.西格玛液态变形), "液态转为欧米茄 F");
            timeline.At(29.45, () => _body.PlayTimeline(7737), "欧米茄本体退场");
            timeline.At(31.85, () => _body.Despawn(), "回收欧米茄本体");
            timeline.At(32.15, () => Scene.NextDummy(boss.Pos, inward).Execute(Actions.变形演出3), "欧米茄 F 变形特效");
            timeline.At(32.25, () => OmegaMF.Restore(boss, false, p2: false), "切换欧米茄 F 形态");
            timeline.At(32.75, () => boss.Execute(Actions.变形演出4), "欧米茄 F 变形动作");
            timeline.At(33.35, () => boss.SetModelState(11), "欧米茄 F 待机");
            timeline.At(34.8, () => boss.ExecuteAt(Actions.双子归位F, new Vector3(Center, 0), inward, hits: new[] { boss }), "欧米茄 F 回中演出");
            timeline.At(35.55, () => boss.ActorMove(new Vector3(Center, 0), inward, 0), "欧米茄 F 回中");
            timeline.At(39.05, () => boss.PlayTimeline(7737), "欧米茄 F 退场");
            timeline.At(41.05, () => _clone.Despawn(), "回收欧米茄分身");

            void Leave()
            {
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                boss.SetTargetable(false);
                boss.PlayTimeline(7737);
            }

            void ShowMale()
            {
                boss.ActorSetPos(new Vector3(Center + Polar(20, MaleNorth), 0), inward);
                boss.PlayTimeline(7747);
            }
        }
    }
}
