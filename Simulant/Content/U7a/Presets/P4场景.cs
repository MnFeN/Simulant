using Simulant.Simulation.Runtime;
using System.Collections.Generic;

namespace Simulant.Content.U7a.Presets
{
    /// <summary>P4 前半生成并交给时间结晶的六个场景实体。</summary>
    internal sealed class P4场景
    {
        internal SimActor Shiva { get; }
        internal SimActor Oracle { get; }
        internal SimActor Wyrm { get; }
        internal SimActor Crystal { get; }
        internal SimActor Ryne { get; }
        internal SimActor Gaia { get; }

        internal P4场景(SimActor shiva, SimActor oracle, SimActor wyrm, SimActor crystal, SimActor ryne, SimActor gaia)
        {
            Shiva = shiva;
            Oracle = oracle;
            Wyrm = wyrm;
            Crystal = crystal;
            Ryne = ryne;
            Gaia = gaia;
        }

        internal IReadOnlyList<SimActor> Actors => new[] { Shiva, Oracle, Wyrm, Crystal, Ryne, Gaia };
    }
}
