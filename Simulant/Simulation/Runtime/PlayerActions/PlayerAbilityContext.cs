namespace Simulant.Simulation.Runtime.PlayerActions
{
    /// <summary>副本对本次技能单个目标额外指定的结算规则。</summary>
    internal enum PlayerAbilityResolution
    {
        Normal,
        /// <summary>对目标无效，直接伤害和施加到目标的状态均不生效。</summary>
        Ineffective,
        /// <summary>伤害按零结算，不依赖直伤命中的独立状态仍可施加。</summary>
        ZeroDamage
    }

    /// <summary>本机技能结算前的单个目标。宠物技能按主人判定，持续伤害每跳重新判定。</summary>
    internal readonly struct PlayerAbilityContext
    {
        internal SimActor Source { get; }
        internal SimActor Target { get; }
        /// <summary>实际结算的技能编号，持续伤害每跳判定时为 0。</summary>
        internal uint ActionId { get; }
        /// <summary>持续伤害的状态编号，技能直接结算时为 0。</summary>
        internal ushort StatusId { get; }
        internal bool IsAutoAttack { get; }
        internal bool IsPeriodic => StatusId != 0;

        internal PlayerAbilityContext(SimActor source, SimActor target, uint actionId, bool isAutoAttack = false,
            ushort statusId = 0)
        {
            Source = source;
            Target = target;
            ActionId = actionId;
            IsAutoAttack = isAutoAttack;
            StatusId = statusId;
        }
    }
}
