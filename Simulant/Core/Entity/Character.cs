using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Game.Object;
using Simulant.Game.FFCS.Client.Network;
using System;
using System.Numerics;
using NativeCharacter = Simulant.Game.FFCS.Client.Game.Character.Character;

namespace Simulant.Core.Entity
{
    public sealed partial class Character : EntityBase
    {
        private readonly object _baseTimelineGate = new object();
        private long _baseTimelineVersion;
        internal new NativeCharacter Native => base.Native.Ptr.As<NativeCharacter>();

        internal Character(EntityRegistry registry, EntityIdentity identity, EntityObservation observation)
            : base(registry, identity, observation)
        {
        }

        public uint Hp
        {
            get => Native.Health;
            set => Native.Health.Set(value);
        }
        public uint MaxHp
        {
            get => Native.MaxHealth;
            set => Native.MaxHealth.Set(value);
        }
        public uint Mp
        {
            get => Native.Mana;
            set => Native.Mana.Set(value);
        }
        public uint MaxMp
        {
            get => Native.MaxMana;
            set => Native.MaxMana.Set(value);
        }

        /// <summary>通过原生收包更新血蓝量，保留全部状态；仅用于网络角色。</summary>
        public void SetNetworkVitals(uint hp, ushort? mp = null)
            => SetNetworkVitals(hp, mp, null, null);

        /// <summary>通过原生状态更新同步指定的血蓝和等级，省略的字段沿用当前值。</summary>
        internal void SetNetworkVitals(uint? hp, ushort? mp, byte? level, byte? syncedLevel)
        {
            if (PacketDispatcher.HandleStatusEffectListDoublePacketFuncPtr == IntPtr.Zero)
                throw new InvalidOperationException("原生角色状态更新函数尚未定位。");

            var native = Native;
            ushort index = native.ObjectIndex;

            if ((ObjectKind != ObjectKind.Pc && ObjectKind != ObjectKind.BattleNpc) || index >= 200 || index % 2 != 0)
                throw new InvalidOperationException("只有战斗实体列表中的网络玩家或战斗 NPC 可以接收血量更新。");

            uint maxHp = native.MaxHealth, maxMp = native.MaxMana;
            var currentHp = hp ?? native.Health.Get();
            uint currentMp = mp.HasValue ? mp.Value : (uint)native.Mana;

            if (currentHp > maxHp)
                throw new ArgumentOutOfRangeException(nameof(hp), "当前血量不能超过血量上限。");

            if (currentMp > maxMp)
                throw new ArgumentOutOfRangeException(nameof(mp), "当前魔力不能超过魔力上限。");

            if (maxMp > ushort.MaxValue)
                throw new InvalidOperationException("角色魔力上限超出状态更新包的范围。");

            var packet = new StatusEffectListDoublePacket
            {
                ClassJob = (byte)(Job)native.ClassJob,
                Level = level ?? native.Level.Get(),
                Level_2 = syncedLevel ?? native.Level.Get(),
                CurrentHP = currentHp,
                MaxHP = maxHp,
                CurrentMP = (ushort)currentMp,
                MaxMP = (ushort)maxMp,
                DamageShield = native.ShieldValue
            };
            // 状态内存每槽 16 字节，包内每槽 12 字节；来源在网络包中使用实体 ID。
            var statuses = native.StatusManager.ReadStatusTable();

            if (statuses == null || statuses.Length != StatusEffectListDoublePacket.StatusCount * StatusManager.StatusSize)
                throw new InvalidOperationException("读取角色完整状态失败，未发送血量更新。");

            for (var i = 0; i < StatusEffectListDoublePacket.StatusCount; i++)
            {
                var offset = i * StatusManager.StatusSize;
                packet.SetStatus(i, new StatusEffectListStatus
                {
                    StatusId = StatusManager.ReadStatusId(statuses, offset),
                    Param = BitConverter.ToUInt16(statuses, offset + 2),
                    RemainingTime = BitConverter.ToSingle(statuses, offset + 4),
                    SourceEntityId = BitConverter.ToUInt32(statuses, offset + 8)
                });
            }

            PacketDispatcher.HandleStatusEffectListDoublePacket(Native.EntityId, packet);
        }

