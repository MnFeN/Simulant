using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game.FFCS.Client.Network;
using System;
using System.Numerics;

namespace Simulant.Core.Environment
{
    internal static class GameMarkers
    {
        /// <summary>
        /// 设置目标标记。提供标记者时按实战的 ActorControl SetTargetSign 收包流程下发，其他插件可观察到标记事件；
        /// 该分支在原生中同样调用 SetLocalMarker（国服 2026.11.03 RVA 0xB3F1A3）。
        /// </summary>
        internal static void Mark(MarkerType marker, uint entityId, uint sourceEntityId = MarkingController.NoTarget)
        {
            if (sourceEntityId != MarkingController.NoTarget && sourceEntityId != 0 &&
                PacketDispatcher.HandleActorControlFuncPtr != IntPtr.Zero)
            {
                PacketDispatcher.HandleActorControl(sourceEntityId, ActorControlCategory.SetTargetSign,
                    (uint)marker, 0, 0, 0, 0, 0, 0, 0, entityId, 0);
                return;
            }

            MarkingController.Instance.SetLocalMarker(marker, entityId);
        }

        internal static void ClearMarker(MarkerType marker, uint sourceEntityId = MarkingController.NoTarget)
            => Mark(marker, MarkingController.NoTarget, sourceEntityId);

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
