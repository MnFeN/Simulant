using Simulant.Core.Entity;
using Simulant.Simulation.Runtime;
using System.Numerics;

namespace Simulant.Content.U7b.EntityDefs
{
    internal static partial class Npcs
    {
        internal static readonly EntityDef 凯夫卡_众神之像 = new EntityDef(19504, 凯夫卡名称, 100)
        {
            ModelCharaId = 4966,
            MaxHp = 56331828
        };
    }

    internal static class StatueObjects
    {
        // 高度区分同一座神像的不同连线和攻击。索引沿用场地物件槽位。
        internal static readonly EventObjectSpawnSpec[] Parts =
        {
            Part(0, 2015156, 100, 100, 0),
            Part(6, 2015163, 100, 65, 0),
            Part(2, 2015163, 100, 56, 18.5f),
            Part(15, 2015164, 92, 27, 15),
            Part(5, 2015165, 116, 43, 6.5f),
            Part(16, 2015164, 102.5f, 27, 22.5f),
            Part(4, 2015165, 126, 41.5f, 7),
            Part(7, 2015167, 95, 25, 12.5f),
            Part(10, 2015166, 105.25f, 34, 13.5f),
            Part(11, 2015167, 95, 25, 27),
            Part(8, 2015166, 107, 43, 8.5f)
        };

        private static EventObjectSpawnSpec Part(byte index, uint id, float x, float y, float z)
            => new EventObjectSpawnSpec
            {
                Index = index,
                BaseId = id,
                Pos = new Vector3(x, y, z),
                SharedTimelineState = 4
            };
    }
}
