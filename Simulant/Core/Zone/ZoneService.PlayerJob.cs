using Lumina.Excel.Sheets;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game.FFCS.Client.System.Framework;
using Simulant.Game.FFCS.Client.UI;
using System;
using System.Linq;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Core.Zone
{
    internal sealed partial class ZoneService
    {
        // 退出时从特职的 ClassJobParent 查回基础职业。
        private bool _isBaseClassPromoted;

        private void PromotePlayerClass(Character player, int worldVersion)
        {
            lock (_stateGate)
            {
                EnsureWorld(worldVersion);
                if (_isBaseClassPromoted)
                    return;
            }

            var jobs = GameDataService.Instance.GetSheet<ClassJob>();
            var current = jobs.GetRow((uint)player.Job);
            if (current.JobIndex != 0)
                return;

            // 秘术师有两个特职，选和基础职业同为远程魔法输出的召唤师。
            var job = jobs.FirstOrDefault(row => row.JobIndex != 0 && row.ClassJobParent.RowId == current.RowId
                && row.Role == current.Role);
            if (job.RowId == 0 || QuestManager.IsQuestComplete(job.UnlockQuest.RowId))
                return;

            lock (_stateGate)
            {
                EnsureWorld(worldVersion);
                _isBaseClassPromoted = true;
            }

            ChangePlayerClassJob(player, (Job)job.RowId);
        }

        private void RestorePlayerClass(int worldVersion)
        {
            lock (_stateGate)
            {
                EnsureWorld(worldVersion);
                if (!_isBaseClassPromoted)
                    return;
            }

            GameInterop.Connection.RunInFrame(() =>
            {
                EnsureWorld(worldVersion);
                var player = _host.EntityProvider.GetMyself()
                    ?? throw new InvalidOperationException("无法获取玩家实体，不能恢复基础职业。");
                var job = GameDataService.Instance.GetSheet<ClassJob>().GetRow((uint)player.Job);
                ChangePlayerClassJob(player, (Job)job.ClassJobParent.RowId);
            });

            lock (_stateGate)
            {
                EnsureWorld(worldVersion);
                _isBaseClassPromoted = false;
            }
        }

        private static void ChangePlayerClassJob(Character player, Job job)
        {
            // 角色实体与本机技能查询使用不同的职业状态，量谱和界面也各有原生更新入口。
            player.Native.CharacterData.SetClassJob((byte)job);
            var state = PlayerState.Instance();
            state.SetCurrentClassJob((byte)job);
            state.TrackedTraitUnlocksDirty.Set(true);
            state.TrackedActionUnlocksDirty.Set(true);
            JobGaugeManager.Instance().InitializeGauge(job);
            Framework.Instance.UIModule.Ptr.As<UIModuleInterface>()
                .HandlePacket(UIModulePacketType.ClassJobChange, (uint)job, IntPtr.Zero);
        }
    }
}
