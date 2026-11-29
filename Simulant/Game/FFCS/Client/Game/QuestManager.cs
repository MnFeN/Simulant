using System;

namespace Simulant.Game.FFCS.Client.Game
{
    // 原生 Client::Game::QuestManager，无基类，大小 0x1092。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/QuestManager.cs
    internal struct QuestManager : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("E8 * * * * 41 88 84 2E")]
        internal static IntPtr IsQuestCompleteFuncPtr { get; set; }

        internal static bool IsQuestComplete(ushort questId) => IsQuestCompleteFuncPtr.Call<bool>(questId);
        internal static bool IsQuestComplete(uint questId) => IsQuestComplete((ushort)(questId & 0xFFFF));
    }
}
