using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(2.5)]
    internal sealed class P25绝对零度 : SimPresetBase
    {
        public override int TerritoryId => 1238;
        public override string Name => "P2.5 绝对零度";
        public override string Author => "阿洛 / Akitokunnn";
        public override DateTime LastUpdated => new DateTime(2026, 12, 6);
        public override PhaseData Phase => U7a.P25;
        public override int Level => 100;
        public override Type SimLogicType => typeof(AbsoluteZeroLogic);
        public override WaymarkLayout Waymarks => U7a.Waymarks;
        public override string Description => "从永久冰晶可选中开始，练习光暗水晶引导与严冬射线。永久冰晶在可选中后 39.203 秒倒下。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player()
        };
    }

    internal sealed partial class AbsoluteZeroLogic : U7aEarlyExerciseLogic
    {
        private double _defeatAt;
        internal IReadOnlyList<SimActor> JunctionDarkCrystals => _darkCrystals;
        internal SimActor JunctionShiva { get; private set; }

        internal SimActor JunctionSpeaker
        {
            get => _gaia;
            set => _gaia = value;
        }

        protected override uint BossBaseId => 17829;
        protected override uint BossNameId => 9358;
        protected override uint BossLayoutId => 10836989;
        protected override ushort? BossModel => 476;
        protected override float InitialBossHeading => 0;

        public AbsoluteZeroLogic(PluginHost host, SimPresetBase preset) : base(host, preset, 3 * CrystalCount)
        {
        }

        protected override void ConfigureBossSpawn(NetworkNpcSpawnSpec spec)
        {
            if (PreparedByStage)
            {
                spec.EventId = _host.ZoneService.ContentDirectorId;
                spec.MaxHealthPoints = 2513805;
            }
        }

        protected override void OnBossSpawned()
        {
            if (!PreparedByStage)
                OnStageBossTargetable();
        }

        protected override void OnStageBossTargetable()
        {
            if (PreparedByStage)
                OpenCrystalLinks();

            _defeatAt = Scheduler.ScheduleAfter(DefeatAfterTargetable, DefeatCrystal, "永久冰晶倒下").Seconds;
        }

        private void DefeatCrystal()
        {
            Oracle.StopCasting();
            if (IsStage)
            {
                Oracle.ActorControl(ActorControlCategory.DeathAnimation);
                Oracle.ActorControl(ActorControlCategory.SetStatus, 2);
                _gaia.ActorControl(ActorControlCategory.SetModelState, 0x21);
                Oracle.SetScriptedDefeat();
                Signal(SimStageSignal.CombatEnded);
                return;
            }

            MarkCrystalDefeated(Oracle);
            _gaia.ActorControl(ActorControlCategory.SetModelState, 0x21);
            Map(0x18, 8, 4);
            EntityManager.SetCombatTarget(null);
            foreach (var actor in _darkCrystals)
                EntityManager.Delete(actor);
            GatherAtC(Party, Self, _defeatAt, _defeatAt + 5);
            Complete();
        }

        /// <summary>碎冰后让模拟队友到南侧 C 点集合。</summary>
        internal static void GatherAtC(IReadOnlyList<SimActor> party, int self, double start, double holdUntil)
        {
            var mark = U7a.Waymarks["C"].Value;
            var destination = Spot(new Vector2(mark.X, mark.Y), 1.2f);
            for (var slot = 0; slot < party.Count; slot++)
                if (slot != self)
                    party[slot].MoveForMechanic(destination, start + 5, holdUntil, urgent: true);
        }

        private void MarkCrystalDefeated(SimActor crystal)
        {
            crystal.SetScriptedDefeat();
            crystal.ActorControl(ActorControlCategory.ResetActionTimeline);
            crystal.ActorControl(ActorControlCategory.DeathAnimation, 0xFFFF);
            crystal.ActorControl(ActorControlCategory.SetStatus, 2);
            crystal.SetTargetable(false);
            EntityManager.SetEnemyListVisibility(crystal, false);
        }
    }
}
