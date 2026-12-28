using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Object;
using SimuMagic;
using System;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using NativeCharacter = Simulant.Game.FFCS.Client.Game.Character.Character;

namespace Simulant.Core.Entity
{
    /// <summary>
    /// 短时间缓存实体信息，用于解析日志时顺带输出名称、位置等字段。
    /// </summary>
    internal static class ParserLogEntity
    {
        internal static string Read(uint entityId)
        {
            var memory = GameInterop.Connection?.Memory;
            var manager = GameObjectManager.Instance();
            if (memory == null || manager.IsNull() || entityId == 0 || entityId == 0xE0000000)
                return null;

            var entity = Find(memory, manager.Objects, entityId);
            if (entity.IsNull())
                return null;

            // 从名字到朝向一次读完，按绑定的字段地址解码，并排除查找期间已被复用的对象。
            var start = entity.Name.Ptr;
            int Offset(IntPtr field) => (int)(field.ToInt64() - start.ToInt64());

            var length = Offset(entity.Rotation.Ptr) + sizeof(float);
            var data = memory.ReadBytes(start, length);
            if (data?.Length != length || BitConverter.ToUInt32(data, Offset(entity.EntityId.Ptr)) != entityId)
                return null;

            var kind = (ObjectKind)data[Offset(entity.ObjectKind.Ptr)];
            var nameId = IsCharacter(kind) ? memory.Read<uint>(entity.Ptr.As<NativeCharacter>().NameId.Ptr) : 0;
            var baseId = BitConverter.ToUInt32(data, Offset(entity.BaseId.Ptr));
            var position = MemoryMarshal.Read<Vector3>(data.AsSpan(Offset(entity.Position.Ptr)));
            var heading = BitConverter.ToSingle(data, Offset(entity.Rotation.Ptr));
            var end = Array.IndexOf(data, (byte)0, 0, entity.Name.Length);
            var name = Encoding.UTF8.GetString(data, 0, end < 0 ? entity.Name.Length : end)
                .Replace(':', '：').Replace('|', '｜').Replace('\r', ' ').Replace('\n', ' ');

            return FormattableString.Invariant(
                $"{name}|{nameId}|{baseId}|{position.X:F3}|{position.Z:F3}|{position.Y:F3}|{heading:F3}");
        }

        private static GameObject Find(ExternalProcessMemory memory, ObjectArrays objects, uint entityId)
        {
            var count = memory.Read<int>(objects.EntityIdSortedCount.Ptr);
            if (count <= 0 || count > GameObjectPtrs.Count)
                return default;

            // 在活动对象的有序指针表上二分，只跨进程读取沿途对象的 EntityId。
            var data = memory.ReadBytes(objects.EntityIdSorted.Ptr, count * IntPtr.Size);
            if (data?.Length != count * IntPtr.Size)
                return default;

            var pointers = MemoryMarshal.Cast<byte, IntPtr>(data.AsSpan());
            var low = 0;
            var high = count - 1;
            while (low <= high)
            {
                var mid = (low + high) / 2;
                var entity = pointers[mid].As<GameObject>();
                if (entity.IsNull())
                    return default;

                var id = memory.Read<uint>(entity.EntityId.Ptr);
                if (id == entityId)
                    return entity;

                if (id < entityId)
                    low = mid + 1;
                else
                    high = mid - 1;
            }

            return default;
        }

        private static bool IsCharacter(ObjectKind kind)
            => kind == ObjectKind.Pc || kind == ObjectKind.BattleNpc || kind == ObjectKind.EventNpc ||
                kind == ObjectKind.Mount || kind == ObjectKind.Companion || kind == ObjectKind.Retainer ||
                kind == ObjectKind.Ornament;
    }
}
