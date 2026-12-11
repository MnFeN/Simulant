using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Simulation.Timeline;
using System;
using System.Numerics;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime.PlayerActions
{
    /// <summary>自身状态生效后持续发动，直到移动、转向、使用其他技能或状态到期，如骑士的武装戍卫。</summary>
    /// <remarks>职业在状态钩子中依次调用 <see cref="OnApplied"/>、<see cref="Tick"/>、<see cref="OnSourceAction"/> 和 <see cref="Reset"/>。</remarks>
    internal sealed class StationaryStatus<TStatusEnum> where TStatusEnum : struct, Enum
    {
        private readonly TStatusEnum _status;
        private readonly double _interval;
        private (Vector2 Pos, float Heading)? _origin;
        private SimScheduledAction _pending;

        /// <param name="interval">持续发动的间隔，单位为秒。0 表示随公共三秒刻度。</param>
        internal StationaryStatus(TStatusEnum status, double interval = 0)
        {
            _status = status;
            _interval = interval;
        }

        /// <summary>在目标槽登记延后施加的自身状态，以生效时的位置和朝向开始检测。</summary>
        /// <param name="onApply">状态实际施加时执行一次，如在施放位置生成区域。</param>
        internal void ApplyAfterAction(ActionEffects packet, Character slotTarget, float seconds, ushort param = 0,
            ushort effectParam = 0, Action onApply = null)
        {
            Stop(packet.Caster);
            packet.AddStatusEffect(slotTarget, Convert.ToUInt16(_status), seconds, effectParam, param, atSource: true,
                breaksOnDamage: false, tickInterval: _interval, onScheduled: pending => _pending = pending, onApply: onApply);
        }

        /// <summary>状态生效时记录位置和朝向，并停止自动攻击。</summary>
        internal void OnApplied(Character player)
        {
            _pending = null;
            _origin = (player.Pos, player.Heading);
            player.ActorControl(ActorControlCategory.AutoAttack, 0);
        }

        /// <summary>状态刻度时先检查站位，仍在持续发动时返回 true。</summary>
        internal bool Tick(Character player)
        {
            Update(player);
            return _origin.HasValue;
        }

        /// <summary>成功结算自动攻击以外的本机技能时停止发动。</summary>
        internal void OnSourceAction(Character player, PlayerActionResult result)
        {
            if (!result.IsAutoAttack)
                Stop(player);
        }

        internal void Update(Character player)
        {
            if (!_origin.HasValue)
                return;

            var (pos, heading) = _origin.Value;
            if (!TryGetStatus(player, _status, out _))
                Reset();
            else if (player.HP == 0 || player.Native.CastInfo.IsCasting ||
                Vector2.DistanceSquared(pos, player.Pos) > 0.0001f ||
                AngleBetween(heading, player.Heading) > 0.001)
                Stop(player);
        }

        internal void Stop(Character player)
        {
            var active = _origin.HasValue;
            Reset();
            if (active)
                RemoveStatus(player, _status);
        }

        /// <summary>结束检测，并取消尚未生效的状态。</summary>
        internal void Reset()
        {
            _origin = null;
            _pending?.Cancel();
            _pending = null;
        }
    }
}
