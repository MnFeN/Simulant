using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using System;

namespace Simulant.Content.U6a.Presets
{
    internal abstract class P7Preset : SimPresetBase
    {
        public override int TerritoryId => 968;
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 27);
        public override PhaseData Phase => U6a.P7;
        public override int Level => 90;

        protected static ComboBoxOption<int> PlayerOption()
            => new ComboBoxOption<int>(nameof(P7ExerciseLogic.PlayerSlot), "自身职能", 0, new Map<int>
            {
                [0] = "按当前职业",
                [1] = "MT",
                [2] = "ST",
                [3] = "H1",
                [4] = "H2",
                [5] = "D1",
                [6] = "D2",
                [7] = "D3",
                [8] = "D4"
            });

        protected static ComboBoxOption<TrinityOrder> BaitOrderOption()
            => new ComboBoxOption<TrinityOrder>(nameof(P7ExerciseLogic.BaitOrder), "三剑一体接刀顺序",
                TrinityOrder.MeleeRangedHealers, new Map<TrinityOrder>
                {
                    [TrinityOrder.MeleeRangedHealers] = "轮流：D12 - D34 - H12",
                    [TrinityOrder.HealersMeleeRanged] = "轮流：H12 - D12 - D34",
                    [TrinityOrder.MeleeRanged] = "轮流：D12 - D34"
                });
    }
}
