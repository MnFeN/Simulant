namespace Simulant.Simulation.Runtime.PlayerActions
{
    /// <summary>技能结算至首个目标获得状态的秒数，以及后续目标是否依次获得状态。</summary>
    internal readonly struct StatusDelayInfo
    {
        // 未定义的技能采用此默认值。
        internal const float DefaultInitDelay = 0.63f;

        // 此外，已知延时生效的技能可从 Action.AnimationEnd 查 ActionTimeline.Key，
        // 读取对应 chara/action/*.tmb，路径含 [SKL_ID] 时使用施法者的骨架 ID 替换。
        // 取首个启用的 C011 飘字帧，以 (帧数 + 4) / 30 秒的经验公式估算，可得到大多数有判定延迟的技能的延迟。

        // 对于延迟为 0 的立即生效状态无法从中判断；
        // 其他技能绝大多数误差 < 0.04 s，有个别离群值已标注在各职业的字典中。
        // 此方法可用于版本更新后批量整理数据，便于核对统计结果。

        /// <summary>
        /// 技能判定到施加首个状态的延迟。
        /// </summary>
        internal float InitDelay { get; }

        /// <summary>
        /// 多目标施加状态时，每两人之间是否存在 0.133 s 间隔。
        /// </summary>
        internal bool HasGap { get; }

        private StatusDelayInfo(float initDelay, bool hasGap)
        {
            InitDelay = initDelay;
            HasGap = hasGap;
        }

        /// <summary>
        /// 对于单体施加状态的技能，采用此隐式转换以便定义。
        /// 直接用 float 定义初始延迟。
        /// </summary>
        public static implicit operator StatusDelayInfo(float initDelay)
            => new StatusDelayInfo(initDelay, false);

        /// <summary>
        /// 对于多目标施加状态的技能，采用此隐式转换以便定义。
        /// 定义初始延迟，以及是否有多目标判定间隔。
        /// false 表示同时生效，true 表示逐个生效（间隔 0.133 s）。
        /// </summary>
        public static implicit operator StatusDelayInfo((float InitDelay, bool HasGap) info)
            => new StatusDelayInfo(info.InitDelay, info.HasGap);
    }
}
