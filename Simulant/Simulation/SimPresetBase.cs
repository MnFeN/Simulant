using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation
{
    /// <summary>八人队的位置，数值对应从 1 开始的小队序号。</summary>
    public enum Role8
    {
        MT = 1, ST, H1, H2, D1, D2, D3, D4
    }

    /// <summary>四人队的位置，数值对应从 1 开始的小队序号。</summary>
    public enum Role4
    {
        T = 1, H, D1, D2
    }

    /// <summary>练习的场地、选项和时间轴入口。每轮使用独立实例执行，界面实例保留选项。</summary>
    public abstract class SimPresetBase
    {
        public abstract int TerritoryId
        {
            get;
        } // to-do：这个和 Preset 的 Attribute 重复了
        public abstract string Name { get; }
        public abstract string Author { get; }
        public abstract DateTime LastUpdated { get; }
        public abstract PhaseData Phase { get; }
        /// <summary>启动和停止模拟时应用的场地效果，默认取对应阶段；空槽位跳过。</summary>
        public virtual IReadOnlyList<ushort?> InitialMapEffects => Phase.MapEffectFlags;
        /// <summary>开始模拟时放置、停止时清除的本地场地标点；不需要标点时保持 null。</summary>
        public virtual WaymarkLayout Waymarks => null;
        public abstract string Description { get; }
        /// <summary>占位预设设为 false，保留展示信息但禁止创建模拟会话。</summary>
        public virtual bool IsImplemented => true;

        /// <summary> 全部 Option，包括纯 Label 这种仅用于显示 UI 的假 Option。</summary>
        public abstract List<SimOptionBase> Options { get; }

        /// <summary>按零基小队下标取得八人队的职能简称。</summary>
        internal static IReadOnlyList<string> Roles => SimPartyNames.Names8;

        /// <summary>按职能顺序生成下拉选项，默认选中第一项。可指定本机制允许的位置，例如仅 MT、ST。</summary>
        protected static ComboBoxOption<T> RoleOption<T>(string propertyName, string label = "自身职能", params T[] roles)
            where T : struct, Enum
        {
            if (roles.Length == 0)
                roles = (T[])Enum.GetValues(typeof(T));
            var options = new Map<T>();
            foreach (var role in roles)
                options[role] = role.ToString();
            return new ComboBoxOption<T>(propertyName, label, roles[0], options);
        }

        /// <summary>开始模拟时应用到本机角色的等级。</summary>
        public abstract int Level { get; }

        /// <summary>本轮运行使用的插件宿主。</summary>
        protected PluginHost _host { get; private set; }
        /// <summary>界面选中的预设实例，提供本轮的配置值。</summary>
        protected SimPresetBase _preset { get; private set; }

        internal SimScheduler Scheduler { get; set; }
        /// <summary>正常结束时间轴，并由会话统一回收实体和复原场地。</summary>
        internal Action FinishTimeline { get; set; }

        /// <summary>本场模拟的机制随机源。在加载选项、构建时间轴和执行节点时可用。</summary>
        protected internal Random Random { get; internal set; }

        /// <summary>为会话创建独立的执行实例，界面保存的选项在每轮开始时读入。</summary>
        internal SimPresetBase CreateRun(PluginHost host)
        {
            var run = (SimPresetBase)Activator.CreateInstance(GetType());
            run._host = host ?? throw new ArgumentNullException(nameof(host));
            run._preset = this;
            return run;
        }

        public override string ToString() => $"[模拟] {Name}";

        public SimSession CreateSimSession(PluginHost host)
            => CreateSimSession(host, null);

        public SimSession CreateSimSession(PluginHost host, int? randomSeed)
        {
            if (!IsImplemented)
                throw new InvalidOperationException($"预设「{Name}」尚未实现，暂不能开始模拟。");

            return new SimSession(host, this, randomSeed);
        }

        internal abstract void Prepare(SimEntityManager entities);
        internal abstract void Start();

        internal void Stop()
        {
            try
            {
                _host.LogSim($"正在停止模拟：{_preset.Name}（{_preset.Phase.Name}）");
                OnStop();
            }
            catch (Exception ex)
            {
                _host.LogError($"模拟停止失败：{ex}");
            }
        }

        /// <summary>在调度线程上定义准备节点；网络实体就绪后再排入机制时间轴。时间单位为秒，节点应为短同步动作。</summary>
        protected virtual void BuildTimeline(SimTimeline timeline)
            => throw new NotSupportedException("本预设没有定义时间轴。");

        protected virtual void OnStop()
        {
        }

        /// <summary>子轴以当前节点的计划时间为原点，因此父节点迟到不会逐层积累漂移。</summary>
        protected void Play(SimTimeline timeline, double delaySeconds = 0)
            => Scheduler.Play(timeline, delaySeconds);

        /// <summary>默认立即初检。指定激活延迟时从实际时刻起等待，此后每次从检查结束时计时。</summary>
        internal void Poll(double interval, Func<bool> update, string name, double firstDelay = 0)
        {
            void Check()
            {
                if (update())
                    Scheduler.ScheduleAfter(interval, Check, name);
            }
            if (firstDelay == 0)
                Check();
            else
                Scheduler.ScheduleAfter(firstDelay, Check, name);
        }

        private double _timelineStartedAt;
        internal double Origin { get; private set; }
        internal double Now => Scheduler.ElapsedSeconds - Origin;

        /// <summary>记录实体就绪后的实际起点；快进和开场准备通过偏移量共用这个零点。</summary>
        protected void BeginTimeline(double offset = 0)
        {
            _timelineStartedAt = Scheduler.ElapsedSeconds;
            Origin = _timelineStartedAt + offset;
        }

        /// <summary>按本轮零点排入节点；快进跳过的时段在实际开场时按原顺序处理。</summary>
        internal void PlayFromOrigin(SimTimeline timeline)
            => Scheduler.PlayAt(timeline, Origin, _timelineStartedAt);

        /// <summary>按机制零点安排一个步骤。开场前可用负偏移，已到期的步骤从当前实际时刻入队。</summary>
        protected void ScheduleAtOrNow(double relativeTime, Action action, string name)
            => Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, Origin + relativeTime), action, name);

        /// <summary>在开场节点中展开子轴，保留它与已经入队的同刻节点的顺序。</summary>
        protected void QueueFromOrigin(SimTimeline timeline, string name)
            => Scheduler.Schedule(Origin, () => Play(timeline), name);

        /// <summary>从实体实际就绪或到达时刻起等待，再开始播放机制。</summary>
        protected void PlayAfterReady(SimTimeline timeline, double delaySeconds, string name)
            => Scheduler.ScheduleAfter(delaySeconds, () => Play(timeline), name);

        /// <summary>全部实体就绪后先应用开场状态，再从该时刻等待入场演出。</summary>
        protected Action WhenActorsReady(int count, double delaySeconds, Action begin, string name, Action onAllReady = null)
            => SimScene.WhenAllActorsReady(count, () =>
            {
                onAllReady?.Invoke();
                Scheduler.ScheduleAfter(delaySeconds, begin, name);
            });

        internal void LoadOptionsFrom(IEnumerable<SimOptionBase> options)
        {
            // 传入的所有 UI 选项构建为字典，过滤掉非 SimOption<T> 子类（没有 PropertyName）
            var dict = (options ?? Enumerable.Empty<SimOptionBase>())
                .Where(o => !string.IsNullOrEmpty(o.PropertyName))
                .ToDictionary(o => o.PropertyName);

            var simOptionProps = GetType()
                .GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(p => p.GetCustomAttribute<SimOptionAttribute>() != null);

            foreach (var prop in simOptionProps)
            {
                if (!dict.TryGetValue(prop.Name, out var option))
                {
                    if (prop.GetCustomAttribute<SimOptionAttribute>().IsOptional)
                        continue;
                    throw new InvalidOperationException($"配置选项 {GetType().Name} 的标记属性 {prop.Name} 在界面中未找到对应选项。");
                }

                option.ApplyTo(this, Random);

                var optionValue = prop.GetValue(this);
                _host.LogSim(FormattableString.Invariant($"应用当前模拟选项：{prop.Name} = {optionValue}"));
            }
        }
    }

    /// <summary>由预设声明本轮场景类型，创建的同一实例供时间轴和机制使用。</summary>
    public abstract class SimPresetBase<TScene> : SimPresetBase where TScene : SimScene
    {
        /// <summary>本轮练习共享的场景，在加载预设选项前创建。</summary>
        internal TScene Scene { get; private set; }

        // 可考虑：class Role8SimPreset<TScene> : SimPresetBase<TScene>
        /// <summary>八人队练习选择的职能。预设在 Options 中加入 PlayerSlotOption() 时才显示。</summary>
        [SimOption(IsOptional = true)]
        public Role8 PlayerSlot { get; set; } = Role8.MT;

        protected static ComboBoxOption<Role8> Role8Option() => RoleOption<Role8>(nameof(PlayerSlot));

        internal virtual bool IsSolo => false;
        /// <summary>本机在本轮小队中的下标；八人练习切换单练时，所选职能仍保存在 PlayerSlot。</summary>
        internal int Self => IsSolo ? 0 : (int)PlayerSlot - 1;

        /// <summary>按所选职能生成八人队，或在单练时借用本机。队员就绪后继续开场。</summary>
        protected void PrepareParty(Action ready)
        {
            if (IsSolo)
            {
                Scene.PrepareSoloParty();
                ready();
            }
            else
                Scene.GeneratePartyMembers((int)PlayerSlot, ready);
        }

        /// <summary>组队开场时按槽位放置全队，默认朝北，也可朝向指定场地点。</summary>
        protected void PlaceParty(Func<int, SimPosition> destination, Vector2? faceTowards = null)
        {
            if (IsSolo)
                return;
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                var actor = Scene.Party[slot];
                actor.Pos = destination(slot).Sample(Random);
                actor.Heading = faceTowards.HasValue ? (float)actor.Pos.HeadingTo(faceTowards.Value) : πf;
            }
        }

        /// <summary>按本轮机制的相对时刻指挥假队员到位和保持站位。</summary>
        internal void Move(int slot, SimPosition position, double arrive, double hold, bool urgent = false,
            bool gapClose = false, double northHeading = π)
        {
            if (!IsSolo && slot != Self)
                Scene.Party[slot].MoveForMechanic(position, Origin + arrive, Origin + hold, urgent, northHeading, gapClose);
        }

        internal void MoveAll(Func<int, SimPosition> destination, double arrive, double hold, bool urgent = false,
            bool gapClose = false, double northHeading = π)
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                Move(slot, destination(slot), arrive, hold, urgent, gapClose, northHeading);
        }

        /// <summary>有专用场景的副本在每轮开始时创建自己的实例。</summary>
        protected abstract TScene CreateScene(SimEntityManager entities);

        internal sealed override void Prepare(SimEntityManager entities)
        {
            _host.LogSim($"正在开始模拟：{_preset.Name}（{_preset.Phase.Name}）");
            Scene = CreateScene(entities);
            LoadOptionsFrom(_preset.Options);
        }

        internal sealed override void Start()
        {
            Scene.EntityManager.Attach(_host.EntityProvider.GetMyself());
            var timeline = new SimTimeline();
            BuildTimeline(timeline);
            // 准备入口从当前时刻开始；网络实体的后续机制由就绪回调排入。
            Scheduler.ScheduleAfter(0, () => Play(timeline), "开始时间轴");
            _host.LogSim("模拟已开始。");
        }

        /// <summary>把一次机制接入子时间轴；开始、判定和清理由当前会话管理。</summary>
        protected SimTimeline Mechanic(SimMechanic mechanic)
        {
            if (mechanic == null)
                throw new ArgumentNullException(nameof(mechanic));

            return new SimTimeline().At(0, () => Scene.Run(mechanic), mechanic.Name);
        }
    }

    [AttributeUsage(AttributeTargets.Property)]
    public sealed class SimOptionAttribute : Attribute
    {
        public bool IsOptional { get; set; }
    }
}
