using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Game.FFCS.Client.UI;
using System;
using System.Numerics;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimActor
    {
        internal SimCombatLog CombatLog { get; set; }
        internal Func<uint, Core.Entity.Character> FindLogActor { get; set; }

        public void ActorMove(Vector3 position, float heading, byte speed = 20, ActorMoveFlags flags = ActorMoveFlags.None)
        {
            Entity.ActorMove(position, heading, speed, flags);
            CombatLog?.Move(Id, position, heading, speed, flags);
        }

        public void ActorSetPos(Vector3 position, float heading)
        {
            Entity.ActorSetPos(position, heading);
            CombatLog?.SetPosition(Id, position, heading);
        }

        public void SetTargetable(bool targetable)
            => ActorControl(ActorControlCategory.Targetable, targetable ? 1u : 0u);

        internal void SetModelState(byte state) => ActorControl(ActorControlCategory.SetModelState, state);

        internal void SetModelAttributes(byte flags) => ActorControl(ActorControlCategory.SetModelAttributes, flags);

        /// <summary>在原实体上开始变身。多名角色交换形态时，先依次播放变身，再同步各自的状态。</summary>
        internal void BeginFormChange(EntityDef definition)
        {
            ActorControl(ActorControlCategory.StanceChange, definition.Form.StanceId);
            ActorControl(ActorControlCategory.GainEffect, definition.Form.Status.Id, definition.TransformationId);
        }

        internal void SetFormStatus(EntityDef definition)
            => SetStatus(definition.Form.Status, definition.TransformationId, this);

        /// <summary>播放角色动作时间轴。</summary>
        public void PlayTimeline(uint timeline) => ActorControl(ActorControlCategory.PlayActionTimeline, timeline);

        /// <summary>从指定帧接续已开始的动作，不补发起播时的 ActorControl 日志。</summary>
        internal void PlayTimelineFromFrame(ushort timeline, float startFrame) => Entity.PlayTimelineFromFrame(timeline, startFrame);

        public void PlayVoice(uint voice) => ActorControl(ActorControlCategory.PlayVoiceLine, voice);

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
