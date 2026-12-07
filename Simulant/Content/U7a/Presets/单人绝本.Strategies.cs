using Simulant.Simulation;
using Simulant.Simulation.Options;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U7a.Presets
{
    internal static class SoloStrategyOptions
    {
        internal static IEnumerable<SimOptionBase> EditorOptions()
        {
            foreach (var stage in new[] { SoloStage.P1, SoloStage.P2, SoloStage.P3, SoloStage.P4, SoloStage.Crystallize, SoloStage.P5 })
                foreach (var group in Groups(stage))
                {
                    yield return new LabelOption(group.Name);
                    foreach (var option in group.Options)
                        yield return option;
                }
        }

        internal static IEnumerable<SimOptionBase> StageOptions(SoloStage stage, SimPresetBase preset, IReadOnlyDictionary<string, string> snapshot)
        {
            var strategies = Groups(stage).SelectMany(group => group.Options).ToDictionary(option => option.PropertyName);
            foreach (var option in strategies.Values)
            {
                if (snapshot.TryGetValue(option.PropertyName, out var value))
                    option.RestoreValue(value);
                yield return option;
            }

            foreach (var option in preset.Options)
                if (option.PropertyName != null && !strategies.ContainsKey(option.PropertyName))
                    yield return option;
        }

        private static IEnumerable<(string Name, SimOptionBase[] Options)> Groups(SoloStage stage)
        {
            switch (stage)
            {
                case SoloStage.P2:
                    yield return Select(new P22镜中奇遇(), (nameof(MirrorMirrorLogic.RedAssignment), null));
                    yield return Default(Select(new P23光之失控(), (nameof(LightRampantLogic.Strategy), null)),
                        nameof(LightRampantLogic.Strategy), LightRampantStrategy.Mmw);
                    break;
                case SoloStage.P3:
                    yield return Select(new P31时间压缩绝(), (nameof(RelativityLogic.Solution), nameof(P3Logic.RelativityStrategy)));
                    yield return Select(new P32启示(),
                        (nameof(ApocalypseLogic.Solution), nameof(P3Logic.ApocalypseStrategy)),
                        (nameof(ApocalypseLogic.SwapMeleeSpread), null), (nameof(ApocalypseLogic.SwapRangedSpread), null),
                        (nameof(ApocalypseLogic.HalfReference), null), (nameof(ApocalypseLogic.Half), null),
                        (nameof(ApocalypseLogic.BaitTank), null));
                    break;
                case SoloStage.P4:
                    yield return Select(new P41光与暗的龙诗(),
                        (nameof(DarklitLogic.Solution), nameof(P4FrontLogic.DarklitStrategy)), (nameof(DarklitLogic.HourglassSwap), null),
                        (nameof(DarklitLogic.SquareSwap), null), (nameof(DarklitLogic.TankBait), null));
                    break;
                case SoloStage.Crystallize:
                    yield return Select(new P42时间结晶(),
                        (nameof(CrystallizeTimeLogic.Solution), null), (nameof(CrystallizeTimeLogic.RedPriority), null));
                    break;
                case SoloStage.P5:
                    yield return Select(new P52复乐园(),
                        (nameof(ParadiseRegainedLogic.TowerRule), null), (nameof(ParadiseRegainedLogic.TowerGroups), null));
                    yield return Select(new P53星灵之剑(), (nameof(PolarizingStrikesLogic.Order), null));
                    break;
            }
        }

        private static (string Name, SimOptionBase[] Options) Default<T>((string Name, SimOptionBase[] Options) group,
            string propertyName, T value)
        {
            ((SimOption<T>)group.Options.Single(option => option.PropertyName == propertyName)).WithDefault(value);
            return group;
        }

        private static (string, SimOptionBase[]) Select(SimPresetBase practice, params (string Source, string Target)[] fields)
            => (practice.Name, fields.Select(field => practice.Options.Single(option => option.PropertyName == field.Source)
                .WithPropertyName(field.Target ?? field.Source)).ToArray());
    }
}
