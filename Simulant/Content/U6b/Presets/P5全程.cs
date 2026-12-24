using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>
    /// 全程共享一支小队和一条会话时间轴，由各段自己的逻辑负责机制及资源回收。
    /// 原有 P5-1/P5-2/P5-3 三个选项保留，本选项是下拉列表里多出来的第四项。
    /// </summary>
    [PhaseSelectionOrder(5.04)]
    internal class P5全程 : SimPresetBase, IRerollOnRetry
    {
        public override int TerritoryId => 1122;
        public override string Name => "P5 全程（一运→二运→三运）";
        public override string Author => "DSH";
        public override DateTime LastUpdated => new DateTime(2026, 12, 20);
        public override PhaseData Phase => U6b.P5;
        public override WaymarkLayout Waymarks => U6b.Waymarks;
        public override int Level => 90;
        public override Type SimLogicType => typeof(U6b5_全程Logic);
        public override string Description =>
            "P5 全程连跑（合并选项）：从开场一直播放到三运结束。\n\n" +
            "一运：练习流程版（随机眼位、真实连线颜色、飞拳、大眼睛直线、你好世界传递与潜能量、小电视、一传）。\n" +
            "二运：西格玛读条/波动炮/背环激光/剑连击B/太阳射线。\n" +
            "三运：欧米茄读条/扩散波动炮/剑连击B/冰封/盾连击G/探测式波动炮/冲击波/太阳射线/盲信/狂暴。\n\n" +
            "沿用单练的走位与判定，按职能继承潜能量；自机手动，重开重抽，Shift 复盘。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            P5Practice.RoleOption(nameof(U6b5_一运Logic.PlayerSlot)),
        };
    }

    internal class U6b5_全程Logic : U6b5_一运Logic
    {
        public U6b5_全程Logic(PluginHost host, SimPresetBase preset) : base(host, preset)
        {
        }

        private U6b52_二运Logic _sigma;
        private U6b53_三运Logic _omega;

        protected override void AfterDelta(int[] potential)
        {
            ReleaseDelta();
            _sigma = new U6b52_二运Logic(_host, _preset) {
                Random = Random, EntityManager = EntityManager, Scheduler = Scheduler, FinishTimeline = FinishTimeline
            };
            _sigma.StartContinuation(PlayerSlot, potential, AfterSigma);
        }

        private void AfterSigma(int[] potential,SimActor openingBoss)
        {
            _sigma = null;
            _omega = new U6b53_三运Logic(_host, _preset) {
                Random = Random, EntityManager = EntityManager, Scheduler = Scheduler, FinishTimeline = FinishTimeline
            };
            _omega.StartContinuation(PlayerSlot, potential,openingBoss);
        }

        protected override void OnStop()
        {
            try { _omega?.StopContinuation(); _sigma?.StopContinuation(); }
            finally { base.OnStop(); }
        }
    }
}
