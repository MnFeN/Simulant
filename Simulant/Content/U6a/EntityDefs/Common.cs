using Simulant.Game.FFCS.Client.Game.Network;

namespace Simulant.Content.U6a.EntityDefs
{
    internal static partial class Npcs
    {
        private static CommonSpawnData.StatusEffect[] 常驻状态(ushort id, ushort param = 0)
            => new[]
            {
                new CommonSpawnData.StatusEffect
                {
                    StatusId = id,
                    Param = param,
                    SourceObjectId = 0xE0000000
                }
            };
    }
}
