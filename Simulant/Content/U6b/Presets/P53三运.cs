using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.UI;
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
using Monitor = Simulant.Content.U6b.Presets.P32屏幕探测.Monitor;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>潜能量欧米茄。两轮男女分身和扩散波动炮后，三传处理屏幕，四传接线拉开冲击波。</summary>
    [PhaseSelectionOrder(5.3)]
    internal sealed partial class P53三运 : P5DynamisPresetBase
    {
        internal enum Wave
        {
            [RandomEnum(FrontBack, Sides)]
            Random, FrontBack, Sides
        }

        public override string Name => "P5-3 三运（欧米茄）";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 31);
        public override string Description => "为确保可练习全部情况，远近世界点名全随机，无优先级。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice<MarkerType?>(nameof(ThirdMark), "三传点名", null,
                (null, "随机"),
                (MarkerType.Attack1, "攻击 1（远传 2）"),
                (MarkerType.Attack2, "攻击 2（远传 1）"),
                (MarkerType.Attack3, "攻击 3（近传 1）"),
                (MarkerType.Attack4, "攻击 4（近传 2）"),
                (MarkerType.Bind1, "锁链 1（远世界）"),
                (MarkerType.Bind2, "锁链 2（近世界）"),
                (MarkerType.Stop1, "禁止 1（闲人，引导屏幕）"),
                (MarkerType.Stop2, "禁止 2（闲人，引导屏幕）")),
            Choice<MarkerType?>(nameof(FourthMark), "四传点名", null,
                (null, "随机"),
                (MarkerType.Attack1, "攻击 1（远传 2）"),
                (MarkerType.Attack2, "攻击 2（远传 1）"),
                (MarkerType.Attack3, "攻击 3（近传 1）"),
                (MarkerType.Attack4, "攻击 4（近传 2）"),
                (MarkerType.Bind1, "锁链 1（远世界）"),
                (MarkerType.Bind2, "锁链 2（近世界）"),
                (MarkerType.Stop1, "禁止 1（闲人，接线）"),
                (MarkerType.Stop2, "禁止 2（闲人，接线）")),
            Choice(nameof(FirstWave), "扩散波动炮", Wave.Random,
                (Wave.Random, "随机"),
                (Wave.FrontBack, "先前后，再左右"),
                (Wave.Sides, "先左右，再前后")),
            new CheckBoxOption(nameof(HidePartyDuringCombo), "M/F 组合技期间隐藏队友", false,
                "第一组分身出现时隐藏其他七人，第二次扩散波动炮结算后恢复。完整 P5 沿用此设置。"),
            Choice(nameof(BossMonitor), "本体屏幕", Monitor.Either,
                (Monitor.Either, "随机"),
                (Monitor.Left, "左侧屏幕"),
                (Monitor.Right, "右侧屏幕"))
        };

        internal MarkerType? ThirdMark { get; set; }
        internal MarkerType? FourthMark { get; set; }
        internal Wave FirstWave { get; set; }
        internal bool HidePartyDuringCombo { get; set; }
        internal Monitor BossMonitor { get; set; }

        protected override int Operation => 3;
        protected override double EndAt => 65;
        // 三传两发远近世界后，屏幕侧最多覆盖八人。
        protected override int HelperCount => 10;

        private SimActor _body;
        private SimActor _beetle;
        private int _beetleDir4;
        private readonly SimActor[] _men = new SimActor[2];
        private readonly SimActor[] _women = new SimActor[2];
        private readonly int[] _maleDirN4 = new int[2];
        private (bool Shield, bool Sword)[] _forms;

        protected override void PrepareBosses()
        {
            if (IsBind(ThirdMark) && IsBind(FourthMark))
                throw new InvalidOperationException("三传和四传的世界持有者不能重复，请勿两轮都选锁链。");
            if (IsStop(ThirdMark) && IsStop(FourthMark))
                throw new InvalidOperationException("两轮都选禁止将无法获得三层潜能量，请勿两轮都选禁止。");
            base.PrepareBosses();

            bool IsBind(MarkerType? mark) => mark == MarkerType.Bind1 || mark == MarkerType.Bind2;
            bool IsStop(MarkerType? mark) => mark == MarkerType.Stop1 || mark == MarkerType.Stop2;
        }

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            HidePartyDuringCombo = options.Read(nameof(HidePartyDuringCombo), false);
            FirstWave = Wave.Random.ResolveRandom(Random);
            BossMonitor = Monitor.Either.ResolveRandom(Random);
        }

        internal override SimTimeline BuildMechanic()
        {
            const double firstPairAt = 10.15;
            const double comboEnd = 27.8;
            var timeline = base.BuildMechanic();
            timeline.At(0, SpawnClones, "欧米茄与两组男女分身就位");
            timeline.At(0, () => Scene.OmegaM.FollowTopEnmity = EnmityFollowMode.FacingOnly, "欧米茄F读条及动画锁后转向一仇");
            timeline.Repeat(5.55, 3.02, 9, _ => AutoAttackTwin(Scene.OmegaM, Actions.AutoAttack_P5F), "欧米茄F普攻");
            timeline.At(8, Transform, "男女分身变形");
            timeline.At(8, MarkWorlds, "两组远近世界点名");
            if (HidePartyDuringCombo)
            {
                timeline.At(firstPairAt, () => SetPartyHidden(true), "M/F 组合技隐藏队友");
                timeline.At(comboEnd, () => SetPartyHidden(false), "M/F 组合技结束，恢复队友显示");
            }
            timeline.At(firstPairAt, () => _body.PlayTimeline(7747), "欧米茄本体出现");
            timeline.At(firstPairAt, () => RevealPair(0), "第一组男女分身出现");
            timeline.At(14.15, () => RevealPair(1), "第二组男女分身出现");
            timeline.At(14.35, StartWaves, "扩散波动炮读条");
            timeline.At(21.8, () => CastPair(0), "第一组男女分身读条");
            timeline.At(22.45, () => CastCones(0), "第一次扩散波动炮");
            timeline.At(23.6, () => MoveAll(SafeSpot(1), 26.5, comboEnd, urgent: true), "前往第二组安全区");
            timeline.At(25.8, () => CastPair(1), "第二组男女分身读条");
            timeline.At(26.4, SecondWave, "本体向垂直方向发射");
            timeline.At(26.5, () => CastCones(1), "第二次扩散波动炮");
            timeline.At(30.3, HideBoss, "欧米茄F不可选中");
            timeline.At(30.5, HideClones, "欧米茄F与男女分身消失");
            timeline.At(32.8, DespawnClones, "回收男女分身");

            AddWorlds(timeline);
            timeline.At(58.2, () => Scene.OmegaM.ActorSetPos(new Vector3(Center, 0), πf), "欧米茄F返回场中");
            timeline.At(58.3, () => Scene.OmegaM.PlayTimeline(7747), "欧米茄F出现");
            timeline.At(60.5, () => MoveAll(SimPosition.Ellipse(Center, 6), (62, 64.5), 65), "全员回场中");
            timeline.At(62.35, ReturnBoss, "欧米茄F可选中");
            return timeline;
        }

        /// <summary>只切换假队友的可见性，保留两轮走位、受击判定和三传头标。</summary>
        private void SetPartyHidden(bool hidden)
        {
            foreach (var slot in AllSlots)
                if (slot != Self)
                    Scene.Party[slot].ActorControl(ActorControlCategory.SetObjectVisibility, hidden ? 1u : 0u);
        }

        private void SpawnClones()
        {
            // 两名 M 占相邻斜点，各自与一名 F 隔场相对。两轮从四种变形组合中抽取不同的两种。
            _maleDirN4[0] = Random.Next(4);
            _maleDirN4[1] = (_maleDirN4[0] + (Random.Next(2) == 0 ? 1 : 3)) % 4;
            _forms = Random.Shuffled((true, true), (true, false), (false, true), (false, false));
            _beetleDir4 = Random.Next(4);
            Scene.EntityManager.SpawnNetworkBNpc(Npcs.欧米茄本体.At(Center, πf), actor => _body = actor);
            for (var i = 0; i < 2; i++)
            {
                var round = i;
                var heading = _maleDirN4[i].DirToRad(-4);
                var offset = Polar(10, heading);
                var male = Npcs.欧米茄M分身.At(Center + offset, (float)NormalizeRad(heading + π));
                var female = Npcs.欧米茄F分身.At(Center - offset, (float)heading);
                Scene.EntityManager.SpawnNetworkBNpc(male, actor => _men[round] = actor);
                Scene.EntityManager.SpawnNetworkBNpc(female, actor => _women[round] = actor);
            }

            var beetle = Npcs.欧米茄分身.At(Center + PolarDir(20, _beetleDir4, 4), (float)(_beetleDir4 + 2).DirToRad(4));
            Scene.EntityManager.SpawnNetworkBNpc(beetle, actor => _beetle = actor);
        }

        private void Transform()
        {
            for (var i = 0; i < 2; i++)
            {
                if (_forms[i].Shield)
                    OmegaMF.DrawWeapon(_men[i]);
                if (_forms[i].Sword)
                    OmegaMF.DrawWeapon(_women[i]);
            }
        }

        private void RevealPair(int round)
        {
            _men[round].PlayTimeline(7747);
            _women[round].PlayTimeline(7747);
        }

        private void StartWaves()
        {
            _body.Cast(FirstWave == Wave.FrontBack ? Actions.扩散波动炮_先前后 : Actions.扩散波动炮_先左右);
            MoveAll(SafeSpot(0), (17.5, 22), 23.6);
        }

        private void SecondWave()
            => _body.Execute(FirstWave == Wave.FrontBack ? Actions.扩散波动炮_后左右 : Actions.扩散波动炮_后前后);

        private void CastPair(int round)
        {
            var (shield, sword) = _forms[round];
            var name = $"第 {round + 1} 组分身";
            OmegaMF.WeaponCastM(this, _men[round], shield, name);
            OmegaMF.WeaponCastF(this, _women[round], sword, name);
        }

        private bool FrontBack(int round) => (FirstWave == Wave.FrontBack) == (round == 0);

        /// <summary>本体负责读条和演出，实际伤害由场中两个朝向相反的扇形分别判定。</summary>
        private void CastCones(int round)
        {
            var frontBack = FrontBack(round);
            var name = $"第 {round + 1} 次扩散波动炮" + (frontBack ? "（前后）" : "（左右）");
            var dir4 = frontBack ? 0 : 1;
            for (var i = 0; i < 2; i++)
            {
                var heading = (float)(dir4 + i * 2).DirToRad(4);
                Scene.NextDummy(Center, heading).Cast(Actions.扩散波动炮_实际扇形, heading: heading)
                    .OnHit(hit => CheckDamageDown(name, hit));
            }
        }

        /// <summary>以 M 所在方位为北，波动炮打向 M 逆时针一侧时镜像安全点（数据源：宝宝椅触发器）。</summary>
        private SimPosition SafeSpot(int round)
        {
            var (shield, sword) = _forms[round];
            var dirN4 = _maleDirN4[round];
            var mirror = FrontBack(round) != (dirN4 % 2 == 0);
            // 辣翅沿中间通道散开，十字分别沿月环内缘和钢铁外侧散开。两轮最远转移约 15.8 米。
            if (sword)
                return Spot(2.5f, 4, 3.25f, 1.1f, 10);
            return shield ? Spot(6.65f, 5, 2.1f, 1.3f, 19) : Spot(6.75f, 3.4f, 1.55f, 1.3f, 78);

            SimPosition Spot(float x, float y, float semiMajor, float semiMinor, double degrees)
            {
                var local = new Vector2(mirror ? -x : x, y);
                var rotation = StepToRad(dirN4 + 0.5, 4);
                // 月环与钢铁相差半圈，椭圆轴向不变。左右镜像要同时翻转偏移和轴向。
                return SimPosition.Ellipse(Center + (shield ? -local : local).Rotate(rotation),
                    semiMajor, semiMinor, rotation + (mirror ? -degrees : degrees).Deg());
            }
        }

        private void HideBoss()
        {
            Scene.OmegaM.FollowTopEnmity = EnmityFollowMode.Disabled;
            Scene.OmegaM.SetTargetable(false);
        }

        private void HideClones()
        {
            Scene.OmegaM.PlayTimeline(7737);
            foreach (var clone in _men.Concat(_women))
                clone.PlayTimeline(7737);
        }

        private void DespawnClones()
        {
            foreach (var clone in _men.Concat(_women))
                clone.Despawn();
        }

        private void ReturnBoss()
        {
            Scene.OmegaM.SetTargetable(true);
            Scene.OmegaM.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }
    }
}
