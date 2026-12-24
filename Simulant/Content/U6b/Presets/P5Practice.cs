using Simulant.Simulation.Options;

namespace Simulant.Content.U6b.Presets
{
    internal static class P5Practice
    {
        internal static ComboBoxOption<int> RoleOption(string property) => new PracticeRoleOption(property);
    }
}
