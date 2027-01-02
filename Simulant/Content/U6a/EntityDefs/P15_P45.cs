using Simulant.Core.Entity;
using Simulant.Simulation.Runtime;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.EntityDefs
{
    internal static partial class Npcs
    {
        internal static readonly EntityDef 圣骑士泽菲兰_教皇厅 = new EntityDef(12592, 3633, 90)
        {
            MaxHp = 6920000,
            DisplayFlags = 0x60008,
            CharacterDataFlags = 5,
            Targetable = false
        };

        internal static readonly EntityDef 奥尔什方 = new EntityDef(13117, 1455, 90)
        {
            MaxHp = 103800,
            DisplayFlags = 0x60008,
            CharacterDataFlags = 5,
            Targetable = false
        };

        /// <summary>营救时重新生成本体，沿用教皇厅的最大生命值，不携带思念投影的常驻状态。</summary>
        internal static EntityDef 奥尔什方_营救 => 隐藏登场(奥尔什方);

        /// <summary>挡枪后持续施放冲击波的实体，回溯营救时还会读条贯穿。</summary>
        internal static readonly EntityDef 战女神之枪 = new EntityDef(11810, 11320, 90)
        {
            MaxHp = 548756,
            CharacterDataFlags = 5,
            Targetable = false
        };
    }

    internal static partial class ArenaObjects
    {
        internal static EventObjectSpawnSpec 空间牢狱(byte index)
            => new EventObjectSpawnSpec
            {
                Index = index,
                BaseId = 2012801,
                Pos = new Vector3(89, 100, 0),
                Heading = πf / 2
            };
    }
}
