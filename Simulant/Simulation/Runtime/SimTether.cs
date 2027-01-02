using Simulant.Game;
using Simulant.Simulation.Checks;
using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    /// <summary>接线人替换的端点，另一端保持不变。</summary>
    public enum TetherEnd
    {
        /// <summary>接线人成为新来源，继续连向原目标。接线人对应的来源槽位必须空闲。</summary>
        Source,

        /// <summary>原来源改为连向接线人。多根线可以同时指向同一目标。</summary>
        Target
    }

    /// <summary>一根连线。换线和接线后仍可通过同一实例查询两端、类型和槽位。</summary>
    public sealed class SimTether
    {
        /// <summary>连线源，连线占用该角色的 <see cref="Slot"/> 连线槽位。</summary>
        public SimActor Source { get; private set; }

        /// <summary>连线目标，其实体 ID 写入 Tether 的 a3。</summary>
        public SimActor Target { get; private set; }

        /// <summary>连线 Channeling 表行号，对应 Tether 的 a2。按距离换线时随之更新。</summary>
        public uint Id { get; private set; }

        /// <summary>
        /// 连线源角色的连线槽位，对应 Tether 的 a1，可为 0 或 1。
        /// 绝大多数副本连线均为 0。
        /// </summary>
        public uint Slot { get; private set; } = 0;

        /// <summary>
        /// 连线特效宽度的原始参数。对应 Tether 的 a4，与接线判定无关。
        /// Width / 100 作为 Polyline 粒子的宽度覆盖值。接线判定半宽固定为 1 米。
        /// 绝大多数副本连线均为 15。
        /// </summary>
        public byte Width { get; private set; } = 15;

        /// <summary>本条连线是否仍登记在当前会话中。断线或被同槽新线替换后为 false。</summary>
        public bool IsActive => Source.Manager.Tethers.Contains(this);

        /// <summary>接线人替换的端点。Source 替换来源，Target 替换目标，null 禁止接线。</summary>
        public TetherEnd? PickupEnd { get; private set; }

        /// <summary>是否需要按两端距离刷新连线编号。</summary>
        internal bool IsDynamic => _dynamicRule.HasValue;

        /// <summary>随距离变化的连线的规则，常用于距离衰减连线、远近线等。</summary>
        private (uint NearId, uint FarId, float Threshold)? _dynamicRule;

        /// <summary>同轮多根线共用的已接线角色集合。转手后仍保留记录，为 null 时允许重复接线。</summary>
        private ISet<SimActor> _taken;

        /// <summary>接线成功后通知机制，依次传入更新后的连线、原端点角色和接线人。</summary>
        private Action<SimTether, SimActor, SimActor> _onTransfer;

        /// <param name="initialId">生成包已经建立的连线编号。登记时不再发送连线事件。</param>
        internal SimTether(SimActor source, SimActor target, uint slot = 0, byte visualWidth = 15, uint initialId = 0)
        {
            source.GetTether(slot)?.Cancel();
            Source = source;
            Target = target;
            Slot = slot;
            Width = visualWidth;
            Id = initialId;
            source.Manager.Tethers.Add(this);
        }

        /// <summary>改用固定编号，保留接线规则。</summary>
        public SimTether Apply(uint tetherId)
        {
            _dynamicRule = null;
            Apply(Source, Target, tetherId);
            return this;
        }

        /// <summary>两端相距小于 distance 米时使用 nearId，否则使用 farId。立即生效，此后仅在编号变化时换线。</summary>
        public SimTether ApplyDynamic(uint nearId, uint farId, float distance)
        {
            _dynamicRule = (nearId, farId, distance);
            Apply(Source, Target, IdAt(Source.JudgementPosition, Target.JudgementPosition));
            Source.Manager.ScheduleTetherDistances();
            return this;
        }

        /// <summary>允许队员接走指定端点，每秒判定三次。同轮多根线共用 taken 时，每人只能接一次。</summary>
        /// <param name="end">接线人替换来源或目标。</param>
        /// <param name="taken">本轮已接线的角色，线转走后仍保留。</param>
        /// <param name="onTransfer">接线成功时依次传入更新后的连线、被替换的角色和接线人。</param>
        public SimTether AllowPickup(TetherEnd end, ISet<SimActor> taken = null,
            Action<SimTether, SimActor, SimActor> onTransfer = null)
        {
            PickupEnd = end;
            _taken = taken;
            _onTransfer = onTransfer;
            Source.Manager.RefreshContactSchedule();
            return this;
        }

        /// <summary>固定当前两端，距离换线仍然生效。</summary>
        public void DisablePickup()
        {
            PickupEnd = null;
            Source.Manager.RefreshContactSchedule();
        }

        /// <summary>按指定快照立即检查接线和距离，供结算前使用。</summary>
        public void Refresh(PartySnapshot snapshot) => Refresh(snapshot, checkPickup: true);

        internal void Refresh(PartySnapshot snapshot, bool checkPickup)
        {
            if (!IsActive)
                return;
            if (!Source.IsActive || !Target.IsActive)
            {
                Cancel();
                return;
            }

            var source = snapshot.PositionOf(Source);
            var target = snapshot.PositionOf(Target);
            if (checkPickup && PickupEnd is TetherEnd end)
            {
                var replaceSource = end == TetherEnd.Source;
                var anchor = replaceSource ? target : source;
                foreach (var member in snapshot.Alive().Nearest(anchor, snapshot.Members.Count))
                {
                    var actor = member.Actor;
                    if (actor == Source || actor == Target || _taken?.Contains(actor) == true)
                        continue;
                    if (replaceSource && actor.GetTether(Slot) != null)
                        continue;
                    if (!IsInRange(member.Position, source, target))
                        continue;

                    var previous = replaceSource ? Source : Target;
                    if (replaceSource)
                        Apply(actor, Target, IdAt(member.Position, target));
                    else
                        Apply(Source, actor, IdAt(source, member.Position));
                    _taken?.Add(actor);
                    _onTransfer?.Invoke(this, previous, actor);
                    return;
                }
            }
            Apply(Source, Target, IdAt(source, target));
        }

        /// <summary>只取消本条连线，不影响同槽后续创建的连线。</summary>
        public void Cancel()
        {
            if (!IsActive)
                return;
            if (Source.IsActive)
                Source.ActorControl(ActorControlCategory.TetherCancel, Slot);
            Source.Manager.RemoveTether(this);
        }

        private uint IdAt(Vector2 source, Vector2 target)
        {
            if (!_dynamicRule.HasValue)
                return Id;
            var (NearId, FarId, Threshold) = _dynamicRule.Value;
            return Distance(source, target) < Threshold ? NearId : FarId;
        }

        private void Apply(SimActor source, SimActor target, uint id)
        {
            if (!IsActive || Source == source && Target == target && Id == id)
                return;
            if (Id != 0)
                Source.ActorControl(ActorControlCategory.TetherCancel, Slot);
            Source = source;
            Target = target;
            Id = id;
            Source.ActorControl(ActorControlCategory.Tether, Slot, Id, Target.Id, Width);
        }

        /// <summary>
        /// 检查 point 是否在 src-tgt 接线判定范围内。
        /// 接线范围是沿线两侧各扩展 1 米的矩形，扣除两端半径 1 米的圆。
        /// </summary>
        private static bool IsInRange(Vector2 point, Vector2 source, Vector2 target)
        {
            var (front, right) = (point - source).Project(source.HeadingTo(target));
            return front > 0 && front < Distance(source, target) && Math.Abs(right) < 1
                && Vector2.DistanceSquared(point, source) > 1 && Vector2.DistanceSquared(point, target) > 1;
        }
    }
}
