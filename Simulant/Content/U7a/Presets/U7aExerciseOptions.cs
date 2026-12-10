using Simulant.Simulation.Options;

namespace Simulant.Content.U7a.Presets
{
    internal enum Dir4
    {
        [RandomEnum(N, W, S, E)]
        Random = -1,
        N = 0, W = 1, S = 2, E = 3
    }

    internal enum ExerciseDirection
    {
        [RandomEnum(N, NW, W, SW, S, SE, E, NE)]
        Random = -1,
        N = 0, NW = 1, W = 2, SW = 3, S = 4, SE = 5, E = 6, NE = 7
    }

    internal enum ExerciseTurn
    {
        [RandomEnum(Clockwise, Counterclockwise)]
        Random,
        Clockwise,
        Counterclockwise
    }

    internal static class U7aExerciseOptions
    {
        internal static ComboBoxOption<Dir4> Direction4(string property, string label)
            => new ComboBoxOption<Dir4>(property, label, Dir4.Random, new Map<Dir4>
            {
                [Dir4.Random] = "随机",
                [Dir4.N] = "北 (0)",
                [Dir4.W] = "西 (1)",
                [Dir4.S] = "南 (2)",
                [Dir4.E] = "东 (3)"
            });

        internal static ComboBoxOption<ExerciseDirection> Direction(string property, string label)
            => new ComboBoxOption<ExerciseDirection>(property, label, ExerciseDirection.Random, new Map<ExerciseDirection>
            {
                [ExerciseDirection.Random] = "随机", [ExerciseDirection.N] = "北 (0)", [ExerciseDirection.NW] = "西北 (1)",
                [ExerciseDirection.W] = "西 (2)", [ExerciseDirection.SW] = "西南 (3)", [ExerciseDirection.S] = "南 (4)",
                [ExerciseDirection.SE] = "东南 (5)", [ExerciseDirection.E] = "东 (6)", [ExerciseDirection.NE] = "东北 (7)"
            });

        internal static ComboBoxOption<ExerciseTurn> Turn(string property, string label)
            => new ComboBoxOption<ExerciseTurn>(property, label, ExerciseTurn.Random, new Map<ExerciseTurn>
            {
                [ExerciseTurn.Random] = "随机", [ExerciseTurn.Clockwise] = "顺时针", [ExerciseTurn.Counterclockwise] = "逆时针"
            });

        internal static CheckBoxOption FastOpeningOption() => new CheckBoxOption("FastOpening", "开场读条加速", false,
            "开场咏唱缩短为 1 秒，后续机制同步提前。");
    }
}
