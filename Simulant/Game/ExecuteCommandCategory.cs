namespace Simulant.Game
{
    /// <summary>ExecuteCommand 系列请求的命令类别，对应请求正文的 Category 字段。</summary>
    /// <remarks>
    /// 国服 7.59。普通请求与目标请求共用网络操作码，位置请求使用独立操作码。<br />
    /// a1–a4 依次对应 Param1–Param4。末尾固定为 0 的参数省略。“是否”类参数通常用 1 表示是，0 表示否。位编号从最低位 0 开始。<br />
    /// 目标请求的 TargetId 通常为完整的 GameObjectId.Id，查询姓名和指定战利品获得者时为角色的 ContentId。<br />
    /// EntityId 标识场景中的实体，BaseId 标识其基础数据，ObjectIndex 是对象表中的索引。<br />
    /// 位置请求的 Position 使用客户端 X、Y、Z 坐标（Y 为高度）。<br />
    /// 下坐骑（101）和宠物指令（1800）各有两种请求，参数按对应的请求类型解读。
    /// </remarks>
    public enum ExecuteCommandCategory : uint
    {
        /// <summary>
        /// 普通请求：切换收刀和拔刀状态。<br />
        /// a1: 是否拔刀。<br />
        /// a2: 是否立即切换。<br />
        /// 强制收刀时立即切换。
        /// </summary>
        ToggleWeapon = 1,

        /// <summary>
        /// 普通请求：切换自动攻击状态。<br />
        /// a1: 是否开启自动攻击。<br />
        /// a2: 当前目标的 EntityId。<br />
        /// a3: 是否立即执行。
        /// </summary>
        ToggleAutoAttack = 2,

        /// <summary>
        /// 普通请求：同步当前选中的硬目标。<br />
        /// a1: 目标的 GameObjectId.ObjectId。<br />
        /// a2: a1 的含义，由目标的 GameObjectId.Type 决定。<br />
        /// - 0: 普通实体使用 EntityId（Type = 0），按对象表索引识别的目标使用 ObjectIndex（Type = 2）。<br />
        /// - 1: 使用目标的 BaseId（Type = 1）。<br />
        /// - 2: 使用主人的 EntityId 指定随行宠物（Type = 4）。<br />
        /// 取消选中时，a1 为 0xE0000000，a2 为 0。
        /// </summary>
        SetTarget = 3,

        /// <summary>
        /// 目标请求：同步临时选中的软目标。<br />
        /// 目标: 软目标的完整 GameObjectId.Id，取消选中时为 0xE0000000。<br />
        /// 软目标保持不变一段时间后发送。
        /// </summary>
        SetSoftTarget = 4,

        /// <summary>
        /// 普通请求：发送快捷聊天消息。<br />
        /// a1: 快捷聊天内容编号（QuickChat）。<br />
        /// a2: 消息的第一项数据，如百分比、职业、目标或技能编号。<br />
        /// a3: 消息的补充数据，如技能的剩余冷却时间。
        /// </summary>
        QuickChat = 5,

        /// <summary>
        /// 普通请求：下坐骑。<br />
        /// a1: 下坐骑请求序号。<br />
        /// a2: 是否由事件或坐骑创建等流程触发，主动下坐骑或移动触发时为 0。<br />
        /// <br />
        /// 位置请求：下坐骑并指定落点。<br />
        /// a1: 压缩后的朝向。<br />
        /// a2: 下坐骑请求序号。<br />
        /// a3: 是否由事件或坐骑创建等流程触发。<br />
        /// 位置: 下坐骑后的落点。<br />
        /// 两种请求共用序号，按 1–255 循环。
        /// </summary>
        Dismount = 101,

        /// <summary>
        /// 普通请求：召唤跟随角色的迷你宠物。<br />
        /// a1: 迷你宠物编号（Companion）。<br />
        /// 再次选择已召唤的宠物时改为收回。
        /// </summary>
        SummonCompanion = 102,

        /// <summary>
        /// 普通请求：收回当前召唤的迷你宠物。
        /// </summary>
        DismissCompanion = 103,

        /// <summary>
        /// 普通请求：取消角色身上可自行解除的状态。<br />
        /// a1: 要取消的状态编号（Status）。<br />
        /// a2: 用于取消状态的技能编号，直接取消时为 0。<br />
        /// a3: 状态施加者的 EntityId。<br />
        /// 可从状态栏、/statusoff 命令或技能触发。
        /// </summary>
        StatusOff = 104,

        /// <summary>
        /// 普通请求：中断当前正在咏唱的技能。
        /// </summary>
        CancelCast = 105,

        /// <summary>
        /// 普通请求：搭乘其他玩家的多人坐骑。<br />
        /// a1: 坐骑主人的 EntityId。<br />
        /// a2: 要乘坐的座位索引。
        /// </summary>
        RidePillion = 106,

        /// <summary>
        /// 普通请求：与当前选中的场景装置交互。<br />
        /// a1: 当前目标的 EntityId。
        /// </summary>
        InteractWithBallista = 107,

        /// <summary>
        /// 普通请求：切换区域后核对尚未到达的同乘乘客。<br />
        /// a1: 乘客座位索引（0–6）。<br />
        /// a2: 切区前记录的乘客 EntityId。
        /// </summary>
        CheckMountPassengers = 108,

        /// <summary>
        /// 普通请求：请求收起时尚配饰。<br />
        /// 发送时保留本地配饰数据。
        /// </summary>
        PutAwayFashionAccessory = 109,

        /// <summary>
        /// 普通请求：通知已收起时尚配饰。<br />
        /// 此时角色身上的配饰已移除。
        /// </summary>
        ClearFashionAccessory = 110,

        /// <summary>
        /// 普通请求：自动撑伞或收伞时同步所用的配饰。<br />
        /// a1: 雨伞的配饰编号（Ornament），0 表示收伞。<br />
        /// 两次自动切换至少间隔 3 秒。
        /// </summary>
        UpdateFashionAccessory = 111,

        /// <summary>
        /// 普通请求：更改自动撑伞时使用的雨伞。<br />
        /// a1: 雨伞的配饰编号（Ornament），0 表示取消设置。
        /// </summary>
        SetFashionAccessory = 112,

        /// <summary>
        /// 普通请求：选择复活方式。<br />
        /// a1: 复活方式。<br />
        /// - 5: 接受他人施放的复活技能。<br />
        /// - 8: 返回复活点。<br />
        /// 拒绝复活邀请时使用请求 205。
        /// </summary>
        AcceptRevive = 200,

        /// <summary>
        /// 普通请求：通知服务器角色已完成区域切换。<br />
        /// a1: 切区超时原因，正常完成时为 0。<br />
        /// a2: 区域移动类型（WarpType）。<br />
        /// 等待达到 45 秒时附带仍未完成的切区步骤。
        /// </summary>
        CompleteWarp = 201,

        /// <summary>
        /// 普通请求：传送到指定以太之光。<br />
        /// a1: 目的地以太之光编号（Aetheryte）。<br />
        /// a2: 是否使用传送券。<br />
        /// a3: 同一以太之光下的目的地子索引。
        /// </summary>
        Teleport = 202,

        /// <summary>
        /// 普通请求：答复队友的传送邀请。<br />
        /// a1: 是否拒绝邀请，自动拒绝时也为 1。
        /// </summary>
        RespondToTeleportInvitation = 203,

        /// <summary>
        /// 普通请求：通知传送技能未能发动。
        /// </summary>
        InitiateTeleport = 204,

        /// <summary>
        /// 普通请求：拒绝复活邀请或关闭复活确认窗口。<br />
        /// 接受复活时使用请求 200，复活方式为 5。
        /// </summary>
        DeclineRevive = 205,

        /// <summary>
        /// 普通请求：选择公共区域的分区。<br />
        /// a1: 区域编号（TerritoryType）。<br />
        /// a2: 从 0 开始的分区索引，未选择时为 −1。
        /// </summary>
        SelectAreaInstance = 206,

        /// <summary>
        /// 普通请求：传送到离所选成员最近的据点。<br />
        /// a1: 成员的 ContentId 高 32 位。<br />
        /// a2: 成员的 ContentId 低 32 位。<br />
        /// a3: 成员列表记录的所在地点（Location）。
        /// </summary>
        TeleportToNearestAetheryte = 207,

        /// <summary>
        /// 位置请求：在区域切换完成前报告预计落点。<br />
        /// 位置: 角色身后约 2 米处可到达的落点。<br />
        /// 用于区域移动类型 23。
        /// </summary>
        ReportWarpPosition = 208,

        /// <summary>
        /// 位置请求：通过普通隐形出口。<br />
        /// a1: 出口的场景实例编号。<br />
        /// 位置: 出口记录中的坐标。<br />
        /// 拉拉菲尔族专用出口使用请求 212。
        /// </summary>
        EnterExitRange = 209,

        /// <summary>
        /// 普通请求：从好友列表查询可传送的好友住宅。<br />
        /// a1: 好友的 ContentId 高 32 位。<br />
        /// a2: 好友的 ContentId 低 32 位。
        /// </summary>
        RequestFriendEstateList = 210,

        /// <summary>
        /// 普通请求：传送至好友住宅。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。<br />
        /// a3: 住宅对应的以太之光编号。<br />
        /// a4: 是否使用传送券。
        /// </summary>
        TeleportToFriendEstate = 211,

        /// <summary>
        /// 位置请求：通过拉拉菲尔族专用的隐形出口。<br />
        /// a1: 出口的场景实例编号。<br />
        /// 位置: 出口记录中的坐标。
        /// </summary>
        EnterLalafellExitRange = 212,

        /// <summary>
        /// 普通请求：报告非拉拉菲尔族角色进入种族限定区域。<br />
        /// 角色仍在限制范围内时，每隔约 4 秒再次发送。
        /// </summary>
        CheckLalafellArea = 213,

        /// <summary>
        /// 普通请求：将非拉拉菲尔族角色送回限定区域附近的安全地点。
        /// </summary>
        ReturnFromWarp = 214,

        /// <summary>
        /// 普通请求：查看其他角色或雇员的资料。<br />
        /// a1: 要查看的角色或雇员的 EntityId。<br />
        /// 也用于深层迷宫中的角色资料查询。
        /// </summary>
        ExamineCharacter = 300,

        /// <summary>
        /// 目标请求：设置或移除目标标记。<br />
        /// a1: 标记索引，从 0 开始，对应 Marker 行号减 1。<br />
        /// 目标: 被标记目标的完整 GameObjectId.Id，移除标记时为 0xE0000000。
        /// </summary>
        SetTargetMarker = 301,

        /// <summary>
        /// 普通请求：更换角色称号。<br />
        /// a1: 称号编号。
        /// </summary>
        SetTitle = 302,

        /// <summary>
        /// 普通请求：获取角色已获得的称号列表。<br />
        /// a1: 是否为旧版角色首次请求称号列表。
        /// </summary>
        RequestTitles = 303,

        /// <summary>
        /// 目标请求：查询其他角色的姓名。<br />
        /// 目标: 所查角色的 ContentId。
        /// </summary>
        RequestCharacterName = 305,

        /// <summary>
        /// 普通请求：记录已查看的操作指南。<br />
        /// a1: 操作指南编号（HowTo）。
        /// </summary>
        RecordHowTo = 306,

        /// <summary>
        /// 普通请求：请求播放过场动画。<br />
        /// a1: 过场动画编号（Cutscene）。
        /// </summary>
        PlayCutscene = 307,

        /// <summary>
        /// 普通请求：获取挑战笔记中指定分类的进度。<br />
        /// a1: 挑战笔记分类编号（ContentsNoteCategory）。
        /// </summary>
        RequestChallengeLog = 310,

        /// <summary>
        /// 普通请求：打开萌宠之王排行榜时获取排名。
        /// </summary>
        RequestVerminionRankings = 312,

        /// <summary>
        /// 普通请求：清除全部场地标点。<br />
        /// 移除单个标点使用请求 318。
        /// </summary>
        ClearWaymarks = 313,

        /// <summary>
        /// 普通请求：在事件开始或结束时自动切换镜头模式。<br />
        /// a1: 是否进入事件镜头，事件结束时为 0。<br />
        /// a2: 事件编号。<br />
        /// 仅在启用自动切换镜头时发送。
        /// </summary>
        ToggleEventCamera = 314,

        /// <summary>
        /// 普通请求：设置或互换青魔法技能槽。<br />
        /// a1: 操作类型。<br />
        /// - 0: 将指定技能放入技能槽。<br />
        /// - 1: 交换两个技能槽的内容。<br />
        /// a2: 要设置的技能槽或参与交换的第一个槽位。<br />
        /// a3: 设置时为技能编号，交换时为第二个槽位。<br />
        /// 技能槽索引为 0–23。
        /// </summary>
        SetBlueMageAction = 315,

        /// <summary>
        /// 普通请求：打开跨界传送界面时获取可前往的服务器列表。
        /// </summary>
        RequestWorldVisitList = 316,

        /// <summary>
        /// 普通请求：放置单个场地标点。<br />
        /// a1: 标点索引。<br />
        /// a2: 落点的 X 坐标。<br />
        /// a3: 落点的 Y 坐标（高度）。<br />
        /// a4: 落点的 Z 坐标。<br />
        /// 各坐标以毫米表示，由米数乘 1000 后向零取整。同一标点两次操作至少间隔 500 毫秒。
        /// </summary>
        PlaceWaymark = 317,

        /// <summary>
        /// 普通请求：移除单个场地标点。<br />
        /// a1: 标点索引。
        /// </summary>
        RemoveWaymark = 318,

        /// <summary>
        /// 普通请求：清除木人对自己的仇恨。<br />
        /// a1: 木人的 EntityId。
        /// </summary>
        ResetStrikingDummy = 319,

        /// <summary>
        /// 普通请求：设置雇员在市场上出售道具的价格。<br />
        /// a1: 雇员的上架槽位。<br />
        /// a2: 出售价格（金币）。
        /// </summary>
        SetRetainerSalePrice = 400,

        /// <summary>
        /// 普通请求：更新讨伐笔记指定等级的标记。<br />
        /// a1: 讨伐笔记的分类索引。<br />
        /// a2: 等级索引（0–4）。<br />
        /// a3: 是否设置标记。<br />
        /// 离开界面时清除此标记。
        /// </summary>
        MarkHuntingLogRank = 401,

        /// <summary>
        /// 普通请求：打开旧版道具保管界面时获取保管列表。
        /// </summary>
        RequestLegacyItems = 402,

        /// <summary>
        /// 普通请求：取回旧版保管道具。<br />
        /// a1: 道具在保管容器（InventoryType.Reclaim）中的槽位。
        /// </summary>
        RetrieveLegacyItem = 403,

        /// <summary>
        /// 普通请求：刷新部队储物柜的指定分页。<br />
        /// a1: 要刷新的容器类型（InventoryType）。<br />
        /// - FreeCompanyPage1–FreeCompanyPage5: 道具第 1 至第 5 页。<br />
        /// - FreeCompanyGil: 金币。<br />
        /// - FreeCompanyCrystals: 水晶。
        /// </summary>
        RefreshCompanyChest = 404,

        /// <summary>
        /// 普通请求：在移动部队储物柜物品前同步相关容器。<br />
        /// a1: 第一个容器的类型（InventoryType）。<br />
        /// a2: 第二个容器的类型，仅涉及一个容器时为 0。<br />
        /// 由 ActorControl 0x175 触发时只指定第一个容器。
        /// </summary>
        PrepareCompanyChestOperation = 405,

        /// <summary>
        /// 普通请求：通知部队储物柜操作已中止。<br />
        /// a1: 操作涉及的第一个容器类型。<br />
        /// a2: 第二个容器类型，无第二个容器时为 0。<br />
        /// 金币操作失败时只指定部队金币容器（InventoryType.FreeCompanyGil）。
        /// </summary>
        ResyncCompanyChest = 406,

        /// <summary>
        /// 普通请求：开始准备自行镶嵌魔晶石。<br />
        /// a1: 待镶嵌装备的物品编号。
        /// </summary>
        PrepareMateriaMeld = 407,

        /// <summary>
        /// 普通请求：通知本机角色已完成镶嵌动作演出。
        /// </summary>
        ConfirmMateriaMeld = 408,

        /// <summary>
        /// 普通请求：取消镶嵌准备。<br />
        /// 主动取消或提交前检查失败时发送。
        /// </summary>
        ExitMateriaMeld = 409,

        /// <summary>
        /// 普通请求：接受其他玩家的魔晶石镶嵌委托。<br />
        /// a1: 委托装备的基础物品编号。
        /// </summary>
        AcceptMateriaMeldRequest = 410,

        /// <summary>
        /// 普通请求：中止魔晶石镶嵌委托。<br />
        /// a1: 是否由委托方撤回，接收方拒绝时为 0。<br />
        /// a2: 是否因黑名单检查未通过而中止。
        /// </summary>
        CancelMateriaMeldRequest = 411,

        /// <summary>
        /// 普通请求：向其他玩家发起魔晶石镶嵌委托。<br />
        /// a1: 受托玩家的 EntityId。<br />
        /// 双方距离不得超过 5 米。
        /// </summary>
        RequestMateriaMeld = 412,

        /// <summary>
        /// 普通请求：为单件装备添加或移除部队队徽。<br />
        /// a1: 装备所在的容器类型。<br />
        /// a2: 装备槽位。<br />
        /// a3: 是否添加队徽，0 表示移除。
        /// </summary>
        ApplyCompanyCrest = 414,

        /// <summary>
        /// 普通请求：批量更改身上已穿戴装备的部队队徽。<br />
        /// a1: 是否添加队徽，0 表示移除。
        /// </summary>
        ApplyEquippedCompanyCrests = 415,

        /// <summary>
        /// 普通请求：批量更改兵装库或物品栏中装备的部队队徽。<br />
        /// a1: 操作范围。<br />
        /// - 5: 物品栏。<br />
        /// - 6: 兵装库。<br />
        /// a2: 是否添加队徽，0 表示移除。
        /// </summary>
        UpdateCompanyCrests = 416,

        /// <summary>
        /// 普通请求：因职业条件不满足而取消魔晶石镶嵌委托。
        /// </summary>
        CancelInvalidMateriaMeld = 418,

        /// <summary>
        /// 普通请求：库存操作异常后重新核对物品槽位。<br />
        /// a1: 需要核对的来源或目标容器类型。<br />
        /// a2: 需要核对的槽位。
        /// </summary>
        ResyncInventorySlot = 419,

        /// <summary>
        /// 普通请求：将个人金币存入部队储物柜。<br />
        /// a1: 存入的金币数量。
        /// </summary>
        RefreshGil = 420,

        /// <summary>
        /// 普通请求：从部队储物柜提取金币。<br />
        /// a1: 提取的金币数量。
        /// </summary>
        RefreshCompanyGil = 421,

        /// <summary>
        /// 普通请求：打开部队储物柜履历时获取操作记录。
        /// </summary>
        RequestCompanyChestHistory = 422,

        /// <summary>
        /// 普通请求：获取收藏柜第一部分的收藏记录。<br />
        /// 覆盖 Cabinet 行号 0–1047，通常同时发送请求 427 获取其余记录。
        /// </summary>
        RequestArmoire = 423,

        /// <summary>
        /// 普通请求：将装备存入收藏柜。<br />
        /// a1: 所选装备的收藏柜条目编号（Cabinet）。<br />
        /// 由 ActorControl 0x0201 更新收藏状态。
        /// </summary>
        StoreArmoireItem = 424,

        /// <summary>
        /// 普通请求：从收藏柜取出装备。<br />
        /// a1: 所选装备的收藏柜条目编号（Cabinet）。
        /// </summary>
        RetrieveArmoireItem = 425,

        /// <summary>
        /// 普通请求：使用收藏柜中的装备外观进行投影。<br />
        /// a1: 提供外观的收藏条目编号（Cabinet）。<br />
        /// a2: 接受投影的装备所在的容器类型。<br />
        /// a3: 接受投影的装备槽位。
        /// </summary>
        GlamourFromArmoire = 426,

        /// <summary>
        /// 普通请求：获取收藏柜第二部分的收藏记录。<br />
        /// 覆盖 Cabinet 行号 1048–5047，与第一部分分别记录加载进度。
        /// </summary>
        RequestExtendedArmoire = 427,

        /// <summary>
        /// 普通请求：领取狩猎通缉令。<br />
        /// a1: 通缉令种类索引（0–21）。<br />
        /// a2: 该种类当前可领取的通缉令编号。<br />
        /// 已持有同类其他通缉令时需先确认替换。
        /// </summary>
        AcceptHuntBill = 428,

        /// <summary>
        /// 普通请求：丢弃狩猎通缉令。<br />
        /// a1: 通缉令种类索引（0–21）。<br />
        /// a2: 该种类当前可领取的通缉令编号。
        /// </summary>
        DiscardHuntBill = 429,

        /// <summary>
        /// 普通请求：取回住宅保管品。<br />
        /// a1: 住宅类型。<br />
        /// - 0: 部队房屋。<br />
        /// - 1: 个人房间。<br />
        /// - 2: 个人房屋。<br />
        /// a2: 物品在保管容器中的槽位，从 0 开始。
        /// </summary>
        RetrieveHousingItem = 431,

        /// <summary>
        /// 普通请求：从装备中精制魔晶石。<br />
        /// a1: 装备所在的容器类型。<br />
        /// a2: 装备槽位。
        /// </summary>
        ExtractMateria = 437,

        /// <summary>
        /// 普通请求：将一件物品的外观投影到另一件装备上。<br />
        /// a1: 接受投影的装备所在的容器类型。<br />
        /// a2: 接受投影的装备槽位。<br />
        /// a3: 提供外观的物品所在的容器类型。<br />
        /// a4: 提供外观的物品槽位。
        /// </summary>
        ApplyGlamour = 438,

        /// <summary>
        /// 普通请求：解除装备投影。<br />
        /// a1: 装备所在的容器类型。<br />
        /// a2: 装备槽位。
        /// </summary>
        RemoveGlamour = 439,

        /// <summary>
        /// 普通请求：将魔晶石嵌写到古武卷轴上。<br />
        /// a1: 卷轴的基础物品编号。<br />
        /// a2: 魔晶石的物品编号。
        /// </summary>
        InfuseSphereScroll = 440,

        /// <summary>
        /// 普通请求：确认职业变更后的装备更新结果。<br />
        /// a1: 是否已解除角色的操作占用状态。
        /// </summary>
        UpdateJobEquipment = 441,

        /// <summary>
        /// 普通请求：降低优质道具或收藏品的品质。<br />
        /// a1: 道具所在的容器类型。<br />
        /// a2: 道具原来的槽位。
        /// </summary>
        LowerItemQuality = 442,

        /// <summary>
        /// 普通请求：请求付费镶嵌魔晶石。<br />
        /// a1: 装备所在的容器类型。<br />
        /// a2: 装备槽位。<br />
        /// a3: 魔晶石所在的容器类型。<br />
        /// a4: 魔晶石槽位。
        /// </summary>
        MeldMateriaForGil = 443,

        /// <summary>
        /// 普通请求：刷新陆行鸟鞍囊和额外鞍囊的物品列表。
        /// </summary>
        RefreshSaddlebag = 444,

        /// <summary>
        /// 普通请求：刷新多玛重建的买回物品容器。
        /// </summary>
        RefreshDomanBuyback = 445,

        /// <summary>
        /// 普通请求：打开多玛重建的买回界面时获取物品列表。
        /// </summary>
        RequestDomanBuyback = 446,

        /// <summary>
        /// 普通请求：报告库存操作队列异常。<br />
        /// a1: 发生异常的库存操作编号。<br />
        /// a2: 原库存请求的种类。
        /// </summary>
        AcknowledgeInventoryError = 449,

        /// <summary>
        /// 普通请求：向其他玩家发起修理委托。<br />
        /// a1: 受托玩家的 EntityId。
        /// </summary>
        RequestRepair = 450,

        /// <summary>
        /// 普通请求：提交修理委托的装备和报酬。<br />
        /// a1: 受托玩家的 EntityId。<br />
        /// a2: 待修装备的选择掩码，每一位对应一个装备槽。<br />
        /// a3: 支付给修理方的金币数量。<br />
        /// 修理方确认时会检查收取报酬后是否超过金币上限。
        /// </summary>
        SubmitRepairRequest = 451,

        /// <summary>
        /// 普通请求：通知修理方准备开始修理。<br />
        /// 双方距离不超过 5 米时发送，随后尝试发动修理动作。
        /// </summary>
        BeginRequestedRepair = 452,

        /// <summary>
        /// 普通请求：中止修理委托。<br />
        /// a1: 是否由服务器通知关闭委托窗口，主动取消或超出距离时为 0。
        /// </summary>
        CancelRepairRequest = 453,

        /// <summary>
        /// 普通请求：通知受托修理动作已成功发动。<br />
        /// 仅在请求 452 后成功发动修理动作时发送。
        /// </summary>
        ConfirmRepairAction = 454,

        /// <summary>
        /// 普通请求：更换或卸下面饰。<br />
        /// a1: 面饰槽位（0 或 1）。<br />
        /// a2: 面饰编号（Glasses），0 表示卸下。<br />
        /// 再次选择同款面饰也会卸下。
        /// </summary>
        SetFacewear = 455,

        /// <summary>
        /// 目标请求：面向指定对象执行情感动作。<br />
        /// a1: 实际播放的情感动作编号（Emote）。<br />
        /// a2: 固定为 0。<br />
        /// a3: 动作选项，可同时设置多位。<br />
        /// - bit0: 不显示聊天日志。<br />
        /// - bit1: 跳过情感动作的动画，仍可处理姿势与日志。<br />
        /// - bit3: 跳过初始坐下动作。<br />
        /// 目标: 情感动作目标的完整 GameObjectId.Id，可不指定目标。
        /// </summary>
        TargetedEmote = 500,

        /// <summary>
        /// 位置请求：在当前位置坐下、起身或睡觉。<br />
        /// a1: 实际播放的情感动作编号（50、51 或 88）。<br />
        /// a2: 固定为 0。<br />
        /// a3: 动作选项，可同时设置多位。<br />
        /// - bit0: 不显示聊天日志。<br />
        /// - bit1: 跳过情感动作的动画，仍可处理姿势与日志。<br />
        /// - bit3: 跳过初始坐下动作。<br />
        /// a4: 压缩后的角色朝向。<br />
        /// 位置: 执行动作时的角色坐标。
        /// </summary>
        LocationEmote = 501,

        /// <summary>
        /// 普通请求：中断正在播放的情感动作。
        /// </summary>
        InterruptEmote = 502,

        /// <summary>
        /// 普通请求：在原地结束情感动作。<br />
        /// 坐标改变或有其他动作接替时改用位置请求 504。
        /// </summary>
        EndEmote = 503,

        /// <summary>
        /// 位置请求：结束情感动作并报告当前位置。<br />
        /// a1: 固定为 0。<br />
        /// a2: 压缩后的角色朝向。<br />
        /// 位置: 动作结束时的角色坐标。<br />
        /// 坐标改变或有其他动作接替时发送。
        /// </summary>
        EndEmoteAtPosition = 504,

        /// <summary>
        /// 普通请求：更换当前类别的待机姿势。<br />
        /// a1: 姿势类别（PoseKind）。<br />
        /// a2: 该类别下的姿势索引。<br />
        /// 主动切换时先发送请求 506，再发送本请求。
        /// </summary>
        ChangePose = 505,

        /// <summary>
        /// 普通请求：进入指定的待机姿势。<br />
        /// a1: 姿势类别（PoseKind）。<br />
        /// a2: 该类别下的姿势索引。
        /// </summary>
        EnterPose = 506,

        /// <summary>
        /// 普通请求：退出当前待机姿势。
        /// </summary>
        ExitPose = 507,

        /// <summary>
        /// 普通请求：确认机关触发的跳跃。<br />
        /// a1: 跳跃确认序号，原样返回 ActorControl 0x00DC 的 a4。<br />
        /// 遇到优先级更高的移动时，客户端可能直接确认。
        /// </summary>
        ConfirmGimmickJump = 602,

        /// <summary>
        /// 位置请求：开始受控移动。<br />
        /// a1: 压缩后的朝向。<br />
        /// a2: 移动轨迹编号（ActionTimelineMove）。<br />
        /// a3: 动作时间轴编号（ActionTimeline）。<br />
        /// 位置: 角色当前位置或指定的落点。
        /// </summary>
        StartForcedMovement = 603,

        /// <summary>
        /// 普通请求：通知本机角色的动作位移已中断。
        /// </summary>
        InterruptActionMovement = 604,

        /// <summary>
        /// 普通请求：同步角色的位置和朝向。<br />
        /// a1: X 坐标（米）。<br />
        /// a2: Y 坐标（高度，米）。<br />
        /// a3: Z 坐标（米）。<br />
        /// a4: 朝向（弧度）。<br />
        /// 四项均为单精度浮点数，朝向不压缩。
        /// </summary>
        ReportPosition = 605,

        /// <summary>
        /// 普通请求：确认已处理角色的移动路线和位置。<br />
        /// a1：本次移动路线通知的序号，原样返回。<br />
        /// 跳过位置更新时也可能回执，不能据此判断已到达终点。
        /// </summary>
        AcknowledgeRoute = 606,

        /// <summary>
        /// 位置请求：上浮时报告预计落点。<br />
        /// a1: 压缩后的朝向。<br />
        /// a2: 是否采用骑乘飞行时修正过的落点。<br />
        /// 位置: 本次上浮的预计落点。
        /// </summary>
        Surface = 607,

        /// <summary>
        /// 普通请求：通知角色开始游泳。
        /// </summary>
        StartSwimming = 608,

        /// <summary>
        /// 普通请求：通知角色结束游泳。
        /// </summary>
        StopSwimming = 609,

        /// <summary>
        /// 位置请求：按场景要求切换潜水状态。<br />
        /// a1: 是否应处于潜水状态。<br />
        /// 位置: 本机角色的当前位置。<br />
        /// 场景要求与角色当前状态不同时发送。
        /// </summary>
        CorrectDivingState = 610,

        /// <summary>
        /// 普通请求：确认带动作演出的传送。<br />
        /// a1: 传送确认序号，原样返回 ActorControl 0x00F1 的 a4。<br />
        /// 遇到优先级更高的移动时，客户端可能直接确认。
        /// </summary>
        ConfirmActionWarp = 611,

        /// <summary>
        /// 普通请求：同步所在区域的骑乘限制。<br />
        /// a1: 是否禁止骑乘，飞行时为 0。<br />
        /// 环境要求与角色的禁止骑乘状态不一致时发送，之后每隔 5 秒重新检查。
        /// </summary>
        SetMountRestriction = 612,

        /// <summary>
        /// 普通请求：确认向指定地点的受控移动。<br />
        /// a1: 移动确认序号，原样返回 ActorControl 0x00F2 的 a3。<br />
        /// 移动被更高优先级的动作阻止时也可直接确认。
        /// </summary>
        ConfirmMoveToPoint = 613,

        /// <summary>
        /// 普通请求：请求潜水或上浮。<br />
        /// a1: 是否上浮，0 表示潜水。
        /// </summary>
        ChangeDivingState = 614,

        /// <summary>
        /// 普通请求：设置角色的附加移动速度。<br />
        /// a1: X 方向速度。<br />
        /// a2: Y 方向速度（垂直方向）。<br />
        /// a3: Z 方向速度。<br />
        /// 三个分量均为单精度浮点数，全为 0 时关闭。实际移动只叠加水平速度。
        /// </summary>
        UpdateMovementSpeed = 615,

        /// <summary>
        /// 普通请求：通知本机角色开始起飞。
        /// </summary>
        TakeOff = 616,

        /// <summary>
        /// 普通请求：开始或结束制作。<br />
        /// a1: 制作方式。<br />
        /// - 0、3: 普通制作。<br />
        /// - 1、4: 简易制作。<br />
        /// - 2、5: 制作练习。<br />
        /// - 6: 结束制作。<br />
        /// a2: 配方编号（Recipe），结束制作时为 0。<br />
        /// a3: 简易制作时为制作次数（1–99），练习时为初始品质。<br />
        /// a4：简易制作时表示是否全部制成普通品质。练习时，2 表示状态固定为通常，0 表示不固定。<br />
        /// 角色已处于制作模式时，开始制作使用 3、4、5。
        /// </summary>
        Craft = 700,

        /// <summary>
        /// 普通请求：执行垂钓动作或更改垂钓设置。<br />
        /// a1: 垂钓操作。<br />
        /// - 0: 抛竿。<br />
        /// - 1: 中断垂钓。<br />
        /// - 2: 提钩。<br />
        /// - 3: 以小钓大。<br />
        /// - 4: 选择普通鱼饵。<br />
        /// - 5: 垂钓时切换坐姿。<br />
        /// - 6: 垂钓之光。<br />
        /// - 7: 放生。<br />
        /// - 9: 撒饵。<br />
        /// - 10: 强力提钩。<br />
        /// - 11: 精准提钩。<br />
        /// - 12: 鱼眼。<br />
        /// - 13: 耐心。<br />
        /// - 14: 耐心 II。<br />
        /// - 15: 以小钓大 II。<br />
        /// - 16: 双重提钩。<br />
        /// - 17: 打开放生列表。<br />
        /// - 18: 保存放生列表。<br />
        /// - 19: 熟练渔技。<br />
        /// - 20: 大鱼猎手。<br />
        /// - 21: 三重提钩。<br />
        /// - 22: 雄心之饵。<br />
        /// - 23: 谦逊之饵。<br />
        /// - 24: 熟练妙招。<br />
        /// - 25: 选择游动饵。<br />
        /// - 26: 大鱼的知识。<br />
        /// - 27: 歇竿。<br />
        /// - 28：华丽提钩（动作 41278，复唱 60 秒）。<br />
        /// - 29：华丽提钩（动作 42068），用于超难任务“调查当地植物鱼的生态系统”。<br />
        /// - 30: 垂钓时进入集体动作模式。<br />
        /// - 31: 加钩。<br />
        /// a2: 随垂钓操作变化的参数。<br />
        /// - 选饵: 所选普通鱼饵的编号。<br />
        /// - 保存放生列表：第 0–9 位为一般尺寸，第 10–19 位为大尺寸，按钓场原始鱼种顺序排列。<br />
        /// - 选择游动饵: 从 0 开始的鱼饵槽位。<br />
        /// a3：选饵方式。0 手动选择，1 自动选择列表中的第一种鱼饵。
        /// </summary>
        Fish = 701,

        /// <summary>
        /// 普通请求：在钓鱼图鉴中查看已捕获的鱼。<br />
        /// a1: 鱼类图鉴编号（FishParameter），与道具编号不同。<br />
        /// 图鉴忙碌时暂存选择并稍后重试。
        /// </summary>
        UpdateFishingLog = 702,

        /// <summary>
        /// 普通请求：在刺鱼图鉴中查看已捕获的鱼。<br />
        /// a1: 刺鱼图鉴编号（SpearfishingItem），保留从 20000 起算的图鉴编号。
        /// </summary>
        UpdateSpearfishingLog = 703,

        /// <summary>
        /// 普通请求：更改任务在任务日志中的显示方式。<br />
        /// a1: 任务类别。<br />
        /// - 1: 普通任务。<br />
        /// - 2: 理符任务。<br />
        /// a2: 任务在对应类别的已接任务列表中的槽位，从 0 开始。<br />
        /// a3: 新的显示方式。<br />
        /// - 0: 普通。<br />
        /// - 1: 优先显示。<br />
        /// - 2: 隐藏。<br />
        /// 重玩任务时不提交普通任务的显示变更。
        /// </summary>
        CycleJournalSelection = 704,

        /// <summary>
        /// 普通请求：保存任务日志中选中的条目。<br />
        /// a1: 条目类型。<br />
        /// - 1: 普通任务（Quest）。<br />
        /// - 2: 理符任务（Leve）。<br />
        /// - 3: 旧版任务（LegacyQuest）。<br />
        /// - 4: 副本任务（ContentFinderCondition）。<br />
        /// a2: 对应类型的条目编号（16 位）。
        /// </summary>
        SaveJournalSelection = 705,

        /// <summary>
        /// 普通请求：通知采集点初始化完成。<br />
        /// a1: 采集点编号（GatheringPoint），与采集点基础资料编号不同。
        /// </summary>
        InitializeGatheringPoint = 706,

        /// <summary>
        /// 普通请求：将采集手册中的一个等级段标为已读。<br />
        /// a1: 采集方式。<br />
        /// - 0: 采掘。<br />
        /// - 1: 碎石。<br />
        /// - 2: 采伐。<br />
        /// - 3: 割草。<br />
        /// a2: 等级段索引，0 对应 1–5 级，此后每 5 级一段。<br />
        /// 仅对已开放且未读的等级段发送。
        /// </summary>
        MarkGatheringLogRead = 708,

        /// <summary>
        /// 普通请求：将制作手册中的一个等级段标为已读。<br />
        /// a1: 制作职业索引（CraftType，0–7）。<br />
        /// a2: 等级段索引，0 对应 1–5 级，此后每 5 级一段。<br />
        /// 仅对未读的普通等级段发送。
        /// </summary>
        MarkCraftingLogRead = 711,

        /// <summary>
        /// 普通请求：停止当前制作。<br />
        /// 未完成计划次数时会显示中止制作提示。
        /// </summary>
        StopCrafting = 712,

        /// <summary>
        /// 普通请求：在刺鱼过程中使用技能。<br />
        /// a1: 采集点编号（GatheringPoint）。<br />
        /// a2: 使用的技能编号。<br />
        /// a3: 当前连续刺中次数。<br />
        /// 使用刺鱼或电水流前，先通过请求 715 报告鱼影时间。
        /// </summary>
        Spearfish = 713,

        /// <summary>
        /// 普通请求：通知指定鱼影的出现时间已结束。<br />
        /// a1: 采集点编号。<br />
        /// a2: 消失的鱼影槽位（0–2）。
        /// </summary>
        ExpireSpearfishingShadow = 714,

        /// <summary>
        /// 普通请求：报告三个鱼影各自出现了多久。<br />
        /// a1: 采集点编号。<br />
        /// a2: 第一个鱼影已出现的毫秒数。<br />
        /// a3: 第二个鱼影已出现的毫秒数。<br />
        /// a4: 第三个鱼影已出现的毫秒数。<br />
        /// 没有鱼影的槽位填 0。
        /// </summary>
        UpdateSpearfishingTimer = 715,

        /// <summary>
        /// 普通请求：确认刺鱼计数已更新。<br />
        /// a1: 采集点编号。<br />
        /// 有动作正在执行时，等刺鱼或电水流结束后再发送。
        /// </summary>
        ConfirmSpearfishingState = 716,

        /// <summary>
        /// 普通请求：报告刺鱼对三个鱼影的判定结果。<br />
        /// a1: 采集点编号。<br />
        /// a2: 第一个鱼影的判定结果。<br />
        /// a3: 第二个鱼影的判定结果。<br />
        /// a4: 第三个鱼影的判定结果。<br />
        /// 三个结果使用相同的取值。<br />
        /// - 0: 命中。<br />
        /// - 1: 全屏判定未覆盖该鱼影。<br />
        /// - 2: 保留该鱼影。<br />
        /// 普通刺鱼未命中时使用结果 2。
        /// </summary>
        ResolveSpearfishing = 717,

        /// <summary>
        /// 普通请求：通知刺鱼警惕度开始计时。<br />
        /// a1: 采集点编号。<br />
        /// 在进入计时阶段时发送，打开刺鱼界面时不发送。
        /// </summary>
        StartSpearfishingWariness = 718,

        /// <summary>
        /// 普通请求：放弃普通任务。<br />
        /// a1: 任务编号（Quest）。
        /// </summary>
        AbandonQuest = 800,

        /// <summary>
        /// 普通请求：报告事件控制器的初始化结果。<br />
        /// a1: 初始化结果。<br />
        /// - 0: 初始化完成。<br />
        /// - 1: 同一实例已存在。<br />
        /// - 2: 无法创建实例。<br />
        /// - 4: 初始化检查失败且未指定脚本。<br />
        /// - 5: 脚本加载或回调执行失败。
        /// </summary>
        InitializeEventHandler = 801,

        /// <summary>
        /// 普通请求：放弃理符任务。<br />
        /// a1: 理符编号（Leve）。
        /// </summary>
        AbandonQuestType2 = 802,

        /// <summary>
        /// 普通请求：重新挑战已接取的理符任务。<br />
        /// a1: 理符编号（Leve）。
        /// </summary>
        RetryLeve = 803,

        /// <summary>
        /// 普通请求：开始理符任务。<br />
        /// a1: 理符编号。<br />
        /// a2: 在基础难度上增加的等级数。
        /// </summary>
        StartLeve = 804,

        /// <summary>
        /// 普通请求：中止正在进行的理符任务。<br />
        /// a1: 理符编号。
        /// </summary>
        CancelLeve = 805,

        /// <summary>
        /// 普通请求：降低正在进行的理符任务难度。<br />
        /// a1: 理符编号。<br />
        /// a2: 新的难度等级。<br />
        /// 与当前难度相同时不提交，不能通过此请求调高难度。
        /// </summary>
        LowerLeveDifficulty = 806,

        /// <summary>
        /// 普通请求：向指定事件处理器提交操作。<br />
        /// a1: 事件编号（EventHandler.Info.EventId）。<br />
        /// a2: 该事件处理器定义的操作编号。<br />
        /// a3: 操作的第一项附加参数。<br />
        /// a4: 操作的第二项附加参数。<br />
        /// 例如确认传送至封锁区域或等待时间到期时，操作编号为 0x80000003，两个附加参数均为 0。
        /// </summary>
        EventHandlerCommand = 808,

        /// <summary>
        /// 普通请求：确认触发临危受命。<br />
        /// a1: 临危受命编号（Fate）。<br />
        /// a2: 交互对象的 EntityId。
        /// </summary>
        ConfirmFate = 809,

        /// <summary>
        /// 普通请求：获取指定临危受命的资料。<br />
        /// a1: 临危受命编号。
        /// </summary>
        RequestFateData = 810,

        /// <summary>
        /// 普通请求：通知角色进入临危受命范围。<br />
        /// a1: 临危受命编号。<br />
        /// 角色的水平位置和高度均在范围内时发送一次。
        /// </summary>
        EnterFateRange = 812,

        /// <summary>
        /// 普通请求：切换临危受命的等级同步。<br />
        /// a1: 临危受命编号。<br />
        /// a2: 是否开启等级同步。
        /// </summary>
        SyncFateLevel = 813,

        /// <summary>
        /// 普通请求：报告临危受命中对象的可选中状态发生变化。<br />
        /// a1: 可选中状态发生变化的对象的 EntityId。
        /// </summary>
        UpdateFateObject = 814,

        /// <summary>
        /// 目标请求：与事件列表中选中的对象交互。<br />
        /// a1: 负责此次交互的事件编号（EventHandler.Info.EventId）。<br />
        /// 目标: 交互对象的完整 GameObjectId.Id。
        /// </summary>
        SelectEvent = 815,

        /// <summary>
        /// 普通请求：通知区域传送已完成。
        /// </summary>
        CompleteEventWarp = 816,

        /// <summary>
        /// 普通请求：保存元灵武器任务中选择的性别。<br />
        /// a1: 各职业的性别选择掩码，每个相关职业占一位。<br />
        /// 每次提交所有职业的选择结果。
        /// </summary>
        SaveAnimaWeaponQuestGender = 817,

        /// <summary>
        /// 普通请求：保存节日任务的进度标志。<br />
        /// a1: 节日编号。<br />
        /// a2: 要更新的标志位索引（0–15）。<br />
        /// a3: 是否设置该标志。<br />
        /// 仅当节日编号与角色记录一致且标志发生变化时发送。
        /// </summary>
        SaveFestivalQuestWorkFlag = 818,

        /// <summary>
        /// 普通请求：离开当前副本。<br />
        /// a1: 是否强制离开，从普通界面退出时为 0。
        /// </summary>
        LeaveDuty = 819,

        /// <summary>
        /// 普通请求：响应服务器的时区查询。<br />
        /// a1: 本地时区偏移量（分钟）加 1440。<br />
        /// a2: 服务器下发的原始时间戳（Unix 秒）。<br />
        /// a3: 原样返回时区查询（ActorControl 0x00BB）的 a2，具体含义待确认。<br />
        /// a4: 原样返回该消息的 a3，具体含义待确认。<br />
        /// 计算偏移量时先扣除夏令时，按 15 分钟向远离 0 的方向取整，再补回夏令时。
        /// </summary>
        ReportTimeZone = 820,

        /// <summary>
        /// 普通请求：报告提交任务时尚未选定可选奖励。<br />
        /// a1: 任务编号。<br />
        /// a2: 任务界面中的奖励选择值。
        /// </summary>
        ReportQuestRewardFailure = 821,

        /// <summary>
        /// 普通请求：取消任务战斗的排队申请。<br />
        /// a1: 发起排队的任务事件处理器编号。
        /// </summary>
        CancelQuestBattleQueue = 822,

        /// <summary>
        /// 普通请求：确认进入任务战斗并选择难度。<br />
        /// a1: 战斗难度。<br />
        /// - 0: 通常。<br />
        /// - 1: 简单。<br />
        /// - 2: 非常简单。<br />
        /// a2: 是否从中途继续，重新挑战或没有续战选项时为 0。<br />
        /// 普通确认窗口弹出前也可能先发送默认选择。
        /// </summary>
        ConfirmQuestBattle = 823,

        /// <summary>
        /// 普通请求：开始或中断昔日重现的章节回顾。<br />
        /// a1: 要回顾的章节编号（QuestRedoChapter），0 表示中断当前章节。
        /// </summary>
        StartNewGamePlus = 824,

        /// <summary>
        /// 普通请求：继续昔日重现中上次中断的章节。
        /// </summary>
        ResumeNewGamePlus = 825,

        /// <summary>
        /// 普通请求：删除昔日重现的中断存档。
        /// </summary>
        DeleteNewGamePlusSave = 826,

        /// <summary>
        /// 普通请求：在昔日重现重建章节状态后同步回顾进度。
        /// </summary>
        RestoreNewGamePlusChapter = 827,

        /// <summary>
        /// 普通请求：申请参加或退出联合工程。<br />
        /// a1: 联合工程对应的临危受命编号。<br />
        /// a2: 是否参加联合工程。<br />
        /// 普通临危受命的等级同步使用请求 813。
        /// </summary>
        SetConcertedWorksParticipation = 828,

        /// <summary>
        /// 普通请求：同步距离最近且满足条件的临危受命。<br />
        /// a1: 临危受命编号，附近没有符合条件的目标时为 0。<br />
        /// 每 5 秒检查一次水平距离小于 500 米的目标，仅在结果变化时发送。
        /// </summary>
        ReportNearestFate = 829,

        /// <summary>
        /// 普通请求：通知事件状态需要更新。<br />
        /// 库存变化或解锁标志更新可触发。距上次处理超过 2 秒且未在区域传送时发送。
        /// </summary>
        NotifyEventState = 830,

        /// <summary>
        /// 普通请求：通知过场动画已加载就绪，即将开始播放。<br />
        /// a1: 过场动画编号（PlayCutSceneTask.CutsceneId）。
        /// </summary>
        ConfirmCutsceneLoaded = 831,

        /// <summary>
        /// 普通请求：报告当前过场动画的播放状态。<br />
        /// a1: 当前过场动画编号（Cutscene）。
        /// </summary>
        ReportCutsceneState = 832,

        /// <summary>
        /// 普通请求：请求显示尚未解锁的事件教程。<br />
        /// a1: 事件编号（EventHandler.Info.EventId）。<br />
        /// a2: 教程编号（EventTutorial）。
        /// </summary>
        RequestTutorial = 833,

        /// <summary>
        /// 普通请求：查询指定成就的完成进度。<br />
        /// a1: 成就编号。
        /// </summary>
        RequestAchievementProgress = 1000,

        /// <summary>
        /// 普通请求：获取已完成的成就列表。
        /// </summary>
        RequestCompletedAchievements = 1001,

        /// <summary>
        /// 普通请求：查询即将完成的成就。<br />
        /// a1: 要查询的分组，可同时选择两组。<br />
        /// - 1: 第一组。<br />
        /// - 2: 第二组。<br />
        /// - 3: 两组一起查询。
        /// </summary>
        RequestNearlyCompleteAchievements = 1002,

        /// <summary>
        /// 普通请求：答复 ActorControl 0x0384。<br />
        /// a1: 原样返回该消息的 a1，具体业务含义待确认。
        /// </summary>
        AcknowledgeActorControl0384 = 1003,

        /// <summary>
        /// 普通请求：查询临危受命进度界面的指定分页。<br />
        /// a1: 分页索引。
        /// </summary>
        RequestFateProgress = 1009,

        /// <summary>
        /// 普通请求：打开成就窗口时获取初始资料。<br />
        /// 即使从指定成就打开窗口，也不传入该成就编号。
        /// </summary>
        InitializeAchievements = 1010,

        /// <summary>
        /// 普通请求：在招募界面核查尚未确认完成的成就。<br />
        /// a1: 需要核查的成就编号。
        /// </summary>
        CheckRecruitmentAchievement = 1011,

        /// <summary>
        /// 普通请求：查询当前地块可用的建房预设。<br />
        /// a1: 要建造房屋的地块索引。<br />
        /// 地块已有房屋时不提交。
        /// </summary>
        RequestHousePreset = 1100,

        /// <summary>
        /// 普通请求：开始编辑住宅外装。<br />
        /// a1: 房屋所在的地块索引。<br />
        /// 先通过请求 1110 获取现有外装。
        /// </summary>
        EditHouseExterior = 1101,

        /// <summary>
        /// 普通请求：开始编辑住宅内装。<br />
        /// 先通过请求 1111 获取现有内装。
        /// </summary>
        EditHouseInterior = 1102,

        /// <summary>
        /// 普通请求：检查能否拆除房屋并请求确认。<br />
        /// a1: 要拆除房屋的地块索引。<br />
        /// 确认后通过请求 1109 执行拆除。
        /// </summary>
        RequestHouseDemolition = 1103,

        /// <summary>
        /// 普通请求：结束当前住宅操作。<br />
        /// a1: 室外为操作对应的地块索引，室内为 0。
        /// </summary>
        ExitHousingOperation = 1104,

        /// <summary>
        /// 普通请求：查询指定地块的土地抽选资料。<br />
        /// a1: 住宅区域编号（TerritoryType）。<br />
        /// a2: 地块地址，高 8 位为区索引，低 8 位为地块索引。
        /// </summary>
        RequestHousingLottery = 1105,

        /// <summary>
        /// 普通请求：查看指定地块的住宅告示牌。<br />
        /// a1: 住宅区域编号（TerritoryType）。<br />
        /// a2: 地块地址，高 8 位为区索引，低 8 位为地块索引。<br />
        /// 地块索引从 0 开始。
        /// </summary>
        RequestEstatePlacard = 1106,

        /// <summary>
        /// 普通请求：选择要前往的住宅区。<br />
        /// a1: 住宅区域编号（TerritoryType）。<br />
        /// a2: 区索引（0–29）。
        /// </summary>
        SelectResidentialDistrict = 1107,

        /// <summary>
        /// 普通请求：放弃个人或部队的土地所有权。<br />
        /// a1: 固定为 0。<br />
        /// a2: 要放弃的地块索引。
        /// </summary>
        RelinquishLand = 1108,

        /// <summary>
        /// 普通请求：确认拆除房屋。<br />
        /// a1: 固定为 0。<br />
        /// a2: 申请拆除时保存的地块索引。<br />
        /// 拆除前再次检查地块及房屋内是否有人。
        /// </summary>
        ConfirmHouseDemolition = 1109,

        /// <summary>
        /// 普通请求：获取指定房屋的外装列表。<br />
        /// a1: 固定为 0。<br />
        /// a2: 房屋所在的地块索引。
        /// </summary>
        RequestExteriorInventory = 1110,

        /// <summary>
        /// 普通请求：获取当前房屋的内装列表。
        /// </summary>
        RequestInteriorInventory = 1111,

        /// <summary>
        /// 普通请求：获取指定地块的庭具列表。<br />
        /// a1: 固定为 0。<br />
        /// a2: 当前地块索引。<br />
        /// a3: 是否查看储藏室，0 表示查看已布置的庭具。
        /// </summary>
        SwitchOutdoorFurnishingList = 1112,

        /// <summary>
        /// 普通请求：撤下已布置的家具或庭具。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位），室外为 0。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位），室外为地块索引。<br />
        /// a3: 物品所在的容器类型。<br />
        /// a4: 物品槽位和收回方式。<br />
        /// - bits0–15: 物品在来源容器中的槽位。<br />
        /// - bit16: 是否收入储藏室，0 表示放回背包。
        /// </summary>
        WithdrawFurnishing = 1113,

        /// <summary>
        /// 普通请求：查询住宅名称。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。
        /// </summary>
        RequestEstateName = 1114,

        /// <summary>
        /// 普通请求：查询指定住宅的问候语。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。
        /// </summary>
        RequestEstateGreeting = 1115,

        /// <summary>
        /// 普通请求：按地块地址查询住宅问候语。<br />
        /// a1: 住宅区域编号（TerritoryType）。<br />
        /// a2: 地块地址，高 8 位为区索引，低 8 位为地块索引。
        /// </summary>
        RequestEstateGreetingByAddress = 1116,

        /// <summary>
        /// 普通请求：查询住宅的访客权限。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。
        /// </summary>
        RequestGuestPermissions = 1117,

        /// <summary>
        /// 普通请求：保存住宅的访客权限。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。<br />
        /// a3: 访客权限掩码，第 16 位对应界面第一个选项，第 0 位对应第二个选项。
        /// </summary>
        SaveGuestPermissions = 1118,

        /// <summary>
        /// 普通请求：查询住宅标签。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。
        /// </summary>
        RequestEstateTags = 1119,

        /// <summary>
        /// 普通请求：保存住宅标签。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。<br />
        /// a3: 三个标签的编号，各占 8 位。<br />
        /// - bits16–23: 第一个标签。<br />
        /// - bits8–15: 第二个标签。<br />
        /// - bits0–7: 第三个标签。
        /// </summary>
        SaveEstateTags = 1120,

        /// <summary>
        /// 普通请求：获取当前住宅的室内家具列表。<br />
        /// a1: 是否查看储藏室，0 表示查看已布置的家具。<br />
        /// 室外庭具列表使用请求 1112。
        /// </summary>
        RefreshIndoorFurnishings = 1121,

        /// <summary>
        /// 普通请求：将角色移动到住宅入口。<br />
        /// a1: 房屋所在的地块索引。
        /// </summary>
        MoveToEntry = 1122,

        /// <summary>
        /// 普通请求：进入或退出家具布置模式。<br />
        /// a1: 是否退出布置，取消布置时也为 1。<br />
        /// a2: 进入室外布置时为地块索引，室内布置或退出时为 0。
        /// </summary>
        SetFurnishingMode = 1123,

        /// <summary>
        /// 普通请求：确认拆除部队房屋中的个人房间。
        /// </summary>
        DemolishPrivateChamber = 1124,

        /// <summary>
        /// 普通请求：分页获取住宅的房间列表。<br />
        /// a1: 本页首个房间号，每页 15 间，第一页从 1 开始。
        /// </summary>
        RequestEstateRooms = 1125,

        /// <summary>
        /// 普通请求：查看住宅或指定房间的详细资料。<br />
        /// a1: 住宅区域编号（TerritoryType）。<br />
        /// a2: 地块地址，高 8 位为区索引，低 8 位为地块索引。<br />
        /// a3: 房间号，从住宅区列表查看整栋住宅时为 0。
        /// </summary>
        ExamineEstate = 1126,

        /// <summary>
        /// 普通请求：分页获取陆行鸟房中的陆行鸟列表。<br />
        /// a1: 陆行鸟房所在的地块索引。<br />
        /// a2: 页号，从 0 开始，每页 15 项。
        /// </summary>
        RequestStableList = 1127,

        /// <summary>
        /// 普通请求：查询房屋的自动拆除状态。<br />
        /// a1: 是否从任务计时器或入场提醒发起，普通住宅记录检查为 0。<br />
        /// a2: 是否在进入地块时检查拆除提醒。
        /// </summary>
        RequestAutoDemolitionStatus = 1128,

        /// <summary>
        /// 普通请求：设置住宅命令 armtime 的时间。<br />
        /// a1: 时间值，单位待确认。
        /// </summary>
        SetArmTime = 1129,

        /// <summary>
        /// 普通请求：设置住宅命令 arminterval 的时间间隔。<br />
        /// a1: 间隔时长，单位待确认。
        /// </summary>
        SetArmInterval = 1130,

        /// <summary>
        /// 普通请求：撤除特定用途的家具前检查是否允许撤除。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。<br />
        /// a3: 家具所在的容器类型。<br />
        /// a4: 家具槽位。<br />
        /// 检查结果由 ActorControl 0x0406 返回。
        /// </summary>
        CheckFurnishingRemoval = 1132,

        /// <summary>
        /// 普通请求：确认拆除部队工房。
        /// </summary>
        DemolishCompanyWorkshop = 1133,

        /// <summary>
        /// 普通请求：获取住宅内的在售物品列表。<br />
        /// 打开出售窗口或收到购买结果后刷新。
        /// </summary>
        RequestHousingSaleList = 1134,

        /// <summary>
        /// 普通请求：获取个人住宅的共享成员列表。<br />
        /// a1: 是否用于在黑名单权限界面选择副权限人，0 表示管理房屋共享权限。
        /// </summary>
        RequestEstateTenants = 1135,

        /// <summary>
        /// 普通请求：放弃他人授予的房屋共享权限。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。
        /// </summary>
        LeaveSharedEstate = 1136,

        /// <summary>
        /// 普通请求：调整室内照明。<br />
        /// a1：亮度档位。0 最亮，5 最暗。<br />
        /// a2：是否启用家具的屏幕空间环境光遮蔽。
        /// </summary>
        AdjustInteriorLighting = 1137,

        /// <summary>
        /// 普通请求：获取部队工房的飞空艇列表。
        /// </summary>
        RequestAirships = 1138,

        /// <summary>
        /// 普通请求：查询飞空艇的性能和状态。<br />
        /// a1: 所选飞空艇编号。
        /// </summary>
        RequestAirshipParameters = 1139,

        /// <summary>
        /// 普通请求：查询飞空艇的探索结果。<br />
        /// a1: 所选飞空艇编号。
        /// </summary>
        RequestAirshipVoyageResult = 1140,

        /// <summary>
        /// 普通请求：更换飞空艇部件。<br />
        /// a1: 飞空艇编号。<br />
        /// a2: 要更换的部位索引（0–3）。<br />
        /// a3: 新部件所在的容器类型。<br />
        /// a4: 新部件的槽位。
        /// </summary>
        ChangeAirshipPart = 1141,

        /// <summary>
        /// 普通请求：确认修理飞空艇部件。<br />
        /// a1: 飞空艇编号。<br />
        /// a2: 要修理的部位索引（0–3）。
        /// </summary>
        RepairAirshipPart = 1142,

        /// <summary>
        /// 普通请求：打开部队工房的制作材料界面时获取材料资料。
        /// </summary>
        RequestWorkshopMaterials = 1143,

        /// <summary>
        /// 普通请求：查询土地抽选和部队工房的剩余时间。<br />
        /// a1: 是否同时查询部队住宅资料，0 表示只查询土地抽选。
        /// </summary>
        RequestHousingTimers = 1144,

        /// <summary>
        /// 普通请求：更换住宅内播放的背景音乐。<br />
        /// a1: 曲目编号，0 表示停止，−1 表示使用播放列表。<br />
        /// a2: 使用播放列表时的播放模式。<br />
        /// a3: 选中的播放列表索引。
        /// </summary>
        SetEstateMusic = 1145,

        /// <summary>
        /// 普通请求：为花瓶、画框、隔墙等家具安装装饰物。<br />
        /// a1: 室内家具索引。<br />
        /// a2: 装饰部件槽位，当前界面使用 0。<br />
        /// a3: 装饰物所在的容器类型。<br />
        /// a4: 装饰物槽位。
        /// </summary>
        CustomizeFurnishing = 1146,

        /// <summary>
        /// 普通请求：更改管弦乐琴的播放方式。<br />
        /// a1: 播放方式。<br />
        /// - 1: 顺序播放。<br />
        /// - 2: 随机播放。<br />
        /// - 3: 单曲播放。
        /// </summary>
        SetOrchestrionMode = 1147,

        /// <summary>
        /// 普通请求：开始编辑管弦乐琴的播放列表。
        /// </summary>
        BeginPlaylistEdit = 1148,

        /// <summary>
        /// 普通请求：结束管弦乐琴播放列表的编辑。<br />
        /// 关闭编辑器时发送，不能据此判断是否保存了修改。
        /// </summary>
        EndPlaylistEdit = 1149,

        /// <summary>
        /// 普通请求：预览家具或庭具的摆放效果。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。<br />
        /// a3: 物品所在的容器类型。<br />
        /// a4: 物品槽位。
        /// </summary>
        PreviewFurnishing = 1150,

        /// <summary>
        /// 普通请求：查看已拥有住宅的储藏室状态。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。
        /// </summary>
        RequestHousingStoreroom = 1151,

        /// <summary>
        /// 普通请求：更换潜水艇部件。<br />
        /// a1: 潜水艇编号。<br />
        /// a2: 要更换的部位索引（0–3）。<br />
        /// a3: 新部件所在的容器类型。<br />
        /// a4: 新部件的槽位。
        /// </summary>
        ChangeSubmersiblePart = 1152,

        /// <summary>
        /// 普通请求：修理潜水艇部件。<br />
        /// a1: 潜水艇编号。<br />
        /// a2: 修理窗口中选中的部位索引。
        /// </summary>
        RepairSubmersiblePart = 1153,

        /// <summary>
        /// 普通请求：分页获取住宅交流簿中的留言。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。<br />
        /// a3: 页号，从 0 开始，每页 6 条。
        /// </summary>
        RequestMessageBookPage = 1154,

        /// <summary>
        /// 普通请求：删除住宅交流簿中的一条留言。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。<br />
        /// a3: 要删除的留言索引。<br />
        /// 收到成功通知后才将对应留言标为已删除。
        /// </summary>
        DeleteMessageBookEntry = 1155,

        /// <summary>
        /// 普通请求：更改住宅交流簿中新留言的默认公开设置。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。<br />
        /// a3：新留言是否默认公开。
        /// </summary>
        SetMessageBookDefaultVisibility = 1156,

        /// <summary>
        /// 普通请求：更改住宅交流簿中某条留言的公开设置。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。<br />
        /// a3: 要修改的留言索引。<br />
        /// a4: 该留言的公开选项是否开启。
        /// </summary>
        SetMessageBookEntryVisibility = 1157,

        /// <summary>
        /// 普通请求：为住宅交流簿点赞。<br />
        /// a1: 住宅所在的服务器及区域（HouseId 高 32 位）。<br />
        /// a2: 住宅所在的区、地块及房间（HouseId 低 32 位）。<br />
        /// 收到成功通知后增加点赞数并扣除一次剩余机会。
        /// </summary>
        LikeMessageBook = 1158,

        /// <summary>
        /// 普通请求：放置服装模特前检查物品是否可用。<br />
        /// a1: 模特所在的容器类型。<br />
        /// a2: 模特的物品槽位。<br />
        /// 从背包直接放置时进入雇员选择界面，其他来源才发送本请求。
        /// </summary>
        CheckMannequinPlacement = 1159,

        /// <summary>
        /// 普通请求：选择服装模特的使用方式。<br />
        /// a1: 用途。<br />
        /// - 0: 出售装备。<br />
        /// - 2: 仅展示装备。
        /// </summary>
        ConfigureMannequin = 1160,

        /// <summary>
        /// 普通请求：将一件装备交给服装模特。<br />
        /// a1: 装备所在的容器类型。<br />
        /// a2: 装备在来源容器中的槽位。<br />
        /// a3: 模特穿戴该装备的部位。<br />
        /// a4: 出售价格，仅展示时为 0。
        /// </summary>
        EquipMannequin = 1161,

        /// <summary>
        /// 普通请求：确认服装模特的装备和出售设置。<br />
        /// a1: 是否整套出售。<br />
        /// a2: 是否仅展示。<br />
        /// a3: 已移除装备的部位掩码，原来有装备而现在为空的部位记为 1。
        /// </summary>
        ConfirmMannequinSettings = 1162,

        /// <summary>
        /// 普通请求：打开住宅展示角色的购买界面。
        /// </summary>
        OpenMannequinShop = 1163,

        /// <summary>
        /// 普通请求：更新住宅展示角色的外观和姿势。<br />
        /// a1: 职业编号，46 表示不更改。<br />
        /// a2: 种族编号，9 表示不更改。<br />
        /// a3: 性别编号，2 表示不更改。<br />
        /// a4: 姿势编号，5 表示不更改。
        /// </summary>
        UpdateDisplayCharacter = 1164,

        /// <summary>
        /// 普通请求：更换住宅展示角色的主手装备。<br />
        /// a1: 装备来源，使用角色当前的已装备物品容器（InventoryType.EquippedItems）。
        /// </summary>
        SetDisplayWeapon = 1165,

        /// <summary>
        /// 普通请求：切换住宅展示角色的收刀和拔刀姿势。<br />
        /// a1: 是否拔刀。<br />
        /// 仅在装备符合条件且姿势发生变化时发送。
        /// </summary>
        SetDisplayWeaponDrawn = 1166,

        /// <summary>
        /// 普通请求：查询是否已参加土地抽选。<br />
        /// 抽选倒计时结束时发送，由 ActorControl 0x0422 返回结果。
        /// </summary>
        RequestLotteryEntry = 1167,

        /// <summary>
        /// 普通请求：查询住宅的内部装修风格。<br />
        /// a1: 室外为地块索引，室内为 255。
        /// </summary>
        RequestInteriorStyle = 1168,

        /// <summary>
        /// 普通请求：更改住宅的内部装修风格。<br />
        /// a1: 装修目标编号，取自 ActorControl 0x0423 的 a4 低 8 位。<br />
        /// a2: 所选装修风格编号（HousingRenovation）。
        /// </summary>
        ChangeInteriorStyle = 1169,

        /// <summary>
        /// 普通请求：解锁住宅的内部规格。<br />
        /// a1: 装修目标编号，取自 ActorControl 0x0423 的 a4 低 8 位。<br />
        /// a2: 房屋大小。<br />
        /// - 0: 小型。<br />
        /// - 1: 中型。<br />
        /// - 2: 大型。
        /// </summary>
        UnlockInteriorLayout = 1170,

        /// <summary>
        /// 普通请求：确认拆除公寓房间。
        /// </summary>
        DemolishApartment = 1171,

        /// <summary>
        /// 普通请求：领取对战系列赛的下一档奖励。<br />
        /// a1: 是否领取上期奖励，0 表示本期。<br />
        /// 仅可领取已达到且尚未领取的下一档，不能跳过中间等级。
        /// </summary>
        ClaimPvpSeriesReward = 1200,

        /// <summary>
        /// 普通请求：设置对战中使用的可选技能。<br />
        /// a1: 当前职业下的技能选项编号（PvPSelectAction 子行号）。<br />
        /// a2: 是否手动选择，读取预设或进入对战区域时重新同步为 0。
        /// </summary>
        SelectPvpAction = 1201,

        /// <summary>
        /// 普通请求：将指定战利品设为仅限贪婪。<br />
        /// a1: 宝箱标识（LootItem.ChestObjectId）。<br />
        /// a2: 战利品在宝箱内的索引。
        /// </summary>
        EnableGreedOnly = 1250,

        /// <summary>
        /// 目标请求：将指定战利品分配给队员。<br />
        /// a1: 宝箱标识（LootItem.ChestObjectId）。<br />
        /// a2: 战利品在宝箱内的索引。<br />
        /// 目标: 接收战利品的队员的 ContentId。
        /// </summary>
        AssignLoot = 1251,

        /// <summary>
        /// 普通请求：取消指定战利品的仅限贪婪限制。<br />
        /// a1: 宝箱标识（LootItem.ChestObjectId）。<br />
        /// a2: 战利品在宝箱内的索引。
        /// </summary>
        DisableGreedOnly = 1252,

        /// <summary>
        /// 普通请求：通知一条战利品记录已被移出列表。<br />
        /// a1: 原记录的宝箱标识（LootItem.ChestObjectId）。<br />
        /// a2: 原战利品在宝箱内的索引。<br />
        /// 列表已满且需要用新记录替换旧记录时发送。
        /// </summary>
        RemoveLootEntry = 1253,

        /// <summary>
        /// 普通请求：答复是否挑战宝箱的强欲陷阱。<br />
        /// a1: 当前宝箱标识（LootItem.ChestObjectId）。<br />
        /// a2: 是否挑战。
        /// </summary>
        SelectLootTrap = 1254,

        /// <summary>
        /// 普通请求：丢弃当前持有的宝物地图。
        /// </summary>
        DiscardTreasureMap = 1300,

        /// <summary>
        /// 普通请求：查询各项活动的重置时间。<br />
        /// 打开挑战笔记时也会请求，分类进度另由请求 310 获取。
        /// </summary>
        RequestResetTimestamps = 1301,

        /// <summary>
        /// 普通请求：查询雇员探险的剩余时间。<br />
        /// 打开任务计时器等界面时发送。
        /// </summary>
        RequestVentureTimers = 1400,

        /// <summary>
        /// 普通请求：记录雇员探险教程中新完成的步骤。<br />
        /// a1: 本次新增的完成标志，可同时设置多项。<br />
        /// - 4: 已为雇员设置职业。<br />
        /// - 8: 已为雇员装备主手。<br />
        /// - 256: 已委托雇员进行探险。<br />
        /// 没有新增进度时不发送。
        /// </summary>
        RecordVentureTutorial = 1401,

        /// <summary>
        /// 普通请求：丢弃当前持有的黄道十二文书。
        /// </summary>
        DiscardZodiacBook = 1500,

        /// <summary>
        /// 普通请求：打开文书时重新核对装备上镶嵌的魔晶石。<br />
        /// 魔晶石编号或品级与记录不一致时发送。
        /// </summary>
        CheckZodiacMateria = 1501,

        /// <summary>
        /// 普通请求：保存元灵武器第五阶段的任务道具资料。
        /// </summary>
        SaveAnimaWeapon5EventItems = 1510,

        /// <summary>
        /// 普通请求：重置元灵武器第五阶段的属性分配。
        /// </summary>
        ResetAnimaWeapon5Status = 1511,

        /// <summary>
        /// 普通请求：交换水晶砂。<br />
        /// a1: 交换项目编号（AnimaWeapon5TradeItem）。<br />
        /// a2: 交换份数。
        /// </summary>
        ExchangeCrystalSand = 1512,

        /// <summary>
        /// 普通请求：将水晶砂转换为调整水晶砂。<br />
        /// 确认材料数量、分配进度和上限后发送。
        /// </summary>
        RefineCrystalSand = 1513,

        /// <summary>
        /// 普通请求：为元灵武器分配属性。<br />
        /// a1: 第一组的第 1–4 项属性值。<br />
        /// a2: 第一组的第 5 项和第二组的第 1–3 项属性值。<br />
        /// a3: 第二组的第 4、5 项属性值。<br />
        /// 每项占一个字节，从各参数的最低字节开始依次存放。
        /// </summary>
        AllocateAnimaAttributes = 1514,

        /// <summary>
        /// 普通请求：重新分配元灵武器的属性。<br />
        /// a1: 第一组的第 1–4 项目标值。<br />
        /// a2: 第一组的第 5 项和第二组的第 1–3 项目标值。<br />
        /// a3: 第二组的第 4、5 项目标值。<br />
        /// 每项占一个字节，从低到高依次存放。只有一组属性时，第二组全部填 0。
        /// </summary>
        ReallocateAnimaAttributes = 1515,

        /// <summary>
        /// 普通请求：丢弃指定的任务道具。<br />
        /// a1: 任务道具编号（EventItem）。<br />
        /// a2: 道具分类（EventItemCategory）。<br />
        /// - 5: 风脉仪。<br />
        /// - 6: 元灵武器任务道具。<br />
        /// - 7: 库洛的奇谈书。
        /// </summary>
        DiscardEventItem = 1599,

        /// <summary>
        /// 普通请求：支付金币修理一件装备。<br />
        /// a1: 装备所在的容器类型。<br />
        /// a2: 装备槽位。<br />
        /// a3: 装备的物品编号。<br />
        /// 自行修理使用请求 2800。
        /// </summary>
        RepairItem = 1600,

        /// <summary>
        /// 普通请求：支付金币批量修理指定分组的装备。<br />
        /// a1: 修理范围。<br />
        /// - 0: 主手和副手。<br />
        /// - 1: 头部、身体和手部。<br />
        /// - 2: 腿部和脚部。<br />
        /// - 3: 耳饰和项链。<br />
        /// - 4: 手镯和戒指。<br />
        /// - 5: 背包中的装备。<br />
        /// 修理身上全部装备使用请求 1602。
        /// </summary>
        RepairGroup = 1601,

        /// <summary>
        /// 普通请求：支付金币修理身上全部装备。<br />
        /// a1: 已装备物品容器（InventoryType.EquippedItems）。
        /// </summary>
        RepairEquippedItems = 1602,

        /// <summary>
        /// 普通请求：向搭档陆行鸟下达指令。<br />
        /// a1: 搭档指令编号（BuddyAction）。<br />
        /// - 2: 离开。<br />
        /// - 3: 跟随。<br />
        /// - 4: 自由战术。<br />
        /// - 5: 防护战术。<br />
        /// - 6: 进攻战术。<br />
        /// - 7: 治疗战术。
        /// </summary>
        BuddyAction = 1700,

        /// <summary>
        /// 普通请求：更换搭档陆行鸟的装甲。<br />
        /// a1: 装甲部位索引（0–2）。<br />
        /// a2: 装甲编号（BuddyEquip），0 表示卸下。<br />
        /// 再次选择已装备的装甲时将其卸下。
        /// </summary>
        SetChocoboBarding = 1701,

        /// <summary>
        /// 普通请求：提升搭档陆行鸟的技能等级。<br />
        /// a1: 要提升的技能路线索引（0–2）。<br />
        /// 当前等级从本地记录读取。
        /// </summary>
        LearnBuddySkill = 1702,

        /// <summary>
        /// 目标请求：向职业宠物下达回收、跟随或待命等指令。<br />
        /// a1: 宠物指令编号（PetAction）。<br />
        /// 目标: 指令目标的完整 GameObjectId.Id。<br />
        /// <br />
        /// 位置请求：指挥职业宠物移动到指定地点。<br />
        /// a1: 宠物指令编号，固定为 3（移动）。<br />
        /// 位置: 玩家确认的地面坐标。
        /// </summary>
        PetOrder = 1800,

        /// <summary>
        /// 目标请求：向冒险者分队下达战斗指令。<br />
        /// a1: 分队指令。<br />
        /// - 1: 开始战斗。<br />
        /// - 2: 撤退。<br />
        /// - 3: 解除撤退。<br />
        /// - 4: 使用极限技。<br />
        /// 目标: 指令目标的完整 GameObjectId.Id。<br />
        /// 打开指令热键栏只在本地处理。
        /// </summary>
        SquadronOrder = 1810,

        /// <summary>
        /// 普通请求：开始或退出乐器演奏。<br />
        /// a1: 乐器编号（Perform），0 表示退出演奏。<br />
        /// a2: 是否因失去演奏权限而自动退出。
        /// </summary>
        SetPerformance = 1820,

        /// <summary>
        /// 普通请求：确认停止合奏准备阶段使用的节拍器。
        /// </summary>
        StopEnsembleReadyCheck = 1821,

        /// <summary>
        /// 普通请求：刷新金碟游乐场首页资料。<br />
        /// 包括对局次数、胜场、积分、可购彩券数量和已购号码。
        /// </summary>
        RefreshGoldSaucer = 1850,

        /// <summary>
        /// 普通请求：获取竞赛陆行鸟的能力资料。
        /// </summary>
        RequestRaceChocobo = 1900,

        /// <summary>
        /// 普通请求：更换竞赛陆行鸟的装甲。<br />
        /// a1: 装甲部位索引（0–2）。<br />
        /// a2: 装甲编号（BuddyEquip），重复选择当前装甲或卸下时为 0。
        /// </summary>
        SetRaceChocoboBarding = 1901,

        /// <summary>
        /// 普通请求：向其他玩家发起九宫幻卡挑战。<br />
        /// a1: 对手的 EntityId。<br />
        /// a2: 幻卡游戏区编号，无需指定区域时为 0。<br />
        /// a3: 是否跳过普通游戏区检查。<br />
        /// 双方水平净距离不超过 6.1 米，对方相对高度在 −2.1 至 5.1 米之间。
        /// </summary>
        ChallengeTripleTriad = 1950,

        /// <summary>
        /// 普通请求：由挑战方提交或取消九宫幻卡对局。<br />
        /// a1: 操作或结束原因。<br />
        /// - 1: 提交对局设置。<br />
        /// - 2: 手动取消已提交的申请。<br />
        /// - 3: 提交申请后对局窗口关闭，具体原因待确认。<br />
        /// - 4: 双方距离过远。<br />
        /// - 5: 自动匹配初始化失败。<br />
        /// 仅提交对局设置时使用以下参数。<br />
        /// a2: 对手的 EntityId。<br />
        /// a3: 幻卡游戏区编号，无需指定时为 0。<br />
        /// a4: 对局规则和大赛标志。<br />
        /// - bits0–7: 第四个规则槽的值。<br />
        /// - bits8–15: 第三个规则槽的值。<br />
        /// - bit31: 是否为大赛对局。
        /// </summary>
        ConfirmTripleTriadChallenge = 1951,

        /// <summary>
        /// 普通请求：由被邀请方答复九宫幻卡挑战。<br />
        /// a1: 答复或结束原因。<br />
        /// - 1: 接受。<br />
        /// - 2: 拒绝，包括黑名单拦截。<br />
        /// - 3: 希望更换规则。<br />
        /// - 5: 结束。<br />
        /// - 6: 双方距离过远。<br />
        /// - 10: 交互对象不可用。<br />
        /// - 11: 应邀初始化失败。
        /// </summary>
        RespondToTripleTriadChallenge = 1952,

        /// <summary>
        /// 普通请求：答复九宫幻卡匹配的参加确认。<br />
        /// a1: 答复。<br />
        /// - 1: 参加。<br />
        /// - 2: 辞退。<br />
        /// a2: 参加时为幻卡游戏区编号，无需指定区域或辞退时为 0。
        /// </summary>
        ConfirmTripleTriadMatch = 1953,

        /// <summary>
        /// 普通请求：提交九宫幻卡匹配申请。<br />
        /// a1、a2：申请参数，含义待确认。<br />
        /// 已有申请时不重复提交。
        /// </summary>
        RequestTripleTriadMatch = 1954,

        /// <summary>
        /// 普通请求：取消九宫幻卡匹配。<br />
        /// a1: 取消来源。<br />
        /// - 2: 脚本请求取消。<br />
        /// - 3: 在界面确认取消或进入相同的取消流程。<br />
        /// - 4: 勾选取消自动匹配后关闭结算窗口。
        /// </summary>
        CancelTripleTriadMatch = 1955,

        /// <summary>
        /// 普通请求：开始播放任务回顾。<br />
        /// 确认当前区域允许回顾后，保存所选回放并开始播放。
        /// </summary>
        StartDutyReplay = 1980,

        /// <summary>
        /// 普通请求：退出任务回顾。
        /// </summary>
        EndDutyReplay = 1981,

        /// <summary>
        /// 位置请求：在萌宠之王中指挥选中的宠物移动。<br />
        /// a1: 本次移动的宠物 EntityId。<br />
        /// a2: 本次选中的宠物总数。<br />
        /// 位置: 所有选中宠物共用的目的地。<br />
        /// 每只宠物各发送一次，最后发送 9001。
        /// </summary>
        MoveVerminionMinions = 2000,

        /// <summary>
        /// 普通请求：提交萌宠之王开局前排好的召唤顺序。<br />
        /// a1: 要召唤的迷你宠物编号（Companion）。<br />
        /// a2：召唤门索引。0 为 A 门，1 为 B 门，2 为 C 门。<br />
        /// 进入开局阶段后按队列逐只提交，最后用全零请求表示提交完毕。队列为空时也要发送结束请求。
        /// </summary>
        QueueVerminionMinions = 2001,

        /// <summary>
        /// 普通请求：报告萌宠之王教学关卡的当前步骤。<br />
        /// a1: 教学步骤编号。<br />
        /// 例如第一关第 6 步要求镜头离初始位置（0，0，30）至少 5 米，达到要求后才报告完成。
        /// </summary>
        ReportVerminionTutorial = 2002,

        /// <summary>
        /// 普通请求：在萌宠之王中发动宠物特殊技。<br />
        /// a1: 发动特殊技的宠物 EntityId。<br />
        /// 通常需要特殊技点数足够且 3 米内至少有 4 只符合条件的同种宠物。拥有特殊技陷阱化状态时另行判定。
        /// </summary>
        UseVerminionSpecial = 2003,

        /// <summary>
        /// 普通请求：在萌宠之王中触发已准备好的陷阱。
        /// </summary>
        TriggerVerminionTrap = 2004,

        /// <summary>
        /// 普通请求：在萌宠之王中向选中的宠物下达返回指令。<br />
        /// a1: 当前选中宠物的 EntityId。<br />
        /// 第一关教学期间不可使用。
        /// </summary>
        ReturnVerminionMinions = 2005,

        /// <summary>
        /// 普通请求：确认退出萌宠之王战斗。
        /// </summary>
        LeaveVerminionBattle = 2006,

        /// <summary>
        /// 普通请求：通知已关闭萌宠之王的结算界面。
        /// </summary>
        CloseVerminionResults = 2007,

        /// <summary>
        /// 普通请求：在萌宠之王中召唤一只宠物。<br />
        /// a1: 迷你宠物编号（Companion）。<br />
        /// a2：召唤门索引。0 为 A 门，1 为 B 门，2 为 C 门。<br />
        /// a3：立即召唤时为 0，排队召唤时为队首的召唤编号（1–255 循环）。
        /// </summary>
        SummonVerminionMinion = 2008,

        /// <summary>
        /// 普通请求：取消萌宠之王参赛申请。
        /// </summary>
        CancelVerminionEntry = 2009,

        /// <summary>
        /// 普通请求：在金碟游乐场界面获取萌宠之王资料。
        /// </summary>
        RequestVerminionData = 2010,

        /// <summary>
        /// 普通请求：在萌宠之王教学中记录已打开宠物热键栏编辑器。<br />
        /// 仅在热键栏教学引导仍有效时发送。
        /// </summary>
        RecordVerminionHotbarTutorial = 2011,

        /// <summary>
        /// 普通请求：进入初学者学堂的指定课程。<br />
        /// a1: 课程编号（Tutorial，1–19）。
        /// </summary>
        EnterHallOfTheNovice = 2050,

        /// <summary>
        /// 普通请求：解除自己的新人状态。
        /// </summary>
        RemoveNoviceStatus = 2100,

        /// <summary>
        /// 普通请求：恢复自己的新人状态。<br />
        /// 指导者或回归者等不符合条件的角色无法恢复。
        /// </summary>
        RestoreNoviceStatus = 2101,

        /// <summary>
        /// 普通请求：切换指导者自动加入新人频道的设置。<br />
        /// 每次请求切换一次，不传入目标值。所选设置与当前状态相同时不发送。
        /// </summary>
        SetMentorAutoJoin = 2102,

        /// <summary>
        /// 普通请求：更改新人频道邀请设置。<br />
        /// a1: 是否自动拒绝加入新人频道的邀请。<br />
        /// 回归者选择自动拒绝时先通过请求 2107 拒绝本次邀请。
        /// </summary>
        SetNoviceNetworkInvitations = 2103,

        /// <summary>
        /// 普通请求：确认解除自己的回归者状态。
        /// </summary>
        RemoveReturnerStatus = 2104,

        /// <summary>
        /// 普通请求：通知非指导者角色已退出新人频道。
        /// </summary>
        NotifyNoviceNetworkLeave = 2106,

        /// <summary>
        /// 普通请求：答复是否接受回归者支援。<br />
        /// a1: 选择结果。<br />
        /// - 0: 接受支援。<br />
        /// - 1: 拒绝支援，包括自动拒绝。<br />
        /// - 2: 暂不决定，保留以后选择的机会。
        /// </summary>
        ChooseReturnerSupport = 2107,

        /// <summary>
        /// 普通请求：答复新人频道邀请。<br />
        /// a1: 答复结果。<br />
        /// - 0: 接受邀请。<br />
        /// - 1: 仅拒绝本次邀请。<br />
        /// - 2: 自动拒绝邀请。<br />
        /// - 3: 已有邀请窗口打开。<br />
        /// a2: 邀请编号的高 32 位。<br />
        /// a3: 邀请编号的低 32 位。
        /// </summary>
        RespondToNoviceNetworkInvitation = 2108,

        /// <summary>
        /// 普通请求：进入冒险者分队驻地时获取分队资料。
        /// </summary>
        RequestSquadron = 2150,

        /// <summary>
        /// 普通请求：变更冒险者分队队员的职业。<br />
        /// a1: 所选分队员的识别值（GcArmyMember.Face）。<br />
        /// a2: 要转为的职业编号（ClassJob）。
        /// </summary>
        ChangeSquadronClass = 2151,

        /// <summary>
        /// 普通请求：确认用候选特性替换分队员的现有特性。<br />
        /// a1: 所选分队员的识别值（GcArmyMember.Face）。
        /// </summary>
        ChangeSquadronChemistry = 2152,

        /// <summary>
        /// 普通请求：更改冒险者分队队员的战术。<br />
        /// a1: 所选分队员的识别值（GcArmyMember.Face）。<br />
        /// a2: 所选战术编号。
        /// </summary>
        ChangeSquadronTactics = 2153,

        /// <summary>
        /// 普通请求：向其他玩家发起决斗邀请。<br />
        /// a1: 对方的 EntityId。<br />
        /// 双方水平净距离不超过 6.5 米，对方相对高度在 −2.1 至 5.1 米之间，并需通过黑名单检查。
        /// </summary>
        RequestDuel = 2200,

        /// <summary>
        /// 普通请求：由决斗邀请方提交申请或中止邀请。<br />
        /// a1: 操作或中止原因。<br />
        /// - 0: 提交申请并开始 30 秒倒计时。<br />
        /// - 1: 主动取消。<br />
        /// - 3: 黑名单拦截。<br />
        /// - 4: 对手已失效或距离过远。<br />
        /// 邀请方倒计时结束时不另发请求。
        /// </summary>
        ConfirmDuel = 2201,

        /// <summary>
        /// 普通请求：由受邀方答复决斗邀请。<br />
        /// a1: 答复或中止原因。<br />
        /// - 0: 接受。<br />
        /// - 1: 拒绝。<br />
        /// - 2: 答复超时。<br />
        /// - 3: 黑名单拦截。<br />
        /// - 4: 对手已失效或距离过远。<br />
        /// 拒绝确认窗口打开期间仍可能超时。
        /// </summary>
        RespondToDuel = 2202,

        /// <summary>
        /// 普通请求：决斗相关请求，具体用途待确认。
        /// </summary>
        DuelUnknown2203 = 2203,

        /// <summary>
        /// 普通请求：确认在当前位置复活。
        /// </summary>
        ReviveInPlace = 2204,

        /// <summary>
        /// 普通请求：在库洛的奇谈书中结算已完成的任务格。<br />
        /// a1: 选中的任务格。<br />
        /// a2: 待开启的格子编号。
        /// </summary>
        OpenWondrousTailsSlot = 2253,

        /// <summary>
        /// 普通请求：在库洛的奇谈书中使用胡思乱想。<br />
        /// a1: 操作类型。<br />
        /// - 0: 再想想。<br />
        /// - 1: 重新贴。<br />
        /// a2: 选择再想想时为任务格，选择重新贴时可为 0。
        /// </summary>
        ShuffleWondrousTails = 2254,

        /// <summary>
        /// 普通请求：获取剧情角色的外观资料。<br />
        /// a1: 角色的 BaseId。<br />
        /// 部分剧情角色的外观由本地直接加载。
        /// </summary>
        RequestEventNpcAppearance = 2300,

        /// <summary>
        /// 普通请求：获取投影台中存放的物品资料。
        /// </summary>
        RequestGlamourDresser = 2350,

        /// <summary>
        /// 普通请求：将一件物品存入投影台。<br />
        /// a1: 物品所在的容器类型。<br />
        /// a2: 物品槽位。<br />
        /// 存入前检查耐久度和所需道具数量。
        /// </summary>
        StoreGlamourItem = 2351,

        /// <summary>
        /// 普通请求：从投影台取回一件物品。<br />
        /// a1: 物品在投影台中的存放索引。
        /// </summary>
        RetrieveGlamourItem = 2352,

        /// <summary>
        /// 普通请求：从投影台的套装中取回选中的部件。<br />
        /// a1: 套装的存放索引（0–799）。<br />
        /// a2: 第 1–8 件部件的选择掩码。<br />
        /// a3: 第 9–11 件部件的选择掩码。<br />
        /// 每件部件占一位，一次最多取回 9 件。
        /// </summary>
        RetrieveGlamourSet = 2353,

        /// <summary>
        /// 普通请求：使用投影台中存放的一件物品进行投影。<br />
        /// a1: 提供外观的物品在投影台中的索引（0–799）。<br />
        /// a2: 接受投影的装备所在的容器类型。<br />
        /// a3: 接受投影的装备槽位。
        /// </summary>
        ApplyDresserGlamour = 2355,

        /// <summary>
        /// 普通请求：获取已保存的投影模板。
        /// </summary>
        RequestGlamourPlates = 2356,

        /// <summary>
        /// 普通请求：同步投影模板界面的打开状态。<br />
        /// a1: 是否已进入投影模板界面。<br />
        /// a2: 是否由定期检查发现状态不一致而触发，正常打开或关闭时为 0。
        /// </summary>
        SetGlamourPlateMode = 2357,

        /// <summary>
        /// 普通请求：将指定投影模板应用到当前装备。<br />
        /// a1: 投影模板索引（0–19）。
        /// </summary>
        ApplyGlamourPlate = 2358,

        /// <summary>
        /// 普通请求：批量解除身上装备的投影。<br />
        /// a1: 需要解除投影的装备部位，每个部位占一位，依次为主手、副手、头部、身体、手部、腿部、脚部、耳饰、项链、手镯、右戒指、左戒指。<br />
        /// 按实际带有投影的件数检查驱幻晶数量。
        /// </summary>
        RemoveGlamours = 2359,

        /// <summary>
        /// 普通请求：重新核对优雷卡的剧情进度。<br />
        /// 相关阶段中，乱属性水晶从无到有或耗尽，或常风水晶数量跨过 99 的界限时触发。
        /// </summary>
        CheckEurekaProgress = 2400,

        /// <summary>
        /// 普通请求：打开优雷卡魔素编辑窗口时获取魔素配置。
        /// </summary>
        EditMagicite = 2401,

        /// <summary>
        /// 普通请求：获取优雷卡中已持有的文理技能列表。
        /// </summary>
        RequestLogosActions = 2402,

        /// <summary>
        /// 普通请求：获取优雷卡中已持有的文理碎晶列表。
        /// </summary>
        RequestLogograms = 2403,

        /// <summary>
        /// 普通请求：获取优雷卡文理技能的发现记录。<br />
        /// 打开文理技能笔记或初始化合成界面时发送。
        /// </summary>
        OpenLogosActionLog = 2404,

        /// <summary>
        /// 普通请求：在新月岛首次打开玩法资料界面时获取资料。
        /// </summary>
        RequestCrescentIsleInfo = 2410,

        /// <summary>
        /// 普通请求：保存驯兽师的宠物队伍。<br />
        /// a1: 第一个位置的宠物编号。<br />
        /// a2: 第二个位置的宠物编号。<br />
        /// a3: 第三个位置的宠物编号。<br />
        /// 空位填 0，每次调整都提交完整队伍。
        /// </summary>
        SetBeastmasterParty = 2420,

        /// <summary>
        /// 普通请求：获取驯兽师的宠物资料。<br />
        /// 打开或刷新宠物笔记时请求，ActorControl 0x060B 也可触发。
        /// </summary>
        RequestBeastmasterPetData = 2421,

        /// <summary>
        /// 普通请求：领取时尚品鉴的参与奖励。
        /// </summary>
        ClaimFashionReportParticipation = 2450,

        /// <summary>
        /// 普通请求：领取时尚品鉴的额外奖励。
        /// </summary>
        ClaimFashionReportBonus = 2451,

        /// <summary>
        /// 普通请求：同时领取时尚品鉴的参与奖励和额外奖励。
        /// </summary>
        ClaimFashionReportRewards = 2452,

        /// <summary>
        /// 普通请求：在任务计时器中查询时尚品鉴资料。
        /// </summary>
        RequestFashionReportTimers = 2453,

        /// <summary>
        /// 普通请求：获取多玛重建的进度资料。<br />
        /// 任务计时器可触发此请求，买回物品列表另用请求 446 获取。
        /// </summary>
        RequestDomanEnclaveTimers = 2500,

        /// <summary>
        /// 普通请求：买回交给多玛重建的物品。<br />
        /// a1: 物品在买回容器（InventoryType.ReconstructionBuyback）中的原始槽位。
        /// </summary>
        BuyBackDomanDonation = 2501,

        /// <summary>
        /// 普通请求：切换到金碟游乐场的多玛方城战页面时刷新麻将资料。
        /// </summary>
        RequestMahjongData = 2550,

        /// <summary>
        /// 普通请求：重置多玛方城战的战绩。<br />
        /// 东风战和半庄战共用，保留历史最高分。匹配期间不可重置。
        /// </summary>
        ResetMahjongRecord = 2551,

        /// <summary>
        /// 普通请求：获取青魔斗技场的三项挑战简报。<br />
        /// 打开或刷新挑战简报窗口时发送。
        /// </summary>
        RequestMaskedCarnivaleBriefing = 2600,

        /// <summary>
        /// 普通请求：获取青魔法笔记的本周期资料。<br />
        /// 按 CycleTime 第 2 行计算下次更新时间。
        /// </summary>
        RequestBlueMageWeeklyData = 2601,

        /// <summary>
        /// 普通请求：从剧情事件中打开剧情辅助器并获取资料。<br />
        /// a1: 事件指定的副本，副本已由剧情确定时为 0。
        /// </summary>
        RequestDutySupportEvent = 2650,

        /// <summary>
        /// 普通请求：打开信赖伙伴界面时获取伙伴资料。
        /// </summary>
        RequestTrustData = 2651,

        /// <summary>
        /// 普通请求：报名参加当前剧情事件指定的副本。<br />
        /// a1: 第 1–4 名同行成员的编号。<br />
        /// a2: 第 5–7 名同行成员的编号。<br />
        /// 副本由当前事件决定。每个编号占 8 位，从低到高排列，空位填 0。
        /// </summary>
        RegisterDutySupportEvent = 2652,

        /// <summary>
        /// 普通请求：打开独立的剧情辅助器界面时获取副本列表。<br />
        /// 预选的副本只在本地保存。
        /// </summary>
        RequestDutySupportList = 2653,

        /// <summary>
        /// 普通请求：通过剧情辅助器报名参加指定副本。<br />
        /// a1: 副本编号（DawnContentId）或事件指定的非零选择值。<br />
        /// a2: 第 1–4 名同行成员的编号。<br />
        /// a3: 第 5–7 名同行成员的编号。<br />
        /// 每个编号占 8 位，从低到高排列，空位填 0。
        /// </summary>
        RegisterDutySupport = 2654,

        /// <summary>
        /// 普通请求：对库存物品进行分解、取回魔晶石、精选或自行修理。<br />
        /// a1: 物品操作的事件编号。<br />
        /// - 0x390000: 分解。<br />
        /// - 0x390001: 取回魔晶石。<br />
        /// - 0x390002: 精选。<br />
        /// - 0x390003: 自行修理。<br />
        /// a2: 前三种操作为物品容器类型。自行修理时低 16 位指定修理范围。<br />
        /// - 1: 单件修理，高 16 位为装备槽位。<br />
        /// - 2: 修理身上全部装备。<br />
        /// - 3: 按分组修理。<br />
        /// a3: 分解、取回魔晶石或精选时为物品槽位。修理单件或全部装备时为容器类型，按分组修理时为分组编号。<br />
        /// a4: 物品编号，修理全部装备或按分组修理时为 0。<br />
        /// 仅在分解时，a3 的第 30 位表示是否全部分解为普通品质，第 31 位用于连续处理相同物品。支付金币修理使用请求 1600–1602。
        /// </summary>
        ProcessItem = 2800,

        /// <summary>
        /// 普通请求：打开博兹雅战果记录笔记时获取记录。
        /// </summary>
        RequestBozjaFieldRecords = 2900,

        /// <summary>
        /// 普通请求：使用博兹雅失传技能背包中的技能或道具。<br />
        /// a1: 物品在失传技能背包中的索引。<br />
        /// a2: 使用该物品的槽位。<br />
        /// a3: 技能或道具目标的 EntityId。
        /// </summary>
        UseLostAction = 2950,

        /// <summary>
        /// 普通请求：刷新博兹雅失传技能箱。<br />
        /// 客户端已取得博兹雅副本实例时，改由该实例处理。
        /// </summary>
        RefreshLostFindsCache = 2951,

        /// <summary>
        /// 普通请求：请求事件脚本跳转到另一场景。<br />
        /// a1: 要跳转到的场景编号。<br />
        /// a2: 脚本传入的场景参数的低 32 位。<br />
        /// a3: 场景参数的高 32 位。<br />
        /// a4: 第 1 个扩展参数。<br />
        /// 随后紧接请求 3001 传递剩余扩展参数，未提供的扩展参数填 0。
        /// </summary>
        JumpEventScene = 3000,

        /// <summary>
        /// 普通请求：补充事件脚本跳转场景时的扩展参数。<br />
        /// a1: 第 2 个扩展参数。<br />
        /// a2: 第 3 个扩展参数。<br />
        /// a3: 第 4 个扩展参数。<br />
        /// a4: 第 5 个扩展参数。<br />
        /// 紧随请求 3000 发送，未提供的参数填 0。
        /// </summary>
        JumpEventSceneData = 3001,

        /// <summary>
        /// 普通请求：与无人岛上的对象交互。<br />
        /// a1: 目标的 BaseId，表示要交互的对象种类。<br />
        /// a2: 目标的 EntityId，指定场景中的具体对象。<br />
        /// a3: 交互模式。<br />
        /// a4: 交互时使用的物品编号。
        /// </summary>
        InteractWithIslandObject = 3050,

        /// <summary>
        /// 普通请求：使用战果记录道具前查询该记录是否已登记。<br />
        /// 登记结果由 ActorControl 0x0B55 返回。
        /// </summary>
        CheckFieldRecord = 3100,

        /// <summary>
        /// 普通请求：查询指定的服务器数值。<br />
        /// a1：查询编号。已知用途如下。<br />
        /// - 2：优雷卡剧情分支。<br />
        /// - 3、4：分别检查永恒角笛、光耀吊灯的成就奖励。<br />
        /// - 5：判断是否提示菲厄盖姆有新任务。<br />
        /// - 6：已收集的魔兽种类数。<br />
        /// - 7：判断是否提示与库西缔结契约。<br />
        /// - 8：判断应提示捕获死魂还是用兽笛召唤。<br />
        /// 脚本优先读取缓存，未命中且没有等待答复的请求时才发送。
        /// </summary>
        GetServerValue = 3150,

        /// <summary>
        /// 普通请求：获取当前使用的角色肖像资料。
        /// </summary>
        RequestCurrentBanner = 3200,

        /// <summary>
        /// 普通请求：切换区域后刷新冒险者铭牌资料。
        /// </summary>
        RequestAdventurerPlate = 3201,

        /// <summary>
        /// 普通请求：切换无人岛上的交互模式。<br />
        /// a1: 要切换到的交互模式。
        /// </summary>
        SetIslandMode = 3250,

        /// <summary>
        /// 普通请求：更换无人岛当前交互模式使用的物品。<br />
        /// a1: 所选物品编号，0 表示清空选择。
        /// </summary>
        UpdateIslandModeItem = 3251,

        /// <summary>
        /// 普通请求：设置无人岛入场许可。<br />
        /// a1：允许入场的对象，可组合。1 好友，2 部队成员，4 小队成员。
        /// </summary>
        SetIslandVisitorPermissions = 3252,

        /// <summary>
        /// 普通请求：打开无人岛工坊管理界面时获取生产资料。
        /// </summary>
        RequestWorkshopSchedule = 3253,

        /// <summary>
        /// 普通请求：在无人岛工坊中切换显示的生产周期。<br />
        /// a1: 要查看的周期编号。
        /// </summary>
        RequestWorkshopCycle = 3254,

        /// <summary>
        /// 普通请求：查询无人岛工坊生产计划将占用的材料。<br />
        /// a1: 统计范围。<br />
        /// - 0: 当前周期。<br />
        /// - 1: 本周。<br />
        /// - 2: 本周和下周。<br />
        /// 界面会依次查询三个范围。
        /// </summary>
        RequestWorkshopMaterialsInUse = 3255,

        /// <summary>
        /// 普通请求：打开无人岛已售工艺品列表时获取销售记录。
        /// </summary>
        RequestWorkshopSales = 3256,

        /// <summary>
        /// 普通请求：查询无人岛工坊指定日期的销售记录。<br />
        /// a1: 所选日期在一周内的索引（0–6）。
        /// </summary>
        RequestWorkshopDailySales = 3257,

        /// <summary>
        /// 普通请求：获取无人岛工坊全部工艺品的供需资料。
        /// </summary>
        RequestWorkshopDemand = 3258,

        /// <summary>
        /// 普通请求：添加或删除一项无人岛工坊生产计划。<br />
        /// a1: 计划的开始时间和工艺品编号。<br />
        /// - bits3–7: 开始生产的小时数。<br />
        /// - bits8–15: 工艺品编号的低 8 位。<br />
        /// a2: 生产周期编号。<br />
        /// a3: 工坊索引。<br />
        /// a4: 是否删除计划，0 表示安排生产。
        /// </summary>
        ScheduleHandicraft = 3259,

        /// <summary>
        /// 普通请求：批量清空无人岛工坊某个周期的生产计划。<br />
        /// a1: 要删除的计划，第 3–7 位为开始小时，第 8–15 位为工艺品编号的低 8 位。<br />
        /// a2: 生产周期编号。<br />
        /// a3: 工坊索引。<br />
        /// 确认后遍历四个工坊，每项计划分别发送一次。
        /// </summary>
        ClearWorkshopSchedule = 3260,

        /// <summary>
        /// 普通请求：设置无人岛工坊本周和下周的休息日。<br />
        /// a1: 本周较早的休息日（0–6）。<br />
        /// a2: 本周较晚的休息日（0–6）。<br />
        /// a3: 下周较早的休息日（7–13）。<br />
        /// a4: 下周较晚的休息日（7–13）。<br />
        /// 界面按每周第 1–7 天显示，请求从本周第 1 天起按 0–13 连续编号。
        /// </summary>
        SetWorkshopRestDays = 3261,

        /// <summary>
        /// 普通请求：领取无人岛探索据点带回的素材。<br />
        /// a1: 探索据点索引。
        /// </summary>
        CollectGranaryMaterials = 3262,

        /// <summary>
        /// 普通请求：在更改无人岛探索目的地或委托天数前检查据点状态。<br />
        /// a1: 探索据点索引（0 或 1）。<br />
        /// 有未领取的素材时需先领取。
        /// </summary>
        ChangeGranaryDestination = 3263,

        /// <summary>
        /// 普通请求：确认或续期无人岛探索委托。<br />
        /// a1: 探索据点索引。<br />
        /// a2: 探索目的地编号。<br />
        /// a3: 委托天数。<br />
        /// a4: 批量续期 7 天时两个据点是否都符合续期条件，普通委托为 0。
        /// </summary>
        ConfirmGranaryExpedition = 3264,

        /// <summary>
        /// 普通请求：将迷你宠物放养到无人岛的指定区域。<br />
        /// a1: 迷你宠物编号，同一种宠物的不同外观共用一个编号。<br />
        /// a2: 放养区域编号（MJIMinionPopAreas，1–15）。<br />
        /// 如果该宠物正跟随角色，先用请求 103 将其收回。
        /// </summary>
        ReleaseIslandMinion = 3265,

        /// <summary>
        /// 普通请求：在无人岛上与放养的迷你宠物互动。<br />
        /// a1: 放养中的宠物 EntityId。<br />
        /// a2: 互动动作编号（Emote）。<br />
        /// - 28: 戳指。<br />
        /// - 105: 抚摸。
        /// </summary>
        InteractWithIslandMinion = 3266,

        /// <summary>
        /// 普通请求：放生无人岛牧场中的一只动物。<br />
        /// a1: 选中动物的 EntityId。
        /// </summary>
        ReleasePastureAnimal = 3268,

        /// <summary>
        /// 普通请求：收取一只托管动物产出的素材。<br />
        /// a1: 动物的 EntityId。<br />
        /// a2: 收取后是否结束托管。
        /// </summary>
        CollectAnimalLeavings = 3269,

        /// <summary>
        /// 普通请求：牧场已满时，收取剩余素材并放生原有的托管动物。<br />
        /// a1: 要放生的原有动物 EntityId。<br />
        /// 没有待领取素材时使用请求 3274。
        /// </summary>
        ReplaceAnimalWithLeavings = 3270,

        /// <summary>
        /// 普通请求：批量领取牧场托管动物产出的素材。<br />
        /// a1: 背包实际能收下的素材总数。<br />
        /// 每种素材取可领取数量和库存剩余容量中的较小值，再将各项相加。
        /// </summary>
        CollectAllAnimalLeavings = 3271,

        /// <summary>
        /// 普通请求：委托照料无人岛牧场的动物。<br />
        /// a1: 动物的 EntityId。<br />
        /// a2: 要使用的饲料物品编号（37612、37613 或 37614）。
        /// </summary>
        EntrustAnimal = 3272,

        /// <summary>
        /// 普通请求：结束一只牧场动物的饲养委托。<br />
        /// a1: 动物的 EntityId。<br />
        /// 仅在没有待领取素材时使用。
        /// </summary>
        DismissAnimalCaretaker = 3273,

        /// <summary>
        /// 普通请求：牧场已满时放生没有待领取素材的托管动物。<br />
        /// a1: 要放生的原有动物 EntityId。
        /// </summary>
        ReplaceAnimalWithoutLeavings = 3274,

        /// <summary>
        /// 普通请求：牧场已满时确认放生哪只动物。<br />
        /// a1: 要放生的原有动物 EntityId，放生新捕获的动物时为 0xE0000000。<br />
        /// 取消选择时不发送。
        /// </summary>
        ResolveFullPasture = 3275,

        /// <summary>
        /// 普通请求：收回一只在无人岛上放养的迷你宠物。<br />
        /// a1: 放养记录中的宠物 EntityId。
        /// </summary>
        RecallIslandMinion = 3277,

        /// <summary>
        /// 普通请求：确认收回无人岛上放养的全部迷你宠物。
        /// </summary>
        RecallAllIslandMinions = 3278,

        /// <summary>
        /// 普通请求：委托种植无人岛农田。<br />
        /// a1: 农田槽位。<br />
        /// a2: 要种植的种子物品编号。
        /// </summary>
        EntrustCrop = 3279,

        /// <summary>
        /// 普通请求：解除指定农田的种植委托。<br />
        /// a1: 农田槽位。
        /// </summary>
        DismissCropCaretaker = 3280,

        /// <summary>
        /// 普通请求：收获一块无人岛农田的作物。<br />
        /// a1: 农田槽位。<br />
        /// a2: 收获后是否结束种植委托。
        /// </summary>
        HarvestCrop = 3281,

        /// <summary>
        /// 普通请求：一次收获无人岛所有农田的作物。<br />
        /// a1: 上次预计能够收下的作物总数。<br />
        /// 每块农田的预计收获量不超过对应作物的剩余库存容量。
        /// </summary>
        HarvestAllCrops = 3282,

        /// <summary>
        /// 普通请求：在无人岛播放选中的背景音乐。<br />
        /// a1: 所选曲目编号。
        /// </summary>
        PlayIslandMusic = 3283,

        /// <summary>
        /// 普通请求：停止无人岛当前播放的背景音乐。<br />
        /// 住宅内停止播放使用请求 1145。
        /// </summary>
        StopIslandMusic = 3284,

        /// <summary>
        /// 普通请求：切换无人岛庭具布置模式。<br />
        /// a1: 是否退出布置，0 表示开始编辑。
        /// </summary>
        EditIslandFurnishing = 3285,

        /// <summary>
        /// 普通请求：撤下无人岛上已投影的庭具。<br />
        /// a1: 庭具的布置槽位。<br />
        /// a2: 是否同时将庭具登记到列表中。
        /// </summary>
        RemoveIslandFurnishing = 3286,

        /// <summary>
        /// 普通请求：给无人岛上的庭具染色。<br />
        /// a1: 庭具的布置槽位。<br />
        /// a2: 染色颜色编号（Stain）。<br />
        /// a3: 染剂所在的容器类型。<br />
        /// a4: 染剂的物品槽位。
        /// </summary>
        DyeIslandFurnishing = 3287,

        /// <summary>
        /// 普通请求：将庭具登记到无人岛的庭具列表。<br />
        /// a1: 是否从库存登记，0 表示登记已布置的庭具。<br />
        /// a2: 庭具物品编号。<br />
        /// a3: 从库存登记时为容器类型，登记已布置庭具时为布置槽位。<br />
        /// a4: 从库存登记时为物品槽位，登记已布置庭具时为 0。
        /// </summary>
        RegisterIslandFurnishing = 3288,

        /// <summary>
        /// 普通请求：从无人岛庭具列表中移除一项登记。<br />
        /// a1: 庭具物品编号。<br />
        /// a2: 庭具在登记列表中的索引（0–119）。
        /// </summary>
        UnregisterIslandFurnishing = 3289,

        /// <summary>
        /// 普通请求：获取无人岛已布置的庭具资料。
        /// </summary>
        RequestIslandFurnishings = 3290,

        /// <summary>
        /// 普通请求：同步角色所在的迷你宠物放养区域。<br />
        /// a1: 当前放养区域编号（MJIMinionPopAreas），未匹配任何区域时为 0。<br />
        /// 区域发生变化或需要强制刷新时发送。
        /// </summary>
        ChangeMinionArea = 3291,

        /// <summary>
        /// 普通请求：获取无人岛特别委托资料。<br />
        /// ActorControl 0x0C89 也可触发刷新。
        /// </summary>
        RequestIslandSpecialOrders = 3292,

        /// <summary>
        /// 普通请求：核对无人岛建筑是否已经完工。<br />
        /// 地标、工坊或探索据点仍显示施工中，但剩余施工小时数已归零时触发。
        /// </summary>
        CheckIslandConstruction = 3293,

        /// <summary>
        /// 普通请求：从收藏夹移除一个优惠传送点。<br />
        /// a1: 以太之光编号（Aetheryte）。
        /// </summary>
        RemoveFavoredDestination = 3350,

        /// <summary>
        /// 普通请求：从收藏夹移除普通免费传送点。
        /// </summary>
        RemoveFreeDestination = 3351,

        /// <summary>
        /// 普通请求：从收藏夹移除 PlayStation Plus 免费传送点。
        /// </summary>
        RemovePlayStationDestination = 3352,

        /// <summary>
        /// 普通请求：从收藏夹移除 Nintendo Switch Online 免费传送点。
        /// </summary>
        RemoveNintendoDestination = 3353,

        /// <summary>
        /// 普通请求：记录已查看的宇宙探索功能提示。<br />
        /// a1: 提示内容。<br />
        /// - 0: 探索任务。<br />
        /// - 1: 紧急任务。<br />
        /// - 4: 开启宇宙飞线。<br />
        /// - 5: 全息投影。
        /// </summary>
        RecordCosmicExplorationHint = 3400,

        /// <summary>
        /// 普通请求：确认宇宙探索场景初始化的第一项通知。<br />
        /// 场景控制器可用时，先请求临时停止场景背景音乐。具体通知内容待确认。
        /// </summary>
        CosmicSceneCallback3401 = 3401,

        /// <summary>
        /// 普通请求：确认宇宙探索场景初始化的第二项通知。<br />
        /// 可单独发送，也可紧接 3401 发送。具体通知内容待确认。
        /// </summary>
        CosmicSceneCallback3402 = 3402,

        /// <summary>
        /// 普通请求：确认宇宙探索星球的开发等级变化。<br />
        /// a1: 是否跳过等待开发等级横幅的步骤。
        /// </summary>
        NotifyCosmicDevelopmentLevel = 3403,

        /// <summary>
        /// 普通请求：选择宇宙探索全息投影的姿势。<br />
        /// a1: 姿势索引（0–6）。<br />
        /// 仅可在最新开放的星球上选择。
        /// </summary>
        SelectHologramPose = 3415,

        /// <summary>
        /// 普通请求：使用宇宙飞线。<br />
        /// a1: 当前星球的路线编号（WKSPioneeringTrail）。<br />
        /// a2: 该路线下的子路线编号。
        /// </summary>
        UseCosmicZipline = 3421,

        /// <summary>
        /// 普通请求：开始一项宇宙探索任务。<br />
        /// a1: 所选任务编号（WKSMissionUnit）。
        /// </summary>
        StartCosmicMission = 3440,

        /// <summary>
        /// 普通请求：提交当前宇宙探索任务的完成报告。
        /// </summary>
        ReportCosmicMission = 3441,

        /// <summary>
        /// 普通请求：放弃当前宇宙探索任务。
        /// </summary>
        AbandonCosmicMission = 3442,

        /// <summary>
        /// 普通请求：开始一轮宇宙抽奖。<br />
        /// a1: 星球索引。<br />
        /// a2: 是否为特殊抽奖。
        /// </summary>
        StartCosmicFortune = 3450,

        /// <summary>
        /// 普通请求：提交宇宙抽奖中的二选一结果。<br />
        /// a1: 星球索引。<br />
        /// a2: 是否为特殊抽奖。<br />
        /// a3: 选项索引，0 表示第一项，1 表示第二项。
        /// </summary>
        ChooseCosmicFortune = 3451,

        /// <summary>
        /// 普通请求：结束本轮宇宙抽奖。<br />
        /// a1: 星球索引。<br />
        /// a2: 是否为特殊抽奖。<br />
        /// 由 ActorControl 0x0E06 确认结束。
        /// </summary>
        EndCosmicFortune = 3452,

        /// <summary>
        /// 普通请求：查看指定星球的探索轨迹成就资料。<br />
        /// a1: 星球索引。<br />
        /// 首次打开窗口或切换星球时请求。
        /// </summary>
        RequestCosmicExplorationRecords = 3460,

        /// <summary>
        /// 普通请求：申请驾驶宇宙探索机甲。<br />
        /// a1: 机甲行动编号（WKSMechaEventData）。
        /// </summary>
        ApplyMechPilot = 3470,

        /// <summary>
        /// 普通请求：答复机甲驾驶资格确认。<br />
        /// a1: 机甲行动编号。<br />
        /// a2: 答复结果。<br />
        /// - 7: 确认驾驶。<br />
        /// - 8: 放弃驾驶。<br />
        /// - 9: 确认超时或资格失效。
        /// </summary>
        ConfirmMechPilot = 3471,

        /// <summary>
        /// 普通请求：加入宇宙探索机甲行动。<br />
        /// a1: 机甲行动编号。
        /// </summary>
        JoinMechOperation = 3472,

        /// <summary>
        /// 普通请求：退出宇宙探索机甲行动。<br />
        /// a1: 机甲行动编号。<br />
        /// a2: 退出方式。<br />
        /// - 1: 直接退出。<br />
        /// - 2: 因任务范围变化退出。
        /// </summary>
        LeaveMechOperation = 3473,

        /// <summary>
        /// 普通请求：获取宇宙探索的机甲行动资料。
        /// </summary>
        InitializeMech = 3474,

        /// <summary>
        /// 普通请求：与机甲行动中的场景对象交互。<br />
        /// a1: 机甲行动编号。<br />
        /// a2: 交互对象的 EntityId。<br />
        /// a3: 交互对象的 DataId。
        /// </summary>
        InteractWithMechObject = 3475,

        /// <summary>
        /// 普通请求：报告机甲行动中已回收的场景对象数量。<br />
        /// a1: 机甲行动编号。<br />
        /// a2: 场景布局实例编号。<br />
        /// a3: 该实例下实际回收的对象数量。<br />
        /// 按布局实例分组，每组分别报告一次。
        /// </summary>
        ClearMechObject = 3476,

        /// <summary>
        /// 普通请求：已有其他任务申请时确认继续申请驾驶机甲。<br />
        /// a1: 机甲行动编号。
        /// </summary>
        ContinueMechApplication = 3477,

        /// <summary>
        /// 普通请求：补取机甲行动的初始化资料。<br />
        /// 机甲相关消息早于初始化资料到达时，等初始化完成后补发。
        /// </summary>
        RequestMechInitialization = 3478,

        /// <summary>
        /// 普通请求：通知当前机甲行动的场景准备完成。<br />
        /// a1: 机甲行动编号。<br />
        /// 设置行动时段并重建场景标记后发送。
        /// </summary>
        InitializeMechOperation = 3479,

        /// <summary>
        /// 普通请求：确认已收到机甲行动的参加通知。<br />
        /// a1: 机甲行动编号。
        /// </summary>
        NotifyMechParticipation = 3480,

        /// <summary>
        /// 普通请求：报告角色进出机甲行动范围。<br />
        /// a1: 机甲行动编号。<br />
        /// a2: 是否离开行动范围，清除范围记录时也为 1。
        /// </summary>
        UpdateMechRange = 3481,

        /// <summary>
        /// 普通请求：撤回尚未处理的机甲驾驶申请。<br />
        /// a1: 机甲行动编号。
        /// </summary>
        WithdrawMechApplication = 3482,

        /// <summary>
        /// 普通请求：更新机甲行动的离场确认状态。<br />
        /// a1: 机甲行动编号。<br />
        /// a2: 是否进入离场确认状态，重置时为 0。<br />
        /// 弹出离场提示前或更新范围时可传 1。
        /// </summary>
        ConfirmMechRangeExit = 3483,

        /// <summary>
        /// 普通请求：报告机甲行动中新加入场景的对象数量。<br />
        /// a1: 机甲行动编号。<br />
        /// a2: 场景布局实例编号。<br />
        /// a3: 实际新增的对象数量。<br />
        /// 已存在的对象不计入新增数量。
        /// </summary>
        AddMechSceneRecord = 3484,

        /// <summary>
        /// 普通请求：处理机甲行动的地图标记。<br />
        /// a1: 地图标记对应的机甲行动编号。<br />
        /// 处理第 1 类标记时发送。
        /// </summary>
        SetMechMapMarker = 3485,

        /// <summary>
        /// 普通请求：切换区域后同步玩法专用的物品栏。<br />
        /// a1: 要同步的物品栏分组。<br />
        /// - 0: 宇宙探索的任务背包和机甲行动背包。
        /// </summary>
        SyncContentInventory = 3500,

        /// <summary>
        /// 普通请求：报告大规模任务中的战斗对白已开始播放。<br />
        /// a1: 对白编号（MassivePcContentBattleTalk）。<br />
        /// a2: 该对白的子行号。
        /// </summary>
        ReportLargeScaleBattleDialogue = 3600,

        /// <summary>
        /// 普通请求：报告小游戏成功处理了一次操作。<br />
        /// a1: 小游戏处理器编号，割草为 1。<br />
        /// a2: 已完成的操作。<br />
        /// - 1: 开始。<br />
        /// - 2: 结束。<br />
        /// - 3: 强制结束。
        /// </summary>
        ConfirmMinigameOperation = 3700,

        /// <summary>
        /// 普通请求：报告小游戏未能处理操作。<br />
        /// a1: 小游戏处理器编号，割草为 1。
        /// </summary>
        RejectMinigameOperation = 3701,

        /// <summary>
        /// 普通请求：报告割草小游戏中已创建的场景对象数量。<br />
        /// a1: 固定为 0。<br />
        /// a2: 本批实际写入的对象数。<br />
        /// 只计算成功创建的对象。
        /// </summary>
        ReportMowingObjects = 3702,

        /// <summary>
        /// 普通请求：通知割草小游戏的结果界面已关闭。<br />
        /// 主动关闭和等待超时均可触发。
        /// </summary>
        CloseMowingResults = 3750,

        /// <summary>
        /// 普通请求：确认割草小游戏的开始倒计时已触发。
        /// </summary>
        ReportMowingStartCountdown = 3751,

        /// <summary>
        /// 普通请求：确认嫩枝大清扫结束。<br />
        /// a1：0 教学模式结束，1 非教学模式结束，2 收尾期间收到成功通知。
        /// </summary>
        AcknowledgeMowingEnd = 3752,

        /// <summary>
        /// 普通请求：同步割草小游戏的剩余时间计时器。<br />
        /// 剩余时间倒计时触发或界面重置计时时发送。
        /// </summary>
        ReportMowingTimeLeft = 3753,

        /// <summary>
        /// 普通请求：嫩枝大清扫的教学对白结束后发送回执。<br />
        /// a1：教学回执编号，原样返回 ActorControl 0x0EE6 指定的 1 或 2。
        /// </summary>
        AcknowledgeMowingDialogue = 3754,

        /// <summary>
        /// 普通请求：确认已处理割草小游戏的状态特效清理通知。<br />
        /// a1: 原样返回 ActorControl 0x0EE7 的 a1。
        /// </summary>
        AcknowledgeMowingVisuals = 3755,

        /// <summary>
        /// 普通请求：割草交互条件不满足时取消大转圈割草。<br />
        /// a1: 被取消的技能编号，固定为 42038。
        /// </summary>
        CancelMowingInteraction = 3756,

        /// <summary>
        /// 普通请求：清理已登记的大转圈割草动作。<br />
        /// a1: 要清理的技能编号，固定为 42038。
        /// </summary>
        ClearMowingAction = 3757,

        /// <summary>
        /// 普通请求：按对话脚本的要求打开解说页面。<br />
        /// a1: 完整的解说条目编号（Description），例如老主顾交易为 0x37001D。
        /// </summary>
        RequestNestDescription = 3758,

        /// <summary>
        /// 普通请求：打开斗兽奇弈时获取初始资料。
        /// </summary>
        RequestBeastBattleData = 4000,

        /// <summary>
        /// 普通请求：掷骰子并将结果用于聊天。<br />
        /// a1：发送范围。0 说话范围内的玩家（/随机数），2 团队频道（/掷骰）。<br />
        /// a2：点数上限。0 时掷出 0–999，指定上限（2–999）时掷出 1 至该上限。
        /// </summary>
        RollDice = 9000,

        /// <summary>
        /// 普通请求：结束萌宠之王的一批移动指令。<br />
        /// 向选中的宠物逐一发送 2000 后发送一次。
        /// </summary>
        FinishVerminionMoveBatch = 9001,

        /// <summary>
        /// 普通请求：查询妖怪手表图鉴的收集状态。<br />
        /// a1: 图鉴类型编号，固定为 39。
        /// </summary>
        RequestYoKaiWatchLog = 9002,

        /// <summary>
        /// 普通请求：向服务器查询资料或提交需要答复的操作。<br />
        /// a1：用于匹配请求和响应的序号。<br />
        /// a2：操作编号。<br />
        /// - 2: 查询雇员列表和委托时间。<br />
        /// - 3: 查询单个雇员的资料。<br />
        /// - 4: 选择雇员菜单。<br />
        /// - 5: 接受雇员探险委托。<br />
        /// - 6: 取消雇员探险委托。<br />
        /// - 7: 更新雇员职业。<br />
        /// - 8: 记录雇员探险教程进度。<br />
        /// - 9: 设置雇员标志。<br />
        /// - 10、11：查询任务战斗、副本任务的确认选项，后者可含续战选项。<br />
        /// - 15: 查询义军武器属性调整资料。<br />
        /// - 16：提交库啵好运道的刮奖选择。<br />
        /// - 17：收到刮奖结果后请求后续资料。<br />
        /// - 20：刮开幻巧拼图的格子。<br />
        /// - 21: 请求自定义任务目标。<br />
        /// - 22：领取成就奖励。<br />
        /// - 24：查询莫古莫古指南书资料。<br />
        /// a3、a4：随操作变化。<br />
        /// - 3：雇员编号的高 32 位、低 32 位。<br />
        /// - 5：a3 为雇员探险委托编号。<br />
        /// - 7：a3 为职业编号（ClassJob），0 表示重置职业。<br />
        /// - 8：a3 为雇员探险教程标志。<br />
        ///   1 入门，2 重置，4 设置职业，8 设置主手，16 战斗，32 采矿，64 园艺，128 捕鱼，<br />
        ///   256 接受探险，512 完成探险，1024 自由探索委托，2048 投影，4096 染色。<br />
        /// - 9：a3 为雇员标志，2 表示已提示开放“设置雇员特职”。<br />
        /// - 10、11：a3 分别为 QuestBattleResident、InstanceContent 编号。<br />
        ///   a4 为任务脚本指定的开关，默认开启，作用待确认。<br />
        /// - 16：a3 为刮奖格编号（0–3）。<br />
        /// - 20：格子的行号、列号，均从 0 开始。<br />
        /// - 21：a3 为任务内部编号，a4 为附加值，未指定时为 0。<br />
        /// - 22：a3 为成就编号。
        /// </summary>
        RequestCallback = 9003,

        /// <summary>
        /// 普通请求：同步角色显示范围。<br />
        /// a1：0 标准（默认），1 较大，2 最大。
        /// </summary>
        SetDynamicAroundRangeMode = 9005,
    }
}
