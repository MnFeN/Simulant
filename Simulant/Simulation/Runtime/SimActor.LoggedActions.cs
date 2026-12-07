using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Game.FFCS.Client.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimActor
    {
        internal SimCombatLog CombatLog { get; set; }
        internal Func<uint, Core.Entity.Character> FindLogActor { get; set; }

        public void ExecuteActionEffect<TActionEnum>(TActionEnum actionId, SimActor target, float? heading = null,
            IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null)
            where TActionEnum : struct, Enum
            => ExecuteActionEffect(Convert.ToUInt32(actionId), target, heading, hitTargets, packetTargetCapacity);

        /// <summary>播放原生技能。hitTargets 是机制判定的结算目标，packetTargetCapacity 是实战结算包的目标容量。</summary>
        public void ExecuteActionEffect(uint actionId, SimActor target, float? heading = null,
            IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null)
            => ExecuteActionEffect(actionId, target, heading, hitTargets, packetTargetCapacity, 0);

        internal void ExecuteActionEffect<TActionEnum>(TActionEnum actionId, SimActor target, float? heading,
            IEnumerable<SimActor> hitTargets, int? packetTargetCapacity, float animationLock, bool damageHits = true)
            where TActionEnum : struct, Enum
            => ExecuteActionEffect(Convert.ToUInt32(actionId), target, heading, hitTargets, packetTargetCapacity,
                animationLock, damageHits);

        internal void ExecuteActionEffect(uint actionId, SimActor target, float? heading,
            IEnumerable<SimActor> hitTargets, int? packetTargetCapacity, float animationLock, bool damageHits = true)
        {
            Entity.ExecuteActionEffect(actionId, target?.Entity, heading, animationLock);
            CombatLog?.Ability(Entity, actionId, target?.Entity, null, heading, animationLock, hitTargets, packetTargetCapacity);
            BossBehaviorController?.NoteBossAction(this, actionId, resolved: true, animationLock);
            if (damageHits && hitTargets != null)
                Manager.ResolveDamageHits(hitTargets);
        }

        public void ExecuteActionEffectAt<TActionEnum>(TActionEnum actionId, Vector3 position, float heading,
            float animationLock = 0, IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null, bool damageHits = true)
            where TActionEnum : struct, Enum
            => ExecuteActionEffectAt(Convert.ToUInt32(actionId), position, heading, animationLock, hitTargets,
                packetTargetCapacity, damageHits);

        /// <summary>播放指定落点的技能。如果机制已判定命中名单，传入 hitTargets 以生成逐目标日志。</summary>
        public void ExecuteActionEffectAt(uint actionId, Vector3 position, float heading, float animationLock = 0,
            IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null, bool damageHits = true)
        {
            Entity.ExecuteActionEffectAt(actionId, position, heading, animationLock);
            CombatLog?.Ability(Entity, actionId, null, position, heading, animationLock, hitTargets, packetTargetCapacity);
            BossBehaviorController?.NoteBossAction(this, actionId, resolved: true, animationLock);
            if (damageHits && hitTargets != null)
                Manager.ResolveDamageHits(hitTargets);
        }

        internal void ExecuteDamagingActionAt<TActionEnum>(TActionEnum actionId, Vector3 position,
            IEnumerable<SimActor> hitTargets, uint damage) where TActionEnum : struct, Enum
        {
            var id = Convert.ToUInt32(actionId);
            var targets = hitTargets.ToArray();
            Entity.ExecuteActionEffectAt(id, position, 0);
            Manager.ResolveDamageHits(targets);
            var hits = targets.Select(target => (target.Entity, target.TakeDamage(damage))).ToArray();
            CombatLog?.DamageResults(Entity, id, position, hits);
        }

        public void ActorMove(Vector3 position, float heading, byte speed = 20, ActorMoveFlags flags = ActorMoveFlags.None)
        {
            if (BossBehaviorController != null)
            {
                // 原地 ActorMove 是脚本指定朝向；带位移的是按回放重放的走位。
                if (Vector2.DistanceSquared(new Vector2(position.X, position.Y), Entity.Pos) < 0.01f)
                    BossBehaviorController.NoteScriptFacing(this);
                else
                    BossBehaviorController.NoteScriptDisplacement(this);
            }
            SendActorMove(position, heading, speed, flags);
        }

        /// <summary>移动同步和自动转向使用的发包入口，不视为脚本接管朝向。</summary>
        internal void SendActorMove(Vector3 position, float heading, byte speed = 20, ActorMoveFlags flags = ActorMoveFlags.None)
        {
            Entity.ActorMove(position, heading, speed, flags);
            CombatLog?.Move(Id, position, heading, speed, flags);
        }

        public void ActorSetPos(Vector3 position, float heading)
        {
            BossBehaviorController?.NoteScriptFacing(this);
            Entity.ActorSetPos(position, heading);
            CombatLog?.SetPosition(Id, position, heading);
        }

        public void SetTargetable(bool targetable)
        {
            ActorControl(ActorControlCategory.Targetable, targetable ? 1u : 0u);
            if (targetable)
                BossBehaviorController?.NoteBossTargetable(this);
            else
                BossBehaviorController?.NoteScriptFacing(this);
        }

        /// <summary>向目标显示连线，默认使用第一个连线槽和常用线宽。</summary>
        public void TetherTo(SimActor target, uint tetherId, uint slot = 0, uint width = 15)
            => ActorControl(ActorControlCategory.Tether, slot, tetherId, target.Id, width);

        /// <summary>取消指定槽位的连线。编号为零时取消该槽上的任意连线。</summary>
        public void CancelTether(uint slot = 0, uint tetherId = 0)
            => ActorControl(ActorControlCategory.TetherCancel, slot, tetherId);

        /// <summary>显示新月岛同款的获取宝物弹窗，物品名称和图标由客户端查表。</summary>
        public void ShowTreasureItem(uint itemId, uint quantity)
            => ActorControl(ActorControlCategory.ShowTreasureItem, 2, itemId, quantity);

        /// <summary>显示物品获得的系统日志和飘字，并播放获取音效。</summary>
        public void ShowItemGain(uint itemId, uint quantity)
        {
            const uint itemGainSound = 18;
            ActorControl(ActorControlCategory.ShowItemGain, itemId, quantity);
            if (itemId != 0 && quantity != 0)
                UIGlobals.PlaySoundEffect(itemGainSound);
        }

        /// <summary>调用普通 ActorControl，按类别生成解析插件或 OverlayPlugin 对应的日志。</summary>
        public IntPtr ActorControl(ActorControlCategory category, uint a1 = 0, uint a2 = 0, uint a3 = 0, uint a4 = 0)
        {
            var result = Entity.ActorControl(category, a1, a2, a3, a4);
            if (CombatLog?.Enabled != true)
                return result;

            switch (category)
            {
                case ActorControlCategory.CancelCast when a3 != 0 && a4 == 1:
                    CombatLog.Cancel(Entity, a3);
                    break;
                case ActorControlCategory.TargetIcon when a1 != 0:
                    CombatLog.Icon(Id, Entity, a1, a2, a3, a4);
                    break;
                case ActorControlCategory.Targetable:
                    CombatLog.Targetable(Id, Entity, a1);
                    break;
                case ActorControlCategory.Tether:
                    CombatLog.Tether(Id, Entity, a3, FindLogActor?.Invoke(a3), a1, a2, a4);
                    break;
            }

            CombatLog.ActorControl(Id, category, a1, a2, a3, a4);
            return result;
        }

        internal void NpcYell(ushort name, ushort text)
        {
            EnsureActive();
            PacketDispatcher.HandleNpcYellPacket(Id, name, text);
            CombatLog?.NpcYell(Id, name, text);
        }

        /// <summary>调用 ActorControlSelf 的共享原生处理函数，按包类型生成日志。</summary>
        public IntPtr ActorControlSelf(ActorControlCategory category, uint a1 = 0, uint a2 = 0, uint a3 = 0,
            uint a4 = 0, uint a5 = 0, uint a6 = 0, uint a7 = 0, uint a8 = 0)
        {
            EnsureActive();
            var result = PacketDispatcher.HandleActorControl(Id, category, a1, a2, a3, a4, a5, a6, a7, a8, SimCombatLog.NoTarget, 0);
            CombatLog?.ActorControlSelf(Id, category, a1, a2, a3, a4, a5, a6);
            return result;
        }
    }
}
