using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions
{
    /// <summary>自身状态生效后持续发动，直到移动、转向、使用其他技能或状态到期，如骑士的武装戍卫。</summary>
    internal sealed class StationaryStatus<TStatusEnum> where TStatusEnum : struct, Enum
    {
        // 国服 7.58 回放中，武装戍卫、即兴表演和默想的自身状态通常在技能结算约 0.6 秒后生效。
        private const double DefaultApplyDelay = 0.6;

        private readonly TStatusEnum _status;
        private (Vector2 Pos, float Heading)? _origin;
        private SimScheduledAction _scheduled;

        internal StationaryStatus(TStatusEnum status) => _status = status;

        /// <summary>延后施加自身状态，以生效时的位置和朝向开始检测。省略间隔时使用全局三秒刻度。</summary>
        internal void ApplyAfterAction(Character player, List<ActionEffect> effects, float seconds, Action tick,
            double interval = 0, ushort param = 0, ushort effectParam = 0,
            double delay = DefaultApplyDelay, Action onApply = null)
        {
            Stop(player);
            effects.Add(CreateStatusEffect(Convert.ToUInt16(_status), param, effectParam, atSource: true));
            var scheduler = Entities.Scheduler;
            _scheduled = scheduler.ScheduleAfter(delay, () =>
            {
                _scheduled = null;
                if (!player.IsAlive || player.HP == 0)
                    return;

                ApplyStatus(player, player, _status, seconds, param);
                _origin = (player.Pos, player.Heading);
                player.ActorControl(ActorControlCategory.AutoAttack, 0);
                ObserveStatus(player, player, _status, onAction: (_, result) =>
                {
                    if (!result.IsAutoAttack)
                        Stop(player);
                }, onExpire: _ => Reset(), onTick: interval == 0 ? (Action<Character>)(_ => Tick()) : null);

                onApply?.Invoke();
                if (interval > 0)
                    _scheduled = scheduler.ScheduleAfter(interval, Tick, "持续发动本机技能");
            }, "施加本机持续发动状态");

            void Tick()
            {
                Update(player);
                if (!_origin.HasValue)
                    return;
                tick();
                if (interval > 0)
                    _scheduled = scheduler.ScheduleAfter(interval, Tick, "持续发动本机技能");
            }
        }

        internal void Update(Character player)
        {
            if (!_origin.HasValue)
                return;

            var (pos, heading) = _origin.Value;
            if (!TryGetStatus(player, player, _status, out _))
                Reset();
            else if (player.HP == 0 || player.Native.CastInfo.IsCasting ||
                Vector2.DistanceSquared(pos, player.Pos) > 0.0001f ||
                Math.Abs(Math.IEEERemainder(player.Heading - heading, 2 * Math.PI)) > 0.001)
                Stop(player);
        }

        internal void Stop(Character player)
        {
            var active = _origin.HasValue;
            Reset();
            if (active)
                RemoveStatus(player, _status);
        }

        internal void Reset()
        {
            _origin = null;
            _scheduled?.Cancel();
            _scheduled = null;
        }
    }
}