        public byte Level
        {
            get => Native.Level;
            set => Native.Level.Set(value);
        }
        public Job Job
        {
            get => Native.ClassJob;
            set => Native.ClassJob.Set(value);
        }
        public CharacterModes Mode => Native.Mode;
        public byte ModeParam => Native.ModeParam;
        public bool IsWeaponDrawn => Native.Timeline.IsWeaponDrawn;

        // 本机动作状态。读条请求序号能区分连续咏唱同一个技能。
        internal bool IsJumping => Conditions.Instance().Jumping;
        internal uint? CastingSequence
        {
            get
            {
                var cast = Native.CastInfo;
                return cast.IsCasting ? (uint)cast.SourceSequence : (uint?)null;
            }
        }

        /// <summary>通过 ActorControlTarget 更新角色的攻击目标；空目标表示取消选择。</summary>
        public void SetNetworkTarget(Character target)
        {
            var id = target == null ? 0xE0000000u : (uint)target.Native.EntityId;
            // Sapphire Chara::changeTarget：目标位于包尾 targetId，不能填在 a1 中。
            // https://github.com/SapphireServer/Sapphire/blob/master/src/world/Actor/Chara.cpp
            PacketDispatcher.HandleActorControl(Native.EntityId, ActorControlCategory.SetTarget,
                0, 0, 0, 0, 0, 0, 0, 0, id, 0);
        }

        public uint CastingActionId
        {
            get
            {
                var castInfo = Native.CastInfo;
                return castInfo.IsCasting ? (uint)castInfo.ActionId : 0;
            }
        }

        public void SetMode(CharacterModes mode, byte modeParam = 0) => Native.SetMode(mode, modeParam);
        public bool HasStatus<TStatusEnum>(TStatusEnum statusId)
            where TStatusEnum : struct, Enum
            => HasStatus(Convert.ToUInt32(statusId));

        public bool HasStatus(uint statusId) => Native.HasStatus(statusId);

        /// <summary>仅停止本地状态循环特效，不移除状态；回返头顶图标使用默认的主槽。</summary>
        public void ClearStatusLoopVfx(bool secondary = false)
        {
            var native = Native;
            native.Vfx.SetVfxData(secondary ? 3 : 2, IntPtr.Zero);
            native.StatusManager.GetLoopVfxId(secondary).Set(0);
        }

        public void Knockback(float angle, float distance, float duration, byte a5 = 0, int a6 = 0)
            => Native.Knockback(angle, distance, duration, a5, a6);

        public void PlayBlendTimeline(ushort timelineId)
        {
            if (timelineId != 0)
                Native.Timeline.TimelineSequencer.PlayTimeline(timelineId);
        }

        internal void PlayTimelineFromFrame(ushort timelineId, float startFrame)
            => Native.Timeline.TimelineSequencer.PlayTimelineFromFrame(timelineId, startFrame);

        public void PlayBaseTimeline(ushort timelineId, bool interrupt = true)
        {
            if (timelineId == 0)
                return;

            lock (_baseTimelineGate)
            {
                var native = Native;
                _baseTimelineVersion++;
                native.SetMode(CharacterModes.AnimLock, 0);
                native.Timeline.BaseOverride.Set(timelineId);

                if (interrupt)
                    native.Timeline.TimelineSequencer.PlayTimeline(timelineId);
            }
        }

        public void ResetBaseTimeline()
        {
            lock (_baseTimelineGate)
            {
                var native = Native;
                _baseTimelineVersion++;
                native.Timeline.BaseOverride.Set(0);
                native.SetMode(CharacterModes.Normal, 0);
            }
        }

