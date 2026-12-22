using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Game.Object;
using System.Numerics;

namespace Simulant.Core.Entity
{
    public sealed class CharacterSpawnSpec
    {
        public uint BNpcBaseId;
        public uint BNpcNameId;
        public byte Level = 1;
        public Vector3 Pos;
        public float Heading;
    }

    public sealed class EventObjectSpawnSpec
    {
        /// <summary>EventObject 只有 40 个槽位，范围为 0-39。</summary>
        public byte Index;
        public byte TargetableFlags = 0x1 | 0x4;
        public bool Hidden;
        public uint BaseId;
        /// <summary> 自身的布局编号，用于副本后续事件按布局编号查找对象。</summary>
        /// <remarks>
        /// 副本机制相关 EObj 通常不需要此参数，少数例外如： <br/>
        /// - 无限城古堡部分实体 <br/>
        /// - 虚景跳跳乐收集物
        /// </remarks>
        public uint LayoutId;
        /// <summary>关联的事件处理器或副本控制器的完整 ID，如 0x8003ABCD。</summary>
        /// <remarks>
        /// 模拟逻辑中可忽略此值，默认使用当前的 DirectorId。<br/>
        /// 调试或无副本控制器时可使用 0，显式指定 0 可保留无事件归属的物件，如进本碰撞圈和退出点。
        /// </remarks>
        public uint? EventId;
        /// <summary>
        /// 绑定地图中已有的 SharedGroup 时填写其布局编号，对应地图中 EObj 的 BoundInstanceId。
        /// </summary>
        /// <remarks>
        /// 用于关联场景实例，如进本碰撞圈。副本机制相关 EObj 通常不需要此参数。
        /// </remarks>
        public uint GimmickId;
        public float Scale = 1f;
        public ushort FateId;
        /// <summary>生成时的事件状态，客户端按低三位判断是否激活，通常在 0 与 7 之间切换显隐。</summary>
        /// <remarks>
        /// 0、2、4、6 直接激活，7 停用。<br/>
        /// 1 要求玩家的非零事件编号匹配或玩家是所有者，3 仅检查所有者，5 仅检查事件编号。<br/>
        /// 如冰圈生成时为 0，消退时通过 <see cref="EntityBase.SetEventState"/> 改为 7，演出结束后再回收。
        /// </remarks>
        public byte EventState;
        public ushort SharedTimelineState;
        /// <summary>事件对象的附加参数，含义由物件类型决定。</summary>
        /// <remarks>
        /// 例如住宅园圃按字节读取园圃和植株编号。普通副本特效通常可省略。<br/>
        /// 生成时的共享组时间轴状态由 <see cref="SharedTimelineState"/> 指定。
        /// </remarks>
        public uint Arg;
        public Vector3 Pos;
        public float Heading;

        internal SpawnObjectPacket ToPacket(uint entityId, uint directorId)
        {
            return new SpawnObjectPacket
            {
                EntityId = entityId,
                ObjectIndex = Index,
                ObjectKind = (byte)ObjectKind.EventObj,
                TargetableStatus = TargetableFlags,
                Visibility = (byte)(Hidden ? 1 : 0),
                BaseId = BaseId,
                LayoutId = LayoutId,
                EventId = EventId ?? directorId,
                OwnerId = 0xE0000000,
                GimmickId = GimmickId,
                Radius = Scale,
                Rotation = PacketCodec.EncodeUShortHeading(Heading),
                FateId = FateId,
                EventState = EventState,
                Arg1 = SharedTimelineState,
                Arg2 = Arg,
                PositionX = Pos.X,
                PositionY = Pos.Z,
                PositionZ = Pos.Y
            };
        }
    }
}
