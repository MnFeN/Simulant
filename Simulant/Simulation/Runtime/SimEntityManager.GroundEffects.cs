using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        internal sealed class GroundEffect
        {
            internal Character Source { get; }
            internal uint ActionId { get; }
            internal Vector3 Position { get; }
            internal float Heading { get; }
            internal ActionArea Area { get; }
            internal double ExpiresAt { get; }
            internal Action<GroundEffect> OnTick { get; }
            internal EntityBase Visual;
            internal bool HasVfx;
            internal SimScheduledAction Expiry;

            internal GroundEffect(Character source, uint actionId, Vector3 position, float heading,
                ActionArea area, double expiresAt, Action<GroundEffect> onTick)
            {
                Source = source;
                ActionId = actionId;
                Position = position;
                Heading = heading;
                Area = area;
                ExpiresAt = expiresAt;
                OnTick = onTick;
            }

            internal bool Contains(Character target)
                => Area.Contains(target.Pos, new Vector2(Position.X, Position.Y), Heading);
        }

        private readonly Dictionary<(EntityIdentity Source, uint Action), GroundEffect> _groundEffects =
            new Dictionary<(EntityIdentity, uint), GroundEffect>();

        /// <summary>以请求落点创建地面效果。重复施放替换同一来源的旧效果，onTick 随统一三秒刻度结算。</summary>
        internal GroundEffect PlaceGroundEffect(Character source, ActionRequest request, double duration, ActionArea? area = null,
            string vfxPath = null, Action<GroundEffect> onTick = null, Action<GroundEffect> onExpire = null, Vector3? position = null)
        {
            SimTimeline.ValidateSeconds(duration, nameof(duration));
            if (duration == 0)
                throw new ArgumentOutOfRangeException(nameof(duration), "地面效果的持续时间必须大于零。");

            lock (_gate)
            {
                EnsureAcceptingEntities();
                var origin = position ?? request.GroundPosition ?? source.Pos3D;
                var shape = area ?? ActionArea.FromAction(request.ActionId, source.HitboxRadius);
                var effect = new GroundEffect(source, request.ActionId, origin, request.Facing,
                    shape, _scheduler.ElapsedSeconds + duration, onTick);
                RemoveGroundEffect(source, request.ActionId);
                _groundEffects.Add((source.Identity, request.ActionId), effect);

                effect.Expiry = _scheduler.Schedule(effect.ExpiresAt, () =>
                {
                    lock (_gate)
                    {
                        if (!_groundEffects.TryGetValue((source.Identity, request.ActionId), out var current) ||
                            !ReferenceEquals(current, effect))
                            return;

                        try
                        {
                            if (_acceptingEntities && source.IsAlive)
                                onExpire?.Invoke(effect);
                        }
                        finally
                        {
                            RemoveGroundEffect(source, request.ActionId);
                        }
                    }
                }, "移除地面效果");
                if (vfxPath != null)
                {
                    effect.HasVfx = true;
                    VfxManager.ShowGroundEffect(vfxPath, effect.Position, effect.Heading, effect);
                }
                return effect;
            }
        }

        /// <summary>创建原生可见的圆形技能区域。区域对象随地面效果一同回收。</summary>
        internal GroundEffect PlaceGroundAreaEffect(Character source, ActionRequest request, double duration, uint baseId,
            float radius, Action<GroundEffect> onTick, Action<GroundEffect> onExpire = null, Vector3? position = null)
        {
            lock (_gate)
            {
                var effect = PlaceGroundEffect(source, request, duration, ActionArea.Circle(radius),
                    onTick: onTick, onExpire: onExpire, position: position);
                var entity = _spawner.SpawnAreaObject(source, baseId, effect.Position, radius);
                _owned.Add(entity);
                effect.Visual = entity;
                return effect;
            }
        }

        internal bool TryGetGroundEffect<TActionEnum>(Character source, TActionEnum actionId, out GroundEffect effect)
            where TActionEnum : struct, Enum
            => TryGetGroundEffect(source, Convert.ToUInt32(actionId), out effect);

        internal bool TryGetGroundEffect(Character source, uint actionId, out GroundEffect effect)
        {
            lock (_gate)
                return _groundEffects.TryGetValue((source.Identity, actionId), out effect) &&
                    source.IsAlive && _scheduler.ElapsedSeconds < effect.ExpiresAt;
        }

        internal void RemoveGroundEffect<TActionEnum>(Character source, TActionEnum actionId)
            where TActionEnum : struct, Enum
            => RemoveGroundEffect(source, Convert.ToUInt32(actionId));

        internal void RemoveGroundEffect(Character source, uint actionId)
        {
            lock (_gate)
            {
                var key = (source.Identity, actionId);
                if (!_groundEffects.TryGetValue(key, out var effect))
                    return;

                effect.Expiry?.Cancel();
                Delete(effect.Visual);
                if (effect.HasVfx)
                    VfxManager.Remove(effect);
                _groundEffects.Remove(key);
            }
        }

        private bool ClearGroundEffects()
        {
            lock (_gate)
            {
                var cleared = true;
                foreach (var effect in _groundEffects.Values.ToArray())
                    if (!TryCleanup(() => RemoveGroundEffect(effect.Source, effect.ActionId)))
                        cleared = false;
                return cleared;
            }
        }
    }
}
