using Simulant.Simulation.Options;

namespace Simulant.Content.U6b.Presets
{
    // 仅用于练习小队的模拟槽位；不改职业，也不占用机制随机序列。
    internal sealed class PracticeRoleOption : ComboBoxOption<int>
    {
        internal PracticeRoleOption(string property) : base(property, "自己的职能", 1, new Map<int>
        {
            [1] = "MT", [2] = "ST", [3] = "H1", [4] = "H2",
            [5] = "D1", [6] = "D2", [7] = "D3", [8] = "D4"
        }) { }

        internal static int Fixed(int slot) => slot == 0 ? 1 : slot;

        internal override void RestoreValue(string value)
        {
            // 旧版 0 表示随机，P2/P4 的默认值也可能没有保存。
            if (string.IsNullOrWhiteSpace(value) || value.Trim() == "0") SetValue(1);
            else base.RestoreValue(value);
        }
    }
}
