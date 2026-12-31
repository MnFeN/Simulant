namespace Simulant.Game
{
    /// <summary>ActorControl 系列的控制子类别，供原生分发函数使用。</summary>
    /// <remarks>
    /// 依据国服和国际服 7.58、国服 7.59 的客户端处理逻辑。历史名称和旧版发送示例不代表现行行为。<br />
    /// ActorControl 携带 a1–a4，ActorControlSelf 扩展至 a8。部分类别可通过两种包发送，如 0x00C8 和 0x0207。<br />
    /// “待确认”表示用途或参数尚不明确，不能据此认定该参数未使用或该类别已废弃。<br />
    /// a5–a8 及独立 targetId 必须通过完整的 HandleActorControl 入口传入；四参实体入口不能代替。<br />
    /// 坐标采用客户端 X、Y、Z（Y 为高度）；压缩坐标解码为值 × 2000 / 65535 − 1000 米，
    /// 压缩朝向解码为值 × 2π / 65535 − π 弧度。<br />
    /// 类别的本机／远端限制及前置状态仍需满足；参数说明不表示该调用会同步服务端状态。
    /// </remarks>
    public enum ActorControlCategory : ushort
    {
        /// <summary>
        /// 收刀／拔刀。<br />
        /// a1：是否拔刀。<br />
        /// a2：是否即时切换武器。<br />
        /// a3：本机是否采用 a2，未采用时按常规方式切换。<br />
        /// 远端角色直接采用 a2。即时切换会中断正在执行或循环的情感动作。
        /// </summary>
        ToggleWeapon = 0x0000,

        /// <summary>
        /// 设置本机的自动攻击状态。<br />
        /// a1：是否开启自动攻击。
        /// </summary>
        AutoAttack = 0x0001,

        /// <summary>
        /// 切换角色行为模式。<br />
        /// a1：角色模式（CharacterModes），2 为死亡模式。<br />
        /// a2：模式参数（ModeParam）。<br />
        /// 进入死亡模式不会自动播放死亡演出或同步 HP。
        /// </summary>
        SetCharacterMode = 0x0002,

        /// <summary>
        /// 控制事件道具的施法准备和使用动作。<br />
        /// a1：是否开始施法准备。使用动作只对远端角色播放。<br />
        /// a2：EventItem 行号，对应 ActionType 4。<br />
        /// targetId：使用目标。
        /// </summary>
        CastStart = 0x0003,

        /// <summary>
        /// 更新角色战斗状态及相关仇恨和界面。<br />
        /// a1：是否进入战斗。脱战时还会清理角色的战斗数据。
        /// </summary>
        ToggleAggro = 0x0004,

        /// <summary>播放职业切换特效（VFX 117），不改变当前职业。</summary>
        PlayClassJobChangeEffect = 0x0005,

        /// <summary>
        /// 显示死亡／击败消息，不执行完整死亡演出。<br />
        /// a1：优先查找的击败相关角色 EntityId，0xE0000000 表示无效。<br />
        /// a2：未找到 a1 指定角色时使用的备用 EntityId。
        /// </summary>
        Death = 0x0006,

        /// <summary>
        /// 获得职业经验消息。<br />
        /// a1：职业编号。<br />
        /// a2：获得经验。<br />
        /// a3：日志显示的经验加成百分数。<br />
        /// a2 为 0 时不使用 a3。
        /// </summary>
        GainExpMsg = 0x0007,

        /// <summary>
        /// 解锁职业。若为当前职业，等级设为 1。<br />
        /// a1：ClassJob 行号。
        /// </summary>
        UnlockClassJob = 0x0008,

        /// <summary>
        /// 更新职业等级。<br />
        /// a1：ClassJob 行号。<br />
        /// a2：新等级。若为当前职业，同时更新角色等级。
        /// </summary>
        ClassJobUpdate = 0x0009,

        /// <summary>
        /// 逐级播放升级提示。<br />
        /// a1：职业编号。<br />
        /// a2：新等级。<br />
        /// a3：旧等级。<br />
        /// a4：本机当前职业的等级，0 表示不更新。
        /// </summary>
        LevelUpEffect = 0x000A,

        /// <summary>
        /// 呼叫增援提示。<br />
        /// a1：呼叫者的 EntityId。<br />
        /// a2：加入的敌人数。
        /// </summary>
        CallForHelp = 0x000B,

        /// <summary>
        /// 经验连锁计数与倒计时。<br />
        /// a1：经验连锁数。<br />
        /// a2：剩余时间，单位 0.01 秒。<br />
        /// 连锁数 0 不显示获得连锁消息。
        /// </summary>
        ExpChainMsg = 0x000C,

        /// <summary>
        /// 更新当前 HP、MP、GP 或 CP，不改变最大值。HP、MP 同时更新小队显示。<br />
        /// a1：属性编号。1、105 为 HP，3、12、51 为 MP，7 为 GP，8 为 CP。<br />
        /// a2：新的绝对值。
        /// </summary>
        HpSetStat = 0x000D,

        /// <summary>
        /// 启动死亡演出。<br />
        /// a1：ActionTimeline 编号。0 自动选择，0xFFFF 直接执行特殊收尾，4057 播放飞行坐骑死亡动作后执行特殊收尾。<br />
        /// a2：自动选择死亡动作时的起始帧（30 帧/秒），非正值从头播放。
        /// </summary>
        DeathAnimation = 0x000E,

        /// <summary>
        /// 取消施法并清理施法时间轴，包括主动取消、施法者死亡等情况。插言等技能打断见 0x05F2。<br />
        /// a1：失败提示的 LogMessage 行号，0 不显示，提示还受动作数据限制。<br />
        /// a2：动作类型 ActionType。<br />
        /// a3：该类型下的动作编号。<br />
        /// a4：ACT 的 0x17 日志中，0 对应 Cancelled，1 对应 Interrupted。<br />
        /// 客户端仅在 a4 为 1 时追加播放 VFX 169，ModelChara 480 除外。
        /// </summary>
        CancelCast = 0x000F,

        /// <summary>
        /// 设置冷却组计时及活动状态。<br />
        /// a1：冷却组索引。<br />
        /// a2：已过时间，单位 0.01 秒。<br />
        /// a3：总时长，单位 0.01 秒。
        /// </summary>
        RecastDetails = 0x0010,

        /// <summary>
        /// 更新冷却组总时长，不重设已过时间。<br />
        /// a1：冷却组索引。<br />
        /// a2：ActionId。仅当组内没有动作或动作相同时更新。<br />
        /// a3：总时长，单位 0.01 秒。
        /// </summary>
        Cooldown = 0x0011,

        /// <summary>
        /// 清除本机条件技能的触发计时。<br />
        /// a1：ProcTimers 槽索引。<br />
        /// 0：保留槽。<br />
        /// 1：本机攻击被回避或未命中。<br />
        /// 2：本机格挡。<br />
        /// 3：本机招架。<br />
        /// 4：本机回避。
        /// </summary>
        ClearProcTimer = 0x0012,

        /// <summary>
        /// 显示获得状态的提示和特效，不添加实际状态。<br />
        /// a1：状态编号 StatusId。<br />
        /// a2：状态附加参数。
        /// </summary>
        GainEffect = 0x0014,

        /// <summary>
        /// 通知状态消失，可同时移除匹配的本地状态槽。<br />
        /// a1：状态编号 StatusId。<br />
        /// a2：状态附加参数。<br />
        /// a3：来源角色 EntityId，0xE0000000 不限来源。<br />
        /// a4：是否仅通知。需要移除时按状态编号和来源查找。
        /// </summary>
        LoseEffect = 0x0015,

        /// <summary>
        /// 更新已有状态的附加参数。<br />
        /// a1：状态槽索引。<br />
        /// a2：预期的 StatusId，仅在状态编号匹配时更新。<br />
        /// a3：新的状态附加参数。
        /// </summary>
        UpdateEffect = 0x0016,

        /// <summary>
        /// 处理持续伤害或治疗，伤害类型固定为 0。<br />
        /// a1：状态编号 StatusId。<br />
        /// a2：结算模式，3 为持续伤害，4 为持续治疗。<br />
        /// a3：伤害或治疗量。<br />
        /// a4：来源角色 EntityId。
        /// </summary>
        HotDot = 0x0017,

        /// <summary>
        /// 同步本机休息经验，并提示 HowTo 36。<br />
        /// a1：休息经验的当前绝对值。
        /// </summary>
        UpdateRestedExp = 0x0018,

        /// <summary>历史编号，用途和参数待确认。</summary>
        Unknown0019 = 0x0019,

        /// <summary>
        /// 设置副手武器状态。<br />
        /// a1：是否拔出副手武器。
        /// </summary>
        ToggleOffhandWeapon = 0x001A,

        /// <summary>
        /// 设置移动速度倍率。<br />
        /// a1：整数倍率，0 恢复常规计算。
        /// </summary>
        SetMovementSpeedMultiplier = 0x001B,

        /// <summary>
        /// 按 BNpcParts 配置切换 NPC 部件状态。角色尚未生成时可预设。<br />
        /// a1：部件索引 0–5。<br />
        /// a2：部件状态 0、1 或 2。<br />
        /// a3：破坏提示中另一角色的 EntityId。<br />
        /// a4：是否显示部件破坏提示（LogMessage 605）。
        /// </summary>
        SetNpcPartState = 0x001E,

        /// <summary>
        /// 一并更新模型状态、缩放、属性和两组动画。<br />
        /// a1：低 31 位为 ModelState 行号，bit31 表示是否先清除所有动作时间轴。<br />
        /// a2：ModelScale 行号。<br />
        /// a3：bits0–3 为属性值，bits4–7 为对应的写入掩码，见 0x0031。<br />
        /// a4：bits0–3 和 bits4–7 分别为第一组和第二组的动画索引。
        /// </summary>
        SetModelAppearance = 0x001F,

        /// <summary>
        /// 切换濒危状态，影响跪地姿态、任务敌人判定和任务物品使用。濒危与死亡状态独立。<br />
        /// a1：是否濒危。仅在进入濒危状态时通知关联事件。
        /// </summary>
        SetDying = 0x0020,

        /// <summary>
        /// 同步小队职能加成。<br />
        /// a1：职能掩码，bit0–4 依次为防护、近战、远程物理、远程魔法、治疗。
        /// </summary>
        SetPartyRoleBonus = 0x0021,

        /// <summary>
        /// 从接收角色向指定对象播放头顶标记特效。<br />
        /// a1：标记特效编号，0 不播放。<br />
        /// a2：另一对象的 ID，可指定自身。值为 0xE0000000 或找不到对象时不播放。
        /// </summary>
        TargetIcon = 0x0022,

        /// <summary>
        /// 创建或更新连线，可单独调整线宽。<br />
        /// a1：连线槽索引，角色有两个槽位。<br />
        /// a2：Channeling 行号，0 取消该槽连线。<br />
        /// a3：连线另一端的 EntityId，独立于 targetId。<br />
        /// a4：连线特效的粒子宽度，实际宽度为该值除以 100。
        /// </summary>
        Tether = 0x0023,

        /// <summary>
        /// 播放角色出入场演出。角色尚未生成时仅解除隐藏。<br />
        /// a1：是否从当前不透明度开始渐显。<br />
        /// a2：ActionTimeline 编号，0 不播放。
        /// </summary>
        PlayEntranceTimeline = 0x0024,

        /// <summary>
        /// 解除角色隐藏，从当前不透明度开始渐显。<br />
        /// a1：是否额外播放出现特效。角色尚未生成时不播放。
        /// </summary>
        SpawnEffect = 0x0025,

        /// <summary>
        /// 切换角色的隐身标志。<br />
        /// a1：是否隐身。
        /// </summary>
        ToggleInvisible = 0x0026,

        /// <summary>死亡角色在 1 秒内淡出，随后不可选中，实体仍保留。重复调用会重新计时。</summary>
        DeadFadeOut = 0x0027,

        /// <summary>客户端不处理此类别。</summary>
        Ignored0028 = 0x0028,

        /// <summary>
        /// 更新解锁或奖励标志。<br />
        /// a1：标志索引，范围为 0 至 0x2DF。<br />
        /// a2：是否设置该标志。
        /// </summary>
        ToggleActionUnlock = 0x0029,

        /// <summary>客户端不处理此类别。</summary>
        Ignored002A = 0x002A,

        /// <summary>
        /// 更新本机经验值显示。<br />
        /// a1：职业或经验类型。<br />
        /// a2：当前经验。<br />
        /// a3：休息经验。
        /// </summary>
        UpdateUiExp = 0x002B,

        /// <summary>
        /// 显示慈悲杀恢复体力的战斗日志，不直接修改 HP。<br />
        /// a1：动作编号，仅处理 36（慈悲杀）。<br />
        /// a2：显示的 HP 恢复量。
        /// </summary>
        MercyStrokeHealMessage = 0x002C,

        /// <summary>
        /// 显示坠落或受伤提示，不直接扣除 HP。<br />
        /// a1：显示的受伤数值。
        /// </summary>
        DmgTakenMsg = 0x002D,

        /// <summary>
        /// 取消排队动作。<br />
        /// a1：要取消的动作所属冷却组。
        /// </summary>
        CancelQueuedAction = 0x002E,

        /// <summary>
        /// 取消指定槽位的连线。<br />
        /// a1：连线槽索引。<br />
        /// a2：预期的 Channeling 行号。0 无条件取消，否则只取消编号匹配的连线。
        /// </summary>
        TetherCancel = 0x002F,

        /// <summary>
        /// 按 ModelScale 表调整模型大小。<br />
        /// a1：ModelScale 行号。0 恢复基础比例，其他行的倍率乘以基础比例。
        /// </summary>
        SetModelScale = 0x0030,

        /// <summary>
        /// 按掩码修改模型属性，未选中的属性保持原值。<br />
        /// a1：bits0–3 为四项属性的目标值，bits4–7 为对应的写入掩码。<br />
        /// 例如 0x30 清除前两项，0x32 清除第一项并启用第二项。
        /// </summary>
        SetModelAttributes = 0x0031,

        /// <summary>
        /// 切换角色硬目标及目标连线。<br />
        /// targetId：新目标。
        /// </summary>
        SetTarget = 0x0032,

        /// <summary>播放固定特效 118。</summary>
        PlayFixedVfx118 = 0x0034,

        /// <summary>播放固定特效 119。</summary>
        PlayFixedVfx119 = 0x0035,

        /// <summary>
        /// 设置角色或场景对象的可选中状态。<br />
        /// a1：是否可选中。
        /// </summary>
        Targetable = 0x0036,

        /// <summary>
        /// 设置装备上的部队队徽显示部位。<br />
        /// a1：FreeCompanyCrestBitfield，bit0 对应副手，bit1 对应头部，bit2 对应身体。
        /// </summary>
        SetEquipmentCrestFlags = 0x0037,

        /// <summary>
        /// 更新联盟成员的负面状态提示，不添加或移除具体状态。<br />
        /// a1：联盟成员的 EntityId。<br />
        /// a2：是否显示负面状态提示。
        /// </summary>
        SetAllianceDebuffIndicator = 0x0038,

        /// <summary>
        /// 设置投影出错的装备槽。<br />
        /// a1：错误掩码，第 n 位对应装备槽 n。出错的槽位使用原装备模型。
        /// </summary>
        SetGlamourErrorSlots = 0x0039,

        /// <summary>
        /// 设置软目标。<br />
        /// targetId：新目标。
        /// </summary>
        SetSoftTarget = 0x003A,

        /// <summary>
        /// 设置角色的覆盖动作时间轴。<br />
        /// a1：进入动作的 ActionTimeline 编号，0 跳过进入动作。<br />
        /// a2：后续或退出动作的 ActionTimeline 编号。<br />
        /// 仅指定 a2 时直接播放该动作，两项均为 0 时停止并清除覆盖动作。
        /// </summary>
        SetOverrideTimeline = 0x003B,

        /// <summary>重置角色及坐骑、饰品子对象的时间轴槽位 0 至 6，然后播放基础动作 ActionTimeline 3。</summary>
        ResetActionTimeline = 0x003C,

        /// <summary>
        /// 限制跳跃等移动操作。<br />
        /// a1：是否启用限制。关闭时同时清除常驻和限时限制。<br />
        /// a2：限制时间（秒），0 为常驻。两种限制可同时生效。
        /// </summary>
        SetMovementRestriction = 0x003D,

        /// <summary>
        /// 切换一组模型动画状态。<br />
        /// a1：组索引，0 为第一组，1 为第二组。<br />
        /// a2：组内动画索引。E12S 储存元素时，第二组索引 2 对应泰坦，3 对应希瓦。
        /// </summary>
        SetAnimationState = 0x003E,

        /// <summary>
        /// 切换模型状态并更新对应的动作时间轴。<br />
        /// a1：ModelState 行号。
        /// </summary>
        SetModelState = 0x003F,

        /// <summary>
        /// 播放优雷卡元素等级或新月岛知见等级提升的提示和特效。<br />
        /// a1：新等级。<br />
        /// a2：附加等级，当前提示未使用。
        /// </summary>
        SpecialContentLevelUp = 0x0041,

        /// <summary>
        /// 显示优雷卡元素等级或新月岛知见等级下降的提示。<br />
        /// a1：新等级。
        /// </summary>
        SpecialContentLevelDown = 0x0042,

        /// <summary>
        /// 播放新月岛辅助职业升级提示和特效。满级时另有提示。<br />
        /// a1：辅助职业（MKDSupportJob 行号）。<br />
        /// a2：新等级。
        /// </summary>
        SupportJobLevelUp = 0x0043,

        /// <summary>
        /// 在角色所在位置播放语音台词。<br />
        /// a1：VoiceLine 编号，范围为 8201000–8299000。
        /// </summary>
        PlayVoiceLine = 0x0046,

        /// <summary>
        /// 播放极限技准备演出，已进入执行阶段时不覆盖。仅本机或回放观察角色更新 HUD。<br />
        /// a1：极限技 ActionId，10001 按单格量表显示。<br />
        /// a2：是否播放准备特效（VFX 185）。
        /// </summary>
        LimitBreakStart = 0x0047,

        /// <summary>
        /// 播放极限技执行演出。仅本机或回放观察角色更新 HUD。<br />
        /// a1：极限技 ActionId，10001 按单格量表显示。<br />
        /// a2：是否播放职业对应的极限技特效。<br />
        /// a3：量表演出保留时间，单位 0.1 秒。
        /// </summary>
        LimitBreakPartyStart = 0x0048,

        /// <summary>
        /// 显示持续 3 秒的角色喊话气泡。<br />
        /// a1：Balloon 行号。
        /// </summary>
        BubbleText = 0x0049,

        /// <summary>
        /// 结束极限技准备或执行演出，恢复实际量表显示。<br />
        /// a1：极限技 ActionId，10001 按单格量表显示。
        /// </summary>
        EndLimitBreakHud = 0x004A,

        /// <summary>
        /// 显示伤害飘字和特效，同步角色和小队的当前 HP。<br />
        /// a1：显示的伤害量。<br />
        /// a2：当前 HP。<br />
        /// a3：低 16 位为 VFX 编号，高 16 位为 LogMessage 编号（0 使用默认消息 504）。
        /// </summary>
        DamageEffect = 0x0050,

        /// <summary>播放复活动作（ActionTimeline 77），不同步复活后的 HP。</summary>
        RaiseAnimation = 0x0051,

        /// <summary>
        /// 更新角色基础行为控制码。场景覆盖码优先，仅大于 30000 的控制码对应 Behavior 行号。<br />
        /// a1：基础控制码。<br />
        /// a2：bit0 表示是否抑制位置恢复。
        /// </summary>
        SetBehavior = 0x0052,

        /// <summary>清空交纳道具列表（HandIn）。</summary>
        ClearHandInItems = 0x0053,

        /// <summary>
        /// 同步解读后的藏宝图。<br />
        /// a1：解读所得 EventItem 行号，0 清除。<br />
        /// a2：TreasureSpot 位置子键。<br />
        /// a3：是否打开藏宝图并显示解读成功提示。
        /// </summary>
        SetTreasureMap = 0x0054,

        /// <summary>清除已解读的藏宝图并关闭藏宝图窗口。</summary>
        ClearTreasureMap = 0x0055,

        /// <summary>
        /// 同步副本周奖励领取状态。<br />
        /// a1：领取标记，bit n 对应奖励索引 n。
        /// </summary>
        SetWeeklyRewardFlags = 0x0056,

        /// <summary>
        /// 显示屏幕横幅并播放对应的提示音。<br />
        /// a1：ScreenImage 行号，0 不显示。
        /// </summary>
        ShowScreenImage = 0x0057,

        /// <summary>
        /// 同步角色、小队或联盟成员的当前 HP。<br />
        /// a1：角色 EntityId。<br />
        /// a2：当前 HP。
        /// </summary>
        SetCharacterHp = 0x0058,

        /// <summary>
        /// 设置 OwnerId。<br />
        /// a1：所有者 EntityId。
        /// </summary>
        SetOwnerId = 0x0059,

        /// <summary>
        /// 解除指定物品槽的操作锁。<br />
        /// a1：容器类型（InventoryType）。<br />
        /// a2：槽位索引。
        /// </summary>
        UnlockInventorySlot = 0x005A,

        /// <summary>刷新修理界面的库存选择。</summary>
        RefreshRepairInventory = 0x005B,

        /// <summary>
        /// 提示自行修理装备所缺的各类暗物质及数量。<br />
        /// a1：容器类型（InventoryType），9999 表示背包四页。
        /// </summary>
        ItemRepairMsg = 0x005C,

        /// <summary>
        /// 处理自动修理应答。<br />
        /// a1：是否允许继续。拒绝或已取消时中断并显示提示 11291。
        /// </summary>
        AutoRepairResponse = 0x005D,

        /// <summary>
        /// 将指定战利品改为仅限贪婪，显示提示 5184。<br />
        /// a1：宝箱 EntityId。<br />
        /// a2：战利品在宝箱内的索引。<br />
        /// a3：可选的分配操作（RollState）。
        /// </summary>
        SetLootGreedOnly = 0x005F,

        /// <summary>
        /// 将指定战利品的分配方式重置为「未设置」，显示提示 5185。<br />
        /// a1：宝箱 EntityId。<br />
        /// a2：战利品在宝箱内的索引。<br />
        /// a3：可选的分配操作（RollState）。
        /// </summary>
        ResetLootMode = 0x0060,

        /// <summary>
        /// 设置角色的敌对关系。<br />
        /// a1：关系状态，2、3、5 表示敌对，其他值表示非敌对。
        /// </summary>
        SetHostility = 0x0061,

        /// <summary>
        /// 设置 NPC 名称。<br />
        /// a1：BNpcName 行号。
        /// </summary>
        SetName = 0x0062,

        /// <summary>
        /// 显示青魔法习得提示，不解锁技能。<br />
        /// a1：技能编号。<br />
        /// a2：是否播放额外演出。
        /// </summary>
        BluActionLearn = 0x0063,

        /// <summary>
        /// 初始化或刷新内容控制器。<br />
        /// a1：Director 事件编号。回放仅记录高 16 位为 0x8003、0x8004 或 0x800C 的编号。
        /// </summary>
        DirectorInit = 0x0064,

        /// <summary>
        /// 清理指定内容控制器及其等待队列，解除角色的事件关联。<br />
        /// a1：EventId。
        /// </summary>
        DirectorClear = 0x0065,

        /// <summary>
        /// 播放理符开始演出。<br />
        /// a1、a2：两组演出各自的 LeveVfx 行号。
        /// </summary>
        LeveStartAnim = 0x0066,

        /// <summary>
        /// 显示理符开始失败的原因。<br />
        /// a1：Leve 行号。<br />
        /// a2：失败原因。<br />
        /// 1: 开始地点错误<br />
        /// 2: 已有理符任务<br />
        /// 3: 队员不在任务地点<br />
        /// 4: 队员正在其他任务<br />
        /// 6: 显示当前优先级最高的限制提示<br />
        /// 7: 无法继续提高难度<br />
        /// 8: 采集任务不能组队开始<br />
        /// 9: 未装备对应主工具<br />
        /// 10: 未装备对应副工具<br />
        /// 11: 军队理符不能组队<br />
        /// 12: 队员正在制作<br />
        /// 14: 队员正在使用坐骑运输<br />
        /// 15: 队员在过场动画。<br />
        /// 原因 1–4 用于相应任务名提示；原因 1 还提示任务地点。
        /// </summary>
        LeveStartError = 0x0067,

        /// <summary>
        /// 更新战斗、采集或军团理符的任务等级显示。<br />
        /// a1：显示等级。
        /// </summary>
        SetLeveLevel = 0x0068,

        /// <summary>
        /// 设置角色关联事件。<br />
        /// a1：完整 EventId。
        /// </summary>
        SetEventId = 0x0069,

        /// <summary>
        /// 设置游戏对象的事件状态。共享组时间轴状态见 0x0199。<br />
        /// a1：事件状态（EventState）。
        /// </summary>
        DirectorEObjMod = 0x006A,

        /// <summary>
        /// 向当前理符任务添加地图标记。<br />
        /// a1：Level 行号，提供位置、半径、地图及区域。
        /// </summary>
        AddLeveMapMarker = 0x006B,

        /// <summary>
        /// 移除当前理符任务中首个匹配的地图标记。<br />
        /// a1：Level 行号。
        /// </summary>
        RemoveLeveMapMarker = 0x006C,

        /// <summary>
        /// 派发 Director 或事件处理器更新。<br />
        /// a1：EventHandlerId，高 16 位为处理器类型，低 16 位选择实例。<br />
        /// a2：子命令，副本公共命令见 <see cref="DirectorCommand"/>，专用命令由 a1 指定的控制器解释。<br />
        /// a3–a8：由处理器和子命令决定。
        /// </summary>
        DirectorUpdate = 0x006D,

        /// <summary>
        /// 显示控制器事件提示，可按设置附带 HowTo 44。<br />
        /// a1：Director 事件编号，高 16 位须为 0x8001、0x8002 或 0x8007。
        /// </summary>
        ShowDirectorTutorial = 0x006E,

        /// <summary>
        /// 显示任务进入或事件操作失败提示。<br />
        /// a1：LogMessage 行号，支持 955、1526、1528、1529、1541–1544、1597、1620、3718–3722、3725、7734、7751、7784、9404。<br />
        /// a2：通常为 InstanceContentTextData 行号，1541 使用 Leve 行号。<br />
        /// a3：通常为 InstanceContent 行号，0 表示通用任务战场。1541 使用 InstanceContentTextData 行号。<br />
        /// a4：1526 为最低等级，1528、1541 为 InstanceContent 行号。<br />
        /// a5：1526 所需人数。
        /// </summary>
        ShowContentError = 0x006F,

        /// <summary>
        /// 按控制器类型显示对应的提示。<br />
        /// a1：Director 事件编号，高 16 位为 DirectorType 行号。
        /// </summary>
        ShowDirectorMessage = 0x0070,

        /// <summary>旧称危命任务状态更新，当前用途和参数待确认。危命任务状态更新见 0x0931。</summary>
        LegacyFateState = 0x0074,

        /// <summary>旧称获得物品提示，是否仅用于危命任务及参数含义待确认。</summary>
        ItemObtainMsg = 0x0075,

        /// <summary>旧称危命任务请求失败提示，请求类型及参数待确认。</summary>
        FateReqFailMsg = 0x0076,

        /// <summary>
        /// 向指定角色显示屏幕提示。<br />
        /// a1：ScreenImage 行号。<br />
        /// a2：接收对象 ID，0xE0000000 表示不限。特殊视角下按合影或闲景摄像模式的目标匹配。
        /// </summary>
        DutyQuestScreenMsg = 0x007B,

        /// <summary>
        /// 选择副本道具、更新目标栏数量或显示获得提示。<br />
        /// a1：0 选定道具，1 更新数量（最多四种），2 仅显示获得提示。<br />
        /// a2：EventItem 行号。<br />
        /// a3：命令 1 为当前数量，命令 2 为本次获得数量。
        /// </summary>
        UpdateDirectorEventItem = 0x007C,

        /// <summary>
        /// 旧称危命任务位置，当前用途、坐标编码和单位待确认。以下为旧解析器标注。<br />
        /// a2：NPC ID，编号类型待确认。<br />
        /// a3：半径。<br />
        /// a4：X 坐标。<br />
        /// a5、a6：Y、Z 坐标（仅 ActorControlSelf）。
        /// </summary>
        FatePosition = 0x007D,

        /// <summary>
        /// 更新单项军队筹备任务交付标记。<br />
        /// a1：任务索引 0–31，按每字节从高到低排列。0–10 依次对应刻木匠至捕鱼人。<br />
        /// a2：当日是否已交付。
        /// </summary>
        SetProvisionDelivered = 0x0080,

        /// <summary>
        /// 同步军队筹备任务及当日交付状态。<br />
        /// a1：生成筹备条目和额外奖励的随机种子。<br />
        /// a2：bit7 至 bit0 依次标记刻木至烹调各职业是否已交付。<br />
        /// a3：bit7、bit6、bit5 依次对应采矿、园艺、捕鱼。<br />
        /// a4、a5：各保存一个附加位图字节，当前职业列表未使用。
        /// </summary>
        SetProvisionSeed = 0x0081,

        /// <summary>
        /// 设置副本通关标志。<br />
        /// a1：InstanceContent 行号。除 0x0083 的编号范围外，还支持 15001–15027 和 35001–35032。<br />
        /// a2：是否已通关。
        /// </summary>
        SetContentClearFlag = 0x0082,

        /// <summary>
        /// 设置副本开放标志。<br />
        /// a1：InstanceContent 行号。国服 7.59 支持 1–104、10001–10014、20001–20109、30001–30163、40001–40024 和 41001–41007。<br />
        /// a2：是否已开放。
        /// </summary>
        SetContentOpenFlag = 0x0083,

        /// <summary>
        /// 旧版物品或水晶获得提示，当前用途待确认。<br />
        /// a1：Item 行号，水晶使用 CrystalType + 1。<br />
        /// a2：获得的总数量。
        /// </summary>
        ItemObtainIcon = 0x0084,

        /// <summary>旧称危命任务物品失败提示，失败条件和参数待确认。</summary>
        FateItemFailMsg = 0x0085,

        /// <summary>旧称物品失败提示，当前用途和参数待确认。</summary>
        FateFailMsg = 0x0086,

        /// <summary>
        /// 显示技能习得提示。<br />
        /// a1：习得的 ActionId。
        /// </summary>
        ActionLearnMsg1 = 0x0087,

        /// <summary>
        /// 同步军队筹备任务采用的职业等级。<br />
        /// 各职业占一个字节，按高位到低位排列。<br />
        /// a1：刻木、锻铁、铸甲、雕金。<br />
        /// a2：制革、裁衣、炼金、烹调。<br />
        /// a3：高三个字节依次为采矿、园艺、捕鱼。
        /// </summary>
        SetProvisionJobLevels = 0x0089,

        /// <summary>
        /// 取消事件结束时的位置和朝向恢复。<br />
        /// a1：当前事件的 EventId。
        /// </summary>
        FreeEventPos = 0x008A,

        /// <summary>旧称危命任务同步，当前用途和参数待确认。同步目标更新见 0x093A。</summary>
        FateSync = 0x008B,

        /// <summary>
        /// 播放双层屏幕过渡（FadeBack、FadeMiddle），持续 30 帧。<br />
        /// a3：是否播放。
        /// </summary>
        FadeScreenResponse = 0x008C,

        /// <summary>
        /// 更新重复任务标记。<br />
        /// a1：QuestRepeatFlag 行号（0–15）。<br />
        /// a2：是否置位。<br />
        /// a3：是否刷新关联的任务或事件。
        /// </summary>
        SetRepeatableQuestFlag = 0x008D,

        /// <summary>
        /// 切换本机的增强移动同步模式。<br />
        /// a1：是否开启。开启时额外同步预测位置和朝向，并调整碰撞处理。
        /// </summary>
        SetEnhancedMovementSync = 0x008E,

        /// <summary>
        /// 控制动作请求的提交方式。部分忍术动作始终强制提交。<br />
        /// a1：是否强制提交动作请求。
        /// </summary>
        SetActionRequestSubmission = 0x008F,

        /// <summary>
        /// 同步每日任务随机种子。<br />
        /// a1：随机种子。<br />
        /// a2：是否刷新相关事件。
        /// </summary>
        DailyQuestSeed = 0x0090,

        /// <summary>
        /// 更新友好部族日常任务受理日，用于检查前一天的未完成任务。<br />
        /// a1：受理日的周期序号，北京时间 23 点跨日。<br />
        /// a2：是否启用任务事件刷新选项 0x400。
        /// </summary>
        SetDailyQuestCycle = 0x0091,

        /// <summary>
        /// 更新每日随机任务的完成状态。<br />
        /// a1：任务索引。<br />
        /// a2：完成状态。
        /// </summary>
        SetDailyRouletteCompletion = 0x0092,

        /// <summary>
        /// 记录传送入区资格检查所需的事件编号。普通传送还需匹配 PopRange。<br />
        /// a1：EventHandlerId。
        /// </summary>
        SetWarpEventId = 0x0093,

        /// <summary>
        /// 在两个对象之间播放特效。<br />
        /// a1、a2：来源和目标的对象编号低 32 位。<br />
        /// a3：bits0–7 为来源类型，bits8–15 为目标类型。类型 3 对应的对象编号还需置位 bit32。<br />
        /// a4：VFX 行号。
        /// </summary>
        PlayObjectVfx = 0x0094,

        /// <summary>
        /// 按行会令及基础职业更新首次完成奖励标记。<br />
        /// a1：行会令索引 1–14，对应 InstanceContent 10001–10014。<br />
        /// a2：职业（ClassJob 行号），按基础职业统计。<br />
        /// a3：是否已完成。
        /// </summary>
        SetGuildhestFirstReward = 0x0095,

        /// <summary>刷新已打开的雇员状态窗口。</summary>
        RefreshRetainerStatus = 0x0096,

        /// <summary>清除投影窗口的当前选择并刷新物品列表。</summary>
        RefreshGlamourUi = 0x0097,

        /// <summary>
        /// 设置雇员物品取放权限。<br />
        /// a1：是否允许取放雇员物品，也影响投影时能否选择雇员装备和持有的物品。跨服副本内此权限无效。
        /// </summary>
        SetRetainerItemAccess = 0x0098,

        /// <summary>清除染色窗口的当前选择并刷新界面。</summary>
        RefreshDyeUi = 0x0099,

        /// <summary>旧称危命任务进度，当前用途和参数待确认。进度更新见 0x093C。</summary>
        LegacyFateProgress = 0x009B,

        /// <summary>
        /// 更新探索笔记完成状态。<br />
        /// a1：Adventure 短编号，加上 0x210000 得到完整行号。<br />
        /// a2：完成时是否显示章节完成横幅。<br />
        /// a3：1 标记完成并显示提示 1274，0 清除完成标记，其他值忽略。
        /// </summary>
        SetSightseeingCompleted = 0x009C,

        /// <summary>
        /// 更新探索笔记解锁阶段。<br />
        /// a1：负数按任务进度重新计算，0–2 为新生篇阶段，3 起为扩展阶段。
        /// </summary>
        SetSightseeingProgress = 0x009D,

        /// <summary>
        /// 更新邮差莫古力等级。<br />
        /// a1：新等级（DeliveryLevel）。
        /// </summary>
        SetDeliveryMoogleLevel = 0x009E,

        /// <summary>
        /// 将状态关联到指定事件，供事件检查角色状态时使用。<br />
        /// a1：StatusId。<br />
        /// a2：EventHandlerId。
        /// </summary>
        SetEventStatusReference = 0x009F,

        /// <summary>
        /// 切换区域背景音乐。<br />
        /// a1：0 恢复默认音乐并重置战斗音乐计时。<br />
        /// 1–1000、20000–49999：BGM 编号。<br />
        /// 1001–19999：BGMSituation 编号，第 4、5 首为空时分别沿用第 1、2 首。<br />
        /// 50000–65535：BGMSwitch 编号，按条件选择曲目或 BGMSituation。
        /// </summary>
        SetBGM = 0x00A1,

        /// <summary>
        /// 设置永结同心任务资格和默认方案标记。<br />
        /// a1：标记索引。0 禁止接取「天长地久」，1 在未接取时默认使用标准方案。接取后以任务中的方案为准。<br />
        /// a2：是否启用该标记。两个标记的启用条件待确认。
        /// </summary>
        SetWeddingQuestFlags = 0x00A2,

        /// <summary>
        /// 更新能工巧匠专精状态。<br />
        /// a1：专精标记（MeisterFlag）。
        /// </summary>
        SetCraftingSpecialists = 0x00A3,

        /// <summary>
        /// 更新风脉共鸣、区域完成状态和飞行许可。<br />
        /// a1：AetherCurrent 事件编号，低 16 位为风脉索引。<br />
        /// a2：是否同时完成该区域的全部风脉。<br />
        /// a3：bits24–31 为 AetherCurrentCompFlgSet 行号（从 1 开始），bits8–23 为 ScreenImage 行号。<br />
        /// a4：是否允许飞行，仅在完成区域风脉或撤销共鸣时生效。<br />
        /// a5：区域完成时是否显示教程。<br />
        /// a6：0 共鸣，1 撤销共鸣并清除区域完成标志。
        /// </summary>
        UpdateAetherCurrentState = 0x00A4,

        /// <summary>
        /// 设置当前区域的飞行许可。<br />
        /// a1：是否允许飞行。
        /// </summary>
        SetFlightPermission = 0x00A5,

        /// <summary>
        /// 设置单个对象的可见性频道。<br />
        /// a1：频道编号，0 不限频道，其他值须匹配任一允许频道。
        /// </summary>
        SetObjectVisibility = 0x00A8,

        /// <summary>
        /// 设置全局允许的可见性频道。<br />
        /// a1：第一允许频道编号，第二允许频道由事件指定。对象频道为 0 或匹配任一允许频道时通过过滤。
        /// </summary>
        SetVisibilityChannel = 0x00A9,

        /// <summary>开始事件画面过渡，清空可用动作列表，限制交互和跳跃并隐藏相关界面。</summary>
        ScreenFadeOut = 0x00AA,

        /// <summary>
        /// 按职业和等级生成可用技能列表。<br />
        /// a1：bits16–23 为主职业，bits8–15 为基础职业，bits0–7 为附加职业。<br />
        /// a2：主职业等级。<br />
        /// a4：附加职业等级。
        /// </summary>
        SetAvailableActions = 0x00AB,

        /// <summary>客户端不处理此类别。</summary>
        Ignored00AC = 0x00AC,

        /// <summary>清空可用技能列表。</summary>
        ClearAvailableActions = 0x00AD,

        /// <summary>
        /// 记录冒险录编号，供事件脚本读取一次。<br />
        /// a1：Booster 行号。
        /// </summary>
        SetBoosterId = 0x00AE,

        /// <summary>
        /// 刷新指定事件关联的地图、交互和界面状态。<br />
        /// a1：EventId。
        /// </summary>
        RefreshEventHandler = 0x00AF,

        /// <summary>
        /// 设置节庆编号并清空对应的任务进度。<br />
        /// a1：Festival 编号。<br />
        /// a2：记录槽索引。
        /// </summary>
        ResetFestivalQuestFlags = 0x00B0,

        /// <summary>按跨服小队中首位以外的成员资料刷新深层迷宫存档列表。</summary>
        RefreshDeepDungeonSave = 0x00B4,

        /// <summary>
        /// 更新骑乘剩余时间。下坐骑时清除。<br />
        /// a1：剩余时间，单位 0.01 秒，0 表示无倒计时。
        /// </summary>
        SetMountTimeRemaining = 0x00B5,

        /// <summary>
        /// 更新多玛方城战、烈羽争锋等玩法的解锁位图。<br />
        /// a1：位索引。<br />
        /// a2：是否置位。
        /// </summary>
        SetSpecialContentUnlocks = 0x00B6,

        /// <summary>
        /// 在副本内的指定位置播放特效。<br />
        /// a1：VFX 行号。<br />
        /// a2、a3、a4：压缩坐标 X、Y（高度）、Z。<br />
        /// a5：强制回收时间（毫秒），0 表示不限时。<br />
        /// a6：关联角色的 EntityId，0xE0000000 表示不关联。
        /// </summary>
        PositionVFX = 0x00B7,

        /// <summary>
        /// 在副本内的两个对象之间播放特效，来源和目标可以相同。<br />
        /// a1：VFX 行号。<br />
        /// a2、a3：来源和目标的 EntityId。<br />
        /// a4：强制回收时间（毫秒），0 表示不限时。
        /// </summary>
        TargetVFX = 0x00B8,

        /// <summary>
        /// 更新永结同心典礼的照明与装饰。<br />
        /// a1：照明效果，1 自然光，2 浪漫。<br />
        /// a2：装饰颜色，1–6 依次为无、白、粉、橙、蓝、红。
        /// </summary>
        SetWeddingDecorations = 0x00B9,

        /// <summary>显示永结同心周年纪念通知（提示 9386）。</summary>
        NotifyWeddingAnniversary = 0x00BA,

        /// <summary>
        /// 回报指定时刻的本地时区。<br />
        /// a1：Unix 时间戳（秒）。<br />
        /// a2、a3：随应答原样回传，用途待确认。
        /// </summary>
        TimeZoneResponse = 0x00BB,

        /// <summary>
        /// 设置事件的地图和名称牌图标。<br />
        /// a1：地图 IconId，0 移除。<br />
        /// a2：名称牌 IconId，0 移除。<br />
        /// a3：Level 行号，指定标记的位置和半径。<br />
        /// a4：CustomTalk 事件编号。
        /// </summary>
        SetCustomTalkIcons = 0x00BC,

        /// <summary>
        /// 更新任务副本排队顺位，必要时打开排队窗口。<br />
        /// a1：EventHandlerId。<br />
        /// a2：排队顺位，达到 50 时显示「50以后」。
        /// </summary>
        SetQuestInstanceQueue = 0x00BD,

        /// <summary>
        /// 更新当前重玩章节的任务进度，不影响全局完成记录。<br />
        /// a1：QuestRedo 中的任务索引。<br />
        /// a2：是否标记完成。
        /// </summary>
        SetQuestRedoProgress = 0x00BE,

        /// <summary>
        /// 完成重玩任务流程切换，刷新界面与地图标记。<br />
        /// a1：是否跳过屏幕过渡。
        /// </summary>
        CompleteQuestRedoTransition = 0x00BF,

        /// <summary>
        /// 在指定任务结束时提示开放重玩章节。<br />
        /// a1：任务短编号。<br />
        /// a2：提示 1647 的附加参数，当前文本未使用。
        /// </summary>
        SetQuestRedoChapterNotice = 0x00C0,

        /// <summary>
        /// 更新重玩任务允许进入的副本列表，副本编号为 ContentFinderCondition 行号。<br />
        /// a1：0 重建列表，其他值追加。<br />
        /// a2：重建时为任务短编号，追加时为首个副本编号（含 0）。<br />
        /// a3：重建时为预留容量，追加时为第二个副本编号（0 跳过）。<br />
        /// a4–a6：继续追加的副本编号，遇到 0 停止。
        /// </summary>
        SetQuestRedoContentAllowance = 0x00C1,

        /// <summary>
        /// 更新中庸工艺馆交货任务的剧情开放资格。<br />
        /// a1：任务编号。<br />
        /// a2：是否具备资格。
        /// </summary>
        SetCrystariumDeliveryProgress = 0x00C2,

        /// <summary>
        /// 更新苍穹街复兴七项特殊任务的附加资格。<br />
        /// a1：任务短编号。<br />
        /// a2：是否具备该任务的附加资格。
        /// </summary>
        SetIshgardQuestEligibility = 0x00C3,

        /// <summary>
        /// 更新多变迷宫、幻巧战及部分深层迷宫首领等内容的解锁标记。<br />
        /// a1：标记索引。<br />
        /// a2：是否已解锁。
        /// </summary>
        SetAdditionalContentUnlocks = 0x00C4,

        /// <summary>
        /// 更新多变迷宫、幻巧战及部分深层迷宫首领等内容的完成标记。<br />
        /// a1：标记索引。<br />
        /// a2：是否已完成。
        /// </summary>
        SetAdditionalContentClears = 0x00C5,

        /// <summary>
        /// 更新任务的附加资格状态。<br />
        /// a1：任务短编号。<br />
        /// a2、a3：资格状态的高、低 32 位。仅在该任务有记录且状态为 0 时通过检查。
        /// </summary>
        SetQuestEligibility = 0x00C6,

        /// <summary>
        /// 刷新任务事件和地图标记。<br />
        /// a1：任务编号，0 刷新全部任务。
        /// </summary>
        RefreshQuestMarkers = 0x00C7,

        /// <summary>
        /// 使角色及坐骑显现，也用于复活。<br />
        /// a1：是否在 1 秒内渐显，否则立即显现。<br />
        /// a2：是否播放复活动作 77 并显示提示 560。<br />
        /// a3：可选的 ActionTimeline 行号。<br />
        /// a4：可选的 VFX 行号。
        /// </summary>
        ZoneIn = 0x00C8,

        /// <summary>
        /// 瞬移角色，保留当前朝向。<br />
        /// a1、a2、a3：压缩坐标 X、Y（高度）、Z。
        /// </summary>
        ZoneInDefaultPos = 0x00C9,

        /// <summary>
        /// 处理传送请求结果，获准后开始施放传送。<br />
        /// a1：0 允许传送，2 金币不足，4 无法操作（原因待确认），5 未与目的地以太之光交感，6 正在执行其他传送，其他值显示通用错误提示。<br />
        /// a2：目的地 Aetheryte 行号。<br />
        /// a3：是否提示有队员不满足邀请条件。该提示不影响本机传送。
        /// </summary>
        TeleportResponse = 0x00CB,

        /// <summary>
        /// 接收队友的传送邀请。<br />
        /// a1：是否直接提示无法接受传送（LogMessage 441）。<br />
        /// a2：目的地 Aetheryte 行号。<br />
        /// a3：邀请者在本机小队中的索引，从 0 开始。
        /// </summary>
        OnInvitationTelepo = 0x00CC,

        /// <summary>结束传送请求的等待状态。</summary>
        TeleportDone = 0x00CD,

        /// <summary>旧版传送相关提示，实际用途和参数待确认。</summary>
        TeleportDoneFadeOut = 0x00CE,

        /// <summary>
        /// 旧版传送或战斗 NPC 消失通知，当前用途待确认。以下为 Sapphire 的旧版参数。<br />
        /// a1：传送类型，NPC 消失时为 4。<br />
        /// a2：传送类型或消失的 NPC 实体 ID。<br />
        /// a3：0 传送，1 NPC 消失。<br />
        /// a4：传送前的区域 ID。<br />
        /// a5：传送时为 1。
        /// </summary>
        DespawnZoneScreenMsg = 0x00CF,

        /// <summary>
        /// 处理区域边界预请求的应答，与 0x0198 相同。<br />
        /// a1：0 允许继续跨区，1 按当前状态恢复或清除临时位置控制，其他值中止并清除切区状态。<br />
        /// a2：获准时随边界预请求回传的附加值。
        /// </summary>
        ExitRangeResponse = 0x00D0,

        /// <summary>
        /// 显示分线选择窗口，60 秒后自动关闭。<br />
        /// a1：区域（TerritoryType 行号）。<br />
        /// a2：分线数量。<br />
        /// a3–a6：第一至第四条分线的玩家人数。
        /// </summary>
        InstanceSelectDlg = 0x00D2,

        /// <summary>结束临时位置控制并关闭分线选择窗口。</summary>
        ReleaseTemporaryPositionControl = 0x00D3,

        /// <summary>
        /// 处理远端实体退场。<br />
        /// a1：0、2 淡出（从完全不透明到隐藏需 0.5 秒），其他值立即隐藏。<br />
        /// a2：可选的 VFX 编号。<br />
        /// a3：是否保留子对象。<br />
        /// a4：脱离跟随时是否向前延伸终点，地面 5 米，飞行 15 米，高度不变。
        /// </summary>
        ActorDespawnEffect = 0x00D4,

        /// <summary>
        /// 脱离指定事件范围。<br />
        /// a1：EventRange 布局实例 ID。
        /// </summary>
        RecoverFromEventRange = 0x00D5,

        /// <summary>
        /// 按 GimmickJump 配置启动机关跳跃或击飞。<br />
        /// a1：高 16 位为压缩 X，低 16 位为压缩 Y（高度）。<br />
        /// a2：压缩 Z。<br />
        /// a3：低 8 位为 GimmickJump 行号，bit16 为移动控制标志。<br />
        /// a4：移动确认序号。
        /// </summary>
        GimmickJump = 0x00DC,

        /// <summary>启动延后机关跳跃。</summary>
        StartPendingGimmickJump = 0x00DD,

        /// <summary>
        /// 为非本机角色播放带位移的动作。ActionTimelineMove 行 1 使用指定终点，其他行从当前位置按表计算。<br />
        /// a1：高 16 位为压缩 X，低 16 位为压缩 Y（高度）。<br />
        /// a2：高 16 位为压缩 Z，低 16 位为压缩朝向。<br />
        /// a3：ActionTimelineMove 行号。<br />
        /// a4：ActionTimeline 行号。
        /// </summary>
        PlayRemoteTimelineMove = 0x00DF,

        /// <summary>
        /// 设置水平移动目标，保持当前高度。<br />
        /// a1、a2：压缩坐标 X、Z。
        /// </summary>
        SetHorizontalMoveTarget = 0x00E0,

        /// <summary>
        /// 沿绝对方向击退，保持当前高度。<br />
        /// a1：压缩绝对朝向。<br />
        /// a2：击退距离，单位 0.0001 米。<br />
        /// a3：位移和转向的持续时间，单位 0.0001 秒。
        /// </summary>
        KnockBack = 0x00E1,

        /// <summary>
        /// 强制移动到指定位置并转向。<br />
        /// a1、a2、a3：压缩坐标 X、Y（高度）、Z。<br />
        /// a4：压缩朝向。<br />
        /// a5：位移和转向的持续时间，单位 0.0001 秒。<br />
        /// a6：1 为优先级 3，可阻止较低优先级的移动。2 为优先级 2，暂时阻止后续分量和向量移动。其他值为优先级 0。
        /// </summary>
        ForcedMovement = 0x00E2,

        /// <summary>清理时间轴移动。</summary>
        ClearTimelineMove = 0x00E3,

        /// <summary>结束时间轴移动。</summary>
        FinishTimelineMove = 0x00E4,

        /// <summary>解除远端特殊移动。</summary>
        ReleaseRemoteSpecialMove = 0x00E5,

        /// <summary>
        /// 按动作时间轴移动本机角色并转向。<br />
        /// a1：ActionTimelineMove 行号。<br />
        /// a2：ActionTimeline 行号。<br />
        /// a3：压缩朝向。
        /// </summary>
        SetLocalMovementParameters = 0x00E7,

        /// <summary>
        /// 播放受控位移动作，朝向由当前位置和终点决定。<br />
        /// a1：ActionTimelineMove 行号。<br />
        /// a2：ActionTimeline 行号。<br />
        /// a3、a4、a5：终点的压缩坐标 X、Y（高度）、Z。
        /// </summary>
        PlayControlledMoveTimeline = 0x00E8,

        /// <summary>取消受控移动。</summary>
        CancelControlledMovement = 0x00EB,

        /// <summary>
        /// 设置本机后续移动上报和重同步的附加标志。<br />
        /// a1：新的附加标志。同区传送和机关弹射可共用低两位的 1、2、3、0 循环，服务端用途待确认。<br />
        /// 上报时还可附加腾空（0x10）、动作位移（0x20）、扩展移动（0x40）及从坐姿或睡姿起身移动（0x100）等标志。
        /// </summary>
        SetMovementReportFlags = 0x00EC,

        /// <summary>
        /// 处理碰撞位移请求的应答。<br />
        /// a1：0 重发原请求，其他值清除请求并解除位移限制。
        /// </summary>
        CollisionMoveResponse = 0x00ED,

        /// <summary>重试潜水请求。</summary>
        RetryDive = 0x00EE,

        /// <summary>等待服务器位置更新后结束移动。</summary>
        FinishTimelineMoveAtServerPosition = 0x00EF,

        /// <summary>
        /// 转向指定方向。<br />
        /// a1：压缩朝向。
        /// </summary>
        TurnToDirection = 0x00F0,

        /// <summary>
        /// 播放动作并强制传送。<br />
        /// a1：高 16 位为压缩 X，低 16 位为压缩 Y（高度）。<br />
        /// a2：高 16 位为压缩 Z，低 16 位为压缩朝向。<br />
        /// a3：低 16 位为 ActionTimeline 编号，bit16 禁止第三人称镜头自动转向，bit17 等待 ActionTimelineMove 类型 3 事件后再移动。<br />
        /// a4：移动确认序号。
        /// </summary>
        WarpWithAnimation = 0x00F1,

        /// <summary>
        /// 受控移动到目标点，可被更高优先级的移动阻止。<br />
        /// a1：高 16 位为压缩 X，低 16 位为压缩 Y（高度）。<br />
        /// a2：高 16 位为压缩 Z。<br />
        /// a3：移动确认序号。
        /// </summary>
        StartPackedTargetMove = 0x00F2,

        /// <summary>
        /// 移动到另一角色的相对位置，再由双方播放动作。终点按收到指令时的位置和朝向确定。<br />
        /// a1：参考角色 EntityId。<br />
        /// a2：bits16–23、bits8–15、bits0–7 依次为相对坐标 X、Y、Z，单位 0.1 米。<br />
        /// a3：低 16 位为相对角度（数值减 180 度），高 16 位为移动方式，0 跑步（5 米/秒），非零步行（2 米/秒）。<br />
        /// a4：双方播放的 ActionTimeline 编号。
        /// </summary>
        MoveAndPlayPairedTimeline = 0x00F3,

        /// <summary>
        /// 设置附加水平速度。三项均为 0 时关闭。<br />
        /// a1、a2、a3：X、Y、Z 方向的速度（浮点数），实际移动只应用 X、Z 分量。
        /// </summary>
        SetAdditionalMovementVelocity = 0x00F4,

        /// <summary>停止沿布局路线移动。</summary>
        StopClientPath = 0x00F5,

        /// <summary>
        /// 潜水或上浮。<br />
        /// a1：0 潜水，1 上浮。
        /// </summary>
        DiveControl = 0x00F6,

        /// <summary>
        /// 显示角色获得经验的提示，不修改经验值。<br />
        /// a1：角色 EntityId。<br />
        /// a2：获得的经验值。<br />
        /// a3：经验加成百分比，经验值或加成为 0 时省略。
        /// </summary>
        ShowCharacterExperience = 0x00FB,

        /// <summary>
        /// 角色与本机水平距离不超过 25 米时，逐级显示升级提示 1339。<br />
        /// a1：新等级。<br />
        /// a2：原等级。
        /// </summary>
        ShowNearbyLevelUp = 0x00FC,

        /// <summary>
        /// 同步搭档陆行鸟资料。<br />
        /// a1：搭档数据编号。<br />
        /// a2：是否更新剩余时间。<br />
        /// a3：剩余时间，单位 0.01 秒。<br />
        /// a4：当前经验值。<br />
        /// a5、a6：星级和技能点。
        /// </summary>
        UpdateBuddyData = 0x00FD,

        /// <summary>
        /// 解锁陆行鸟装甲并输出获得消息。<br />
        /// a1：BuddyEquip 行号（0–111）。
        /// </summary>
        ObtainBarding = 0x00FE,

        /// <summary>
        /// 更换陆行鸟装甲。<br />
        /// a1：装备部位，0 头部，1 身体，2 脚部。<br />
        /// a2：BuddyEquip 行号（0–111）。
        /// </summary>
        EquipBarding = 0x00FF,

        /// <summary>
        /// 设置陆行鸟装甲模型。<br />
        /// a1：装备部位，0 头部，1 身体，2 脚部。<br />
        /// a2：装备模型基础 ID。
        /// </summary>
        SetMountBardingModel = 0x0100,

        /// <summary>
        /// 同步搭档陆行鸟、职业宠物和副本支援伙伴。<br />
        /// a1：所属队员的 EntityId。<br />
        /// a2：职业宠物为 Pet 行号，副本支援伙伴为索引 0–6。<br />
        /// a3：召唤物或搭档的 EntityId。<br />
        /// a4：实体变化时是否刷新伙伴列表。<br />
        /// a5：0 搭档陆行鸟（槽 0），1 职业宠物（槽 1），2 副本支援伙伴（槽 2–8）。职业宠物的小队资料更新不受 a4 限制。
        /// </summary>
        SetCompanionEntity = 0x0101,

        /// <summary>
        /// 伙伴离场时，与本机水平距离不超过 20 米则显示提示。<br />
        /// a1：是否播放离场动作 143，仅对存活的伙伴生效。
        /// </summary>
        CompanionDeparture = 0x0102,

        /// <summary>显示搭档离开提示。</summary>
        ShowBuddyDepartureMessage = 0x0103,

        /// <summary>
        /// 同步宠物类型、指令、姿态和战斗方式。回放仅更新小队资料中的宠物类型、姿态和战斗方式。<br />
        /// a1：Pet 行号，0 表示当前无可用宠物。<br />
        /// a2：当前指令，如 2 跟随、3 移动、4 待命。<br />
        /// a3：当前姿态，如 5 截击、6 等待指示。<br />
        /// a4：战斗方式（PetAction 行号），7 自主战斗，8 协助战斗。<br />
        /// a5：是否限制下达宠物指令及按实体 ID 选取宠物。
        /// </summary>
        UpdatePetState = 0x0104,

        /// <summary>
        /// 更新搭档陆行鸟星级。<br />
        /// a1：星级。<br />
        /// a2：新技能等级上限，非零时显示提示 4468。
        /// </summary>
        SetBuddyStars = 0x0105,

        /// <summary>
        /// 更新搭档陆行鸟三系技能等级。<br />
        /// a1：防护系等级。<br />
        /// a2：进攻系等级。<br />
        /// a3：治疗系等级。
        /// </summary>
        SetBuddySkillRanks = 0x0106,

        /// <summary>
        /// 控制搭档陆行鸟剩余时间的倒计时。<br />
        /// a1：是否暂停计时。
        /// </summary>
        SetBuddyTimerPaused = 0x0107,

        /// <summary>
        /// 更新搭档指令并显示提示 669。<br />
        /// a1：指令目标的 EntityId。<br />
        /// a2：BuddyAction 行号，2 保持当前指令。
        /// </summary>
        BuddyCommand = 0x0108,

        /// <summary>
        /// 显示搭档习得技能提示。<br />
        /// a1：技能系别，0 防护，1 攻击，2 治疗。<br />
        /// a2：BuddySkill 行号。
        /// </summary>
        ShowBuddySkillLearned = 0x0109,

        /// <summary>角色在半秒内淡出。</summary>
        ActorFadeOut = 0x010A,

        /// <summary>角色从完全透明开始，在 1 秒内渐显。</summary>
        ActorFadeIn = 0x010B,

        /// <summary>
        /// 显示伙伴离开提示。<br />
        /// a1：伙伴名称（BNpcName 行号）。
        /// </summary>
        ShowCompanionDepartureMessage = 0x010C,

        /// <summary>
        /// 显示下达伙伴命令的提示（LogMessage 642）。<br />
        /// a1：命令对象。<br />
        /// a2：命令。
        /// </summary>
        OrderCompanion = 0x010D,

        /// <summary>
        /// 设置跟随宠物。<br />
        /// a1：Companion 行号，0 移除。
        /// </summary>
        SetMinion = 0x010E,

        /// <summary>
        /// 设置跟随宠物的解锁状态。<br />
        /// a1：Companion 行号。<br />
        /// a2：是否解锁。首次解锁且值为 1 时显示习得提示。
        /// </summary>
        SetMinionUnlocked = 0x010F,

        /// <summary>角色快速淡出。</summary>
        ActorQuickFadeOut = 0x0110,

        /// <summary>
        /// 更新搭档陆行鸟偏好的饲料。<br />
        /// a1：FavoriteFeed 编号。
        /// </summary>
        SetBuddyFavoriteFeed = 0x0111,

        /// <summary>
        /// 更新搭档陆行鸟羽色。<br />
        /// a1：羽色对应的染剂颜色编号。
        /// </summary>
        SetBuddyFeatherColor = 0x0112,

        /// <summary>
        /// 同步搭档陆行鸟成长资料。<br />
        /// a1：当前经验值。<br />
        /// a2：星级。<br />
        /// a3：偏好饲料编号。<br />
        /// a4：羽色对应的染剂颜色编号。
        /// </summary>
        SetBuddyProgress = 0x0113,

        /// <summary>
        /// 同步副本支援队员列表。<br />
        /// a1：DutyHelper 槽索引 0–6。<br />
        /// a2：是否有支援队员。<br />
        /// a3：DawnMember 行号。第一个职业决定职能图标，第二个职业决定职业图标，0 沿用第一个职业，255 使用通用图标 62046。
        /// </summary>
        SetDutyHelpers = 0x0114,

        /// <summary>
        /// 冒险者分队战术指令。<br />
        /// a1：BgcArmyAction 行号，1 战斗开始，2 撤退，3 撤退解除，4 极限技。
        /// </summary>
        SquadronTacticalOrder = 0x0115,

        /// <summary>
        /// 显示小队组成横幅。<br />
        /// a1：小队人数，8 人显示满编小队，4–7 人显示轻锐小队，少于 4 人不显示。
        /// </summary>
        ShowPartyComposition = 0x0116,

        /// <summary>
        /// 设置角色跟随模型。<br />
        /// a1：FollowMount 行号，0 清除。
        /// </summary>
        SetFollowMountModel = 0x0117,

        /// <summary>
        /// 播放情感动作并通知关联事件。<br />
        /// a1：Emote 行号。<br />
        /// a3：bit0 不显示日志，bit1 跳过动作播放，bit3 跳过初始坐下动作 50、51。<br />
        /// targetId：动作目标。
        /// </summary>
        Emote = 0x0122,

        /// <summary>中断情感动作。</summary>
        EmoteInterrupt = 0x0123,

        /// <summary>旧版取消情感动作，当前用途待确认。中断情感动作见 0x0123。</summary>
        EmoteModeInterrupt = 0x0124,

        /// <summary>旧版延后中断持续情感动作，实际时机和参数待确认。</summary>
        EmoteModeInterruptNonImmediate = 0x0125,

        /// <summary>
        /// 处理宠物或搭档操作的应答。<br />
        /// a1：操作标识。<br />
        /// a2：结果码，0 清除本机的坐骑状态。
        /// </summary>
        CompanionOperationResponse = 0x0126,

        /// <summary>
        /// 切换姿势。<br />
        /// a1：姿势类别，0 闲置，1 拔刀，2 坐椅，3 坐地，4 睡觉，5 伞，6 时尚配饰。<br />
        /// a2：该类别的姿势索引。
        /// </summary>
        SetPose = 0x0127,

        /// <summary>
        /// 同步采集、制作、钓鱼和刺鱼的动作与状态。<br />
        /// a1：子命令，a2–a4 的含义随子命令变化。<br />
        /// 0、1：开始主手、副手采集。<br />
        /// 2、3：采集成功、失败，主手动作 258，副手动作 266。动作触发特效时须有有效目标。<br />
        /// 仅成功时使用 a2，0 播放普通特效（_ok），非零播放特殊特效（_va）。特殊奖励条件待确认。<br />
        /// 4、5：结束采集、首次记录采集笔记（a2 为 ItemId）。<br />
        /// 6：收藏品提纯，a2 为 ActionId，a3 表示是否播放暴击特效。<br />
        /// 7：扩展研究，a2 为动作 42060。<br />
        /// 8、9：开始主手、副手制作。a2 为 0–2 时先起手再待机，3–5 时直接待机。主手起手、待机动作为 236、237，副手为 243、244。<br />
        /// a3、a4 分别为工具模型编号的低、高 32 位，可独立更新模型。<br />
        /// 10、11：重建、结束持续特效。重建时 a2 为特效类型，a3 为可选的第二种特效类型。<br />
        /// 12、13：制作动作成功、失败。a2、a3 为主、副手 ActionTimeline 编号，a4 为特效类型。<br />
        /// 具有「工匠的绝技」（状态 3813）且 a2 不为 11619、a3 不为 11620 时使用专用特效。<br />
        /// 14：退出制作姿态，停止持续特效并清空武器槽 1、2。<br />
        /// 15、16：直接播放普通品质、优质的制作完成特效。<br />
        /// 17：播放优质完成动作，主手 251，副手 252。<br />
        /// 18、19：制作成功提示，a2 为含品质的物品编号，a3 为数量，两者均非零时显示。<br />
        /// 20：播放制作失败特效。<br />
        /// 21–23：普通品质、优质、失败。播放主手动作 241 或副手动作 248，由动作触发对应的结束特效。<br />
        /// 24、25：练习制作成功、失败，a2 为 ItemId。失败时 a3 为 0 表示制作失败，非零表示品质不足。<br />
        /// 26：钓鱼动作队列，a2–a4 为当前和后续两段 ActionTimeline 编号。<br />
        /// 27：钓鱼环境音，a2 为 0 水、1 沙、2 云、3 熔岩。<br />
        /// 28、38–40：依次同步钓鱼工具、主手、副手、制作工具模型，a2、a3 为模型编号的低、高 32 位。<br />
        /// 29：a2 表示是否播放钓鱼提示特效。<br />
        /// 30：清除上一条鱼的以小钓大、以小钓大 II 和放生许可。<br />
        /// 31、32：无操作、钓鱼动作收尾。<br />
        /// 33：钓获提示，a2 为 ItemId，a3 为鱼长（0.1 星寸），a4 为数量。物品编号和鱼长均非零时显示。<br />
        /// 34–37：刺鱼的准备、开始、普通和结束动作。
        /// </summary>
        LifeSkillControl = 0x012C,

        /// <summary>
        /// 同步采集点和剩余采集次数。<br />
        /// a1：采集点槽索引 0–11。<br />
        /// a2：采集点记录值，低 16 位为采集事件短编号。<br />
        /// a3：剩余采集次数。
        /// </summary>
        SetGatheringPoint = 0x012D,

        /// <summary>
        /// 设置剩余采集次数，不改变总次数。<br />
        /// a1：采集事件短编号。<br />
        /// a2：剩余采集次数。
        /// </summary>
        SetGatheringAttempts = 0x012E,

        /// <summary>
        /// 刷新最多八个采集点的感知。<br />
        /// a1–a4：每项依次包含两个采集事件短编号，前一个在低 16 位，后一个在高 16 位。
        /// </summary>
        RefreshGatheringSense = 0x0130,

        /// <summary>
        /// 显示带单个参数的日志。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：可选数值参数，0 省略。
        /// </summary>
        PartyMsg = 0x0131,

        /// <summary>
        /// 显示采集点感知消失提示并清除小地图标记。<br />
        /// a1：采集点名称（GatheringPointName 行号）。<br />
        /// a2：小地图标记槽，0 清除槽 2，非零清除槽 1。
        /// </summary>
        GatheringSenseLost = 0x0132,

        /// <summary>
        /// 关闭普通采集或收藏品采集窗口。<br />
        /// a1：采集事件短编号。
        /// </summary>
        CloseGatheringUi = 0x0133,

        /// <summary>
        /// 在本机角色处显示收藏价值飘字。<br />
        /// a1：采集事件短编号。<br />
        /// a2：显示的收藏价值。<br />
        /// a3：是否使用暴击样式。
        /// </summary>
        ShowCollectability = 0x0134,

        /// <summary>
        /// 播放采集动作 8056，本机额外播放动作 13040 并在目标位置显示 gat_ref_pt 特效。<br />
        /// a3：目标对象 ID。
        /// </summary>
        PlayGatheringEffect = 0x0135,

        /// <summary>
        /// 启用限时采集点。<br />
        /// a1：采集事件短编号。<br />
        /// a2：对象选择键。类型 2、5 的采集点仅在该键与生成时的选择键匹配时才可见、可选中。
        /// </summary>
        ActivateGatheringPoint = 0x0136,

        /// <summary>
        /// 停用限时采集点并恢复采集次数。<br />
        /// a1：采集事件短编号。<br />
        /// a2：是否保留小地图感知标记。GatheringType 0、1 对应槽 1，2、3 对应槽 2。
        /// </summary>
        DeactivateGatheringPoint = 0x0137,

        /// <summary>
        /// 同步采集次数并授予采集许可。仍需满足等级和探知条件。<br />
        /// a1：采集事件短编号。<br />
        /// a2：总次数和剩余次数。
        /// </summary>
        GrantGatheringPermission = 0x0138,

        /// <summary>
        /// 撤销采集许可，不改变剩余次数。<br />
        /// a1：采集事件短编号。
        /// </summary>
        RevokeGatheringPermission = 0x0139,

        /// <summary>
        /// 启用第 4 类采集点并恢复采集次数。<br />
        /// a1：采集事件短编号。
        /// </summary>
        ActivateType4GatheringPoint = 0x013A,

        /// <summary>
        /// 停用第 4 类采集点，恢复采集次数并清除小地图标记槽 4。<br />
        /// a1：采集事件短编号。
        /// </summary>
        DeactivateType4GatheringPoint = 0x013B,

        /// <summary>
        /// 更新「海洋之相」可发现的第 6 类特殊刺鱼点的采集次数。<br />
        /// a1：采集事件短编号。<br />
        /// a2：总次数和剩余次数。
        /// </summary>
        SetSpearfishingSpecialPoint = 0x013C,

        /// <summary>
        /// 选择第 8 类采集点的采集对象并恢复采集次数。<br />
        /// a1：采集事件短编号。<br />
        /// a2：对象选择键，有效范围 0–127。
        /// </summary>
        SelectType8GatheringPoint = 0x013E,

        /// <summary>
        /// 清空剩余采集次数并重置对象选择键。<br />
        /// a1：采集事件短编号。<br />
        /// a2：是否保留小地图感知标记。GatheringType 0、1 对应槽 1，2、3 对应槽 2。
        /// </summary>
        ClearGatheringState = 0x013F,

        /// <summary>
        /// 旧版钓获、鱼类图鉴与钓鱼纪录提示。国服 7.50 起改用独立消息。<br />
        /// a1：鱼的 ItemId。<br />
        /// a2：低 8 位为数量，bits8–15 为星级，高 16 位为鱼长（0.1 星寸）。<br />
        /// a3：钓获标志、纪录类型与等级。<br />
        /// bit0: 可作鱼饵。bit7 置位时提示「以小钓大」，否则提示「以小钓大 II」<br />
        /// bit1: 首次钓获，显示鱼类图鉴提示<br />
        /// bit2: 首次钓获时显示鱼类插图<br />
        /// bit3: 刷新钓鱼纪录<br />
        /// bit4: 大型鱼<br />
        /// bit5: 物品编号加 500000<br />
        /// bit6: 改用「获得了」提示<br />
        /// bits8–15: FishingRecordType 行号<br />
        /// bits16–23: 等级。<br />
        /// a4：海钓星级，有海钓星级时替代普通等级和星级。
        /// </summary>
        FishingMsg = 0x0140,

        /// <summary>
        /// 更新指定分组的最大尺寸纪录。<br />
        /// a1：FishingRecordType 行号，界面显示分组 0–43。<br />
        /// a2：鱼种行号，1–19999 查 FishParameter，20000 起查 SpearfishingItem。<br />
        /// a3：纪录尺寸，单位为 0.1 星寸。
        /// </summary>
        SetFishingRecord = 0x0141,

        /// <summary>
        /// 同步普通钓鱼成功次数。<br />
        /// a1：累计钓鱼成功次数。
        /// </summary>
        FishingTotalFishCaught = 0x0142,

        /// <summary>
        /// 按字节覆盖钓场解锁位图，按变化的位更新对应条目。<br />
        /// a1：字节索引 0–42。<br />
        /// a2：该字节的新值。
        /// </summary>
        SetFishingSpotUnlocks = 0x0143,

        /// <summary>
        /// 按字节覆盖已钓获鱼种位图，仅对新增的捕获标记通知界面。<br />
        /// a1：字节索引 0–190。<br />
        /// a2：该字节的新值。
        /// </summary>
        SetFishCaughtFlags = 0x0144,

        /// <summary>
        /// 设置当前鱼饵并提示。<br />
        /// a1：鱼饵 ItemId。
        /// </summary>
        FishingBaitMsg = 0x0145,

        /// <summary>结束当前交互。</summary>
        EndInteraction = 0x0146,

        /// <summary>
        /// 显示大鱼出现提示。<br />
        /// a1：FishingSpot 行号。<br />
        /// a2：0 首次钓获（提示 3530，BigFishOnReach 列 1），1 再次钓获（提示 5582，BigFishOnRefresh 列 3）。
        /// </summary>
        FishingReachMsg = 0x0147,

        /// <summary>
        /// 显示大鱼出现条件结束提示 3531。<br />
        /// a1：FishingSpot 行号，取 BigFishOnEnd 列 2。
        /// </summary>
        FishingFailMsg = 0x0148,

        /// <summary>播放钓鱼连击成功音效。</summary>
        PlayFishingComboSound = 0x0149,

        /// <summary>
        /// 提示错过以小钓大机会并更新上一条鱼的技能许可。<br />
        /// a1：0 直接提示，1 仅在未超过截止时间时提示，其他值不提示。<br />
        /// a2：ActionId。1803、1804、10624 会清除上一条鱼的以小钓大和以小钓大 II 许可。
        /// </summary>
        MoochOpportunityMissed = 0x014A,

        /// <summary>
        /// 打开钓鱼放生设置，窗口已打开时忽略。<br />
        /// a1：bits0–9 为普通尺寸，bits10–19 为大尺寸，分别按 FishingSpot.Item 原始槽 0–9 排列。<br />
        /// a2：FishingSpot 行号。
        /// </summary>
        OpenFishingReleaseSettings = 0x014B,

        /// <summary>
        /// 显示钓鱼放生设置的保存结果。<br />
        /// a1：是否修改成功。失败时提示放弃修改并关闭窗口。
        /// </summary>
        FishingReleaseSettingsResponse = 0x014C,

        /// <summary>关闭钓鱼放生设置窗口。</summary>
        CloseFishingReleaseSettings = 0x014D,

        /// <summary>
        /// 向等待应答的普通钓鱼图鉴返回推荐鱼饵和提钩方式。<br />
        /// a1： FishingBaitParameter 行号，164 表示未知，165 表示以小钓大。<br />
        /// a2：0 未知、1 强力提钩、2 精准提钩，其他值显示空白。
        /// </summary>
        FishGuideResponse = 0x014E,

        /// <summary>
        /// 更新简易制作进度条及各项结果统计。<br />
        /// a1：本次已处理次数。<br />
        /// a2：普通品质成功次数。<br />
        /// a3：优质成功次数。<br />
        /// a4：失败次数。
        /// </summary>
        SetQuickSynthesisResults = 0x014F,

        /// <summary>
        /// 同步藏宝图额度与挑战笔记的下次重置时间。<br />
        /// a1、a2：藏宝图额度重置时间戳，依次为低、高 32 位。<br />
        /// a3：挑战笔记重置时间戳，单位为 Unix 秒。
        /// </summary>
        WeeklyIntervalUpdateTime = 0x0150,

        /// <summary>
        /// 按字节覆盖秘籍配方的解锁位图。<br />
        /// a1：字节索引。<br />
        /// a2：该字节的新值。
        /// </summary>
        SetMasterRecipeUnlocks = 0x0151,

        /// <summary>
        /// 更新游动饵槽和当前选择。<br />
        /// a1：当前选择的槽位，0xFFFF 表示未选择。<br />
        /// a2–a4：依次为三个槽位的 ItemId。
        /// </summary>
        SetStoredSwimBait = 0x0152,

        /// <summary>在指定角色身上播放 fis_secapp0c 钓鱼特效。</summary>
        PlayFishingVfx = 0x0153,

        /// <summary>
        /// 显示刺鱼鱼影逐渐出现的进度提示 3590。<br />
        /// a1：SpearfishingEcology 行号。<br />
        /// a2：进度文本列索引 0–3，越界时忽略。
        /// </summary>
        SpearfishingShadowProgress = 0x0155,

        /// <summary>
        /// 按字节覆盖刺鱼笔记解锁位图，按变化的位更新对应条目。<br />
        /// a1：字节索引 0–8。<br />
        /// a2：该字节的新值。
        /// </summary>
        SetSpearfishingLogUnlocks = 0x0156,

        /// <summary>
        /// 按字节覆盖刺鱼已捕获鱼种位图，仅对新增的捕获标记通知界面。<br />
        /// a1：字节索引 0–37。<br />
        /// a2：该字节的新值，对应 SpearfishingItem 行号 20000 + 8 × a1 + 位索引。
        /// </summary>
        SetSpearfishingCaughtFlags = 0x0157,

        /// <summary>撤销当前钓鱼事件中「雄心之饵」与「谦逊之饵」的额外使用许可，事件重置时恢复。</summary>
        RevokeSpecialBaitPermission = 0x0158,

        /// <summary>
        /// 同步刺鱼累计捕获数量。<br />
        /// a1：累计捕获数。
        /// </summary>
        SetSpearfishingCatchCount = 0x0159,

        /// <summary>
        /// 显示精制魔晶石的结果。<br />
        /// a1：产出的魔晶石物品编号。<br />
        /// a2：提示文本的第二个参数，当前模板未使用。<br />
        /// a3：来源装备物品编号。<br />
        /// a4：是否额外刷新本机界面。
        /// </summary>
        MateriaExtractionResult = 0x015A,

        /// <summary>
        /// 播放魔晶石镶嵌成功特效。与本机的水平边缘距离小于 5 米时显示提示 1201。<br />
        /// a1：目标装备物品编号。<br />
        /// a2：所镶嵌的魔晶石物品编号。<br />
        /// a3：损失的魔晶石数量，为 0 时省略损失提示。<br />
        /// a4：布尔值，当前提示未使用。
        /// </summary>
        MateriaMeldSuccessEffect = 0x015B,

        /// <summary>
        /// 播放镶嵌失败特效。与本机的水平边缘距离小于 5 米时显示提示 1202。<br />
        /// a1：目标装备的 ItemId。<br />
        /// a2：魔晶石的 ItemId。<br />
        /// a3：损失的魔晶石数量。<br />
        /// a4：bit1 置位时跳过镶嵌模式的失败动作，本机另行确认。bit0 未使用。
        /// </summary>
        MateriaMeldFailureEffect = 0x015C,

        /// <summary>
        /// 进入魔晶石镶嵌姿态（模式 7，子状态 1）。陆上能工巧匠播放动作 236、237 并加载武器模型，其他情况播放动作 3。<br />
        /// a1、a2：武器槽 2 的模型编号，依次为低、高 32 位。<br />
        /// a3、a4：武器槽 1 的模型编号，依次为低、高 32 位。
        /// </summary>
        SetMateriaMeldPose = 0x015D,

        /// <summary>
        /// 结束魔晶石镶嵌动作和持续特效，从镶嵌模式恢复普通模式。仅在目标装备编号非零且与本机的水平边缘距离小于 5 米时显示结果。<br />
        /// a1：目标装备的 ItemId。<br />
        /// a2：魔晶石的 ItemId。<br />
        /// a3：是否成功。成功提示 1201，失败提示 1202。<br />
        /// a4：损失的魔晶石数量，成功且无损失时省略损失提示。
        /// </summary>
        MateriaMeldResult = 0x015E,

        /// <summary>
        /// 播放魔晶石镶嵌动作，可附加失败特效。<br />
        /// a1：是否允许附加 cft_matng 失败特效。<br />
        /// a2：特效分档值，具体单位待确认。<br />
        /// 0: 不播放<br />
        /// 1–15: VFX 947<br />
        /// 16–30: VFX 948<br />
        /// 大于 30: VFX 949。<br />
        /// 陆上能工巧匠使用动作 239，其他职业使用 4684，游泳和潜水时分别替换为 5793、5794。<br />
        /// 镶嵌模式下，动作 239、4684 均未播放时进入下一阶段，本机同时发送命令 408。
        /// </summary>
        PlayMateriaMeldAction = 0x015F,

        /// <summary>
        /// 打开魔晶石镶嵌委托窗口。任一制作职业达到装备要求即可通过等级检查。<br />
        /// a1：委托对方的 EntityId，找不到对应 BattleChara 时忽略。<br />
        /// a2：对方是否允许禁忌镶嵌。<br />
        /// a3：从高到低四个字节依次为刻木、锻铁、铸甲、雕金的等级。<br />
        /// a4：从高到低四个字节依次为制革、裁衣、炼金、烹调的等级。
        /// </summary>
        MateriaMeldRequestUi = 0x0160,

        /// <summary>关闭镶嵌委托。</summary>
        CloseMateriaMeldRequest = 0x0161,

        /// <summary>
        /// 职业变更导致魔晶石镶嵌委托取消时向本机显示提示 1218。<br />
        /// a1：委托对方的 EntityId，找不到对应角色时忽略。
        /// </summary>
        CancelMateriaMeldOnJobChange = 0x0162,

        /// <summary>
        /// 显示无法镶嵌提示。<br />
        /// a1：相关对象的 EntityId。找到对象时按是否为自己选择提示 1220 或 1226。
        /// </summary>
        MateriaMeldUnavailable = 0x0163,

        /// <summary>关闭魔晶石镶嵌委托窗口，重置选择并将剩余次数减一，最低为 0。</summary>
        FinishMateriaMeldRequest = 0x0164,

        /// <summary>关闭精制魔晶石的结果窗口并刷新装备列表。</summary>
        FinishMateriaExtraction = 0x0165,

        /// <summary>镶嵌窗口处于活动状态且委托尚未结束时，清除当前记录并标记已收到应答。</summary>
        MateriaMeldRequestResponse = 0x0166,

        /// <summary>
        /// 结束本机染色操作。<br />
        /// a1：是否使「恢复原样」套装失效并刷新套装列表。
        /// </summary>
        FinishDyeing = 0x0168,

        /// <summary>
        /// 同步限额神典石本周累计获得量。<br />
        /// a1：本周累计获得数量。
        /// </summary>
        SetWeeklyTomestoneCount = 0x0169,

        /// <summary>
        /// 显示本机单件装备的队徽变更提示。<br />
        /// a1：是否装饰队徽。装饰提示 1896，取下提示 1898。<br />
        /// a2：装备的 Item 引用。
        /// </summary>
        ToggleCrestMsg = 0x016A,

        /// <summary>
        /// 显示本机批量装备的队徽变更提示。<br />
        /// a1：装备件数。<br />
        /// a2：是否装饰队徽。装饰提示 1897，取下提示 1899。
        /// </summary>
        ToggleBulkCrestMsg = 0x016B,

        /// <summary>
        /// 显示武具投影成功提示 4309，刷新本机已打开的投影窗口。<br />
        /// a1：原型装备 Item 引用。<br />
        /// a2：目标装备 Item 引用。<br />
        /// a3：是否使「恢复原样」套装失效并刷新套装列表。
        /// </summary>
        GlamourCastMessage = 0x016C,

        /// <summary>
        /// 显示解除武具投影提示 4310，刷新本机已打开的投影窗口。<br />
        /// a1：解除投影的装备 Item 引用。<br />
        /// a2：是否使「恢复原样」套装失效并刷新套装列表。
        /// </summary>
        GlamourRemoveMessage = 0x016D,

        /// <summary>
        /// 旧版解除装备投影，当前用途待确认。以下为 Sapphire 的参数。<br />
        /// a1：解除投影的装备 Item 行号。<br />
        /// a2：是否使装备套装失效。
        /// </summary>
        GlamourRemoveMsg = 0x016E,

        /// <summary>
        /// 按道具编号分别标记两条临时库存记录中匹配的项。<br />
        /// a1：ItemId。
        /// </summary>
        MarkTemporaryInventoryItem = 0x0172,

        /// <summary>重置两条临时库存记录并清除操作标志。</summary>
        ResetTemporaryInventory = 0x0173,

        /// <summary>
        /// 请求读取部队储物柜（命令 404）。<br />
        /// a1：容器类型（InventoryType）。
        /// </summary>
        RequestFreeCompanyChestContents = 0x0174,

        /// <summary>
        /// 请求同步部队储物柜容器（命令 405）。<br />
        /// a1：容器类型（InventoryType）。
        /// </summary>
        SyncFreeCompanyChestContainers = 0x0175,

        /// <summary>
        /// 请求中止部队储物柜操作（命令 406），保留本机等待状态。<br />
        /// a1：容器类型（InventoryType）。
        /// </summary>
        AbortFreeCompanyChestOperation = 0x0176,

        /// <summary>关闭部队储物柜窗口，清除库存操作等待状态并重置两条临时库存记录。</summary>
        CloseFreeCompanyChest = 0x0177,

        /// <summary>清除库存操作等待状态并重置两条临时库存记录，保留部队储物柜窗口。</summary>
        ClearInventoryWait = 0x0178,

        /// <summary>
        /// 显示古武器嵌写结果和属性提升。<br />
        /// a1、a2：提示 4260 的嵌写材料和目标装备。<br />
        /// a3、a4：提示 4261 的属性和新值。
        /// </summary>
        RelicInfuseMsg = 0x0179,

        /// <summary>
        /// 同步特殊货币的持有量及上限。<br />
        /// a1：特殊货币编号 specialId（有符号）。<br />
        /// a2：Item 行号。<br />
        /// a3：允许的最大持有量。<br />
        /// a4：当前持有量。<br />
        /// a5：是否免除数量上限。
        /// </summary>
        PlayerCurrency = 0x017A,

        /// <summary>
        /// 向刺鱼图鉴返回鱼影大小。<br />
        /// a1：1 小型、2 中型、3 大型，其他值表示未知。
        /// </summary>
        SpearfishGuideResponse = 0x017B,

        /// <summary>
        /// 临时替换采集点配置，原配置由 0x017E 恢复。<br />
        /// a1：采集事件短编号。<br />
        /// a2：GatheringPointBase 行号。<br />
        /// a3：采集等级。<br />
        /// a4：同时设置总次数和剩余次数。<br />
        /// a5、a6：依次为两项 GatheringPointBonus 行号。
        /// </summary>
        ReplaceGatheringPointConfig = 0x017C,

        /// <summary>
        /// 重置采集点交互。<br />
        /// a1：采集事件短编号。
        /// </summary>
        ResetGatheringPointInteraction = 0x017D,

        /// <summary>
        /// 批量恢复 0x017C 替换前的采集点配置。<br />
        /// a1–a4：每项包含两个采集事件短编号，先取低 16 位，再取高 16 位。
        /// </summary>
        RestoreGatheringPointConfigs = 0x017E,

        /// <summary>
        /// 更新无货币栏槽位的神典石持有量。<br />
        /// a1：仅为 0 时接受本次更新。<br />
        /// a2：神典石物品编号。<br />
        /// a3：当前持有数量。
        /// </summary>
        SetLegacyTomestoneBalance = 0x017F,

        /// <summary>
        /// 更新采集点配置、采集许可、次数和加成。<br />
        /// a1：采集事件短编号。<br />
        /// a2：GatheringPointBase 行号。<br />
        /// a3：低 8 位为采集等级，高 16 位表示是否已取得该采集点要求的服务器许可。<br />
        /// a4：剩余次数。<br />
        /// a5：总次数。<br />
        /// a6：高、低 16 位依次为第一、第二项 GatheringPointBonus 行号。
        /// </summary>
        ReplaceGatheringPointDetails = 0x0180,

        /// <summary>
        /// 设置多人坐骑乘客。<br />
        /// a1：乘客槽索引 0–6。<br />
        /// a2：乘客 EntityId。
        /// </summary>
        SetMountPassenger = 0x0190,

        /// <summary>
        /// 清除转移中的乘客记录。<br />
        /// a1：乘客槽索引 0–6。<br />
        /// a2：预期乘客 EntityId。
        /// </summary>
        ClearMountPassengerSnapshot = 0x0191,

        /// <summary>
        /// 播放角色动作时间轴。<br />
        /// a1：ActionTimeline 行号。
        /// </summary>
        PlayActionTimeline = 0x0197,

        /// <summary>
        /// 处理区域边界预请求应答。<br />
        /// a1：0 允许继续跨区，1 按当前状态恢复或清除临时位置控制，其他值中止并清除切区状态。<br />
        /// a2：获准时随边界预请求回传的附加值。
        /// </summary>
        ExitRangeResponse0198 = 0x0198,

        /// <summary>
        /// 设置事件物件或住宅事件物件的共享组时间轴状态。<br />
        /// a1：共享组时间轴状态值。<br />
        /// a2：未使用。<br />
        /// a3：是否改用 a4 查找对象，默认按包头 EntityId 查找。<br />
        /// a4：按布局查找时使用的 LayoutId。
        /// </summary>
        EObjSetState = 0x0199,

        /// <summary>
        /// 播放事件物件或住宅事件物件的共享组时间轴。<br />
        /// a1：共享组内索引 0–15，经 TimelineIndices 映射到时间轴。<br />
        /// a2：开始播放后快进的毫秒数，按每秒 30 帧换算。<br />
        /// a3：是否在特定事件状态下抑制播放。
        /// </summary>
        PlayEventObjectTimeline = 0x019A,

        /// <summary>停止角色及附属对象动作。</summary>
        StopActorTimeline = 0x019B,

        /// <summary>
        /// 播放角色动作时间轴。<br />
        /// a1：ActionTimeline 行号。
        /// </summary>
        PlayCharacterTimeline = 0x019C,

        /// <summary>
        /// 播放包头 EntityId 指定的事件物件动画。<br />
        /// a1：动画编号。<br />
        /// a2：动画状态。
        /// </summary>
        EObjAnimation = 0x019D,

        /// <summary>
        /// 控制角色显示与渐显。<br />
        /// a1：是否显示。<br />
        /// a2：显示时的渐变时长，单位 0.1 秒。
        /// </summary>
        SetRenderVisibility = 0x019E,

        /// <summary>设置角色特殊隐藏。</summary>
        SuppressActorRendering = 0x019F,

        /// <summary>
        /// 设置事件对象参数。<br />
        /// a1：附加参数，含义随对象种类变化。
        /// </summary>
        SetEventObjectArgument = 0x01A0,

        /// <summary>
        /// 设置角色 OwnerId 并调整伙伴对象子类型。<br />
        /// a1：OwnerId，0xE0000000 表示无效对象。
        /// </summary>
        SetCompanionOwnerId = 0x01A1,

        /// <summary>
        /// 播放指定事件物件的动画。<br />
        /// a1：动画编号。<br />
        /// a2：动画状态。<br />
        /// a3：事件物件的 EntityId，替代包头实体。
        /// </summary>
        EObjAnimationByOtherId = 0x01A2,

        /// <summary>
        /// 播放指定事件对象的时间轴。<br />
        /// a1：SharedGroup 本地时间轴索引 0–15，经 TimelineIndices 映射。<br />
        /// a2：动作快进时间，单位毫秒。<br />
        /// a3：是否检查事件场景状态，检查结果为 1 时抑制动作。<br />
        /// a4：事件对象 EntityId，替代包头实体。
        /// </summary>
        PlayOtherEventObjectTimeline = 0x01A3,

        /// <summary>
        /// 停止事件对象时间轴。<br />
        /// a1：要停止的时间轴索引。
        /// </summary>
        StopEventObjectTimeline = 0x01A4,

        /// <summary>
        /// 停止指定事件对象时间轴。<br />
        /// a1：要停止的时间轴索引。<br />
        /// a3：事件对象 EntityId，替代包头实体。
        /// </summary>
        StopOtherEventObjectTimeline = 0x01A5,

        /// <summary>
        /// 设置角色称号。<br />
        /// a1：Title 行号。
        /// </summary>
        SetTitle = 0x01F4,

        /// <summary>
        /// 将指定称号标记为已解锁。<br />
        /// a1：Title 行号。
        /// </summary>
        UnlockTitle = 0x01F5,

        /// <summary>
        /// 设置或取消目标标记。设置时先从其他槽移除同一目标。<br />
        /// a1：标记槽下标。<br />
        /// a2：操作者 EntityId，0xE0000000 跳过操作者提示。<br />
        /// targetId：被标记对象的 GameObjectId，0xE0000000 表示清除该槽的标记。
        /// </summary>
        SetTargetSign = 0x01F6,

        /// <summary>
        /// 设置仇恨字母标记的实体映射。<br />
        /// a1：字母槽索引。<br />
        /// a2：该槽 EntityId。
        /// </summary>
        SetHateLetter = 0x01F7,

        /// <summary>
        /// 更新角色在线状态图标。<br />
        /// a1： OnlineStatus 行号，例如 0x0F 为观看过场动画，0x2B 为执行任务中。<br />
        /// 小队成员的过场标志由 0x0207 单独更新。
        /// </summary>
        SetStatusIcon = 0x01F8,

        /// <summary>
        /// 更新极限技量表与提示音。<br />
        /// a1：量表段数。<br />
        /// a2：当前累计量。<br />
        /// a3：每段所需的量。<br />
        /// a4：量表增长提示音。0 无附加提示，1 播放 68，其他值播放 69。立即同步时清除。<br />
        /// a5：是否为 PvP。
        /// </summary>
        LimitBreakGauge = 0x01F9,

        /// <summary>显示队长在其他区域、无法设置目标标记的提示 1292。</summary>
        TargetSignLeaderElsewhere = 0x01FA,

        /// <summary>
        /// 设置返回点水晶。<br />
        /// a1：返回点的 Aetheryte 行号。
        /// </summary>
        SetHomepoint = 0x01FB,

        /// <summary>
        /// 设置偏好传送水晶槽。<br />
        /// a1：偏好槽索引 0–3。<br />
        /// a2： Aetheryte 行号。
        /// </summary>
        SetFavorite = 0x01FC,

        /// <summary>
        /// 设置以太之光解锁状态。<br />
        /// a1：Aetheryte 行号，范围 0–239。<br />
        /// a2：是否解锁。
        /// </summary>
        SetAetheryteUnlocked = 0x01FD,

        /// <summary>
        /// 更新陆行鸟运输站的解锁标记并通知事件系统。<br />
        /// a1：解锁位索引 0–95。<br />
        /// a2：是否已解锁。
        /// </summary>
        SetChocoboTaxiUnlock = 0x01FE,

        /// <summary>
        /// 开始更新地图事件。<br />
        /// a1：地图标记组刷新掩码。<br />
        /// bit0: 任务<br />
        /// bit1: 理符<br />
        /// bit2: 行会令<br />
        /// bit3: 九宫幻卡<br />
        /// bit4: 自定义对话<br />
        /// bit5: 事件上下文。
        /// </summary>
        BeginMapUpdate = 0x01FF,

        /// <summary>提交地图事件更新。</summary>
        CommitMapEventUpdate = 0x0200,

        /// <summary>
        /// 同步收藏柜存取结果和收藏标记。<br />
        /// a1：结果码，超出 0–6 时忽略。<br />
        /// 0: 成功<br />
        /// 1: 耐久度不足 100%<br />
        /// 2: 已收藏<br />
        /// 3: 正在装备<br />
        /// 4: 已持有相同的珍稀物品<br />
        /// 5: 背包已满<br />
        /// 6: 重置窗口状态，无专属提示，具体原因待确认。<br />
        /// a2：Cabinet 行号。大于 0x13B7 或超出位图范围时仅更新窗口。<br />
        /// a3：物品是否已收藏。存取失败时也按此值更新。<br />
        /// 取出窗口仅对结果 4、5 显示错误提示。搜索中会按原关键词重新搜索并提示结果。
        /// </summary>
        ArmoireResult = 0x0201,

        /// <summary>
        /// 接收指定成就当前进度。<br />
        /// a1：Achievement 行号。<br />
        /// a2：当前进度。<br />
        /// a3：最大进度。
        /// </summary>
        AchievementProgress = 0x0202,

        /// <summary>
        /// 标记成就完成并提示。<br />
        /// a1：Achievement 行号。
        /// </summary>
        AchievementPopup = 0x0203,

        /// <summary>
        /// 设置过场动画观看记录。<br />
        /// a1：CutsceneWorkIndex.WorkIndex，范围 0–1471。<br />
        /// a2：是否已观看。
        /// </summary>
        SetCutsceneFlag = 0x0204,

        /// <summary>
        /// 为包头指定的角色显示日志，角色不存在时忽略。<br />
        /// a1：LogMessage 行号。<br />
        /// a2–a6：依次为五个模板参数。
        /// </summary>
        LogMsg = 0x0205,

        /// <summary>
        /// 显示附近角色成就获得消息。<br />
        /// a1：Achievement 行号。
        /// </summary>
        AchievementMsg = 0x0206,

        /// <summary>
        /// 更新实况或回放中小队成员的过场动画标志。<br />
        /// a1：小队成员的 EntityId。<br />
        /// a2：bit1 表示是否正在观看过场动画。
        /// </summary>
        SetCutsceneFlags = 0x0207,

        /// <summary>
        /// 同步友好部族声望。<br />
        /// a1：部族编号 1–20。<br />
        /// a2：bits0–6 为声望等级，bit7 表示当天已升级。<br />
        /// a3：声望值。
        /// </summary>
        SetTribalReputation = 0x0208,

        /// <summary>
        /// 更新本机装备品级并通知界面。<br />
        /// a1：装备品级。
        /// </summary>
        SetItemLevel = 0x0209,

        /// <summary>
        /// 清空挑战笔记的完成记录、状态和页签并刷新界面。
        /// </summary>
        ClearChallengeLog = 0x020A,

        /// <summary>
        /// 标记挑战笔记条目完成并提示。<br />
        /// a1：ContentsNote 条目编号。<br />
        /// a2、a3：分别为第一、第二类奖励的数量，仅在对应奖励存在时使用。
        /// </summary>
        ChallengeEntryCompleteMsg = 0x020B,

        /// <summary>
        /// 显示挑战笔记解锁提示，窗口已打开时刷新列表。<br />
        /// a1：是否开放新内容。非零提示「开放了新的内容」（3781），0 提示「追加了新的项目」（3782）。
        /// </summary>
        ChallengeEntryUnlockMsg = 0x020C,

        /// <summary>
        /// 更新挑战笔记当前页的进度，按 ContentsNote 的要求限制每项进度上限。<br />
        /// a1：分类编号，仅与当前页签相同时应用。<br />
        /// a2–a6：依次为前五项进度。分类 12 的所有项目均使用 a2。
        /// </summary>
        SetChallengeLogProgress = 0x020D,

        /// <summary>
        /// 设置免费传送目的地。<br />
        /// a1：槽位索引 0–2。<br />
        /// a2： Aetheryte 行号。
        /// </summary>
        SetFreeTeleportDestination = 0x020E,

        /// <summary>
        /// 以本机角色为来源显示日志。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：目标 EntityId。找不到场景角色时依次尝试小队成员资料和备用名称。<br />
        /// a3–a6：按模板顺序传入的四个数值，例如获得物品或金碟币时，a3 分别为物品编号或金碟币数量。
        /// </summary>
        ShowSourceTargetMessage = 0x020F,

        /// <summary>
        /// 以本机角色为来源显示日志。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：目标 EntityId。找不到场景角色时依次尝试小队成员资料和备用名称。<br />
        /// a3–a6：按模板顺序传入的四个数值，例如金碟小游戏的奖励数量在 a3。
        /// </summary>
        ShowLocalSourceTargetMessage = 0x0210,

        /// <summary>提示免费试玩持有金币达到上限，丢弃超额金币。</summary>
        GilTrailMsg = 0x0211,

        /// <summary>清空角色的部队标签，移除队徽显示并刷新关联特效。</summary>
        ClearFreeCompanyTag = 0x0212,

        /// <summary>小游戏界面的空回调。</summary>
        MinigameNoOperation = 0x0213,

        /// <summary>
        /// 显示角色飘字。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：飘字参数 value3，含义取决于模板。
        /// </summary>
        ShowActorScreenLog = 0x0214,

        /// <summary>
        /// 显示五参数通用日志。<br />
        /// a1：LogMessage 行号。<br />
        /// a2–a6：依次为五个文本数值参数。
        /// </summary>
        ShowFiveParameterMessage = 0x0215,

        /// <summary>请求刷新已存在的回归者对话框。</summary>
        RefreshReturnerUi = 0x0216,

        /// <summary>保存邀请来源并请求加入新人频道，已加入时刷新频道资料。</summary>
        NoviceChannelInvitationResponse = 0x0217,

        /// <summary>
        /// 处理回归者对话框应答。<br />
        /// a1：结果码。仅为 0 时请求加入新人频道，已加入时刷新频道资料。
        /// </summary>
        ReturnerNoviceChannelResponse = 0x0218,

        /// <summary>
        /// 清除匹配的焦点目标。<br />
        /// a1：焦点目标的 EntityId。
        /// </summary>
        ClearFocusTarget = 0x0219,

        /// <summary>
        /// 成就「接近达成！」列表为空，清空对应结果槽并标记已加载。<br />
        /// a1：结果槽，0 用于登录通知，1 用于成就界面的「接近达成！」页。
        /// </summary>
        NearAchievementEmptyResponse = 0x021A,

        /// <summary>
        /// 清除一个或全部称号的解锁标记。<br />
        /// a1：称号索引。0–893 清除指定称号，894 清除全部称号。
        /// </summary>
        LockTitle = 0x021B,

        /// <summary>
        /// 仅向本机角色显示教程提示。<br />
        /// a1：HowTo 行号。
        /// </summary>
        ShowHowTo = 0x021C,

        /// <summary>
        /// 显示讨伐笔记解锁提示 1011。<br />
        /// a1：ClassJob 行号。<br />
        /// a2：显示等级。
        /// </summary>
        HuntingLogRankUnlock = 0x021D,

        /// <summary>
        /// 讨伐笔记目标击杀计数更新提示。<br />
        /// a1：MonsterNote 行号。<br />
        /// a2：该行目标索引。<br />
        /// a3：新的击杀计数。
        /// </summary>
        HuntingLogEntryUpdate = 0x021E,

        /// <summary>
        /// 显示讨伐笔记条目完成提示。<br />
        /// a1：MonsterNote 行号。职业条目为 ClassJobId × 10000 + 条目序号，军队条目为 GrandCompanyId × 1000000 + 条目序号。<br />
        /// a2：完成横幅图标的编号偏移。职业图标为 62100 + a2，军队图标为 60870 + a2，军队条目中 a2 为 0 时不显示图标。
        /// </summary>
        HuntingLogSectionFinish = 0x021F,

        /// <summary>
        /// 显示讨伐笔记等级完成提示。<br />
        /// a1：<br />
        /// 0: 剑术师<br />
        /// 1: 格斗家<br />
        /// 2: 斧术师<br />
        /// 3: 枪术师<br />
        /// 4: 弓箭手<br />
        /// 5: 幻术师<br />
        /// 6: 咒术师<br />
        /// 7: 秘术师<br />
        /// 8: 黑涡团<br />
        /// 9: 双蛇党<br />
        /// 10: 恒辉队<br />
        /// 11: 双剑师。<br />
        /// a2：已完成的等级索引，从 0 开始，显示等级为 a2 + 1。
        /// </summary>
        HuntingLogRankFinish = 0x0220,

        /// <summary>
        /// 向本机角色提示所属军队讨伐笔记的等级解锁并刷新界面。<br />
        /// a1：GrandCompany 行号。<br />
        /// a2：新解锁的讨伐笔记等级。
        /// </summary>
        LocalHuntingLogUnlockMessage = 0x0221,

        /// <summary>清除古武器与文书编号、怪物击杀数及任务完成标记，刷新关联显示。</summary>
        ClearZodiacBook = 0x0226,

        /// <summary>
        /// 切换黄道十二文书，清除怪物击杀数和任务完成标记。<br />
        /// a1：古武器编号 RelicId。<br />
        /// a2：文书编号 RelicNoteId。
        /// </summary>
        SetZodiacBook = 0x0227,

        /// <summary>
        /// 更新黄道十二文书指定怪物的击杀进度。<br />
        /// a1：怪物条目索引 0–9。<br />
        /// a2：当前击杀数。
        /// </summary>
        SetZodiacBookKills = 0x0228,

        /// <summary>
        /// 更新黄道十二文书的一项任务进度。<br />
        /// a1：任务完成标记的位索引 0–15。<br />
        /// a2：该任务是否已完成。<br />
        /// a3：刷新原因。为 2 且任务完成时额外处理前四项副本目标。
        /// </summary>
        SetZodiacBookTaskCompleted = 0x0229,

        /// <summary>
        /// 按当前装备查找物品和五个魔晶石槽均匹配的套装条目，更新指定槽位。<br />
        /// a1：基础 ItemId，按装备栏顺序取首个匹配的物品。<br />
        /// a2：魔晶石槽索引。<br />
        /// a3：Materia 行号。<br />
        /// a4：魔晶石等级增量。
        /// </summary>
        SetGearsetMateria = 0x022B,

        /// <summary>设置装备套装数量上限（待确认）。</summary>
        SetMaxGearSets = 0x0230,

        /// <summary>
        /// 更新当前选中雇员的探险任务。<br />
        /// a1：探险任务编号。<br />
        /// a2：任务结束时间 VentureComplete。
        /// </summary>
        SetRetainerVenture = 0x023A,

        /// <summary>
        /// 更新当前选中雇员的职业与等级。<br />
        /// a1： ClassJob 行号。<br />
        /// a2：等级。
        /// </summary>
        SetRetainerJobLevel = 0x023B,

        /// <summary>
        /// 逐级显示雇员升级提示和特效，更新场景角色等级。<br />
        /// a1：新等级。<br />
        /// a2：原等级。
        /// </summary>
        RetainerLevelUp = 0x023C,

        /// <summary>
        /// 同步雇员探险教程进度。<br />
        /// a1：教程进度标志。<br />
        /// bits0–3: 依次为介绍、重置说明、已设职业、已设主手<br />
        /// bits4–7: 依次为战斗、采矿、园艺、捕鱼说明<br />
        /// bit8、bit9: 分别为已接受、已完成探险<br />
        /// bits10–12: 依次为探索、投影、染色说明<br />
        /// bits13–15: 未关联教程。
        /// </summary>
        SetVentureTutorialFlags = 0x023D,

        /// <summary>
        /// 更新当前雇员的探险完成问候和特职提示。<br />
        /// a1：RetainerFlags。<br />
        /// bit0: 召唤时以普通问候替代探险完成问候，不影响结算对白<br />
        /// bit1: 不再提示新增「设置雇员特职」菜单项。仅当玩家有 50 级以上特职且雇员为 30 级以上基础战斗职业时才提示<br />
        /// 其余位用途待确认。
        /// </summary>
        SetRetainerDialogueFlags = 0x023E,

        /// <summary>
        /// 更新当前选中雇员已结束但暂缓结算的探险任务。<br />
        /// a1： RetainerTask 行号，0 表示没有暂缓结算的任务。
        /// </summary>
        SetRetainerPendingVenture = 0x023F,

        /// <summary>用当前雇员名称显示手机应用探险获得经验的提示，不携带经验数值。</summary>
        RetainerAppExperience = 0x0240,

        /// <summary>
        /// 领取通缉令并更新可领取编号。日常通缉令仅在持有编号改变时清空该组五项击杀进度，精英通缉令每次领取都清空。<br />
        /// a1：通缉令类型索引 0–21。<br />
        /// a2：组内编号，从 1 起算。
        /// </summary>
        SetHuntBill = 0x0244,

        /// <summary>
        /// 仅清除指定通缉令的持有标记，保留持有编号和击杀进度，刷新狩猎记录。<br />
        /// a1：通缉令类型索引 0–21。
        /// </summary>
        ClearHuntBill = 0x0245,

        /// <summary>
        /// 按保存的持有编号更新目标击杀进度。编号为 0 时忽略，不检查持有标记。<br />
        /// a1：通缉令类型索引 0–21。<br />
        /// a2：目标索引 0–4，对应 MobHuntOrder 子行。主行号为该组 OrderStart 加持有编号减 1。<br />
        /// a3：当前击杀数，超过 MobHuntOrder 要求数量时忽略。
        /// </summary>
        SetHuntKillCount = 0x0246,

        /// <summary>
        /// 更新可领取编号，不改变持有编号或持有标记。<br />
        /// a1：通缉令类型索引 0–21。<br />
        /// a2：组内可领取编号。仅精英通缉令（MobHuntOrderType.Type 为 2）清空该组五项击杀进度。
        /// </summary>
        SetAvailableHuntBill = 0x0247,

        /// <summary>
        /// 同步周常副本进度。大型任务搜索窗口已打开时关闭窗口并提示重新打开。<br />
        /// a1：进度值，按层数门槛比较。西格玛零式各层的门槛依次为 0、10、20、30。
        /// </summary>
        SetWeeklyLockout = 0x0256,

        /// <summary>
        /// 显示带来源和目标的三参数日志。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：来源 BattleChara 的 EntityId。<br />
        /// a3：目标 BattleChara 的 EntityId。<br />
        /// a4–a6：依次为三个文本数值参数。
        /// </summary>
        ShowSourceTargetThreeParameterMessage = 0x0257,

        /// <summary>
        /// 更新成就完成标记和进度。<br />
        /// a1：成就编号。<br />
        /// a2：是否标记为已完成。否时只更新进度，保留原完成状态。<br />
        /// a3：当前进度。<br />
        /// a4：目标进度。
        /// </summary>
        SetAchievementState = 0x0258,

        /// <summary>
        /// 控制指定对象的显示和动作。<br />
        /// a1：目标 EntityId，0xE0000000 时忽略。<br />
        /// a2：子命令。<br />
        /// 1: 渐隐<br />
        /// 2: 以目标自身为来源和目标播放特效，再渐隐<br />
        /// 3: 播放角色动作时间轴<br />
        /// 4: 重置时间轴<br />
        /// 5: 播放游戏对象时间轴。<br />
        /// a3：子命令 2 的 VFX 行号、3 的 ActionTimeline 行号或 5 的时间轴参数。<br />
        /// a4：子命令 1、2 的渐隐时长，单位为 0.01 秒。
        /// </summary>
        ActorVisualControl = 0x025F,

        /// <summary>
        /// 同步角色装备显示和收纳设置。<br />
        /// a1：设置标志。<br />
        /// bit0: 隐藏头部装备<br />
        /// bit1: 隐藏武器<br />
        /// bit2: 隐藏传承纹身<br />
        /// bit3: 角色设置页的自定义设置槽 302，重置时清除，具体用途待确认<br />
        /// bit4: 获得装备时自动收纳到兵装库中<br />
        /// bit5: 制作所得的装备收纳到物品栏中<br />
        /// bit6: 开合面罩<br />
        /// bit7: 隐藏维埃拉族耳朵。
        /// </summary>
        SetCharaGearParamUI = 0x0260,

        /// <summary>切换场景线框渲染。</summary>
        ToggleWireframeRendering = 0x0261,

        /// <summary>
        /// 在两个实体间播放特效。<br />
        /// a1：VFX 行号。<br />
        /// a2：来源 EntityId，0xE0000000 表示无来源。<br />
        /// a3：目标 EntityId，0xE0000000 表示无目标。
        /// </summary>
        PlayVfxBetweenActors = 0x0262,

        /// <summary>
        /// 角色渐隐或隐藏。<br />
        /// a1：淡出时间，单位为 0.1 秒，0 立即隐藏。
        /// </summary>
        HideActor = 0x0263,

        /// <summary>重置角色动作与武器状态。</summary>
        ResetActorPresentation = 0x0264,

        /// <summary>
        /// 动作被拒绝，取消匹配动作并校正冷却。<br />
        /// a1：战斗日志错误提示的 LogMessage 行号。<br />
        /// a2：ActionType。<br />
        /// a3：动作 ID。<br />
        /// a4、a5：分别为冷却已过时间和总时长，单位为 0.01 秒。两者均为 0 时重置冷却。<br />
        /// a6：动作来源序列号 CastInfo.SourceSequence，非 0 且匹配当前值时取消施法表现。
        /// </summary>
        ActionRejected = 0x02BC,

        /// <summary>
        /// 显示不带来源、目标或额外数值参数的战斗日志。<br />
        /// a1：LogMessage 行号。
        /// </summary>
        ShowBattleLog = 0x02BD,

        /// <summary>
        /// 处理位移或传送请求失败、取消。<br />
        /// a1：移动请求模式。4 传送，5 接受复活，7 返回，8 返回复活点，20 住宅传送，26 对应 WarpType.Dive，6、23 的用途待确认。<br />
        /// a2：是否跳过时间轴处理和常规位置回滚。跳过时模式 3 仍清除本机临时位置控制标志。<br />
        /// 未跳过时检查角色及其坐骑、配饰的动作。模式 7 匹配返回动作 163，模式 4、6、23 匹配传送动作 164。<br />
        /// 收尾时模式 4、7、20 清理预加载布局，模式 5、8 清理复活状态，均不受 a2 影响。实际回滚位置时也会卸载预加载布局。<br />
        /// a3：失败原因。<br />
        /// 2: 目的地区域暂停进入<br />
        /// 3: 不提示，继续收尾<br />
        /// 4: 无法移动到下一区域<br />
        /// 5: 立即返回，不执行收尾<br />
        /// 6、8: 显示 a4 指定的消息<br />
        /// 7: 主线任务条件不满足<br />
        /// 其他值: 无法离开区域。<br />
        /// a4：原因 6、8 使用的 LogMessage 行号。
        /// </summary>
        WarpRequestFailed = 0x02BE,

        /// <summary>通知查看装备请求失败，结束等待并更新失败界面。</summary>
        ExamineError = 0x02BF,

        /// <summary>中层屏幕过渡。</summary>
        FadeMiddle = 0x02C0,

        /// <summary>
        /// 显示三参数通用日志。<br />
        /// a1：LogMessage 行号。<br />
        /// a2–a4：依次为三个文本数值参数。
        /// </summary>
        ShowThreeParameterMessage = 0x02C1,

        /// <summary>
        /// 提示物品或技能使用失败。<br />
        /// a1：ActionType。2 显示提示 539，其他值显示提示 613。<br />
        /// a2：该类型对应的资源 ID。
        /// </summary>
        ActionUseFailed = 0x02C2,

        /// <summary>提示召唤搭档失败且已消耗基萨尔野菜。</summary>
        BuddySummonFailed = 0x02C3,

        /// <summary>
        /// 显示指定角色的单参数日志。<br />
        /// a1：来源 BattleChara 的 EntityId。<br />
        /// a2：LogMessage 行号。<br />
        /// a3：文本数值参数。
        /// </summary>
        ShowActorNumberMessage = 0x02C4,

        /// <summary>
        /// 根据当前生效的条件与操作权限，按条件优先级选择拒绝提示。<br />
        /// a1：Permission 行号。
        /// </summary>
        ShowPermissionDenied = 0x02C5,

        /// <summary>
        /// 设置可用的装备套装数量上限（旧版，现固定为 100）。<br />
        /// a1：装备套装数量上限。
        /// </summary>
        SetMaxGearSetsSapphire = 0x0320,

        /// <summary>
        /// 按各装备槽的切换结果提示并更新套装状态。<br />
        /// a1：从 0 开始的套装索引，100 表示恢复原装备，254 表示最强装备。
        /// </summary>
        GearSetEquipMsg = 0x0321,

        /// <summary>
        /// 标记套装切换时出错的装备槽，槽索引为 0 时结算并提示。<br />
        /// a1：从 0 开始的套装索引，100 表示恢复原装备，254 表示最强装备。<br />
        /// a2：出错的装备槽索引。<br />
        /// a3：LogMessage 行号。<br />
        /// a4：消息的首个数值参数，含义由消息模板决定。
        /// </summary>
        GearsetSlotError = 0x0322,

        /// <summary>
        /// 切换套装或恢复装备时提示兵装库已满。<br />
        /// a1：从 0 开始的套装索引，100 表示恢复原样，254 表示最强装备。
        /// </summary>
        GearsetArmouryFull = 0x0323,

        /// <summary>仅在目标为本机角色时刷新套装资料。</summary>
        RefreshGearsets = 0x0324,

        /// <summary>套装肖像预览应答。</summary>
        GearsetPortraitResponse = 0x0325,

        /// <summary>重置三个阵营的 PvP 经验、等级和 0x0354 子命令 0–2 的统计。</summary>
        ResetPvpProfile = 0x0352,

        /// <summary>
        /// 更新指定阵营的 PvP 经验和等级，提示经验变化和升级。<br />
        /// a1：阵营索引，0 黑涡团、1 双蛇党、2 恒辉队。<br />
        /// a2、a3：原累计经验、新累计经验。<br />
        /// a4、a5：原对战等级、新对战等级。
        /// </summary>
        SetPvpExperience = 0x0353,

        /// <summary>
        /// 同步 PvP 统计和系列赛资料。<br />
        /// a1：子命令。<br />
        /// 0: a2 为每周清零的统计值，可能是每周 PvP 点数。<br />
        /// 1、2: 可能分别为 PvP 场次和胜场，a2 为累计值，a3 为本周值。0–2 的统计口径待确认。<br />
        /// 3: 清零 0–2、纷争前线和烈羽争锋的本周统计。<br />
        /// 4、5: a2 分别为纷争前线累计场数、本周场数。<br />
        /// 6、7: a2 为名次索引 0–2，a3 分别为该名次的累计次数、本周次数。<br />
        /// 8: a2–a5 依次为烈羽争锋累计场数、累计胜场、本周场数、本周胜场。<br />
        /// 9: a2 从高到低四个字节依次为本期达到等级、本期已领奖等级、上期达到等级、上期已领奖等级。<br />
        /// a3 高、低 16 位分别为本期系列经验和本次获得经验。<br />
        /// a4 从高到低前三个字节依次为系列编号、额外等级起算基准、是否显示经验和升级提示。<br />
        /// 10: a2 为是否跳过上赛季段位奖励未领取的自动提醒，与 0x064A 子类型 8、9 共用。
        /// </summary>
        PvpProfileControl = 0x0354,

        /// <summary>
        /// 更新当前职业的 PvP 可选技能。<br />
        /// a1：对应职业组的 PvPSelectAction 子行号，0 表示清除选择。
        /// </summary>
        SetPvpOptionalAction = 0x0355,

        /// <summary>
        /// 显示 PvP 货币奖励或持有量上限提示。<br />
        /// a1：货币的 ItemId。<br />
        /// a2：是否显示奖励提示及相关教程。<br />
        /// a3：原持有量。<br />
        /// a4：新持有量。与原值相同时提示已达上限，否则显示差额。<br />
        /// a5：获得奖励时附加显示的百分比，0 时省略。
        /// </summary>
        PvpCurrencyMessage = 0x0356,

        /// <summary>
        /// 同步指定阵营的 PvP 资料，不显示经验和升级提示。<br />
        /// a1：阵营索引，0 黑涡团、1 双蛇党、2 恒辉队。<br />
        /// a2：累计经验。<br />
        /// a3：对战等级。
        /// </summary>
        SetFactionPvpProgress = 0x0357,

        /// <summary>
        /// 更新复活倒计时与战章，观战时仅使用 a1–a3。<br />
        /// a1：角色 EntityId。<br />
        /// a2：剩余复活倒计时（0.1 秒）。<br />
        /// a3：允许复活的剩余时间阈值（0.1 秒）。<br />
        /// a4、a5：群狼盛宴中掉落战章前、后的持有量。
        /// </summary>
        SetRespawnState = 0x0358,

        /// <summary>
        /// 更新 PvP 系列赛进度或提示领奖失败。<br />
        /// a1：子命令。0、1 更新进度，3、4 提示领奖失败，其他值仅刷新界面。<br />
        /// a2：更新进度时是否为上期系列赛。<br />
        /// a3：更新时为已达等级，领奖失败时为错误码。25 表示数量达到上限或背包已满，28 表示已持有同一珍稀物品。<br />
        /// a4：更新时为已领奖的最高等级，子命令 3 且错误码为 25 时为提示物品的 ItemId。
        /// </summary>
        SetPvpSeriesRewardProgress = 0x0359,

        /// <summary>
        /// 请求执行内部命令 1003，具体用途待确认。<br />
        /// a1：命令的第一个参数，其余参数为 0。
        /// </summary>
        InternalCommand1003 = 0x0384,

        /// <summary>
        /// 目标战斗角色存在时更新炮台弹药槽，无需处于炮台模式。<br />
        /// a1：槽索引 0–3。<br />
        /// a2：弹药值，0 表示无弹药，1–255 均表示可用。是否为剩余发数待确认。<br />
        /// Ballista.Bullet 为 1 时不检查弹药，2 要求任一槽可用，4–7 分别检查槽 0–3。检查失败时提示 652。<br />
        /// 技能 1437 在 Ballista 第 2、3 行分别用模式 1、2。第 6 行的炮击不检查弹药，雷弹、粘着弹分别检查槽 1、2。槽 0、3 仅参与模式 2 的检查。
        /// </summary>
        SetBallistaAmmunition = 0x0385,

        /// <summary>
        /// 在拍照、过场等事件结束后应用场景节庆活动。<br />
        /// a1–a8：各对应一项 Festival，低 16 位为编号，高 16 位为阶段。
        /// </summary>
        SetFestival = 0x0386,

        /// <summary>
        /// 更新坐骑解锁状态。<br />
        /// a1：坐骑解锁位索引（Mount.Order），范围为 0–359。<br />
        /// a2：是否解锁。新坐骑加入未查看列表，撤销时从收藏中移除。<br />
        /// a3：Mount 行号，首次获得时显示 LogMessage 610。
        /// </summary>
        SetMountBitmask = 0x0387,

        /// <summary>
        /// 提示已获得使用幻想药重新编辑外观的权限。<br />
        /// a1：是否针对雇员，否则提示玩家可重新编辑外观。
        /// </summary>
        AppearanceEditUnlocked = 0x0388,

        /// <summary>
        /// 提示炮台或设施不可用。<br />
        /// a1：错误类型 1–6，分别对应 LogMessage 647–652。
        /// </summary>
        BallistaUnavailableMessage = 0x0389,

        /// <summary>
        /// 更新本机角色获得的最优队员推荐累计数。<br />
        /// a1：当前累计数。
        /// </summary>
        SetCommendationCount = 0x038A,

        /// <summary>
        /// 更新周期序号。日常委托跨日检查使用第 1 个周期。<br />
        /// a1：CycleTime 行号 1–5，依次对应北京时间每日 23:00、每周二 16:00、每周五 17:00、每日 04:00、每日 15:00。<br />
        /// a2：周期序号，下次重置的 Unix 秒数为 FirstCycle + (序号 + 1) × Cycle。
        /// </summary>
        SetCycleTimes = 0x038B,

        /// <summary>
        /// 同步玩家身份、指导者资格与新人频道设置。<br />
        /// a1：标志组索引 0–2。<br />
        /// a2：整组标志，全局位编号为 8 × a1 加组内位编号。<br />
        /// bit0: 为 0 时视为新人。<br />
        /// bit1: 使用安全令牌登录。<br />
        /// bit2: 个人陆行鸟已寄养。<br />
        /// bit3、bit16: 战斗、生产采集指导者身份。<br />
        /// bit4、bit5: 曾成为指导者、具备指导者资格。<br />
        /// bit6: 非指导者的新人、回归者参加新人频道的许可。<br />
        /// bit7、bit9–11: 依次启用指导者、战斗、生产采集、对战指导者标识（OnlineStatus 27–30）。<br />
        /// bit8: 自动加入新人频道，关闭时不主动退出。<br />
        /// bit13: 回归者，关闭时清除在线状态 31。<br />
        /// bit14: 拒绝新人频道邀请。<br />
        /// bit15: 允许使用线下活动专用命令。<br />
        /// bit12、bit17–23: 含义待确认。<br />
        /// 开启 bit6 或 bit8 时，若不在跨界副本中且符合资格，则请求加入新人频道。<br />
        /// 两种指导者身份均失去时请求退出。失去新人或回归者身份后，若两者均不再具备，也会请求退出。
        /// </summary>
        SetPlayerFlags = 0x038C,

        /// <summary>
        /// 显示金碟游乐场奖励窗口。<br />
        /// a1：窗口类型。<br />
        /// a2：金碟币数量。<br />
        /// a3：附加奖励的 ItemId。<br />
        /// a4：附加奖励数量。
        /// </summary>
        ShowGoldSaucerReward = 0x038E,

        /// <summary>
        /// 设置幻卡大赛举办提示。<br />
        /// a1：卡片兑换员是否可显示大赛举办中的气泡。
        /// </summary>
        SetTournamentAnnouncement = 0x038F,

        /// <summary>
        /// 同步金碟周彩票的时间基准。<br />
        /// a1：WeeklyLotOffsetTime（秒），用于计算下次开奖时间。
        /// </summary>
        SetWeeklyLotteryTimeBase = 0x0390,

        /// <summary>播放界面提示音 20。</summary>
        PlayUiSound20 = 0x0391,

        /// <summary>
        /// 同步陆行鸟竞赛解锁标志。<br />
        /// a1：竞赛标志，其余位含义待确认。<br />
        /// bit1: 已完成竞赛教学，显示「分级竞赛」。<br />
        /// bit2: 跳过完成任务 66101 和竞赛教学后的回访对白（GoldSaucerTalk 310）。<br />
        /// bit5: 全部竞赛开放。<br />
        /// 「竞速挑战」仅在事件应答 16 含多个整数参数时显示，「竞赛教学」始终保留。
        /// </summary>
        SetChocoboRaceUnlockFlags = 0x0392,

        /// <summary>
        /// 下坐骑应答。<br />
        /// a1：请求序号。<br />
        /// a2：请求结果。0 表示成功，1 按骑乘状态提示权限限制，2 提示无法在跳跃或飞行中执行，其他值按一般失败处理。
        /// </summary>
        DismountResponse = 0x0393,

        /// <summary>
        /// 登记待处理事件。<br />
        /// a1：EventHandlerId，0 忽略。
        /// </summary>
        RegisterPendingEventHandler = 0x0394,

        /// <summary>客户端不处理此类别。</summary>
        Ignored0395 = 0x0395,

        /// <summary>
        /// 同步初学者学堂对话进度。<br />
        /// a1：bit0 表示已完成首次欢迎对话，bit1 表示已完成首次训练后的指导对话。
        /// </summary>
        SetHallOfNoviceProgress = 0x0396,

        /// <summary>
        /// 设置管弦乐谱解锁状态。<br />
        /// a1：OrchestrionRoll 编号。<br />
        /// a2：是否解锁，解锁时显示提示。<br />
        /// a3：解锁提示（LogMessage 3430）使用的 ItemId。
        /// </summary>
        SetOrchestrionRollUnlocked = 0x0397,

        /// <summary>
        /// 同步人造元灵第五阶段的主副手属性分配和成长点。各字节从低到高排列。<br />
        /// a1：每个字节取低 7 位，依次为主手前四项属性。<br />
        /// a2：每个字节取低 7 位，依次为主手第五项和副手前三项属性。bit31 表示是否允许确认当前方案。<br />
        /// a3：前两个字节的低 7 位分别为副手第四、五项属性，bits16–23 为可分配成长点。bit7、bit15 分别表示是否持有乌兰的笔记、元灵透镜。
        /// </summary>
        SetAnimaWeaponStats = 0x0398,

        /// <summary>
        /// 处理人造元灵培育应答。<br />
        /// a1：结果码。0、1 刷新，2 显示数量，3 培育成功，4、5 结束事件并关闭窗口，6 重新调整，7 触发结束回调。<br />
        /// a2：结果为 2 时使用的调整水晶砂数量。
        /// </summary>
        AnimaWeaponResult = 0x0399,

        /// <summary>
        /// 处理人造元灵材料交换窗口的应答。<br />
        /// a1：是否通知事件并关闭窗口。否则仅刷新已打开的窗口。
        /// </summary>
        AnimaMaterialExchangeResponse = 0x039A,

        /// <summary>
        /// 通知妖怪手表图鉴界面更新状态。<br />
        /// a1：功能编号，仅处理 39。<br />
        /// a2：是否开启。
        /// </summary>
        UpdateYoKaiWatch = 0x039B,

        /// <summary>
        /// 更新节庆活动阶段。<br />
        /// a1–a8：各对应一项活动，低 16 位为编号，高 16 位为阶段。
        /// </summary>
        SetFestivalProgress = 0x039C,

        /// <summary>
        /// 分发简单服务器请求的回调响应。<br />
        /// a1：callbackIndex。<br />
        /// a2：commandId。<br />
        /// a3–a6：依次为响应的四个参数，含义由 commandId 和请求决定。
        /// </summary>
        ServerRequestCallbackResponse = 0x039D,

        /// <summary>
        /// 同步人造元灵第七阶段的强化进度。<br />
        /// a1：bits0–13 为当前强化点，bit14 表示是否持有改良型元灵透镜。
        /// </summary>
        SetAnimaWeaponEnhancement = 0x039E,

        /// <summary>
        /// PvP 快捷发言。<br />
        /// a1：发言者 EntityId。<br />
        /// a2：QuickChat 行号。<br />
        /// a3、a4：快捷发言文本的第一、第二个参数。<br />
        /// 集中攻击（28）使用 a3 指定职业编号、a4 指定攻击目标 EntityId。停止集中攻击（29）清除目标。
        /// </summary>
        PvpQuickChat = 0x039F,

        /// <summary>
        /// 设置坐骑地面基础速度，仅对非默认 MoveControl 配置生效。<br />
        /// a1：整数速度值，0 保留默认值。
        /// </summary>
        SetMountSpeed = 0x03A0,

        /// <summary>
        /// 显示技能追加效果飘字。<br />
        /// a1：是否显示飘字。<br />
        /// a2：是否使用普通数字样式。带感叹号时还显示 LogMessage 3595。<br />
        /// a3、a4：带感叹号时使用的 ActionId 和 StatusId。<br />
        /// a5：有符号飘字数值，也用作日志的百分比数值。
        /// </summary>
        ShowActionEffectNumber = 0x03A1,

        /// <summary>
        /// 下坐骑。本机忽略坐标，远端角色在移动状态为 1–3 且通过移动检查时先校正位置。<br />
        /// a1–a3：压缩坐标 X、Y（高度）、Z。<br />
        /// a4：下坐骑标志，不影响上述坐标校正。<br />
        /// bit3: 跳过坐骑离开动作。<br />
        /// bit4: 跳过骑手落差探测。<br />
        /// bit5: 同时跳过上述两项及下坐骑音效。
        /// </summary>
        Dismount = 0x03A2,

        /// <summary>
        /// 副本回放开始应答。<br />
        /// a1：是否允许开始播放，仍在录制时无法开始。
        /// </summary>
        BeginReplayAck = 0x03A3,

        /// <summary>
        /// 副本回放结束应答，结束本地播放。<br />
        /// a1：是否使用 ZoneInitPacket 重新初始化区域。
        /// </summary>
        EndReplayAck = 0x03A4,

        /// <summary>
        /// 更新金碟游乐场报名资格。<br />
        /// a1：资格标志，其余位含义待确认。<br />
        /// bit0: 开放陆行鸟竞赛入口。此位或 0x04B6 的 bit0 置位均可启用「任务搜索器」主命令。<br />
        /// bit1: 已登记可参赛的竞赛陆行鸟。<br />
        /// bit2: 多玛方城战段位达到初段或更高。
        /// </summary>
        SetGoldSaucerEntryFlags = 0x03A5,

        /// <summary>
        /// 同步副本回放等级。<br />
        /// a1：等级。
        /// </summary>
        SetReplayLevel = 0x03A6,

        /// <summary>
        /// 同步指导者版本，变化时刷新推荐任务和任务搜索器。<br />
        /// a1：指导者版本。「随机任务：指导者任务」要求版本为 3 且拥有战斗指导者身份（0x038C 的 bit3）。
        /// </summary>
        SetMentorVersion = 0x03A7,

        /// <summary>提示资格更新期已结束，因未重新认证而失去指导者资格。</summary>
        MentorQualificationExpired = 0x03A8,

        /// <summary>
        /// 开始或结束合奏。<br />
        /// a1：是否开始合奏。
        /// </summary>
        PerformanceEnsembleControl = 0x03A9,

        /// <summary>
        /// 设置时尚配饰解锁状态，不立即装备。<br />
        /// a1：Ornament 行号。<br />
        /// a2：是否解锁。
        /// </summary>
        UnlockFashionAccessory = 0x03AA,

        /// <summary>
        /// 装备时尚配饰。<br />
        /// a1：OrnamentId，0 表示卸下。<br />
        /// a2：装配模式。0 常规，1 角色复制，2 请求保留姿态，3 初始资料，4 解除抑制后恢复并请求保留姿态。<br />
        /// 模式 0、1 参与收刀，模式 2、4 能否保留姿态取决于当前动作和表情类别。
        /// </summary>
        SetFashionAccessory = 0x03AC,

        /// <summary>
        /// 更新成就物品奖励的领取资格，与成就完成状态独立。<br />
        /// a1：资格位图的字节索引。<br />
        /// a2：该字节的资格标志，检查的位和所需值由 Achievement 表决定。
        /// </summary>
        SetAchievementRewardEligibility = 0x03AD,

        /// <summary>
        /// 更新肖像装饰套件的解锁标记，可另行提示获得物品。<br />
        /// a1：解锁索引 0–351。<br />
        /// a2：是否解锁。<br />
        /// a3：提示物品的 ItemId。非零时显示提示，与 a2 无关。
        /// </summary>
        UnlockPortraitDecoration = 0x03AE,

        /// <summary>
        /// 设置自动撑伞配饰，不立即装配。<br />
        /// a1：OrnamentId。
        /// </summary>
        SetUmbrellaAccessory = 0x03AF,

        /// <summary>
        /// 设置眼镜与面部配饰。<br />
        /// a1：眼镜槽索引，通常为 0。<br />
        /// a2：Glasses 行号。<br />
        /// a3：是否刷新本机界面。<br />
        /// a4：是否隐藏两个面部配饰槽，隐藏后保留槽内编号。
        /// </summary>
        SetFacewear = 0x03B0,

        /// <summary>
        /// 更新眼镜款式的解锁标记，解锁时显示提示。<br />
        /// a1：GlassesStyle 行号。<br />
        /// a2：是否解锁。
        /// </summary>
        UnlockFacewear = 0x03B1,

        /// <summary>
        /// 根据物品关联的 ItemAction 选择提示消息及模板参数。<br />
        /// a1：ItemId，0 时忽略。
        /// </summary>
        ShowItemActionMessage = 0x03B2,

        /// <summary>
        /// 向本机角色显示带采集力标签的飘字，不修改采集力。<br />
        /// a1：有符号飘字数值。<br />
        /// a2：正文的 Addon 行号。
        /// </summary>
        ShowCustomScreenLog = 0x03B3,

        /// <summary>仅在目标为本机角色时清空住宅外装编辑容器 2011 和编辑状态。</summary>
        ClearExteriorEditInventory = 0x03E8,

        /// <summary>
        /// 建房申请应答。<br />
        /// a1：OutdoorHouseUnit，0–59 为普通地块，0x80、0x81 为公寓分区。<br />
        /// a2：请求结果，0 表示成功，非零表示失败。
        /// </summary>
        HouseConstructionResponse = 0x03E9,

        /// <summary>
        /// 外部装潢申请应答。<br />
        /// a1：OutdoorHouseUnit，0–59 为普通地块，0x80、0x81 为公寓分区。<br />
        /// a2：请求结果，0 表示成功，非零表示失败。
        /// </summary>
        HousingExteriorResponse = 0x03EA,

        /// <summary>
        /// 室内装潢申请应答。<br />
        /// a1：0 尝试打开室内装潢界面，非零表示申请失败。
        /// </summary>
        HousingInteriorResponse = 0x03EB,

        /// <summary>
        /// 拆除申请通过且匹配当前请求时显示拆除确认框。<br />
        /// a1：室外地块编号，0–59 为普通地块，0x80、0x81 为公寓。<br />
        /// a2：请求结果，0 表示通过，非零表示失败。
        /// </summary>
        DemolishHouseResponse = 0x03EC,

        /// <summary>
        /// 清除匹配的建房预设选择。<br />
        /// a1：房屋预设选择标识。
        /// </summary>
        BuildPresetResponse = 0x03ED,

        /// <summary>
        /// 刷新室外地块状态和地图显示。<br />
        /// a1：bits0–7 为地块编号，bits8–15 为 PlotState，bits16–23 为 OwnerType。公寓编号 0x80、0x81 单独处理。
        /// </summary>
        SetHousingPlotState = 0x03EE,

        /// <summary>
        /// 移除庭具应答。<br />
        /// a1：bits0–7 为合并后的庭具槽号，bits16–23 为 OutdoorHouseUnit。<br />
        /// a2：请求结果，0 表示成功，非零时保留庭具。
        /// </summary>
        RemoveExteriorHousingItem = 0x03EF,

        /// <summary>仅在目标为本机角色时清空住宅内装编辑容器 2012 和编辑状态。</summary>
        ClearInteriorEditInventory = 0x03F0,

        /// <summary>
        /// 移除家具应答。<br />
        /// a1：场景物件槽索引。<br />
        /// a2：请求结果，0 表示成功，非零时保留家具。
        /// </summary>
        RemoveInteriorHousingItem = 0x03F1,

        /// <summary>
        /// 更新住宅、工房及相关家具的部队队徽图案，完整图案值为 0xFFFFFFFFFFFFFFFF 时清除。<br />
        /// a2：室外地块编号，0–59 为普通地块，0x80、0x81 为公寓。<br />
        /// a3：CrestData 高 32 位，含两种底纹配色。<br />
        /// a4：CrestData 低 32 位，含图案、底纹、盾形和图案颜色。
        /// </summary>
        SetHousingCrest = 0x03F2,

        /// <summary>
        /// 清理临时家具记录并恢复之前的布局模式。<br />
        /// a1：是否同时销毁临时布局实例。
        /// </summary>
        FinishTemporaryHousingLayout = 0x03F3,

        /// <summary>
        /// 处理当前室外地块的搭建结果。<br />
        /// a1：结果码。0 显示搭建成功横幅，非零时清除所选普通地块的临时外装。
        /// </summary>
        HouseConstructionResult = 0x03F4,

        /// <summary>
        /// 恢复家具位置和朝向。<br />
        /// a1：低 16 位为已布置物品的 InventoryType，室外使用 25001 或 25200，室内使用 25003–25014。bits16–23 为室外地块编号。<br />
        /// a2：容器内的家具槽号。
        /// </summary>
        RestoreHousingItemTransform = 0x03F5,

        /// <summary>
        /// 更新住宅对外开放状态并刷新地图。<br />
        /// a2：地块编号。<br />
        /// a3：是否对外开放。
        /// </summary>
        SetEstatePublicAccess = 0x03F6,

        /// <summary>
        /// 申请进入室内或室外家具布置模式的应答。<br />
        /// a1：0 表示申请通过，仍需满足本地条件才能打开布置界面，否则发送命令 1123（参数 1）。非零表示申请失败。
        /// </summary>
        FurniturePlacementResponse = 0x03F7,

        /// <summary>
        /// 控制部队住房设置菜单能否重新打开。<br />
        /// a1：是否允许重开。之前处于抑制状态时，恢复允许只解除抑制，不立即重开。
        /// </summary>
        ReopenHousingSettings = 0x03F8,

        /// <summary>
        /// 确认家具当前位置和朝向，包内不携带坐标。<br />
        /// a1：低 16 位为已布置家具的 InventoryType，bits16–23 为室外 HouseUnit，室内忽略此字段。<br />
        /// a2：容器内的家具槽号。
        /// </summary>
        HousingItemMoveConfirm = 0x03F9,

        /// <summary>应用当前地块的外装配置，刷新外装编辑容器的九个槽位。</summary>
        FinishExteriorEdit = 0x03FA,

        /// <summary>应用室内布局配置，刷新内装编辑容器的十个槽位。</summary>
        FinishInteriorEdit = 0x03FB,

        /// <summary>
        /// 更新室外园艺家具的指定种植槽。种子值 0xFFFF 或状态值 0xFF 时保留对应字段。<br />
        /// a1：bits0–7 为家具索引，bits8–15 为地块编号，bits24–31 为部件槽。<br />
        /// a2：低 16 位为 GardeningSeed 行号，bits16–23 为生长状态。<br />
        /// bits24–31：植株长势。0xFF 保留原值，1 表示状态不佳并开启对应特效，其他值表示茁壮成长。枯死由生长状态区分。收获动作播放期间推迟切换特效。
        /// </summary>
        SetOutdoorGardenState = 0x03FC,

        /// <summary>
        /// 显示室外园艺收获结果。<br />
        /// a1、a2：第一组收获物的 ItemId 和数量。<br />
        /// a3：GardeningSeed 行号，用于选择第一组的收获配图。<br />
        /// a4、a5：第二组收获物的 ItemId 和数量，均非零时显示第二组。
        /// </summary>
        OutdoorGardenHarvestResult = 0x03FD,

        /// <summary>
        /// 播放室外园艺家具指定种植槽的收获时间轴，停止该槽的其他时间轴。<br />
        /// a1：bits0–7 为家具索引，bits8–15 为地块编号，bits24–31 为部件槽。
        /// </summary>
        PlayOutdoorGardenHarvest = 0x03FE,

        /// <summary>
        /// 控制住房设置菜单能否重新打开。<br />
        /// a1：是否允许重开。原先禁止时仅解除限制，不立即重开。
        /// </summary>
        OpenEstateSettingsUI = 0x03FF,

        /// <summary>
        /// 设置个人房间入口的可选中状态，不影响可见性。<br />
        /// a1：是否允许选中。仅对室内类型不为 2 且既非房主又无住宅共享权限的访客生效。
        /// </summary>
        SetChambersDoorTargetability = 0x0400,

        /// <summary>在住宅室外提示已将陆行鸟寄养到鸟房。</summary>
        ChocoboStabledMessage = 0x0401,

        /// <summary>
        /// 在住宅室外提示已从鸟房领回陆行鸟。<br />
        /// a1：是否额外提示陆行鸟忘记吃过的零食。
        /// </summary>
        ChocoboRetrievedMessage = 0x0402,

        /// <summary>
        /// 在住宅室外显示带三个数值参数的消息。<br />
        /// a1：LogMessage 行号。<br />
        /// a2–a4：依次为三个模板参数。
        /// </summary>
        ShowHousingMessage = 0x0403,

        /// <summary>
        /// 显示不带附加模板参数的消息，无需处于住宅区域。<br />
        /// a1：LogMessage 行号。
        /// </summary>
        ShowSimpleMessage = 0x0404,

        /// <summary>
        /// 令住宅室外的指定战斗角色淡入或淡出，完整过渡时间为 0.3 秒。<br />
        /// a1：BattleChara 的 EntityId。<br />
        /// a2：是否淡入，否则淡出。
        /// </summary>
        HousingActorFade = 0x0405,

        /// <summary>
        /// 处理室内临时家具的撤下确认。<br />
        /// a1：有符号结果值。负数清除临时对象，0 采用默认确认文本，正数作为 HousingUnplacement 确认文本的数值参数。
        /// </summary>
        HousingItemRemovalResponse = 0x0406,

        /// <summary>
        /// 更新部队转轮台插槽。<br />
        /// a1：低 16 位为室内家具索引，bits24–31 为零基插槽。<br />
        /// a2：分字段更新，每个字段的所有位均置位时保留该字段原值。<br />
        /// bits0–15: 部件资源编号<br />
        /// bits16–23: 转轮外观等级<br />
        /// bits24–31: 0 隐藏，1 运转，2 充能完成，3 取出。
        /// </summary>
        SetAetherialWheelSlot = 0x0407,

        /// <summary>住宅空回调。</summary>
        HousingNoOperation = 0x0408,

        /// <summary>
        /// 在住宅室外按雇员名称提示安排完成。<br />
        /// a1：雇员列表索引，仅处理 0–9。
        /// </summary>
        RetainerPlacementComplete = 0x0409,

        /// <summary>
        /// 初始化室内亮度和家具环境光遮蔽。<br />
        /// a1：亮度档位 0–5。<br />
        /// a2：是否启用家具的屏幕空间环境光遮蔽。
        /// </summary>
        InitializeInteriorLighting = 0x040A,

        /// <summary>
        /// 同步室内亮度和家具环境光遮蔽。<br />
        /// a1：模式。0 应用设置并在变化时提示，1 立即应用，其他值仅同步界面和设置。<br />
        /// a2：亮度档位 0–5，提示显示 5 减去该档位。<br />
        /// a3：是否启用家具的屏幕空间环境光遮蔽。
        /// </summary>
        SetInteriorEnvironment = 0x040B,

        /// <summary>处于部队工房时通知制作材料界面刷新。</summary>
        RefreshWorkshopMaterials = 0x040C,

        /// <summary>
        /// 控制当前住宅室内是否满足九宫幻卡的区域资格。<br />
        /// a1：是否允许在此对战。
        /// </summary>
        SetHousingTripleTriadAllowed = 0x040D,

        /// <summary>
        /// 控制住宅管弦乐琴的播放、停止及界面应答。<br />
        /// a1：低 16 位为曲目编号，高 16 位为子命令，0 界面应答、1 播放、2 停止。<br />
        /// a2：播放或停止时为操作者 EntityId。<br />
        /// a3：播放时高、低 16 位分别为压缩坐标 X、Y。<br />
        /// a4：播放时低 16 位为压缩坐标 Z。bits16–19 为播放模式，0 无列表、1 顺序、2 随机、3 单曲。bits20–23 为通知类型，bits24–31 为列表槽号 0–7。
        /// </summary>
        HousingOrchestrionControl = 0x040E,

        /// <summary>
        /// 更新花瓶、画框、隔墙、鱼拓框等家具的定制部件。<br />
        /// a1：低 16 位为 VaseFlower 中的模型编号，bits24–31 为部件槽，仅绘制槽 0。<br />
        /// a2：bits8–15、bits0–7 依次为 SGB 的两个外观参数。花瓶为 4 和花色索引，画框、隔墙、鱼拓框均为两个 0。<br />
        /// bits16–23 为共用部件状态，预览时为 0，不影响定制家具的外观和时间轴。<br />
        /// a3：家具对象索引。各字段不沿用转轮台的保留值。
        /// </summary>
        SetHousingFurniturePart = 0x040F,

        /// <summary>
        /// 更新室内花盆，种子值 0xFFFF 或状态值 0xFF 时保留对应字段。<br />
        /// a1：家具索引。<br />
        /// a2：低 16 位为 GardeningSeed 行号。bits16–19 为生长状态，仅状态 4 读取 bits20–23 的花色。<br />
        /// 花色 0–7 依次为红、蓝、黄、绿、橙、紫、白、黑，8 通常为混色，樱花为粉色。<br />
        /// bits24–31：植株长势。0xFF 保留原值，1 表示状态不佳并开启对应特效，其他值表示茁壮成长。枯死由生长状态区分。收获动作播放期间推迟切换特效。
        /// </summary>
        SetIndoorGardenState = 0x0411,

        /// <summary>
        /// 显示室内花盆收获结果，按种子与花色选择收获配图。<br />
        /// a1：收获物的 ItemId。<br />
        /// a2：收获数量。<br />
        /// a3：GardeningSeed 行号。<br />
        /// a4：PlantPotFlowerSeed 中的收获配图索引 0–8。
        /// </summary>
        IndoorGardenHarvestResult = 0x0412,

        /// <summary>
        /// 播放室内花盆部件 0 的收获时间轴。<br />
        /// a1：家具索引。
        /// </summary>
        PlayIndoorGardenHarvest = 0x0413,

        /// <summary>
        /// 通知管弦乐琴播放列表的修改结果。<br />
        /// a1：是否修改成功。
        /// </summary>
        OrchestrionPlaylistResponse = 0x0414,

        /// <summary>
        /// 刷新住宅管弦乐琴的播放模式。<br />
        /// a1：是否采用 a2 指定的模式。<br />
        /// a2：0 未启用列表，1 顺序播放，2 随机播放，3 单曲播放。模式 0 也提示单曲播放。
        /// </summary>
        OrchestrionModeResponse = 0x0415,

        /// <summary>结束室内管弦乐琴播放列表操作。</summary>
        FinishOrchestrionOperation = 0x0416,

        /// <summary>
        /// 通知水族箱界面重新布置的结果。<br />
        /// a1：是否成功，成功时显示提示。
        /// </summary>
        AquariumLayoutResponse = 0x0417,

        /// <summary>
        /// 同步当前室内住宅的 HouseId 和类型，请求刷新室内家具。<br />
        /// a1：HouseId 高 32 位，低 16 位为 TerritoryTypeId，高 16 位为 WorldId。<br />
        /// a2：HouseId 低 32 位，低 8 位为地块索引或公寓分区（0x80、0x81），bits8–15 保留，bits16–21 为住宅区索引，bits22–31 为房间号（0x3FF 表示工房）。<br />
        /// a3：室内类型，0 使用部队住宅权限，2 隐藏部队个人房间入口并禁止选中，其他值含义待确认。
        /// </summary>
        SetIndoorHousingIdentity = 0x0418,

        /// <summary>
        /// 同步家具、庭具的仓库状态和空间条件。<br />
        /// a1：从低到高四个字节依次为布置和仓库共用的庭具容量、庭具仓库数量、已布置庭具数量、庭具搬迁空间是否足够。<br />
        /// a2：低 16 位为已布置家具数量，bits16–23、bits24–31 分别表示家具搬迁、内部整装空间是否足够。<br />
        /// a3：低 16 位为家具布置容量，高 16 位为家具仓库数量。<br />
        /// a4：家具仓库容量。
        /// </summary>
        HousingStoreroomStatus = 0x0419,

        /// <summary>
        /// 处理房主和访客的住宅交流簿操作。<br />
        /// a1：子命令。0 编辑房主留言，2 发表访客留言，3 取页失败，4 删除留言，5 设置批准前非公开，6 切换单条留言的公开状态，7 点赞。<br />
        /// a2：结果码。0 成功，2 关闭窗口。切换公开状态时界面先翻转选中行的标记再处理结果。<br />
        /// a3：子命令 0 为房主留言的 Unix 时间戳（秒），2 为访客留言索引，4 表示当天能否再次留言。<br />
        /// a4：子命令 2 的访客留言时间戳。<br />
        /// a5：子命令 2 表示访客留言是否有数据。<br />
        /// a6：子命令 2 表示访客与房主是否属于同一部队。
        /// </summary>
        HousingMessageBookControl = 0x041A,

        /// <summary>
        /// 决定是否直接摆放选中的服装模特。<br />
        /// a1：1 继续摆放当前物品，其他值进入负责出售的雇员选择流程。
        /// </summary>
        MannequinPlacementResponse = 0x041B,

        /// <summary>以数值 0 恢复挂起的服装模特交互脚本。</summary>
        ResumeMannequinInteraction = 0x041C,

        /// <summary>以数值 0 恢复挂起的服装模特交互脚本，与 0x041C 的触发条件区别待确认。</summary>
        ResumeMannequinInteractionAlternate = 0x041D,

        /// <summary>
        /// 结束服装模特装备关联请求，成功时记录各部位对应的雇员在售物品槽位。<br />
        /// a1：是否成功。<br />
        /// a2：成功时为雇员在售物品容器 RetainerMarket 的槽号。<br />
        /// a3：成功时为装备部位。0 主手、1 副手、2 头、3 身体、4 手、6 腿、7 脚、8 耳、9 颈、10 腕、11 右戒、12 左戒，其他值回到首个显示槽。
        /// </summary>
        SetMannequinSaleSlot = 0x041E,

        /// <summary>
        /// 返回服装模特姿势、职业、种族或性别的更新结果。<br />
        /// a1：是否成功。失败时恢复已保存的原姿势。
        /// </summary>
        MannequinAppearanceResult = 0x041F,

        /// <summary>
        /// 为指定的服装模特或住宅商人应用姿势时间轴。<br />
        /// a1：HousingMerchantPose 行号，非适用住宅类型使用默认时间轴 783。<br />
        /// targetId：角色的 EntityId。
        /// </summary>
        SetHousingActorPose = 0x0420,

        /// <summary>
        /// 显示室内角色的主手武器并切换姿势。<br />
        /// a2：主手武器的 WeaponModelId。<br />
        /// a3：是否切换到时间轴 6208，否则使用 6207。
        /// </summary>
        SetIndoorActorWeaponPose = 0x0421,

        /// <summary>
        /// 仅在倒计时界面等待报名应答时处理。<br />
        /// a1：是否启动“参加土地抽选”的 30 秒倒计时，否则退出等待。
        /// </summary>
        HousingLotteryEntryResponse = 0x0422,

        /// <summary>
        /// 初始化住宅内部装修风格和可用规格，基础规格始终可用。<br />
        /// a1：是否接收装修资料。未接收时重新查询，无法查询则关闭窗口。<br />
        /// a2：HousingRenovation 行号，0 按 1 处理。<br />
        /// a3：住宅基础规格，0 小型、1 中型、2 大型。<br />
        /// a4：后续改造及购买规格权限的请求目标编号。<br />
        /// a5：规格解锁标志，bit0 小型、bit1 中型、bit2 大型。
        /// </summary>
        SetHousingInteriorStyle = 0x0423,

        /// <summary>关闭住宅内部改造界面及其附属窗口。</summary>
        CloseInteriorRenovation = 0x0424,

        /// <summary>
        /// 更新可用的住宅内部装修规格，基础规格始终可用。<br />
        /// a1：是否刷新规格列表，否则关闭主窗口。<br />
        /// a2：刷新时为规格解锁标志，bit0 小型、bit1 中型、bit2 大型。
        /// </summary>
        InteriorSizeUnlockResponse = 0x0425,

        /// <summary>
        /// 按登记标识查找并选择工房飞空艇，未找到时清除选择。<br />
        /// a1：飞空艇登记标识。
        /// </summary>
        SelectWorkshopAirship = 0x042E,

        /// <summary>取消当前选择的工房飞空艇。</summary>
        ClearWorkshopAirshipSelection = 0x042F,

        /// <summary>
        /// 刷新飞空艇部件界面。<br />
        /// a1：飞空艇登记标识，不改变当前选择。<br />
        /// a2：结果码。0 时按部件和染色更新已选飞空艇在工房内的外观，并请求重算部件和性能。
        /// </summary>
        AirshipPartResponse = 0x0430,

        /// <summary>
        /// 刷新飞空艇部件界面，与 0x0430 的触发场景区别待确认。<br />
        /// a1：飞空艇登记标识，不改变当前选择。<br />
        /// a2：结果码。0 时按部件和染色更新已选飞空艇在工房内的外观，并请求重算部件和性能。
        /// </summary>
        AirshipPartResponseAlternate = 0x0431,

        /// <summary>
        /// 刷新飞空艇部件界面，按部件和染色更新已选飞空艇在工房内的外观，不重算性能。<br />
        /// a1：飞空艇登记标识，不改变当前选择。
        /// </summary>
        RefreshAirshipParts = 0x0432,

        /// <summary>在部队工房内关闭探索任务招募界面。</summary>
        CloseExplorationRecruitment = 0x0433,

        /// <summary>
        /// 按数组下标选择工房潜水艇。<br />
        /// a1：潜水艇下标。
        /// </summary>
        SelectWorkshopSubmersible = 0x0434,

        /// <summary>取消当前选择的工房潜水艇。</summary>
        ClearWorkshopSubmersibleSelection = 0x0435,

        /// <summary>
        /// 更换已选潜水艇的部件，成功时重算性能并更新工房内的外观。<br />
        /// a1：潜水艇登记标识，不改变当前选择。<br />
        /// a2：结果码，仅 0 时应用新部件。<br />
        /// a3：部件槽，0–3 依次为船体、船尾、船首、舰桥。<br />
        /// a4：SubmarinePart 行号。
        /// </summary>
        SetSubmersibleParts = 0x0436,

        /// <summary>
        /// 刷新潜水艇部件界面，不更换部件。<br />
        /// a1：潜水艇登记标识，不改变当前选择。<br />
        /// a2：结果码。0 时按部件和染色更新已选潜水艇在工房内的外观。
        /// </summary>
        SubmersiblePartResponse = 0x0437,

        /// <summary>
        /// 刷新潜水艇部件界面，不更换部件，与 0x0437 的触发场景区别待确认。<br />
        /// a1：潜水艇登记标识，不改变当前选择。<br />
        /// a2：结果码。0 时按部件和染色更新已选潜水艇在工房内的外观。
        /// </summary>
        SubmersiblePartResponseAlternate = 0x0438,

        /// <summary>
        /// 更新竞赛陆行鸟的一项属性百分比并刷新资料界面。<br />
        /// a1：属性索引，0 最高速度、1 加速力、2 体力、3 持久力、4 适应力。<br />
        /// a2：属性百分比。
        /// </summary>
        SetRaceChocoboAttribute = 0x044D,

        /// <summary>
        /// 更新竞赛陆行鸟的遗传、偏好天气及性别。<br />
        /// a1：bits0–4 依次表示最高速度、加速力、体力、持久力和适应力的星级是否来自母方。<br />
        /// bit5: 是否为雨天型，否则为晴天型。<br />
        /// bit6: 是否为雌性。bit7 用途待确认。<br />
        /// 等级为 0 时，资料页按父方星级、晴天型和雄性显示。
        /// </summary>
        SetRaceChocoboTraits = 0x044E,

        /// <summary>
        /// 更新竞赛陆行鸟技能资料。<br />
        /// a1：技能槽。0 为先天性能力，1 为后天性能力，2 参与同类技能冲突检查，不可学习或遗忘。0xFFFF 只刷新资料，其他值忽略。<br />
        /// a2：ChocoboRaceAbility 行号，0 表示无技能。
        /// </summary>
        SetRaceChocoboAbilities = 0x044F,

        /// <summary>
        /// 更新竞赛陆行鸟名字。<br />
        /// a1、a2：名字前、后半部分的 RacingChocoboName 行号。
        /// </summary>
        SetRaceChocoboName = 0x0450,

        /// <summary>
        /// 更新竞赛陆行鸟当前经验，保留升级所需经验。<br />
        /// a1：当前经验。
        /// </summary>
        SetRaceChocoboExperience = 0x0451,

        /// <summary>
        /// 更新竞赛陆行鸟羽色。<br />
        /// a1：Stain 行号。
        /// </summary>
        SetRaceChocoboColor = 0x0452,

        /// <summary>
        /// 更新竞赛陆行鸟的鸟甲资料。<br />
        /// a1：部位索引，0 头、1 躯干、2 脚。<br />
        /// a2：BuddyEquip 行号。
        /// </summary>
        SetRaceChocoboBarding = 0x0453,

        /// <summary>
        /// 更新竞赛陆行鸟剩余可训练次数。<br />
        /// a1：可训练次数。
        /// </summary>
        SetRaceChocoboTrainingCount = 0x0454,

        /// <summary>
        /// 切换金碟游乐场匹配及准备确认界面。<br />
        /// a1：阶段。0 隐藏，1 等待，2 参加确认，3 显示准备人数，4 关闭准备窗口，7 设置幻卡模式后进入等待。<br />
        /// a2：阶段 2 为确认截止的 Unix 时间戳（秒）。阶段 7 表示是否匹配幻卡大赛，否则为通常对局。
        /// </summary>
        GoldSaucerHudControl = 0x0455,

        /// <summary>
        /// 更新金碟游乐场的准备人数，人数达标时显示完成标记。<br />
        /// a1：已准备人数。<br />
        /// a2：所需人数，非正数时不更新人数显示。萌宠之王按该值显示总人数，陆行鸟竞赛固定显示 8 人。
        /// </summary>
        SetGoldSaucerReadyCount = 0x0456,

        /// <summary>
        /// 使用当前对手的姓名、性别等信息显示九宫幻卡对战消息。<br />
        /// a1：LogMessage 行号，0 不显示。
        /// </summary>
        ShowTripleTriadMessage = 0x04B1,

        /// <summary>
        /// 显示九宫幻卡对战消息，按当前请求状态决定是否关闭对战界面。<br />
        /// a1：LogMessage 行号，0 不显示。
        /// </summary>
        TripleTriadResultMessage = 0x04B2,

        /// <summary>
        /// 结束九宫幻卡对战请求，使用当前对手资料显示消息。<br />
        /// a1：LogMessage 行号，0 不显示。
        /// </summary>
        FinishTripleTriadRequest = 0x04B3,

        /// <summary>
        /// 更新幻卡持有状态、未查看列表和持有数量。<br />
        /// a1：TripleTriadCardResident 行号。<br />
        /// a2：是否获得。
        /// </summary>
        TripleTriadCard = 0x04B4,

        /// <summary>
        /// 更新幻卡 NPC 胜利记录。<br />
        /// a1：TripleTriadResident 行号，范围为 2293762–2293905。<br />
        /// a2：是否曾击败该 NPC，与奖励是否集齐无关。
        /// </summary>
        SetTripleTriadNpcDefeated = 0x04B5,

        /// <summary>
        /// 更新幻卡对局室解锁状态，住宅室内资格另由 0x040D 控制。<br />
        /// a1：bit0 表示是否已解锁，可启用「任务搜索器」主命令，也用于判断能否显示「与他人对局」教程。其余位用途待确认。
        /// </summary>
        SetTripleTriadRoomFlags = 0x04B6,

        /// <summary>
        /// 更新金碟游乐场状态。<br />
        /// a1：状态值，具体用途待确认。
        /// </summary>
        GoldSaucerUnknownState = 0x04B7,

        /// <summary>
        /// 设置幻卡赛事排期偏移。<br />
        /// a1：偏移秒数。客户端以 a1 加 54000 秒为起点，按服务器时间每 7200 秒轮换一场。<br />
        /// 本轮经过时间不超过 1800 秒时可报名，包含第 1800 秒。
        /// </summary>
        SetTripleTriadScheduleOffset = 0x04B8,

        /// <summary>
        /// 同步萌宠之王的当前关卡。<br />
        /// a1：MinionStage 行号，决定后续初始化所用的音乐和设施配置。
        /// </summary>
        SetLovmStage = 0x0514,

        /// <summary>
        /// 切换萌宠之王比赛阶段。<br />
        /// a1：3 选择开局宠物并开始 20 秒倒计时，4 提交召唤队列，5 开始计时，6 显示结果。<br />
        /// a2：阶段 5 的初始召唤等待秒数，同时设置剩余等待时间。阶段 6 为 ScreenImage 行号。<br />
        /// a3：阶段 5 的比赛剩余秒数。阶段 6 为 LogMessage 行号，0 不显示。
        /// </summary>
        SetLovmPhase = 0x0515,

        /// <summary>
        /// 控制萌宠之王的教学演出和场地圆环颜色。<br />
        /// a1：第 1 关为教学步骤。<br />
        /// 3–11: 选宠、移动镜头、从 A 门召唤及查看召唤预约。步骤 6 检查镜头操作对象是否移动至少 5 米<br />
        /// 14–17: 指挥单只或全部宠物移动至黄圈<br />
        /// 17–25: 击破敌宠、防守本方中央奥秘核石、使用特殊技。步骤 20 仅按 BaseId 2005110 查找目标<br />
        /// 26–29: 回本方 B 门恢复体力及切换召唤门<br />
        /// 30–37: 攻击敌方中央奥秘核石及破坏防御盾<br />
        /// 40: 清除标记并显示帮助。<br />
        /// 第 9 关的 a1 改为指定已有圆环的颜色，0 为灰色，其他值为蓝色。
        /// </summary>
        SetLovmTutorialStep = 0x0516,

        /// <summary>萌宠之王空处理。</summary>
        LovmNoOp = 0x0517,

        /// <summary>
        /// 更新萌宠之王设施。<br />
        /// a1：0 停用，1 在设施位置播放特效，2 激活，3 更新剩余强度。<br />
        /// a2：阵营索引 0、1。<br />
        /// a3：0–2 为萌宠之门 A–C，3–5 为奥秘核石 A–C，6 为探索眼，7 为防御盾。<br />
        /// a4：命令 1 为特效编号，100 使用原尺寸，其他编号放大至两倍。命令 3 为设施剩余强度。
        /// </summary>
        SetLovmFacilityState = 0x0518,

        /// <summary>
        /// 播放萌宠之王宠物特殊技的动作与特效，并通知界面。<br />
        /// a1：Companion 行号。<br />
        /// a2：阵营索引，与本方阵营比较后选择提示对象。<br />
        /// a3：使用特殊技的宠物 EntityId。<br />
        /// a4：宠物使用特殊技时的朝向，数值除以 100 再减 6.28，单位为弧度。
        /// </summary>
        PlayLovmMinionSpecial = 0x0519,

        /// <summary>
        /// 更新萌宠之王宠物的体力和特殊技量表。<br />
        /// a1：阵营索引。<br />
        /// a2：阵营内槽号 0–23。<br />
        /// a3：当前体力。<br />
        /// a4：体力上限。<br />
        /// a5：当前特殊技点数，达到 Companion.SkillCost 即满足点数条件，本方光效仅在恰好相等时触发。
        /// </summary>
        SetLovmMinionVitals = 0x051A,

        /// <summary>
        /// 设置、预备或触发萌宠之王的陷阱。<br />
        /// a1：0 设置并开始 10 秒计时，1 标记就绪，2 触发并播放特效 635。计时归零不会自行置为就绪。<br />
        /// a2：阵营索引，触发时用于匹配并清除本方陷阱。<br />
        /// a3、a4：X、Z 坐标，分别将数值除以 100 再减 2000 得到米数。Y 固定为 0。预备时忽略坐标。
        /// </summary>
        SetLovmTrapState = 0x051B,

        /// <summary>
        /// 在场地指定位置播放萌宠之王特殊技或通用特效。<br />
        /// a1：Companion 行号，0 时使用通用特效。<br />
        /// a2：阵营索引，本方命中时清除陷阱显示。<br />
        /// a3、a4：X、Z 坐标，分别将数值除以 100 再减 2000 得到米数。Y 固定为 0。<br />
        /// a5：仅 a1 为 0 时指定通用特效，0 使用特效 634。
        /// </summary>
        PlayLovmGroundEffect = 0x051C,

        /// <summary>
        /// 播放萌宠之王宠物的攻击动作和特效。<br />
        /// a1：宠物 EntityId。<br />
        /// a2：压缩角度（−π 至 π），用于旋转特效的相对位置，不改变宠物朝向。<br />
        /// a3：是否使用另一组特效和位置变换。
        /// </summary>
        PlayLovmMinionAttack = 0x051D,

        /// <summary>
        /// 播放萌宠之王宠物的受击特效。<br />
        /// a1：受击宠物 EntityId。<br />
        /// a2：1 时使用萌宠之王的暴击特效 011，其余值使用普通命中特效 010。
        /// </summary>
        PlayLovmMinionHit = 0x051E,

        /// <summary>
        /// 同步萌宠之王准备或比赛倒计时，不影响召唤等待时间。<br />
        /// a1：剩余秒数。
        /// </summary>
        SetLovmRemainingTime = 0x051F,

        /// <summary>清空萌宠之王召唤队列。</summary>
        ClearLovmSummonQueue = 0x0520,

        /// <summary>
        /// 确认萌宠之王的召唤请求并更新已用召唤点。<br />
        /// a1：类型，仅 1 更新等待时间并处理队列。<br />
        /// a2：已确认的队列项编号。类型 1 且编号非零时移除队首并重算可召唤数量。<br />
        /// a3：类型 1 的召唤等待时间（0.01 秒），同时设置初始及剩余时间。<br />
        /// a4：当前已用召唤点，所有类型均更新，与 0x0527 的 a6 共用。
        /// </summary>
        ConfirmLovmSummon = 0x0521,

        /// <summary>
        /// 恢复萌宠之王的场地设施，播放恢复动作并提示，与 0x0518 子命令 2 相同。<br />
        /// a1：阵营索引。<br />
        /// a2：设施索引 0–7。
        /// </summary>
        RestoreLovmFacility = 0x0522,

        /// <summary>
        /// 在目标角色上播放动作和可选的萌宠之王特效，不要求存在玩法控制器。<br />
        /// a1：非零时播放编号为 a1 加 3 的动作。<br />
        /// a2：萌宠之王特效编号，0 不播放。<br />
        /// a3：特效三轴统一缩放倍率。
        /// </summary>
        PlayLovmActionAndVfx = 0x0524,

        /// <summary>
        /// 在目标角色上播放萌宠之王特效，不要求存在玩法控制器。<br />
        /// a1：萌宠之王特效编号。<br />
        /// a2：三轴统一缩放倍率。
        /// </summary>
        PlayLovmVfx = 0x0525,

        /// <summary>
        /// 创建或移除萌宠之王的持续地面预兆。<br />
        /// a1：效果槽索引。<br />
        /// a2：Omen 行号，0 移除该槽的预兆。<br />
        /// a3、a4：X、Z 坐标，分别将数值除以 100 再减 2000 得到米数。Y 固定为 0。<br />
        /// a5：初始尺寸，垂直缩放另受资源标志及上限约束。
        /// </summary>
        SetLovmGroundOmen = 0x0526,

        /// <summary>
        /// 同步萌宠之王宠物槽并重置该槽的特殊技状态。<br />
        /// a1：阵营索引 × 100 加槽号（0–23）。<br />
        /// a2：分类值，562 和 3965 对应放大体型，在第 9 关「铜山爆破」中不计入普通粘液胶的体力汇总。<br />
        /// 视野和小地图图标另按实体 BaseId 是否为 562 判断，a2 与 BaseId 的对应关系待确认。<br />
        /// a3：Companion 行号，0 停用该槽。停用阵营 1 的普通粘液胶（Companion 47）时增加移除计数。<br />
        /// a4：宠物 EntityId。<br />
        /// a5：当前体力和体力上限，后续可由 0x051A 分别更新。<br />
        /// a6：更新本方槽时的已用召唤点。按队列顺序累加 Companion.Cost，统计未超出阶段上限的可召唤数量。<br />
        /// 阶段 3、4 上限为 60 点（规则 8 为 120 点），阶段 5 为 240 点。
        /// </summary>
        SetLovmMinionSlot = 0x0527,

        /// <summary>
        /// 解除宠物的隐藏状态，令其从全透明开始在 0.5 秒内渐显，并播放特效 167。<br />
        /// a1：宠物 EntityId。
        /// </summary>
        FadeInLovmMinion = 0x0528,

        /// <summary>
        /// 在部队工房初始化制作台，只显示指定部件并切换到交纳阶段一。<br />
        /// a1：CompanyCraftSequence.Category。1 转轮台，2–4 小、中、大型房屋，5 飞空艇，6 以太转轮，7 潜水艇。<br />
        /// a2：部件模型编号。<br />
        /// a3：部件槽号 0–7。
        /// </summary>
        InitializeCompanyWorkshopCraft = 0x0578,

        /// <summary>
        /// 更新部队工房制作台的部件与演出。<br />
        /// a1：部件槽，0–7 更新模型。<br />
        /// a2：模型编号。<br />
        /// a3：显示状态，0–3 加 1，其他值不变。<br />
        /// a4：演出，变化时切换。0–2 为交纳阶段一至三，4 发光，5 完成，其他值关闭。<br />
        /// a5、a6：第二个部件的槽号和模型编号。<br />
        /// 首槽有效、次槽不为 0xFF 且次模型编号不为 0 时，更新第二个部件并将显示状态设为 1。首槽越界不影响演出。
        /// </summary>
        SetCompanyWorkshopStage = 0x0579,

        /// <summary>制作台布局加载完成后播放交纳动作 react_delivery（时间轴 5）。</summary>
        PlayCompanyWorkshopDelivery = 0x057A,

        /// <summary>关闭部队工房制作台演出，清空部件并重置制作类型。</summary>
        ClearCompanyWorkshopCraft = 0x057B,

        /// <summary>
        /// 仅在阶段改变时切换制作台演出，保留已有部件。<br />
        /// a1：0–2 分别为交纳阶段一至三，4 发光，5 完成，其他值关闭演出。
        /// </summary>
        SetCompanyWorkshopAnimation = 0x057C,

        /// <summary>
        /// 同步冒险者分队的公告进度。进度改变时刷新相关场景对象的事件资格。<br />
        /// a1：GcArmyProgress 行号。
        /// </summary>
        SetSquadronNoticeProgress = 0x05AA,

        /// <summary>
        /// 同步冒险者分队当前任务和训练的编号及完成时间。<br />
        /// a1：任务完成时间（Unix 秒）。<br />
        /// a2：训练完成时间（Unix 秒）。<br />
        /// a3：GcArmyExpedition 行号。<br />
        /// a4：GcArmyTraining 行号。
        /// </summary>
        SetSquadronMissionState = 0x05AB,

        /// <summary>
        /// 更新冒险者分队的新志愿者标志。<br />
        /// a1：是否有新的志愿者。
        /// </summary>
        SetSquadronRecruitAvailable = 0x05AC,

        /// <summary>
        /// 显示体力恢复提示，可附带特效，不直接修改 HP。<br />
        /// a1：来源角色 EntityId。<br />
        /// a2：显示的恢复量。<br />
        /// a3：目标角色 EntityId，0xE0000000 或与 a1 相同时使用来源角色。<br />
        /// a4：VFX 行号，0 不播放。
        /// </summary>
        ShowHpRecovery = 0x05DC,

        /// <summary>
        /// 显示魔力恢复提示，可附带特效，不直接修改 MP。<br />
        /// a1：来源角色 EntityId。<br />
        /// a2：显示的恢复量。<br />
        /// a3：目标角色 EntityId，0xE0000000 或与 a1 相同时使用来源角色。<br />
        /// a4：VFX 行号，0 不播放。
        /// </summary>
        ShowMpRecovery = 0x05DD,

        /// <summary>
        /// 显示旧技力恢复提示，可附带特效，不直接修改角色资源。<br />
        /// a1：来源角色 EntityId。<br />
        /// a2：显示的恢复量。<br />
        /// a3：目标角色 EntityId，0xE0000000 或与 a1 相同时使用来源角色。<br />
        /// a4：VFX 行号，0 不播放。
        /// </summary>
        ShowTpRecovery = 0x05DE,

        /// <summary>
        /// 显示状态触发提示和特效，不添加状态。<br />
        /// a1：Status 行号，由状态和角色条件决定日志与特效。<br />
        /// a2：传给 BattleLog 的状态参数。
        /// </summary>
        ShowStatusProc = 0x05DF,

        /// <summary>
        /// 设置角色 PvP 状态。<br />
        /// a1：状态值。狼狱停船场的本机决斗检查根据状态 2、3、4 管理距离警告和对手检查。
        /// </summary>
        SetPvPState = 0x05E0,

        /// <summary>结束决斗。</summary>
        EndDuelSession = 0x05E1,

        /// <summary>开始决斗倒计时。</summary>
        StartDuelCountdown = 0x05E2,

        /// <summary>
        /// 记录决斗对手。<br />
        /// a1：决斗对手 EntityId。
        /// </summary>
        StartDuel = 0x05E3,

        /// <summary>
        /// 播放决斗结果演出并结束决斗。<br />
        /// a1：0 胜利（演出 432），1 失败（演出 433），其他值仅结束决斗。
        /// </summary>
        DuelResultScreen = 0x05E4,

        /// <summary>
        /// 在两个角色间播放特效。两者都须存在，来源还须满足播放条件。<br />
        /// a1：VFX 行号。<br />
        /// a2：来源角色的 EntityId，独立于包头 EntityId。<br />
        /// a3：目标角色的 EntityId。
        /// </summary>
        PlayVfxBetweenCharacters = 0x05E5,

        /// <summary>
        /// 播放带来源序号的技能动作。<br />
        /// a1：Action 行号，同时作为动作原始 ID。<br />
        /// a2、a3：目标标识的高、低 32 位。<br />
        /// a4：动作来源序号（CastInfo.ResponseSourceSequence）。
        /// </summary>
        PlaySequencedAction = 0x05E6,

        /// <summary>
        /// 清除状态附加参数。<br />
        /// a1：StatusId，仅处理 858 或 865。
        /// </summary>
        ClearStatusParameter = 0x05E7,

        /// <summary>
        /// 设置 DutyAction 组。<br />
        /// a1：组号。与当前组相同则不重复初始化，组 24 有特殊标志。
        /// </summary>
        SetDutyActionSet = 0x05E8,

        /// <summary>
        /// 设置两项职责技能及其充能次数。<br />
        /// a1、a3：第一、二项职责技能的 ActionId。<br />
        /// a2、a4：第一、二项的充能上限。<br />
        /// a5、a6：第一、二项的当前充能次数。
        /// </summary>
        SetDutyActionDetails = 0x05E9,

        /// <summary>
        /// 设置五项任务指令。<br />
        /// a1–a5：依次为各项的 ActionId，0 表示该项不存在。组 24 使用 PhantomAction 槽。
        /// </summary>
        SetDutyActionSlots = 0x05EA,

        /// <summary>
        /// 设置职责技能的总体激活状态。<br />
        /// a1：是否激活。
        /// </summary>
        SetDutyActionActive = 0x05EB,

        /// <summary>
        /// 设置前两项职责技能的可用状态。<br />
        /// a1、a2：第一、二项是否可用。
        /// </summary>
        SetDutyActionAvailability = 0x05EC,

        /// <summary>
        /// 同步前两项职责技能的当前充能数。<br />
        /// a1、a2：第一、二项的当前充能数。
        /// </summary>
        SetDutyActionCharges = 0x05ED,

        /// <summary>触发吟游诗人量谱的乐谱高亮，不修改量谱数值。</summary>
        BardRepertoireEffect = 0x05EE,

        /// <summary>
        /// 动作来源角色处于动作冻结状态时，派发本机或回放观察角色的缓存效果，不重新执行技能。<br />
        /// a1：ActionEffect.Header.GlobalSequence，0 不匹配有效效果。<br />
        /// a2：ActionEffect 中从 0 开始的目标索引。
        /// </summary>
        DispatchFrozenActionEffects = 0x05EF,

        /// <summary>
        /// 更新一个青魔法技能槽。<br />
        /// a1：技能槽索引 0–23。<br />
        /// a2：Action 行号，0 清空。
        /// </summary>
        SetBlueMageActionSlot = 0x05F0,

        /// <summary>
        /// 启动死亡演出，可附带本机受控位移。<br />
        /// a1：0 沿用 0x000E 的死亡动作选择逻辑，从第 0 帧开始。非零时为本机位移的 ActionTimelineMove 行号。<br />
        /// a2：本机位移的压缩朝向。<br />
        /// a3：死亡动作的 ActionTimeline 编号。无位移时，0 自动选择，0xFFFF 直接执行特殊收尾，4057 播放飞行坐骑死亡动作后执行特殊收尾。
        /// </summary>
        DeathWithAction = 0x05F1,

        /// <summary>
        /// 插言、伤头等技能打断施法，按 ActionType 1 取消动作并保留已打断的施法条。<br />
        /// a1：被打断的 ActionId。<br />
        /// a2：已打断施法条的保留时间（游戏逻辑秒），不限制后续施法。<br />
        /// a3：打断者的 EntityId，允许提示时作为 LogMessage 1472 的来源。
        /// </summary>
        InterruptActionCast = 0x05F2,

        /// <summary>角色从当前透明度逐渐淡出后隐藏。完全不透明到完全透明需 0.2 秒。</summary>
        FadeOutAndHide = 0x05F3,

        /// <summary>停止透明度渐变并将角色的 Alpha 设为 0.5。</summary>
        SetActorTransparency = 0x05F4,

        /// <summary>
        /// 更新指定副本助手槽的 NPC 编号。<br />
        /// a1：副本助手槽索引 0–6。<br />
        /// a2：ENpcId。DawnMember 行号由 0x0114 另行设置。
        /// </summary>
        SetDutyHelperNpc = 0x05F5,

        /// <summary>
        /// 更新本机 DutyHelperInfo 的独立标志，具体用途待确认。<br />
        /// a1：是否置位。是否存在助手由 0x0114 另行更新。
        /// </summary>
        DutyHelperUnknownFlag = 0x05F6,

        /// <summary>播放支援 NPC 极限技动作（ActionTimeline 5631）。</summary>
        PlaySupportNpcLimitBreak = 0x05F7,

        /// <summary>触发舞者结束技量谱特效。</summary>
        DancerFinisherEffect = 0x05F8,

        /// <summary>
        /// 重置角色及子对象的动作时间轴。<br />
        /// a1：要播放的 ActionTimeline 编号，非正数时仅重置。
        /// </summary>
        ResetAndPlayTimeline = 0x05F9,

        /// <summary>
        /// 更新角色的护盾百分比。<br />
        /// a1：ShieldValue。
        /// </summary>
        SetShieldPercent = 0x05FA,

        /// <summary>
        /// 按 StanceChange 表启动形态变换。<br />
        /// a1：StanceChange 行号。
        /// </summary>
        StanceChange = 0x05FB,

        /// <summary>
        /// 添加或刷新目标 HUD 的补充状态。<br />
        /// a1：Status 行号，0 表示空槽。<br />
        /// a2：剩余时间（秒，浮点数）。<br />
        /// a3：显示该状态的目标 EntityId，与状态来源无关。<br />
        /// 按状态编号和目标编号匹配。十个槽位已满时只刷新已有条目。
        /// </summary>
        SetTargetHudStatus = 0x05FC,

        /// <summary>
        /// 移除目标 HUD 中首个匹配的补充状态，保留角色的实际状态。<br />
        /// a1：Status 行号。<br />
        /// a2：目标 EntityId。
        /// </summary>
        RemoveTargetHudStatus = 0x05FD,

        /// <summary>
        /// 按包头 EntityId 更新团队中其他小队成员的职业和体力，回放时使用回放队伍。<br />
        /// a1：ClassJob 编号。<br />
        /// a2、a3：当前体力和体力上限。
        /// </summary>
        SetAllianceMemberJobAndHp = 0x05FE,

        /// <summary>
        /// 按包头 EntityId 更新团队中其他小队成员的当前体力，不直接修改场景角色。<br />
        /// a1：当前体力。
        /// </summary>
        SetAllianceMemberHp = 0x05FF,

        /// <summary>触发武僧量谱的兽之脉轮消耗动画。</summary>
        MonkBeastChakraConsumptionEffect = 0x0600,

        /// <summary>
        /// 推进技能冷却，最多推进至冷却结束。<br />
        /// a1：冷却组索引。<br />
        /// a2：已过时间的增量（0.01 秒）。
        /// </summary>
        IncrementRecast = 0x0601,

        /// <summary>
        /// 将本机角色移到目标位置，到达后再原地转向。各参数均为浮点数。<br />
        /// a1、a2、a3：目标 X、Y（高度）、Z。<br />
        /// a4：目标朝向（弧度）。<br />
        /// a5：水平移动速度（米/游戏逻辑秒）。
        /// </summary>
        MoveAndTurnLocalActor = 0x0602,

        /// <summary>
        /// 结束本机移动。与目标的水平距离至少为 1 米时校正位置和朝向。各参数均为浮点数。<br />
        /// a1、a2、a3：目标 X、Y（高度）、Z。<br />
        /// a4：校正后的朝向（弧度）。
        /// </summary>
        FinishLocalMove = 0x0603,

        /// <summary>
        /// 显示持续治疗提示。<br />
        /// a1：StatusId，决定使用专用治疗日志还是通用飘字。<br />
        /// a2：治疗量。<br />
        /// a3：来源 EntityId。<br />
        /// a4：是否显示暴击治疗。圣光幕帘、岿然独存等专用提示使用 LogMessage 449（暴击）或 601（普通），通用飘字（519）忽略此值。
        /// </summary>
        HoT = 0x0604,

        /// <summary>
        /// 显示持续伤害提示。<br />
        /// a1：StatusId。野火（861）和要害穴位（3172）在目标和来源都存在时单独记录状态及伤害。<br />
        /// a2：伤害量。<br />
        /// a3：来源 EntityId。<br />
        /// a4：伤害类型。负值使用飘字类型 0，1–4 使用类型 1，5 使用类型 2，其余值使用类型 3。
        /// </summary>
        DoT = 0x0605,

        /// <summary>
        /// 通知区域对象的现有特效切换触发编号。<br />
        /// a1：触发编号，与当前值相同时不操作。
        /// </summary>
        SetAreaObjectVfxTrigger = 0x0606,

        /// <summary>
        /// 显示斗兽战斗提示。<br />
        /// a1：提示类型，0 精准闪躲，1 精准反击，2 升腾火焰，3 攻防事件。负值按 0 处理，大于 3 按 3 处理。
        /// </summary>
        ShowBeastmasterBattleFeedback = 0x0607,

        /// <summary>
        /// 设置兽笛选定的魔兽。<br />
        /// a1–a3：依次为三支兽笛选定的 XBMPet 行号，0 表示未选定魔兽。
        /// </summary>
        SetBeastWhistles = 0x0609,

        /// <summary>
        /// 以角色自身为来源和目标播放特效。<br />
        /// a1：VFX 行号。
        /// </summary>
        PlayPersistentActorVfx = 0x060A,

        /// <summary>
        /// 驯兽师捕获演出与图鉴解锁。<br />
        /// a1：捕获目标 EntityId。<br />
        /// a2：累计结识魔兽种类数量，用于 LogMessage 11400。<br />
        /// a3：宠物图鉴解锁索引。
        /// </summary>
        BeastMasterLearn = 0x060B,

        /// <summary>
        /// 清除指向指定对象的目标、软目标和上一个目标等引用，保留焦点目标。<br />
        /// a1：目标对象 ID，0xE0000000 跳过。
        /// </summary>
        ClearTargetReferences = 0x060C,

        /// <summary>在任务物品容器 2004 的槽 95 登记一本库洛的奇谈书（EventItem 2002023），并按物品类别显示提示。</summary>
        AddWondrousTailsJournal = 0x060E,

        /// <summary>清空任务物品容器中存放库洛的奇谈书的槽 95。</summary>
        RemoveWondrousTailsJournal = 0x060F,

        /// <summary>
        /// 初始化观战管理器。<br />
        /// a1：Spectator 行号。<br />
        /// a2：总时长（秒）。<br />
        /// a3：初始阶段，后续由 0x0648 的 a2 更新。<br />
        /// a4：Cutscene 行号。
        /// </summary>
        InitializeSpectator = 0x0640,

        /// <summary>销毁观战管理器。</summary>
        DestroySpectator = 0x0641,

        /// <summary>
        /// 处理观战事件和阶段变化。<br />
        /// a1：子命令，决定 a2–a5 的含义。<br />
        /// 0x40000001、0x40000004、0x40000006：a2 为剩余逻辑秒数。<br />
        /// 0x40000005：清空入场过场编号，释放结果窗口数据。<br />
        /// 0、1：a2 为 SharedGroup 布局实例编号。0 的 a3 低、高 16 位分别为当前及恢复状态掩码，1 的 a3 为启动动作掩码，仅启动尚未播放的有效时间轴。<br />
        /// 7、9：分别设置危急时刻和加时状态，a2 表示是否启用。进入该状态时，7 仅在 a3 为 1 时显示横幅 485，9 在 0x0649 的显示样式为 2 时显示横幅 1107，否则显示 484。<br />
        /// 8：a2、a3 分别为已确认再战人数和总人数，a4 表示是否无法再战。<br />
        /// 12：a2 为比赛提示类型，类型 1 的 a3、a4 为双方成员下标，a5 为显示的击倒数。<br />
        /// 类型 2、4、6、9、11 分别提示火山喷发、湍流形成、水晶解除停止、机关狂欢、热浪来袭。<br />
        /// 类型 7、15 的 a3 分别为突破战术点、魔力检测点的阵营。<br />
        /// 类型 8 的 a3 为倒计时种类，1 为水晶解除停止，2–5 依次为火山喷发、湍流、机关狂欢、热浪。水晶独立计时，其余共用场地计时。a4 为剩余毫秒数，0 关闭对应计时。<br />
        /// 类型 13、14 的 a3 分别为进入加时和后续调整时的额外再出击秒数，按新值替换。<br />
        /// 13、14：a2 为成员下标，13 重置成员记录，越界时扩展到 a2 + 1 项。14 清除复活倒计时和阈值，忽略越界下标。<br />
        /// 16：a2 为阵营号，阵营 0 取 a3，其他阵营取 a4 作为 LogMessage 行号，消息参数为 a2、a5。<br />
        /// 20：a2 为水晶归属，0 无归属，1、2 分别归阵营 0、1，3 为双方争夺。<br />
        /// 21：a2 表示是否设置独立标志，对应参赛端 0x006D 在 a2 为 21 时的 a3，具体用途待确认。<br />
        /// 22：a2 为有符号水晶位置，绝对值 500 为战术点，1000 为终点。<br />
        /// 23：a2 为阵营号（0、1），a3 为该队推进度，单位为 0.1 个百分点。<br />
        /// 24：a2–a4 为 X、Y、Z（浮点数），a5 表示是否启用位置特效 1907。<br />
        /// 25：a2、a3 分别为双方水晶圈内人数。<br />
        /// 26、28：a2 为对方阵营索引（0、1），a3 分别为战术点突破率（%）或休兵书库魔力检测点状态。后者 0 隐藏、1 待机、2 供给魔力、3 完成。<br />
        /// 27：a2、a3 为加时剩余时间和总时长（浮点数）。
        /// </summary>
        SpectatorControl = 0x0642,

        /// <summary>
        /// 更新观战倒计时。<br />
        /// a1：剩余逻辑秒数。
        /// </summary>
        SetSpectatorTimeRemaining = 0x0643,

        /// <summary>
        /// 更新观战名单中的角色及有效状态。<br />
        /// a1：名单槽索引 0–7。<br />
        /// a2：战斗角色 EntityId。<br />
        /// a3：该槽是否有效，仅状态变化时更新有效成员数。
        /// </summary>
        SetSpectatorActorSlot = 0x0644,

        /// <summary>观战空处理。</summary>
        SpectatorNoOperation = 0x0645,

        /// <summary>
        /// 设置副本背景音乐。<br />
        /// a1：BGM 行号。
        /// </summary>
        SetContentBgm = 0x0646,

        /// <summary>
        /// 启用观战界面，更新与 0x0643 共用的倒计时。<br />
        /// a1：剩余逻辑秒数。
        /// </summary>
        ShowSpectatorHud = 0x0647,

        /// <summary>
        /// 更新观战阶段。<br />
        /// a1：用于判断阶段变化的比较阶段。<br />
        /// a2：新阶段，20 使用准备音乐，21 即将开战，22 比赛中（含加时），23 赛后。25 清零任务内的无操作计时，进入条件待确认。<br />
        /// 初始阶段取自 0x0640 的 a3。a1 不为 21、a2 为 21 且入场过场编号为 0 时提示即将开战。<br />
        /// 仅阶段 22 扣减水晶解锁、场地和加时倒计时。
        /// </summary>
        SetSpectatorPhase = 0x0648,

        /// <summary>
        /// 同步观战赛事信息和成员记录数。<br />
        /// a1：高 16 位为 InstanceContent 行号，bits8–15 为显示样式，2 显示水晶冲突的押运时长及加时提示，其他值显示持有战章数。<br />
        /// a2：bit0、bit1 分别表示危急时刻和加时状态，不直接播放提示。<br />
        /// a3：高 8 位为成员记录数，缩减时移除末尾记录。bits8–23 用途待确认。<br />
        /// a4：清除最低位后减去 a5 得到第二个界限值。<br />
        /// a5：第一个界限值。两者与竞技场战章算法一致，观战用途待确认。
        /// </summary>
        SetSpectatorMatchState = 0x0649,

        /// <summary>
        /// 同步 PvP 场次、胜场和段位资料。<br />
        /// a1：高、低 16 位分别为场次和胜场数。<br />
        /// a2：低 8 位为子类型，1–6 为旧资料组，7–11 为水晶冲突。<br />
        /// 1、7: 只更新场次和胜场，不写赛季号。7 对应水晶冲突练习赛。<br />
        /// 2–4、8、9: 更新场次、胜场及以下段位字段。8、9 对应水晶冲突段位赛，与练习赛分别保存。<br />
        /// 5、6、10、11: 仅切换资料组并刷新。<br />
        /// 其他值: 仅尝试刷新资料页。<br />
        /// a2、a3：从高到低的前三个字节依次为段位、阶位、胜利之星，分别记录当前和最高成绩。<br />
        /// 水晶段位以下显示 0–3 颗胜利之星，超过 3 时留空。a3 的低 8 位用途待确认。<br />
        /// a4：低、高 16 位分别为当前和最高评级分，水晶冲突从水晶段位起显示为水晶点。<br />
        /// a5：低 8 位为赛季号，0 表示季前赛。子类型 8、9 的 bits8–15 控制是否跳过上赛季未领奖提醒。<br />
        /// a5、a6：子类型 8、9 取两者的高 16 位，分别为晋升欧米茄和究极的水晶点门槛。<br />
        /// 水晶和欧米茄段位的进度为当前水晶点占究极门槛的万分比，上限为 10000，门槛为 0 时取 0。<br />
        /// 子类型 2–4 的 a5 高 16 位用途待确认。
        /// </summary>
        SetPvpRankResult = 0x064A,

        /// <summary>
        /// 更新水晶冲突实战或观战队员列表中职业图标下方的个人极限槽。<br />
        /// a1：赛事成员表下标，越界时忽略，与排序后的显示行号无关。<br />
        /// a2：整数百分比，达到 100 时显示满槽。
        /// </summary>
        SetSpectatorMemberGauge = 0x064B,

        /// <summary>
        /// 更新老主顾每周需求物品的随机种子。<br />
        /// a1：选择三类需求物品的随机种子。
        /// </summary>
        SetCustomDeliverySeed = 0x0672,

        /// <summary>
        /// 同步老主顾的满意度及交付次数。<br />
        /// a1：从 0 开始的老主顾索引，对应 SatisfactionNpc 行号减 1。<br />
        /// a2：当前爱心档位内的满意度进度。<br />
        /// a3：爱心档位，0 按第 1 档处理。<br />
        /// a4：已用交付次数。
        /// </summary>
        SetCustomDeliveryProgress = 0x0673,

        /// <summary>
        /// 恢复 NPC 默认外观。<br />
        /// a1：ENpcBase 和 ENpcResident 共享的 NPC 基础编号，区别于场景中的 EntityId。
        /// </summary>
        ResetNpcAppearanceOverride = 0x06A4,

        /// <summary>刷新 NPC 外观覆盖。</summary>
        RefreshNpcAppearanceOverrides = 0x06A5,

        /// <summary>
        /// 同步宝箱和强欲陷阱界面的倒计时。<br />
        /// a1：宝箱 EntityId。<br />
        /// a2：剩余毫秒数，限制在初始时长以内。<br />
        /// a3：初始毫秒数，大于 0 时启用宝箱计时显示。
        /// </summary>
        SetTrapChestTimer = 0x06D6,

        /// <summary>
        /// 关闭强欲陷阱界面，并清除宝箱的计时显示标志。<br />
        /// a1：宝箱 EntityId，须与当前宝箱一致。
        /// </summary>
        CloseTrapChestAndTimer = 0x06D7,

        /// <summary>
        /// 关闭强欲陷阱界面，保留宝箱计时显示标志。<br />
        /// a1：宝箱 EntityId，须与当前宝箱一致。
        /// </summary>
        CloseTrapChest = 0x06D8,

        /// <summary>
        /// 更新投影台中已加载的物品槽。<br />
        /// a1：槽索引 0–799。<br />
        /// a2：物品编号。<br />
        /// a3、a4：第一、第二染色编号。套装条目用这两项共同记录部件位图。<br />
        /// a5：是否强制解除装备或套装存入请求的等待状态，原槽为空时也会解除。
        /// </summary>
        SetGlamourDresserSlot = 0x0708,

        /// <summary>
        /// 结束当前投影台操作。<br />
        /// a1：是否播放特效 580。<br />
        /// a2：是否改用缓存的另一实体作为特效目标，默认使用包头角色。
        /// </summary>
        GlamourDresserOperationResult = 0x0709,

        /// <summary>清空投影模板编辑数据并关闭编辑界面。</summary>
        ClearGlamourPlateEdit = 0x070A,

        /// <summary>
        /// 同步优雷卡剧情进度、元素等级及剧情旗标。<br />
        /// a1：EurekaStoryProgress 行号，变化时请求刷新场景组。场景组按表中剧情顺序判断，部分事件直接匹配行号。<br />
        /// a2：剧情资格检查使用的元素等级，与 0x073B 共用。<br />
        /// a3：剧情及场景资格旗标，已知位及待确认位见 0x073C。
        /// </summary>
        EurekaStep = 0x073A,

        /// <summary>
        /// 同步优雷卡剧情资格判定所用的元素等级。<br />
        /// a1：元素等级，与 0x073A 的 a2 共用。
        /// </summary>
        SetEurekaElementalLevel = 0x073B,

        /// <summary>
        /// 同步优雷卡剧情及场景资格。<br />
        /// a1：与 0x073A 的 a3 共用的旗标。单独改变旗标不请求刷新场景组。<br />
        /// bits0–2、8–11、12–15、21–23: 分别对应常风、恒冰、涌火、丰水的岛内以太之光共鸣点（EurekaAethernet 行 1–14）<br />
        /// bits3–6: 依次隐藏常风补给负责人、货物调度员、常风盖罗尔特、恒冰盖罗尔特的姓名牌提示图标<br />
        /// bit16: 涌火幻想嵌写器的事件显示条件<br />
        /// bit20: 丰水剧情进度 86–89 重新判定场景时，置位将对应场景组从 restart 改为 hide，并排除进度 86、89 的艾吉卡交互。<br />
        /// 其余位的含义待确认。
        /// </summary>
        SetEurekaStoryFlags = 0x073C,

        /// <summary>确认时尚品鉴操作完成，解除指令 2450、2451、2452 的等待状态。</summary>
        FashionCheckResponse = 0x076C,

        /// <summary>
        /// 多玛方城战的界面与回合控制。<br />
        /// a1：子命令。<br />
        /// 1: a2 为立直席位 0–3<br />
        /// 2: a2 为 0 时下一席正常抓牌，非零时原席杠后补抓岭上牌<br />
        /// 3: a2 为 0、4 时限时 15 秒，1、5 时限时 10 秒，其他值无回合计时。超时按当前阶段自动舍牌或结束回应选择<br />
        /// 4: a2 为 0 时提示剩余分钟数，1 提示下一局为最终局，2 提示本局为最终局。<br />
        /// a3：命令 4 的服务器截止时间（绝对秒数）。a2 为 0 时显示剩余的整分钟数，不足 1 分钟时另行提示。
        /// </summary>
        DomanMahjongControl = 0x07D0,

        /// <summary>
        /// 同步多玛方城战的个人战绩。<br />
        /// a1：总场数。<br />
        /// a2：当前积分。<br />
        /// a3：历史最高积分。<br />
        /// a4：当前段位点数。<br />
        /// a5：段位编号。0 为新人，1–9 对应 9 级至 1 级，10–19 对应初段至十段。
        /// </summary>
        SetMahjongRecord = 0x07D1,

        /// <summary>
        /// 显示副本控制器提供的战斗对白。<br />
        /// a1：是否隐藏说话者名称，显示时取包头角色的名称。<br />
        /// a2：ContentDirector 文本索引。<br />
        /// a3：显示时长（毫秒）。
        /// </summary>
        ShowContentBattleTalk = 0x0834,

        /// <summary>
        /// 显示获得宝物弹窗。<br />
        /// a1：显示方式，1 隐藏数量，2–4 使用普通物品的数量，其他值忽略。<br />
        /// a2：Item 或 EventItem 行号，0 不显示。<br />
        /// a3：普通物品数量，大于 1 时显示。事件道具忽略此参数。
        /// </summary>
        ShowTreasureItem = 0x0835,

        /// <summary>
        /// 客户端不处理。<br />
        /// a1：单精度浮点数，未使用。
        /// </summary>
        NoOperation = 0x08CA,

        /// <summary>
        /// 更新重要物品的解锁状态。<br />
        /// a2：McGuffin 行号。<br />
        /// a3：是否解锁。
        /// </summary>
        UnlockMcGuffin = 0x08CB,

        /// <summary>
        /// 同步伊修加德重建进度。<br />
        /// a1：重建阶段，对应 HWDLevelChangeDeception 和 HWDAnnounce 行号。<br />
        /// a2：是否允许触发天穹街入区事件，仅在阶段变化时更新。
        /// </summary>
        SetIshgardRestorationStage = 0x08FC,

        /// <summary>
        /// 设置苍穹街天工纪念碑的造型，重建阶段刷新且资源就绪时生效。<br />
        /// a1：时间轴索引，0–9 对应 step1 至 step10（SubId 12–21），其他值忽略。
        /// </summary>
        SetIshgardMonumentPose = 0x08FD,

        /// <summary>
        /// 设置对象的 FATE 交互资格。<br />
        /// a1：对象的 EntityId，可为 BattleNpc。<br />
        /// a2：交互标志，0 保留记录并禁止交互，移除记录用 0x0930。<br />
        /// bit0：是否允许非 BattleNpc 对象的 FATE 交互出现在选择列表。<br />
        /// bit1：是否在职业匹配且当前模式等级超过 FATE 上限时优先拒绝交互并提示 2074，否则按 bit0 判断。<br />
        /// bits2–7：用途待确认。<br />
        /// 仅在无记录且规则为 2、7、8、9 时，对事件物件检查等级、职业和前置任务 RequiredQuest2。
        /// </summary>
        SetFateInteractionFlags = 0x092F,

        /// <summary>
        /// 移除 0x092F 登记的 FATE 交互资格记录。<br />
        /// a1：对象的 EntityId。
        /// </summary>
        RemoveFateInteractionEntry = 0x0930,

        /// <summary>
        /// 更新已有 FATE 的状态与提示。重复通知仍可刷新提示和处理等级同步，但不刷新发起和交付 NPC。<br />
        /// a1：FateId。<br />
        /// a2：状态。<br />
        /// 0、1：不参与最近目标筛选。0 为初始值，1 可见于 0x0934 登记前。<br />
        /// 2：检查解除同步，不显示发起或交付标记。<br />
        /// 3：准备，检查解除同步，仅显示发起标记。<br />
        /// 4：进行中，到达或超出区域边界时检查解除同步。<br />
        /// 5、6：分别标记成功、失败。5 可替换目标文本，4–6 均可显示交付标记。<br />
        /// 7、8：分别为成功、失败结束，可显示对应横幅，停止显示发起和交付标记。<br />
        /// 9：用途待确认。<br />
        /// 10：可见于 0x0935 移除后，随后回到 0。<br />
        /// 中间阶段的正式名称待确认。
        /// </summary>
        SetFateState = 0x0931,

        /// <summary>
        /// 显示获得物品消息。<br />
        /// a1：物品编号或模板参数 1。<br />
        /// a2：数量或模板参数 2。<br />
        /// a3：LogMessage 行号，0 自动选择 2010（单件）或 2011（多件），0xFFFFFFFF 不显示日志。<br />
        /// a4、a5：模板参数 3、4，a5 仅 ActorControlSelf 提供。
        /// </summary>
        FateReceiveItem = 0x0932,

        /// <summary>
        /// 更新角色所属的 FATE 并请求刷新角色。<br />
        /// a1：FateId。
        /// </summary>
        SetActorFateId = 0x0933,

        /// <summary>
        /// 创建并登记 FATE，已登记的同编号 FATE 忽略。<br />
        /// a1：FateId。<br />
        /// a2：初始是否有额外奖励，后续可更新。
        /// </summary>
        RegisterFate = 0x0934,

        /// <summary>
        /// 移除 FATE，解除对它的同步和关注。<br />
        /// a1：FateId。
        /// </summary>
        RemoveFate = 0x0935,

        /// <summary>
        /// 移除已登记的 FATE（旧版，现用 0x0935）。<br />
        /// a1：FateId。
        /// </summary>
        FateEnd = 0x0936,

        /// <summary>
        /// 设置 FATE 发起目标与备用位置。仅在 FATE 的 bit7 已设置且目标改变时更新。<br />
        /// a1：FateId。<br />
        /// a2：MotivationNpc 的 EntityId，0xE0000000 清除目标。<br />
        /// a3：BNpcName 行号，目标不可用时用作地图标记的备用名称。<br />
        /// a4、a5、a6：备用位置 X、Y（高度）、Z，单位 0.001 米。
        /// </summary>
        SetFateInitiator = 0x0937,

        /// <summary>
        /// 设置 FATE 交付目标。仅在 FATE 的 bit7 已设置且目标改变时更新。<br />
        /// a1：FateId。<br />
        /// a2：ObjectiveNpc 的 EntityId，0xE0000000 清除目标。
        /// </summary>
        SetFateDeliveryNpc = 0x0938,

        /// <summary>
        /// 显示物品获得的系统日志和飘字。<br />
        /// a1：物品编号，0 不显示。<br />
        /// a2：获得数量。单件使用 LogMessage 2071，多件使用 2072。数量为 0 时仅在存在防沉迷收益限制时显示提示。
        /// </summary>
        ShowItemGain = 0x0939,

        /// <summary>
        /// 切换当前同步的 FATE。<br />
        /// a1：SyncedFateId，0 退出当前同步。
        /// </summary>
        SetSyncedFate = 0x093A,

        /// <summary>
        /// 显示物品获得日志，按类型附加提示。<br />
        /// a1：提示类型。0 无标题，1 获得触媒，2 获得水晶，3–6 获得宝物，其他值仅显示日志。<br />
        /// a2：物品编号。<br />
        /// a3：获得数量，0 不显示额外提示。仅普通物品的类型 2、4–6 提示保留数量。
        /// </summary>
        ShowItemGainWithTreasure = 0x093B,

        /// <summary>
        /// 更新 FATE 进度与目标计数。<br />
        /// a1：FateId。<br />
        /// a2：进度（FateContext.Progress）。<br />
        /// a3：类型 12 的目标计数。仅在 FATE 的 bit18 已设置且 a3 非零时更新。
        /// </summary>
        SetFateProgress = 0x093C,

        /// <summary>
        /// 显示 FATE 屏幕横幅。<br />
        /// a1：FateId。<br />
        /// a2：ScreenImage 行号，为 0 时不显示。
        /// </summary>
        ShowFateScreenImage = 0x093D,

        /// <summary>
        /// 显示物品获得或背包已满提示。<br />
        /// a1：是否获得物品，失败时显示 LogMessage 4658。<br />
        /// a2：成功时仅值 1 额外显示获得徽章物品的提示，不显示数量。<br />
        /// a3：物品编号。<br />
        /// a4：获得数量，仅成功时使用。
        /// </summary>
        ItemGainResult = 0x093E,

        /// <summary>
        /// 仅在本机处于指定 FATE 范围内时显示日志。<br />
        /// a1：FateId。<br />
        /// a2：LogMessage 行号。<br />
        /// a3–a6：依次为文本参数 1–4。
        /// </summary>
        ShowFateMessage = 0x093F,

        /// <summary>
        /// 设置 FATE 的自定义地图标记位置，保留 FATE 中心坐标。<br />
        /// a1：FateId。<br />
        /// a2、a3、a4：依次为 X、Y（高度）、Z，单位 0.001 米。
        /// </summary>
        SetFateMapMarker = 0x0940,

        /// <summary>
        /// 清空指定 FATE 的关联对象列表，保留 FATE 本身。<br />
        /// a1：FateId。
        /// </summary>
        ClearFateObjectTracking = 0x0941,

        /// <summary>
        /// 刷新指定 FATE 的事件物件。<br />
        /// a1：FateId，必须非零且已登记。
        /// </summary>
        RefreshFateObjects = 0x0942,

        /// <summary>
        /// 更新参加的 FATE 及飞行限制。<br />
        /// a1：FateId，0 解除参加及飞行限制。<br />
        /// a2：是否限制在该 FATE 中飞行，仅在参加编号变化时更新。
        /// </summary>
        SetFateParticipation = 0x0943,

        /// <summary>
        /// 同步指定生产职业的精分解等级。<br />
        /// a1：ClassJob 行号。<br />
        /// a2：精分解等级（单位为 0.01 级）。
        /// </summary>
        SetDesynthesisLevel = 0x0960,

        /// <summary>
        /// 同步幻巧战和幻巧拼图的每周进度。<br />
        /// a1：Unix 时间戳（秒），以北京时间周二 16 时为周界。<br />
        /// a2：进度。跨周或值为 0 时显示「挑战幻巧战：未达成」。<br />
        /// 本周为 3 时显示「挑战幻巧战（额外机会）：未达成」。<br />
        /// 本周为 1 或 4 时显示「挑战幻巧拼图：未达成」，其余非零值显示「挑战幻巧拼图：已达成」。
        /// </summary>
        SetFauxHollowsState = 0x09C4,

        /// <summary>
        /// 同步战果记录界面的登记状态，与 0x0B55 的道具登记状态独立。<br />
        /// a1：bits1–31 对应 MYCWarResultNotebook 行 1–31。<br />
        /// a2：bits0–23 对应行 32–55，其中 51–55 为占位行。
        /// </summary>
        SetFieldRecordRegistration = 0x0A28,

        /// <summary>刷新新月岛货币界面的持有量与上限，无参数。</summary>
        RefreshOccultCrescentCurrency = 0x0A5A,

        /// <summary>
        /// 显示获得新月岛知识的通知。本机正在执行动作 43141 时延后显示。<br />
        /// a1：MKDLore 的 UnlockLink 值。
        /// </summary>
        NotifyOccultCrescentKnowledge = 0x0A5B,

        /// <summary>
        /// 显示动态事件结果横幅。<br />
        /// a1：动态事件槽索引 0–15。<br />
        /// a2：是否成功。<br />
        /// a3：是否贡献足够，仅成功时检查。贡献不足时提示无法取得报酬（LogMessage 9633）。
        /// </summary>
        DynamicEventResult = 0x0A8C,

        /// <summary>
        /// 动态事件单挑邀请。<br />
        /// a1：动态事件槽索引 0–15。
        /// </summary>
        OpenDynamicEventDuelInvitation = 0x0A8D,

        /// <summary>
        /// 关闭动态事件单挑邀请。<br />
        /// a1：动态事件槽索引 0–15。
        /// </summary>
        CloseDynamicEventDuelInvitation = 0x0A8E,

        /// <summary>
        /// 显示单挑抽选结果，仅限类型 2 的动态事件。<br />
        /// a1：动态事件槽索引 0–15。<br />
        /// a2：是否获选。获选显示 LogMessage 9671，未获选显示 9670。
        /// </summary>
        DynamicEventDuelLotteryResult = 0x0A8F,

        /// <summary>
        /// 动态事件截止时间。<br />
        /// a1：动态事件槽索引 0–15。<br />
        /// a2：服务器截止时间戳，单位秒。<br />
        /// a3：战斗阶段的倒计时上限，单位为秒。0 使用资源表的默认时长。
        /// </summary>
        SetDynamicEventDeadline = 0x0A90,

        /// <summary>
        /// 动态事件完成进度。<br />
        /// a1：动态事件槽索引 0–15。<br />
        /// a2：完成进度百分比，接收时不限制在 0–100。
        /// </summary>
        SetDynamicEventProgress = 0x0A91,

        /// <summary>
        /// 触发事件敌人出现脚本。<br />
        /// a1：EventHandlerId。<br />
        /// a2–a6：依次为 OnPopEnemy 参数 1–5。
        /// </summary>
        EventPopEnemy = 0x0AF0,

        /// <summary>恢复事件场景的音画与选项，无参数。</summary>
        FinishEventSceneOptions = 0x0AF2,

        /// <summary>推进事件与集体动作任务，无参数。</summary>
        UpdateEventSceneTasks = 0x0AF3,

        /// <summary>暂停并复位事件音乐，无参数。</summary>
        ResetEventBgm = 0x0AF4,

        /// <summary>
        /// 向指定事件处理器传递控制数据。a2–a5 由事件决定，以下为任务 71041「幻境武器的最终形态」的战斗记忆进度提示。<br />
        /// a1：EventHandlerId。<br />
        /// a2：战斗记忆目标。0 跳过，5–39 副本挑战，40–63 指定对象讨伐，64–69 危命任务最高评价。<br />
        /// a3：本次进度。<br />
        /// a4：比较值，来源待确认。与 a3 相等时跳过。<br />
        /// a5：目标进度，目标 5–63 要求 1 次，64–69 要求 5 次。仅 a3 等于 a5 时重新检查整组目标的本地进度。<br />
        /// 整组完成后，目标 40–69 立即显示横幅，目标 5–39 仅在下一次区域过渡为模式 13 且复查仍已完成时显示。
        /// </summary>
        EventHandlerControl = 0x0AF5,

        /// <summary>
        /// 更新单项战果记录道具的登记状态。<br />
        /// a1：分组号，每组 32 项。<br />
        /// a2：选择掩码，索引为 a1 × 32 加最低置位的位号。掩码为 0 时选中下一组首项。<br />
        /// a3：是否已登记。
        /// </summary>
        SetFieldRecordItem = 0x0B54,

        /// <summary>
        /// 同步战果记录道具的 55 项登记状态，其中索引 1–50 有对应道具。<br />
        /// a1：bits0–31 对应索引 0–31。<br />
        /// a2：bits0–22 对应索引 32–54。<br />
        /// a3、a4：第三、第四组掩码，当前未使用。
        /// </summary>
        SetFieldRecordItems = 0x0B55,

        /// <summary>
        /// 处理当前事件的 Lua 协程应答。<br />
        /// a1：是否继续协程，否则进入事件结束处理。<br />
        /// a2–a5：依次为返回值 1–4（有符号整数）。<br />
        /// a6：返回值个数，非零时同时登记应答记录。
        /// </summary>
        ResumeEventCoroutine = 0x0BB8,

        /// <summary>
        /// 更新冒险者铭牌资料的时间戳。<br />
        /// a1：CurrentCharaCardData 中的时间戳。
        /// </summary>
        SetAdventurerPlateTimestamp = 0x0C1C,

        /// <summary>
        /// 冒险者铭牌肖像保存结果。<br />
        /// a1：0 表示成功，应用临时肖像，其他值通知保存失败。无论成败均清除临时肖像。
        /// </summary>
        PortraitSaveResponse = 0x0C1D,

        /// <summary>
        /// 冒险者铭牌资料保存结果。<br />
        /// a1：结果码。0 成功，失败时提示 5878。5 为无效数据，29 追加装备与铭牌不一致的提示。<br />
        /// a2：操作类型。1 应用肖像，2 个人信息，3 铭牌样式，4 公开范围，仅这四种显示成功提示。<br />
        /// 5 在更新搜索备注时补建缺失或因幻想药重置的铭牌。0 的具体操作待确认。<br />
        /// a3：铭牌时间戳。成功且临时资料有效时生效，同时应用角色外观并清除幻想药重置标志。
        /// </summary>
        AdventurerPlateSaveResponse = 0x0C1E,

        /// <summary>清除冒险者铭牌的肖像，保留其他资料。</summary>
        ClearAdventurerPortrait = 0x0C1F,

        /// <summary>重置无人岛采集物件，按当前采集模式和岛屿条件将可用项设为 2，其余设为 1，刷新可见性和小地图。</summary>
        ResetIslandGatheringObjects = 0x0C80,

        /// <summary>
        /// 更新无人岛采集物件状态。<br />
        /// a1、a2：各更新一个物件，低 12 位为列表下标，bits12–15 为状态。状态 5 跳过该项。其余值更新物件和小地图图标。
        /// </summary>
        SetIslandGatheringObjects = 0x0C81,

        /// <summary>
        /// 同步无人岛经验与开拓等级。<br />
        /// a1：本次获得经验。<br />
        /// a2：当前经验。<br />
        /// a3：当前开拓等级。<br />
        /// a4：是否显示获得经验的浮字。<br />
        /// a5：是否播放升级提示和特效，并刷新岛屿物件。<br />
        /// a6：显示浮字与特效的角色 EntityId。
        /// </summary>
        SetIslandExperience = 0x0C82,

        /// <summary>
        /// 更新无人岛工房干劲。<br />
        /// a1：当前干劲。
        /// </summary>
        SetIslandWorkshopGroove = 0x0C83,

        /// <summary>
        /// 设置无人岛开拓区域等级。<br />
        /// a1：开拓区域等级。
        /// </summary>
        SetIslandDevelopmentArea = 0x0C84,

        /// <summary>
        /// 设置无人岛道路与地面外观。<br />
        /// a1、a2、a3：依次为道路、地面和坡道的外观编号。
        /// </summary>
        SetIslandRoadAppearance = 0x0C85,

        /// <summary>
        /// 刷新无人岛探索队界面。<br />
        /// a1：是否在刷新后追加本次委托修改成功的提示。
        /// </summary>
        RefreshIslandExpedition = 0x0C86,

        /// <summary>
        /// 开关无人岛探索委托编辑窗口。<br />
        /// 窗口已打开时关闭，否则按当前探索队的委托重建选项。没有委托时默认探索 1 天。
        /// </summary>
        IslandExpeditionEditResponse = 0x0C87,

        /// <summary>刷新无人岛素材出售界面的素材持有量与货币。</summary>
        RefreshIslandMaterialSales = 0x0C88,

        /// <summary>清除无人岛工房供需缓存，标记供需资料需要重算，刷新相关界面和访客权限。</summary>
        RefreshIslandSupplyDemand = 0x0C89,

        /// <summary>
        /// 更新无人岛地标建设状态。<br />
        /// a1：MJILandmarkPlace 槽位。<br />
        /// a2：MJILandmark 行号。<br />
        /// a3：距完工的小时数。<br />
        /// a4：是否正在建设。<br />
        /// a5：旋转方向 0–3。
        /// </summary>
        SetIslandLandmark = 0x0C8A,

        /// <summary>
        /// 更新无人岛工房建设状态。<br />
        /// a1：工房槽位。<br />
        /// a2：MJIBuildingPlace 位置编号。<br />
        /// a3：实际建筑等级。<br />
        /// a4：外观等级，对应 MJIBuilding 第 1 行的子行号（从 0 开始）。<br />
        /// a5：距完工的小时数。<br />
        /// a6：是否正在建设。
        /// </summary>
        SetIslandWorkshop = 0x0C8B,

        /// <summary>
        /// 切换所有已建成的无人岛工房周围的角色组，组号变化时重新生成角色。<br />
        /// a1：是否使用常规组（5 人）。替代组按工房外观等级（0x0C8B 的 a4）区分，一级 2 人，其余 3 人。<br />
        /// 具体切换条件待确认，工房休息日由日程另行同步。
        /// </summary>
        SetIslandWorkshopActorGroup = 0x0C8C,

        /// <summary>
        /// 更新无人岛探索委托所建设状态。<br />
        /// a1：探索委托所槽位。<br />
        /// a2：MJIBuildingPlace 位置编号。<br />
        /// a3：实际建筑等级。<br />
        /// a4：外观等级，对应 MJIBuilding 第 2 行的子行号（从 0 开始）。<br />
        /// a5：距完工的小时数。<br />
        /// a6：是否正在建设。
        /// </summary>
        SetIslandExpeditionBuilding = 0x0C8D,

        /// <summary>
        /// 解锁无人岛收纳袋材料。<br />
        /// a1：MJIItemPouch 索引。
        /// </summary>
        UnlockIslandMaterial = 0x0C8E,

        /// <summary>
        /// 更新无人岛小屋等级与外观。<br />
        /// a1：小屋等级。<br />
        /// a2：小屋外观编号。
        /// </summary>
        SetIslandCabin = 0x0C8F,

        /// <summary>
        /// 统一无人岛小屋与开拓区外观。<br />
        /// a1：小屋等级。<br />
        /// a2：小屋、道路、地面和坡道共用的外观编号。
        /// </summary>
        SetIslandVillageAppearance = 0x0C90,

        /// <summary>
        /// 登记无人岛放养宠物。<br />
        /// a1：放养槽位 0–49。<br />
        /// a2：宠物 EntityId，0xE0000000 不登记。<br />
        /// a3：Companion 行号。<br />
        /// a4：放养区域编号 1–14。
        /// </summary>
        SetIslandMinionSlot = 0x0C91,

        /// <summary>
        /// 收回无人岛放养宠物。<br />
        /// a1：放养槽位，收回首个匹配的宠物。<br />
        /// a2：Companion 行号，用于收回提示和界面响应。
        /// </summary>
        RemoveIslandMinion = 0x0C92,

        /// <summary>清空无人岛放养宠物。</summary>
        ClearIslandMinions = 0x0C93,

        /// <summary>
        /// 设置无人岛返回许可。<br />
        /// a1：是否允许登录或退出副本时通过 Warp 131497 的返回检查。
        /// </summary>
        SetIslandSanctuaryReturnAllowed = 0x0C94,

        /// <summary>
        /// 设置无人岛开拓进度。<br />
        /// a1：MJIProgress 行号。
        /// </summary>
        SetIslandDevelopmentProgress = 0x0C95,

        /// <summary>
        /// 设置无人岛访客权限。<br />
        /// a1：bit0、bit1、bit2 分别表示是否允许好友、部队成员和小队成员进入。
        /// </summary>
        SetIslandEntryPermissions = 0x0C96,

        /// <summary>
        /// 设置无人岛牧场等级。<br />
        /// a1：牧场建设等级。
        /// </summary>
        SetIslandPastureLevel = 0x0C97,

        /// <summary>
        /// 更新无人岛牧场升级与托管状态。<br />
        /// a1：距完工的小时数。<br />
        /// a2：是否正在建设。<br />
        /// a3：是否可使用牧场托管。
        /// </summary>
        SetIslandPastureCare = 0x0C98,

        /// <summary>
        /// 设置无人岛农田等级。<br />
        /// a1：农田建设等级。
        /// </summary>
        SetIslandFarmLevel = 0x0C99,

        /// <summary>
        /// 更新无人岛作物与托管状态。<br />
        /// a1：农田槽位。<br />
        /// a2：MJICropSeed 行号，0 表示未播种。<br />
        /// a3：bits24–31 为生长阶段，bits16–23 为水分，bits0–7 为托管收获量。<br />
        /// a4：农田状态，bit0 表示是否托管。每块托管农田每日费用为 5。
        /// </summary>
        SetIslandCrop = 0x0C9A,

        /// <summary>
        /// 更新无人岛农田升级与托管状态。<br />
        /// a1：距完工的小时数。<br />
        /// a2：是否正在建设。<br />
        /// a3：是否可使用农田托管。
        /// </summary>
        SetIslandFarmCare = 0x0C9B,

        /// <summary>
        /// 播放无人岛农田操作特效。<br />
        /// a1：农田槽位 0–19。以包头角色为操作人，在该田地位置播放特效。
        /// </summary>
        PlayIslandFarmingReaction = 0x0C9C,

        /// <summary>
        /// 显示无人岛访客提示。<br />
        /// a1：LogMessage 行号。<br />
        /// a2、a3：分别为玩家 ContentId 的高、低 32 位。
        /// </summary>
        ShowIslandVisitorMessage = 0x0C9D,

        /// <summary>
        /// 显示无人岛捕捉或放生结果。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：提示 9975–9978 和 10149 使用的动物 BNpcName 行号。<br />
        /// a3：仅提示 9975 使用，表示无效捕捉道具的 Item 行号。
        /// </summary>
        ShowIslandAnimalResult = 0x0C9E,

        /// <summary>
        /// 锁定无人岛收纳袋材料。<br />
        /// a1：MJIItemPouch 索引。
        /// </summary>
        LockIslandMaterial = 0x0C9F,

        /// <summary>结束无人岛制作配方界面的等待并刷新。</summary>
        FinishIslandRecipeWait = 0x0CA0,

        /// <summary>
        /// 播放无人岛管弦乐曲。<br />
        /// a1：Orchestrion 行号。<br />
        /// a2：是否显示本机播放提示。<br />
        /// a3：是否抑制播放提示，优先于 a2。
        /// </summary>
        PlayIslandOrchestrion = 0x0CA1,

        /// <summary>
        /// 停止无人岛管弦乐曲。<br />
        /// a1：停止提示使用的曲目编号。<br />
        /// a2：是否显示停止提示。
        /// </summary>
        StopIslandOrchestrion = 0x0CA2,

        /// <summary>
        /// 开始无人岛庭具编辑的应答。<br />
        /// a1：结果码。0 继续检查编辑条件和权限，其他值退出并通知失败。
        /// </summary>
        IslandOutdoorEditResponse = 0x0CA4,

        /// <summary>
        /// 刷新无人岛庭具编辑界面。<br />
        /// a1：是否同时更新庭具布局。
        /// </summary>
        RefreshIslandOutdoorLayout = 0x0CA5,

        /// <summary>
        /// 结束无人岛庭具槽编辑。<br />
        /// a1：庭具索引。<br />
        /// a2：是否保留庭具。保留时结束预览并解除布局编辑标记，否则清除对应槽和已生成的庭具。
        /// </summary>
        FinishIslandOutdoorSlotEdit = 0x0CA6,

        /// <summary>
        /// 确认无人岛庭具位置与朝向。<br />
        /// a1：庭具索引，位置和旋转取本机编辑结果。<br />
        /// a2：放养区域编号，0 表示空或不可放置区域，1–15 查 MJIMinionPopAreas，16 使用特殊对象索引 90。
        /// </summary>
        ConfirmIslandOutdoorTransform = 0x0CA7,

        /// <summary>
        /// 将当前编辑的无人岛庭具恢复到原位置。<br />
        /// a1：庭具索引。
        /// </summary>
        RestoreIslandOutdoorTransform = 0x0CA8,

        /// <summary>
        /// 选择无人岛庭具配置区域。<br />
        /// a1：MJIGardenscaping 行号 0–6。
        /// </summary>
        SetIslandOutdoorArea = 0x0CA9,

        /// <summary>提示无人岛庭具投影可用。</summary>
        NotifyIslandOutdoorGlamour = 0x0CAA,

        /// <summary>
        /// 设置无人岛庭具和宠物显示区域。<br />
        /// a1：MJIMinionPopAreas 行号。16 跳过常规区域检查，其余无效选择归为 0。<br />
        /// a2：区域未变时是否跳过重复请求。
        /// </summary>
        SetIslandDisplayArea = 0x0CAB,

        /// <summary>逐项提示无人岛在建地标、工房和探索委托所距完工的小时数。</summary>
        ShowIslandConstructionNotice = 0x0CAD,

        /// <summary>提示无人岛探索队新增的可获得素材，并关闭探索队界面。</summary>
        ShowIslandExpeditionMaterialNotice = 0x0CAE,

        /// <summary>
        /// 处理玩家间修理委托结果。<br />
        /// a1：结果码 1–10，选择对应的修理提示。<br />
        /// a2：另一名玩家的 EntityId。结果 6 需找到对方才收尾，10 仅在本机收尾。
        /// </summary>
        RepairRequestStatus = 0x0CDA,

        /// <summary>收到玩家修理委托，委托人为包头角色。</summary>
        ReceiveRepairRequest = 0x0CDB,

        /// <summary>通知修理委托可以处理。</summary>
        RepairRequestReady = 0x0CDC,

        /// <summary>关闭修理委托对话，清除请求状态和条件 39 后重开窗口。</summary>
        RepairRequestUiControl = 0x0CDD,

        /// <summary>清除修理请求并通知界面，省略 0x0CDD 的首次窗口通知。</summary>
        ClearRepairRequest = 0x0CDE,

        /// <summary>
        /// 设置多变迷宫探索记录完成状态。<br />
        /// a1：从 0 开始的位索引，对应 VVDNotebookContents 行号减 1。<br />
        /// a2：是否已完成该条记录。
        /// </summary>
        SetVariantDungeonRecord = 0x0CE4,

        /// <summary>删除传送收藏项成功后显示提示 5825，传送窗口已打开时刷新。参数不含被删目的地。</summary>
        RemoveTeleportFavoriteMessage = 0x0D16,

        /// <summary>
        /// 准备过场动画。<br />
        /// a1：Cutscene 行号。
        /// </summary>
        PrepareCutscene = 0x0D48,

        /// <summary>
        /// 取消准备中的过场动画。<br />
        /// a1：Cutscene 行号，0 表示全部。
        /// </summary>
        CancelPreparedCutscene = 0x0D49,

        /// <summary>解除角色特殊隐藏，无参数。</summary>
        ReleaseActorRenderSuppression = 0x0D4A,

        /// <summary>
        /// 同步莫古莫古大收集活动资料。<br />
        /// a1：CSBonusSeason 行号。<br />
        /// a2：周目标周期起始时间，单位为秒。<br />
        /// a3：最新兑换商店的章节。<br />
        /// a4：是否开放兑换商店。<br />
        /// a5：是否开放活动目标。
        /// </summary>
        SetMoogleCollectionEvent = 0x0D7A,

        /// <summary>
        /// 同步莫古莫古大收集活动资料。<br />
        /// a1：CSBonusSeason 行号。<br />
        /// a2：每周目标周期的起始时间，单位为秒。<br />
        /// a3：最新兑换商店的章节。当前脚本中 0、1 对应天文第一、二篇，2 不添加该入口。<br />
        /// a4：是否开放兑换商店。<br />
        /// a5：是否开放活动目标。
        /// </summary>
        UpdateMoogleCollectionEvent = 0x0D7B,

        /// <summary>
        /// 同步莫古莫古大收集活动资料，活动目标开放时额外提示活动举办中。<br />
        /// a1–a5：与 0x0D7B 相同。
        /// </summary>
        NotifyMoogleCollectionActive = 0x0D7C,

        /// <summary>
        /// 同步莫古莫古大收集活动资料后，若已有指南书数据则提示活动内容变动并关闭指南书。<br />
        /// a1–a5：与 0x0D7A 相同。
        /// </summary>
        NotifyMoogleCollectionChanged = 0x0D7D,

        /// <summary>
        /// 同步莫古莫古大收集活动资料后，若已有指南书数据则提示活动目标更新并关闭指南书。<br />
        /// a1–a5：与 0x0D7A 相同。
        /// </summary>
        NotifyMoogleCollectionTargets = 0x0D7E,

        /// <summary>
        /// 提示领取莫古莫古大收集奖励。登录后需已解锁指南书，登录前排队的通知在登录时检查活动目标是否开放。<br />
        /// a1：指南书分类和通知优先级。0–3 依次为常规任务、每周任务、每周小莫古挑战、莫古莫古挑战，越界时打开常规任务。<br />
        /// 指南书未激活且无通知正在处理时，分类大于队首的新通知插到队首，否则追加到队尾。<br />
        /// 按队首通知的服务器时间倒计时 30 秒。点击时若指南书无对应活动期数则清空队列。<br />
        /// a2：用途待确认，不影响分类导航。
        /// </summary>
        NotifyMoogleCollectionReward = 0x0D7F,

        /// <summary>
        /// 同步宇宙探索提示与访问记录。<br />
        /// a1：状态标志。<br />
        /// bit0、bit1：分别抑制可领取探索任务和紧急探索任务的重复提示。<br />
        /// bit4、bit5：分别抑制宇宙飞线和全息投影装置解锁提示。<br />
        /// bit6：完成当前星球的机甲行动前置任务（WKSFunction 第 8 行）后，控制机甲驾驶员招募提示和当前开发等级新增探索轨迹的统计。<br />
        /// bit7：是否已完成宇宙赞誉委托的首次访问说明。<br />
        /// bit8：是否开放「宇宙研究」按钮。功能 8 已开放且研究可用时，未置位则研明威显示金色感叹号，置位后仅在有职业可提升研究等级时显示。<br />
        /// 其余位的用途待确认。
        /// </summary>
        SetCosmicPlayerFlags = 0x0DAC,

        /// <summary>
        /// 设置宇宙探索鱼饵。<br />
        /// a1：当前鱼饵编号。<br />
        /// a2：bit0 置位显示提示 10784，否则显示 3522。
        /// </summary>
        SetCosmicBait = 0x0DAD,

        /// <summary>
        /// 同步星内以太之光交感状态。<br />
        /// a1：第 n 位表示是否已解锁 WKSAetheryte 第 n+1 行。
        /// </summary>
        SetCosmicAetheryteUnlocks = 0x0DAE,

        /// <summary>清除宇宙赞誉全息影像的七席展示及名单。</summary>
        ClearCosmicCommendationImages = 0x0DB6,

        /// <summary>
        /// 设置宇宙赞誉全息影像姿势。<br />
        /// a1、a2：玩家 ContentId 的高、低 32 位。<br />
        /// a3：姿势编号。0 为普通站姿，1–6 对应 pose01–06，其他值忽略。
        /// </summary>
        SetCosmicCommendationPose = 0x0DB7,

        /// <summary>
        /// 开始宇宙探索数据统计期。<br />
        /// a1：统计截止时间的 Unix 秒数，用于提示 10792。
        /// </summary>
        BeginCosmicStatisticsPeriod = 0x0DB8,

        /// <summary>
        /// 设置宇宙赞誉展示截止时间。<br />
        /// a1：旧星球全息影像名单的展示截止时间，单位为 Unix 秒。
        /// </summary>
        SetCosmicCommendationDeadline = 0x0DB9,

        /// <summary>宇宙探索过场播放失败时关闭开发历史记录窗口。</summary>
        CosmicCutsceneFailed = 0x0DC0,

        /// <summary>清除宇宙探索开发等级变更的即时或延后请求，无参数。</summary>
        ClearCosmicDevelopmentRequest = 0x0DCA,

        /// <summary>
        /// 显示宇宙任务横幅。<br />
        /// a1：ScreenImage 行号。
        /// </summary>
        ShowCosmicMissionScreenImage = 0x0DD4,

        /// <summary>
        /// 设置临时探索任务再受理限制。<br />
        /// a1：从 0 开始的职业索引。<br />
        /// a2：WKSMissionUnit 行号。<br />
        /// a3：是否限制再次受理。放弃任务后须先完成其他任务才可重新受理。
        /// </summary>
        SetCosmicMissionReacceptance = 0x0DD5,

        /// <summary>
        /// 设置宇宙任务分数。<br />
        /// a1：当前任务分数。
        /// </summary>
        SetCosmicMissionScore = 0x0DD6,

        /// <summary>
        /// 更新宇宙任务评级与结果。<br />
        /// a1：0 无评级，1 铜，2 银，3 金，5 失败。4 将两阶段紧急探索任务的追踪进度置为 100%，不改变阶段或交纳标记，具体名称待确认。<br />
        /// a2：类型 8 计时目标的结算时刻（服务器绝对秒数），其他目标类型的用法待确认。<br />
        /// 结果窗口显示截止时间减去 a2 的剩余秒数，负值按 0 显示。截止前 a2 为 0 时，任务列表改用当前服务器时间。<br />
        /// a1 非零且剩余秒数达到银、金门槛时点亮对应标记。目标为类型 8 或评级为金星时停用追踪倒计时。
        /// </summary>
        SetCosmicMissionResult = 0x0DD7,

        /// <summary>
        /// 切换宇宙任务目标阶段。<br />
        /// a1：新阶段索引。切换前按旧目标的 WKSMissionToDoRecover 配置延长截止时间和追踪计时器。
        /// </summary>
        SetCosmicMissionPhase = 0x0DD8,

        /// <summary>结束宇宙任务。原评级不为失败且没有任务完成记录时，提示解锁机甲行动、探索成果和探索轨迹。</summary>
        FinishCosmicMission = 0x0DD9,

        /// <summary>清除宇宙任务与界面缓存。</summary>
        ClearCosmicMission = 0x0DDA,

        /// <summary>关闭宇宙任务选择窗口。</summary>
        CloseCosmicMissionSelection = 0x0DDB,

        /// <summary>
        /// 标记宇宙任务目标完成并显示结果。评级为 1–3 时提示目标完成并通知汇报。<br />
        /// 此后不再生成当前任务的地图标记，也不再提示剩余 60 秒和 30 秒。
        /// </summary>
        CompleteCosmicMissionObjectives = 0x0DDC,

        /// <summary>
        /// 限制宇宙任务操作。<br />
        /// a1：是否额外禁止受理、汇报和放弃任务。
        /// </summary>
        SetCosmicMissionOperationRestrictions = 0x0DDD,

        /// <summary>
        /// 同步宇宙紧急情况进度。<br />
        /// a1、a2：分别为区域 0 和 1 的累计进度，各自的目标值来自 WKSEmergencyProblem。<br />
        /// a3：MassivePcContentBattleTalk 行号。阶段 3 且行号非零时显示邀请提示并请求子行 0。
        /// </summary>
        SetCosmicEmergencyProgress = 0x0DE0,

        /// <summary>
        /// 播放宇宙紧急情况战场对话。<br />
        /// a1：MassivePcContentBattleTalk 行号。<br />
        /// a2：起始子行号。当前无法显示时排队，按对话持续时间推进。
        /// </summary>
        CosmicEmergencyBattleTalk = 0x0DE1,

        /// <summary>
        /// 设置宇宙日常成果时间基准并刷新当前星球的成果。<br />
        /// a1：本轮起始时间（Unix 秒），86400 秒后重置。
        /// </summary>
        SetCosmicDailyTimeBase = 0x0DE8,

        /// <summary>
        /// 显示宇宙探索成果与日常奖励。<br />
        /// a1：WKSAchievement 行号。0xFFFF 表示日常档位通知。<br />
        /// a2–a6：日常奖励档位（WKSAchievementDailyDefine 行号），0 跳过。
        /// </summary>
        ShowCosmicAchievementRewards = 0x0DE9,

        /// <summary>
        /// 更新宇宙探索成果进度。<br />
        /// a1：WKSAchievement 行号。<br />
        /// a2：星球列表索引 0–3，仅在首次登记时使用。<br />
        /// a3：累计进度，最多计至目标值。<br />
        /// a4：是否勾选完成，未完成项排在前面。
        /// </summary>
        SetCosmicAchievementProgress = 0x0DEA,

        /// <summary>
        /// 处理机甲驾驶员申请。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：子命令。<br />
        /// 1 打开申请冲突确认框，2 记录申请和职业，5 清除申请但保留职业。<br />
        /// 11 请求角色序列事件，12 在报名开放且地面传送未开放时清除已提交的申请，13 关闭确认框。<br />
        /// a3：仅命令 2 使用，为申请时的 ClassJob 行号。重复提交不更新职业。
        /// </summary>
        CosmicMechaControl = 0x0DF2,

        /// <summary>
        /// 确认机甲驾驶或地面支援。<br />
        /// a2：是否获选为驾驶员，未获选时初始化地面支援。<br />
        /// a3：地面支援的 MassivePcContentBattleTalk 行号，0 不安排对白。<br />
        /// a4：对应对白的子行号。
        /// </summary>
        CosmicMechaParticipation = 0x0DF3,

        /// <summary>
        /// 更新机甲进度、贡献与地图标记。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：子命令，决定 a3–a5 的含义。<br />
        /// 1：a3 为阶段编号。2：a3 表示是否抑制切区后的自动序列请求。<br />
        /// 3：a3、a4 为当前进度和上限。5：a3 为贡献值。<br />
        /// 4、9：设置或移除地图标记。a3 为标记键，a4 为标记类型，命令 4 另检查 a5 是否等于 1。<br />
        /// 6、7、8：a3 为目标文本参数，a4 为当前值，6、8 还以 a5 为上限。
        /// </summary>
        CosmicMechaProgressControl = 0x0DF4,

        /// <summary>
        /// 更新获选驾驶员的机甲剧情状态。<br />
        /// a2：是否正在播放剧情。值为 0 时同时刷新当前阶段的布局。
        /// </summary>
        SetCosmicMechaStoryState = 0x0DF5,

        /// <summary>标记已获选的机甲驾驶员到达，按当前阶段提示事先调查或待命。</summary>
        CosmicMechaPilotArrived = 0x0DF6,

        /// <summary>
        /// 控制机甲场景对象与附属特效。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：子命令。<br />
        /// a3：已登记的场景对象 EntityId。<br />
        /// a4：命令 1 为 EObj 参数（0xFFFF 停用），2 表示是否显示，5、6 表示是否启用第二层附加布局，7 为新反应对象的 BaseId。<br />
        /// a5：仅命令 7 使用，表示附属对象的存活时间，单位为毫秒。
        /// </summary>
        CosmicMechaObjectControl = 0x0DF7,

        /// <summary>
        /// 批量移除机甲反应对象。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：模式。3 按生成组由远及近处理，4 使用内部计数且不重新排序。<br />
        /// a3：模式 3 的 PopRange 布局实例编号。<br />
        /// a4：模式 3 的移除数量上限，0 不处理。
        /// </summary>
        RemoveCosmicMechaObjectGroup = 0x0DF8,

        /// <summary>
        /// 设置当前机甲行动的报名与支援传送时段。<br />
        /// a2：1、5 预告报名，2、6、7 开放报名，3、8 开放地面支援传送。<br />
        /// 2、7 在已完成当前星球的机甲行动前置任务且 0x0DAC 的 bit6 已置位时显示招募提示 10830。<br />
        /// a3：预告时为报名开始时间，开放传送时为传送开始时间。<br />
        /// a4：预告时的报名截止时间。
        /// </summary>
        SetCosmicMechaEntryWindows = 0x0DF9,

        /// <summary>
        /// 更新机甲申请提示与协助奖励。<br />
        /// a1：命令 3、4 用于匹配事件的 WKSMechaEventData 行号。<br />
        /// a2：子命令。1 更新申请提示，2 更新协助奖励，3 关闭申请窗口，4 通知刷新确认框。<br />
        /// a3：命令 1 表示是否允许提示申请，命令 2 为协助员信用点加成的剩余任务次数。
        /// </summary>
        CosmicMechaPilotPrompt = 0x0DFA,

        /// <summary>
        /// 清除机甲参与状态与地图标记。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：是否清除驾驶状态。否时清理地面支援状态及场景对象。
        /// </summary>
        ClearCosmicMechaParticipation = 0x0DFB,

        /// <summary>
        /// 同步机甲活动和报名截止时间。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2–a4：依次为活动开始、活动结束和驾驶员报名截止的 Unix 秒数。
        /// </summary>
        SetCosmicMechaTimes = 0x0DFC,

        /// <summary>
        /// 处理机甲驾驶员申请应答。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：是否关闭确认框并结束等待。否时切换申请入口弹窗。
        /// </summary>
        CosmicMechaApplicationResponse = 0x0DFD,

        /// <summary>
        /// 切换机甲拖曳光束技能。<br />
        /// a1：是否启用替换。有当前事件时将动作 44921 替换为 44922。
        /// </summary>
        SetMechaTractorBeamVariant = 0x0DFE,

        /// <summary>
        /// 切换机甲任务目标与演出。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：目标变体 0–2，决定文本、地图标记和场景时间轴。3 为初始值，目标文本使用第一组。
        /// </summary>
        SetMechaObjectiveVariant = 0x0DFF,

        /// <summary>
        /// 执行宇宙探索机甲行动的反应对象交互，成功后回传 (a1, a3, 0, 0)。<br />
        /// a1：WKSMechaEventData 行号，须与已激活的机甲行动匹配。<br />
        /// a2：ReactionEventObject 行号，取子行 0，结合 ReactionEventObjectInfo 匹配处理器。处理器类型与资源行的对应关系待确认。<br />
        /// a3：交互参数。处理器类型 7、8 在该值非零时按 ActionId 匹配机甲动作快照和候选对象的动作列表。<br />
        /// 按技能范围及朝向判定，施法类型 2 为圆形，3、13 为扇形，4、12 为矩形。判定后清除快照，命中结果按 LayoutId 最多回报 5 组。
        /// </summary>
        ExecuteMechaInteraction = 0x0E00,

        /// <summary>
        /// 停止生成机甲反应对象。<br />
        /// a1：WKSMechaEventData 行号。停止生成后，在场景更新时清理已有反应对象。
        /// </summary>
        StopMechaReactionObjects = 0x0E01,

        /// <summary>
        /// 播放机甲指示器布局时间轴。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：三个指示器槽引用对象的时间轴索引。事件物件使用 SharedGroup 布局时间轴。
        /// </summary>
        PlayMechaIndicatorTimeline = 0x0E02,

        /// <summary>
        /// 切换机甲对象束缚状态。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：对象 EntityId。<br />
        /// a3：是否束缚对象。束缚时播放布局时间轴 5，解除时播放时间轴 6。
        /// </summary>
        SetMechaObjectLayoutState = 0x0E03,

        /// <summary>
        /// 切换野外探查器附加特效。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：是否启用第一组三个槽的附加布局特效。
        /// </summary>
        SetProbeExtraEffects = 0x0E04,

        /// <summary>
        /// 允许再次确认离开机甲活动范围。<br />
        /// a1：WKSMechaEventData 行号。
        /// </summary>
        SetMechaExitConfirmation = 0x0E05,

        /// <summary>宇宙抽奖的第三项请求仍在等待时标记完成，并解除再次抽奖的限制。</summary>
        CosmicLotteryRequestComplete = 0x0E06,

        /// <summary>
        /// 设置宇宙抽奖费用。<br />
        /// a1：宇宙好运道消耗的星球信用点数。<br />
        /// a2：宇宙好运爆消耗的好运票张数。
        /// </summary>
        SetCosmicLotteryCosts = 0x0E07,

        /// <summary>关闭宇宙抽奖窗口，通知抽奖事件并重置结果。</summary>
        CloseCosmicLottery = 0x0E08,

        /// <summary>清除宇宙抽奖结果与请求状态，保留当前费用。</summary>
        ResetCosmicLotteryResults = 0x0E09,

        /// <summary>
        /// 由大规模任务控制器在固定位置播放特效。<br />
        /// a1：VFX 行号。<br />
        /// a2、a3、a4：依次为压缩 X、Y（高度）、Z。<br />
        /// a5：强制回收时间（毫秒），0 关闭此计时。<br />
        /// a6：关联角色的 EntityId。0xE0000000 表示不关联，其他值须能找到对应角色。
        /// </summary>
        MassiveContentPositionVfx = 0x0E10,

        /// <summary>
        /// 由大规模任务控制器在两个对象间播放特效，两个对象都须存在。<br />
        /// a1：VFX 行号。<br />
        /// a2、a3：分别为来源和目标的 EntityId。<br />
        /// a4：强制回收时间（毫秒），0 关闭此计时。
        /// </summary>
        MassiveContentTargetVfx = 0x0E11,

        /// <summary>
        /// 同步宇宙研究分析进度。<br />
        /// a1：工具职业编号 1–11。<br />
        /// a2：研究类型编号 1–7。<br />
        /// a3：分析进度。
        /// </summary>
        SetCosmicResearchProgress = 0x0E24,

        /// <summary>
        /// 设置宇宙研究阶段。<br />
        /// a1：工具职业编号 1–11。<br />
        /// a2：阶段编号。
        /// </summary>
        SetCosmicResearchPhase = 0x0E25,

        /// <summary>
        /// 设置宇宙研究分析效率加成。<br />
        /// a1：计划阶段，1–4 依次为初级、中级、高级、最终计划。<br />
        /// a2：加成百分数。
        /// </summary>
        SetCosmicResearchEfficiency = 0x0E26,

        /// <summary>
        /// 设置宇宙探索职业任务的解锁条件。<br />
        /// a1：WKSMissionInfo 主行号，按职业查找 C、B、A 类任务的解锁条件。
        /// </summary>
        SetCosmicMissionInfo = 0x0E2E,

        /// <summary>
        /// 更新宇宙任务完成或金牌记录。<br />
        /// a1：指定位置的位图字节。<br />
        /// a2：字节下标 0–212。<br />
        /// a3：是否更新金牌记录，否则更新任务完成记录。仅普通完成位图中存在已完成任务时才设置首次完成标志。
        /// </summary>
        SetCosmicMissionCompletionFlags = 0x0E2F,

        /// <summary>
        /// 更新宇宙任务累计收集数量。<br />
        /// a1：累计收集数量。
        /// </summary>
        SetCosmicTotalCollectionCount = 0x0E30,

        /// <summary>
        /// 更新宇宙任务个人收集数量。<br />
        /// a1：个人收集数量。
        /// </summary>
        SetCosmicPersonalCollectionCount = 0x0E31,

        /// <summary>标记宇宙任务物品已交到指定存放点并刷新进度。</summary>
        CompleteCosmicDeliveryObjective = 0x0E32,

        /// <summary>
        /// 设置宇宙任务物品评价点。<br />
        /// a1：0、1 分别为普通、优质物品，鱼类对应一般、大尺寸。2–5 对应收藏价值的四个分档边界。<br />
        /// a2：WKSItemInfo 行号，0 忽略。<br />
        /// a3：对应的评价点。<br />
        /// a4：仅类型 2–5 使用，为该档的收藏价值边界。
        /// </summary>
        SetCosmicItemEvaluation = 0x0E33,

        /// <summary>
        /// 设置宇宙任务采集点数量目标。<br />
        /// a1：可采集的采集点总数，0 时跳过该目标的创建。
        /// </summary>
        SetCosmicGatheringPointTotal = 0x0E34,

        /// <summary>
        /// 同步宇宙任务采集点进度。<br />
        /// a1：当前数量，更新任务追踪中的采集点目标。
        /// </summary>
        SetCosmicGatheringPointProgress = 0x0E35,

        /// <summary>
        /// 更新宇宙任务旗标。<br />
        /// a1：职业索引。<br />
        /// a2：WKSMissionUnit 行号。<br />
        /// a3：任务旗标 MissionFlag。
        /// </summary>
        SetCosmicMissionFlags = 0x0E36,

        /// <summary>
        /// 设置宇宙探索职业累计得分。<br />
        /// a1：职业索引 0–10。<br />
        /// a2：该职业的累计得分。
        /// </summary>
        SetCosmicJobScore = 0x0E37,

        /// <summary>结束连续精制并关闭窗口。</summary>
        FinishContinuousExtraction = 0x0E38,

        /// <summary>
        /// 设置宇宙任务金星连锁次数。<br />
        /// a1：连锁次数，仅接受 0–5。
        /// </summary>
        SetCosmicGoldStarChain = 0x0E39,

        /// <summary>
        /// 设置星球遗物探索目标。<br />
        /// a1：当前组的 WKSTreasureInfo 子行号，0 仅清除当前目标。<br />
        /// a2：事件未挂起时，是否显示开始横幅并延后显示目标。关闭时安排恢复目标显示。
        /// </summary>
        SetCosmicRelicTarget = 0x0E42,

        /// <summary>
        /// 完成星球遗物解析。<br />
        /// a1：获得物品的 Item 行号，提示数量固定为 1。<br />
        /// a2：本机 ActionTimeline 行号。<br />
        /// 已有反应对象切换到共享时间轴状态 8，禁用交互，后续更新再回收。
        /// </summary>
        CosmicRelicAnalysisComplete = 0x0E43,

        /// <summary>
        /// 更新宇宙探索中单项熟练探索任务的最高评价。<br />
        /// a1：职业索引。<br />
        /// a2：WKSMissionUnit 行号。<br />
        /// a3：该任务的最高评价。<br />
        /// a4：职业内的记录槽号。所有职业中仅更新首个匹配项，未匹配时按 a1 和 a4 新增记录。
        /// </summary>
        SetCosmicMasterMissionRating = 0x0E4C,

        /// <summary>
        /// 设置额外熟练探索任务。<br />
        /// a1：职业索引。<br />
        /// a2：额外熟练探索任务编号。
        /// </summary>
        SetAdditionalCosmicMasterMission = 0x0E4D,

        /// <summary>
        /// 登记宇宙探索制作职业等级。<br />
        /// a1：ClassJob 行号，限 ClassJobCategory 33 的职业。<br />
        /// a2：等级，最高 100。
        /// </summary>
        SetCosmicCraftingLevel = 0x0E74,

        /// <summary>
        /// 移除宇宙探索制作职业等级。<br />
        /// a1：ClassJob 行号，清除两个职业槽中的匹配项。
        /// </summary>
        RemoveCosmicCraftingLevel = 0x0E75,

        /// <summary>清空宇宙探索两个制作职业槽中的等级记录。</summary>
        ClearCosmicCraftingLevels = 0x0E76,

        /// <summary>播放物品获取提示音（界面音效 18），不含物品编号。</summary>
        PlayUiSound18 = 0x0E77,

        /// <summary>
        /// 移除嫩枝大清扫障碍。<br />
        /// a1：SharedGroup 布局实例编号。播放时间轴 1 并关闭碰撞，标记障碍已移除。
        /// </summary>
        RemoveMowingObstacle = 0x0ED8,

        /// <summary>
        /// 显示嫩枝大清扫结算奖励。<br />
        /// a1：奖励物品的 Item 行号，0 隐藏物品区域。<br />
        /// a2：物品数量，大于 1 时额外显示数量。
        /// </summary>
        ShowMowingResult = 0x0ED9,

        /// <summary>
        /// 恢复嫩枝大清扫障碍。<br />
        /// a1：SharedGroup 布局实例编号。尚未标记移除时播放时间轴 0 并重新启用碰撞。
        /// </summary>
        RestoreMowingObstacle = 0x0EDA,

        /// <summary>
        /// 移除嫩枝大清扫反应对象。<br />
        /// a1：布局实例编号。<br />
        /// a2：是否移除全部对象。移除全部时忽略其他参数。<br />
        /// a3：筛选模式下的处理数量，由近及远选择对象。<br />
        /// a4：生成组筛选键，组键为 0 的记录也可匹配。<br />
        /// 先播放时间轴 1，再延后回收对象。
        /// </summary>
        RemoveMowingReactionObjects = 0x0EE2,

        /// <summary>
        /// 场上已有反应对象时执行嫩枝大清扫技能交互。<br />
        /// a2：ReactionEventObject 行号，取子行 0，结合 ReactionEventObjectInfo 匹配已激活的处理器。<br />
        /// a3：割草动作的 ActionId。交互成功后回传 (a3, 0, 0, 0)，命中结果另行计算。<br />
        /// 类型 9 仅在 a3 与动作快照匹配时判定。45127、42038 为圆形，42039 为矩形。42038 未命中时另发命令 3757。
        /// </summary>
        ExecuteMowingInteraction = 0x0EE3,

        /// <summary>
        /// 更新割草流程和「完成割草」任务条目。目标为 4，实际进度另行同步。<br />
        /// a1：是否直接开始倒计时，否则请求教学。
        /// </summary>
        SetMowingPhase = 0x0EE4,

        /// <summary>
        /// 更新指定小游戏运行状态。<br />
        /// a1：小游戏编号，须与当前小游戏匹配。嫩枝大清扫为 1。<br />
        /// a2：状态值，具体编码待确认。嫩枝大清扫的进度和计时暂停标志独立。
        /// </summary>
        SetMinigameRuntimeState = 0x0EE5,

        /// <summary>
        /// 启用教学时请求暂停嫩枝大清扫倒计时。<br />
        /// a1：1、2 分别登记两种回执，可同时登记，发送前同种只记一次。其他值仅请求暂停。两种回执对应的事件待确认。<br />
        /// 开始命令 3751 与收尾命令 3753 之间，界面状态不允许时跳过本帧回执。<br />
        /// 无对白播放时按 1、2 的顺序逐项尝试恢复计时并发送命令 3754。最后 10 秒内暂停会隐藏倒计时，恢复时按剩余整秒显示。
        /// </summary>
        RequestMowingTimerPause = 0x0EE6,

        /// <summary>
        /// 清除本机状态管理器的首个视觉槽，保留状态，刷新时可重新生成特效。<br />
        /// a1：回执参数，具体含义待确认。即使没有特效也会回传。
        /// </summary>
        ClearMowingStatusVfx = 0x0EE7,

        /// <summary>
        /// 嫩枝大清扫成功时显示横幅并暂停计时，教学中延后发送结束回执。<br />
        /// 进入收尾阶段后，若已发过结束回执则立即确认，否则等到计时回调再确认。
        /// </summary>
        MowingSuccess = 0x0EE8,

        /// <summary>
        /// 限制旧战术板的使用与分享。<br />
        /// a1：Unix 秒时间界限，0 解除限制。战术板时间不晚于此值时限制操作，文件夹取所含战术板的最早时间。
        /// </summary>
        SetTacticalBoardRestriction = 0x0EEC,

        /// <summary>清除斗兽奇弈入口资料（事件 721872），供后续重新请求。</summary>
        RefreshBeastmasterEntry = 0x0FA0,

        /// <summary>切换战斗状态，参数见 <see cref="ToggleAggro"/>。</summary>
        SetBattle = ToggleAggro,

        /// <summary>设置事件状态，参数见 <see cref="DirectorEObjMod"/>。</summary>
        SetEventState = DirectorEObjMod,

        /// <summary>设置共享组时间轴状态，参数见 <see cref="EObjSetState"/>。</summary>
        SetSharedGroupTimelineState = EObjSetState,

        /// <summary>播放共享组动画，参数见 <see cref="EObjAnimation"/>。</summary>
        PlaySharedGroupTimeline = EObjAnimation,

        /// <summary>按绝对方向击退，参数见 <see cref="KnockBack"/>。</summary>
        Knockback = KnockBack,
    }
}
