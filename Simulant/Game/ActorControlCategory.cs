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
        /// 设置本机 UI 的自动攻击状态，与包头角色无关。<br />
        /// a1：是否开启自动攻击。<br />
        /// a2：设置自动攻击时不读取。
        /// </summary>
        AutoAttack = 0x0001,

        /// <summary>
        /// 切换角色行为模式，不修改状态效果列表。<br />
        /// a1：低 8 位为 CharacterModes，2 为死亡模式。<br />
        /// a2：低 8 位为 ModeParam，含义随模式变化。<br />
        /// 进入死亡模式不会代替死亡演出或同步 HP。
        /// </summary>
        SetStatus = 0x0002,

        /// <summary>
        /// 控制事件道具的施法准备或执行表现。<br />
        /// a1：是否开始施法准备。执行表现只对远端角色播放。<br />
        /// a2：EventItem 行号，对应 ActionType 4。<br />
        /// 两条路径都使用独立的 64 位 targetId。
        /// </summary>
        CastStart = 0x0003,

        /// <summary>
        /// 更新角色战斗状态及相关仇恨和界面。<br />
        /// a1：是否进入战斗。脱战时还会清理角色的战斗数据。
        /// </summary>
        ToggleAggro = 0x0004,

        /// <summary>
        /// 为已有角色播放职业切换特效 VFX 117，不修改当前职业。<br />
        /// a1–a4 不使用。
        /// </summary>
        ClassJobChange = 0x0005,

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
        /// 解锁职业，本机同步初始化 PlayerState 中的职业数据。<br />
        /// a1：ClassJob 行号。<br />
        /// 角色当前职业与 a1 匹配时，等级设为 1。
        /// </summary>
        UnlockClassJob = 0x0008,

        /// <summary>
        /// 更新职业等级，本机同时刷新界面中的职业数据。<br />
        /// a1：ClassJob 行号。<br />
        /// a2：新等级。角色当前职业匹配 a1 时，将低 8 位写入角色等级。
        /// </summary>
        ClassJobUpdate = 0x0009,

        /// <summary>
        /// 升级表现。<br />
        /// a1：职业编号。<br />
        /// a2：新等级。<br />
        /// a3：旧等级。<br />
        /// a4：可选当前等级；0 不额外设置。<br />
        /// 逐级播放升级提示；a4 用于本机当前职业匹配的情况。
        /// </summary>
        LevelUpEffect = 0x000A,

        /// <summary>
        /// 呼叫增援提示。<br />
        /// a1：呼叫角色 ID。<br />
        /// a2：加入敌人数。<br />
        /// 角色以 a1 指定，不用路由对象代替。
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
        /// 更新当前 HP、MP、GP 或 CP，不改变最大值。<br />
        /// a1：属性编号。<br />
        /// 1、105：HP。<br />
        /// 3、12、51：MP。<br />
        /// 7：GP。<br />
        /// 8：CP。<br />
        /// a2：新的绝对值。角色的 HP、MP 写入完整 32 位，GP、CP 写入低 16 位。<br />
        /// 同时更新小队的 HP、MP，小队 MP 仅保存低 16 位。
        /// </summary>
        HpSetStat = 0x000D,

        /// <summary>
        /// 启动死亡演出。<br />
        /// a1：ActionTimeline 编号，0 自动选择，0xFFFF 直接进入特殊死亡收尾。指定 4057 也会执行部分特殊收尾。<br />
        /// a2：死亡动作的起始帧，按有符号 32 位整数读取，单位为 30 Hz 时间轴帧。<br />
        /// 仅自动选择动作的部分路径使用 a2，非正值从头播放。起始帧不表示等待时长。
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
        /// a2：已过时间，无符号 32 位整数，单位 0.01 秒。<br />
        /// a3：总时长，无符号 32 位整数，单位 0.01 秒。
        /// </summary>
        RecastDetails = 0x0010,

        /// <summary>
        /// 更新冷却组总时长，不重设已过时间。<br />
        /// a1：冷却组索引。<br />
        /// a2：动作编号 ActionId，仅当组内未记录动作或记录的动作匹配时更新。<br />
        /// a3：总时长，无符号 32 位整数，单位 0.01 秒。
        /// </summary>
        Cooldown = 0x0011,

        /// <summary>
        /// 清除本机条件技能的触发窗口计时器。<br />
        /// a1：ProcTimers 槽索引，有符号 32 位整数。<br />
        /// 0：保留槽。<br />
        /// 1：本机攻击被回避或未命中。<br />
        /// 2：本机格挡。<br />
        /// 3：本机招架。<br />
        /// 4：本机回避。
        /// </summary>
        ClearProcTimer = 0x0012,

        /// <summary>
        /// 状态获得提示。<br />
        /// a1：状态编号 StatusId。<br />
        /// a2：状态附加参数。<br />
        /// 获得提示与视觉通知；不创建真实状态槽。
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
        /// 更新已有状态槽的附加参数，并同步小队和界面。<br />
        /// a1：状态槽索引。<br />
        /// a2：低 16 位为预期的 StatusId，仅在槽内状态编号匹配时更新。<br />
        /// a3：低 16 位为新的状态附加参数。
        /// </summary>
        UpdateEffect = 0x0016,

        /// <summary>
        /// 处理兼容格式的持续伤害／治疗，伤害类型固定为 0。<br />
        /// a1：状态编号 StatusId。<br />
        /// a2：结算模式，3 为持续伤害，4 为持续治疗。<br />
        /// a3：伤害或治疗量。<br />
        /// a4：来源角色 EntityId。<br />
        /// 此类别仍在使用，参数布局与 0x0604、0x0605 不同。
        /// </summary>
        HotDot = 0x0017,

        /// <summary>
        /// 同步本机休息经验，并提示 HowTo 36。<br />
        /// a1：休息经验的当前绝对值。
        /// </summary>
        UpdateRestedExp = 0x0018,

        /// <summary>
        /// 历史编号，旧名 Unk2。国服 7.59 主表转入默认分派，用途和参数待确认。
        /// </summary>
        Unknown0019 = 0x0019,

        /// <summary>
        /// 设置 LifeSkillContainer 的副手武器状态。<br />
        /// a1：是否拔出副手武器。
        /// </summary>
        ToggleOffhandWeapon = 0x001A,

        /// <summary>
        /// 设置客户端共用的移动速度倍率。旧名 Flee，不指定逃跑方向或目的地。<br />
        /// a1：32 位整数倍率。0 恢复常规计算，1 和 2 分别固定为 1 倍速和 2 倍速。<br />
        /// 覆盖值计算为 max(0, int32(100 × a1)) / 100。没有 StatusManager 时直接使用 1 倍速。
        /// </summary>
        SetMovementSpeedMultiplier = 0x001B,

        /// <summary>
        /// 切换 NPC 部件状态，按 BNpcParts 配置更新模型属性和时间轴。角色尚未生成时可预存部件状态。<br />
        /// a1：部件索引 0–5。<br />
        /// a2：部件状态 0、1 或 2，缓存低 8 位。<br />
        /// a3：破坏提示中另一角色的 EntityId。<br />
        /// a4：是否显示部件破坏提示（LogMessage 605）。
        /// </summary>
        SetNpcPartState = 0x001E,

        /// <summary>
        /// 一并更新模型状态、缩放、属性和两组动画。<br />
        /// a1：低 31 位为 ModelState 行号，bit31 指示先清理全部动作时间轴槽。<br />
        /// a2：ModelScale 行号。模型状态和缩放各缓存低 8 位。<br />
        /// a3：bits0–3 为属性值，bits4–7 为对应的写入掩码，见 0x0031。<br />
        /// a4：bits0–3 和 bits4–7 分别为第一组和第二组的动画索引。
        /// </summary>
        SetModelAppearance = 0x001F,

        /// <summary>
        /// 切换角色濒危状态，影响跪地姿态、任务敌人判定及指定任务物品的使用资格。<br />
        /// a1：是否濒危。设置濒危时通知关联事件处理器，解除时不发送该通知。<br />
        /// 濒危与死亡状态独立。
        /// </summary>
        SetDying = 0x0020,

        /// <summary>
        /// 同步小队职能加成。<br />
        /// a1：低 8 位为职能掩码，以下各位用于计算和显示加成。<br />
        /// bit0：防护。<br />
        /// bit1：近战。<br />
        /// bit2：远程物理。<br />
        /// bit3：远程魔法。<br />
        /// bit4：治疗。
        /// </summary>
        SetPartyRoleBonus = 0x0021,

        /// <summary>
        /// 从接收角色向指定对象播放头顶标记特效。<br />
        /// a1：标记特效编号，0 不播放。<br />
        /// a2：另一对象的 ID，可指定自身。值为 0xE0000000 或找不到对象时不播放。
        /// </summary>
        TargetIcon = 0x0022,

        /// <summary>
        /// 创建或更新指定槽位的连线。<br />
        /// a1：低 8 位为连线槽索引，角色有两个槽位。<br />
        /// a2：低 16 位为 Channeling 行号，0 取消该槽连线。<br />
        /// a3：对端的 32 位 EntityId，独立于 targetId。<br />
        /// a4：低 8 位除以 100 得到连线特效的 Polyline 粒子宽度，原字段名为 Tether.Progress。<br />
        /// 连线编号和对端不变时也可单独更新宽度。
        /// </summary>
        Tether = 0x0023,

        /// <summary>
        /// 播放出入场演出，防止远端角色的默认姿态覆盖演出动作。<br />
        /// a1：是否从当前不透明度开始渐显，速率为每逻辑秒 1。<br />
        /// a2：可选的 ActionTimeline 编号，整个值为 0 时不播放，否则使用低 16 位。<br />
        /// 角色尚未生成时只清除生成缓存中的隐身标志，不缓存演出参数。
        /// </summary>
        PlayEntranceTimeline = 0x0024,

        /// <summary>
        /// 解除角色隐藏，从当前不透明度开始渐显，速率为每逻辑秒 1。<br />
        /// a1：是否额外播放出现特效，由角色资源和敌我关系选择特效。<br />
        /// 角色尚未生成时只清除生成缓存中的隐身标志，不缓存出现特效。
        /// </summary>
        SpawnEffect = 0x0025,

        /// <summary>
        /// 更新角色的 ActorControlFlags 标志（bit7），不直接调用 DisableDraw。<br />
        /// a1：是否设置隐身标志。
        /// </summary>
        ToggleInvisible = 0x0026,

        /// <summary>
        /// 死亡模式 2 下进入淡出阶段 4，每次调用重置计时。<br />
        /// 不透明度在 1 逻辑秒内从 1 降至 0，超过 1 秒后取消可选中状态，保留实体。<br />
        /// a1–a4 不使用。
        /// </summary>
        DeadFadeOut = 0x0027,

        /// <summary>客户端直接返回，不进入默认分派，不读取参数。</summary>
        Ignored0028 = 0x0028,

        /// <summary>
        /// 更新 UIState 的解锁或奖励标志，并刷新界面缓存和事件状态。<br />
        /// a1：位索引，写入范围为 0 至 0x2DF。<br />
        /// a2：是否设置该位。
        /// </summary>
        ToggleActionUnlock = 0x0029,

        /// <summary>客户端直接返回，不进入默认分派，不读取参数。</summary>
        Ignored002A = 0x002A,

        /// <summary>
        /// 更新本机 UI 经验与休息经验。<br />
        /// a1：传 UI 经验更新函数的职业/类型值。<br />
        /// a2：当前经验绝对值。<br />
        /// a3：休息经验绝对值。
        /// </summary>
        UpdateUiExp = 0x002B,

        /// <summary>
        /// 显示慈悲杀恢复体力的战斗日志，不直接修改 HP。<br />
        /// a1：动作编号，仅处理 36（慈悲杀）。<br />
        /// a2：显示的 HP 恢复量，无符号 32 位整数。
        /// </summary>
        MercyStrokeHealMessage = 0x002C,

        /// <summary>
        /// 显示落伤或受伤提示，不直接扣除 HP。<br />
        /// a1：受伤显示值。本机在模式 10 以外用于 LogMessage 510，远端角色或模式 10 只将低 16 位传给效果容器。<br />
        /// a2：受伤提示和效果处理均不读取。
        /// </summary>
        DmgTakenMsg = 0x002D,

        /// <summary>
        /// 取消排队动作。<br />
        /// a1：排队动作对应的冷却组。<br />
        /// 只取消匹配的排队动作。
        /// </summary>
        CancelQueuedAction = 0x002E,

        /// <summary>
        /// 取消指定槽位的连线，清除特效和对端记录。<br />
        /// a1：低 8 位为连线槽索引。<br />
        /// a2：低 16 位为预期的 Channeling 行号。0 无条件取消，否则只取消编号匹配的连线。
        /// </summary>
        TetherCancel = 0x002F,

        /// <summary>
        /// 按 ModelScale 表调整模型大小。<br />
        /// a1：ModelScale 行号，缓存低 8 位。0 恢复基础比例，其他行的倍率乘以基础比例。
        /// </summary>
        SetModelScale = 0x0030,

        /// <summary>
        /// 按掩码修改模型属性，未选中的属性保持原值。<br />
        /// a1：bits0–3 为四项属性的目标值，bits4–7 为对应的写入掩码。<br />
        /// 例如 0x30 清除前两项，0x32 清除第一项并启用第二项。
        /// </summary>
        SetModelAttributes = 0x0031,

        /// <summary>
        /// 切换角色硬目标及目标连线相关状态。<br />
        /// a1–a4 不使用。<br />
        /// 目标来自独立 64 位 targetId。
        /// </summary>
        SetTarget = 0x0032,

        /// <summary>
        /// 播放固定特效 118。<br />
        /// a1–a4 不使用。
        /// </summary>
        PlayFixedVfx118 = 0x0034,

        /// <summary>
        /// 播放固定特效 119。<br />
        /// a1–a4 不使用。
        /// </summary>
        PlayFixedVfx119 = 0x0035,

        /// <summary>
        /// 设置角色或普通场景对象的可选中状态并更新相关显示。<br />
        /// a1：是否可选中。找不到角色时还会按 EntityId 查找 EObj 等对象。
        /// </summary>
        Targetable = 0x0036,

        /// <summary>
        /// 设置装备上的部队队徽显示部位。<br />
        /// a1：低 8 位为 FreeCompanyCrestBitfield，bit0 对应副手，bit1 对应头部，bit2 对应身体。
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
        /// a1：低 16 位为错误掩码，第 n 位对应装备槽 n。出错的槽位使用原装备模型。
        /// </summary>
        SetGlamourErrorSlots = 0x0039,

        /// <summary>
        /// 设置软目标。<br />
        /// a1–a4 不使用。<br />
        /// 独立 64 位 targetId。
        /// </summary>
        SetSoftTarget = 0x003A,

        /// <summary>
        /// 设置或清除角色的覆盖动作时间轴。<br />
        /// a1：进入动作的 ActionTimeline 编号，0 跳过进入动作。<br />
        /// a2：后续或退出动作的 ActionTimeline 编号，低 16 位保存为覆盖动作编号。<br />
        /// 仅 a2 非零时直接播放该动作。两项均为 0 时停止并清除已有覆盖动作。
        /// </summary>
        SetOverrideTimeline = 0x003B,

        /// <summary>
        /// 重置角色及坐骑、饰品子对象的时间轴槽位 0 至 6，然后播放基础动作 ActionTimeline 3。<br />
        /// a1–a4 不使用。
        /// </summary>
        ResetActionTimeline = 0x003C,

        /// <summary>
        /// 限制跳跃等移动操作。<br />
        /// a1：0 清除常驻和限时限制，非零设置限制。<br />
        /// a2：<br />
        /// 0: 设置常驻限制<br />
        /// 非零: 设置限时限制的剩余秒数（无符号）。<br />
        /// 两种限制独立，设置其中一种会保留另一种。
        /// </summary>
        SetMovementRestriction = 0x003D,

        /// <summary>
        /// 切换一组模型动画状态，按组内索引选择动作时间轴。<br />
        /// a1：组索引，0 为第一组，1 为第二组。<br />
        /// a2：组内动画索引，缓存低 8 位。<br />
        /// E12S 储存元素时，第二组索引 2 对应泰坦，3 对应希瓦。
        /// </summary>
        SetAnimationState = 0x003E,

        /// <summary>
        /// 切换模型状态并更新对应的动作时间轴。<br />
        /// a1：ModelState 行号，缓存低 8 位，与武器模型编号无关。
        /// </summary>
        SetModelState = 0x003F,

        /// <summary>
        /// 播放优雷卡元素等级或新月岛知见等级提升的提示和特效，不直接设置等级。<br />
        /// a1：提升后的等级。<br />
        /// a2：传给日志的附带等级值，当前提示模板不引用。
        /// </summary>
        SpecialContentLevelUp = 0x0041,

        /// <summary>
        /// 向本机显示优雷卡元素等级或新月岛知见等级下降的横幅和日志。<br />
        /// a1：下降后的等级。
        /// </summary>
        SpecialContentLevelDown = 0x0042,

        /// <summary>
        /// 播放新月岛辅助职业升级提示和特效。<br />
        /// a1：辅助职业的 MKDSupportJob 行号。<br />
        /// a2：新等级。达到该职业的等级上限时，本机追加满级提示。<br />
        /// a3：随通知转交，新月岛的升级处理不读取。
        /// </summary>
        SupportJobLevelUp = 0x0043,

        /// <summary>
        /// 按当前语音语言在角色所在位置播放语音台词。<br />
        /// a1：VoiceLine 资源编号，入口只接受 8201000 至 8299000（含端点）。
        /// </summary>
        PlayVoiceLine = 0x0046,

        /// <summary>
        /// 开始极限技准备阶段的 HUD 演出，不覆盖已进入的执行阶段。<br />
        /// a1：极限技 ActionId，10001 使用单格计量槽表现，其他值采用当前槽数。<br />
        /// a2：是否为角色播放准备特效 VFX 185。<br />
        /// 只有本机或回放观察角色更新 HUD，特效不限于这两者。
        /// </summary>
        LimitBreakStart = 0x0047,

        /// <summary>
        /// 开始极限技执行阶段的 HUD 演出。<br />
        /// a1：极限技 ActionId，10001 使用单格计量槽表现。<br />
        /// a2：是否播放职业对应的极限技特效。<br />
        /// a3：低 16 位按有符号整数读取，除以 10 得到量表演出的保留时间，单位为逻辑秒。<br />
        /// 只有本机或回放观察角色更新 HUD。演出保留时间不代表角色动画锁时长。
        /// </summary>
        LimitBreakPartyStart = 0x0048,

        /// <summary>
        /// 显示持续 3 秒的角色喊话气泡。<br />
        /// a1：低 16 位为 Balloon 表行号。
        /// </summary>
        BubbleText = 0x0049,

        /// <summary>
        /// 结束极限技准备或执行阶段的 HUD 演出，按实际槽值恢复显示，不修改极限技量表。<br />
        /// a1：写入 HUD 的极限技 ActionId，10001 使用单格计量槽表现。
        /// </summary>
        EndLimitBreakHud = 0x004A,

        /// <summary>
        /// 伤害飘字/VFX 并同步当前 HP。<br />
        /// a1：显示伤害量。<br />
        /// a2：新的当前 HP 绝对值；同步角色、小队及相关 UI。<br />
        /// a3：<br />
        /// bits0–15: 可选 VFX 编号<br />
        /// bits16–31: 可选 LogMessage 编号；0 使用默认 504。<br />
        /// 同时同步当前 HP，不只是受击特效。
        /// </summary>
        DamageEffect = 0x0050,

        /// <summary>
        /// 停止相关动画，播放复活动作 ActionTimeline 77 并更新效果容器，不同步复活后的 HP。<br />
        /// a1–a4 不使用。
        /// </summary>
        RaiseAnimation = 0x0051,

        /// <summary>
        /// 更新角色基础行为，控制码不变时忽略。<br />
        /// a1：低 16 位为基础控制码。非零的场景覆盖码优先。<br />
        /// 控制码变化时重置执行缓存，玩家的有效码非零时还可中止相关情感动作。<br />
        /// 仅有效码大于 30000 时查 Behavior 表。较小的编号参与状态清理，不直接播放同号 ActionTimeline。<br />
        /// a2：bit0 表示是否抑制位置恢复。置位且旧基础码不小于 30000 时，本机可立即处理变更。
        /// </summary>
        SetBehavior = 0x0052,

        /// <summary>本机或回放观察角色清空 HandIn 容器的全部物品及槽位标志，通知界面刷新。不读取参数。</summary>
        ClearHandInItems = 0x0053,

        /// <summary>
        /// 同步解读后的藏宝图。<br />
        /// a1：解读所得 EventItem 行号，0 清除。<br />
        /// a2：低 16 位为 TreasureSpot 位置子键。<br />
        /// a3：是否打开藏宝图并显示解读成功提示，仅在 a1 指定道具时生效。
        /// </summary>
        SetTreasureMap = 0x0054,

        /// <summary>本机或回放观察角色清除藏宝图事件道具的登记并关闭藏宝图窗口。不读取参数。</summary>
        ClearTreasureMap = 0x0055,

        /// <summary>
        /// 同步副本周奖励领取状态。<br />
        /// a1：低 8 位为领取位图，bit n 对应奖励索引 n。任务搜索器根据所选内容的有效索引统计领取数。
        /// </summary>
        SetWeeklyRewardFlags = 0x0056,

        /// <summary>
        /// 显示屏幕横幅并播放该资源关联的提示音。<br />
        /// a1：ScreenImage 行号，0 不显示。<br />
        /// 旧名 TreasureScreenMsg，适用范围不限于宝箱。
        /// </summary>
        TreasureScreenMsg = 0x0057,

        /// <summary>
        /// 同步指定角色、小队或联盟成员及目标缓存中的当前 HP。<br />
        /// a1：被更新角色的 EntityId。<br />
        /// a2：新的 HP 绝对值。
        /// </summary>
        SetCharacterHp = 0x0058,

        /// <summary>
        /// 设置 OwnerId。<br />
        /// a1：所有者 EntityId。
        /// </summary>
        SetOwnerId = 0x0059,

        /// <summary>
        /// 为本机或回放观察角色解除指定物品槽的操作锁。<br />
        /// a1：容器类型 InventoryType。<br />
        /// a2：容器内的槽位索引。
        /// </summary>
        UnlockInventorySlot = 0x005A,

        /// <summary>刷新修理界面的库存选择，使用固定选择值 1。不读取参数。</summary>
        RefreshRepairInventory = 0x005B,

        /// <summary>
        /// 提示本机缺少修理所需的暗物质，按可自行修理的装备统计各类材料数量，不消耗材料或执行修理。<br />
        /// a1：InventoryType 容器编号。9999 仅扫描背包四页 Inventory1 至 Inventory4（0 至 3）。
        /// </summary>
        ItemRepairMsg = 0x005C,

        /// <summary>
        /// 仅在自动修理期间处理应答。<br />
        /// a1：是否允许继续。允许且未取消时继续处理下一类装备，队列结束时收尾。拒绝或已请求取消时中断并显示提示 11291。
        /// </summary>
        AutoRepairResponse = 0x005D,

        /// <summary>
        /// 将指定战利品切换到仅限贪婪模式，显示提示 5184 并刷新分配窗口。<br />
        /// a1：宝箱 EntityId，忽略 0xE0000000。<br />
        /// a2：战利品在该宝箱内的索引。<br />
        /// a3：32 位 RollState，控制可选的分配操作。已处于该模式时不更新。
        /// </summary>
        SetLootGreedOnly = 0x005F,

        /// <summary>
        /// 将指定战利品的分配方式改为「未设置」，显示提示 5185 并刷新分配窗口。<br />
        /// a1：宝箱 EntityId，忽略 0xE0000000。<br />
        /// a2：战利品在该宝箱内的索引。<br />
        /// a3：32 位 RollState，控制可选的分配操作。已处于该模式时不更新。
        /// </summary>
        ResetLootMode = 0x0060,

        /// <summary>
        /// 根据关系状态设置角色的敌对标志，不直接修改姓名颜色。<br />
        /// a1：低 8 位为关系状态，2、3、5 表示敌对，其他值表示非敌对。
        /// </summary>
        SetHostility = 0x0061,

        /// <summary>
        /// 设置 NPC 名称行号并请求名称重建。<br />
        /// a1：BNpcName 编号。<br />
        /// 更新角色名称。
        /// </summary>
        SetName = 0x0062,

        /// <summary>
        /// 向本机显示青魔法习得提示，不直接解锁技能。<br />
        /// a1：传给 RepresentationContainer 的技能编号。<br />
        /// a2：是否播放额外演出。
        /// </summary>
        BluActionLearn = 0x0063,

        /// <summary>
        /// 通知 EventFramework 初始化或刷新内容控制器。<br />
        /// a1：完整的 Director 事件编号。公共处理分支不读取此值。<br />
        /// 录制或回放 ActorControlSelf 时，高 16 位为 0x8003、0x8004 或 0x800C 才缓存完整编号。<br />
        /// a2：初始化和录制分支均不读取，不能用它代替完整的 Director 编号。
        /// </summary>
        DirectorInit = 0x0064,

        /// <summary>
        /// 清理匹配的内容控制器和等待队列，解除本机角色对应的事件关联。<br />
        /// a1：完整的 EventId。回放中的 ActorControlSelf 还会清除匹配的控制器编号缓存。
        /// </summary>
        DirectorClear = 0x0065,

        /// <summary>
        /// 播放两份 LeveVfx 资源指定的理符表现。<br />
        /// a1：第 1 份 LeveVfx 资源行号，由行中路径选择表现资源。<br />
        /// a2：第 2 份 LeveVfx 资源行号；并非时长、模式或 a1 附加标志。
        /// </summary>
        LeveStartAnim = 0x0066,

        /// <summary>
        /// 按原因码显示理符开始失败消息或触发 UI 命令。<br />
        /// a1：低 16 位为 Leve 行号。<br />
        /// a2：32 位原因码。<br />
        /// 1: 开始地点错误<br />
        /// 2: 已有理符任务<br />
        /// 3: 队员不在任务地点<br />
        /// 4: 队员正在其他任务<br />
        /// 6: 按 Permission 118 显示当前禁止开始理符的条件中优先级最高的提示<br />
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
        /// 更新战斗、采集或军团理符的任务等级显示，等级变化时刷新界面。<br />
        /// a1：低 8 位为显示等级。
        /// </summary>
        SetLeveLevel = 0x0068,

        /// <summary>
        /// 设置角色关联事件。<br />
        /// a1：完整 EventId。
        /// </summary>
        SetEventId = 0x0069,

        /// <summary>
        /// 设置包头指定游戏对象的 EventState，可用于事件物件以外的对象。<br />
        /// a1：低 8 位为事件状态值。共享组时间轴状态另见 0x0199。
        /// </summary>
        DirectorEObjMod = 0x006A,

        /// <summary>
        /// 向当前理符任务添加地图标记。<br />
        /// a1：Level 行号，提供位置、半径、地图及区域。
        /// </summary>
        AddLeveMapMarker = 0x006B,

        /// <summary>
        /// 移除当前理符任务的首个匹配地图标记并通知任务控制器。<br />
        /// a1：用于匹配的 Level 行号。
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
        /// 显示指定类型控制器的事件提示，并按全局设置决定是否显示 HowTo 44。<br />
        /// a1：Director 事件编号，高 16 位须为 0x8001、0x8002 或 0x8007。
        /// </summary>
        ShowDirectorTutorial = 0x006E,

        /// <summary>
        /// 任务进入或事件操作失败。<br />
        /// a1：LogMessage 行号；仅白名单 955,1526,1528,1529,1541..1544,1597,1620,3718..3722,3725,7734,7751,7784,9404 被显示。<br />
        /// a2：<br />
        /// 参数 1: 多数带内容名模板为 InstanceContentTextData<br />
        /// 1541 为 Leve 行；1528 虽构造但当前模板不引用；无参消息不读。<br />
        /// a3：<br />
        /// 参数 2: 多数为 InstanceContent 行（0 选择泛称任务战场）<br />
        /// 1541 为 InstanceContentTextData；1528 构造但当前模板不引用。<br />
        /// a4：1526 最低等级；1528/1541 的 InstanceContent 行；其他消息不用。<br />
        /// a5 仅 1526 使用，表示所需人数；a6..a8 未读。
        /// </summary>
        ShowContentError = 0x006F,

        /// <summary>
        /// 按控制器类型显示提示。<br />
        /// a1：Director 事件编号，高 16 位为 DirectorType 行号。仅在资源行存在且指定了 LogMessage 时显示。
        /// </summary>
        ShowDirectorMessage = 0x0070,

        /// <summary>Sapphire 旧称 SetFateState，当前用途和参数待确认。已确认的 FATE 状态更新使用 0x0931。国服 7.59 主表转入默认分派。</summary>
        LegacyFateState = 0x0074,

        /// <summary>旧解析器称为物品获得提示，Sapphire 称为获得 FATE 物品。是否限于 FATE 及参数含义待确认。国服 7.59 主表转入默认分派。</summary>
        ItemObtainMsg = 0x0075,

        /// <summary>Sapphire 旧称 FATE 请求失败提示。请求类型及参数待确认。国服 7.59 主表转入默认分派。</summary>
        FateReqFailMsg = 0x0076,

        /// <summary>
        /// 向指定的本机显示对象发送屏幕提示。<br />
        /// a1：ScreenImage 行号。<br />
        /// a2：接收对象的 32 位 ID。0xE0000000 不限制接收对象，否则零扩展后须匹配完整的 GameObjectId。<br />
        /// 通常按本机角色匹配，特殊视角下也可能按 GPoseTarget 或 IdleCamTarget 匹配。
        /// </summary>
        DutyQuestScreenMsg = 0x007B,

        /// <summary>
        /// 选择副本事件道具、更新目标栏数量或显示获得提示。<br />
        /// a1：子命令。<br />
        /// 0：选定道具并刷新目标栏。<br />
        /// 1：更新道具数量并刷新目标栏，最多缓存四种道具。<br />
        /// 2：仅显示道具获得提示，不更新数量缓存。<br />
        /// a2：EventItem 行号。<br />
        /// a3：命令 1 为当前数量，命令 2 为本次获得数量，命令 0 不使用。
        /// </summary>
        UpdateDirectorEventItem = 0x007C,

        /// <summary>
        /// 旧解析器将此类别标为 FATE 位置，当前用途、坐标编码和单位待确认。国服 7.59 主表转入默认分派。<br />
        /// a2：旧标注为 NPC ID，编号类型待确认。<br />
        /// a3：旧标注为半径。<br />
        /// a4：旧标注为 X 坐标。<br />
        /// a5、a6：仅 ActorControlSelf 的旧解析器标为 Y、Z 坐标。
        /// </summary>
        FatePosition = 0x007D,

        /// <summary>
        /// 更新 0x0081 同步的军队筹备任务位图中的一项。<br />
        /// a1：位索引 0–31，每字节从高位开始排列。0–10 依次对应刻木匠至捕鱼人。<br />
        /// a2：等于 1 标记当日已交付，其他值清除标记。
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
        /// 设置副本通关标志并刷新事件和界面。<br />
        /// a1：InstanceContent 行号。7.58 除支持开放标志的编号段外，还支持 15001 至 15027 和 35001 至 35032。<br />
        /// a2：是否已通关。
        /// </summary>
        SetContentClearFlag = 0x0082,

        /// <summary>
        /// 设置副本开放标志并刷新事件和界面。<br />
        /// a1：InstanceContent 行号。7.58 的写入范围为 1 至 104、10001 至 10014、20001 至 20109、30001 至 30163、40001 至 40047 和 41001 至 41007。<br />
        /// a2：是否已开放。
        /// </summary>
        SetContentOpenFlag = 0x0083,

        /// <summary>
        /// Sapphire 在获得物品或水晶时发送 ActorControlSelf，当前客户端的显示方式待确认。国服 7.59 主表转入默认分派。<br />
        /// a1：物品的 Item 行号，水晶分支使用 CrystalType + 1。<br />
        /// a2：获得数量，普通物品分支使用分配到各堆叠前的总数量。
        /// </summary>
        ItemObtainIcon = 0x0084,

        /// <summary>旧称 FATE 物品相关的失败提示。失败条件和参数待确认。国服 7.59 主表转入默认分派。</summary>
        FateItemFailMsg = 0x0085,

        /// <summary>旧解析器和 Sapphire 均称 ItemFailMsg。FateFailMsg 这一名称有分歧，当前用途和参数待确认。国服 7.59 主表转入默认分派。</summary>
        FateFailMsg = 0x0086,

        /// <summary>
        /// 显示技能习得通知。<br />
        /// a1：习得的 ActionId。<br />
        /// 固定使用普通 Action 类型。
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
        /// 取消当前事件场景对包头角色的位置和朝向恢复。<br />
        /// a1：事件 EventId；须匹配当前事件。
        /// </summary>
        FreeEventPos = 0x008A,

        /// <summary>旧称 FateSync，当前用途和参数待确认。已确认的 FATE 同步目标更新使用 0x093A。国服 7.59 主表转入默认分派。</summary>
        FateSync = 0x008B,

        /// <summary>
        /// 依次请求 FadeBack 和 FadeMiddle，过渡时间为 30 帧。<br />
        /// a3：仅等于 1 时触发。
        /// </summary>
        FadeScreenResponse = 0x008C,

        /// <summary>
        /// 更新重复任务标记。<br />
        /// a1：低 8 位为 QuestRepeatFlag 行号，支持位索引 0–15，每字节从高位开始排列。<br />
        /// a2：是否置位。<br />
        /// a3：是否刷新该行关联的任务或事件。
        /// </summary>
        SetRepeatableQuestFlag = 0x008D,

        /// <summary>
        /// 切换本机的增强移动同步模式。<br />
        /// a1：是否开启。开启时额外同步预测位置和朝向，并调整碰撞处理。
        /// </summary>
        MoveType = 0x008E,

        /// <summary>
        /// 控制动作请求的提交方式。<br />
        /// a1：是否强制提交动作请求并处理发送缓冲。<br />
        /// 部分忍术动作始终强制提交。强制提交不保证请求立即发出。
        /// </summary>
        SetActionRequestSubmission = 0x008F,

        /// <summary>
        /// 同步每日任务随机种子。<br />
        /// a1：低 8 位写入 QuestManager.DailyQuestSeed。<br />
        /// a2：是否额外通知 EventFramework 刷新相关事件状态。
        /// </summary>
        DailyQuestSeed = 0x0090,

        /// <summary>
        /// 更新友好部族日常任务受理日，用于检查前一天受理的任务是否仍未完成。<br />
        /// a1：低 16 位为受理日的周期序号，与 0x038B 更新的 CycleTime 第 1 槽比较。北京时间 23 点跨日。<br />
        /// a2：是否启用任务事件刷新选项 0x400。
        /// </summary>
        SetDailyQuestCycle = 0x0091,

        /// <summary>
        /// 更新每日随机任务完成数组中的单项记录。<br />
        /// a1：数组索引。<br />
        /// a2：低 8 位为完成状态。
        /// </summary>
        SetDailyRouletteCompletion = 0x0092,

        /// <summary>
        /// 记录传送入区资格检查所需的事件编号。<br />
        /// a1：完整 EventHandlerId。普通传送事件需匹配自身编号和 PopRange，收到本包不会立即传送。
        /// </summary>
        SetWarpEventId = 0x0093,

        /// <summary>
        /// 按对象编号和类型查找来源与目标，播放对象间特效。<br />
        /// a1、a2：分别为来源和目标的对象编号低 32 位。两者相同时复用来源对象。<br />
        /// a3：bits0–7 为来源类型，bits8–15 为目标类型。类型 3 在相应对象编号上设置 bit32。<br />
        /// a4：VFX 行号。
        /// </summary>
        PlayObjectVfx = 0x0094,

        /// <summary>
        /// 按行会令及基础职业更新首次完成奖励标记。<br />
        /// a1：行会令索引 1–14，对应 InstanceContent 10001–10014。<br />
        /// a2：ClassJob 行号，按基础职业的 BattleClassIndex 选择标记。<br />
        /// a3：等于 1 标记已完成，其他值清除标记。
        /// </summary>
        SetGuildhestFirstReward = 0x0095,

        /// <summary>本机或回放观察角色请求刷新雇员状态窗口，仅在窗口可见且当前雇员有效时处理。不读取参数。</summary>
        RefreshRetainerStatus = 0x0096,

        /// <summary>本机或回放观察角色刷新已打开的投影窗口，清除选择并重建物品列表。不读取参数。</summary>
        RefreshGlamourUi = 0x0097,

        /// <summary>
        /// 设置雇员物品取放权限。<br />
        /// a1：是否允许取放雇员物品，也影响投影时能否选择雇员装备和持有的物品。跨服副本内此权限无效。
        /// </summary>
        SetRetainerItemAccess = 0x0098,

        /// <summary>本机清除染色窗口的当前选择并刷新界面。不读取参数。</summary>
        RefreshDyeUi = 0x0099,

        /// <summary>Sapphire 旧称 SetFateProgress，当前用途和参数待确认。已确认的 FATE 进度更新使用 0x093C。国服 7.59 主表转入默认分派。</summary>
        LegacyFateProgress = 0x009B,

        /// <summary>
        /// 更新探索笔记完成状态。<br />
        /// a1：低 16 位为 Adventure 短编号，加上 0x210000 前缀得到完整行号。<br />
        /// a2：等于 1 且本次标记完成时额外显示章节完成横幅。<br />
        /// a3：1 标记完成并显示提示 1274，0 清除完成标记，其他值忽略。
        /// </summary>
        SetSightseeingCompleted = 0x009C,

        /// <summary>
        /// 更新探索笔记解锁阶段，变化时刷新笔记与事件。<br />
        /// a1：有符号 32 位阶段值。负数按任务进度重新计算，0–2 为新生篇阶段，3 起为扩展阶段。实际保存低 8 位。
        /// </summary>
        SetSightseeingProgress = 0x009D,

        /// <summary>
        /// 更新邮差莫古力等级。<br />
        /// a1：低 8 位为 DeliveryLevel。
        /// </summary>
        SetDeliveryMoogleLevel = 0x009E,

        /// <summary>
        /// 记录供 Pc.IsStatus 检查的状态与事件关联，不添加或移除状态。<br />
        /// a1：完整的 32 位 StatusId。<br />
        /// a2：完整的 32 位 EventHandlerId。<br />
        /// 指定事件对象时，除角色实际持有状态外，还要求状态和事件编号均匹配。
        /// </summary>
        SetEventStatusReference = 0x009F,

        /// <summary>
        /// 设置／恢复区域 BGM。<br />
        /// a1：整个值为 0 时清除场景 8 并重置战斗音乐计时，否则按低 16 位设置场景。<br />
        /// 1–1000、20000–49999: BGM 编号<br />
        /// 1001–19999: BGMSituation 编号，第 4、5 首为空时分别沿用第 1、2 首<br />
        /// 50000–65535: BGMSwitch 编号，按条件选择，结果可继续解析为 BGMSituation。
        /// </summary>
        SetBGM = 0x00A1,

        /// <summary>
        /// 设置永结同心的任务资格及方案标记。<br />
        /// a1：有符号位索引。bit0 置位时无法接取「天长地久」，bit1 仅在未接取该任务时使方案查询返回标准方案，已接取时从任务数据读取方案。两位的置位条件待确认。<br />
        /// a2：完整 32 位值等于 1 时置位，其他值清位。<br />
        /// 索引不小于 2 时忽略，负数按低 5 位选位，只保留结果的低 8 位。
        /// </summary>
        SetWeddingQuestFlags = 0x00A2,

        /// <summary>
        /// 更新能工巧匠专精状态。<br />
        /// a1：低 8 位为 MeisterFlag 位图。
        /// </summary>
        SetCraftingSpecialists = 0x00A3,

        /// <summary>
        /// 更新风脉解锁状态、区域完成状态和飞行许可。<br />
        /// a1：完整的 AetherCurrent 事件编号，用于查找事件处理器。低 16 位为风脉位图索引。<br />
        /// a2：解锁时是否同时完成该区域的全部风脉。<br />
        /// a3：bits24–31 为 AetherCurrentCompFlgSet 行号（从 1 开始），bits8–23 为 ScreenImage 行号。<br />
        /// a4：低 8 位表示是否允许飞行。<br />
        /// a5：区域完成时是否显示教程。<br />
        /// a6：0 解锁风脉，1 撤销并清除区域完成标志。<br />
        /// 仅在撤销或解锁并完成区域风脉时应用 a4。
        /// </summary>
        UnlockAetherCurrentMsg = 0x00A4,

        /// <summary>
        /// 设置当前区域的飞行许可。<br />
        /// a1：低 8 位表示是否允许飞行。
        /// </summary>
        SetFlightPermission = 0x00A5,

        /// <summary>
        /// 设置单个对象的可见性频道。旧名 RemoveName。<br />
        /// a1：低 8 位为对象的 Visibility 频道。0 始终通过频道过滤，其他值须匹配任一允许频道。<br />
        /// 通过频道过滤的对象仍可能因其他绘制限制而隐藏。
        /// </summary>
        SetObjectVisibility = 0x00A8,

        /// <summary>
        /// 设置全局允许的可见性频道，刷新所有对象的频道过滤，不修改对象自身的频道。<br />
        /// a1：低 8 位为第一允许频道编号。第二允许频道由事件维护。<br />
        /// 对象频道为 0 或匹配任一允许频道时通过过滤。将 a1 设为 0 不会显示全部对象。
        /// </summary>
        SetVisibilityChannel = 0x00A9,

        /// <summary>
        /// 开始事件屏幕过渡，清空可用动作列表，限制交互和跳跃，隐藏相关界面并请求 FadeBack。<br />
        /// a1–a4 不使用。
        /// </summary>
        ScreenFadeOut = 0x00AA,

        /// <summary>
        /// 按职业和等级生成可用技能列表。<br />
        /// a1：bits16–23 为主职业，bits8–15 为基础职业，bits0–7 为附加职业。<br />
        /// a2：低 8 位为主职业等级。<br />
        /// a4：低 8 位为附加职业等级。<br />
        /// a3、a5 的低 8 位会转发，列表构建时不使用。
        /// </summary>
        SetAvailableActions = 0x00AB,

        /// <summary>客户端调用空函数后返回，不读取参数。</summary>
        Ignored00AC = 0x00AC,

        /// <summary>
        /// 清除可用技能列表。<br />
        /// a1–a4 不使用。
        /// </summary>
        ClearAvailableActions = 0x00AD,

        /// <summary>
        /// 记录冒险录的资源行号，供事件脚本读取。<br />
        /// a1：低 8 位为 Booster 行号，脚本读取后重置为 0xFF。
        /// </summary>
        SetBoosterId = 0x00AE,

        /// <summary>
        /// 刷新指定事件处理器关联的地图、交互和界面状态。<br />
        /// a1：EventId，找不到相应处理器时忽略。
        /// </summary>
        RefreshEventHandler = 0x00AF,

        /// <summary>
        /// 为指定记录设置节庆编号并清空其 16 位任务进度标记。<br />
        /// a1：低 8 位为 Festival 编号。<br />
        /// a2：低 8 位为记录槽索引。
        /// </summary>
        ResetFestivalQuestFlags = 0x00B0,

        /// <summary>跨服小队有多名成员时，按首位以外的成员资料刷新深层迷宫存档列表。不读取参数。</summary>
        RefreshDeepDungeonSave = 0x00B4,

        /// <summary>
        /// 同步骑乘剩余时间，用于显示骑乘状态的时限。<br />
        /// a1：无符号 32 位整数，单位 0.01 秒，0 表示无此倒计时。<br />
        /// 本机下坐骑时清除该时限。
        /// </summary>
        SetMountTimeRemaining = 0x00B5,

        /// <summary>
        /// 更新多玛方城战、烈羽争锋等玩法的解锁位图。<br />
        /// a1：位索引。<br />
        /// a2：是否置位。
        /// </summary>
        SetSpecialContentUnlocks = 0x00B6,

        /// <summary>
        /// 由副本控制器在固定位置播放特效。<br />
        /// a1：VFX 行号。<br />
        /// a2、a3、a4：各取低 16 位，依次为压缩 X、Y（高度）、Z。<br />
        /// a5：强制回收时间（无符号毫秒数）。0 关闭此计时，特效仍可能自行结束。<br />
        /// a6：关联角色的 EntityId。0xE0000000 表示不关联，其他值须能找到对应的 BattleChara。
        /// </summary>
        PositionVFX = 0x00B7,

        /// <summary>
        /// 由副本控制器在两个对象之间播放特效。两个对象必须存在，可以是同一个对象。<br />
        /// a1：VFX 行号。<br />
        /// a2、a3：分别为来源和目标的 EntityId。<br />
        /// a4：强制回收时间（无符号毫秒数）。0 关闭此计时，特效仍可能自行结束。
        /// </summary>
        TargetVFX = 0x00B8,

        /// <summary>
        /// 更新永结同心典礼的照明与装饰。<br />
        /// a1：低 8 位为照明效果，1 自然光、2 浪漫。<br />
        /// a2：低 8 位为装饰颜色，1–6 依次为无、白、粉、橙、蓝、红。
        /// </summary>
        SetWeddingDecorations = 0x00B9,

        /// <summary>更新永结同心周年纪念通知并显示提示 9386。不读取参数。</summary>
        NotifyWeddingAnniversary = 0x00BA,

        /// <summary>
        /// 计算本地相对 UTC 的分钟差，扣除夏令时偏移后向远离零的方向取整到 15 分钟的倍数，再加回夏令时偏移，加 1440 后作为命令 820 的首个参数。<br />
        /// a1：无符号 32 位 Unix 时间戳（秒），用于计算并原样回传。<br />
        /// a2：原样回传至命令的第三项，具体用途待确认。<br />
        /// a3：原样回传至命令的第四项，具体用途待确认。
        /// </summary>
        TimeZoneResponse = 0x00BB,

        /// <summary>
        /// 分别更新 CustomTalk 事件的地图和名称牌图标。<br />
        /// a1：地图 IconId，0 移除对应地图标记。<br />
        /// a2：名称牌 IconId，0 删除对应关联。<br />
        /// a3：Level 行号，提供地图位置和半径，并与对象的 LayoutId 匹配。<br />
        /// a4：完整的 CustomTalk 事件编号。
        /// </summary>
        SetCustomTalkIcons = 0x00BC,

        /// <summary>
        /// 更新任务副本排队顺位，必要时打开排队窗口。<br />
        /// a1：EventHandlerId，找不到对应处理器时忽略。<br />
        /// a2：无符号排队顺位，达到 50 时显示「50以后」。
        /// </summary>
        SetQuestInstanceQueue = 0x00BD,

        /// <summary>
        /// 更新当前重玩章节的任务进度位，影响后续任务选择，不修改全局完成记录。<br />
        /// a1：低 5 位为 QuestRedo 中的任务索引。<br />
        /// a2：是否标记完成。
        /// </summary>
        SetQuestRedoProgress = 0x00BE,

        /// <summary>
        /// 完成重玩任务流程切换，按当前状态刷新界面与地图标记。<br />
        /// a1：是否跳过两层屏幕过渡，不影响其他收尾步骤。
        /// </summary>
        CompleteQuestRedoTransition = 0x00BF,

        /// <summary>
        /// 登记触发重玩章节开放提示的任务，在该任务结束时提示追加新章节。<br />
        /// a1：低 16 位为任务短编号。<br />
        /// a2：低 16 位传给 LogMessage 1647，当前文本不显示此值。
        /// </summary>
        SetQuestRedoChapterNotice = 0x00C0,

        /// <summary>
        /// 更新当前重玩任务允许进入的副本列表，按 ContentFinderCondition 行号保存。a2–a6 均取低 16 位。<br />
        /// a1：0 重建列表，其他值追加条目。<br />
        /// a2：重建时为关联任务短编号，追加时为首个副本行号，含 0。<br />
        /// a3：重建时为预留容量，追加时为可选的第二个副本行号，0 跳过。<br />
        /// a4：两种模式均可追加的副本行号，0 跳过此项及后续项。<br />
        /// a5：非零时继续追加副本行号，0 时跳过 a6。<br />
        /// a6：非零时追加的末项副本行号。
        /// </summary>
        SetQuestRedoContentAllowance = 0x00C1,

        /// <summary>
        /// 更新中庸工艺馆交货任务的剧情开放资格并刷新任务事件，独立于全局任务完成位。<br />
        /// a1：低 16 位为任务编号。<br />
        /// a2：是否加入资格列表，关闭时移除。
        /// </summary>
        SetCrystariumDeliveryProgress = 0x00C2,

        /// <summary>
        /// 同步苍穹街复兴七项特殊任务的附加资格，并刷新任务事件。<br />
        /// a1：任务短编号，与 0x10000 按位或得到事件编号。<br />
        /// a2：是否具备该任务的附加资格。
        /// </summary>
        SetIshgardQuestEligibility = 0x00C3,

        /// <summary>
        /// 更新多变迷宫、幻巧战及部分深层迷宫首领等内容的解锁位图并刷新界面。<br />
        /// a1：位索引，每字节从低位开始排列。<br />
        /// a2：是否已解锁。
        /// </summary>
        SetAdditionalContentUnlocks = 0x00C4,

        /// <summary>
        /// 更新多变迷宫、幻巧战及部分深层迷宫首领等内容的完成位图。<br />
        /// a1：位索引，每字节从低位开始排列。<br />
        /// a2：是否已完成。
        /// </summary>
        SetAdditionalContentClears = 0x00C5,

        /// <summary>
        /// 更新任务的附加资格状态。<br />
        /// a1：低 16 位为任务短编号。<br />
        /// a2、a3：分别为资格状态的高、低 32 位。只有存在该任务的记录且完整状态为 0 才通过此项检查。
        /// </summary>
        SetQuestEligibility = 0x00C6,

        /// <summary>
        /// 刷新任务事件和地图标记。<br />
        /// a1：低 16 位为任务编号，0 刷新全部任务。
        /// </summary>
        RefreshQuestMarkers = 0x00C7,

        /// <summary>
        /// 让角色及其坐骑入场显现，也用于复活。ActorControl 和 ActorControlSelf 使用相同的参数。<br />
        /// a1：1 时从完全透明开始，以 1 秒完成全程的速率渐显，其他值立即显现。<br />
        /// a2：是否播放复活动作 77 并显示 LogMessage 560。<br />
        /// a3：低 16 位为可选的 ActionTimeline 行号。<br />
        /// a4：低 16 位为可选的 VFX 行号，特效登记到 VfxContainer 槽 13。
        /// </summary>
        ZoneIn = 0x00C8,

        /// <summary>
        /// 瞬移角色，保留当前朝向。<br />
        /// a1、a2、a3：各取低 16 位，依次为压缩 X、Y（高度）、Z。
        /// </summary>
        ZoneInDefaultPos = 0x00C9,

        /// <summary>
        /// 处理传送请求结果。获准后才尝试施放传送，此时尚未到达目的地。<br />
        /// a1：结果码。<br />
        /// 0: 尝试执行动作 5，提交失败时发送命令 204<br />
        /// 2: 金币不足<br />
        /// 4: 两次提交提示 1661「无法进行操作。」，复用同一屏幕提示，具体原因待确认<br />
        /// 5: 未与目的地以太之光交感<br />
        /// 6: 正在执行其他传送<br />
        /// 其他值: 提交通用提示 1661。<br />
        /// a2：传送目的地的 Aetheryte 行号。<br />
        /// a3：仅在请求获准时使用，决定是否在施法前提示队友不满足条件（1662）。
        /// </summary>
        TeleportStart = 0x00CB,

        /// <summary>
        /// 接收队友的传送邀请。<br />
        /// a1：是否直接提示无法接受传送（LogMessage 441）。<br />
        /// a2：目的地 Aetheryte 行号，查表及提示使用完整编号，邀请界面缓存低 8 位。<br />
        /// a3：邀请者在本机小队中的索引，从 0 开始，用于查询角色名和跨服世界名。
        /// </summary>
        OnInvitationTelepo = 0x00CC,

        /// <summary>
        /// 结束传送请求的 UI 等待状态。<br />
        /// a1–a4 不使用。
        /// </summary>
        TeleportDone = 0x00CD,

        /// <summary>旧解析器称为传送完成后淡出，Sapphire 称为城内传送。实际用途和参数待确认。国服 7.59 主表转入默认分派。</summary>
        TeleportDoneFadeOut = 0x00CE,

        /// <summary>
        /// 旧解析器称为清除区域屏幕提示，Sapphire 在玩家开始传送或战斗 NPC 消失时发送。当前用途待确认。国服 7.59 主表转入默认分派。<br />
        /// 以下为 Sapphire 的 ActorControlSelf 发送参数。<br />
        /// a1：传送类型，战斗 NPC 分支固定为 4。<br />
        /// a2：普通传送重复传送类型，战斗 NPC 分支传实体 ID。<br />
        /// a3：普通传送为 0，战斗 NPC 分支为 1。<br />
        /// a4：普通传送时为当前区域 ID。<br />
        /// a5：普通传送时为 1。
        /// </summary>
        DespawnZoneScreenMsg = 0x00CF,

        /// <summary>
        /// 仅在等待区域边界预请求应答时处理，与 0x0198 共用处理逻辑。<br />
        /// a1：0 允许继续跨区，1 按当前状态恢复或清除临时位置控制，其他值中止并清除切区状态。<br />
        /// a2：获准时保存的 32 位附加值，与 ExitRange 实例编号及触发坐标一同原样回传。
        /// </summary>
        ExitRangeResponse = 0x00D0,

        /// <summary>
        /// 显示分线选择窗口及人数信息。<br />
        /// a1：TerritoryType 行号。<br />
        /// a2：分线数量。<br />
        /// a3：第一条分线的玩家人数。<br />
        /// a4：第二条分线的玩家人数。<br />
        /// a5: 第三条分线人数<br />
        /// a6: 第四条分线人数。
        /// </summary>
        InstanceSelectDlg = 0x00D2,

        /// <summary>
        /// 结束临时位置控制。<br />
        /// a1–a4 不使用。
        /// </summary>
        ReleaseTemporaryPositionControl = 0x00D3,

        /// <summary>
        /// 远端实体退场表现和移交清理。<br />
        /// a1：0、2 从当前不透明度起每逻辑秒降低 2，其他值立即隐藏。<br />
        /// a2：低 16 位为可选 VFX 编号。<br />
        /// a3：0 收回子对象，1 保留子对象。<br />
        /// a4：脱离跟随目标时，0 使用缓存终点，非零沿水平方向外推，地面 5 米、飞行 15 米，高度不变。
        /// </summary>
        ActorDespawnEffect = 0x00D4,

        /// <summary>
        /// 脱离指定事件范围。<br />
        /// a1：EventRange 布局实例 ID（LayoutInstanceType=49/0x31）。
        /// </summary>
        RecoverFromEventRange = 0x00D5,

        /// <summary>
        /// 按 GimmickJump 配置启动机关跳跃或击飞。<br />
        /// a1：高 16 位为压缩 X，低 16 位为压缩 Y（高度）。<br />
        /// a2：低 16 位为压缩 Z。<br />
        /// a3：低 8 位为 GimmickJump 行号，bit16 传入移动控制器的标志位。<br />
        /// a4：移动确认序号，受限状态下可通过命令 602 确认。
        /// </summary>
        GimmickJump = 0x00DC,

        /// <summary>
        /// 启动延后机关跳跃。<br />
        /// a1–a4 不使用。
        /// </summary>
        StartPendingGimmickJump = 0x00DD,

        /// <summary>
        /// 为非本机角色播放带位移的动作。ActionTimelineMove 行 1 使用包内终点，其他行从角色当前位置按表计算。<br />
        /// a1：高 16 位为压缩 X，低 16 位为压缩 Y（高度）。<br />
        /// a2：高 16 位为压缩 Z，低 16 位为压缩朝向。<br />
        /// a3：低 8 位为 ActionTimelineMove 行号。<br />
        /// a4：低 16 位为 ActionTimeline 行号。
        /// </summary>
        PlayRemoteTimelineMove = 0x00DF,

        /// <summary>
        /// 设置水平移动目标，保持当前高度。<br />
        /// a1、a2：各取低 16 位，分别为压缩 X、Z。
        /// </summary>
        SetHorizontalMoveTarget = 0x00E0,

        /// <summary>
        /// 沿绝对方向击退，保持当前高度。<br />
        /// a1：低 16 位为压缩绝对朝向。<br />
        /// a2：无符号整数除以 10000 得到距离（米）。<br />
        /// a3：无符号整数除以 10000 得到平移和旋转的持续时间（游戏逻辑秒）。
        /// </summary>
        KnockBack = 0x00E1,

        /// <summary>
        /// 强制移动到指定位置并转向。<br />
        /// a1、a2、a3：各取低 16 位，依次为压缩 X、Y（高度）、Z。<br />
        /// a4：低 16 位为压缩朝向。<br />
        /// a5：无符号整数除以 10000 得到平移和旋转的持续时间（游戏逻辑秒）。<br />
        /// a6：<br />
        /// 1: 优先级 3，本机满足条件时阻止较低优先级的移动<br />
        /// 2: 优先级 2，本机暂时阻止后续分量和向量移动<br />
        /// 其他值: 优先级 0。<br />
        /// a7、a8 不使用。
        /// </summary>
        ForcedMovement = 0x00E2,

        /// <summary>
        /// 清理时间轴移动。<br />
        /// a1–a4 不使用。
        /// </summary>
        ClearTimelineMove = 0x00E3,

        /// <summary>
        /// 结束时间轴移动。<br />
        /// a1–a4 不使用。
        /// </summary>
        FinishTimelineMove = 0x00E4,

        /// <summary>
        /// 解除远端特殊移动。<br />
        /// a1–a4 不使用。
        /// </summary>
        ReleaseRemoteSpecialMove = 0x00E5,

        /// <summary>
        /// 以本机角色当前位置为起点，按动作时间轴的移动规则处理位移。<br />
        /// a1：低 8 位为 ActionTimelineMove 行号。<br />
        /// a2：低 16 位为 ActionTimeline 行号。<br />
        /// a3：低 16 位为压缩朝向。
        /// </summary>
        SetLocalMovementParameters = 0x00E7,

        /// <summary>
        /// 播放带终点的受控动作，由当前位置和终点计算朝向。<br />
        /// a1：低 8 位为 ActionTimelineMove 行号。<br />
        /// a2：低 16 位为 ActionTimeline 行号。<br />
        /// a3、a4、a5：各取低 16 位，依次为压缩 X、Y（高度）、Z。
        /// </summary>
        PlayControlledMoveTimeline = 0x00E8,

        /// <summary>
        /// 取消受控运动。<br />
        /// a1–a4 不使用。
        /// </summary>
        CancelControlledMovement = 0x00EB,

        /// <summary>
        /// 设置本机后续周期移动上报及重同步的附加标志，收到时不会立即上报或移动。<br />
        /// a1：低 8 位按位或入上报标志。同区传送和机关弹射可共用低两位的 1、2、3、0 循环，具体用途待确认。<br />
        /// 客户端在腾空状态 2–4 时追加 0x10，动作位移时追加 0x20，部分上报路径追加 0x40，从坐姿或睡姿转入特定移动状态时还可追加 0x100。<br />
        /// 合并后的 bit5 可在本机录制时追加 0x00EF，bit6 选择扩展移动包的发送方式。
        /// </summary>
        SetMovementReportFlags = 0x00EC,

        /// <summary>
        /// 碰撞位移请求应答。<br />
        /// a1：<br />
        /// 0: 重发请求<br />
        /// 1: 清除请求。
        /// </summary>
        CollisionMoveResponse = 0x00ED,

        /// <summary>
        /// 重试潜水请求。<br />
        /// a1–a4 不使用。
        /// </summary>
        RetryDive = 0x00EE,

        /// <summary>
        /// 等待服务端位置收尾。<br />
        /// a1–a4 不使用。
        /// </summary>
        FinishTimelineMoveAtServerPosition = 0x00EF,

        /// <summary>
        /// 转向指定朝向。<br />
        /// a1：低 16 位为压缩朝向。
        /// </summary>
        TurnToDirection = 0x00F0,

        /// <summary>
        /// 带 ActionTimeline 的强制传送。<br />
        /// a1：<br />
        /// bits16–31: 压缩 X<br />
        /// bits0–15: 压缩 Y（高度）。<br />
        /// a2：<br />
        /// bits16–31: 压缩 Z<br />
        /// bits0–15: 压缩朝向。<br />
        /// a3：<br />
        /// bits0–15: ActionTimeline 编号<br />
        /// bit16: 抑制本机移动时第三人称镜头自动转向<br />
        /// bit17: 跳过直接播放，等待 ActionTimelineMove 类型 3 事件再推进位置插值。<br />
        /// a4：移动确认序号，受限状态下可通过 ExecuteCommand 611 确认。
        /// </summary>
        WarpWithAnimation = 0x00F1,

        /// <summary>
        /// 启动目标点受控移动。<br />
        /// a1：<br />
        /// bits16–31: 压缩 X<br />
        /// bits0–15: 压缩 Y（高度）。<br />
        /// a2：bits16–31: 压缩 Z。<br />
        /// a3：移动确认序号。<br />
        /// 以指定终点进入受控移动状态；可被优先级更高的移动阻止。
        /// </summary>
        StartPackedTargetMove = 0x00F2,

        /// <summary>
        /// 相对角色定位与双方动作。<br />
        /// a1：参考角色 EntityId。<br />
        /// a2：<br />
        /// bits16–23: 相对 X<br />
        /// bits8–15: 相对 Y<br />
        /// bits0–7: 相对 Z<br />
        /// 各项÷10 米。<br />
        /// a3：<br />
        /// bits0–15: 相对角度，数值−180 度<br />
        /// bits16–31: 0 跑步、1 步行。<br />
        /// a4：到位后双方播放的 ActionTimeline 编号。<br />
        /// 终点按收包时参考角色的位置、朝向计算；不会持续跟随。步行速度 2 米/秒，跑步 5 米/秒。
        /// </summary>
        MoveAndPlayPairedTimeline = 0x00F3,

        /// <summary>
        /// 设置附加水平速度。<br />
        /// a1：X 方向速度，IEEE754 单精度浮点数位模式。<br />
        /// a2：Y 方向分量，IEEE754 单精度浮点数位模式。<br />
        /// a3：Z 方向速度，IEEE754 单精度浮点数位模式。<br />
        /// 当前移动仅应用 X、Z；Y 仍参与全零关闭判定。
        /// </summary>
        SetAdditionalMovementVelocity = 0x00F4,

        /// <summary>
        /// 停止布局路线移动。<br />
        /// a1–a4 不使用。
        /// </summary>
        StopClientPath = 0x00F5,

        /// <summary>
        /// 潜水与上浮控制。<br />
        /// a1：<br />
        /// 0: 请求潜水<br />
        /// 1: 请求上浮。
        /// </summary>
        DiveControl = 0x00F6,

        /// <summary>
        /// 显示指定战斗角色获得经验的提示，不修改经验值。<br />
        /// a1：角色 EntityId，找不到角色时忽略。<br />
        /// a2：获得的经验值。<br />
        /// a3：显示的经验加成百分比，经验值或加成为 0 时省略。
        /// </summary>
        ShowCharacterExperience = 0x00FB,

        /// <summary>
        /// 角色与本机水平距离不超过 25 米时，逐级显示提示 1339。<br />
        /// a1：新等级，含该级。<br />
        /// a2：原等级，从下一级开始显示。
        /// </summary>
        ShowNearbyLevelUp = 0x00FC,

        /// <summary>
        /// 同步搭档陆行鸟资料。旧名：CompanionUnlock。<br />
        /// a1：低 8 位为搭档数据编号，同时清除同步标志。<br />
        /// a2：是否更新剩余时间。<br />
        /// a3：剩余时间，单位为 0.01 秒。<br />
        /// a4：当前经验值。<br />
        /// a5、a6：各取低 8 位，分别为星级和技能点。
        /// </summary>
        UpdateBuddyData = 0x00FD,

        /// <summary>
        /// 解锁陆行鸟装甲并输出获得消息。<br />
        /// a1：BuddyEquip 行号（0–111）。
        /// </summary>
        ObtainBarding = 0x00FE,

        /// <summary>
        /// 设置陆行鸟装甲槽。<br />
        /// a1：<br />
        /// 0: 头部<br />
        /// 1: 身体<br />
        /// 2: 脚部。<br />
        /// a2：BuddyEquip 行号（0–111），保存低 8 位。
        /// </summary>
        EquipBarding = 0x00FF,

        /// <summary>
        /// 坐骑鸟甲模型。<br />
        /// a1：<br />
        /// 0: 头部<br />
        /// 1: 身体<br />
        /// 2: 脚部。<br />
        /// a2：装备模型基础 ID。
        /// </summary>
        SetMountBardingModel = 0x0100,

        /// <summary>
        /// 设置召唤物与搭档对象。回放使用回放小队资料。<br />
        /// a1：拥有者／队伍成员 EntityId。<br />
        /// a2：a5=1 时为 Pet 行号，不能唯一确定幻化后的外观。a5=2 时为伙伴索引 0–6，最终槽号为 a2+2。<br />
        /// a3：召唤物或搭档 EntityId。<br />
        /// a4：非零且有效槽内的实体发生变化时刷新九槽缓存。<br />
        /// a5：<br />
        /// 0: 搭档陆行鸟，槽 0<br />
        /// 1: 职业宠物，槽 1，按 a1 更新小队资料，不受 a4 限制<br />
        /// 2: 副本支援伙伴，槽 2–8。
        /// </summary>
        SetCompanionEntity = 0x0101,

        /// <summary>
        /// 伙伴离开提示与可选离场动作。<br />
        /// a1：<br />
        /// 0: 不播放离场动作<br />
        /// 1: 播放离场动作。
        /// </summary>
        CompanionMsg1 = 0x0102,

        /// <summary>
        /// 搭档离开消息。<br />
        /// a1–a4 不使用。
        /// </summary>
        CompanionMsg2 = 0x0103,

        /// <summary>
        /// 同步宠物类型、指令、姿态、战斗方式与指令限制。a1–a4 均取低 8 位。<br />
        /// a1：Pet 行号，变化时通知事件和界面。0 表示当前无可用宠物，实体可能稍后才回收。<br />
        /// a2：当前指令（Order），如 2 跟随、3 移动、4 待命。<br />
        /// a3：当前姿态（Stance），如 5 截击、6 等待指示。<br />
        /// a4：战斗方式的 PetAction 行号，a1 归零后仍可保留。7 为自主战斗，表中另有 8 协助战斗。<br />
        /// a5：是否限制下达宠物指令及按实体 ID 选取宠物。<br />
        /// 回放仅更新小队资料中的 a1、a3、a4，不改写本机 PetInfo。
        /// </summary>
        ShowPetHotbar = 0x0104,

        /// <summary>
        /// 更新搭档陆行鸟星级，当前等级单独保存。<br />
        /// a1：低 8 位为星级 Stars。<br />
        /// a2：新技能等级上限，非零时显示提示 4468。
        /// </summary>
        SetBuddyStars = 0x0105,

        /// <summary>
        /// 更新搭档陆行鸟三系技能等级并刷新搭档窗口。<br />
        /// a1：低 8 位为防护系等级。<br />
        /// a2：低 8 位为进攻系等级。<br />
        /// a3：低 8 位为治疗系等级。
        /// </summary>
        SetBuddySkillRanks = 0x0106,

        /// <summary>
        /// 搭档骑乘状态。<br />
        /// a1：<br />
        /// 0: 未骑乘<br />
        /// 1: 骑乘中。
        /// </summary>
        SetBuddyMounted = 0x0107,

        /// <summary>
        /// 角色和搭档均存在时处理指令并显示提示 669。<br />
        /// a1：指令目标的 EntityId。<br />
        /// a2：BuddyAction 行号。2 不改变当前指令，其他值将低 8 位保存为当前指令。
        /// </summary>
        BuddyCommand = 0x0108,

        /// <summary>
        /// 搭档技能习得提示。<br />
        /// a1：<br />
        /// 0: 防护<br />
        /// 1: 攻击<br />
        /// 2: 治疗。<br />
        /// a2：BuddySkill 行号。
        /// </summary>
        ActionLearnMsg = 0x0109,

        /// <summary>
        /// 角色半秒淡出，并启用特殊透明度控制。<br />
        /// a1–a4 不使用。
        /// </summary>
        ActorFadeOut = 0x010A,

        /// <summary>
        /// 从透明开始一秒渐显。<br />
        /// a1–a4 不使用。
        /// </summary>
        ActorFadeIn = 0x010B,

        /// <summary>
        /// 伙伴撤退/离开日志。<br />
        /// a1：BNpcName 资源行号，作为离开日志中伙伴/对象的名称。
        /// </summary>
        WithdrawMsg = 0x010C,

        /// <summary>
        /// 伙伴命令日志。<br />
        /// a1：LogMessage642 的对象/伙伴引用参数。<br />
        /// a2：LogMessage642 的命令引用参数。
        /// </summary>
        OrderCompanion = 0x010D,

        /// <summary>
        /// 设置跟随宠物/迷你宠物。<br />
        /// a1：Companion 编号；0 移除。
        /// </summary>
        ToggleCompanion = 0x010E,

        /// <summary>
        /// 设置跟随宠物解锁位并可输出习得消息。<br />
        /// a1：Companion 行号/解锁位索引。<br />
        /// a2：<br />
        /// 0: 移除解锁<br />
        /// 1: 解锁；首次解锁时提示。
        /// </summary>
        LearnCompanion = 0x010F,

        /// <summary>
        /// 角色快速淡出。<br />
        /// a1–a4 不使用。<br />
        /// 旧名 ActorFateOut1，其中 Fate 为 Fade 的拼写错误。
        /// </summary>
        ActorQuickFadeOut = 0x0110,

        /// <summary>
        /// 同步搭档陆行鸟喜爱的饲料并刷新窗口。<br />
        /// a1：低 8 位为 FavoriteFeed 编号。
        /// </summary>
        SetBuddyFavoriteFeed = 0x0111,

        /// <summary>
        /// 更新搭档陆行鸟羽色并刷新界面。<br />
        /// a1：低 8 位为染剂颜色编号 CurrentColorStainId。
        /// </summary>
        SetBuddyFeatherColor = 0x0112,

        /// <summary>
        /// 同步搭档陆行鸟资料并刷新搭档窗口。<br />
        /// a1：32 位当前经验值。<br />
        /// a2：低 8 位为星级。<br />
        /// a3：低 8 位为偏好饲料编号。<br />
        /// a4：低 8 位为羽色对应的染剂颜色编号。
        /// </summary>
        SetBuddyProgress = 0x0113,

        /// <summary>
        /// 同步副本支援队员列表。<br />
        /// a1：低 8 位为 DutyHelper 槽索引 0–6。<br />
        /// a2：低 8 位等于 1 时设置 HasHelpers，其他值清除该标志。<br />
        /// a3：低 16 位为DawnMember 行号。首个职业字段用于确定职能图标，第二个字段用于职业图标，值为 0 时沿用首个字段，255 时使用通用图标 62046。
        /// </summary>
        SetDutyHelpers = 0x0114,

        /// <summary>
        /// 冒险者分队战术指令。<br />
        /// a1：<br />
        /// BgcArmyAction 行号<br />
        /// 1: 战斗开始<br />
        /// 2: 撤退<br />
        /// 3: 撤退解除<br />
        /// 4: 极限技。
        /// </summary>
        SquadronTacticalOrder = 0x0115,

        /// <summary>
        /// 小队组成横幅。<br />
        /// a1：<br />
        /// 8: 满编小队横幅<br />
        /// 4–7: 轻锐小队横幅<br />
        /// 0–3: 不显示。
        /// </summary>
        ShowPartyComposition = 0x0116,

        /// <summary>
        /// 角色跟随模型。<br />
        /// a1：低 16 位为 FollowMount 行号，0 触发清理路径。
        /// </summary>
        SetFollowMountModel = 0x0117,

        /// <summary>
        /// 播放情感动作并通知事件处理器。<br />
        /// a1：Emote 行号，仅表中指定允许标志非零时处理。<br />
        /// a3：<br />
        /// bit0: 不显示日志<br />
        /// bit1: 跳过动作播放<br />
        /// bit3: 跳过初始坐下动作 50、51。<br />
        /// a2、a4：此分支不读取。<br />
        /// targetId：独立的 64 位动作目标编号，同时用于事件通知。
        /// </summary>
        Emote = 0x0122,

        /// <summary>
        /// 中断表情。<br />
        /// a1–a4 不使用。
        /// </summary>
        EmoteInterrupt = 0x0123,

        /// <summary>Sapphire 在取消普通或持续情感动作时广播 ActorControl，未显式传入参数。当前用途待确认。已确认的情感动作中断使用 0x0123。国服 7.59 主表转入默认分派。</summary>
        EmoteModeInterrupt = 0x0124,

        /// <summary>Sapphire 旧称非立即中断持续情感动作。实际中断时机和参数待确认。国服 7.59 主表转入默认分派。</summary>
        EmoteModeInterruptNonImmediate = 0x0125,

        /// <summary>
        /// 处理宠物或搭档操作的应答。<br />
        /// a1：低 16 位为操作标识，当前处理函数未使用。<br />
        /// a2：结果码，只有 0 会清除本机的坐骑状态。
        /// </summary>
        CompanionOperationResponse = 0x0126,

        /// <summary>
        /// 切换姿势。<br />
        /// a1：<br />
        /// 0: 闲置<br />
        /// 1: 拔刀<br />
        /// 2: 坐椅<br />
        /// 3: 坐地<br />
        /// 4: 睡觉<br />
        /// 5: 伞<br />
        /// 6: 时尚配饰。<br />
        /// a2：低 8 位为该类别的姿势索引，受可用姿势数量限制。
        /// </summary>
        SetPose = 0x0127,

        /// <summary>
        /// 同步采集、制作、钓鱼和刺鱼的动作与状态。旧名：FishingLightChange。<br />
        /// a1：子命令。a2–a4 的含义随子命令变化。<br />
        /// 0、1: 主手、副手采集开始<br />
        /// 2、3: 采集成功、失败。两者均使用主手动作 258 或副手动作 266。成功时 a2 为 0 播放普通特效（_ok），非零播放特殊特效（_va），特殊奖励条件待确认<br />
        /// 4、5: 结束采集、首次记录采集笔记（a2 为 ItemId）<br />
        /// 6: 收藏品提纯，a2 为 ActionId，a3 低 8 位控制提纯暴击表现<br />
        /// 7: 扩展研究，a2 为动作 42060<br />
        /// 8、9: 主手、副手制作开始，a2 为 0–2 时先起手再待机，3–5 时直接待机。a3、a4 为工具模型编号的低、高 32 位<br />
        /// 10、11: 重建、结束持续特效，重建时取 a2 低 8 位，若 a3 非零则再取其低 8 位作为第二项特效类型<br />
        /// 12、13: 制作动作成功、失败。a2、a3 的低 16 位分别为主、副手 ActionTimeline，a4 低 8 位为特效类型。具有「工匠的绝技」（状态 3813）且 a2 不为 11619、a3 不为 11620 时改用专用特效<br />
        /// 14–17: 结束制作、普通品质完成特效、优质完成特效及动作<br />
        /// 18、19: 共用制作成功提示，品质由 a2 的物品编号决定，a3 为数量。两者均非零时按单件或多件显示<br />
        /// 20: 制作失败特效<br />
        /// 21–23: 分别播放普通品质、优质、失败的制作结束特效。三者共用主手动作 241 或副手动作 248<br />
        /// 24、25: 练习制作成功、失败，a2 为 ItemId，失败时 a3 为 0 表示制作失败，非零表示品质不足<br />
        /// 26: 钓鱼动作队列，a2–a4 依次为当前和后续两段 ActionTimeline，立即播放时取 a2 低 16 位<br />
        /// 27: 钓鱼环境音，a2 低两位为 0 水、1 沙、2 云、3 熔岩<br />
        /// 28、38–40: 同步钓鱼工具、主手、副手、制作工具模型，a2、a3 为模型编号的低、高 32 位<br />
        /// 29: a2 控制是否播放钓鱼提示特效，关闭时结束当前特效<br />
        /// 30: 清除上一条鱼的以小钓大、以小钓大 II 和放生许可<br />
        /// 31、32: 无操作、钓鱼动作收尾<br />
        /// 33: 钓获提示，a2 为 ItemId，a3 为鱼长（0.1 星寸），a4 为数量。物品编号和鱼长均非零时才显示，数量大于 1 时显示多件提示<br />
        /// 34–37: 刺鱼的准备、开始、普通和结束动作。
        /// </summary>
        LifeSkillControl = 0x012C,

        /// <summary>
        /// 更新采集点缓存，并同步对应采集事件的剩余次数。<br />
        /// a1：缓存槽索引 0–11，越界时忽略。<br />
        /// a2：完整 32 位写入缓存，低 16 位与 0x30000 按位或得到采集事件编号。<br />
        /// a3：低 8 位为剩余采集次数。
        /// </summary>
        SetGatheringPoint = 0x012D,

        /// <summary>
        /// 仅更新采集点的剩余次数，不改变总次数。<br />
        /// a1：低 16 位为采集事件短编号。<br />
        /// a2：低 8 位为剩余采集次数。
        /// </summary>
        SetGatheringAttempts = 0x012E,

        /// <summary>
        /// 刷新采集感知。<br />
        /// a1：<br />
        /// bits0–15: 第 1 个采集事件短编号<br />
        /// bits16–31: 第 2 个采集事件短编号。<br />
        /// a2：<br />
        /// bits0–15: 第 3 个采集事件短编号<br />
        /// bits16–31: 第 4 个采集事件短编号。<br />
        /// a3：<br />
        /// bits0–15: 第 5 个采集事件短编号<br />
        /// bits16–31: 第 6 个采集事件短编号。<br />
        /// a4：<br />
        /// bits0–15: 第 7 个采集事件短编号<br />
        /// bits16–31: 第 8 个采集事件短编号。<br />
        /// 最多更新八个采集点。
        /// </summary>
        GatheringSenseMsg = 0x0130,

        /// <summary>
        /// 单参数日志。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：可选数值参数，非零才加入参数列表。
        /// </summary>
        PartyMsg = 0x0131,

        /// <summary>
        /// 采集点感知消失提示。<br />
        /// a1：GatheringPointName 资源行号，Log3502 直接取该名称。<br />
        /// a2：<br />
        /// 0: 清槽 2<br />
        /// 1: 清 MiniMapGatheringMarker 槽 1。
        /// </summary>
        GatheringSenseMsg1 = 0x0132,

        /// <summary>
        /// 关闭对应的普通采集或收藏品采集窗口，清除活动采集记录和选择状态。<br />
        /// a1：低 16 位为采集事件短编号。
        /// </summary>
        CloseGatheringUi = 0x0133,

        /// <summary>
        /// 在本机角色处显示收藏价值飘字，不修改实际收藏价值。<br />
        /// a1：低 16 位为采集事件短编号，找不到事件时忽略。<br />
        /// a2：显示的 32 位整数。<br />
        /// a3：是否使用暴击样式。
        /// </summary>
        ShowCollectability = 0x0134,

        /// <summary>
        /// 角色播放动作 8056，本机额外播放动作 13040 并在目标位置生成 gat_ref_pt 特效。<br />
        /// a3：目标的 32 位对象编号，零扩展为 GameObjectId。目标无效时忽略。
        /// </summary>
        PlayGatheringEffect = 0x0135,

        /// <summary>
        /// 启用限时采集点。<br />
        /// a1：低 16 位为采集事件短编号，与 0x30000 按位或得到事件编号。<br />
        /// a2：低 8 位为对象选择键。类型 2、5 的采集点要求该键与对象生成包中的选择键匹配才可显示和选中。
        /// </summary>
        ActivateGatheringPoint = 0x0136,

        /// <summary>
        /// 停用限时采集点并恢复采集次数。<br />
        /// a1：低 16 位为采集事件短编号。<br />
        /// a2：是否跳过小地图感知标记清理。执行清理时，GatheringType 0、1 对应槽 1，2、3 对应槽 2。
        /// </summary>
        DeactivateGatheringPoint = 0x0137,

        /// <summary>
        /// 同步采集次数并授予采集点要求的服务器许可。等级、探知状态和可用次数仍需另行检查。<br />
        /// a1：低 16 位为采集事件短编号。<br />
        /// a2：低 8 位同时写入总次数和剩余次数。
        /// </summary>
        GatheringSenseMsg2 = 0x0138,

        /// <summary>
        /// 撤销采集点的服务器许可，仅影响要求此许可的采集点，不改变剩余次数。<br />
        /// a1：低 16 位为采集事件短编号。
        /// </summary>
        RevokeGatheringPermission = 0x0139,

        /// <summary>
        /// 设置 GatheringPoint.Type 4 所需的启用标志，将剩余次数恢复为总次数。<br />
        /// a1：低 16 位为采集事件短编号。
        /// </summary>
        ActivateType4GatheringPoint = 0x013A,

        /// <summary>
        /// 清除 GatheringPoint.Type 4 所需的启用标志，恢复采集次数，并清除小地图感知标记槽 4。<br />
        /// a1：低 16 位为采集事件短编号。
        /// </summary>
        DeactivateType4GatheringPoint = 0x013B,

        /// <summary>
        /// 更新「海洋之相」可发现的特殊刺鱼点次数，仅对 GatheringPoint.Type 6 生效。<br />
        /// a1：低 16 位为采集事件短编号。<br />
        /// a2：低 8 位同时设为总次数和剩余次数。
        /// </summary>
        SetSpearfishingSpecialPoint = 0x013C,

        /// <summary>
        /// 为 GatheringPoint.Type 8 选择采集对象并恢复采集次数。<br />
        /// a1：低 16 位为采集事件短编号。<br />
        /// a2：低 8 位按有符号字节比较，只有 0–127 可匹配对象生成记录中的无符号选择键。
        /// </summary>
        SelectType8GatheringPoint = 0x013E,

        /// <summary>
        /// 清零剩余采集次数，将对象选择键重置为 0xFF。<br />
        /// a1：低 16 位为采集事件短编号。<br />
        /// a2：是否跳过小地图感知标记清理。清理时 GatheringType 0、1 对应槽 1，2、3 对应槽 2。
        /// </summary>
        ClearGatheringState = 0x013F,

        /// <summary>
        /// 显示钓获、鱼类图鉴与钓鱼纪录提示。国服 7.50 起改用独立消息，区别于 0x012C 的子命令 33。<br />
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
        /// a4：低 8 位为海钓星级，有海钓星级时替代普通等级和星级。
        /// </summary>
        FishingMsg = 0x0140,

        /// <summary>
        /// 更新指定分组的最大尺寸纪录。<br />
        /// a1：32 位 FishingRecordType 行号，界面读取分组 0–43。<br />
        /// a2：低 16 位为鱼种行号，1–19999 查 FishParameter，20000 起查 SpearfishingItem。<br />
        /// a3：低 16 位为纪录尺寸，单位为 0.1 星寸。
        /// </summary>
        SetFishingRecord = 0x0141,

        /// <summary>
        /// 同步普通钓鱼成功次数累计值。<br />
        /// a1：累计钓鱼成功次数。<br />
        /// 绝对值，不是增量或已发现鱼种数。
        /// </summary>
        FishingTotalFishCaught = 0x0142,

        /// <summary>
        /// 按字节覆盖钓场解锁位图，按变化的位更新对应条目。<br />
        /// a1：字节索引 0–42。<br />
        /// a2：低 8 位为该字节的新值。
        /// </summary>
        SetFishingSpotUnlocks = 0x0143,

        /// <summary>
        /// 按字节覆盖已钓获鱼种位图，仅对新增的捕获标记通知界面。<br />
        /// a1：字节索引 0–190。<br />
        /// a2：低 8 位为该字节的新值。
        /// </summary>
        SetFishCaughtFlags = 0x0144,

        /// <summary>
        /// 设置当前鱼饵并提示。<br />
        /// a1：鱼饵 ItemId。
        /// </summary>
        FishingBaitMsg = 0x0145,

        /// <summary>
        /// 结束当前交互。<br />
        /// a1–a4 不使用。
        /// </summary>
        EndInteraction = 0x0146,

        /// <summary>
        /// 大鱼出现提示。<br />
        /// a1：FishingSpot 资源行号；Log3530 取该行 BigFishOnReach 列 1，Log5582 取 BigFishOnRefresh 列 3。<br />
        /// a2：<br />
        /// 0: 首次钓获<br />
        /// 1: 再次钓获。
        /// </summary>
        FishingReachMsg = 0x0147,

        /// <summary>
        /// 显示指定钓场的大鱼出现条件结束提示。<br />
        /// a1：FishingSpot 资源行号；Log3531 转读该行 BigFishOnEnd 列 2。
        /// </summary>
        FishingFailMsg = 0x0148,

        /// <summary>播放钓鱼连击成功音效，不读取参数。</summary>
        PlayFishingComboSound = 0x0149,

        /// <summary>
        /// 处理错过以小钓大机会的提示及上一条鱼的技能许可。<br />
        /// a1：0 直接提示，1 仅在未超过截止时间时提示，其他值不提示。<br />
        /// a2：ActionId。1803、1804、10624 会清除上一条鱼的以小钓大和以小钓大 II 许可。
        /// </summary>
        MoochOpportunityMissed = 0x014A,

        /// <summary>
        /// 在放生设置窗口尚未打开时加载钓场和放生选择。<br />
        /// a1：bits0–9 为普通尺寸，bits10–19 为大尺寸，分别按 FishingSpot.Item 原始槽 0–9 排列。<br />
        /// a2：FishingSpot 行号。
        /// </summary>
        OpenFishingReleaseSettings = 0x014B,

        /// <summary>
        /// 显示钓鱼放生设置的处理结果。<br />
        /// a1：1 提示修改成功，其他值提示放弃修改并关闭窗口。
        /// </summary>
        FishingReleaseSettingsResponse = 0x014C,

        /// <summary>关闭已打开的钓鱼放生设置窗口，不读取参数。</summary>
        CloseFishingReleaseSettings = 0x014D,

        /// <summary>
        /// 向等待应答的普通钓鱼图鉴返回推荐鱼饵和提钩方式。<br />
        /// a1：低 16 位为 FishingBaitParameter 行号，164 表示未知，165 表示以小钓大。<br />
        /// a2：0 未知、1 强力提钩、2 精准提钩，其他值显示空白。
        /// </summary>
        FishGuideResponse = 0x014E,

        /// <summary>
        /// 更新简易制作进度条及各项结果统计。<br />
        /// a1：本次已处理次数，制作事件另存低 8 位。<br />
        /// a2：普通品质成功次数。<br />
        /// a3：优质成功次数。<br />
        /// a4：失败次数。
        /// </summary>
        SetQuickSynthesisResults = 0x014F,

        /// <summary>
        /// 同步下次藏宝图额度与下次挑战笔记重置的绝对时间戳。<br />
        /// a1：时间戳的低 32 位。<br />
        /// a2：时间戳的高 32 位。<br />
        /// a3：NextChallengeLogResetTimestamp 的 32 位 Unix 秒，存 64 位。<br />
        /// a1、a2 合成 64 位时间戳。
        /// </summary>
        WeeklyIntervalUpdateTime = 0x0150,

        /// <summary>
        /// 按字节覆盖秘籍配方的解锁位图。<br />
        /// a1：字节索引。<br />
        /// a2：低 8 位为该字节的新值。
        /// </summary>
        SetMasterRecipeUnlocks = 0x0151,

        /// <summary>
        /// 更新三个游动饵槽和当前选择并刷新鱼饵界面。<br />
        /// a1：低 8 位为当前选择的槽位，0xFFFF 表示未选择。<br />
        /// a2：第一槽的 32 位 ItemId。<br />
        /// a3：第二槽的 32 位 ItemId。<br />
        /// a4：第三槽的 32 位 ItemId。
        /// </summary>
        SetStoredSwimBait = 0x0152,

        /// <summary>在指定角色身上播放 fis_secapp0c 钓鱼特效，不读取参数。</summary>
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
        /// a2：低 8 位为该字节的新值。
        /// </summary>
        SetSpearfishingLogUnlocks = 0x0156,

        /// <summary>
        /// 按字节覆盖刺鱼已捕获鱼种位图，仅对新增的捕获标记通知界面。<br />
        /// a1：字节索引 0–37。<br />
        /// a2：低 8 位为该字节的新值，对应 SpearfishingItem 行号 20000 + 8 × a1 + 位索引。
        /// </summary>
        SetSpearfishingCaughtFlags = 0x0157,

        /// <summary>撤销当前钓鱼事件中「雄心之饵」与「谦逊之饵」的额外使用许可，事件重置时恢复。不读取参数。</summary>
        RevokeSpecialBaitPermission = 0x0158,

        /// <summary>
        /// 同步刺鱼累计捕获数量。<br />
        /// a1：32 位累计捕获数。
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
        /// a4：入口按布尔值传递，当前提示处理函数未使用。
        /// </summary>
        MateriaMeldSuccessEffect = 0x015B,

        /// <summary>
        /// 播放镶嵌失败特效。与本机的水平边缘距离小于 5 米时显示提示 1202。<br />
        /// a1：目标装备的 ItemId。<br />
        /// a2：魔晶石的 ItemId。<br />
        /// a3：损失的魔晶石数量。<br />
        /// a4：bit1 置位时跳过镶嵌模式的失败动作，本机另走再次确认流程。bit0 传入但未使用。
        /// </summary>
        MateriaMeldFailureEffect = 0x015C,

        /// <summary>
        /// 切换魔晶石镶嵌姿态，符合职业和状态要求时加载武器模型。<br />
        /// a1、a2：分别为第一件武器模型编号的低、高 32 位，写入武器槽 2。<br />
        /// a3、a4：分别为第二件武器模型编号的低、高 32 位，写入武器槽 1。
        /// </summary>
        SetMateriaMeldPose = 0x015D,

        /// <summary>
        /// 结束魔晶石镶嵌动作。目标装备编号非零且与本机的水平边缘距离小于 5 米时显示结果。<br />
        /// a1：目标装备的 ItemId。<br />
        /// a2：魔晶石的 ItemId。<br />
        /// a3：是否成功。成功显示提示 1201，失败显示提示 1202，不影响收尾动作。<br />
        /// a4：损失的魔晶石数量，成功且无损失时省略损失提示。<br />
        /// 旧名：MateriaConvertMsg。
        /// </summary>
        MateriaMeldResult = 0x015E,

        /// <summary>
        /// 播放魔晶石镶嵌动作，可附加失败特效。0x015B、0x015C 分别处理成功和失败。<br />
        /// a1：是否允许附加 cft_matng 失败特效，关闭时仍播放镶嵌动作。<br />
        /// a2：特效分档值，具体单位待确认。<br />
        /// 0: 不播放<br />
        /// 1–15: VFX 947<br />
        /// 16–30: VFX 948<br />
        /// 大于 30: VFX 949。<br />
        /// 陆上能工巧匠使用动作 239，其他职业使用 4684，游泳和潜水时分别替换为 5793、5794。
        /// </summary>
        MeldSuccessMsg = 0x015F,

        /// <summary>
        /// 镶嵌委托窗口。<br />
        /// a1：委托窗口对方角色 EntityId；必须能找到 BattleChara 才处理。<br />
        /// a2：<br />
        /// 0: 受普通孔数限制<br />
        /// 1: 允许超出普通魔晶石孔数继续镶嵌（对方禁忌镶嵌许可）。<br />
        /// a3：<br />
        /// bits24–31: 刻木<br />
        /// bits16–23: 锻铁<br />
        /// bits8–15: 铸甲<br />
        /// bits0–7: 雕金。<br />
        /// a4：<br />
        /// bits24–31: 制革<br />
        /// bits16–23: 裁衣<br />
        /// bits8–15: 炼金<br />
        /// bits0–7: 烹调。<br />
        /// 旧名：MeldFailMsg。a3、a4 分别携带八个制作职业等级；存在任一职业达到装备镶嵌等级即可通过等级检查，禁忌镶嵌许可另由 a2 决定。
        /// </summary>
        MateriaMeldRequestUi = 0x0160,

        /// <summary>
        /// 关闭镶嵌委托。<br />
        /// a1–a4 不使用。<br />
        /// 旧名：MeldModeToggle。
        /// </summary>
        CloseMateriaMeldRequest = 0x0161,

        /// <summary>
        /// 职业变更导致魔晶石镶嵌委托取消时向本机显示提示 1218。<br />
        /// a1：委托对方的 EntityId，找不到对应角色时忽略。
        /// </summary>
        CancelMateriaMeldOnJobChange = 0x0162,

        /// <summary>
        /// 无法镶嵌提示。<br />
        /// a1：相关对象 EntityId；找到时按是否自己选择 LogMessage1220 或 1226。<br />
        /// 旧名：AetherRestoreMsg。
        /// </summary>
        MateriaMeldUnavailable = 0x0163,

        /// <summary>关闭魔晶石镶嵌委托窗口，重置选择并将剩余次数减一，最低为 0。不读取参数。</summary>
        FinishMateriaMeldRequest = 0x0164,

        /// <summary>关闭精制魔晶石的结果窗口并刷新装备列表。不读取参数。</summary>
        FinishMateriaExtraction = 0x0165,

        /// <summary>镶嵌窗口处于活动状态且委托尚未结束时，清除当前记录并标记已收到应答。不读取参数。</summary>
        MateriaMeldRequestResponse = 0x0166,

        /// <summary>
        /// 染色结束的 UI 刷新。<br />
        /// a1：<br />
        /// 0: 跳过<br />
        /// 1: 刷新 UIModule 的物品上下文相关模块。
        /// </summary>
        DyeMsg = 0x0168,

        /// <summary>
        /// 同步限额神典石本周累计获得量。<br />
        /// a1：本周累计获得数量，直接覆盖原值。
        /// </summary>
        SetWeeklyTomestoneCount = 0x0169,

        /// <summary>
        /// 单件装备队徽装饰/取下提示。<br />
        /// a1：<br />
        /// 0: 取下，选择 1898<br />
        /// 1: 为装饰队徽，选择 LogMessage1896。<br />
        /// a2：装备 Item 引用，作为消息数值参数。
        /// </summary>
        ToggleCrestMsg = 0x016A,

        /// <summary>
        /// 批量装备队徽装饰/取下提示。<br />
        /// a1：装备件数，作为消息数值参数。<br />
        /// a2：<br />
        /// 0: 取下，选择 1899<br />
        /// 1: 装饰队徽，选择 1897。
        /// </summary>
        ToggleBulkCrestMsg = 0x016B,

        /// <summary>
        /// 武具投影成功提示。<br />
        /// a1：原型装备 Item 引用。<br />
        /// a2：目标装备 Item 引用。<br />
        /// a3：<br />
        /// 0: 不刷新物品关联界面<br />
        /// 1: 刷新物品关联界面。<br />
        /// 旧名：MateriaRemoveMsg。
        /// </summary>
        GlamourCastMessage = 0x016C,

        /// <summary>
        /// 解除武具投影提示。<br />
        /// a1：解除投影的装备 Item 引用。<br />
        /// a2：<br />
        /// 0: 不刷新物品关联界面<br />
        /// 1: 刷新物品关联界面。<br />
        /// 旧名：GlamourCastMsg。
        /// </summary>
        GlamourRemoveMessage = 0x016D,

        /// <summary>
        /// Sapphire 在解除装备投影时发送 ActorControlSelf，当前用途待确认。已确认的解除投影提示使用 0x016D。国服 7.59 主表转入默认分派。<br />
        /// a1：解除投影的装备的 Item 行号。<br />
        /// a2：是否使装备套装失效（invalidateGearSet）。
        /// </summary>
        GlamourRemoveMsg = 0x016E,

        /// <summary>
        /// 按道具编号分别标记两条临时库存记录中匹配的项。<br />
        /// a1：32 位 ItemId。
        /// </summary>
        MarkTemporaryInventoryItem = 0x0172,

        /// <summary>重置两条临时库存记录并清除操作标志。不读取参数。</summary>
        ResetTemporaryInventory = 0x0173,

        /// <summary>
        /// 向服务器发送读取部队储物柜的命令 404。不检查已请求标记，也不启动请求计时。<br />
        /// a1：容器类型（InventoryType），原样填入命令的首个参数，其余参数填 0。
        /// </summary>
        RequestFreeCompanyChestContents = 0x0174,

        /// <summary>
        /// 向服务器发送部队储物柜操作前的容器同步命令 405。不创建库存操作快照或设置等待状态。<br />
        /// a1：容器类型（InventoryType），原样填入命令的首个参数，其余参数填 0。
        /// </summary>
        SyncFreeCompanyChestContainers = 0x0175,

        /// <summary>
        /// 向服务器发送部队储物柜操作冲突或权限检查失败时使用的命令 406。不清除本机等待状态。<br />
        /// a1：容器类型（InventoryType），原样填入命令的首个参数，其余参数填 0。
        /// </summary>
        AbortFreeCompanyChestOperation = 0x0176,

        /// <summary>关闭部队储物柜窗口，清除库存操作等待状态并重置两条临时库存记录。不读取参数。</summary>
        CloseFreeCompanyChest = 0x0177,

        /// <summary>清除库存操作等待状态并重置两条临时库存记录，保留部队储物柜窗口。不读取参数。</summary>
        ClearInventoryWait = 0x0178,

        /// <summary>
        /// 古武嵌写/属性提升两条结果消息。<br />
        /// a1：LogMessage4260 的嵌写材料/物品引用。<br />
        /// a2：LogMessage4260 的目标装备引用。<br />
        /// a3：LogMessage4261 的属性引用。<br />
        /// a4：LogMessage4261 的新属性数值。
        /// </summary>
        RelicInfuseMsg = 0x0179,

        /// <summary>
        /// 同步特殊货币的持有量及上限。<br />
        /// a1：低 8 位按有符号整数解释为 specialId。<br />
        /// a2：Item 行号。<br />
        /// a3：允许的最大持有量。<br />
        /// a4：当前持有量。<br />
        /// a5：是否免除数量上限。
        /// </summary>
        PlayerCurrency = 0x017A,

        /// <summary>
        /// 向等待应答的刺鱼图鉴返回鱼影大小。<br />
        /// a1：低 16 位为鱼影尺寸，1 小型、2 中型、3 大型，其他值表示未知。
        /// </summary>
        SpearfishGuideResponse = 0x017B,

        /// <summary>
        /// 保存采集点原有配置，替换基础数据、等级、次数和加成后刷新显示。原基础行号只保留低 16 位。<br />
        /// a1：低 16 位为采集事件短编号。<br />
        /// a2：32 位 GatheringPointBase 行号。<br />
        /// a3：低 8 位为采集等级。<br />
        /// a4：低 8 位同时设为总次数和剩余次数。<br />
        /// a5：低 16 位为第一项 GatheringPointBonus 行号。<br />
        /// a6：低 16 位为第二项 GatheringPointBonus 行号。
        /// </summary>
        ReplaceGatheringPointConfig = 0x017C,

        /// <summary>
        /// 重置采集点交互。<br />
        /// a1：低 16 位为采集事件短编号。<br />
        /// 旧名：AetherReductionDlg。
        /// </summary>
        ResetGatheringPointInteraction = 0x017D,

        /// <summary>
        /// 恢复 0x017C 保存的基础数据、等级、次数与加成，并刷新显示。每个参数先取低 16 位，再取高 16 位。<br />
        /// a1：第 1、2 个采集事件短编号。<br />
        /// a2：第 3、4 个采集事件短编号。<br />
        /// a3：第 5、6 个采集事件短编号。<br />
        /// a4：第 7、8 个采集事件短编号。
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
        /// 替换采集点配置、采集次数和加成。<br />
        /// a1：低 16 位为采集事件短编号。<br />
        /// a2：GatheringPointBase 行号。<br />
        /// a3：低 8 位为采集等级，高 16 位表示是否已取得该采集点要求的服务器许可。<br />
        /// a4：低 8 位为剩余次数。<br />
        /// a5：低 8 位为总次数。<br />
        /// a6：高、低 16 位依次为第一、第二项 GatheringPointBonus 行号。
        /// </summary>
        ReplaceGatheringPointDetails = 0x0180,

        /// <summary>
        /// 多人坐骑乘客。<br />
        /// a1：槽号 0..6，超范围忽略。<br />
        /// a2：乘客 EntityId。
        /// </summary>
        SetMountPassenger = 0x0190,

        /// <summary>
        /// 清除转移中的乘客记录。<br />
        /// a1：槽号 0..6。<br />
        /// a2：预期乘客 EntityId。
        /// </summary>
        ClearMountPassengerSnapshot = 0x0191,

        /// <summary>
        /// 播放角色动作时间轴，与 PlayCharacterTimeline（0x019C）共用客户端处理流程。<br />
        /// a1：低 16 位为 ActionTimeline 行号。
        /// </summary>
        PlayActionTimeline = 0x0197,

        /// <summary>
        /// 仅在等待区域边界预请求应答时处理，与 0x00D0 共用处理逻辑。<br />
        /// a1：0 允许继续跨区，1 按当前状态恢复或清除临时位置控制，其他值中止并清除切区状态。<br />
        /// a2：获准时保存的 32 位附加值，与 ExitRange 实例编号及触发坐标一同原样回传。
        /// </summary>
        ExitRangeResponse0198 = 0x0198,

        /// <summary>
        /// 设置事件物件或住宅事件物件的共享组时间轴状态。<br />
        /// a1：共享组时间轴状态值。<br />
        /// a2：可与 Director 编号相同或为 0，此分支不读取。<br />
        /// a3：是否改用 a4 定位对象。默认按包头 EntityId 查找。<br />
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

        /// <summary>
        /// 停止角色及附属对象动作。<br />
        /// a1–a4 不使用。
        /// </summary>
        StopActorTimeline = 0x019B,

        /// <summary>
        /// 播放角色动作时间轴，与 PlayActionTimeline（0x0197）共用客户端处理流程。<br />
        /// a1：低 16 位为 ActionTimeline 行号。
        /// </summary>
        PlayCharacterTimeline = 0x019C,

        /// <summary>
        /// 播放包头 EntityId 指定的 EventObject 动画。<br />
        /// a1：低 16 位为动画编号。<br />
        /// a2：低 16 位为动画状态。
        /// </summary>
        EObjAnimation = 0x019D,

        /// <summary>
        /// 角色显示与渐显。<br />
        /// a1：<br />
        /// 0: 隐藏<br />
        /// 1: 显示。<br />
        /// a2：显示时的渐变时长，单位 0.1 秒。
        /// </summary>
        SetRenderVisibility = 0x019E,

        /// <summary>
        /// 角色特殊隐藏。<br />
        /// a1–a4 不使用。
        /// </summary>
        SuppressActorRendering = 0x019F,

        /// <summary>
        /// 事件对象通用参数。<br />
        /// a1：事件对象附加参数；用途随对象种类变化。<br />
        /// 旧名：EObjSetSharedGroupState。
        /// </summary>
        SetEventObjectArgument = 0x01A0,

        /// <summary>
        /// 设置角色 OwnerId 并调整伙伴对象子类型。<br />
        /// a1：<br />
        /// OwnerId<br />
        /// 0xE0000000 表示无效对象。
        /// </summary>
        SetCompanionOwnerId = 0x01A1,

        /// <summary>
        /// 按 a3 指定的对象播放事件物件动画，与 0x019D 共用播放流程。<br />
        /// a1：低 16 位为动画编号。<br />
        /// a2：低 16 位为动画状态。<br />
        /// a3：替代包头 EntityId 的 EventObject 编号。
        /// </summary>
        EObjAnimationByOtherId = 0x01A2,

        /// <summary>
        /// 指定事件对象时间轴。<br />
        /// a1：SharedGroup 本地时间轴选择索引 0..15，经 TimelineIndices 映射；不是 ActionTimeline 资源 ID。<br />
        /// a2：动作快进时间，单位毫秒。<br />
        /// a3：<br />
        /// 0: 不抑制<br />
        /// 1: 满足事件条件时抑制动作。<br />
        /// a4：事件对象 EntityId，替代包头实体。
        /// </summary>
        PlayOtherEventObjectTimeline = 0x01A3,

        /// <summary>
        /// 停止事件对象时间轴。<br />
        /// a1：StopTimeline 的 index。
        /// </summary>
        StopEventObjectTimeline = 0x01A4,

        /// <summary>
        /// 停止指定事件对象时间轴。<br />
        /// a1：StopTimeline 的 index。<br />
        /// a3：事件对象 EntityId，替代包头实体。
        /// </summary>
        StopOtherEventObjectTimeline = 0x01A5,

        /// <summary>
        /// 设置角色称号。<br />
        /// a1：Title 行号，范围检查后保存低 16 位。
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
        /// targetId：被标记对象的独立 64 位 GameObjectId，0xE0000000 表示清除该槽的标记。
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
        /// a1：低 8 位为 OnlineStatus 行号，例如 0x0F 为观看过场动画，0x2B 为执行任务中。<br />
        /// 小队成员的过场标志由 0x0207 单独更新。
        /// </summary>
        SetStatusIcon = 0x01F8,

        /// <summary>
        /// 更新极限技量表与提示音。<br />
        /// a1：低 8 位为量表段数。<br />
        /// a2：低 16 位为当前累计量。<br />
        /// a3：低 16 位为每段所需的量。<br />
        /// a4：低 8 位控制量表增长时的提示音，0 无附加提示，1 播放 68，其他值播放 69。立即同步时清除。<br />
        /// a5：低 8 位表示是否为 PvP。
        /// </summary>
        LimitBreakGauge = 0x01F9,

        /// <summary>显示队长在其他区域、无法设置目标标记的提示 1292。不读取参数。</summary>
        TargetSignLeaderElsewhere = 0x01FA,

        /// <summary>
        /// 设置返回点水晶。<br />
        /// a1：低 8 位为返回点的 Aetheryte 行号。
        /// </summary>
        SetHomepoint = 0x01FB,

        /// <summary>
        /// 设置偏好传送水晶槽。<br />
        /// a1：偏好槽索引 0–3。<br />
        /// a2：低 8 位为 Aetheryte 行号。
        /// </summary>
        SetFavorite = 0x01FC,

        /// <summary>
        /// 设置水晶解锁位图。<br />
        /// a1：Aetheryte 行号/位索引。<br />
        /// a2：<br />
        /// 0: 清位<br />
        /// 1: 设置位。
        /// </summary>
        LearnTeleport = 0x01FD,

        /// <summary>
        /// 更新陆行鸟运输站的解锁标记并通知事件系统。<br />
        /// a1：解锁位索引 0–95。<br />
        /// a2：是否已解锁。
        /// </summary>
        SetChocoboTaxiUnlock = 0x01FE,

        /// <summary>
        /// 开始地图事件更新。<br />
        /// a1：<br />
        /// bit0: 任务<br />
        /// bit1: 理符<br />
        /// bit2: 行会令<br />
        /// bit3: 九宫幻卡<br />
        /// bit4: 自定义对话<br />
        /// bit5: 事件上下文。<br />
        /// 地图标记组的刷新掩码。
        /// </summary>
        BeginMapUpdate = 0x01FF,

        /// <summary>
        /// 提交地图事件更新。<br />
        /// a1–a4 不使用。<br />
        /// 旧名：OpenRecommendationGuide。
        /// </summary>
        CommitMapEventUpdate = 0x0200,

        /// <summary>
        /// 同步收藏柜存取结果。旧名：ArmoryErrorMsg。<br />
        /// a1：结果码。0–6 均先尝试更新收藏位图，再处理窗口，其他值忽略。<br />
        /// 0: 成功<br />
        /// 1: 耐久度不足 100%<br />
        /// 2: 已收藏<br />
        /// 3: 正在装备<br />
        /// 4: 已持有相同的珍稀物品<br />
        /// 5: 背包已满<br />
        /// 6: 重置窗口状态，无专属提示，具体原因待确认。<br />
        /// a2：Cabinet 行号。大于 0x13B7 或超出当前位图范围时跳过位图更新，仍处理窗口。<br />
        /// a3：该物品是否已收藏，存入时置位，取出时清除。<br />
        /// 取出窗口打开时，结果 1–3、6 只更新界面状态。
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
        /// 设置过场动画观看记录位图。<br />
        /// a1：Cutscene 索引。<br />
        /// a2：<br />
        /// 0: 清位<br />
        /// 1: 设置位。
        /// </summary>
        SetCutsceneFlag = 0x0204,

        /// <summary>
        /// 以角色为对象显示参数化 LogMessage。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：第 1 个模板参数。<br />
        /// a3：第 2 个模板参数。<br />
        /// a4：第 3 个模板参数。<br />
        /// a5/a6 为第 4/第 5 个模板参数；要求包头对应角色存在。
        /// </summary>
        LogMsg = 0x0205,

        /// <summary>
        /// 显示附近角色成就获得消息。<br />
        /// a1：Achievement 行号。
        /// </summary>
        AchievementMsg = 0x0206,

        /// <summary>
        /// 更新实况或回放小队成员的过场动画标志。ActorControl 和 ActorControlSelf 使用相同的参数。<br />
        /// a1：被更新成员的 EntityId，按此参数查找小队成员。<br />
        /// a2：将 bit1 写入 PartyMember.Flags 的 InCutscene 位，保留其他标志。
        /// </summary>
        SetCutsceneFlags = 0x0207,

        /// <summary>
        /// 同步友好部族声望。<br />
        /// a1：低 8 位为部族编号 1–20。<br />
        /// a2：bits0–6 为声望等级，bit7 表示当天已升级。<br />
        /// a3：低 16 位为声望值。
        /// </summary>
        SetTribalReputation = 0x0208,

        /// <summary>
        /// 更新本机装等及界面通知。<br />
        /// a1：低 16 位为装备品级。
        /// </summary>
        SetItemLevel = 0x0209,

        /// <summary>
        /// 清空挑战笔记的完成记录、状态和页签并刷新界面。
        /// </summary>
        ClearChallengeLog = 0x020A,

        /// <summary>
        /// 挑战笔记条目完成及提示。<br />
        /// a1：ContentsNote 条目编号，完成标志和提示使用完整编号，奖励界面仅取低 8 位。<br />
        /// a2：第一类奖励数量；仅该奖励存在时使用。<br />
        /// a3：第二类奖励数量；仅该奖励存在时使用。
        /// </summary>
        ChallengeEntryCompleteMsg = 0x020B,

        /// <summary>
        /// 提示挑战笔记开放新内容或追加新项目，并刷新解锁列表。<br />
        /// a1：<br />
        /// 0: =Log3782“追加了新的项目”<br />
        /// 1: =Log3781“开放了新的内容”。
        /// </summary>
        ChallengeEntryUnlockMsg = 0x020C,

        /// <summary>
        /// 更新挑战笔记当前页的进度，按 ContentsNote 的要求限制每项进度上限。<br />
        /// a1：分类编号，仅与当前页签相同时应用。<br />
        /// a2：第一项进度。分类 12 的所有项目均使用此值。<br />
        /// a3：第二项进度。<br />
        /// a4：第三项进度。<br />
        /// a5：第四项进度。<br />
        /// a6：第五项进度。
        /// </summary>
        SetChallengeLogProgress = 0x020D,

        /// <summary>
        /// 设置免费传送目的地。<br />
        /// a1：槽位索引 0–2。<br />
        /// a2：低 8 位为 Aetheryte 行号。
        /// </summary>
        SetFreeTeleportDestination = 0x020E,

        /// <summary>
        /// 以本机角色为来源显示日志，与 0x0210 共用处理流程。旧名：DesynthOrReductionResult。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：目标 EntityId。找不到场景角色时依次尝试小队成员资料和备用名称。<br />
        /// a3–a6：按模板顺序传入的四个数值，例如获得物品或金碟币时，a3 分别为物品编号或金碟币数量。
        /// </summary>
        ShowSourceTargetMessage = 0x020F,

        /// <summary>
        /// 以本机角色为来源显示日志，与 0x020F 共用处理流程。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：目标 EntityId。找不到场景角色时依次尝试小队成员资料和备用名称。<br />
        /// a3–a6：按模板顺序传入的四个数值，例如金碟小游戏的奖励数量在 a3。
        /// </summary>
        ShowLocalSourceTargetMessage = 0x0210,

        /// <summary>
        /// 提示免费试玩持有金币达到上限，丢弃超额金币。<br />
        /// a1–a4 不使用。
        /// </summary>
        GilTrailMsg = 0x0211,

        /// <summary>清空角色的部队标签，移除队徽显示并刷新关联特效。</summary>
        ClearFreeCompanyTag = 0x0212,

        /// <summary>查找小游戏界面代理，存在时调用空函数。</summary>
        MinigameNoOperation = 0x0213,

        /// <summary>
        /// 角色飘字提示。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：传 AddToScreenLogWithLogMessageId 的 value3，其显示业务取决于模板。
        /// </summary>
        ShowActorScreenLog = 0x0214,

        /// <summary>
        /// 五参数通用日志。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：文本数值参数 1。<br />
        /// a3：文本数值参数 2。<br />
        /// a4：文本数值参数 3。<br />
        /// a5/a6 分别为文本数值参数 4/5。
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
        /// 清除焦点目标。<br />
        /// a1：当前 FocusTarget 的 EntityId 匹配值。
        /// </summary>
        ClearFocusTarget = 0x0219,

        /// <summary>
        /// 接收临近完成的成就空结果，清空指定槽的位图并标记已加载。切区完成时也会请求尚未加载的槽。<br />
        /// a1：结果槽，0 用于登录通知，1 用于成就界面的「临近完成」页。
        /// </summary>
        NearAchievementEmptyResponse = 0x021A,

        /// <summary>
        /// 清除一个或全部称号的解锁标记。<br />
        /// a1：低 16 位为称号索引。国服 7.59 中 0–893 清除指定称号，894 清除全部称号。
        /// </summary>
        LockTitle = 0x021B,

        /// <summary>
        /// 仅向本机角色显示教程提示。<br />
        /// a1：HowTo 行号。
        /// </summary>
        ShowHowTo = 0x021C,

        /// <summary>
        /// 显示讨伐笔记解锁提示。<br />
        /// a1：ClassJob 行号，LogMessage1011 的 ClassJob(lnum1)。<br />
        /// a2：显示等级，LogMessage1011 的 lnum2。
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
        /// a1：MonsterNote 资源行号：职业条目为 ClassJobId*10000+条目序号，军队为 GrandCompanyId*1000000+序号。<br />
        /// a2：完成横幅的图标编号来源：职业路径 icon=62100+a2；军队路径 a2 非 0 时 icon=60870+a2，为 0 时不显示图标。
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
        /// a2：完成等级的索引（从 0 开始）。<br />
        /// 提示显示等级为 a2+1。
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
        /// a1：低 8 位为古武器编号 RelicId。<br />
        /// a2：低 8 位为文书编号 RelicNoteId。
        /// </summary>
        SetZodiacBook = 0x0227,

        /// <summary>
        /// 更新黄道十二文书指定怪物的击杀进度。<br />
        /// a1：怪物条目索引 0–9。<br />
        /// a2：低 8 位为当前击杀数。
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
        /// a2：低 8 位为魔晶石槽索引。<br />
        /// a3：低 16 位为 Materia 行号。<br />
        /// a4：魔晶石等级增量，累加后只保留低 8 位。
        /// </summary>
        SetGearsetMateria = 0x022B,

        /// <summary>旧解析器将此编号标为设置装备套装数量上限。Sapphire 的同名类别编号为 0x0320，两个编号的对应关系待确认。国服 7.59 主表转入默认分派。</summary>
        SetMaxGearSets = 0x0230,

        /// <summary>
        /// 更新当前选中雇员的探险任务。<br />
        /// a1：低 16 位为探险任务编号。<br />
        /// a2：32 位任务结束时间 VentureComplete。
        /// </summary>
        SetRetainerVenture = 0x023A,

        /// <summary>
        /// 更新当前选中雇员的职业与等级。<br />
        /// a1：低 8 位为 ClassJob 行号。<br />
        /// a2：低 8 位为等级。
        /// </summary>
        SetRetainerJobLevel = 0x023B,

        /// <summary>
        /// 从原等级的下一级开始逐级显示雇员升级提示和特效，更新场景角色等级。<br />
        /// a1：新等级，包含在提示范围内。<br />
        /// a2：原等级。
        /// </summary>
        RetainerLevelUp = 0x023C,

        /// <summary>
        /// 同步雇员探险教程进度。<br />
        /// a1：低 16 位覆盖已有标志。bits0–3 依次为介绍、重置说明、已设职业、已设主手，bits4–7 为战斗、采矿、园艺、捕鱼说明，bit8、9 为已接受、已完成探险，bits10–12 为探索、投影和染色说明。高 3 位原样保存，未注册教程名称。
        /// </summary>
        SetVentureTutorialFlags = 0x023D,

        /// <summary>
        /// 更新当前选中雇员的对话与转职提示。<br />
        /// a1：低 8 位覆盖 RetainerFlags。bit0 对应探险完成对话，bit1 对应推荐转职，其余位原样保存，用途待确认。
        /// </summary>
        SetRetainerDialogueFlags = 0x023E,

        /// <summary>
        /// 更新当前选中雇员已结束但暂缓结算的探险任务。<br />
        /// a1：低 16 位为 RetainerTask 行号，0 表示没有暂缓结算的任务。
        /// </summary>
        SetRetainerPendingVenture = 0x023F,

        /// <summary>用当前雇员名称显示手机应用探险获得经验的提示，不携带经验数值。</summary>
        RetainerAppExperience = 0x0240,

        /// <summary>
        /// 更新可领取编号并设置持有标记。日常通缉令仅在持有编号改变时清空该组五项击杀进度，精英通缉令每次领取都清空。<br />
        /// a1：低 8 位为通缉令类型索引 0–21。<br />
        /// a2：组内编号，从 1 起算。比较时使用完整值，写入可领取编号和持有编号时取低 8 位。
        /// </summary>
        SetHuntBill = 0x0244,

        /// <summary>
        /// 仅清除指定通缉令的持有标记，保留持有编号和击杀进度，刷新狩猎记录。<br />
        /// a1：低 8 位为通缉令类型索引 0–21。
        /// </summary>
        ClearHuntBill = 0x0245,

        /// <summary>
        /// 按保存的持有编号更新目标击杀进度。编号为 0 时忽略，不检查持有标记。<br />
        /// a1：低 8 位为通缉令类型索引 0–21。<br />
        /// a2：目标索引 0–4，对应 MobHuntOrder 子行。主行号为该组 OrderStart 加持有编号减 1。<br />
        /// a3：当前击杀数，超过 MobHuntOrder 要求数量时忽略。
        /// </summary>
        SetHuntKillCount = 0x0246,

        /// <summary>
        /// 更新可领取编号，不改变持有编号或持有标记。<br />
        /// a1：低 8 位为通缉令类型索引 0–21。<br />
        /// a2：低 8 位为组内可领取编号。仅精英通缉令（MobHuntOrderType.Type 为 2）清空该组五项击杀进度。
        /// </summary>
        SetAvailableHuntBill = 0x0247,

        /// <summary>
        /// 同步周常副本进度。大型任务搜索窗口已打开时关闭窗口并提示重新打开。<br />
        /// a1：低 8 位为进度值，按层数门槛比较。西格玛零式各层的门槛依次为 0、10、20、30。
        /// </summary>
        SetWeeklyLockout = 0x0256,

        /// <summary>
        /// 源与目标的三参数日志。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：source BattleChara EntityId。<br />
        /// a3：target BattleChara EntityId。<br />
        /// a4：文本数值参数 1。<br />
        /// a5/a6 分别为文本数值参数 2/3。
        /// </summary>
        ShowSourceTargetThreeParameterMessage = 0x0257,

        /// <summary>
        /// 更新成就完成标记和进度。<br />
        /// a1：成就编号。<br />
        /// a2：是否标记为已完成，未标记时保留已有完成状态。<br />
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
        /// 5: 调用游戏对象的 PlayTimeline。<br />
        /// a3：子命令 2 使用 VFX 行号，3 使用 ActionTimeline 行号，5 传给 PlayTimeline。<br />
        /// a4：子命令 1、2 的渐隐时长，单位为 0.01 秒。
        /// </summary>
        ActorVisualControl = 0x025F,

        /// <summary>
        /// 同步角色装备显示与收纳设置，刷新设置界面，收包时不回传。<br />
        /// a1：低 16 位覆盖设置位图。<br />
        /// bit0: 隐藏头部装备<br />
        /// bit1: 隐藏武器<br />
        /// bit2: 隐藏传承纹身<br />
        /// bit3: 国服 7.59 的 ConfigModule 自定义设置槽 302，重置时清除此位，具体用途待确认<br />
        /// bit4: 获得装备时自动收纳到兵装库中<br />
        /// bit5: 制作所得的装备收纳到物品栏中<br />
        /// bit6: 开合面罩<br />
        /// bit7: 隐藏维埃拉族耳朵。
        /// </summary>
        SetCharaGearParamUI = 0x0260,

        /// <summary>
        /// 切换场景线框渲染。<br />
        /// a1–a4 不使用。
        /// </summary>
        ToggleWireframeRendering = 0x0261,

        /// <summary>
        /// 两个实体间特效。<br />
        /// a1：VFX 表行号。<br />
        /// a2：source EntityId，0xE0000000 允许空。<br />
        /// a3：target EntityId，0xE0000000 允许空。
        /// </summary>
        PlayVfxBetweenActors = 0x0262,

        /// <summary>
        /// 角色渐隐或隐藏。<br />
        /// a1：淡出时间；0 立即完成，其余以 0.1 秒为单位。
        /// </summary>
        HideActor = 0x0263,

        /// <summary>
        /// 重置角色动作与武器状态。<br />
        /// a1–a4 不使用。
        /// </summary>
        ResetActorPresentation = 0x0264,

        /// <summary>
        /// 动作被拒绝，取消匹配动作并校正冷却。<br />
        /// a1：BattleLog 错误/LogMessage ID。<br />
        /// a2：ActionType。<br />
        /// a3：动作 ID。<br />
        /// a4：冷却已过时长，无符号整数，单位为 0.01 秒。<br />
        /// a5：冷却总时长，无符号整数，单位为 0.01 秒。<br />
        /// a6：动作来源序列号 CastInfo.SourceSequence，非 0 且匹配当前值时取消施法表现。<br />
        /// a4、a5 同时为 0 时采用另一冷却重置路径。
        /// </summary>
        ActionRejected = 0x02BC,

        /// <summary>
        /// 显示不带来源、目标或额外数值参数的战斗日志。<br />
        /// a1：LogMessage 行号。
        /// </summary>
        ShowBattleLog = 0x02BD,

        /// <summary>
        /// 处理位移或传送请求失败、取消。<br />
        /// a1：移动请求模式。4 为传送，5 为接受复活，7 为返回，8 为返回复活点，20 为住宅传送，26 在 WarpType 中名为 Dive，仅凭该值无法判断角色是否正在潜水。6、23 的用途待确认。<br />
        /// a2：是否跳过已有时间轴的处理和常规回滚。未跳过时，模式 7 处理返回时间轴 163，模式 4、6、23 处理传送时间轴 164。跳过时，模式 3 仍尝试恢复本机角色。<br />
        /// 收尾时，模式 4、7、20 可卸载预加载的布局，模式 5、8 清理复活状态，均不受 a2 影响。<br />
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

        /// <summary>
        /// 通知查看装备请求失败，结束等待并更新失败界面。<br />
        /// a1–a4 不使用。
        /// </summary>
        ExamineError = 0x02BF,

        /// <summary>
        /// 中层屏幕过渡。<br />
        /// a1–a4 不使用。
        /// </summary>
        FadeMiddle = 0x02C0,

        /// <summary>
        /// 三参数通用日志。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：文本数值参数 1。<br />
        /// a3：文本数值参数 2。<br />
        /// a4：文本数值参数 3。
        /// </summary>
        ShowThreeParameterMessage = 0x02C1,

        /// <summary>
        /// 物品或技能使用失败。<br />
        /// a1：ActionType；2 选 LogMessage539，其他选 613。<br />
        /// a2：Action ID/该类型对应资源 ID。
        /// </summary>
        ActionUseFailed = 0x02C2,

        /// <summary>提示召唤搭档失败且已消耗基萨尔野菜。</summary>
        BuddySummonFailed = 0x02C3,

        /// <summary>
        /// 指定角色单数值日志。<br />
        /// a1：source BattleChara EntityId。<br />
        /// a2：LogMessage 行号。<br />
        /// a3：文本数值参数 1。
        /// </summary>
        ShowActorNumberMessage = 0x02C4,

        /// <summary>
        /// 根据当前生效的条件与操作权限，按条件优先级选择拒绝提示。<br />
        /// a1：Permission 行号。
        /// </summary>
        ShowPermissionDenied = 0x02C5,

        /// <summary>
        /// 国服 6.10 设置可用的装备套装数量上限。国服 6.57 起上限固定为 100，此类别不再单独处理。<br />
        /// a1：低 8 位为装备套装数量上限。
        /// </summary>
        SetMaxGearSetsSapphire = 0x0320,

        /// <summary>
        /// 完成套装装备响应，按本地逐槽结果提示并更新套装状态。<br />
        /// a1：<br />
        /// 套装索引，普通索引为零基<br />
        /// 100 为恢复原装备<br />
        /// 254 为最强装备特殊结果。
        /// </summary>
        GearSetEquipMsg = 0x0321,

        /// <summary>
        /// 标记套装切换时出错的装备槽。仅槽索引为 0 时处理套装切换结果并显示消息。<br />
        /// a1：从 0 开始的套装索引，100 表示恢复原样，254 表示最强装备。<br />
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

        /// <summary>
        /// 套装肖像预览应答。<br />
        /// a1–a4 不使用。<br />
        /// 旧名：SetBait。
        /// </summary>
        GearsetPortraitResponse = 0x0325,

        /// <summary>清除三个阵营的 PvP 经验和等级，以及 0x0354 子命令 0–2 对应的五项旧统计，刷新对战资料。</summary>
        ResetPvpProfile = 0x0352,

        /// <summary>
        /// 更新指定阵营的 PvP 经验和等级，经验变化时提示差值，升级时显示升级提示。<br />
        /// a1：低 8 位为阵营索引，0 黑涡团、1 双蛇党、2 恒辉队。<br />
        /// a2：原累计经验。<br />
        /// a3：新累计经验。<br />
        /// a4：原对战等级。<br />
        /// a5：新对战等级，比较和提示使用原值，写入时取低 8 位。
        /// </summary>
        SetPvpExperience = 0x0353,

        /// <summary>
        /// 同步 PvP 统计和系列赛资料。<br />
        /// a1：子命令，决定后续参数的含义。<br />
        /// 0: a2 低 16 位为每周清零的旧统计值，可能是每周 PvP 点数。<br />
        /// 1、2: 根据旧版资料推测分别为 PvP 场次和胜场。a2 为累计值，a3 为本周值，均取低 16 位。0–2 的现行统计口径待确认。<br />
        /// 3: 重置本周统计。<br />
        /// 4、5: 纷争前线累计场数取完整 a2，本周场数取 a2 低 16 位。<br />
        /// 6、7: a2 低 8 位为名次索引 0–2。该名次累计次数取完整 a3，本周次数取 a3 低 16 位。<br />
        /// 8: a2–a5 均取 32 位，依次为烈羽争锋累计场数、累计胜场、本周场数、本周胜场。<br />
        /// 9: a2 从高到低四个字节依次为本期达到等级、本期已领奖等级、上期达到等级、上期已领奖等级。<br />
        /// a3 高、低 16 位分别为本期系列经验和本次获得经验。<br />
        /// a4 从高到低的前三个字节依次为系列编号、额外等级起算基准、是否显示经验和升级提示。<br />
        /// 10: a2 低 8 位控制是否跳过上赛季段位奖励未领取的自动提醒，与 0x064A 子类型 8、9 共用此设置。
        /// </summary>
        PvpProfileControl = 0x0354,

        /// <summary>
        /// 更新当前职业的 PvP 可选技能及职业配置。<br />
        /// a1：低 8 位为对应职业组的 PvPSelectAction 子行号，0 可清除选择。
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
        /// 直接更新指定阵营的 PvP 资料并刷新界面，省略经验和升级提示。<br />
        /// a1：低 8 位为阵营索引，0 黑涡团、1 双蛇党、2 恒辉队。<br />
        /// a2：32 位累计经验。<br />
        /// a3：低 8 位为对战等级。
        /// </summary>
        SetFactionPvpProgress = 0x0357,

        /// <summary>
        /// 复活倒计时与战章变化。<br />
        /// a1：角色 EntityId。等于本机 sourceId 时更新本机复活信息，观战时按此编号匹配角色。<br />
        /// a2：剩余复活倒计时，无符号整数，单位为 0.1 秒。<br />
        /// a3：允许复活的剩余时间阈值，无符号整数，单位为 0.1 秒。<br />
        /// a4、a5：分别为群狼盛宴中掉落战章前、后的持有量。<br />
        /// 观战路径仅使用 a1–a3。
        /// </summary>
        SetRespawnState = 0x0358,

        /// <summary>
        /// 更新 PvP 系列赛进度或提示领取奖励失败。<br />
        /// a1：子命令。0、1 更新进度，3、4 处理领取失败，其他值只刷新界面。<br />
        /// a2：更新进度时选择系列赛，0 为本期，非零为上期。<br />
        /// a3：更新时低 8 位为已达等级。领取失败时为错误码，25 表示数量达到上限或背包已满，28 表示已持有同一珍稀物品。<br />
        /// a4：更新时低 8 位为已领奖的最高等级。子命令 3 且错误码为 25 时为提示物品的 ItemId。
        /// </summary>
        SetPvpSeriesRewardProgress = 0x0359,

        /// <summary>
        /// 请求执行内部命令 1003，具体用途待确认。<br />
        /// a1：原样传入命令的第一个参数，其余参数为 0。
        /// </summary>
        InternalCommand1003 = 0x0384,

        /// <summary>
        /// 目标战斗角色存在时，更新全局 ActionManager 的炮台弹药槽。<br />
        /// a1：槽索引 0–3，越界时忽略。<br />
        /// a2：低 8 位覆盖该槽，0 表示无弹药，1–255 均通过该槽的可用性检查，是否表示剩余发数待确认。<br />
        /// 炮台模式下按 Ballista 的技能位置读取 Bullet。模式 1 跳过弹药检查，2 要求任一槽可用，4–7 分别检查槽 0–3。所需弹药不足时提示 652。<br />
        /// Ballista 第 2、3 行共用技能 1437，分别使用模式 1、2。第 6 行的炮击不检查弹药，雷弹、粘着弹分别检查槽 1、2。
        /// </summary>
        SetBallistaAmmunition = 0x0385,

        /// <summary>
        /// 排队更新八项场景节庆活动。<br />
        /// a1：第 1 项 Festival：bits0–15 为编号，bits16–31 为阶段。<br />
        /// a2：第 2 项 Festival：bits0–15 为编号，bits16–31 为阶段。<br />
        /// a3：第 3 项 Festival：bits0–15 为编号，bits16–31 为阶段。<br />
        /// a4：第 4 项 Festival：bits0–15 为编号，bits16–31 为阶段。<br />
        /// a5–a8 携带同布局的第五至第八项；排队等待当前拍照／过场等事件结束后应用。
        /// </summary>
        SetFestival = 0x0386,

        /// <summary>
        /// 更新坐骑解锁位。<br />
        /// a1：坐骑解锁位索引（Mount.Order），范围为 0–359。<br />
        /// a2：是否解锁。新获得的坐骑加入未查看列表，撤销时从收藏中移除。<br />
        /// a3：Mount 行号，用于检查是否已经解锁，并在首次获得时显示 LogMessage 610。
        /// </summary>
        SetMountBitmask = 0x0387,

        /// <summary>
        /// 提示已获得使用幻想药重新编辑外观的权限。<br />
        /// a1：是否针对雇员，否则提示玩家可重新编辑外观。
        /// </summary>
        AppearanceEditUnlocked = 0x0388,

        /// <summary>
        /// 炮台或设施不可用提示。<br />
        /// a1：错误类型 1..6 分别日志 647..652。
        /// </summary>
        BallistaUnavailableMessage = 0x0389,

        /// <summary>
        /// 更新本机角色获得的最优队员推荐累计数。<br />
        /// a1：低 16 位为当前累计数。
        /// </summary>
        SetCommendationCount = 0x038A,

        /// <summary>
        /// 更新周期序号。日常委托跨日检查使用第 1 个周期。<br />
        /// a1：CycleTime 行号 1–5，依次对应北京时间每日 23:00、每周二 16:00、每周五 17:00、每日 04:00、每日 15:00。<br />
        /// a2：低 16 位为周期序号，下次重置的 Unix 秒数为 FirstCycle + (序号 + 1) × Cycle。
        /// </summary>
        SetCycleTimes = 0x038B,

        /// <summary>
        /// 同步玩家状态、指导者资格与新人频道设置。<br />
        /// a1：旗标组索引 0–2。越界时不写入，比较时旧值按 0 处理。<br />
        /// a2：低 8 位覆盖整组，按旧字节与完整 a2 是否相同决定刷新通知。<br />
        /// 全局位编号为 8×a1 加组内 bit 号。<br />
        /// bit0: 为 0 时视为新人<br />
        /// bit1: 使用安全令牌登录<br />
        /// bit2: 个人陆行鸟已寄养<br />
        /// bit3、bit16: 战斗、生产采集指导者身份<br />
        /// bit4、bit5: 曾成为指导者、具备指导者资格<br />
        /// bit6: 非指导者的新人、回归者参加新人频道的许可<br />
        /// bit7、bit9–11: 依次启用指导者、战斗、生产采集、对战指导者标识（OnlineStatus 27–30）<br />
        /// bit8: 自动加入新人频道<br />
        /// bit13: 回归者<br />
        /// bit14: 拒绝新人频道邀请<br />
        /// bit15: 允许使用线下活动专用命令。<br />
        /// 本机资料与界面代理可用时，开启 bit6 或 bit8 可请求加入新人频道，关闭 bit13 会清除在线状态 31「回归者」。<br />
        /// bit12、bit17–23 的含义待确认。
        /// </summary>
        SetPlayerFlags = 0x038C,

        /// <summary>
        /// 显示金碟游乐场奖励窗口。<br />
        /// a1：低 8 位为窗口类型。<br />
        /// a2：金碟币数量。<br />
        /// a3：附加奖励的 ItemId。<br />
        /// a4：附加奖励数量。
        /// </summary>
        ShowGoldSaucerReward = 0x038E,

        /// <summary>
        /// 设置幻卡大赛举办提示。<br />
        /// a1：低 16 位控制卡片兑换员是否可显示大赛举办中的气泡。
        /// </summary>
        SetTournamentAnnouncement = 0x038F,

        /// <summary>
        /// 同步金碟周彩票的时间基准。<br />
        /// a1：周彩票计时基准 WeeklyLotOffsetTime（秒）。下次开奖时间需另行计算。
        /// </summary>
        SetWeeklyLotteryTimeBase = 0x0390,

        /// <summary>
        /// 固定界面提示音 20。<br />
        /// a1–a4 不使用。
        /// </summary>
        PlayUiSound20 = 0x0391,

        /// <summary>
        /// 同步陆行鸟竞赛解锁标志。<br />
        /// a1：取低 8 位。<br />
        /// bit1: 已完成竞赛教学，在「选择竞赛」中显示「分级竞赛」<br />
        /// bit2: 抑制完成教学后的回访对白<br />
        /// bit5: 全部竞赛开放。<br />
        /// 「竞速挑战」由竞赛事件应答另行决定。其余位含义待确认。
        /// </summary>
        SetChocoboRaceUnlockFlags = 0x0392,

        /// <summary>
        /// 下坐骑应答。<br />
        /// a1：低 8 位为请求序号。与当前待应答序号匹配时清除序号和位置请求标志。<br />
        /// a2：请求结果。0 表示成功，1 按骑乘状态提示权限限制，2 提示无法在跳跃或飞行中执行，其他错误码仅执行公共失败清理。
        /// </summary>
        DismountResponse = 0x0393,

        /// <summary>
        /// 登记待处理事件。<br />
        /// a1：完整 EventHandlerId，0 忽略。
        /// </summary>
        RegisterPendingEventHandler = 0x0394,

        /// <summary>客户端收到后直接返回，不转交其他处理器。</summary>
        Ignored0395 = 0x0395,

        /// <summary>
        /// 新手教学对话进度。<br />
        /// a1：低 8 位为进度旗标。<br />
        /// bit0: 首次欢迎对话完成<br />
        /// bit1: 首次训练后的指导对话完成。<br />
        /// 这两位仅记录对话进度，教学图标和奖励槽另行判断。旧名：ToggleOrchestrionUnlock。
        /// </summary>
        SetHallOfNoviceProgress = 0x0396,

        /// <summary>
        /// 解锁管弦乐谱。<br />
        /// a1：OrchestrionRoll 编号。<br />
        /// a2：<br />
        /// 0: 清除解锁<br />
        /// 1: 解锁并显示提示。<br />
        /// a3：提示使用的 ItemId。<br />
        /// 解锁的乐谱编号与提示的物品编号分开传递。<br />
        /// 旧定义把此操作误放在 0x0396，已更正到实际编号。
        /// </summary>
        ToggleOrchestrionUnlock = 0x0397,

        /// <summary>
        /// 同步人造元灵第五阶段的主副手属性分配和成长点。各字节从低到高排列。<br />
        /// a1：每个字节取低 7 位，依次为主手前四项属性。<br />
        /// a2：每个字节取低 7 位，依次为主手第五项和副手前三项属性。bit31 表示是否允许确认当前方案。<br />
        /// a3：前两个字节的低 7 位分别为副手第四、五项属性，bits16–23 为可分配成长点。bit7、bit15 分别表示是否持有乌兰的笔记、元灵透镜。
        /// </summary>
        SetAnimaWeaponStats = 0x0398,

        /// <summary>
        /// 处理人造元灵培育界面应答。<br />
        /// a1：结果码。0、1 刷新，2 显示数量，3 培育成功，4、5 清理事件并关闭窗口，6 重新调整，7 触发结束回调。<br />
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
        /// 节庆活动阶段。<br />
        /// a1：第 1 项活动：bits0–15 为编号，bits16–31 为阶段。<br />
        /// a2：第 2 项活动：bits0–15 为编号，bits16–31 为阶段。<br />
        /// a3：第 3 项活动：bits0–15 为编号，bits16–31 为阶段。<br />
        /// a4：第 4 项活动：bits0–15 为编号，bits16–31 为阶段。<br />
        /// 旧名：EventBattleDialog。a5–a8 为相同布局的第五至第八项活动。
        /// </summary>
        SetFestivalProgress = 0x039C,

        /// <summary>
        /// 分发简单服务器请求的回调响应。<br />
        /// a1：callbackIndex。<br />
        /// a2：commandId。<br />
        /// a3：响应载荷第一项。<br />
        /// a4：响应载荷第二项。<br />
        /// a5: 响应载荷第三项<br />
        /// a6: 响应载荷第四项<br />
        /// 载荷语义由 commandId 及注册的请求决定。
        /// </summary>
        ServerRequestCallbackResponse = 0x039D,

        /// <summary>
        /// 同步人造元灵第七阶段的强化进度。<br />
        /// a1：bits0–13 为当前强化点，bit14 表示是否持有改良型元灵透镜。
        /// </summary>
        SetAnimaWeaponEnhancement = 0x039E,

        /// <summary>
        /// PvP 快捷聊天。<br />
        /// a1：发言者 EntityId。<br />
        /// a2：QuickChat 行号。<br />
        /// a3、a4：快捷发言文本的第一、第二个参数。<br />
        /// 集中攻击（28）使用 a3 指定职业编号、a4 指定攻击目标 EntityId。停止集中攻击（29）清除目标。<br />
        /// 旧名：SetMountSpeed。
        /// </summary>
        PvpQuickChat = 0x039F,

        /// <summary>
        /// 设置坐骑地面基础速度。<br />
        /// a1：无符号整数速度值，转为浮点数后使用。0 保留默认表值。<br />
        /// 仅当坐骑使用非默认 MoveControl 配置时覆盖 GroundSpeed。<br />
        /// 旧定义误放在 0x039F，并将基础速度误记为倍率。
        /// </summary>
        SetMountSpeed = 0x03A0,

        /// <summary>
        /// 技能追加效果飘字。<br />
        /// a1：仅为 1 且角色存在时处理。<br />
        /// a2：是否使用普通数字样式。带感叹号的样式还会显示 LogMessage 3595。<br />
        /// a3、a4：带感叹号时使用的 ActionId 和 StatusId。<br />
        /// a5：有符号 32 位飘字数值，也用作该日志的百分比数值。<br />
        /// 旧名：Dismount。
        /// </summary>
        ShowActionEffectNumber = 0x03A1,

        /// <summary>
        /// 下坐骑与位置校正。<br />
        /// a1：低 16 位为压缩 X。<br />
        /// a2：低 16 位为压缩 Y 高度。<br />
        /// a3：低 16 位为压缩 Z。<br />
        /// a4：低 8 位为下坐骑标志。<br />
        /// bit3: 抑制坐骑离开动作<br />
        /// bit4: 抑制骑手落差探测／校正<br />
        /// bit5: 同时抑制上述两项及下坐骑声音。<br />
        /// 旧名：BeginReplayAck。<br />
        /// 旧定义误放在 0x03A1；此操作下坐骑并校正位置。
        /// </summary>
        Dismount = 0x03A2,

        /// <summary>
        /// 副本回放开始应答。<br />
        /// a1：是否允许开始。仅在等待开始应答时处理，收到应答后清除等待标志。仍在录制回放时不开始播放。<br />
        /// 旧名：EndReplayAck。<br />
        /// 旧定义误放在 0x03A2。
        /// </summary>
        BeginReplayAck = 0x03A3,

        /// <summary>
        /// 副本回放结束应答。<br />
        /// a1：本地结束播放后是否使用缓存的 ZoneInitPacket 重新初始化区域。仅在等待结束应答时处理。<br />
        /// 旧定义误放在 0x03A3。
        /// </summary>
        EndReplayAck = 0x03A4,

        /// <summary>
        /// 更新金碟游乐场参加资格并刷新任务搜索界面。<br />
        /// a1：低 8 位覆盖资格标志。bit0 为陆行鸟竞赛入口开放，bit1 为已登记可参赛陆行鸟，bit2 为麻将段位达到初段或更高，其余位原样保存，当前资格检查不读取，其他用途待确认。
        /// </summary>
        SetContentEntryQualifications = 0x03A5,

        /// <summary>
        /// 同步回放等级。<br />
        /// a1：低 16 位为等级，写入 ContentsReplayManager.Level。
        /// </summary>
        SetReplayLevel = 0x03A6,

        /// <summary>
        /// 同步指导者版本，变化时刷新推荐任务和任务搜索器。<br />
        /// a1：低 8 位为 PlayerState.MentorVersion，指导者身份另查 SetPlayerFlags。
        /// </summary>
        SetMentorVersion = 0x03A7,

        /// <summary>提示资格更新期已结束，因未重新认证而失去指导者资格。</summary>
        MentorQualificationExpired = 0x03A8,

        /// <summary>
        /// 开始或结束合奏，结束时清理合奏状态并提示。<br />
        /// a1：是否开始合奏。
        /// </summary>
        PerformanceEnsembleControl = 0x03A9,

        /// <summary>
        /// 更新时尚配饰的解锁标记并刷新界面，不立即装备。<br />
        /// a1：Ornament 行号。<br />
        /// a2：是否解锁。
        /// </summary>
        UnlockFashionAccessory = 0x03AA,

        /// <summary>
        /// 装备时尚配饰。<br />
        /// a1：低 16 位为 OrnamentContainer.OrnamentId，0 清除。<br />
        /// a2：<br />
        /// 0: 常规装配<br />
        /// 1: 角色复制装配<br />
        /// 2: 请求保留姿态<br />
        /// 3: 初始资料装配<br />
        /// 4: 解除抑制后恢复，并请求保留姿态。<br />
        /// 模式 0、1 参与收刀；模式 2、4 能否保留姿态取决于当前动作和表情类别。
        /// </summary>
        SetFashionAccessory = 0x03AC,

        /// <summary>
        /// 更新成就物品奖励的可领取标记，与成就完成标记分开保存。<br />
        /// a1：资格位图的字节索引。<br />
        /// a2：低 8 位覆盖指定字节。具体检查哪一位以及要求置位还是清零由 Achievement 表决定。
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
        /// 自动撑伞配饰。<br />
        /// a1：低 16 位为 OrnamentContainer.AutoUmbrellaOrnamentId，仅保存编号，不立即装配。
        /// </summary>
        SetUmbrellaAccessory = 0x03AF,

        /// <summary>
        /// 眼镜与面部配饰。<br />
        /// a1：低 16 位为眼镜槽索引，通常为 0。<br />
        /// a2：低 16 位为 Glasses 行号。<br />
        /// a3：仅为 1 且满足本机条件时刷新界面。<br />
        /// a4：1 隐藏两个面部配饰槽，其他值解除本项隐藏，保留槽内编号。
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
        /// 向本机角色显示带有采集力标签的数值飘字，不修改采集力。<br />
        /// a1：有符号 32 位主数值。<br />
        /// a2：正文的 Addon 行号。
        /// </summary>
        ShowCustomScreenLog = 0x03B3,

        /// <summary>仅在目标为本机角色时清空住宅外装编辑容器 2011 和编辑状态。</summary>
        ClearExteriorEditInventory = 0x03E8,

        /// <summary>
        /// 建房申请应答。<br />
        /// a1：低 8 位为 OutdoorHouseUnit，0–59 为普通地块，0x80、0x81 为公寓分区。<br />
        /// a2：请求结果。0 进入成功处理，资料缓存不匹配时可能重新请求地块资料。失败时结束等待。
        /// </summary>
        ShowBuildPresetUI = 0x03E9,

        /// <summary>
        /// 外部装潢申请应答。<br />
        /// a1：低 8 位为 OutdoorHouseUnit，0–59 为普通地块，0x80、0x81 为公寓分区。<br />
        /// a2：请求结果。0 进入成功处理，资料缓存不匹配时可能重新请求地块资料。失败时结束等待。
        /// </summary>
        ShowEstateExternalAppearanceUI = 0x03EA,

        /// <summary>
        /// 房屋内装请求响应/界面。<br />
        /// a1：<br />
        /// 0: 成功<br />
        /// 1: 失败。
        /// </summary>
        ShowEstateInternalAppearanceUI = 0x03EB,

        /// <summary>
        /// 拆除申请通过且匹配当前请求时显示拆除确认框。<br />
        /// a1：低 8 位为室外地块编号，0–59 为普通地块，0x80、0x81 为公寓。<br />
        /// a2：结果码。0 表示申请通过，缓存不匹配时重新请求资料。非零时结束等待。
        /// </summary>
        DemolishHouseResponse = 0x03EC,

        /// <summary>
        /// 清除对应房屋预设请求选择标识。<br />
        /// a1：低 8 位为房屋预设选择标识，与当前值匹配时清除等待状态。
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
        /// a2：请求结果。0 表示成功，清除对应记录和场景对象。失败时保留记录和对象，清除临时高亮及操作状态。
        /// </summary>
        RemoveExteriorHousingItem = 0x03EF,

        /// <summary>仅在目标为本机角色时清空住宅内装编辑容器 2012 和编辑状态。</summary>
        ClearInteriorEditInventory = 0x03F0,

        /// <summary>
        /// 移除家具应答。<br />
        /// a1：低 16 位为场景物件槽索引。<br />
        /// a2：请求结果。0 表示成功，清除对应记录和场景对象。失败时保留记录和对象，清除临时高亮及操作状态。
        /// </summary>
        RemoveInteriorHousingItem = 0x03F1,

        /// <summary>
        /// 更新住宅、工房及相关家具的部队队徽图案，完整图案值为 0xFFFFFFFFFFFFFFFF 时清除。<br />
        /// a1：未使用。<br />
        /// a2：室外时低 8 位为地块编号，0–59 为普通地块，0x80、0x81 为公寓。<br />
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
        /// 将缓存的位置和朝向重新应用到场景中的家具。<br />
        /// a1：低 16 位为已布置物品的 InventoryType，室外使用 25001 或 25200，室内使用 25003–25014。bits16–23 为室外地块编号。<br />
        /// a2：低 8 位为容器内的家具槽号。
        /// </summary>
        RestoreHousingItemTransform = 0x03F5,

        /// <summary>
        /// 更新住宅对外开放状态并刷新地图。<br />
        /// a1：未使用。<br />
        /// a2：低 8 位为地块编号。<br />
        /// a3：低 8 位表示是否对外开放。
        /// </summary>
        SetEstatePublicAccess = 0x03F6,

        /// <summary>
        /// 房屋物件编辑请求响应/打开界面。<br />
        /// a1：<br />
        /// 0: 编辑成功<br />
        /// 1: 编辑失败。
        /// </summary>
        ShowHousingItemUI = 0x03F7,

        /// <summary>
        /// 控制部队住房设置菜单能否重新打开。<br />
        /// a1：是否允许重开。之前处于抑制状态时，恢复允许只解除抑制，不立即重开。
        /// </summary>
        ReopenHousingSettings = 0x03F8,

        /// <summary>
        /// 确认家具移动。<br />
        /// a1：低 16 位为已布置家具的 InventoryType，bits16–23 为室外 HouseUnit，室内忽略此字段。<br />
        /// a2：低 8 位为容器内的家具槽号。<br />
        /// 确认本地家具当前位置及朝向，包内不携带坐标。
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
        /// 按收获数量显示园艺收获提示。<br />
        /// a1：第一组收获物的 ItemId。<br />
        /// a2：第一组数量。<br />
        /// a3：低 16 位为 GardeningSeed 行号，用于查找第一组的收获配图，第二组不使用该配图。<br />
        /// a4：第二组收获物的 ItemId。<br />
        /// a5：第二组数量，仅 a4 和 a5 均非零时显示第二组。
        /// </summary>
        OutdoorGardenHarvestResult = 0x03FD,

        /// <summary>
        /// 播放室外园艺家具指定种植槽的收获时间轴，停止该槽的其他时间轴。<br />
        /// a1：bits0–7 为家具索引，bits8–15 为地块编号，bits24–31 为部件槽。
        /// </summary>
        PlayOutdoorGardenHarvest = 0x03FE,

        /// <summary>
        /// 控制住房设置菜单能否重新打开。<br />
        /// a1：是否允许重开菜单。禁止时设置抑制标志，允许时清除该标志，仅在原本未受抑制时尝试重开。
        /// </summary>
        OpenEstateSettingsUI = 0x03FF,

        /// <summary>
        /// 个人房间入口可选中状态。<br />
        /// a1：<br />
        /// 0: 常规门交互处理<br />
        /// 1: 附加门交互处理。<br />
        /// 旧名：HideAdditionalChambersDoor。具体提示依住宅归属、共享权限及室内类型变化。
        /// </summary>
        SetChambersDoorTargetability = 0x0400,

        /// <summary>在住宅室外提示已将陆行鸟寄养到鸟房，名称来自已有对话参数。</summary>
        ChocoboStabledMessage = 0x0401,

        /// <summary>
        /// 在住宅室外提示已从鸟房领回陆行鸟。<br />
        /// a1：是否额外提示陆行鸟忘记吃过的零食。
        /// </summary>
        ChocoboRetrievedMessage = 0x0402,

        /// <summary>
        /// 在住宅室外显示带三个数值参数的消息。<br />
        /// a1：LogMessage 行号。<br />
        /// a2：第一个模板参数。<br />
        /// a3：第二个模板参数。<br />
        /// a4：第三个模板参数。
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

        /// <summary>取得住宅管理器后调用空函数。</summary>
        HousingNoOperation = 0x0408,

        /// <summary>
        /// 在住宅室外按雇员名称提示安排完成。<br />
        /// a1：低 8 位为雇员列表索引，仅处理 0–9。
        /// </summary>
        RetainerPlacementComplete = 0x0409,

        /// <summary>
        /// 直接设置室内亮度和家具环境光遮蔽，刷新住房界面。<br />
        /// a1：低 8 位为亮度档位 0–5。<br />
        /// a2：是否启用家具的屏幕空间环境光遮蔽。
        /// </summary>
        InitializeInteriorLighting = 0x040A,

        /// <summary>
        /// 同步住宅室内亮度和家具环境光遮蔽设置。<br />
        /// a1：模式。0 应用设置并在发生变化时提示，1 立即应用，其他值仅同步缓存和界面。<br />
        /// a2：低 8 位为亮度档位 0–5，提示显示 5 减去该档位。<br />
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
        /// a1：低 16 位为 VaseFlower 中的模型编号，bits24–31 为部件槽。定制家具仅绘制槽 0。<br />
        /// a2：bits8–15、bits0–7 依次选择 SGB 的两个外观参数。花瓶依次为 4 和花色索引，画框、隔墙、鱼拓框均为两个 0。<br />
        /// bits16–23 写入共用部件状态，预览时传 0。定制家具的外观和时间轴均不使用该字节。<br />
        /// a3：低 16 位为家具对象索引。各字段直接覆盖，不沿用转轮台的保留值。
        /// </summary>
        SetHousingFurniturePart = 0x040F,

        /// <summary>
        /// 更新室内花盆，种子值 0xFFFF 或状态值 0xFF 时保留对应字段。<br />
        /// a1：低 16 位为家具索引。<br />
        /// a2：低 16 位为 GardeningSeed 行号。bits16–19 为生长状态，仅状态 4 读取 bits20–23 的花色。<br />
        /// 花色 0–7 依次为红、蓝、黄、绿、橙、紫、白、黑，8 通常为混色，樱花为粉色。<br />
        /// bits24–31：植株长势。0xFF 保留原值，1 表示状态不佳并开启对应特效，其他值表示茁壮成长。枯死由生长状态区分。收获动作播放期间推迟切换特效。
        /// </summary>
        SetIndoorGardenState = 0x0411,

        /// <summary>
        /// 显示室内花盆收获结果，按种子与花色选择收获配图。<br />
        /// a1：收获物的 ItemId。<br />
        /// a2：收获数量。<br />
        /// a3：低 16 位为 GardeningSeed 行号。<br />
        /// a4：低 8 位为 PlantPotFlowerSeed 中的收获配图索引 0–8。
        /// </summary>
        IndoorGardenHarvestResult = 0x0412,

        /// <summary>
        /// 播放室内花盆部件 0 的收获时间轴。<br />
        /// a1：低 16 位为家具索引。
        /// </summary>
        PlayIndoorGardenHarvest = 0x0413,

        /// <summary>
        /// 通知界面播放列表的修改结果。<br />
        /// a1：是否修改成功。成功时提示并清除播放控制缓存。
        /// </summary>
        OrchestrionPlaylistResponse = 0x0414,

        /// <summary>
        /// 通知住宅管弦乐琴界面刷新播放模式。<br />
        /// a1：是否更新播放模式。<br />
        /// a2：更新时指定模式，0 未启用列表、1 顺序播放、2 随机播放、3 单曲播放。
        /// </summary>
        OrchestrionModeResponse = 0x0415,

        /// <summary>结束室内管弦乐琴播放列表操作，清除声音句柄及当前播放位置等缓存。</summary>
        FinishOrchestrionOperation = 0x0416,

        /// <summary>
        /// 通知水族箱界面重新布置的结果。<br />
        /// a1：仅 1 表示成功并显示提示。
        /// </summary>
        AquariumLayoutResponse = 0x0417,

        /// <summary>
        /// 同步当前室内住宅的 HouseId 和类型，刷新室内对象。<br />
        /// a1：HouseId 高 32 位，低 16 位为 TerritoryTypeId，高 16 位为 WorldId。<br />
        /// a2：HouseId 低 32 位，低 8 位为地块索引或公寓分区（0x80、0x81），bits8–15 原样保留，bits16–21 为住宅区索引，bits22–31 为房间号（0x3FF 表示工房）。<br />
        /// a3：室内类型，0 使用部队住宅权限，2 隐藏部队个人房间入口并禁止选中，其他值含义待确认。
        /// </summary>
        SetIndoorHousingIdentity = 0x0418,

        /// <summary>
        /// 刷新家具/庭具仓库状况，以及搬迁和内部整装空间条件。<br />
        /// a1：<br />
        /// bits0–7: 庭具容量<br />
        /// bits8–15: 庭具仓库数量<br />
        /// bits16–23: 已布置庭具数量<br />
        /// bits24–31: 庭具搬迁空间条件 0/1。<br />
        /// a2：<br />
        /// bits0–15: 已布置家具数量<br />
        /// bits16–23: 家具搬迁空间条件 0/1<br />
        /// bits24–31: 内部整装空间条件 0/1。<br />
        /// a3：<br />
        /// bits0–15: 已布置家具容量<br />
        /// bits16–31: 家具仓库数量。<br />
        /// a4：低 16 位为家具仓库容量。<br />
        /// 空间条件：<br />
        /// 0: 不通过<br />
        /// 1: 通过<br />
        /// 庭具已布置与仓库共用 a1 中的容量值。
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

        /// <summary>结束服装模特交互并清除挂起的事件处理器。与 0x041D 调用同一结束回调，不读取参数。</summary>
        FinishMannequinInteraction = 0x041C,

        /// <summary>结束服装模特交互并清除挂起的事件处理器。不读取参数，与 0x041C 的触发条件区别待确认。</summary>
        FinishMannequinInteractionAlternate = 0x041D,

        /// <summary>
        /// 结束服装模特装备关联请求，成功时记录各部位对应的雇员在售物品槽位。<br />
        /// a1：仅 1 表示成功。<br />
        /// a2：成功时低 16 位为雇员在售物品容器 RetainerMarket 的槽号。<br />
        /// a3：成功时低 8 位为装备部位。0 主手、1 副手、2 头、3 身体、4 手、6 腿、7 脚、8 耳、9 颈、10 腕、11 右戒、12 左戒，其他值回到首个显示槽。
        /// </summary>
        SetMannequinSaleSlot = 0x041E,

        /// <summary>
        /// 向交互事件返回服装模特的外观更新结果，清除挂起的请求。更新可涉及姿势、职业、种族或性别。<br />
        /// a1：仅 1 表示成功。失败且已保存原姿势时，恢复原姿势对应的 HousingMerchantPose 时间轴。
        /// </summary>
        MannequinAppearanceResult = 0x041F,

        /// <summary>
        /// 为指定的服装模特或住宅商人应用姿势时间轴。<br />
        /// a1：低 8 位为 HousingMerchantPose 行号，非适用住宅类型使用默认时间轴 783。<br />
        /// targetId：低 32 位为角色的 EntityId。
        /// </summary>
        SetHousingActorPose = 0x0420,

        /// <summary>
        /// 显示并加载室内角色的主手武器，切换姿势时间轴。<br />
        /// a1：未使用。<br />
        /// a2：主手武器的 WeaponModelId，按无符号 32 位扩展至 64 位。<br />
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
        /// a2：低 16 位为 HousingRenovation 行号，0 按 1 处理。<br />
        /// a3：低 8 位为住宅基础规格，0 小型、1 中型、2 大型。<br />
        /// a4：低 8 位为后续改造及购买规格权限的请求目标编号。<br />
        /// a5：低 8 位为规格解锁标志，bit0 小型、bit1 中型、bit2 大型。
        /// </summary>
        SetHousingInteriorStyle = 0x0423,

        /// <summary>
        /// 关闭住宅内部改造界面及其附属窗口。<br />
        /// a1：按布尔值转交，最终处理未使用。
        /// </summary>
        CloseInteriorRenovation = 0x0424,

        /// <summary>
        /// 更新可用的住宅内部装修规格，基础规格始终可用。<br />
        /// a1：是否刷新规格列表，否则关闭主窗口。<br />
        /// a2：刷新时低 8 位为规格解锁标志，bit0 小型、bit1 中型、bit2 大型。
        /// </summary>
        InteriorSizeUnlockResponse = 0x0425,

        /// <summary>
        /// 按登记标识查找并选择工房飞空艇，未找到时清除选择。<br />
        /// a1：低 8 位为飞空艇登记标识。
        /// </summary>
        SelectWorkshopAirship = 0x042E,

        /// <summary>取消当前选择的工房飞空艇。</summary>
        ClearWorkshopAirshipSelection = 0x042F,

        /// <summary>
        /// 刷新飞空艇部件库存。与 0x0431 共用处理。<br />
        /// a1：低 8 位为飞空艇登记标识，只用于查找并转交索引，不改变当前选择。<br />
        /// a2：结果码。仅 0 时重算已选飞空艇数据并返回探索界面。<br />
        /// a3：低 8 位转交部件界面，未使用。<br />
        /// a4：低 16 位转交部件界面，未使用。<br />
        /// a5：低 16 位转交部件界面，未使用。
        /// </summary>
        AirshipPartResponse = 0x0430,

        /// <summary>
        /// 刷新飞空艇部件库存。与 0x0430 共用处理，触发场景的区别待确认。<br />
        /// a1：低 8 位为飞空艇登记标识，只用于查找并转交索引，不改变当前选择。<br />
        /// a2：结果码。仅 0 时重算已选飞空艇数据并返回探索界面。<br />
        /// a3：低 8 位转交部件界面，未使用。<br />
        /// a4：低 16 位转交部件界面，未使用。<br />
        /// a5：低 16 位转交部件界面，未使用。
        /// </summary>
        AirshipPartResponseAlternate = 0x0431,

        /// <summary>
        /// 刷新飞空艇部件库存，已选飞空艇有效时刷新探索结果。<br />
        /// a1：低 8 位为飞空艇登记标识，只用于查找并转交索引，不改变当前选择。<br />
        /// a2：原样转交部件界面，未使用。<br />
        /// a3：低 8 位转交部件界面，未使用。<br />
        /// a4：低 16 位转交部件界面，未使用。<br />
        /// a5：低 16 位转交部件界面，未使用。
        /// </summary>
        RefreshAirshipExploration = 0x0432,

        /// <summary>在部队工房内关闭探索任务招募界面。</summary>
        CloseExplorationRecruitment = 0x0433,

        /// <summary>
        /// 按数组下标选择工房潜水艇。<br />
        /// a1：低 8 位为潜水艇下标。
        /// </summary>
        SelectWorkshopSubmersible = 0x0434,

        /// <summary>取消当前选择的工房潜水艇。</summary>
        ClearWorkshopSubmersibleSelection = 0x0435,

        /// <summary>
        /// 刷新部件库存。更换成功时更新已选潜水艇的部件，重算性能并刷新探索界面。<br />
        /// a1：低 8 位为潜水艇登记标识，只用于查找并转交索引，不改变当前选择。<br />
        /// a2：结果码。仅 0 时应用新部件。<br />
        /// a3：低 8 位为部件槽，0–3 依次为船体、船尾、船首、舰桥。<br />
        /// a4：低 16 位为 SubmarinePart 行号，与部件的 Item 行号不同。<br />
        /// a5：低 16 位转交部件界面，未使用。<br />
        /// a6：低 16 位转交部件界面，未使用。
        /// </summary>
        SetSubmersibleParts = 0x0436,

        /// <summary>
        /// 刷新潜水艇部件界面，不直接写入部件编号。<br />
        /// a1：低 8 位为潜水艇登记标识，只用于查找并转交索引，不改变当前选择。<br />
        /// a2：结果码。仅 0 时刷新已选潜水艇的探索界面。<br />
        /// a3：低 8 位转交部件界面，未使用。
        /// </summary>
        SubmersiblePartResponse = 0x0437,

        /// <summary>
        /// 刷新潜水艇部件界面，不直接写入部件编号。与 0x0437 的触发场景区别待确认。<br />
        /// a1：低 8 位为潜水艇登记标识，只用于查找并转交索引，不改变当前选择。<br />
        /// a2：结果码。仅 0 时刷新已选潜水艇的探索界面。<br />
        /// a3：低 8 位转交部件界面，未使用。<br />
        /// a4：低 16 位转交部件界面，未使用。<br />
        /// a5：低 16 位转交部件界面，未使用。
        /// </summary>
        SubmersiblePartResponseAlternate = 0x0438,

        /// <summary>
        /// 更新竞赛陆行鸟的一项属性百分比并刷新资料界面。<br />
        /// a1：属性索引，0 最高速度、1 加速力、2 体力、3 持久力、4 适应力。<br />
        /// a2：低 8 位为属性百分比。
        /// </summary>
        SetRaceChocoboAttribute = 0x044D,

        /// <summary>
        /// 更新竞赛陆行鸟的遗传、偏好天气及性别。<br />
        /// a1：低 8 位为特征标志。bits0–4 依次表示最高速度、加速力、体力、持久力和适应力是否来自母方。<br />
        /// bit5：有利天气，置位为雨天型，否则为晴天型。<br />
        /// bit6：是否为雌性。bit7 原样保存，用途待确认。
        /// </summary>
        SetRaceChocoboTraits = 0x044E,

        /// <summary>
        /// 更新竞赛陆行鸟技能资料。<br />
        /// a1：技能槽。0 为先天性能力，1 为后天性能力，2 参与同类技能冲突检查，不可学习或遗忘。0xFFFF 只刷新资料，其他值忽略。<br />
        /// a2：低 8 位为 ChocoboRaceAbility 行号，0 表示无技能。
        /// </summary>
        SetRaceChocoboAbilities = 0x044F,

        /// <summary>
        /// 更新竞赛陆行鸟名字。<br />
        /// a1：低 16 位为名字前半部分的 RacingChocoboName 行号。<br />
        /// a2：低 16 位为名字后半部分的 RacingChocoboName 行号。
        /// </summary>
        SetRaceChocoboName = 0x0450,

        /// <summary>
        /// 更新竞赛陆行鸟当前经验，保留升级所需经验。<br />
        /// a1：低 16 位为当前经验。
        /// </summary>
        SetRaceChocoboExperience = 0x0451,

        /// <summary>
        /// 更新竞赛陆行鸟羽色。<br />
        /// a1：低 8 位为 Stain 行号。
        /// </summary>
        SetRaceChocoboColor = 0x0452,

        /// <summary>
        /// 更新竞赛陆行鸟的鸟甲资料。<br />
        /// a1：部位索引，0 头、1 躯干、2 脚。<br />
        /// a2：低 8 位为 BuddyEquip 行号。
        /// </summary>
        SetRaceChocoboBarding = 0x0453,

        /// <summary>
        /// 更新竞赛陆行鸟剩余可训练次数。<br />
        /// a1：低 8 位为可训练次数。
        /// </summary>
        SetRaceChocoboTrainingCount = 0x0454,

        /// <summary>
        /// 切换金碟游乐场匹配及准备确认界面。<br />
        /// a1：按完整值选择阶段。0 隐藏，1 等待，2 参加确认，3 显示准备人数，4 关闭准备窗口，7 设置幻卡模式后进入等待。其他值仅保存低 16 位。<br />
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
        /// 使用当前对手资料显示消息，按当前请求状态关闭界面或清除请求缓存。<br />
        /// a1：LogMessage 行号，0 不显示。
        /// </summary>
        FinishTripleTriadRequest = 0x04B3,

        /// <summary>
        /// 设置幻卡卡片获得位图和未查看标志。<br />
        /// a1：低 16 位为 TripleTriadCardResident 行号。<br />
        /// a2：<br />
        /// 0: 撤销<br />
        /// 1: 获得。
        /// </summary>
        TripleTriadCard = 0x04B4,

        /// <summary>
        /// 幻卡 NPC 胜利记录。<br />
        /// a1：TripleTriadResident 行号；当前入口接受 2293762–2293905。<br />
        /// a2：<br />
        /// 0: 未击败 NPC<br />
        /// 1: 已击败 NPC。<br />
        /// 旧名：TripleTriadUnknown。
        /// </summary>
        SetTripleTriadNpcDefeated = 0x04B5,

        /// <summary>
        /// 更新本机角色的幻卡对局室解锁标志，刷新相关交互和指令资格。住宅室内的额外资格由 0x040D 控制。<br />
        /// a1：低 8 位覆盖资格标志。bit0 表示是否已解锁，也用于判断能否显示「与他人对局」教程。其余位原样保存，用途待确认。
        /// </summary>
        SetTripleTriadRoomFlags = 0x04B6,

        /// <summary>
        /// 更新金碟游乐场状态字段。<br />
        /// a1：低 16 位缓存在 GoldSaucerManager，当前客户端未见该值影响显示或交互，具体用途待确认。<br />
        /// 幻卡大赛举办提示和赛事排期偏移分别由 0x038F 和 0x04B8 控制。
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
        /// a1：低 8 位为 MinionStage 行号，决定后续初始化所用的音乐和设施配置。
        /// </summary>
        SetLovmStage = 0x0514,

        /// <summary>
        /// 切换萌宠之王比赛阶段。<br />
        /// a1：3 选择开局宠物并开始 20 秒倒计时，4 提交召唤队列，5 开始计时，6 显示结果。<br />
        /// a2：阶段 5 的初始召唤等待秒数，同时设置剩余等待时间。阶段 6 为 ScreenImage 行号。<br />
        /// a3：阶段 5 的比赛剩余秒数。阶段 6 为 LogMessage 行号，0 不显示。<br />
        /// 阶段 5 的两个计时参数均为有符号 32 位整数。
        /// </summary>
        SetLovmPhase = 0x0515,

        /// <summary>
        /// 控制萌宠之王的教学演出和场地圆环颜色。<br />
        /// a1：第 1 关为教学步骤，低 8 位保存为当前步骤。<br />
        /// 3–11: 选宠、移动镜头、从 A 门召唤及查看召唤预约。步骤 6 检查镜头操作对象是否移动至少 5 米<br />
        /// 14–17: 指挥单只或全部宠物移动至黄圈<br />
        /// 17–25: 击破敌宠、防守本方中央奥秘核石、使用特殊技。步骤 20 仅按 BaseId 2005110 查找目标<br />
        /// 26–29: 回本方 B 门恢复体力及切换召唤门<br />
        /// 30–37: 攻击敌方中央奥秘核石及破坏防御盾<br />
        /// 40: 清除标记并显示帮助。<br />
        /// 第 9 关的 a1 改为指定已有圆环的颜色，0 为灰色，其他值为蓝色。
        /// </summary>
        SetLovmTutorialStep = 0x0516,

        /// <summary>萌宠之王的空分支。取得玩法控制器后不执行操作，不读取参数。</summary>
        LovmNoOp = 0x0517,

        /// <summary>
        /// 更新萌宠之王设施。<br />
        /// a1：<br />
        /// 0: 停用<br />
        /// 1: 在设施位置播放特效<br />
        /// 2: 激活<br />
        /// 3: 更新剩余强度。<br />
        /// a2：阵营索引 0、1。<br />
        /// a3：0–2 为萌宠之门 A–C，3–5 为奥秘核石 A–C，6 为探索眼，7 为防御盾。<br />
        /// a4：命令 1 为萌宠之王特效编号，编号 100 使用原尺寸，其他编号放大至两倍。命令 3 为设施剩余强度。
        /// </summary>
        SetLovmFacilityState = 0x0518,

        /// <summary>
        /// 播放萌宠之王宠物特殊技的动作与特效，并通知界面。<br />
        /// a1：Companion 行号。<br />
        /// a2：阵营索引，与本方阵营比较后选择提示对象。<br />
        /// a3：使用特殊技的宠物 EntityId。<br />
        /// a4：宠物使用特殊技时的朝向，按无符号整数除以 100 再减 6.28，单位为弧度。
        /// </summary>
        PlayLovmMinionSpecial = 0x0519,

        /// <summary>
        /// 更新萌宠之王宠物的体力和特殊技量表。<br />
        /// a1：阵营索引。<br />
        /// a2：阵营内槽号 0–23。<br />
        /// a3：当前体力。<br />
        /// a4：体力上限。<br />
        /// a5：按有符号 32 位整数解读的当前特殊技点数，达到 Companion.SkillCost 即满足点数条件，本方光效仅在恰好相等时触发。
        /// </summary>
        SetLovmMinionVitals = 0x051A,

        /// <summary>
        /// 设置、预备或触发萌宠之王的陷阱。<br />
        /// a1：0 设置并开始 10 秒计时，1 标记就绪，2 触发并播放特效 635。计时归零不会自行置为就绪。<br />
        /// a2：阵营索引，触发时用于匹配并清除本方陷阱。<br />
        /// a3：X，按无符号值除以 100 再减 2000 米。<br />
        /// a4：Z，解码与 a3 相同。Y 固定为 0，预备时忽略坐标。
        /// </summary>
        SetLovmTrapState = 0x051B,

        /// <summary>
        /// 在场地指定位置播放萌宠之王特殊技或通用特效。<br />
        /// a1：Companion 行号，0 时使用通用特效。<br />
        /// a2：阵营索引，本方命中时清除陷阱显示。<br />
        /// a3：X，按无符号值除以 100 再减 2000 米。<br />
        /// a4：Z，解码与 a3 相同。Y 固定为 0。<br />
        /// a5：仅 a1 为 0 时指定通用特效，0 使用特效 634。
        /// </summary>
        PlayLovmGroundEffect = 0x051C,

        /// <summary>
        /// 播放萌宠之王宠物的攻击动作和特效。<br />
        /// a1：宠物 EntityId。<br />
        /// a2：低 16 位为压缩角度（−π 至 π），用于旋转特效的相对位置，不改变宠物朝向。<br />
        /// a3：恰为 1 时使用另一组特效和位置变换，其余值使用默认组。
        /// </summary>
        PlayLovmMinionAttack = 0x051D,

        /// <summary>
        /// 播放萌宠之王宠物的受击特效。<br />
        /// a1：受击宠物 EntityId。<br />
        /// a2：完整值为 1 时使用萌宠之王的暴击特效 011，其余值使用普通命中特效 010。
        /// </summary>
        PlayLovmMinionHit = 0x051E,

        /// <summary>
        /// 同步萌宠之王准备或比赛阶段的界面倒计时，不影响召唤等待时间。<br />
        /// a1：剩余秒数（无符号 32 位），按分、秒显示。
        /// </summary>
        SetLovmRemainingTime = 0x051F,

        /// <summary>将萌宠之王的召唤队列长度清零，不读取参数。</summary>
        ClearLovmSummonQueue = 0x0520,

        /// <summary>
        /// 确认萌宠之王的召唤请求并更新已用召唤点。<br />
        /// a1：类型，只有 1 更新等待时间并处理队列。<br />
        /// a2：已确认的队列项编号，类型 1 且编号非零时移除队首并通知界面。<br />
        /// a3：类型 1 的召唤等待时间，单位为 0.01 秒，覆盖初始及剩余时间。<br />
        /// a4：低 8 位为当前已用召唤点，所有类型均更新。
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
        /// a3：特效三轴统一缩放倍率，按无符号整数取值。
        /// </summary>
        PlayLovmActionAndVfx = 0x0524,

        /// <summary>
        /// 在目标角色上播放萌宠之王特效，不要求存在玩法控制器。<br />
        /// a1：萌宠之王特效编号。<br />
        /// a2：三轴统一缩放倍率，按无符号整数取值。
        /// </summary>
        PlayLovmVfx = 0x0525,

        /// <summary>
        /// 创建或移除萌宠之王的持续地面预兆。<br />
        /// a1：效果槽索引。<br />
        /// a2：Omen 行号，0 移除该槽的预兆。<br />
        /// a3：X，按无符号值除以 100 再减 2000 米。<br />
        /// a4：Z，解码与 a3 相同。Y 固定为 0。<br />
        /// a5：无符号整数表示的初始尺寸，垂直缩放另受资源标志及上限约束。
        /// </summary>
        SetLovmGroundOmen = 0x0526,

        /// <summary>
        /// 同步萌宠之王的宠物槽，重置该槽的特殊技状态。<br />
        /// a1：阵营索引×100 加槽号（0–23）。<br />
        /// a2：分类值。仅保存是否为 562 或 3965，两者对应放大体型，在第 9 关「铜山爆破」中不计入普通粘液胶的体力汇总。视野和小地图图标另按实体 BaseId 是否为 562 判断。与实体 BaseId 的对应关系待确认。<br />
        /// a3：Companion 行号，0 停用该槽。停用时若阵营为 1 且原槽为普通粘液胶（Companion 47），则增加移除计数。<br />
        /// a4：宠物 EntityId。<br />
        /// a5：同时设置当前体力和体力上限，后续可由 0x051A 分别更新。<br />
        /// a6：本方槽更新时，低 8 位同步本方已用召唤成本。
        /// </summary>
        SetLovmMinionSlot = 0x0527,

        /// <summary>
        /// 解除宠物的隐藏状态，令其从全透明开始在 0.5 秒内渐显，并播放特效 167。<br />
        /// a1：宠物 EntityId。
        /// </summary>
        FadeInLovmMinion = 0x0528,

        /// <summary>
        /// 在部队工房初始化制作台，只显示指定部件并切换到交纳阶段一。<br />
        /// a1：低 8 位为 CompanyCraftSequence.Category。1 转轮台，2–4 小、中、大型房屋，5 飞空艇，6 以太转轮，7 潜水艇。<br />
        /// a2：低 8 位为部件模型编号。<br />
        /// a3：低 8 位为部件槽号 0–7。
        /// </summary>
        InitializeCompanyWorkshopCraft = 0x0578,

        /// <summary>
        /// 更新部队工房制作台的部件与演出。<br />
        /// a1：低 8 位为部件槽，0–7 更新模型。<br />
        /// a2：低 8 位为模型编号。<br />
        /// a3：低 8 位为显示状态，0–3 加 1 后传入，其他值直接传入。<br />
        /// a4：变化时切换演出。<br />
        /// 0–2: 交纳阶段一至三<br />
        /// 4: 发光<br />
        /// 5: 完成<br />
        /// 其他值: 关闭。<br />
        /// a5、a6：低 8 位分别为第二个部件的槽号和模型编号。<br />
        /// 首槽有效、次槽不为 0xFF 且次模型编号不为 0 时，更新第二个部件并将显示状态设为 1。首槽越界不影响 a4 的演出。
        /// </summary>
        SetCompanyWorkshopStage = 0x0579,

        /// <summary>制作台布局加载完成后播放交纳动作 react_delivery（时间轴 5），不读取参数。</summary>
        PlayCompanyWorkshopDelivery = 0x057A,

        /// <summary>关闭部队工房制作台演出，清空部件并重置制作类型，不读取参数。</summary>
        ClearCompanyWorkshopCraft = 0x057B,

        /// <summary>
        /// 仅在阶段改变时切换制作台演出，保留已有部件。<br />
        /// a1：0–2 分别为交纳阶段一至三，4 发光，5 完成，其他值关闭演出。
        /// </summary>
        SetCompanyWorkshopAnimation = 0x057C,

        /// <summary>
        /// 同步冒险者分队的公告进度。进度改变时刷新相关场景对象的事件资格。<br />
        /// a1：低 8 位为 GcArmyProgress 行号。
        /// </summary>
        SetSquadronNoticeProgress = 0x05AA,

        /// <summary>
        /// 同步冒险者分队当前任务和训练的编号及完成时间。<br />
        /// a1：任务完成时间（Unix 秒）。<br />
        /// a2：训练完成时间（Unix 秒）。<br />
        /// a3：低 16 位为 GcArmyExpedition 行号。<br />
        /// a4：低 16 位为 GcArmyTraining 行号。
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
        /// a2：传给 BattleLog 的状态参数。<br />
        /// a3：当前提示和特效处理均不读取。
        /// </summary>
        ShowStatusProc = 0x05DF,

        /// <summary>
        /// 设置角色 PvP 状态。<br />
        /// a1：低 8 位为状态值。狼狱停船场的本机决斗检查根据状态 2、3、4 管理距离警告和对手检查。
        /// </summary>
        SetPvPState = 0x05E0,

        /// <summary>
        /// 结束决斗会话并清理标志。<br />
        /// a1–a4 不使用。
        /// </summary>
        EndDuelSession = 0x05E1,

        /// <summary>
        /// 开始决斗倒数提示。<br />
        /// a1–a4 不使用。
        /// </summary>
        StartDuelCountdown = 0x05E2,

        /// <summary>
        /// 记录决斗对手。<br />
        /// a1：决斗对手 EntityId。
        /// </summary>
        StartDuel = 0x05E3,

        /// <summary>
        /// 决斗结果演出与会话清理。<br />
        /// a1：<br />
        /// 0: 胜利，播放演出 432<br />
        /// 1: 失败，播放演出 433<br />
        /// 其他值: 仅清理。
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
        /// 带来源序号的技能动作。<br />
        /// a1：Action 行号，同时作为动作原始 ID。<br />
        /// a2：目标 64 位标识高 32 位。<br />
        /// a3：目标 64 位标识低 32 位。<br />
        /// a4：低 16 位为动作来源序列号，与 CastInfo.ResponseSourceSequence 的低 16 位匹配。<br />
        /// 与全局效果序列号 GlobalSequence 含义不同。
        /// </summary>
        PlaySequencedAction = 0x05E6,

        /// <summary>
        /// 清除状态附加参数。<br />
        /// a1：Status ID；仅 858 或 865 处理。
        /// </summary>
        ClearStatusParameter = 0x05E7,

        /// <summary>
        /// 设置 DutyAction 组。<br />
        /// a1：低 8 位为组号。与当前组相同则不重复初始化，组 24 有特殊标志。
        /// </summary>
        SetDutyActionSet = 0x05E8,

        /// <summary>
        /// 设置两个职责技能及其充能次数。<br />
        /// a1：第一项职责技能的 ActionId。<br />
        /// a2：低 8 位为第一项充能上限。<br />
        /// a3：第二项职责技能的 ActionId。<br />
        /// a4：低 8 位为第二项充能上限。<br />
        /// a5、a6：低 8 位分别为第一、二项当前充能次数。
        /// </summary>
        SetDutyActionDetails = 0x05E9,

        /// <summary>
        /// 设置五个 DutyAction 条目与各条目的存在标志。<br />
        /// a1：第 1 项 DutyAction 的 ActionId。<br />
        /// a2：第 2 项 DutyAction 的 ActionId。<br />
        /// a3：第 3 项 DutyAction 的 ActionId。<br />
        /// a4：第 4 项 DutyAction 的 ActionId。<br />
        /// a5: 第五项 DutyAction 的 ActionId<br />
        /// 0 表示对应项不可用；组 24 使用 PhantomAction 槽。
        /// </summary>
        SetDutyActionPresent = 0x05EA,

        /// <summary>
        /// DutyAction 总体激活开关。<br />
        /// a1：<br />
        /// 0: 非活动状态<br />
        /// 1: 活动状态。
        /// </summary>
        SetDutyActionActive = 0x05EB,

        /// <summary>
        /// 职责技能可用状态。<br />
        /// a1：<br />
        /// 0: 第一组不可用<br />
        /// 1: 第一组可用。<br />
        /// a2：<br />
        /// 0: 第二组不可用<br />
        /// 1: 第二组可用。<br />
        /// 旧名：SetDutyActionCharges。
        /// </summary>
        SetDutyActionAvailability = 0x05EC,

        /// <summary>
        /// 职责技能当前充能数。<br />
        /// a1：低 8 位为第一组当前充能数。<br />
        /// a2：低 8 位为第二组当前充能数。<br />
        /// 旧定义把此操作误放在 0x05EC，已更正到实际编号。
        /// </summary>
        SetDutyActionCharges = 0x05ED,

        /// <summary>
        /// 诗人乐谱演出提示。<br />
        /// a1–a4 不使用。
        /// </summary>
        BardRepertoireEffect = 0x05EE,

        /// <summary>
        /// 冻结动作源的效果派发。<br />
        /// a1：ActionEffect.Header.GlobalSequence；0 不匹配有效缓存。<br />
        /// a2：低 8 位为 ActionEffect 中从 0 开始的目标索引。<br />
        /// 仅处理本机或回放观察角色的缓存；动作来源角色处于动作冻结状态时，按全局序号和目标索引派发缓存效果，不重新执行技能。
        /// </summary>
        DispatchFrozenActionEffects = 0x05EF,

        /// <summary>
        /// 青魔法技能槽。<br />
        /// a1：技能槽 0..23。<br />
        /// a2：Action 行号，0 可清空。
        /// </summary>
        SetBlueMageActionSlot = 0x05F0,

        /// <summary>
        /// 带技能的死亡动作。<br />
        /// a1：触发死亡表现的 Action 行号；0 走普通死亡动画。<br />
        /// a2：低 16 位为压缩朝向，仅在使用技能死亡表现时解码为 −π 至 π 弧度。<br />
        /// a3：死亡 ActionTimeline；0 自动选择，FFFF 及 4057 有特殊处理。
        /// </summary>
        DeathWithAction = 0x05F1,

        /// <summary>
        /// 插言、伤头等技能打断施法。按 ActionType 1 取消动作，并保留已打断的施法条。<br />
        /// a1：被打断的 ActionId，施法条保留低 16 位。<br />
        /// a2：已打断施法条的保留时间（无符号整数，单位为游戏逻辑秒），不限制后续施法。<br />
        /// a3：打断者的 EntityId。动作允许显示提示时，用作 LogMessage 1472 的来源。
        /// </summary>
        InterruptActionCast = 0x05F2,

        /// <summary>
        /// 角色渐隐后隐藏。<br />
        /// a1–a4 不使用。
        /// </summary>
        FadeOutAndHide = 0x05F3,

        /// <summary>
        /// 设置角色半透明。<br />
        /// a1–a4 不使用。
        /// </summary>
        SetActorTransparency = 0x05F4,

        /// <summary>
        /// 副本助手 NPC。<br />
        /// a1：低 8 位为副本助手槽索引，范围为 0–6。<br />
        /// a2：ENpcId。
        /// </summary>
        SetDutyHelperNpc = 0x05F5,

        /// <summary>
        /// 更新本机 DutyHelperInfo 的独立标志，具体用途待确认。<br />
        /// a1：是否置位。是否存在助手由 0x0114 另行更新。<br />
        /// 国服 7.05 及此前版本的该标志使用 0x05F5，0x05F6 当时用于支援 NPC 极限技。
        /// </summary>
        DutyHelperUnknownFlag = 0x05F6,

        /// <summary>
        /// 播放支援 NPC 极限技动作。国服 7.05 使用 0x05F6，7.10 起使用本编号。<br />
        /// a1–a4 不使用。
        /// </summary>
        PlaySupportNpcLimitBreak = 0x05F7,

        /// <summary>
        /// 舞者结束技量谱特效。<br />
        /// a1–a4 不使用。
        /// </summary>
        DancerFinisherEffect = 0x05F8,

        /// <summary>
        /// 重置角色及子对象的动作时间轴。<br />
        /// a1：按有符号 32 位整数判断。大于 0 时以低 16 位为 ActionTimeline 编号并播放，其他值仅重置。
        /// </summary>
        ResetAndPlayTimeline = 0x05F9,

        /// <summary>
        /// 更新角色的护盾百分比。<br />
        /// a1：低 8 位为 ShieldValue。
        /// </summary>
        SetShieldPercent = 0x05FA,

        /// <summary>
        /// 按 StanceChange 表启动形态变换。<br />
        /// a1：StanceChange 行号，缓存时保留低 8 位。
        /// </summary>
        StanceChange = 0x05FB,

        /// <summary>
        /// 添加或刷新目标 HUD 的补充状态。<br />
        /// a1：低 16 位为 Status 行号，0 表示空槽。<br />
        /// a2：剩余秒数，按 IEEE 754 单精度浮点数的位模式解读。<br />
        /// a3：显示该状态的目标 EntityId，与状态来源无关。<br />
        /// 按状态编号和目标编号匹配。十个槽位已满时只刷新已有条目。
        /// </summary>
        SetTargetHudStatus = 0x05FC,

        /// <summary>
        /// 移除目标 HUD 的补充状态。<br />
        /// a1：低 16 位为 Status 行号。<br />
        /// a2：目标 EntityId。<br />
        /// 仅清除首个同时匹配状态编号和目标编号的缓存槽，保留角色的实际状态。
        /// </summary>
        RemoveTargetHudStatus = 0x05FD,

        /// <summary>
        /// 联盟成员职业与 HP。<br />
        /// a1：低 8 位为 ClassJob 编号。<br />
        /// a2：绝对 CurrentHP。<br />
        /// a3：绝对 MaxHP。
        /// </summary>
        SetAllianceMemberVitals = 0x05FE,

        /// <summary>
        /// 队伍成员 HP。<br />
        /// a1：当前 HP。
        /// </summary>
        SetPartyMemberHp = 0x05FF,

        /// <summary>
        /// 武僧脉轮消耗动画。<br />
        /// a1–a4 不使用。<br />
        /// 旧名：IncrementRecast。
        /// </summary>
        MonkChakraConsumptionEffect = 0x0600,

        /// <summary>
        /// 增加冷却已过时间。<br />
        /// a1：冷却组索引。<br />
        /// a2：无符号整数/100 秒的正向增量（0.01 秒单位）。<br />
        /// 旧定义把此操作误放在 0x0600，已更正到实际编号。
        /// </summary>
        IncrementRecast = 0x0601,

        /// <summary>
        /// 将本机角色移到目标位置，到达后再原地转向。各参数均为单精度浮点数的原始位模式。<br />
        /// a1、a2、a3：目标 X、Y（高度）、Z。<br />
        /// a4：目标朝向（弧度）。<br />
        /// a5：水平移动速度（米/游戏逻辑秒）。a6–a8 不使用。
        /// </summary>
        MoveAndTurnLocalActor = 0x0602,

        /// <summary>
        /// 结束本机移动。与目标的水平距离至少为 1 米时校正位置和朝向。各参数按单精度浮点数的原始位模式解读。<br />
        /// a1、a2、a3：目标 X、Y（高度）、Z。<br />
        /// a4：校正后的朝向（弧度）。
        /// </summary>
        FinishLocalMove = 0x0603,

        /// <summary>
        /// 持续治疗提示/效果处理。<br />
        /// a1：StatusId。<br />
        /// a2：治疗量。<br />
        /// a3：来源 EntityId。<br />
        /// a4：damageType/效果类型，传 ProcessHotDot；治疗模式部分路径不使用。
        /// </summary>
        HoT = 0x0604,

        /// <summary>
        /// 持续伤害提示/效果处理。<br />
        /// a1：StatusId。<br />
        /// a2：伤害量。<br />
        /// a3：来源 EntityId。<br />
        /// a4：damageType，非负时转换为飘字类型。
        /// </summary>
        DoT = 0x0605,

        /// <summary>
        /// 通知区域对象的现有特效切换触发编号。<br />
        /// a1：低 8 位为触发编号，与当前值相同时不操作。
        /// </summary>
        SetAreaObjectVfxTrigger = 0x0606,

        /// <summary>
        /// 斗兽战斗反馈。<br />
        /// a1：按有符号 32 位整数解读，小于 0 取 0，大于 3 取 3。<br />
        /// 0: 精准闪躲<br />
        /// 1: 精准反击<br />
        /// 2: 升腾火焰<br />
        /// 3: 攻防事件。<br />
        /// 反馈种类，不是强弱等级。
        /// </summary>
        ShowBeastmasterBattleFeedback = 0x0607,

        /// <summary>
        /// 设置兽笛选定的魔兽。<br />
        /// a1、a2、a3：低 8 位分别为一号、二号、三号兽笛选定的 XBMPet 行号。0 表示对应兽笛未选定魔兽。
        /// </summary>
        SetBeastWhistles = 0x0609,

        /// <summary>
        /// 以角色自身为来源和目标播放特效，将句柄写入 VfxContainer 槽 13。<br />
        /// a1：VFX 行号。
        /// </summary>
        PlayPersistentActorVfx = 0x060A,

        /// <summary>
        /// 驯兽师捕获演出与图鉴解锁。<br />
        /// a1：捕获目标 EntityId，RepresentationContainer 中按此查 BattleChara。<br />
        /// a2：累计结识魔兽种类数量；作为 LogMessage11400 的数值参数。<br />
        /// a3：宠物图鉴解锁索引。
        /// </summary>
        BeastMasterLearn = 0x060B,

        /// <summary>
        /// 清除指向指定对象的目标、软目标和上一个目标等引用，保留焦点目标。<br />
        /// a1：对象标识的低 32 位，0xE0000000 跳过。
        /// </summary>
        ClearTargetReferences = 0x060C,

        /// <summary>在任务物品容器 2004 的槽 95 登记一本库洛的奇谈书（EventItem 2002023），并按物品类别显示提示。不读取参数。</summary>
        AddWondrousTailsJournal = 0x060E,

        /// <summary>清空任务物品容器中存放库洛的奇谈书的槽 95，不读取参数。</summary>
        RemoveWondrousTailsJournal = 0x060F,

        /// <summary>
        /// 初始化观战管理器。<br />
        /// a1：Spectator 行号。<br />
        /// a2：总时长（秒）。<br />
        /// a3：低 8 位为初始阶段，后续由 0x0648 的 a2 更新。<br />
        /// a4：Cutscene 行号。
        /// </summary>
        InitializeSpectator = 0x0640,

        /// <summary>销毁观战管理器，不读取参数。</summary>
        DestroySpectator = 0x0641,

        /// <summary>
        /// 处理观战事件和阶段变化。<br />
        /// a1：子命令，决定 a2–a5 的含义。<br />
        /// 0x40000001、0x40000004、0x40000006：a2 为剩余逻辑秒数。<br />
        /// 0x40000005：清空入场过场编号，释放结果窗口数据。<br />
        /// 0、1：a2 为 SharedGroup 布局实例编号。0 的 a3 低、高 16 位分别为当前及恢复状态掩码，1 的 a3 为启动动作掩码。<br />
        /// 7、9：分别设置危急时刻和加时状态，只有 a2 恰为 1 时置位。7 的 a3 控制首次提示。<br />
        /// 8：a2、a3 低 8 位分别为已确认再战人数和总人数，a4 表示是否无法再战。<br />
        /// 12：a2 为比赛提示类型，类型 1 的 a3、a4 为双方成员下标，a5 为显示的击倒数。<br />
        /// 类型 2、4、6、9、11 分别提示火山喷发、湍流形成、水晶解除停止、机关狂欢、热浪来袭。<br />
        /// 类型 7、15 的 a3 分别为突破战术点、魔力检测点的阵营。<br />
        /// 类型 8 的 a3 为倒计时种类，1 为水晶解除停止，2–5 依次为火山喷发、湍流、机关狂欢、热浪。水晶独立计时，其余共用场地计时。a4 为剩余毫秒数，0 关闭对应计时。<br />
        /// 类型 13、14 的 a3 分别为进入加时和后续调整时的额外再出击秒数，按新值替换。<br />
        /// 13、14：a2 为成员下标，分别重置成员记录或清除复活倒计时和阈值。<br />
        /// 16：a2 为阵营号，阵营 0 取 a3，其他阵营取 a4 作为 LogMessage 行号，消息参数为 a2、a5。<br />
        /// 20：a2 为水晶归属，0 无归属，1、2 分别归阵营 0、1，3 为双方争夺。<br />
        /// 21：a2 控制独立标志，对应参赛端 0x006D 在 a2 为 21 时的 a3，具体用途待确认。<br />
        /// 22：a2 为有符号水晶位置，绝对值 500 为战术点，1000 为终点。<br />
        /// 23：a2 为阵营号，a3 为该队推进度，单位为 0.1 个百分点。<br />
        /// 24：a2–a4 为 X、Y、Z 的单精度浮点位模式，a5 控制位置特效 1907。<br />
        /// 25：a2、a3 分别为双方水晶圈内人数。<br />
        /// 26、28：a2 为对方阵营索引，a3 分别为战术点突破率（%）或休兵书库魔力检测点状态。后者取低 8 位，0 隐藏、1 待机、2 供给魔力、3 完成。<br />
        /// 27：a2、a3 为加时剩余时间和总时长的单精度浮点位模式。
        /// </summary>
        SpectatorControl = 0x0642,

        /// <summary>
        /// 更新观战倒计时。<br />
        /// a1：剩余逻辑秒数（无符号 32 位整数）。
        /// </summary>
        SetSpectatorTimeRemaining = 0x0643,

        /// <summary>
        /// 更新观战名单中的角色及有效状态。<br />
        /// a1：名单槽索引 0–7。<br />
        /// a2：战斗角色 EntityId。<br />
        /// a3：该槽是否有效，仅状态变化时更新有效成员数。
        /// </summary>
        SetSpectatorActorSlot = 0x0644,

        /// <summary>分派观战通知，当前观战管理器未执行操作，不读取参数。</summary>
        SpectatorNoOperation = 0x0645,

        /// <summary>
        /// 设置副本背景音乐。<br />
        /// a1：低 16 位为 BGM 行号，写入 BGMSystem.Scenes[3].BgmId。
        /// </summary>
        SetContentBgm = 0x0646,

        /// <summary>
        /// 启用观战界面，并更新与 0x0643 共用的倒计时。<br />
        /// a1：剩余逻辑秒数（无符号 32 位整数）。
        /// </summary>
        ShowSpectatorHud = 0x0647,

        /// <summary>
        /// 更新观战阶段。<br />
        /// a1：低 8 位为来包提供的比较阶段。<br />
        /// a2：低 8 位为新阶段，20 使用准备音乐，21 即将开战，22 比赛中（含加时），23 赛后。25 清零任务内的无操作计时，进入条件待确认。<br />
        /// 初始阶段取自 0x0640 的 a3 低 8 位。比较阶段不为 21、新阶段为 21 且当前入场过场编号为 0 时，显示战斗即将开始的提示。
        /// </summary>
        SetSpectatorPhase = 0x0648,

        /// <summary>
        /// 同步观战赛事信息和成员记录容量。<br />
        /// a1：高 16 位为 InstanceContent 行号，bits8–15 为显示样式，2 显示水晶冲突的押运时长及加时提示，其他值显示持有战章数。<br />
        /// a2：bit0、bit1 分别覆盖危急时刻和加时标志，不直接播放提示。<br />
        /// a3：高 8 位为成员记录数，低 8 位不读取，bits8–23 单独保存，用途待确认。<br />
        /// a4：清除最低位后减去 a5 作为第二个界限值。<br />
        /// a5：第一个界限值。两个界限值的算法与旧竞技场战章算法一致，观战用途待确认。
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
        /// a2、a3：高三个字节依次为段位、阶位、胜利之星，分别记录当前和最高成绩。a3 低字节按组保存并清空另一组，用途待确认。<br />
        /// a4：低、高 16 位分别为当前和最高评级分，水晶冲突从水晶段位起显示为水晶点。<br />
        /// a5：低 8 位为赛季号，0 表示季前赛。子类型 8、9 的 bits8–15 控制是否跳过上赛季未领奖提醒。<br />
        /// a5、a6：子类型 8、9 取两者的高 16 位，分别为晋升欧米茄和究极的水晶点门槛。子类型 2–4 的 a5 高 16 位用途待确认。
        /// </summary>
        SetPvpRankResult = 0x064A,

        /// <summary>
        /// 更新水晶冲突实战或观战队员列表中职业图标下方的个人极限槽。<br />
        /// a1：赛事成员表下标，越界时忽略，与排序后的显示行号无关。<br />
        /// a2：低 16 位为整数百分比，达到 100 时显示满槽。
        /// </summary>
        SetSpectatorMemberGauge = 0x064B,

        /// <summary>
        /// 更新老主顾每周需求物品的随机种子。<br />
        /// a1：低 8 位用于选择三类需求物品。
        /// </summary>
        SetCustomDeliverySeed = 0x0672,

        /// <summary>
        /// 同步一位老主顾的满意度及交付次数。<br />
        /// a1：从 0 开始的老主顾索引，对应 SatisfactionNpc 行号减 1，越界时忽略。<br />
        /// a2：低 16 位为当前爱心档位内的满意度进度。<br />
        /// a3：完整值为 0 时设置为第 1 档，否则取低 8 位作为爱心档位。<br />
        /// a4：低 8 位为已用交付次数。
        /// </summary>
        SetCustomDeliveryProgress = 0x0673,

        /// <summary>
        /// 恢复 NPC 默认外观。<br />
        /// a1：ENpcBase／ENpcResident 共享的 NPC 基础编号。<br />
        /// 与场景中的 EntityId 不同。
        /// </summary>
        ResetNpcAppearanceOverride = 0x06A4,

        /// <summary>
        /// 刷新 NPC 外观覆盖。<br />
        /// a1–a4 不使用。
        /// </summary>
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
        /// a1：宝箱 EntityId，须与当前缓存的宝箱一致。
        /// </summary>
        CloseTrapChestAndTimer = 0x06D7,

        /// <summary>
        /// 关闭强欲陷阱界面，保留宝箱计时显示标志。<br />
        /// a1：宝箱 EntityId，须与当前缓存的宝箱一致。
        /// </summary>
        CloseTrapChest = 0x06D8,

        /// <summary>
        /// 投影台已请求并加载后，更新指定物品槽。<br />
        /// a1：槽索引 0–799。<br />
        /// a2：物品编号。<br />
        /// a3：低 8 位为第一染色编号。<br />
        /// a4：低 8 位为第二染色编号。套装条目用两个染色字节共同记录部件位图。<br />
        /// a5：是否强制解除装备或套装存入请求的等待状态。更新前该槽为空时也会解除。
        /// </summary>
        SetGlamourDresserSlot = 0x0708,

        /// <summary>
        /// 结束当前投影台操作。<br />
        /// a1：是否播放特效 580。<br />
        /// a2：是否改用缓存的另一实体作为特效目标，默认使用包头角色。
        /// </summary>
        GlamourDresserOperationResult = 0x0709,

        /// <summary>清空投影模板编辑数据并关闭编辑界面，不读取参数。</summary>
        ClearGlamourPlateEdit = 0x070A,

        /// <summary>
        /// 同步优雷卡剧情进度、元素等级及剧情旗标。三项分别比较，仅在变化时刷新。<br />
        /// a1：低 8 位为 EurekaStoryProgress 行号，剧情先后按资源定义的顺序判断。<br />
        /// a2：剧情资格检查使用的元素等级。<br />
        /// a3：剧情及场景资格旗标，已知位及待确认位见 0x073C。
        /// </summary>
        EurekaStep = 0x073A,

        /// <summary>
        /// 同步优雷卡剧情资格判断所用的元素等级，与 0x073A 的 a2 写入同一字段。<br />
        /// a1：完整的无符号 32 位元素等级。
        /// </summary>
        SetEurekaElementalLevel = 0x073B,

        /// <summary>
        /// 同步优雷卡剧情及场景资格。<br />
        /// a1：覆盖与 0x073A 的 a3 相同的 32 位旗标。<br />
        /// bits0–2、8–11、12–15、21–23: 分别对应常风、恒冰、涌火、丰水的岛内以太之光共鸣点（EurekaAethernet 行 1–14）<br />
        /// bits3–6: 依次隐藏常风补给负责人、货物调度员、常风盖罗尔特、恒冰盖罗尔特的姓名牌提示图标<br />
        /// bit16: 涌火幻想嵌写器的事件显示条件<br />
        /// bit20: 影响丰水剧情进度 86–89 的场景切换，置位时排除进度 86、89 对应的艾吉卡交互。<br />
        /// 其余位的含义待确认。
        /// </summary>
        SetEurekaStoryFlags = 0x073C,

        /// <summary>收到时尚品鉴操作的应答后，清除指令 2450、2451、2452 共用的请求等待标志。不读取参数。</summary>
        FashionCheckResponse = 0x076C,

        /// <summary>
        /// 多玛方城战的界面与回合控制。<br />
        /// a1：子命令。<br />
        /// 1: a2 为立直席位 0–3<br />
        /// 2: a2 为 0 时下一席正常抓牌，非零时原席杠后补抓岭上牌<br />
        /// 3: a2 为 0、4 时限时 15 秒，1、5 时限时 10 秒，其他值无回合计时。超时按当前阶段自动舍牌或结束回应选择<br />
        /// 4: a2 为 0 时提示剩余分钟数，1 提示下一局为最终局，2 提示本局为最终局。<br />
        /// a3：命令 4 的服务器截止时间（绝对秒数），仅在 a2 为 0 时按与当前时间的无符号差值整除 60 计算，结果为 0 时提示不到 1 分钟。
        /// </summary>
        DomanMahjongControl = 0x07D0,

        /// <summary>
        /// 同步多玛方城战的个人战绩。<br />
        /// a1：低 16 位为总场数。<br />
        /// a2：低 16 位为当前积分。<br />
        /// a3：低 16 位为历史最高积分。<br />
        /// a4：低 16 位为当前段位点数。<br />
        /// a5：低 8 位为段位编号。0 为新人，1–9 对应 9 级至 1 级，10–19 对应初段至十段。
        /// </summary>
        SetMahjongRecord = 0x07D1,

        /// <summary>
        /// 显示副本控制器提供的战斗对白。<br />
        /// a1：是否隐藏说话者名称。显示时取包头角色的名称。<br />
        /// a2：完整的 32 位 ContentDirector 文本索引，由副本控制器解析，不能作为 NpcYell 或 LogMessage 行号查表。<br />
        /// a3：显示时长（无符号毫秒数）。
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
        /// 当前为空处理，处理器直接返回。<br />
        /// a1：按单精度浮点数的位模式传入，处理器不使用。
        /// </summary>
        NoOperation = 0x08CA,

        /// <summary>
        /// 更新重要物品的解锁状态。<br />
        /// a2：McGuffin 行号，查表时使用完整编号，记录解锁状态时保留低 8 位。<br />
        /// a3：是否解锁。
        /// </summary>
        UnlockMcGuffin = 0x08CB,

        /// <summary>
        /// 同步伊修加德重建进度。<br />
        /// a1：低 8 位为重建阶段，对应 HWDLevelChangeDeception 和 HWDAnnounce 行号。<br />
        /// a2：仅在阶段变化时更新，非零允许天穹街重建处理器触发入区事件。
        /// </summary>
        SetIshgardRestorationStage = 0x08FC,

        /// <summary>
        /// 缓存苍穹街天工纪念碑的造型，重建阶段刷新且资源就绪时应用。<br />
        /// a1：低 8 位为时间轴索引，0–9 对应 step1 至 step10（SubId 12–21），超出范围时不更新造型。
        /// </summary>
        SetIshgardMonumentPose = 0x08FD,

        /// <summary>
        /// 按实体新增或覆盖 FATE 交互资格。<br />
        /// a1：对象的 32 位 EntityId。<br />
        /// a2：低 8 位覆盖整条记录的旗标，0 仍保留记录并拒绝交互。<br />
        /// bit0: 允许非 BattleNpc 对象的 FATE 交互进入选择列表<br />
        /// bit1: 职业匹配且当前模式等级超过 FATE 上限时优先拒绝交互并提示 2074，否则仍按 bit0 判断。<br />
        /// bits2–7 原样保存，交互选择时不读取，其他用途待确认。<br />
        /// 仅在查不到记录且规则为 2、7、8、9 时，才对事件物件检查等级、职业和前置任务 RequiredQuest2。
        /// </summary>
        FateNpc = 0x092F,

        /// <summary>
        /// 从 FATE 开始 NPC 列表中移除指定对象。<br />
        /// a1：用于匹配 GameObjectId 的低 32 位。
        /// </summary>
        RemoveFateStartNpc = 0x0930,

        /// <summary>
        /// 更新已有 FATE 的状态与提示，未匹配到 FateId 时不创建新实例。旧名：FateInit。<br />
        /// a1：低 16 位为 FateId。<br />
        /// a2：低 8 位为状态。重复通知仍可刷新提示和同步状态。<br />
        /// 0、1: 最近目标筛选时排除。0 为初始值，1 可见于 0x0934 登记之前，此时若无对应实例则忽略<br />
        /// 2: 检查解除同步，不提交发起或交付标记<br />
        /// 3: 准备，检查解除同步，仅取发起标记<br />
        /// 4: 进行中，到达或超出区域边界时检查解除同步<br />
        /// 5、6: 分别置成功、失败标记。5 可替换目标文本，4–6 仍允许提交交付标记<br />
        /// 7、8: 分别为成功、失败结束，可显示对应横幅，不再提交发起或交付标记<br />
        /// 10: 可见于 0x0935 移除之后，随后回到 0。<br />
        /// 状态 9 的用途及中间阶段的正式名称待确认。
        /// </summary>
        SetFateState = 0x0931,

        /// <summary>
        /// 显示获得物品消息。<br />
        /// a1：物品/模板第 1 参数。<br />
        /// a2：数量/模板第 2 参数。<br />
        /// a3：LogMessage 行号；0 自动选择 2010 单件或 2011 多件，0xFFFFFFFF 抑制日志。<br />
        /// a4：模板第 3 参数。<br />
        /// a5 为模板第 4 参数；a1..a5 均来自 Self 路径才能完整表达。
        /// </summary>
        FateReceiveItem = 0x0932,

        /// <summary>
        /// 更新角色所属的 FATE 并请求刷新角色。<br />
        /// a1：低 16 位为 FateId。
        /// </summary>
        SetActorFateId = 0x0933,

        /// <summary>
        /// 创建并登记 FATE，已存在的同编号 FATE 不重复登记。<br />
        /// a1：低 16 位为 FateId。<br />
        /// a2：是否有额外奖励。
        /// </summary>
        FateAssignID = 0x0934,

        /// <summary>
        /// 移除 FATE。<br />
        /// a1：低 16 位为 FateId。同步或关注该 FATE 时也会清理相应状态。<br />
        /// 旧名：FateStart。
        /// </summary>
        RemoveFate = 0x0935,

        /// <summary>
        /// 国服 6.10 移除已登记的危命任务并释放对应实例。国服 6.57 起由 0x0935 处理移除。<br />
        /// a1：低 16 位为 Fate 行号。
        /// </summary>
        FateEnd = 0x0936,

        /// <summary>
        /// 设置 FATE 发起目标与备用位置。<br />
        /// a1：低 16 位为 FateId。<br />
        /// a2：MotivationNpc 的 EntityId，0xE0000000 清除目标。<br />
        /// a3：BNpcName 行号，目标不可用时用作地图标记的备用名称。<br />
        /// a4、a5、a6：依次为备用位置的 X、Y（高度）、Z，均按有符号 32 位整数除以 1000 换算为米。<br />
        /// 目标 EntityId 未改变时整项忽略，备用名和坐标也不更新。
        /// </summary>
        SetFateInitiator = 0x0937,

        /// <summary>
        /// 更新 FATE 交付目标 NPC。<br />
        /// a1：低 16 位为 FateId。<br />
        /// a2：ObjectiveNpc 的 EntityId，0xE0000000 清除目标。仅当 FATE 的 bit7 标志已设置且目标发生变化时更新。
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
        /// a1：低 16 位为 SyncedFateId，0 退出当前同步。
        /// </summary>
        SetSyncedFate = 0x093A,

        /// <summary>
        /// 显示获得物品的日志，按类型附加物品提示，不直接修改库存。<br />
        /// a1：提示类型。0 无标题，1 获得触媒，2 获得水晶，3–6 获得宝物，其他值仅显示日志。<br />
        /// a2：物品编号。<br />
        /// a3：获得数量（无符号 32 位），为 0 时不显示额外提示。仅普通物品的类型 2、4–6 提示保留数量，事件物品提示忽略数量。
        /// </summary>
        ShowItemGainWithTreasure = 0x093B,

        /// <summary>
        /// 更新 FATE 进度与目标计数。<br />
        /// a1：低 16 位为 FateId。<br />
        /// a2：低 8 位为 FateContext.Progress。<br />
        /// a3：完整值为 0 时保留计数。其他情况下，若 FATE 的标志位 bit18 已设置，用低 8 位更新类型 12 的目标计数。
        /// </summary>
        SetFateProgress = 0x093C,

        /// <summary>
        /// 显示 FATE 屏幕横幅。<br />
        /// a1：低 16 位为 FateId。<br />
        /// a2：ScreenImage 行号，为 0 时不显示。
        /// </summary>
        ShowFateScreenImage = 0x093D,

        /// <summary>
        /// 显示物品获得或背包已满提示。<br />
        /// a1：是否获得物品。失败时显示 LogMessage 4658。<br />
        /// a2：成功时仅值 1 额外显示获得徽章物品的提示，提示中不显示数量。<br />
        /// a3：完整 32 位物品编号，指定提示中的物品。<br />
        /// a4：获得数量，仅成功时使用。<br />
        /// 旧名：FateProgress。
        /// </summary>
        ItemGainResult = 0x093E,

        /// <summary>
        /// FATE 范围内日志。<br />
        /// a1：低 16 位为 FateId。仅当本机处于该 FATE 范围内时显示。<br />
        /// a2：LogMessage 行号。<br />
        /// a3：文本参数 1。<br />
        /// a4：文本参数 2。<br />
        /// a5/a6 为文本参数 3/4；a7/a8 未读。
        /// </summary>
        ShowFateMessage = 0x093F,

        /// <summary>
        /// 设置 FATE 的自定义地图标记位置，保留 FATE 中心坐标。<br />
        /// a1：低 16 位为 FateId。<br />
        /// a2、a3、a4：依次为 X、Y（高度）、Z，均按有符号 32 位整数除以 1000 换算为米。
        /// </summary>
        SetFateMapMarker = 0x0940,

        /// <summary>
        /// 清空指定 FATE 的关联对象列表，保留 FATE 本身。<br />
        /// a1：低 16 位为 FateId。
        /// </summary>
        ClearFateObjectTracking = 0x0941,

        /// <summary>
        /// 在专用对象表中标记属于指定 FATE 的对象以便刷新。<br />
        /// a1：低 16 位为 FateId，必须非零。
        /// </summary>
        RefreshFateObjects = 0x0942,

        /// <summary>
        /// 更新参加的 FATE 及飞行限制。<br />
        /// a1：低 16 位为 FateId，0 解除参加及飞行限制。<br />
        /// a2：非零时限制在该 FATE 中飞行。仅在参加编号变化时更新。
        /// </summary>
        SetFateParticipation = 0x0943,

        /// <summary>
        /// 同步指定生产职业的精分解等级。<br />
        /// a1：ClassJob 行号，按该职业的 DohDolJobIndex 写入。<br />
        /// a2：精分解等级（32 位整数，单位为 0.01 级）。
        /// </summary>
        SetDesynthesisLevel = 0x0960,

        /// <summary>
        /// 同步幻巧战和幻巧拼图的每周进度。<br />
        /// a1：Unix 时间戳（秒）。客户端以北京时间周二 16 时为界，与本机当前时间比较周次。<br />
        /// a2：32 位进度值。跨周或值为 0 时显示「挑战幻巧战：未达成」。<br />
        /// 本周为 3 时显示「挑战幻巧战（额外机会）：未达成」。<br />
        /// 本周为 1 或 4 时显示「挑战幻巧拼图：未达成」，其余非零值显示「挑战幻巧拼图：已达成」。
        /// </summary>
        SetFauxHollowsState = 0x09C4,

        /// <summary>
        /// 同步战果记录界面各条目的登记状态，与 0x0B55 的道具登记缓存分别维护。<br />
        /// a1：bits1–31 对应 MYCWarResultNotebook 行 1–31。<br />
        /// a2：bits0–23 对应行 32–55，其中 51–55 为占位行。
        /// </summary>
        SetFieldRecordRegistration = 0x0A28,

        /// <summary>按 MKDData 和 CurrencyManager 中的持有量与上限刷新新月岛货币界面，不读取参数。</summary>
        RefreshOccultCrescentCurrency = 0x0A5A,

        /// <summary>
        /// 显示获得新月岛知识的通知。本机正在执行动作 43141 时延后显示。<br />
        /// a1：MKDLore 的 UnlockLink 值（无符号 32 位），按此值查找对应条目。
        /// </summary>
        NotifyOccultCrescentKnowledge = 0x0A5B,

        /// <summary>
        /// 动态事件结果。<br />
        /// a1：动态事件槽索引 0–15。<br />
        /// a2：<br />
        /// 0: 显示失败结果横幅<br />
        /// 1: 显示完成结果横幅。<br />
        /// a3：<br />
        /// 成功结果时：<br />
        /// 0: 贡献不足<br />
        /// 1: 贡献足够。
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
        /// 单挑抽选与勇气值。<br />
        /// a1：动态事件槽索引 0–15。<br />
        /// a2：<br />
        /// 0: 显示 Log9670 未获选但勇气值+1<br />
        /// 1: 显示 Log9671 获选参加并重算勇气值。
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
        /// a2：低 8 位为完成进度百分比，接收时不限制在 0–100。
        /// </summary>
        SetDynamicEventProgress = 0x0A91,

        /// <summary>
        /// 事件敌人出现脚本。<br />
        /// a1：EventHandlerId。<br />
        /// a2：OnPopEnemy 参数 1。<br />
        /// a3：OnPopEnemy 参数 2。<br />
        /// a4：OnPopEnemy 参数 3。<br />
        /// a5、a6 为脚本参数 4、5。
        /// </summary>
        EventPopEnemy = 0x0AF0,

        /// <summary>
        /// 事件场景选项与音画恢复。<br />
        /// a1–a4 不使用。
        /// </summary>
        FinishEventSceneOptions = 0x0AF2,

        /// <summary>
        /// 推进事件与集体动作任务。<br />
        /// a1–a4 不使用。
        /// </summary>
        UpdateEventSceneTasks = 0x0AF3,

        /// <summary>
        /// 暂停并复位事件音乐。<br />
        /// a1–a4 不使用。
        /// </summary>
        ResetEventBgm = 0x0AF4,

        /// <summary>
        /// 向指定事件处理器传递附加控制数据。<br />
        /// a1：EventHandlerId。<br />
        /// a2：低 16 位为处理器的首个参数。任务 71041「幻境武器的最终形态」用它选择战斗记忆目标。<br />
        /// 5–39: 副本挑战<br />
        /// 40–63: 指定对象讨伐<br />
        /// 64–69: 危命任务最高评价。<br />
        /// a3–a5：由处理器解释。任务 71041 仅处理进度提示，a2 低 16 位为 0 或 a3 与 a4 相等时跳过。<br />
        /// a3 为本次进度，a4 为比较值，具体来源待确认。<br />
        /// a5 为目标进度，目标 5–63 要求 1 次，64–69 要求 5 次。仅 a3 等于 a5 时检查完成条件。<br />
        /// 整项完成后，目标 40–69 立即显示横幅，目标 5–39 仅在下一次区域过渡为模式 13 且复查仍已完成时显示。
        /// </summary>
        EventHandlerControl = 0x0AF5,

        /// <summary>
        /// 更新战果记录道具登记缓存中的一项。<br />
        /// a1：分组号，每组 32 项。<br />
        /// a2：32 位选择掩码。只使用最低置位的位号，索引为 a1 × 32 加该位号。掩码为 0 时选中下一组首项。<br />
        /// a3：完整值恰为 1 时标记为已登记，其他值清除登记。
        /// </summary>
        SetFieldRecordItem = 0x0B54,

        /// <summary>
        /// 同步战果记录道具的 55 项登记状态并标记为已加载，其中索引 1–50 有对应道具。<br />
        /// a1：bits0–31 对应索引 0–31。<br />
        /// a2：bits0–22 对应索引 32–54。<br />
        /// a3：第三组掩码，当前范围内不使用。<br />
        /// a4：第四组掩码，当前范围内不使用。
        /// </summary>
        SetFieldRecordItems = 0x0B55,

        /// <summary>
        /// 处理当前事件的 Lua 协程应答。<br />
        /// a1：是否继续协程，否则进入事件结束处理。<br />
        /// a2：第一个返回值（有符号 32 位整数）。<br />
        /// a3：第二个返回值（有符号 32 位整数）。<br />
        /// a4：第三个返回值（有符号 32 位整数）。<br />
        /// a5：第四个返回值（有符号 32 位整数）。<br />
        /// a6：返回值个数，按此数量依次读取。非零时同时登记应答记录。
        /// </summary>
        ResumeEventCoroutine = 0x0BB8,

        /// <summary>
        /// 更新冒险者铭牌资料的时间戳。<br />
        /// a1：CurrentCharaCardData 中的时间戳。
        /// </summary>
        SetAdventurerPlateTimestamp = 0x0C1C,

        /// <summary>
        /// 冒险者铭牌肖像保存结果。<br />
        /// a1：结果码。0 表示成功，有临时肖像时复制到当前资料，其他值通知保存失败。无论成败均清除临时肖像。
        /// </summary>
        PortraitSaveResponse = 0x0C1D,

        /// <summary>
        /// 冒险者铭牌资料保存结果。<br />
        /// a1：结果码。0 表示成功，失败时显示提示 5878。5 为无效数据，29 在通用错误后追加装备与铭牌不一致的提示。<br />
        /// a2：操作类型。1 应用肖像，2 个人信息，3 铭牌样式，4 公开范围，5 更新搜索备注时补建铭牌。0、5 均无成功提示，0 的具体操作待确认。<br />
        /// a3：成功且临时资料有效时写入的铭牌时间戳。
        /// </summary>
        AdventurerPlateSaveResponse = 0x0C1E,

        /// <summary>
        /// 清除冒险者铭牌的肖像并标记更新，保留其他铭牌资料。
        /// </summary>
        ClearAdventurerPortrait = 0x0C1F,

        /// <summary>
        /// 重置无人岛采集物件。<br />
        /// 先将各物件状态置为 1，再按当前采集模式和岛屿条件将可用项改为 2，刷新可见性及小地图。
        /// </summary>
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
        /// a3：低 8 位为当前开拓等级。<br />
        /// a4：是否显示获得经验的浮字。<br />
        /// a5：是否播放升级提示和特效，并刷新岛屿物件。<br />
        /// a6：显示浮字与特效的角色 EntityId。
        /// </summary>
        SetIslandExperience = 0x0C82,

        /// <summary>
        /// 更新无人岛工房干劲。<br />
        /// a1：低 16 位为当前干劲，直接写入无人岛界面。
        /// </summary>
        SetIslandWorkshopGroove = 0x0C83,

        /// <summary>
        /// 设置无人岛开拓区域等级。<br />
        /// a1：低 8 位为开拓区域等级。
        /// </summary>
        SetIslandDevelopmentArea = 0x0C84,

        /// <summary>
        /// 设置无人岛道路与地面外观。<br />
        /// a1、a2、a3：低 8 位依次为道路、地面和坡道的外观编号。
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

        /// <summary>
        /// 刷新无人岛素材出售界面。<br />
        /// 更新开拓素材的持有量与货币显示。
        /// </summary>
        RefreshIslandMaterialSales = 0x0C88,

        /// <summary>
        /// 清除无人岛工房供需缓存。<br />
        /// 标记供需资料需要重算，刷新相关界面和访客权限。
        /// </summary>
        RefreshIslandSupplyDemand = 0x0C89,

        /// <summary>
        /// 更新无人岛地标建设状态。<br />
        /// a1–a3、a5 取低 8 位。<br />
        /// a1：MJILandmarkPlace 槽位。<br />
        /// a2：MJILandmark 行号。<br />
        /// a3：距完工的小时数。<br />
        /// a4：是否正在建设，仅 1 表示建设中。<br />
        /// a5：旋转方向 0–3。
        /// </summary>
        SetIslandLandmark = 0x0C8A,

        /// <summary>
        /// 更新无人岛工房建设状态。<br />
        /// a1–a5 均取低 8 位。<br />
        /// a1：工房槽位。<br />
        /// a2：MJIBuildingPlace 位置编号。<br />
        /// a3：建筑等级，对应 MJIBuilding 子行号。<br />
        /// a4：外观等级。<br />
        /// a5：距完工的小时数。<br />
        /// a6：是否正在建设，仅 1 表示建设中。
        /// </summary>
        SetIslandWorkshop = 0x0C8B,

        /// <summary>
        /// 切换无人岛工房周围角色组。<br />
        /// a1：低 8 位为 0 时选用替代组（一级工房 2 人，其余 3 人），否则选用常规组（5 人）。仅影响已建成的工房，组号变化时重新生成角色。<br />
        /// 具体切换条件待确认，工房休息日由日程资料另行同步。
        /// </summary>
        SetIslandWorkshopActorGroup = 0x0C8C,

        /// <summary>
        /// 更新无人岛探索委托所建设状态。<br />
        /// a1–a5 均取低 8 位。<br />
        /// a1：探索委托所槽位。<br />
        /// a2：MJIBuildingPlace 位置编号。<br />
        /// a3：建筑等级，对应 MJIBuilding 子行号。<br />
        /// a4：外观等级。<br />
        /// a5：距完工的小时数。<br />
        /// a6：是否正在建设，仅 1 表示建设中。
        /// </summary>
        SetIslandExpeditionBuilding = 0x0C8D,

        /// <summary>
        /// 解锁无人岛收纳袋材料。<br />
        /// a1：低 8 位为 MJIItemPouch 索引。
        /// </summary>
        UnlockIslandMaterial = 0x0C8E,

        /// <summary>
        /// 更新无人岛小屋等级与外观。<br />
        /// a1：低 8 位为小屋等级。<br />
        /// a2：低 8 位为小屋外观编号。
        /// </summary>
        SetIslandCabin = 0x0C8F,

        /// <summary>
        /// 统一无人岛小屋与开拓区外观。<br />
        /// a1：低 8 位为小屋等级。<br />
        /// a2：低 8 位同时设置小屋、道路、地面和坡道的外观编号。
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
        /// a1：低 8 位为放养槽位，按槽号查找并清除首条匹配记录。<br />
        /// a2：Companion 行号，用于收回提示和界面响应。
        /// </summary>
        RemoveIslandMinion = 0x0C92,

        /// <summary>清空无人岛放养宠物。</summary>
        ClearIslandMinions = 0x0C93,

        /// <summary>
        /// 设置无人岛返回许可。<br />
        /// a1：非零时允许登录或退出副本时通过 Warp 131497 的专用检查。
        /// </summary>
        SetIslandSanctuaryReturnAllowed = 0x0C94,

        /// <summary>
        /// 设置无人岛开拓进度。<br />
        /// a1：低 8 位为 MJIProgress 行号。
        /// </summary>
        SetIslandDevelopmentProgress = 0x0C95,

        /// <summary>
        /// 设置无人岛访客权限。<br />
        /// a1：低 8 位覆盖访客权限。bit0、bit1、bit2 分别允许好友、部队成员和小队成员进入。设置窗口只读取这三位。
        /// </summary>
        SetIslandEntryPermissions = 0x0C96,

        /// <summary>
        /// 设置无人岛牧场等级。<br />
        /// a1：低 8 位为牧场建设等级。
        /// </summary>
        SetIslandPastureLevel = 0x0C97,

        /// <summary>
        /// 更新无人岛牧场升级与托管状态。<br />
        /// a1：低 8 位为距完工的小时数。<br />
        /// a2：是否正在建设。<br />
        /// a3：是否可使用牧场托管。
        /// </summary>
        SetIslandPastureCare = 0x0C98,

        /// <summary>
        /// 设置无人岛农田等级。<br />
        /// a1：低 8 位为农田建设等级。
        /// </summary>
        SetIslandFarmLevel = 0x0C99,

        /// <summary>
        /// 更新无人岛作物与托管状态。<br />
        /// a1：低 8 位为农田槽位。<br />
        /// a2：低 8 位为 MJICropSeed 行号，0 表示未播种。<br />
        /// a3：最高字节为生长阶段，bits16–23 为水分，最低字节为托管收获量。<br />
        /// a4：低 8 位为农田状态，bit0 表示托管。每块托管农田计入每日费用 5。
        /// </summary>
        SetIslandCrop = 0x0C9A,

        /// <summary>
        /// 更新无人岛农田升级与托管状态。<br />
        /// a1：低 8 位为距完工的小时数。<br />
        /// a2：是否正在建设。<br />
        /// a3：是否可使用农田托管。
        /// </summary>
        SetIslandFarmCare = 0x0C9B,

        /// <summary>
        /// 播放无人岛农田操作特效。<br />
        /// a1：低 8 位为农田槽位 0–19。以包头角色为操作人，在该田地位置播放特效。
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
        /// a1：低 8 位为 MJIItemPouch 索引。
        /// </summary>
        LockIslandMaterial = 0x0C9F,

        /// <summary>
        /// 结束无人岛制作配方等待。<br />
        /// 配方界面处于等待状态时清除等待标志并刷新。
        /// </summary>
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
        /// a1：低 16 位为停止提示使用的曲目编号。<br />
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
        /// a1：低 16 位为庭具索引。<br />
        /// a2：是否保留庭具。保留时结束预览并解除布局编辑标记，否则清除对应槽和已生成的庭具。
        /// </summary>
        FinishIslandOutdoorSlotEdit = 0x0CA6,

        /// <summary>
        /// 确认无人岛庭具位置与朝向。<br />
        /// a1：低 16 位为庭具索引，位置和旋转取本机编辑结果。<br />
        /// a2：低 8 位为放养区域编号，0 表示空或不可放置区域，1–15 查 MJIMinionPopAreas，16 使用特殊对象索引 90。
        /// </summary>
        ConfirmIslandOutdoorTransform = 0x0CA7,

        /// <summary>
        /// 恢复无人岛庭具缓存位置。<br />
        /// a1：低 16 位为庭具索引，按对应槽记录还原当前编辑对象。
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
        /// a1：低 8 位为 MJIMinionPopAreas 行号。16 跳过常规区域检查，其余无效选择归为 0。<br />
        /// a2：区域未变时是否跳过重复请求。
        /// </summary>
        SetIslandDisplayArea = 0x0CAB,

        /// <summary>
        /// 提示无人岛尚未完工的建筑。<br />
        /// 逐项显示仍在建设的地标、工房和探索委托所的剩余小时数。
        /// </summary>
        ShowIslandConstructionNotice = 0x0CAD,

        /// <summary>
        /// 提示无人岛探索队新增素材。<br />
        /// 提示探索队新增的可获得素材，并关闭探索队界面。
        /// </summary>
        ShowIslandExpeditionMaterialNotice = 0x0CAE,

        /// <summary>
        /// 处理玩家间修理委托结果。<br />
        /// a1：结果码 1–10，选择对应的修理提示。<br />
        /// a2：另一名玩家的 EntityId。结果 6 需找到对方才收尾，10 仅在本机收尾。
        /// </summary>
        RepairRequestStatus = 0x0CDA,

        /// <summary>
        /// 收到玩家修理委托。<br />
        /// 以包头角色为委托人通知修理界面。
        /// </summary>
        ReceiveRepairRequest = 0x0CDB,

        /// <summary>通知修理委托可以处理。</summary>
        RepairRequestReady = 0x0CDC,

        /// <summary>
        /// 重置并重开修理委托窗口。<br />
        /// 先关闭当前对话，再清除请求状态和条件 39，最后重新通知界面。
        /// </summary>
        RepairRequestUiControl = 0x0CDD,

        /// <summary>
        /// 清除修理请求并通知界面。<br />
        /// 直接清除修理请求状态，省略 0x0CDD 的首次窗口通知。
        /// </summary>
        ClearRepairRequest = 0x0CDE,

        /// <summary>
        /// 设置多变迷宫探索记录完成状态。<br />
        /// a1：从 0 开始的位索引，对应 VVDNotebookContents 行号减 1。<br />
        /// a2：是否已完成该条记录。
        /// </summary>
        SetVariantDungeonRecord = 0x0CE4,

        /// <summary>
        /// 提示删除传送收藏项成功。<br />
        /// 显示提示 5825，传送窗口已打开时刷新。参数不含被删目的地。
        /// </summary>
        RemoveTeleportFavoriteMessage = 0x0D16,

        /// <summary>
        /// 准备过场动画。<br />
        /// a1：Cutscene 行号，32 位。
        /// </summary>
        PrepareCutscene = 0x0D48,

        /// <summary>
        /// 取消准备中的过场动画。<br />
        /// a1：Cutscene 编号；0 表示全部。
        /// </summary>
        CancelPreparedCutscene = 0x0D49,

        /// <summary>
        /// 解除角色特殊隐藏。<br />
        /// a1–a4 不使用。
        /// </summary>
        ReleaseActorRenderSuppression = 0x0D4A,

        /// <summary>
        /// 同步莫古莫古大收集活动资料。<br />
        /// a1：低 16 位为 CSBonusSeason 行号。<br />
        /// a2：周目标周期起始时间，单位为秒。<br />
        /// a3：最新兑换商店的章节。<br />
        /// a4：是否开放兑换商店。<br />
        /// a5：是否开放活动目标。
        /// </summary>
        SetMoogleCollectionEvent = 0x0D7A,

        /// <summary>
        /// 同步莫古莫古大收集活动资料。<br />
        /// a1：低 16 位为 CSBonusSeason 行号。<br />
        /// a2：每周目标周期的起始时间，单位为秒。<br />
        /// a3：最新兑换商店的章节。当前脚本中 0、1 对应天文第一、二篇，2 不添加该入口。<br />
        /// a4：是否开放兑换商店。<br />
        /// a5：是否开放活动目标。
        /// </summary>
        UpdateMoogleCollectionEvent = 0x0D7B,

        /// <summary>
        /// 同步莫古莫古大收集活动资料，活动目标开放时额外提示活动举办中。<br />
        /// a1–a5：与 0x0D7B 相同，依次为活动期数、每周周期起点、商店章节、商店开放和活动目标开放标志。
        /// </summary>
        NotifyMoogleCollectionActive = 0x0D7C,

        /// <summary>
        /// 提示莫古莫古大收集内容变动。<br />
        /// a1–a5：与 0x0D7A 相同。同步活动资料后，若已有指南书数据则提示活动内容变动并关闭指南书。
        /// </summary>
        NotifyMoogleCollectionChanged = 0x0D7D,

        /// <summary>
        /// 提示莫古莫古大收集目标更新。<br />
        /// a1–a5：与 0x0D7A 相同。同步活动资料后，若已有指南书数据则提示活动目标更新并关闭指南书。
        /// </summary>
        NotifyMoogleCollectionTargets = 0x0D7E,

        /// <summary>
        /// 提示领取莫古莫古大收集奖励。<br />
        /// a1：低 8 位决定通知优先级和指南书分类。0–3 依次为常规任务、每周任务、每周小莫古挑战、莫古莫古挑战。越界时打开常规任务。<br />
        /// 指南书未激活且没有正在处理的通知时，仅当新分类大于队首分类才插到队首，其他情况均追加到队尾。<br />
        /// a2：低 8 位随通知保存，分类导航不使用该字节，打开列表时两级下标均为 0，具体用途待确认。
        /// </summary>
        NotifyMoogleCollectionReward = 0x0D7F,

        /// <summary>
        /// 同步宇宙探索提示与访问记录。<br />
        /// a1：32 位旗标。<br />
        /// bit0、bit1：分别抑制可领取探索任务和紧急探索任务的重复提示。<br />
        /// bit4、bit5：分别抑制宇宙飞线和全息投影装置解锁提示。<br />
        /// bit6：功能 8 开放时，控制机甲驾驶员招募提示及当前开发等级新增探索轨迹的统计。<br />
        /// bit7：已完成宇宙赞誉委托的首次访问说明。<br />
        /// bit8：开放「宇宙研究」按钮，变化时通知研究模块刷新场景对象。<br />
        /// 其余位的具体用途待确认。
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
        /// a1：32 位交感记录，第 n 位表示是否已解锁 WKSAetheryte 第 n+1 行。
        /// </summary>
        SetCosmicAetheryteUnlocks = 0x0DAE,

        /// <summary>
        /// 清除宇宙赞誉全息影像。<br />
        /// 撤下当前七席的场景表现，并使展示名单缓存失效。
        /// </summary>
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

        /// <summary>
        /// 处理宇宙探索过场播放失败。<br />
        /// 关闭开发历史记录窗口。
        /// </summary>
        CosmicCutsceneFailed = 0x0DC0,

        /// <summary>
        /// 清除宇宙探索开发等级变更的即时或延后请求状态。<br />
        /// a1–a4 不使用。
        /// </summary>
        ClearCosmicDevelopmentRequest = 0x0DCA,

        /// <summary>
        /// 显示宇宙任务横幅。<br />
        /// a1：ScreenImage 行号。
        /// </summary>
        ShowCosmicMissionScreenImage = 0x0DD4,

        /// <summary>
        /// 设置临时探索任务再受理限制。<br />
        /// a1：低 8 位为从 0 开始的职业索引。<br />
        /// a2：低 16 位为 WKSMissionUnit 行号。<br />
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
        /// a1：0 无评级，1 铜，2 银，3 金，5 失败。4 可将两阶段紧急探索任务的进度置为 100%，具体名称待确认。<br />
        /// a2：国服 7.59 的类型 8 计时目标取结果时刻的服务器绝对秒数，按截止时间计算剩余秒数。其他目标类型的用法待确认。
        /// </summary>
        SetCosmicMissionResult = 0x0DD7,

        /// <summary>
        /// 切换宇宙任务目标阶段。<br />
        /// a1：低 8 位为新阶段索引。切换前按旧目标的 WKSMissionToDoRecover 配置延长截止时间和追踪计时器。
        /// </summary>
        SetCosmicMissionPhase = 0x0DD8,

        /// <summary>
        /// 结束宇宙任务并检查功能解锁。<br />
        /// 清除当前任务及显示缓存。原评级不为失败且还没有任务完成记录时，提示解锁机甲行动、探索成果和探索轨迹。
        /// </summary>
        FinishCosmicMission = 0x0DD9,

        /// <summary>清除宇宙任务与界面缓存。</summary>
        ClearCosmicMission = 0x0DDA,

        /// <summary>关闭宇宙任务选择窗口。</summary>
        CloseCosmicMissionSelection = 0x0DDB,

        /// <summary>
        /// 标记宇宙任务目标完成。<br />
        /// 切换至结果显示并刷新任务资料。评级为 1–3 时提示目标完成并通知汇报。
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
        /// 设置宇宙日常成果时间基准。<br />
        /// a1：本轮起始时间的 Unix 秒数，重置时间为 86400 秒后。通知当前星球重新查询成果资料。
        /// </summary>
        SetCosmicDailyTimeBase = 0x0DE8,

        /// <summary>
        /// 显示宇宙探索成果与日常奖励。<br />
        /// a1：低 16 位为 WKSAchievement 行号。0xFFFF 表示日常档位通知。<br />
        /// a2–a6：各为一个可选日常奖励档位，先检查完整值，非零时取低 8 位作为 WKSAchievementDailyDefine 行号。
        /// </summary>
        ShowCosmicAchievementRewards = 0x0DE9,

        /// <summary>
        /// 更新宇宙探索成果进度。<br />
        /// a1：低 16 位为 WKSAchievement 行号。<br />
        /// a2：低 8 位为星球列表索引 0–3，仅在首次插入记录时使用。<br />
        /// a3：低 16 位为累计进度，最多计至目标值。<br />
        /// a4：低 8 位控制完成勾选与排序，未完成项在前。
        /// </summary>
        SetCosmicAchievementProgress = 0x0DEA,

        /// <summary>
        /// 处理机甲驾驶员申请。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：低 8 位为子命令。<br />
        /// 1 打开申请冲突确认框，2 记录申请和职业，5 清除申请但保留职业。<br />
        /// 11 请求角色序列事件，12 在报名开放且地面传送未开放时清除已提交的申请，13 关闭确认框。<br />
        /// a3：仅命令 2 使用，为申请时的 ClassJob 行号。重复提交不更新职业。
        /// </summary>
        CosmicMechaControl = 0x0DF2,

        /// <summary>
        /// 确认机甲驾驶或地面支援。<br />
        /// a2：恰为 1 时确认获选驾驶员，其他值初始化地面支援。使用当前事件，不按 a1 筛选。<br />
        /// a3：地面支援的 MassivePcContentBattleTalk 行号，0 不安排对白。<br />
        /// a4：对应对白的子行号。
        /// </summary>
        CosmicMechaParticipation = 0x0DF3,

        /// <summary>
        /// 更新机甲进度、贡献与地图标记。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：子命令，决定 a3–a5 的含义。<br />
        /// 1：a3 低 8 位为阶段编号。2：a3 控制是否抑制切区后的自动序列请求。<br />
        /// 3：a3、a4 为当前进度和上限。5：a3 为贡献值。<br />
        /// 4、9：设置或移除地图标记。a3 为标记键，a4 低 8 位为标记类型，命令 4 另检查 a5 是否等于 1。<br />
        /// 6、7、8：a3 为目标文本参数，a4 为当前值，6、8 还以 a5 为上限。
        /// </summary>
        CosmicMechaProgressControl = 0x0DF4,

        /// <summary>
        /// 更新机甲驾驶剧情状态。<br />
        /// a2：恰为 1 时标记剧情播放中，其他值清除。0 还通知当前阶段刷新布局。仅已获选驾驶员处理。
        /// </summary>
        SetCosmicMechaStoryState = 0x0DF5,

        /// <summary>
        /// 标记机甲驾驶员到达。<br />
        /// 已获选的驾驶员到达后，按当前阶段提示事先调查或待命。
        /// </summary>
        CosmicMechaPilotArrived = 0x0DF6,

        /// <summary>
        /// 控制机甲场景对象与附属特效。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：子命令。<br />
        /// a3：已登记的场景对象 EntityId。<br />
        /// a4：命令 1 设置 EObj 参数，0xFFFF 表示停用。命令 2 仅在值为 1 时显示，5、6 仅在值为 1 时启用第二层附加布局。命令 7 指定新反应对象的 BaseId。<br />
        /// a5：仅命令 7 使用，表示附属对象的存活时间，单位为毫秒。
        /// </summary>
        CosmicMechaObjectControl = 0x0DF7,

        /// <summary>
        /// 批量移除机甲反应对象。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：低 8 位为 3 时按生成组由远及近处理，为 4 时使用内部计数且不重新排序。<br />
        /// a3：仅模式 3 使用，为 PopRange 的布局实例编号。<br />
        /// a4：模式 3 的移除数量上限，0 不处理。
        /// </summary>
        RemoveCosmicMechaObjectGroup = 0x0DF8,

        /// <summary>
        /// 设置机甲报名与支援传送时段。<br />
        /// a2：1、5 预告报名，2、6、7 开放报名，3、8 开放地面支援传送。更新当前事件，不按 a1 筛选。<br />
        /// a3：预告时为报名开始时间，开放传送时为传送开始时间。<br />
        /// a4：仅预告时使用，为报名截止时间。
        /// </summary>
        SetCosmicMechaEntryWindows = 0x0DF9,

        /// <summary>
        /// 更新机甲申请提示与协助奖励。<br />
        /// a1：命令 3、4 用于匹配事件的 WKSMechaEventData 行号。<br />
        /// a2：子命令。1、2 更新申请提示或奖励，3 关闭申请窗口，4 通知后续刷新确认框。<br />
        /// a3：命令 1 仅在值为 1 时允许提示申请，命令 2 取低 8 位为协助员信用点加成的剩余任务次数。
        /// </summary>
        CosmicMechaPilotPrompt = 0x0DFA,

        /// <summary>
        /// 清除机甲参与状态与地图标记。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：恰为 1 时清除驾驶相关状态，其他值清理地面参与状态及场景对象。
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
        /// a2：恰为 1 时关闭确认框并清除等待，其他值切换申请入口弹窗。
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
        /// 执行已注册且激活的反应对象交互，成功后回传交互参数 (a1, a3, 0, 0)，不创建对象。<br />
        /// a1：当前事件行号，也是交互载荷首项。<br />
        /// a2：ReactionEventObject 行号，取子行 0 并结合 ReactionEventObjectInfo 查找匹配的处理器。处理器类型由注册信息另行指定。<br />
        /// a3：交互载荷第二项，含义随处理器类型变化。<br />
        /// 类型 3、5、10: 本地处理不读取 a3，回传时仍保留该值<br />
        /// 类型 7、8: a3 为 ActionId，须与本次机甲动作记录匹配，再按动作快照的范围及朝向筛选目标<br />
        /// 类型 4: a1、a3 分别为 MJIRecipe 行号和制作数量<br />
        /// 类型 9: 割草判定使用 a1 作为 ActionId，a3 单独缓存，未参与本地命中计算，具体用途待确认。<br />
        /// 机甲场景下实际可用的处理器类型与资源行组合尚未完全确认。
        /// </summary>
        ExecuteReactionInteraction = 0x0E00,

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
        /// a3：恰为 1 时请求布局时间轴 5 并加入束缚集合，其他值请求时间轴 6 并移出集合。
        /// </summary>
        SetMechaObjectLayoutState = 0x0E03,

        /// <summary>
        /// 切换野外探查器附加特效。<br />
        /// a1：WKSMechaEventData 行号。<br />
        /// a2：是否启用第一组三个槽的附加布局特效。
        /// </summary>
        SetProbeExtraEffects = 0x0E04,

        /// <summary>
        /// 同步机甲离场确认许可。<br />
        /// a1：WKSMechaEventData 行号。允许控制器再次处理离开活动范围的确认。
        /// </summary>
        SetMechaExitConfirmation = 0x0E05,

        /// <summary>
        /// 确认宇宙抽奖请求完成。<br />
        /// 第三项请求仍在等待时标记完成，并解除再次抽奖的限制。
        /// </summary>
        CosmicLotteryRequestComplete = 0x0E06,

        /// <summary>
        /// 设置宇宙抽奖费用。<br />
        /// a1：宇宙好运道消耗的星球信用点数。<br />
        /// a2：宇宙好运爆消耗的好运票张数。
        /// </summary>
        SetCosmicLotteryCosts = 0x0E07,

        /// <summary>
        /// 关闭宇宙抽奖并重置结果。<br />
        /// 抽奖界面代理存在时关闭活动窗口，通知抽奖事件并复位结果缓存。
        /// </summary>
        CloseCosmicLottery = 0x0E08,

        /// <summary>
        /// 清除宇宙抽奖结果与请求状态。<br />
        /// 保留当前抽奖费用。
        /// </summary>
        ResetCosmicLotteryResults = 0x0E09,

        /// <summary>
        /// 由大规模任务控制器在固定位置播放特效。<br />
        /// a1：VFX 行号。<br />
        /// a2、a3、a4：各取低 16 位，依次为压缩 X、Y（高度）、Z。<br />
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
        /// a1：低 8 位为工具职业编号 1–11。<br />
        /// a2：低 8 位为研究类型编号 1–7。<br />
        /// a3：低 16 位为分析进度。
        /// </summary>
        SetCosmicResearchProgress = 0x0E24,

        /// <summary>
        /// 设置宇宙研究阶段。<br />
        /// a1：低 8 位为工具职业编号 1–11。<br />
        /// a2：低 8 位为阶段编号。
        /// </summary>
        SetCosmicResearchPhase = 0x0E25,

        /// <summary>
        /// 设置宇宙研究分析效率加成。<br />
        /// a1：低 8 位为计划阶段，1–4 依次为初级、中级、高级、最终计划。<br />
        /// a2：低 16 位为加成百分数。
        /// </summary>
        SetCosmicResearchEfficiency = 0x0E26,

        /// <summary>
        /// 设置宇宙探索职业任务的解锁条件。<br />
        /// a1：低 16 位为 WKSMissionInfo 主行号，按职业查找 C、B、A 类任务的解锁条件。
        /// </summary>
        SetCosmicMissionInfo = 0x0E2E,

        /// <summary>
        /// 更新宇宙任务完成或金牌记录。<br />
        /// a1：低 8 位覆盖指定的位图字节。<br />
        /// a2：低 16 位为字节下标，范围 0–212。<br />
        /// a3：是否更新金牌记录，关闭时更新任务完成记录。<br />
        /// 仅普通完成位图中存在已完成任务时才设置首次完成标志。单独更新金牌位图不会触发。
        /// </summary>
        SetCosmicMissionCompletionFlags = 0x0E2F,

        /// <summary>
        /// 更新宇宙任务累计收集数量。<br />
        /// a1：低 8 位为累计收集数量。
        /// </summary>
        SetCosmicTotalCollectionCount = 0x0E30,

        /// <summary>
        /// 更新宇宙任务个人收集数量。<br />
        /// a1：低 8 位为个人收集数量。
        /// </summary>
        SetCosmicPersonalCollectionCount = 0x0E31,

        /// <summary>
        /// 完成宇宙任务指定地点交纳目标。<br />
        /// 标记物品已交到指定存放点并刷新任务进度。
        /// </summary>
        CompleteCosmicDeliveryObjective = 0x0E32,

        /// <summary>
        /// 设置宇宙任务物品评价点。<br />
        /// a1：0、1 分别为普通、优质物品，鱼类对应一般、大尺寸。2–5 对应收藏价值的四个分档边界。<br />
        /// a2：低 16 位为 WKSItemInfo 行号，0 忽略。<br />
        /// a3：对应的评价点。<br />
        /// a4：仅类型 2–5 取低 16 位作为该档的收藏价值边界。
        /// </summary>
        SetCosmicItemEvaluation = 0x0E33,

        /// <summary>
        /// 设置宇宙任务采集点数量目标。<br />
        /// a1：低 8 位为可采集的采集点总数，0 时跳过该目标的创建。
        /// </summary>
        SetCosmicGatheringPointTotal = 0x0E34,

        /// <summary>
        /// 同步宇宙任务采集点进度。<br />
        /// a1：低 8 位为当前数量，更新任务追踪中的采集点目标。
        /// </summary>
        SetCosmicGatheringPointProgress = 0x0E35,

        /// <summary>
        /// 更新宇宙任务旗标。<br />
        /// a1：低 8 位为职业索引。<br />
        /// a2：低 16 位为 WKSMissionUnit 行号。<br />
        /// a3：任务旗标 MissionFlag。
        /// </summary>
        SetCosmicMissionFlags = 0x0E36,

        /// <summary>
        /// 设置宇宙探索职业累计得分。<br />
        /// a1：低 8 位为职业索引 0–10。<br />
        /// a2：该职业的累计得分。
        /// </summary>
        SetCosmicJobScore = 0x0E37,

        /// <summary>
        /// 结束连续精制。<br />
        /// 清除连续处理状态并关闭连续精制窗口。
        /// </summary>
        FinishContinuousExtraction = 0x0E38,

        /// <summary>
        /// 设置宇宙任务金星连锁次数。<br />
        /// a1：低 8 位为连锁次数，仅接受 0–5。
        /// </summary>
        SetCosmicGoldStarChain = 0x0E39,

        /// <summary>
        /// 设置星球遗物探索目标。<br />
        /// a1：低 8 位为当前组的 WKSTreasureInfo 子行号，0 仅清除当前目标。<br />
        /// a2：事件未挂起时，是否显示开始横幅并延后显示目标。关闭时安排恢复目标显示。
        /// </summary>
        SetCosmicRelicTarget = 0x0E42,

        /// <summary>
        /// 完成星球遗物解析。<br />
        /// a1：获得物品的 Item 行号，提示数量固定为 1。<br />
        /// a2：低 16 位为本机 ActionTimeline 行号。<br />
        /// 已有反应对象切换到共享时间轴状态 8，禁用交互，后续更新再回收。
        /// </summary>
        CosmicRelicAnalysisComplete = 0x0E43,

        /// <summary>
        /// 更新宇宙探索中单项熟练探索任务的最高评价。<br />
        /// a1：低 8 位为职业索引。<br />
        /// a2：低 16 位为 WKSMissionUnit 行号。<br />
        /// a3：该任务的最高评价。<br />
        /// a4：低 8 位为职业内的记录槽号。<br />
        /// 查找所有职业的记录，命中时只更新首个匹配项的评价。未命中时才按 a1 和 a4 插入记录。
        /// </summary>
        SetCosmicMasterMissionRating = 0x0E4C,

        /// <summary>
        /// 设置额外熟练探索任务。<br />
        /// a1：低 8 位为职业索引。<br />
        /// a2：低 16 位为额外熟练探索任务编号。
        /// </summary>
        SetAdditionalCosmicMasterMission = 0x0E4D,

        /// <summary>
        /// 登记宇宙探索制作职业等级。<br />
        /// a1：低 8 位为 ClassJob 行号，限 ClassJobCategory 33 的职业。<br />
        /// a2：低 16 位为等级，最高 100。
        /// </summary>
        SetCosmicCraftingLevel = 0x0E74,

        /// <summary>
        /// 移除宇宙探索制作职业等级。<br />
        /// a1：低 8 位为 ClassJob 行号，清除两个职业槽中的匹配项。
        /// </summary>
        RemoveCosmicCraftingLevel = 0x0E75,

        /// <summary>
        /// 清空宇宙探索制作职业等级缓存。<br />
        /// 清空两个职业槽。
        /// </summary>
        ClearCosmicCraftingLevels = 0x0E76,

        /// <summary>
        /// 播放物品获取提示音。<br />
        /// 通过内容库存模块播放界面音效 18。消息本身不包含物品编号。
        /// </summary>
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
        /// a2：恰为 1 时移除全部对象，忽略其余参数。<br />
        /// a3：筛选模式下的处理数量，由近及远选择对象。<br />
        /// a4：生成组筛选键，组键为 0 的记录也可匹配。<br />
        /// 先播放时间轴 1，再延后回收对象。
        /// </summary>
        RemoveMowingReactionObjects = 0x0EE2,

        /// <summary>
        /// 执行嫩枝大清扫技能交互。<br />
        /// a2：ReactionEventObject 行号，取子行 0，结合 ReactionEventObjectInfo 匹配已激活的处理器。<br />
        /// a3：割草动作的 ActionId，作为交互的第一项参数，其余三项为 0。处理成功后回传交互参数 (a3, 0, 0, 0)，命中结果另行计算。
        /// </summary>
        ExecuteMowingInteraction = 0x0EE3,

        /// <summary>
        /// 更新割草流程和「完成割草」任务条目。<br />
        /// a1：0 请求教学，非零请求直接倒计时。目标为 4，实际进度另行同步。
        /// </summary>
        SetMowingPhase = 0x0EE4,

        /// <summary>
        /// 更新指定小游戏运行状态。<br />
        /// a1：小游戏编号，须与当前控制器匹配。嫩枝大清扫为 1。<br />
        /// a2：完整的 32 位状态值，具体编码待确认。写入后继续分派。暂停和恢复倒计时使用独立标志。
        /// </summary>
        SetMinigameRuntimeState = 0x0EE5,

        /// <summary>
        /// 启用教学时请求暂停割草倒计时。存在待发回执且当前没有对白播放时尝试恢复计时，其他暂停条件仍可生效。<br />
        /// a1：1、2 分别登记两种回执，处理时按顺序将对应值交给命令 3754。两项可同时登记，其他值不新增回执。<br />
        /// 两种回执对应的具体事件待确认。
        /// </summary>
        SetMinigameResultChoice = 0x0EE6,

        /// <summary>
        /// 清除本机状态管理器的第一个视觉槽，不移除状态本身。刷新时可重新生成特效。<br />
        /// a1：清理后原样传给命令 3755，具体含义待确认。
        /// </summary>
        FinishMinigameLocalVisuals = 0x0EE7,

        /// <summary>
        /// 显示嫩枝大清扫成功横幅。<br />
        /// 按当前流程状态显示成功横幅并安排延时收尾，或直接发送结束回执。
        /// </summary>
        MowingSuccess = 0x0EE8,

        /// <summary>
        /// 限制旧战术板的使用与分享。<br />
        /// a1：Unix 秒时间界限，0 解除限制。战术板时间不晚于此值时限制操作，文件夹取所含战术板的最早时间。
        /// </summary>
        SetTacticalBoardRestriction = 0x0EEC,

        /// <summary>
        /// 清除斗兽奇弈入口资料缓存。<br />
        /// 清除事件 721872 的入口资料，供后续重新请求。
        /// </summary>
        RefreshBeastmasterEntry = 0x0FA0,

        /// <summary>战斗状态开关；ToggleAggro 的别名，参数相同。</summary>
        SetBattle = ToggleAggro,

        /// <summary>设置事件状态；DirectorEObjMod 的别名。a1 的低 8 位为事件状态值。</summary>
        SetEventState = DirectorEObjMod,

        /// <summary>设置共享组时间轴状态；EObjSetState 的别名，参数及对象选择规则相同。</summary>
        SetSharedGroupTimelineState = EObjSetState,

        /// <summary>播放共享组动画；EObjAnimation 的别名，a1、a2 的低 16 位分别为动画编号和状态。</summary>
        PlaySharedGroupTimeline = EObjAnimation,

        /// <summary>按绝对朝向击退；KnockBack 的别名，a2 为距离、a3 为时长，均除以 10000。</summary>
        Knockback = KnockBack,
    }
}
