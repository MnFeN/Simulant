using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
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
using Monitor = Simulant.Content.U6b.Presets.P32屏幕探测.Monitor;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>潜能量欧米茄。两轮男女分身和扩散波动炮后，三传处理屏幕，四传接线拉开冲击波。</summary>
    [Ignore]
    [PhaseSelectionOrder(5.3)]
    internal sealed partial class P53三运 : P5DynamisPresetBase
    {
        internal enum World
        {
            Random, Far1, Near1, Far2, Near2, None
        }

        internal enum Wave
        {
            [RandomEnum(FrontBack, Sides)]
            Random, FrontBack, Sides
        }

        public override string Name => "P5-3 三运（欧米茄）";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 25);
        public override string Description =>
            "从欧米茄潜能量起读开始。按 MT、ST、H1、H2、D1～D4 优先级分组。\n" +
            "三传以屏幕侧为北，四传以欧米茄分身为北。禁止 1、2 分别在左、右接屏幕或接线。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(SelfWorld), "自身远近世界", World.Random,
                (World.Random, "随机"),
                (World.Far1, "一号远世界"),
                (World.Near1, "一号近世界"),
                (World.Far2, "二号远世界"),
                (World.Near2, "二号近世界"),
                (World.None, "无点名")),
            Choice(nameof(FirstWave), "扩散波动炮", Wave.Random,
                (Wave.Random, "随机"),
                (Wave.FrontBack, "先前后，再左右"),
                (Wave.Sides, "先左右，再前后")),
            Choice(nameof(BossMonitor), "本体屏幕", Monitor.Either,
                (Monitor.Either, "随机"),
                (Monitor.Left, "左侧屏幕"),
                (Monitor.Right, "右侧屏幕"))
        };

        internal World SelfWorld { get; set; }
        internal Wave FirstWave { get; set; }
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

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            SelfWorld = World.Random;
            FirstWave = Wave.Random.ResolveRandom(Random);
            BossMonitor = Monitor.Either.ResolveRandom(Random);
        }

        internal override SimTimeline BuildMechanic()
        {
            var timeline = base.BuildMechanic();
            timeline.At(0, SpawnClones, "欧米茄与两组男女分身就位");
            timeline.At(0, () => Scene.OmegaM.FollowTopEnmity = EnmityFollowMode.FacingOnly, "欧米茄F读条及动画锁后转向一仇");
            timeline.Repeat(5.55, 3.02, 9, _ => AutoAttackTwin(Scene.OmegaM, Actions.AutoAttack_P5F), "欧米茄F普攻");
            timeline.At(8, Transform, "男女分身变形");
            timeline.At(8, MarkWorlds, "两组远近世界点名");
            timeline.At(10.15, () => _body.PlayTimeline(7747), "欧米茄本体出现");
            timeline.At(10.15, () => RevealPair(0), "第一组男女分身出现");
            timeline.At(14.15, () => RevealPair(1), "第二组男女分身出现");
            timeline.At(14.35, StartWaves, "扩散波动炮读条");
            timeline.At(21.8, () => CastPair(0), "第一组男女分身读条");
            timeline.At(22.45, () => CastCones(0), "第一次扩散波动炮");
            timeline.At(23.6, () => MoveAll(SafeSpot(1), 26.5, 27.8, urgent: true), "前往第二组安全区");
            timeline.At(25.8, () => CastPair(1), "第二组男女分身读条");
            timeline.At(26.4, SecondWave, "本体向垂直方向发射");
            timeline.At(26.5, () => CastCones(1), "第二次扩散波动炮");
            timeline.At(30.3, HideBoss, "欧米茄F不可选中");
            timeline.At(30.5, HideClones, "欧米茄F与男女分身消失");
            timeline.At(32.8, DespawnClones, "回收男女分身");

            AddWorlds(timeline);
            timeline.At(58.2, () => Scene.OmegaM.ActorSetPos(new Vector3(Center, 0), πf), "欧米茄F返回场中");
            timeline.At(58.3, () => Scene.OmegaM.PlayTimeline(7747), "欧米茄F出现");
            timeline.At(60.5, () => MoveAll(SimPosition.Ellipse(Center, 5), (62, 64.5), 65), "全员回场中");
            timeline.At(62.35, ReturnBoss, "欧米茄F可选中");
            return timeline;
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
            var local = shield
                ? sword ? new Vector2(-2.35f, -2.35f) : new Vector2(-6.5f, -4.53f)
                : sword ? new Vector2(2.35f, 2.35f) : new Vector2(6.59f, 3.41f);
            var dirN4 = _maleDirN4[round];
            var frontBack = FrontBack(round);
            if (frontBack != (dirN4 % 2 == 0))
                local.X = -local.X;
            return SimPosition.Ellipse(Center + local.RotateDir(dirN4 + 0.5, 4), 1.25f);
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