        /// <summary>返回本次动画的版本，供行为结束时确认基础动画仍属于自己。</summary>
        internal long PlayOwnedBaseTimeline(ushort timelineId)
        {
            lock (_baseTimelineGate)
            {
                PlayBaseTimeline(timelineId);
                return _baseTimelineVersion;
            }
        }

        /// <summary>只释放本次设置的覆盖，并恢复仍匹配的动画锁定模式，不修改读条状态。</summary>
        internal bool ResetOwnedBaseTimeline(ushort timelineId, long version)
        {
            lock (_baseTimelineGate)
            {
                var native = Native;

                if (version != _baseTimelineVersion || native.Timeline.BaseOverride != timelineId)
                    return false;

                _baseTimelineVersion++;
                native.Timeline.BaseOverride.Set(0);

                if (native.Mode == CharacterModes.AnimLock && native.ModeParam == 0)
                    native.SetMode(CharacterModes.Normal, 0);

                return true;
            }
        }

        // 曾用 BattleChara.CastInfo 让实体开始读条，可兼容类似 GPose 途径生成的本地实体（slot > 200）。
        // 沿 HandleActorCastPacket 查到初始化 CastInfo 的调用，
        // 先写 ActionType、ActionId、CurrentCastTime = 0、BaseCastTime 和 TotalCastTime = 基础时长 + 追加时长。
        // 有目标时写入 TargetId 和 TargetLocation ，最后置 IsCasting。
        // 角色的逐帧更新根据 IsCasting 推进 CurrentCastTime，界面据此自动显示读条。
        // 手写路径需另外负责预兆，到期时通过 ActionEffect 或 ClearCastAnimationAndState 收尾。

        /// <summary>
        /// 编码 ActorCast 包并调用原生收包函数。位置使用 ACT 坐标，朝向使用弧度，时间使用秒。
        /// </summary>
        internal void ActorCast(ushort spellId, ActionType actionType, float omenDelay, uint actionId, float castTime,
            uint targetEntityId, float rotation, bool interruptible, Vector3 targetPos)
        {
            var slot = Identity.Slot;
            if (slot < 2 || slot >= 200 || (slot & 1) != 0)
                throw new InvalidOperationException("模拟读条只支持非本机的网络战斗角色。");

            // 读条包以 0.1 秒为单位，延迟四舍五入到最接近的刻度。
            var encodedOmenDelay = (byte)Math.Min(Math.Max(omenDelay * 10, 0), byte.MaxValue);

            PacketDispatcher.HandleActorCastPacket(Native.EntityId, new ActorCastPacket
            {
                SpellId = spellId,
                ActionType = (byte)actionType,
                OmenDelay = encodedOmenDelay,
                ActionId = actionId,
                CastTime = castTime,
                TargetEntityId = targetEntityId,
                RotationInt = PacketCodec.EncodeUShortHeading(rotation),
                Interruptible = interruptible,
                PosX = PacketCodec.EncodeUShortCoord(targetPos.X),
                PosY = PacketCodec.EncodeUShortCoord(targetPos.Z),
                PosZ = PacketCodec.EncodeUShortCoord(targetPos.Y)
            });
        }

        /// <summary>只结束调用者开始的技能，避免旧完成节点打断另一条读条。</summary>
        // 可考虑将所有 Cast 都用 ActionEffect 衔接，会自动终止动画等
        public bool FinalizeCast<TActionEnum>(TActionEnum expectedActionId)
            where TActionEnum : struct, Enum
            => FinalizeCast(Convert.ToUInt32(expectedActionId));

        public bool FinalizeCast(uint expectedActionId)
        {
            var native = Native;
            var castInfo = native.CastInfo;

            // 收到演出包后，原生客户端仍会显示尚未走完的追加读条。
            if (expectedActionId == 0 || castInfo.ActionId != expectedActionId ||
                (!castInfo.IsCasting && castInfo.TotalCastTime <= castInfo.CurrentCastTime))
                return false;

            native.ClearCastAnimationAndState(castInfo.ActionType, expectedActionId);
            return true;
        }

