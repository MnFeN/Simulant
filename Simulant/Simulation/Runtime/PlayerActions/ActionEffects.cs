using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;

namespace Simulant.Simulation.Runtime.PlayerActions
{
    /// <summary>一个技能结算包。目标在本包判定时登记，并按包内顺序保留。</summary>
    internal sealed class ActionEffects
    {
        private readonly List<(Character Target, List<ActionEffect> Effects)> _hits =
            new List<(Character Target, List<ActionEffect> Effects)>();
        private readonly List<ActionStatus> _statuses = new List<ActionStatus>();

        internal Character Caster { get; set; }
        internal ActionRequest Request { get; }
        internal uint ActionId { get; set; }
        internal Character AnimationTarget { get; set; }

        /// <summary>本包状态的施加者，默认为施放者。宠物包可由召唤者施加。</summary>
        internal Character StatusSource { get; private set; }

        /// <summary>技能演出和判定使用的落点，默认取请求的地面坐标。</summary>
        internal Vector3? Position { get; set; }

        /// <summary>从主判定起算的秒数。</summary>
        internal double Delay { get; }

        /// <summary>后续包在自己的判定节点执行此回调来确定目标和效果。</summary>
        internal Action<ActionEffects> Build { get; set; }

        /// <summary>成功提交本包后执行。参数为本包的判定时刻（调度器秒数），供后续结算计时。</summary>
        internal Action<double> AfterResolution { get; set; }

        internal IReadOnlyList<(Character Target, List<ActionEffect> Effects)> Hits => _hits;

        /// <summary>本包登记的状态，随本包结算按目标槽顺序施加。</summary>
        internal IReadOnlyList<ActionStatus> Statuses => _statuses;

        internal void AddHits(IEnumerable<(Character Target, List<ActionEffect> Effects)> hits)
            => _hits.AddRange(hits);

        // actionId 不一定是 request.ActionId，如大舞判定时实际先后有两个技能判定包，但只有一个请求；宠物技能包和时间轴触发的结算也没有请求。
        private ActionEffects(Character caster, ActionRequest request, uint actionId, double delay)
        {
            SimTimeline.ValidateSeconds(delay, nameof(delay));
            Caster = caster;
            StatusSource = caster;
            Request = request;
            ActionId = actionId;
            AnimationTarget = caster;
            Position = request?.GroundPosition;
            Delay = delay;
        }

        internal static ActionEffects FromRequest(Character caster, ActionRequest request, double delay)
            => new ActionEffects(caster, request, request.ActionId, delay);

        /// <summary>创建宠物发出的独立结算包，没有请求序号。状态由 <paramref name="statusSource"/> 施加。</summary>
        internal static ActionEffects FromPet<TAction>(SimActor pet, TAction action, Character statusSource)
            where TAction : struct, Enum
            => new ActionEffects(pet.Entity, null, Convert.ToUInt32(action), 0) { StatusSource = statusSource };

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

        /// <summary>按指定伤害量附加伤害，用于随量谱或状态改变威力的技能。</summary>
        internal void AddDamage(Character target, byte weaponAttackType, uint amount)
            => PlayerActionRules.AddDamage(EffectsFor(target), ActionId, weaponAttackType, amount);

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

        internal void AddMpRecovery(Character target, ushort amount, bool atSource = true)
            => PlayerActionRules.AddMpRecovery(EffectsFor(target), amount, atSource);

        /// <summary>在目标槽附加状态。来源状态仍占用传入的目标槽，实际施加给施放者。</summary>
        /// <param name="value">随本次施放保存的数值，状态事件经钩子参数读出。</param>
        /// <param name="onApply">状态实际施加时执行一次。</param>
        internal void AddStatus<T>(Character target, T status, float seconds, ushort effectParam = 0,
            ushort param = 0, bool atSource = false, bool breaksOnDamage = false, uint value = 0, Action onApply = null)
            where T : struct, Enum
            => AddStatusEffect(target, Convert.ToUInt16(status), seconds, effectParam, param, atSource, breaksOnDamage,
                value: value, onApply: onApply);

        internal void AddStatus<T>(IEnumerable<Character> targets, T status, float seconds,
            bool breaksOnDamage = false) where T : struct, Enum
        {
            foreach (var target in targets)
                AddStatus(target, status, seconds, breaksOnDamage: breaksOnDamage);
        }

        /// <summary>在目标槽附加随公共三秒刻度结算的持续伤害或治疗状态。</summary>
        internal void AddHoTDoT<T>(Character target, T status, float seconds, ushort amount, bool isHealing = false,
            ushort param = 0) where T : struct, Enum
            => AddStatusEffect(target, Convert.ToUInt16(status), seconds, 0, param, false, false, amount, isHealing);

        internal void AddDamageOverTime<T>(IEnumerable<Character> targets, T status, float seconds, ushort amount)
            where T : struct, Enum
        {
            foreach (var target in targets)
                AddHoTDoT(target, status, seconds, amount);
        }

        /// <summary>在目标槽登记状态，并写入对应的状态效果项。</summary>
        /// <param name="periodicAmount">每次刻度结算的持续伤害或治疗量，0 表示没有持续效果。</param>
        /// <param name="tickInterval">状态自行计时的刻度间隔，0 表示随公共三秒刻度。</param>
        /// <param name="onScheduled">状态延后施加时取得其调度节点，可用于生效前取消。</param>
        internal void AddStatusEffect(Character target, ushort status, float seconds, ushort effectParam, ushort param,
            bool atSource, bool breaksOnDamage, uint periodicAmount = 0, bool periodicHealing = false,
            double tickInterval = 0, Action<SimScheduledAction> onScheduled = null, uint value = 0, Action onApply = null)
        {
            var effects = EffectsFor(target);
            var entities = PlayerActionRules.Entities;
            var source = entities.Attach(StatusSource);
            _statuses.Add(new ActionStatus
            {
                Source = source,
                Target = atSource ? source : entities.Attach(target),
                Id = status,
                Seconds = seconds,
                Param = param,
                BreaksOnDamage = breaksOnDamage,
                PeriodicAmount = periodicAmount,
                PeriodicHealing = periodicHealing,
                TickInterval = tickInterval,
                HitEffects = effects,
                OnScheduled = onScheduled,
                Value = value,
                OnApply = onApply
            });
            effects.Add(PlayerActionRules.CreateStatusEffect(status, param, effectParam, atSource));
        }

        /// <summary>移除施放者自身的状态，并在目标槽记录移除效果。</summary>
        internal void RemoveSourceStatus<T>(Character target, T status) where T : struct, Enum
            => PlayerActionRules.RemoveSourceStatus(Caster, EffectsFor(target), status);

        /// <summary>在目标槽用 0x3E 效果项记录量谱变化。调用方负责写入职业量谱字段。</summary>
        internal void AddGauge(Character target, ushort resource, byte amount, bool atSource = true,
            byte secondaryAmount = 0)
            => PlayerActionRules.AddGaugeEffect(EffectsFor(target), resource, amount, atSource, secondaryAmount);

        internal void AddCombo(Character target, bool succeeded = false)
            => PlayerActionRules.AddWeaponCombo(EffectsFor(target), ActionId, succeeded);

        /// <summary>以指定技能更新连击，用于强化版技能沿用基础技能连击的情况。</summary>
        internal void AddCombo<TAction>(Character target, TAction action, bool succeeded = false) where TAction : struct, Enum
            => PlayerActionRules.AddWeaponCombo(EffectsFor(target), action, succeeded);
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
