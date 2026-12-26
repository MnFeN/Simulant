using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game.FFCS.Client.Network;
using System;
using System.Numerics;

namespace Simulant.Core.Environment
{
    internal static class GameMarkers
    {
        /// <summary>通过客户端的 SetTargetSign 收包入口设置或清除目标标记。</summary>
        /// <param name="marker">目标标记的槽位。</param>
        /// <param name="entityId">标记目标的实体编号，传入 <see cref="MarkingController.NoTarget"/> 清除标记。</param>
        /// <param name="sourceEntityId">路由实体编号，缺省时 SetTargetSign 仍会更新标记。</param>
        internal static void Mark(MarkerType marker, uint entityId, uint sourceEntityId = MarkingController.NoTarget)
            => PacketDispatcher.HandleActorControl(sourceEntityId, ActorControlCategory.SetTargetSign,
                (uint)marker, 0, 0, 0, 0, 0, 0, 0, entityId, 0);

        internal static void ClearMarker(MarkerType marker, uint sourceEntityId = MarkingController.NoTarget)
            => Mark(marker, MarkingController.NoTarget, sourceEntityId);

        /// <summary>按 MarkerType 顺序一次读取全部目标标记。非实体对象的 ObjectId 不能作为实体编号使用。</summary>
        internal static uint[] ReadTargetMarkers()
            => Array.ConvertAll(MarkingController.Instance.Markers.Get(),
                target => target.Type == 0 ? target.ObjectId : MarkingController.NoTarget);

        public static void PlaceWaymarks(WaymarkLayout layout)
        {
            if (layout == null)
                throw new ArgumentNullException(nameof(layout));

            WriteWaymarks(layout);
        }

        public static void ClearWaymarks() => WriteWaymarks(null);

        private static void WriteWaymarks(WaymarkLayout layout)
        {
            MarkingController.Instance.UpdateFieldMarkers(markers =>
            {
                for (var slot = 0; slot < markers.Length; slot++)
                {
                    var position = layout?.Position(slot);
                    var p = position.GetValueOrDefault();
                    ref var marker = ref markers[slot];
                    marker.Position = new Vector3(p.X, p.Z, p.Y);
                    marker.X = (int)(p.X * 1000);
                    marker.Y = (int)(p.Z * 1000);
                    marker.Z = (int)(p.Y * 1000);
                    marker.Active = position.HasValue ? (byte)1 : (byte)0;
                }
            });
        }
    }
}