        /// <summary>通过原生瞬移处理同步角色、显示对象与移动状态；位置使用 ACT 坐标。</summary>
        public void ActorSetPos(Vector3 pos, float heading) => ActorSetPos(pos, heading, null);

        internal void ActorSetPos(Vector3 pos, float heading, uint? layerFilterKey)
        {
            if (float.IsNaN(pos.X) || float.IsInfinity(pos.X) ||
                float.IsNaN(pos.Y) || float.IsInfinity(pos.Y) ||
                float.IsNaN(pos.Z) || float.IsInfinity(pos.Z))
                throw new ArgumentOutOfRangeException(nameof(pos), "瞬移坐标必须为有限数。");

            PacketDispatcher.HandleActorSetPosPacket(Native.EntityId, new ActorSetPosPacket
            {
                Rotation = PacketCodec.EncodeUShortHeading(heading),
                // 客户端把不同的版型号视为切换请求，普通瞬移沿用当前的过渡版型号。
                TransitionTerritoryFilterKey = layerFilterKey ?? GameMain.Instance.TransitionTerritoryFilterKey,
                Position = new Vector3(pos.X, pos.Z, pos.Y)
            });
        }

        /// <summary>播放固定位置的 VFX 表特效，由资源自身控制持续时间；位置使用 ACT 坐标。</summary>
        public void PlayPositionVfx(uint vfxId, Vector3 pos)
            => PacketDispatcher.HandleActorControl(Native.EntityId, ActorControlCategory.PositionVFX,
                vfxId, PacketCodec.EncodeUShortCoord(pos.X), PacketCodec.EncodeUShortCoord(pos.Z),
                PacketCodec.EncodeUShortCoord(pos.Y), 0, 0xE0000000, 0, 0, 0xE0000000, 0);

        /// <summary>通过原生强制移动播放传送动画，由动作时间轴控制消失、移动和显现；位置使用 ACT 坐标。</summary>
        public void WarpWithAnimation(Vector3 pos, float heading, ushort timelineId)
        {
            if (timelineId == 0)
                throw new ArgumentOutOfRangeException(nameof(timelineId), "传送动画的时间轴编号不能为零。");

            // 国服/国际服 7.58。
            // HandleActorControl 的 0xF1 分支从 a1 高位取 X、低位取高度，
            // 从 a2 高位取水平 Y、低位取面向。a3 高位标志沿用国服回返样本的 1，
            // a4 是服务器移动确认序号，本地模拟使用 0。
            ActorControl(ActorControlCategory.WarpWithAnimation,
                (uint)PacketCodec.EncodeUShortCoord(pos.X) << 16 | PacketCodec.EncodeUShortCoord(pos.Z),
                (uint)PacketCodec.EncodeUShortCoord(pos.Y) << 16 | PacketCodec.EncodeUShortHeading(heading),
                0x10000u | timelineId);
        }

        public void ActorMove(Vector3 pos, float heading, byte speedParam = 20)
            => ActorMove(pos, heading, speedParam, ActorMoveFlags.None);

        public void ActorMove(Vector3 pos, float heading, byte speedParam, ActorMoveFlags flags)
        {
            var payload = new ActorMovePacket
            {
                RawX = PacketCodec.EncodeUShortCoord(pos.X),
                RawY = PacketCodec.EncodeUShortCoord(pos.Z),
                RawZ = PacketCodec.EncodeUShortCoord(pos.Y),
                RawHeading = PacketCodec.EncodeUShortHeading(heading),
                SpeedParam = speedParam,
                Flags = (ushort)flags
            };
            PacketDispatcher.HandleActorMovePacket(Native.EntityId, payload);
        }
    }
}
