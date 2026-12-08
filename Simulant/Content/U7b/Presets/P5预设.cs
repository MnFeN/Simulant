using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using System;

namespace Simulant.Content.U7b.Presets
{
    internal abstract class P5Preset : SimPresetBase
    {
        public override int TerritoryId => 1363;
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 27);
        public override PhaseData Phase => U7b.P5;
        public override WaymarkLayout Waymarks => U7b.Waymarks;
        public override int Level => 100;
        public override string Description =>
            "7.x 客户端需要在本次游戏运行中实际进入过绝妖星，才能解密本体模型和部分读条名称。";

        protected static ComboBoxOption<int> PlayerOption()
            => new ComboBoxOption<int>(nameof(P5ExerciseLogic.PlayerSlot), "自身职能", 0, new Map<int>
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
    }
}
