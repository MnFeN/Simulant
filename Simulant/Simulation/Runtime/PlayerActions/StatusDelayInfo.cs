namespace Simulant.Simulation.Runtime.PlayerActions
{
    /// <summary>覆盖首目标的状态施加延迟，以及后续目标是否依次施加。</summary>
    internal readonly struct StatusDelayInfo
    {
        // 缺少可用命中时序时采用此默认值。
        internal const float DefaultInitDelay = 0.63f;

        /// <summary>
        /// 技能判定到施加首个状态的延迟。0 表示立即施加，空值从技能资源读取。
        /// </summary>
        internal float? InitDelay { get; }

        /// <summary>
        /// 是否按原始目标槽和技能资源的间隔依次施加状态。
        /// </summary>
        internal bool HasGap { get; }

        private StatusDelayInfo(float? initDelay, bool hasGap)
        {
            InitDelay = initDelay;
            HasGap = hasGap;
        }

        /// <summary>指定初始施加延迟，各目标同时施加。</summary>
        public static implicit operator StatusDelayInfo(float initDelay)
            => new StatusDelayInfo(initDelay, false);

        /// <summary>指定目标间隔开关，初始延迟取自技能资源。</summary>
        public static implicit operator StatusDelayInfo(bool hasGap)
            => new StatusDelayInfo(null, hasGap);

        /// <summary>同时指定初始延迟与目标间隔开关。</summary>
        public static implicit operator StatusDelayInfo((float InitDelay, bool HasGap) info)
            => new StatusDelayInfo(info.InitDelay, info.HasGap);
    }
}
