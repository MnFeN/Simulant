using Lumina.Excel.Sheets;
using Simulant.Core.Zone;
using Simulant.Game;
using Simulant.Game.Data;
using System;

namespace Simulant.Core.Firewall
{
    internal sealed partial class FirewallService
    {
        // 将 E8 ? ? ? ? 检查外观有效性的调用覆写为直接存入结果 true (1)，使原函数后续直接沿成功分支返回。
        private static readonly byte[] AcceptPlayerCustomize = { 0xB8, 0x01, 0x00, 0x00, 0x00 }; // mov eax, 1
        private Patch _playerCustomizePatch;

        private void EnablePlayerCustomizePatch()
        {
            if (_playerCustomizePatch != null)
                return;

            var npc = GameDataService.Instance.GetSheet<BNpcBase>().GetRow(ZoneService.SimulantAppearanceBaseId);
            var modelId = checked((int)npc.ModelChara.RowId);
            GameInterop.Connection.RunInFrame(() =>
            {
                _playerCustomizePatch = Patch.Overwrite(() => AddressStore.PlayerCustomizeValidationCallPtr, AcceptPlayerCustomize);
                if (!_playerCustomizePatch.TryEnable(out var error))
                {
                    _playerCustomizePatch = null;
                    _host.LogWarning("玩家外观校验补丁未能启用：" + error.Message);
                    return;
                }

                // 开启防火墙前创建的模型需要重绘一次，之后由原生重绘入口处理。
                var player = _host.EntityProvider.GetMyself();
                if (player != null && player.Native.ModelContainer.ModelCharaId == modelId)
                    player.Redraw();
            });
        }

        private void DisablePlayerCustomizePatch()
        {
            var connection = GameInterop.Connection;
            var patch = _playerCustomizePatch;
            if (patch == null)
                return;

            if (ReferenceEquals(connection?.Memory, patch.Memory) && patch.IsProcessAvailable && !patch.HasProcessExited)
                connection.RunInFrame(() => Patch.Disable(ref _playerCustomizePatch));
            else
                Patch.Disable(ref _playerCustomizePatch);
        }
    }
}
