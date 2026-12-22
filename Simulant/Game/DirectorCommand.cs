namespace Simulant.Game
{
    /// <summary>副本控制器共用的 <see cref="ActorControlCategory.DirectorUpdate"/> 子命令，对应 a2。</summary>
    internal enum DirectorCommand : uint
    {
        /// <summary>开始副本。a3 为剩余秒数，回放跳转时扣除已经过的整秒数。</summary>
        Commence = 0x40000001,
        /// <summary>标记副本胜利。a3 为 1 时触发转场淡出。</summary>
        DutyVictory = 0x40000003,
        /// <summary>停止计时，按当前场景执行团灭淡出。</summary>
        FadeOut = 0x40000005,
        /// <summary>重新开始副本，a3 为剩余秒数。</summary>
        Recommence = 0x40000006,
        /// <summary>启用 a3 指定的投票类型，0 为除名，1 为放弃任务。</summary>
        EnableVote = 0x40000007,
        /// <summary>重置副本，将剩余时间设为 a3 秒并暂停计时。</summary>
        Reset = 0x4000000F,
        /// <summary>标记副本重开就绪。</summary>
        Ready = 0x40000011,
        /// <summary>清除副本战斗对白。</summary>
        ClearBattleTalk = 0x40000013,

        /// <summary>设置基础 BGM，a3 为曲目编号。</summary>
        SetBaseBgm = 0x80000001,
        /// <summary>启动副本计时。a3 为剩余秒数，回放跳转时扣除已经过的整秒数。</summary>
        StartTimer = 0x80000003,
        /// <summary>校正副本计时。a3 为剩余秒数，误差超过 2 秒才校正。</summary>
        SyncTimer = 0x80000004,
        /// <summary>覆盖副本 BGM，a3 为覆盖曲目编号。</summary>
        OverrideBgm = 0x80000005,
        /// <summary>
        /// 更新副本量表。a3 低 8 位为 ContentGauge 编号，a4 低 16 位按有符号数读取，
        /// 负值隐藏量表，非负值上限为 10000。部分量表用 a5 指定倒计时秒数。
        /// </summary>
        SetContentGauge = 0x8000000C,
        /// <summary>更新副本区域，a3 为 ContentAttributeRect 掩码。</summary>
        SetContentAttributeRectMask = 0x8000000D,
        /// <summary>a3 非零时打开封锁区域传送提示，为 0 时关闭。</summary>
        SetSealedAreaTeleportPrompt = 0x80000013,
        /// <summary>退出过场演出界面，恢复演出期间接管的镜头。</summary>
        ExitCutscene = 0x8000001B,
        /// <summary>显示副本字幕。a3 为 InstanceContentTextData 编号，显示时长为 a4 × 0.1 秒。</summary>
        ShowSubtitle = 0x80000023,
        /// <summary>覆盖环境时间。a3 为有符号秒数，负值取消覆盖。</summary>
        OverrideEnvironmentTime = 0x80000024,
        /// <summary>缓存受管布局状态。a3 为布局槽，a4 低 16 位为状态掩码。</summary>
        SetManagedLayoutState = 0x80000025,
        /// <summary>播放受管布局时间轴。a3 为布局槽，a4 低 8 位为时间轴序号，a5 非零允许重播。</summary>
        PlayManagedLayoutTimeline = 0x80000026,
        /// <summary>
        /// 显示副本对白。a3 为 ContentDirectorBattleTalk 子行号，a4 低 8 位为名称类型，a5 为名称行号。
        /// a6 为语音定位用的 EntityId。查不到该角色时（如 0xE0000000），客户端使用本机角色的位置。
        /// </summary>
        ShowDialogue = 0x80000027,
        /// <summary>转移焦点目标。a3 为旧焦点的 EntityId，a4 为新焦点的 EntityId。</summary>
        ReplaceFocusTarget = 0x8000002A
    }
}
