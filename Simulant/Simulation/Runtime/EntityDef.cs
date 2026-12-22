using Lumina.Excel;
using Lumina.Excel.Sheets;
using Simulant.Core.Entity;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.Network;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Runtime
{
    /// <summary>副本中同一类战斗 NPC 共用的生成数据和形态。</summary>
    internal struct EntityDef
    {
        internal uint BNpcBaseId { get; }
        internal uint BNpcNameId { get; }
        internal byte Level { get; }
        internal ushort? ModelCharaId { get; set; }
        internal uint MaxHp { get; set; }
        internal byte ModelState { get; set; }
        internal byte ModelAttributeFlags { get; set; }
        internal uint DisplayFlags { get; set; }
        internal byte CharacterDataFlags { get; set; }
        internal bool Targetable { get; set; }
        internal bool? EnemyListVisibility { get; set; }
        internal ulong MainhandWeaponModel { get; set; }
        internal ulong OffhandWeaponModel { get; set; }
        internal IReadOnlyList<uint> Equipment { get; set; }
        internal IReadOnlyList<byte> Customize { get; set; }
        internal IReadOnlyList<CommonSpawnData.StatusEffect> InitialStatuses { get; set; }

        /// <summary>生成指定形态和中途变身共用 StanceChange 行号及其关联的状态。</summary>
        internal (uint StanceId, StatusDef Status) Form { get; set; }
        private RowRef<Transformation> Transformation => GameDataService.Instance.GetSheet<StanceChange>().GetRow(Form.StanceId).Transformation;
        internal ushort TransformationId => checked((ushort)Transformation.RowId);

        internal EntityDef(uint baseId, uint nameId, byte level) : this()
        {
            BNpcBaseId = baseId;
            BNpcNameId = nameId;
            Level = level;
            MaxHp = NetworkNpcSpawnSpec.DefaultMaxHp;
            DisplayFlags = NetworkNpcSpawnSpec.DefaultDisplayFlags;
            CharacterDataFlags = NetworkNpcSpawnSpec.DefaultCharacterDataFlags;
            Targetable = true;
        }

        internal NetworkNpcSpawnSpec At(Vector2 position, float heading = 0, uint? hp = null, bool? targetable = null)
            => At(new Vector3(position, 0), heading, hp, targetable);

        /// <summary>每次生成独立的请求，允许本轮覆盖位置、朝向、当前血量和可选中状态。</summary>
        internal NetworkNpcSpawnSpec At(Vector3 position, float heading = 0, uint? hp = null, bool? targetable = null)
            => new NetworkNpcSpawnSpec
            {
                BNpcBaseId = BNpcBaseId,
                BNpcNameId = BNpcNameId,
                Level = Level,
                Pos = position,
                Heading = heading,
                ModelCharaId = Form.StanceId == 0 ? ModelCharaId : checked((ushort)Transformation.Value.Model.RowId),
                MaxHp = MaxHp,
                Hp = hp,
                ModelState = ModelState,
                ModelAttributeFlags = ModelAttributeFlags,
                DisplayFlags = DisplayFlags,
                CharacterDataFlags = CharacterDataFlags,
                Targetable = targetable ?? Targetable,
                EnemyListVisibility = EnemyListVisibility,
                MainhandWeaponModel = MainhandWeaponModel,
                OffhandWeaponModel = OffhandWeaponModel,
                Equipment = Equipment?.ToArray(),
                Customize = Customize?.ToArray(),
                InitialStatuses = InitialStatuses?.ToArray()
            };
    }
}
