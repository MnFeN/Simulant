using Simulant.ACT;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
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
        public abstract int TerritoryId { get; }
        public abstract string Name { get; }
        public abstract string Author { get; }
        public abstract DateTime LastUpdated { get; }
        public abstract PhaseData Phase { get; }
        /// <summary>启动和停止模拟时应用的场地效果，默认取对应阶段；空槽位跳过。</summary>
        public virtual IReadOnlyList<ushort?> InitialMapEffects => Phase.MapEffectFlags;
        /// <summary>开场模拟公开场地标点，按设置生成 ACT 日志。停止时本地清除，无标点时保持 null。</summary>
        public virtual WaymarkLayout Waymarks => null;
        public abstract string Description { get; }
        protected const string ManualStartHint = "需要手动开怪的预设使用战斗倒计时触发开怪，如 /cd 10。";
        /// <summary>占位预设设为 false，保留展示信息但禁止创建模拟会话。</summary>
        public virtual bool IsImplemented => true;
        /// <summary>默认布置好场地后立即开战。设为 true 时，由玩家发起倒计时，归零时开战。</summary>
        public virtual bool ManualStart { get; internal set; }
        /// <summary>开战到机制开始的间隔，单位为秒。</summary>
        protected virtual double StartDelay => 2;
        /// <summary>开启 ACT 日志时，进战 0.5 秒后向 Triggernometry 单独发送初始化日志 <c>SimulantInit:此内容</c>，用于不方便拆分初始化的机制。</summary>
        /// <remarks>预设需预留至少 1 秒开场时间。作为子预设运行时不生效。</remarks>
        protected virtual string TriggernometryInitLog => null;

        /// <summary> 全部 Option，包括纯 Label 这种仅用于显示 UI 的假 Option。</summary>
        public abstract List<SimOptionBase> Options { get; }

        /// <summary>按零基小队下标取得八人队的职能简称。</summary>
        internal static IReadOnlyList<string> Roles => SimPartyNames.Names8;
        internal static readonly int[] AllSlots = Enumerable.Range(0, 8).ToArray();

        /// <summary>按列出顺序显示选项，配置保存对应的值。</summary>
        internal static ComboBoxOption<T> Choice<T>(string property, string label, T defaultValue,
            params (T Value, string Label)[] options)
            => new ComboBoxOption<T>(property, label, defaultValue, options);

        internal static ComboBoxOption<T> Choice<T>(string property, string label, T defaultValue, string hint,
            params (T Value, string Label)[] options)
            => new ComboBoxOption<T>(property, label, defaultValue, options, hint);

        /// <summary>按职能顺序生成下拉选项，默认选中第一项。可指定本机制允许的位置，例如仅 MT、ST。</summary>
        protected static ComboBoxOption<T> RoleOption<T>(string propertyName, string label = "自身职能", params T[] roles)
            where T : struct, Enum
        {
            if (roles.Length == 0)
                roles = (T[])Enum.GetValues(typeof(T));
            return Choice(propertyName, label, roles[0], roles.Select(role => (role, role.ToString())).ToArray());
        }

        /// <summary>开始模拟时应用到本机角色的等级。</summary>
        public abstract int Level { get; }

        // 完整阶段与每次机制共用同一场战斗。各次点名、走位和临时物件留在对应的子预设实例中。
        private protected sealed class RunState
        {
            internal PluginHost Host;
            internal int World;
            internal SimPresetBase Preset;
            internal SimScheduler Scheduler;
            internal Random Random;
            internal Random MovementRandom;
            internal Role8 PlayerSlot = Role8.MT;
            internal double TimelineStartedAt;
            internal double Origin;
            internal bool WeatherChanged;
            internal bool BgmChanged;
            internal bool IsComplete;
            internal int Mistakes;
            internal readonly HashSet<EntityIdentity> MarkedWrong = new HashSet<EntityIdentity>();
        }

        private protected RunState _state = new RunState();

        protected PluginHost _host => _state.Host;
        /// <summary>界面选中的预设，子预设报告整场练习的名称时也使用它。</summary>
        protected SimPresetBase _preset => _state.Preset;

        protected bool IsCurrentWorld => _state.World == _host.WorldGeneration;
        internal bool IsComplete => _state.IsComplete;
        internal SimScheduler Scheduler
        {
            get => _state.Scheduler;
            set => _state.Scheduler = value;
        }

        /// <summary>整场共享的机制随机源，用于选项、点名、分组和技能变化。</summary>
        protected internal Random Random
        {
            get => _state.Random;
            internal set => _state.Random = value;
        }

        /// <summary>整场共享的走位随机源，用于落点、路线、面向和假队员的行动时机。</summary>
        protected internal Random MovementRandom
        {
            get => _state.MovementRandom;
            internal set => _state.MovementRandom = value;
        }

        /// <summary>为会话创建独立的执行实例，界面保存的选项在每轮开始时读入。</summary>
        internal SimPresetBase CreateRun(PluginHost host)
        {
            var run = (SimPresetBase)Activator.CreateInstance(GetType());
            run._state.Host = host ?? throw new ArgumentNullException(nameof(host));
            run._state.World = host.WorldGeneration;
            run._state.Preset = this;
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
        internal abstract void Start(Action<Character> onPartyReady = null);

        internal void Stop()
        {
            _host.LogSim($"正在停止模拟：{_preset.Name}（{_preset.Phase.Name}）");
            TryStop(OnStop);
            if (_state.WeatherChanged && IsCurrentWorld)
                TryStop(() => _host.EnvironmentService.SetWeather(Phase.Weather, 0));
            if (_state.BgmChanged && IsCurrentWorld)
                TryStop(() => _host.EnvironmentService.SetBgm(Phase.BGM));
        }

        // 个别恢复步骤失败时，仍需继续恢复其余项目。
        private void TryStop(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                _host.LogError($"模拟停止失败：{ex}");
            }
        }

        /// <summary>在调度线程上布置实体，通过 StartCombat 指定开战后执行的步骤。</summary>
        protected virtual void OnStart()
            => throw new NotSupportedException("本预设没有定义开场流程。");

        /// <summary>进战后在副本时间轴接收本机技能结算。平 A 可用 IsAutoAttack 区分，子预设由完整阶段按需转发。</summary>
        internal virtual void OnPlayerAbility(PlayerActionResult result)
        {
        }

        protected virtual void OnStop()
        {
        }

        /// <summary>临时切换天气和音乐，停止时只还原本轮改动过的项目。</summary>
        protected void SetEnvironment(PhaseData phase, float transition = 0)
        {
            SetWeather(phase.Weather, transition);
            SetBgm(phase.BGM);
        }

        protected void SetWeather(byte weather, float transition)
        {
            _state.WeatherChanged = weather != Phase.Weather;
            _host.EnvironmentService.SetWeather(weather, transition);
        }

        protected void SetBgm(ushort bgm)
        {
            _state.BgmChanged = bgm != Phase.BGM;
            _host.EnvironmentService.SetBgm(bgm);
        }

        /// <summary>子轴以当前节点的计划时间为原点，因此父节点迟到不会逐层积累漂移。</summary>
        protected void Play(SimTimeline timeline, double delaySeconds = 0)
            => Scheduler.Play(timeline, delaySeconds);

        /// <summary>默认立即初检。指定激活延迟时从实际时刻起等待，此后每次从检查结束时计时。</summary>
        internal void Poll(double interval, Func<bool> update, string name, double firstDelay = 0)
        {
            void Check()
            {
                if (!IsComplete && update())
                    Scheduler.ScheduleAfter(interval, Check, name);
            }
            if (firstDelay == 0)
                Check();
            else
                Scheduler.ScheduleAfter(firstDelay, Check, name);
        }

        internal double Origin => _state.Origin;
        /// <summary>整轮练习的经过时间，用于比较跨机制的时间戳。</summary>
        internal double Elapsed => Scheduler.ElapsedSeconds - Origin;
        internal double TimelineOrigin => Scheduler.CurrentTimelineOrigin ?? Origin;
        /// <summary>当前机制子轴的经过时间，与 Move 的到达时刻共用一个起点。</summary>
        internal double Now => Scheduler.ElapsedSeconds - TimelineOrigin;

        /// <summary>记录时间轴的实际起点，快进和开场演出通过偏移量共用这个零点。</summary>
        protected void BeginTimeline(double offset = 0)
        {
            _state.TimelineStartedAt = Scheduler.ElapsedSeconds;
            _state.Origin = _state.TimelineStartedAt + offset;
            Scheduler.CurrentTimelineOrigin = Origin;
        }

        /// <summary>按本轮零点排入节点；快进跳过的时段在实际开场时按原顺序处理。</summary>
        internal void PlayFromOrigin(SimTimeline timeline)
            => Scheduler.PlayAt(timeline, Origin, _state.TimelineStartedAt);

        /// <summary>按机制零点安排一个步骤。开场前可用负偏移，已到期的步骤从当前实际时刻入队。</summary>
        protected void ScheduleAtOrNow(double relativeTime, Action action, string name)
            => Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, Origin + relativeTime), action, name);

        /// <summary>在开场节点中展开子轴，保留它与已经入队的同刻节点的顺序。</summary>
        protected void QueueFromOrigin(SimTimeline timeline, string name)
            => Scheduler.Schedule(Origin, () => Play(timeline), name);

        /// <summary>只加载本预设列出的选项。按属性顺序解析随机值，调整界面顺序不改变抽签结果。</summary>
        internal void LoadOptions()
        {
            var options = (_preset.Options ?? Enumerable.Empty<SimOptionBase>())
                .Where(option => !string.IsNullOrEmpty(option.PropertyName))
                .ToDictionary(option => option.PropertyName);
            foreach (var property in GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (!options.TryGetValue(property.Name, out var option))
                    continue;
                option.ApplyValue(this, property, Random);
                options.Remove(property.Name);
                _host.LogSim(FormattableString.Invariant($"应用当前模拟选项：{property.Name} = {property.GetValue(this)}"));
            }

            if (options.Count != 0)
                throw new InvalidOperationException($"{GetType().Name} 未定义选项对应的属性：{string.Join("、", options.Keys)}。");
        }
    }

    /// <summary>由预设声明本轮场景类型，创建的同一实例供时间轴和机制使用。</summary>
    public abstract class SimPresetBase<TScene> : SimPresetBase where TScene : SimScene
    {
        /// <summary>本轮练习共享的场景，在加载预设选项前创建。</summary>
        internal TScene Scene { get; private set; }

        /// <summary>在当前场景中为一次机制创建独立实例，只读取本轮解法，不重复布置小队、开怪或启动时间轴。</summary>
        protected T CreateSubPreset<T>() where T : SimPresetBase<TScene>, new()
        {
            var child = new T
            {
                _state = _state,
                Scene = Scene
            };
            child.LoadSubPresetOptions(_host.Configuration.OptionsFor<T>());
            return child;
        }

        /// <summary>完整阶段复用单练的解法时，在这里选择沿用的选项及本轮独立随机的条件。</summary>
        protected virtual void LoadSubPresetOptions(PresetConfiguration options)
        {
        }

        /// <summary>副本需要声明的假实体的数量。需要确保足够假实体轮换使用。</summary>
        protected virtual int HelperCount => 0;

        /// <summary>八人队练习选择的职能。预设在 Options 中加入 Role8Option() 时才显示。</summary>
        public Role8 PlayerSlot
        {
            get => _state.PlayerSlot;
            set => _state.PlayerSlot = value;
        }

        protected static ComboBoxOption<Role8> Role8Option() => RoleOption<Role8>(nameof(PlayerSlot));

        internal virtual bool IsSolo => false;
        /// <summary>本机在本轮小队中的下标；八人练习切换单练时，所选职能仍保存在 PlayerSlot。</summary>
        internal int Self => IsSolo ? 0 : (int)PlayerSlot - 1;

        /// <summary>
        /// 显示已有角色的 ContentDirectorBattleTalk 对白框，语音来源实体为指定的 speaker。
        /// ACT 日志: Director 0x21，子命令为 0x80000027。
        /// 客户端会自动生成聊天日志 ChatLog 00:0044。
        /// </summary>
        internal void ShowDialogue(uint textIndex, SimActor speaker)
            => ShowDialogue(textIndex, speaker.BNpcNameId, speaker.Id);

        /// <summary>
        /// 显示场外角色的 ContentDirectorBattleTalk 对白框，语音来源实体为空（E0000000）。
        /// ACT 日志: Director 0x21，子命令为 0x80000027。
        /// 客户端会自动生成聊天日志 ChatLog 00:0044。
        /// </summary>
        internal void ShowDialogue(uint textIndex, EntityDef speaker)
            => ShowDialogue(textIndex, speaker.BNpcNameId, SimCombatLog.NoTarget);

        private void ShowDialogue(uint textIndex, uint nameId, uint speakerId)
            => Scene.Party[Self].ActorControlSelf(ActorControlCategory.DirectorUpdate,
                Scene.EntityManager.DirectorId, (uint)DirectorCommand.ShowDialogue, textIndex, 2, nameId, speakerId);

        /// <summary>开战时立即设置仇恨并播放开场演出，经过 StartDelay 秒后开始机制。</summary>
        protected void StartCombat(Action onCombat, Action startMechanic = null)
        {
            if (ManualStart)
                Scene.EntityManager.StartAfterCountdown = Begin;
            else
                Begin();

            void Begin()
            {
                var initLog = TriggernometryInitLog;
                if (initLog != null && StartDelay < 1)
                    throw new InvalidOperationException($"指定 {nameof(TriggernometryInitLog)} 的预设必须将 {nameof(StartDelay)} 设为至少 1 秒。");

                Scene.EntityManager.EnterCombat(Scene.Party[Self].Entity);
                Scene.EntityManager.PlayerAbility = OnPlayerAbility;
                if (initLog != null && _host.Configuration.GenerateActLogs)
                    Scheduler.ScheduleAfter(0.5, () => TriggernometryInterop.QueueInitLog(initLog), "初始化 Triggernometry");
                onCombat();
                if (startMechanic != null)
                    Scheduler.ScheduleAfter(StartDelay, startMechanic, "开始阶段机制");
            }
        }

        /// <summary>开场只放置假队员，保留本机角色的位置和面向。</summary>
        protected virtual bool KeepPlayerPosition => false;

        /// <summary>开场实体生成完毕后放置队员，默认朝北。单人模式跳过放置。</summary>
        protected void PositionParty(Func<int, SimPosition> destination, Vector2? faceTowards = null)
        {
            if (IsSolo)
                return;

            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                if (KeepPlayerPosition && slot == Self)
                    continue;

                var actor = Scene.Party[slot];
                actor.Pos = destination(slot).Sample(MovementRandom);
                actor.Heading = faceTowards.HasValue ? (float)actor.Pos.HeadingTo(faceTowards.Value) : πf;
            }
        }

        /// <summary>
        /// 按本轮相对时间指定到达时限或（最早，最晚）区间，每名假队员独立安排到位并保持至 hold。
        /// straight 只限制路线，不要求立即出发。
        /// </summary>
        internal void Move(int slot, SimPosition position, ArrivalWindow arrive, double hold, bool urgent = false,
            bool gapClose = false, double northHeading = π, bool straight = false)
        {
            if (IsSolo || slot == Self)
                return;

            var origin = TimelineOrigin;
            Scene.Party[slot].MoveForMechanic(position, arrive.FromOrigin(origin), origin + hold, urgent, northHeading, gapClose, straight);
        }

        internal void MoveAll(SimPosition destination, ArrivalWindow arrive, double hold, bool urgent = false,
            bool gapClose = false, double northHeading = π, bool straight = false)
            => MoveAll(_ => destination, arrive, hold, urgent, gapClose, northHeading, straight);

        internal void MoveAll(IReadOnlyList<SimPosition> destinations, ArrivalWindow arrive, double hold, bool urgent = false,
            bool gapClose = false, double northHeading = π, bool straight = false)
            => MoveAll(slot => destinations[slot], arrive, hold, urgent, gapClose, northHeading, straight);

        internal void MoveAll(Func<int, SimPosition> destination, ArrivalWindow arrive, double hold, bool urgent = false,
            bool gapClose = false, double northHeading = π, bool straight = false)
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                Move(slot, destination(slot), arrive, hold, urgent, gapClose, northHeading, straight);
        }

        /// <summary>判定全员躲避。指定施法者时将它移到范围起点，否则轮换假人。</summary>
        internal AreaCheck Avoid(string name, ActionDef action, Vector2 center, float heading = 0,
            SimActor caster = null, MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
        {
            var check = AvoidArea(name, action, center, heading, severity);
            if (caster == null)
                return check.FromDummy(Scene);
            check.Visual = result =>
            {
                caster.ActorSetPos(new Vector3(center, 0), heading);
                caster.Execute(action, heading: heading, result: result);
            };
            return check;
        }

        /// <summary>判定全员躲避地面技能，保留指定施法者的位置。</summary>
        internal AreaCheck AvoidGround(string name, ActionDef action, Vector2 center, float heading = 0,
            SimActor caster = null, MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
        {
            var check = AvoidArea(name, action, center, heading, severity);
            check.Visual = result => (caster ?? Scene.NextDummy(center, heading))
                .ExecuteAt(action, new Vector3(center, 0), heading, result: result);
            return check;
        }

        /// <summary>创建全员躲避判定，施法点和判定中心不同时另行指定演出。</summary>
        internal AreaCheck AvoidArea(string name, ActionDef action, Vector2 center, float heading, MechanicFailureSeverity severity)
            => new AreaCheck(name, action, center)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = severity,
                Failed = result => Report(result.DescribeFailure(name, Array.Empty<int>())
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result)
            };

        protected int Mistakes => _state.Mistakes;
        protected int MarkedCount => _state.MarkedWrong.Count;
        protected virtual bool Passed => Mistakes == 0;

        /// <summary>标记本轮完成并提示本人结果，保留现场和后续演出，直到停止或重开。</summary>
        protected void Complete()
        {
            // 严重失败后仍会执行两秒内的判定，期间到达结束节点也不能提示成功。
            if (Scheduler.HasFailed)
                return;

            _state.IsComplete = true;
            Scene.EntityManager.EndCombat();
            Scheduler.ScheduleRoundEnd();
            if (Passed)
                MarkCorrect(Scene.Party[Self]);
            _host.LogSim($"本轮机制已结束，记录 {Mistakes} 项失误，已标记 {MarkedCount} 名队员。可停止或重新开始模拟。");
        }

        /// <summary>每次失误都计数，只有机制明确归责的角色才画叉。</summary>
        protected string RecordMistake(MechanicError error)
        {
            _state.Mistakes++;
            foreach (var slot in error.Offenders)
                MarkWrong(Scene.Party[slot]);
            return FormatFailure(error);
        }

        private string RoleName(int slot) => Roles[IsSolo ? (int)PlayerSlot - 1 : slot];

        protected virtual string FormatFailure(MechanicError error) => error.Format(Self, RoleName);

        protected string TimedFailure(string name, MechanicError error)
            => FormattableString.Invariant($"[{name}] {Elapsed:0.000} 秒：") + error.Format(Self, RoleName);

        /// <summary>中断机制，由会话统一发送完整报告，避免先后发出两次提示。</summary>
        internal void Fail(MechanicError error)
            => throw new SimMechanicFailedException(RecordMistake(error));

        /// <summary>聊天不可用时保留日志，由判定的失败等级决定是否继续。</summary>
        internal void Report(MechanicError error, CheckResult result = null)
        {
            var message = RecordMistake(error);
            _host.LogWarning(message);
            try
            {
                GameChat.SendEcho(message, playSound: true);
                if (result != null)
                    result.FailureReported = true;
            }
            catch (Exception ex)
            {
                _host.LogWarning($"[{Name}] 默语提示发送失败：" + ex.Message);
            }
        }

        /// <summary>显示机制点名头标，第二个参数为被点名者的实体编号。</summary>
        internal void Icon(int slot, uint icon)
        {
            var actor = Scene.Party[slot];
            actor.ActorControl(ActorControlCategory.TargetIcon, icon, actor.Id);
        }

        /// <summary>在指定实体头顶显示对号。</summary>
        protected void MarkCorrect(SimActor actor)
        {
            if (actor?.IsActive == true)
                ShowMarker(actor, "m0489trg_a0c");
        }

        protected void MarkCorrect(uint entityId) => MarkCorrect(Scene.EntityManager.FindActor(entityId));

        /// <summary>在指定实体头顶显示错号，同一轮练习中每个实体只标记一次。</summary>
        protected void MarkWrong(SimActor actor)
        {
            if (actor?.IsActive == true && _state.MarkedWrong.Add(actor.Entity.Identity))
                ShowMarker(actor, "m0489trg_b0c");
        }

        protected void MarkWrong(uint entityId) => MarkWrong(Scene.EntityManager.FindActor(entityId));

        protected bool WasMarkedWrong(SimActor actor) => _state.MarkedWrong.Contains(actor.Entity.Identity);

        private void ShowMarker(SimActor actor, string marker)
        {
            try
            {
                VfxManager.ShowLockOn(actor.Address, marker);
            }
            catch (Exception ex)
            {
                _host.LogWarning($"[{Name}] 结果提示特效显示失败：" + ex.Message);
            }
        }

        /// <summary>有专用场景的副本在每轮开始时创建自己的实例。</summary>
        protected abstract TScene CreateScene(SimEntityManager entities);

        internal sealed override void Prepare(SimEntityManager entities)
        {
            _host.LogSim($"正在开始模拟：{_preset.Name}（{_preset.Phase.Name}）");
            Scene = CreateScene(entities);
            LoadOptions();
        }

        internal sealed override void Start(Action<Character> onPartyReady = null)
        {
            // 触发器收到 104 时会逐个查找队员实体，自动开怪须在队员就绪后、生成木人和首领前确认进战。
            if (IsSolo)
                Scene.PrepareSoloParty();
            else
                Scene.GeneratePartyMembers((int)PlayerSlot, checked((byte)Level));
            onPartyReady?.Invoke(Scene.Party[Self].Entity);

            if (HelperCount > 0)
                Scene.SpawnHelpers(HelperCount);
            if (ManualStart)
                Scene.EntityManager.DeferEnemyCombat();
            OnStart();
            _host.LogSim("模拟已开始。");
        }
    }
}
