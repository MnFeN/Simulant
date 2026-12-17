using Simulant.Content.U6a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Presets
{
    internal enum TrinityOrder
    {
        MeleeRangedHealers,
        HealersMeleeRanged,
        MeleeRanged
    }

    /// <summary>为龙威骑神练习准备小队和首领，在实体就绪后启动本段时间轴并处理结算反馈。</summary>
    internal abstract class U6aPreset : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 968;
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 27);
        public override PhaseData Phase => Scene.P7;
        public override int Level => 90;

        protected const TrinityOrder DefaultBaitOrder = TrinityOrder.MeleeRangedHealers;

        protected static ComboBoxOption<TrinityOrder> BaitOrderOption()
            => Choice(nameof(BaitOrder), "三剑一体接刀顺序", DefaultBaitOrder,
                (TrinityOrder.MeleeRangedHealers, "轮流：D12 - D34 - H12"),
                (TrinityOrder.HealersMeleeRanged, "轮流：H12 - D12 - D34"),
                (TrinityOrder.MeleeRanged, "轮流：D12 - D34"));

        internal static readonly Vector2 Center = new Vector2(100, 100);
        private static readonly Vector2 North = new Vector2(0, -1);
        internal static readonly int[] Slots = Enumerable.Range(0, 8).ToArray();

        public TrinityOrder BaitOrder { get; set; }

        private readonly int _helperCount;
        protected virtual Vector2 InitialBossPosition => Center;
        protected virtual bool InitialBossTargetable => true;

        protected U6aPreset(int helperCount) => _helperCount = helperCount;

        protected sealed override void OnStart()
        {
            PrepareParty();
            var heading = InitialBossPosition == Center ? π : InitialBossPosition.HeadingTo(Center);
            Scene.PrepareThordan(InitialBossPosition, (float)heading, InitialBossTargetable);
            Scene.SpawnHelpers(_helperCount, new Vector3(Center, 0), Scene.HelperNameId);
            Scheduler.ScheduleAfter(2, Begin, "龙威骑神与演出实体就绪");
        }

        private void Begin()
        {
            Scene.StartThordanCombat();
            PlaceParty(slot => SimPosition.Ellipse(三剑一体.Position(North, slot, -1), 0.3f), Center);

            var timeline = BuildExercise();
            BeginTimeline();
            PlayFromOrigin(timeline);
        }

        protected abstract SimTimeline BuildExercise();

        /// <summary>在指定时刻提示练习完成，保留三秒演出后回收。</summary>
        protected SimTimeline Finish(SimTimeline timeline, double at)
        {
            timeline.At(at, () =>
            {
                MarkCorrect(Scene.Party[Self]);
                _host.LogSim($"［绝龙诗］{_preset.Name}练习完成。");
            }, "完成练习");
            return timeline.At(at + 3, FinishTimeline, "回收绝龙诗 P7 模拟实体");
        }

        internal static Vector2 Relative(Vector2 front, float right, float forward)
            => Center + front.RotateDir(-1, 4) * right + front * forward;

        /// <summary>以首领正面为相对北，依次取左前、右前、后方三剑的单位方向。</summary>
        protected static Vector2[] P7SwordDirections(Vector2 front)
        {
            var rotation = North.RelAngleTo(front);
            Vector2 Direction(int dirN3) => PolarDirN3(1, dirN3).Rotate(rotation);
            return new[] { Direction(0), Direction(2), Direction(1) };
        }

        /// <summary>取得地火和塔共用的八米落点。</summary>
        protected static Vector2 SwordCenter(Vector2 direction) => Center + 8 * direction;
    }
}
