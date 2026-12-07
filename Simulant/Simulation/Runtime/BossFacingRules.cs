using System;
using System.Collections.Generic;

namespace Simulant.Simulation.Runtime
{
    /// <summary>
    /// 首领 AI 何时面向一仇的规则，由副本内容按回放归纳。
    /// 实战首领只在 AI 战斗循环里转向一仇；脚本演出、跳跃、预转向和多数机制读条期间保持脚本朝向。
    /// </summary>
    public sealed class BossFacingRules
    {
        /// <summary>回放中 AI 动作结束到首次转向一仇的常见间隔下限。</summary>
        public const double DefaultResumeDelay = 2;

        private readonly HashSet<uint> _resumeAfter;
        private readonly HashSet<uint> _continueDuring;
        private readonly HashSet<uint> _autoAttacks;

        /// <param name="resumeAfter">结束后回到 AI 循环的技能；读条期间也不中断循环。</param>
        /// <param name="continueDuring">只在 AI 循环里施放时不中断循环、本身不开启循环的技能。</param>
        /// <param name="autoAttacks">普攻属于 AI 循环本身，不改变循环状态。</param>
        /// <param name="followOnEngage">首次可选中后进入 AI 循环。</param>
        /// <param name="resumeDelay">AI 动作结束后多久恢复转向；动画锁更长时以动画锁为准。</param>
        public BossFacingRules(IEnumerable<uint> resumeAfter, IEnumerable<uint> continueDuring = null,
            IEnumerable<uint> autoAttacks = null, bool followOnEngage = false, double resumeDelay = DefaultResumeDelay)
        {
            if (double.IsNaN(resumeDelay) || double.IsInfinity(resumeDelay) || resumeDelay < 0)
                throw new ArgumentOutOfRangeException(nameof(resumeDelay));

            _resumeAfter = new HashSet<uint>(resumeAfter ?? throw new ArgumentNullException(nameof(resumeAfter)));
            _autoAttacks = new HashSet<uint>(autoAttacks ?? Array.Empty<uint>());
            _continueDuring = new HashSet<uint>(continueDuring ?? Array.Empty<uint>());
            _continueDuring.UnionWith(_resumeAfter);
            FollowOnEngage = followOnEngage;
            ResumeDelay = resumeDelay;
        }

        public bool FollowOnEngage { get; }
        public double ResumeDelay { get; }

        internal bool ResumesAfter(uint actionId) => _resumeAfter.Contains(actionId);
        internal bool ContinuesDuring(uint actionId) => _continueDuring.Contains(actionId);
        internal bool IsAutoAttack(uint actionId) => _autoAttacks.Contains(actionId);
    }
}
