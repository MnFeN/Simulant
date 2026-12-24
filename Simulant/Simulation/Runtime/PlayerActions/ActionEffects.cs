using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;

namespace Simulant.Simulation.Runtime.PlayerActions
{
    /// <summary>一个技能结算包。目标在本包判定时登记，并按包内顺序保留。</summary>
    internal sealed class ActionEffects
    {
        private readonly List<(Character Target, List<ActionEffect> Effects)> _hits =
            new List<(Character Target, List<ActionEffect> Effects)>();

        internal Character Caster { get; set; }
        internal ActionRequest Request { get; }
        internal uint ActionId { get; set; }
        internal Character AnimationTarget { get; set; }

        /// <summary>从主判定起算的秒数。</summary>
        internal double Delay { get; }

        /// <summary>后续包在自己的判定节点执行此回调来确定目标和效果。</summary>
        internal Action<ActionEffects> Build { get; set; }

        /// <summary>成功提交本包后执行，例如消耗已使用的预备状态。</summary>
        internal Action AfterResolution { get; set; }

        internal IReadOnlyList<(Character Target, List<ActionEffect> Effects)> Hits => _hits;

        internal void AddHits(IEnumerable<(Character Target, List<ActionEffect> Effects)> hits)
            => _hits.AddRange(hits);

        private ActionEffects(Character caster, ActionRequest request, double delay)
        {
            SimTimeline.ValidateSeconds(delay, nameof(delay));
            Caster = caster;
            Request = request;
            ActionId = request.ActionId;
            AnimationTarget = caster;
            Delay = delay;
        }

        internal static ActionEffects FromRequest(Character caster, ActionRequest request, double delay)
            => new ActionEffects(caster, request, delay);

        /// <summary>返回此目标已有的效果槽。首次登记目标时追加一槽。</summary>
        internal List<ActionEffect> EffectsFor(Character target)
        {
            foreach (var hit in _hits)
                if (hit.Target.Identity == target.Identity)
                    return hit.Effects;

            var effects = new List<ActionEffect>(4);
            _hits.Add((target, effects));
            return effects;
        }

        internal void AddDamage(Character target, byte weaponAttackType)
            => PlayerActionRules.AddDamage(EffectsFor(target), ActionId, weaponAttackType);

        internal void AddDamage(IEnumerable<Character> targets, byte weaponAttackType)
        {
            foreach (var target in targets)
                AddDamage(target, weaponAttackType);
        }

        internal void AddHeal(Character target, uint amount, bool atSource = false)
            => PlayerActionRules.AddHealing(EffectsFor(target), amount, atSource);

        internal void AddHeal(IEnumerable<Character> targets, uint amount)
        {
            foreach (var target in targets)
                AddHeal(target, amount);
        }

        internal void AddMpRecovery(Character target, ushort amount)
            => PlayerActionRules.AddMpRecovery(EffectsFor(target), amount);

        /// <summary>在目标槽附加状态。来源状态仍占用传入的目标槽，实际施加给施放者。</summary>
        internal void AddStatus<T>(Character target, T status, float seconds, ushort effectParam = 0,
            ushort param = 0, bool atSource = false, bool breaksOnDamage = false) where T : struct, Enum
        {
            var effects = EffectsFor(target);
            if (atSource)
                PlayerActionRules.AddSourceStatus(Caster, effects, status, seconds, param, effectParam, breaksOnDamage);
            else
                PlayerActionRules.AddTargetStatus(Caster, target, effects, status, seconds, effectParam, param, breaksOnDamage);
        }

        internal void AddStatus<T>(IEnumerable<Character> targets, T status, float seconds,
            bool breaksOnDamage = false) where T : struct, Enum
        {
            foreach (var target in targets)
                AddStatus(target, status, seconds, breaksOnDamage: breaksOnDamage);
        }

        internal void AddDamageOverTime<T>(IEnumerable<Character> targets, T status, float seconds, ushort amount)
            where T : struct, Enum
        {
            foreach (var target in targets)
                PlayerActionRules.AddHoTDoT(Caster, target, EffectsFor(target), status, seconds, amount);
        }

        internal void AddCombo(Character target, bool succeeded = false)
            => PlayerActionRules.AddWeaponCombo(EffectsFor(target), ActionId, succeeded);
    }

    /// <summary>一次技能执行登记的多个结算包。首包使用原请求序号。</summary>
    internal sealed class ActionEffectPackets
    {
        private readonly Character _caster;
        private readonly ActionRequest _request;
        private readonly List<ActionEffects> _packets = new List<ActionEffects>();

        internal ActionEffectPackets(Character caster, ActionRequest request)
        {
            _caster = caster;
            _request = request;
        }

        internal IReadOnlyList<ActionEffects> Packets => _packets;

        internal ActionEffects Add(double delay)
        {
            var packet = ActionEffects.FromRequest(_caster, _request, delay);
            _packets.Add(packet);
            return packet;
        }
    }
}
