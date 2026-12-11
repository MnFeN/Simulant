using Simulant.Content.U6a.Abilities;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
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
            => new ComboBoxOption<TrinityOrder>(nameof(BaitOrder), "三剑一体接刀顺序",
                DefaultBaitOrder, new Map<TrinityOrder>
                {
                    [TrinityOrder.MeleeRangedHealers] = "轮流：D12 - D34 - H12",
                    [TrinityOrder.HealersMeleeRanged] = "轮流：H12 - D12 - D34",
                    [TrinityOrder.MeleeRanged] = "轮流：D12 - D34"
                });

        internal static readonly Vector2 Center = new Vector2(100, 100);
        private static readonly Vector2 North = new Vector2(0, -1);
        internal static readonly int[] Slots = Enumerable.Range(0, 8).ToArray();
        protected readonly 三剑一体 Trinity;

        [SimOption(IsOptional = true)] public TrinityOrder BaitOrder { get; set; }

        private readonly int _helperCount;
        protected virtual Vector2 InitialBossPosition => Center;
        protected virtual bool InitialBossTargetable => true;

        protected U6aPreset(int helperCount)
        {
            Trinity = new 三剑一体(this);
            _helperCount = helperCount;
        }

        protected sealed override void BuildTimeline(SimTimeline timeline)
        {
            timeline.At(0, () => PrepareParty(PrepareEnemies), "准备绝龙诗 P7 小队");
        }

        private void PrepareEnemies()
        {
            var ready = WhenActorsReady(_helperCount + 1, 2, Begin, "龙威骑神与演出实体就绪");
            var heading = InitialBossPosition == Center ? π : InitialBossPosition.HeadingTo(Center);
            Scene.PrepareThordan(InitialBossPosition, (float)heading, InitialBossTargetable, ready);
            Scene.SpawnHelpers(_helperCount, new Vector3(Center, 0), ready, Scene.BossName);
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

        protected void Finish(SimTimeline timeline, double at)
        {
            timeline.At(at, () =>
            {
                VfxManager.ShowLockOn(Scene.Party[Self].Address, "m0489trg_a0c");
                _host.LogSim($"［绝龙诗］{_preset.Name}练习完成。");
            }, "完成练习");
            timeline.At(at + 3, FinishTimeline, "回收绝龙诗 P7 模拟实体");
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

        internal AreaMechanic Avoid(string name, ActionArea area, Vector2 center, Action<MechanicResult> visual)
            => new AreaMechanic(name, area, center)
            {
                MaxPlayers = 0,
                Visual = visual,
                Failed = result => Report(result.DescribeFailure(name, Array.Empty<int>()).WithAttribution(
                    result.Participants.Select(member => member.Slot)), result)
            };

        internal void Report(MechanicError error, MechanicResult result = null)
        {
            var message = error.Format(Self, slot => Roles[slot]);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            foreach (var offender in error.Offenders)
                if (Scene.Party[offender].IsActive)
                    VfxManager.ShowLockOn(Scene.Party[offender].Address, "m0489trg_b0c");
            if (result != null)
                result.FailureReported = true;
        }
    }
}
