using Simulant.Simulation;

namespace Simulant.Content.U6b.Presets
{
    // P3 双入口共用逻辑；P5 全程继承一运。仅标记固定波奇猪装的 AI 逻辑，不处理自机和 NPC。
    internal sealed partial class P1Logic : IWhitePigParty { }
    internal sealed partial class P2Logic : IWhitePigParty { }
    internal sealed partial class U6b3_屏幕探测Logic : IWhitePigParty { }
    internal sealed partial class P4Logic : IWhitePigParty { }
    internal partial class U6b5_一运Logic : IWhitePigParty { }
    internal partial class U6b52_二运Logic : IWhitePigParty { }
    internal partial class U6b53_三运Logic : IWhitePigParty { }
}
