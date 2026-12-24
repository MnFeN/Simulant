using Lumina.Excel.Sheets;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Game.FFCS.Client.System.Framework;
using Simulant.Game.FFCS.Client.UI;
using System;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using TimelineContainer = Simulant.Game.FFCS.Client.Game.Character.TimelineContainer;
using WeaponModelId = Simulant.Game.FFCS.Client.Game.Character.WeaponModelId;
using WeaponSlot = Simulant.Game.FFCS.Client.Game.Character.DrawDataContainer.WeaponSlot;

namespace Simulant.Core.Zone
{
    internal sealed partial class ZoneService
    {
        private const ushort MainhandInventorySlot = 0;
        private const ushort OffhandInventorySlot = 1;

        private bool _playerJobChangePending;
        private InventoryItemPacket? _originalMainhand;
        private InventoryItemPacket? _originalOffhand;

        private static (Job Job, ulong Mainhand, ulong Offhand) CapturePlayerJob(Character player)
        {
            var drawData = player.Native.DrawData;
            return (player.Job, drawData.Weapon(WeaponSlot.MainHand).ModelId.Get().Value,
                drawData.Weapon(WeaponSlot.OffHand).ModelId.Get().Value);
        }

        private void RestorePlayerClass((Job Job, ulong Mainhand, ulong Offhand) original, int worldVersion)
        {
            GameInterop.Connection.RunInFrame(() =>
            {
                EnsureWorld(worldVersion);
                var player = _host.EntityProvider.GetMyself()
                    ?? throw new InvalidOperationException("无法获取玩家实体，不能恢复原职业。");
                RestorePlayerClass(player, original);
            });
        }

        private void RestorePlayerClass(Character player, (Job Job, ulong Mainhand, ulong Offhand) original)
        {
            ChangePlayerClassJob(player, original.Job);
            SetPlayerWeapons(player, original.Mainhand, original.Offhand);
            lock (_stateGate)
            {
                RestorePlayerWeaponItem(player.Id, ref _originalMainhand);
                RestorePlayerWeaponItem(player.Id, ref _originalOffhand);
            }
        }

        internal void ChangeSimPlayerClassJob(Character player, ClassJob classJob)
        {
            var job = (Job)classJob.RowId;
            (Job Job, ulong Mainhand, ulong Offhand) initJobState;
            lock (_stateGate)
                initJobState = (_initialState ?? throw new InvalidOperationException("尚未记录开启防火墙前的角色状态。")).JobState;

            var weapons = initJobState.Job == job ? default : JobEquipment.GetWeapons(classJob);
            GameInterop.Connection.RunInFrame(() =>
            {
                _host.FirewallService.DrainActionRequests(out _);
                if (initJobState.Job == job)
                {
                    RestorePlayerClass(player, initJobState);
                    return;
                }

                lock (_stateGate)
                {
                    _originalMainhand = _originalMainhand ?? JobEquipment.CaptureEquippedItem(MainhandInventorySlot);
                    _originalOffhand = _originalOffhand ?? JobEquipment.CaptureEquippedItem(OffhandInventorySlot);
                }

                ChangePlayerClassJob(player, job);
                SetPlayerWeapons(player, weapons.Mainhand, weapons.Offhand);
                SetPlayerWeaponItems(player.Id, weapons.MainhandItemId, weapons.OffhandItemId);
            });
        }

        private void ChangePlayerClassJob(Character player, Job job)
        {
            var cast = player.Native.CastInfo;
            if (cast.IsCasting)
                player.ActorControl(ActorControlCategory.CancelCast, a2: cast.ActionType.Get(), a3: cast.ActionId.Get(), a4: 1);

            int worldVersion;
            lock (_stateGate)
            {
                if (!_playerJobChangePending && player.Job == job)
                    return;

                worldVersion = _worldVersion;
                _playerJobChangePending = true;
            }

            // 角色实体与本机技能查询使用不同的职业状态，量谱和界面也各有原生更新入口。
            player.Native.CharacterData.SetClassJob((byte)job);
            var state = PlayerState.Instance();
            state.SetCurrentClassJob((byte)job);
            state.TrackedTraitUnlocksDirty.Set(true);
            state.TrackedActionUnlocksDirty.Set(true);
            JobGaugeManager.Instance().InitializeGauge(job);
            Framework.Instance.UIModule.Ptr.As<UIModuleInterface>()
                .HandlePacket(UIModulePacketType.ClassJobChange, (uint)job, IntPtr.Zero);

            lock (_stateGate)
            {
                EnsureWorld(worldVersion);
                _playerJobChangePending = false;
            }
        }

        private static void RestorePlayerWeaponItem(uint playerId, ref InventoryItemPacket? original)
        {
            if (original is InventoryItemPacket item)
            {
                PacketDispatcher.HandleInventoryItemUpdatePacket(playerId, item);
                original = null;
            }
        }

        private static void SetPlayerWeaponItems(uint playerId, uint mainhandItemId, uint offhandItemId)
        {
            void SetItem(ushort slot, uint itemId)
                => PacketDispatcher.HandleInventoryItemUpdatePacket(playerId, new InventoryItemPacket
                {
                    InventoryType = (ushort)InventoryType.EquippedItems,
                    Slot = slot,
                    Quantity = itemId == 0 ? 0u : 1u,
                    ItemId = itemId,
                    Condition = itemId == 0 ? (ushort)0 : (ushort)30000
                });

            SetItem(MainhandInventorySlot, mainhandItemId);
            SetItem(OffhandInventorySlot, offhandItemId);
        }

        private static void SetPlayerWeapons(Character player, ulong mainhand, ulong offhand)
        {
            var native = player.Native;
            var drawData = native.DrawData;

            void SetWeapon(WeaponSlot slot, ulong value)
            {
                // 沿 HandleGearsetDrawDataPacket 的主副手更新使用同一组加载参数。
                if (drawData.Weapon(slot).ModelId.Get().Value != value)
                    drawData.LoadWeapon(slot, new WeaponModelId { Value = value }, 0, 1, 0, 0, false);
            }

            SetWeapon(WeaponSlot.MainHand, mainhand);
            SetWeapon(WeaponSlot.OffHand, offhand);
            if (TimelineContainer.RefreshWeaponAnimationsFuncPtr != IntPtr.Zero)
                native.Timeline.RefreshWeaponAnimations();
        }
    }
}
