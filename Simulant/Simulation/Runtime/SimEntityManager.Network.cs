using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.Object;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game.FFCS.Client.Network;
using System.Linq;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using CharacterModes = Simulant.Game.FFCS.Client.Game.Character.CharacterModes;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using Pet = Lumina.Excel.Sheets.Pet;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        private const int NetworkPollMilliseconds = 16;
        private delegate void BeginNetworkSpawn(out NetworkCharacterSpawnRequest request);

        private sealed class PendingNetworkSpawn
        {
            internal NetworkCharacterSpawnRequest Request;
            internal Action<SimActor> OnReady;
            internal double Deadline;
            internal SimActor Actor;
            internal Action<SimActor> OnSpawned;
        }

        private readonly List<PendingNetworkSpawn> _networkSpawns = new List<PendingNetworkSpawn>();
        private SimScheduledAction _networkPoll;
        private long _networkGeneration;
        private (Character Owner, SimActor Actor, byte PetId)? _playerPet;

        internal SimActor PrepareNpc(NetworkNpcSpawnSpec spec)
            => PrepareNpcs(new[] { spec })[0];

        /// <summary>开场先提交整批请求，再按提交顺序返回角色。时间轴中的动态生成使用 SpawnNetworkBNpc。</summary>
        internal SimActor[] PrepareNpcs(IReadOnlyList<NetworkNpcSpawnSpec> specs)
        {
            var batch = new PendingNetworkSpawn[specs.Count];
            for (var i = 0; i < specs.Count; i++)
            {
                CheckPreparation();
                var spec = specs[i];
                var deferCombat = _enemiesAwaitingCombat != null && spec.SpawnsInCombat;
                batch[i] = QueueNpc(deferCombat ? spec.OutOfCombat() : spec, null, 5);
                if (deferCombat)
                    batch[i].OnSpawned += _enemiesAwaitingCombat.Add;
            }
            return WaitForSpawns(batch);
        }

        /// <summary>
        /// 通过网络包生成战斗实体。实体进入战斗列表后，在本会话调度线程执行一次回调。
        /// 停止会话会取消尚未领取的回调和原生生成队列；已领取的回调可以完成。
        /// </summary>
        public void SpawnNetworkBNpc(NetworkNpcSpawnSpec spec, Action<SimActor> onReady, double timeoutSeconds = 5)
        {
            SimTimeline.ValidateAction(onReady, nameof(onReady));
            QueueNpc(spec, onReady, timeoutSeconds);
        }

        private PendingNetworkSpawn QueueNpc(NetworkNpcSpawnSpec spec, Action<SimActor> onReady, double timeoutSeconds)
        {
            if (spec == null)
                throw new ArgumentNullException(nameof(spec));

            var nameId = spec.BNpcNameId;
            // OverlayPlugin 的 272 行读取生成包 0x58、0x7C 和 0x95；这里对应连接对端、连线类型和动画状态。
            var parent = spec.TetherTargetId;
            var tether = spec.TetherId;
            var initialTarget = tether == 0 ? null : FindActor(parent);
            var animation = spec.AnimationState;
            var enemyListVisibility = spec.EnemyListVisibility;
            return QueueNetworkSpawn((out NetworkCharacterSpawnRequest request) => _spawner.BeginSpawnNetworkBNpc(spec, out request),
                onReady, timeoutSeconds, actor =>
                {
                    actor.BNpcNameId = nameId;
                    RegisterEnemy(actor, enemyListVisibility);
                    CombatLog?.SpawnNpc(actor.Id, parent, tether, animation);
                    if (initialTarget?.IsActive == true)
                        new SimTether(actor, initialTarget, initialId: tether);
                });
        }

        /// <summary>生成归属指定施法者的网络宠物。宠物持有独立实体 ID，不加入小队或敌对列表。</summary>
        internal void SpawnPet(Character owner, NetworkNpcSpawnSpec spec, Action<SimActor> onReady, double duration = 0)
        {
            SimTimeline.ValidateSeconds(duration, nameof(duration));
            QueueNetworkSpawn(Spawn, Ready, timeoutSeconds: 5, onSpawned: Register);

            void Spawn(out NetworkCharacterSpawnRequest request) => _spawner.BeginSpawnNetworkBNpc(spec, out request, owner.Id);

            void Register(SimActor actor)
            {
                actor.BNpcNameId = spec.BNpcNameId;
                actor.PetOwner = owner.Identity;
                actor.BossBehaviorController = null;
                actor.Entity.Native.IsHostile.Set(false);
                CombatLog?.SpawnNpc(actor.Id, spec.TetherTargetId, spec.TetherId, spec.AnimationState);
            }

            void Ready(SimActor actor)
            {
                if (!owner.IsAlive)
                {
                    Delete(actor);
                    return;
                }

                if (duration > 0)
                    _scheduler.ScheduleAfter(duration, () => Delete(actor), "回收召唤物");
                onReady?.Invoke(actor);
            }
        }

        /// <summary>停止宠物技能和命令，保留实体直到退场演出完成。</summary>
        internal void DismissPet(SimActor pet)
        {
            ClearPlayerPet(pet.Entity.Identity);
            pet.PetOwner = null;
            pet.StopMoving();

            // 重新召唤宝石兽时，旧实体先播放死亡动作并切到死亡模式。
            // 2 秒后开始淡出，4 秒后从角色表回收。
            pet.ActorControl(ActorControlCategory.DeathAnimation);
            pet.ActorControl(ActorControlCategory.SetCharacterMode, (uint)CharacterModes.Dead);
            _scheduler.ScheduleAfter(2, () =>
            {
                if (pet.IsActive)
                    pet.ActorControl(ActorControlCategory.DeadFadeOut);
            }, "播放宠物退场淡出");
            _scheduler.ScheduleAfter(4, () => Delete(pet), "回收退场宠物");
        }

        /// <summary>为需要命令或派生技能的本机宠物同步实体与宠物栏。</summary>
        internal void RegisterPlayerPet(Character owner, SimActor actor, byte petId)
        {
            lock (_gate)
            {
                _playerPet = (owner, actor, petId);
                SetPlayerPetState(owner, petId, actor.Id);
            }
        }

        /// <summary>查询本机当前登记且仍在场的宠物及其 Pet 表行号。</summary>
        internal (SimActor Actor, byte PetId) GetPlayerPet(Character owner)
        {
            lock (_gate)
            {
                var pet = _playerPet.GetValueOrDefault();
                if (pet.Owner?.Identity != owner.Identity || !pet.Actor.IsActive)
                    return default;

                return (pet.Actor, pet.PetId);
            }
        }

        /// <summary>取得已登记的宠物，或将场上已有的同类宠物纳入本次模拟。</summary>
        internal SimActor GetOrAdoptPlayerPet(Character owner, EntityProvider provider, byte petId)
        {
            lock (_gate)
            {
                if (_playerPet.HasValue)
                {
                    var current = GetPlayerPet(owner);
                    return current.PetId == petId ? current.Actor : null;
                }

                var info = UIState.Instance().Buddy.PetInfo;
                if (info.IsNull())
                    return null;

                var pet = info.Pet;
                if (pet.IsNull() || pet.DataId.Get() != petId)
                    return null;

                var entityId = pet.EntityId.Get();
                if (entityId == 0 || entityId == 0xE0000000)
                    return null;

                var entity = provider.GetCharacters().FirstOrDefault(candidate => candidate.Id == entityId &&
                    candidate.ObjectKind == ObjectKind.BattleNpc && candidate.Native.OwnerId.Get() == owner.Id);
                if (entity == null)
                    return null;

                var actor = Attach(entity);
                _spawner.OwnNetworkCharacter(entity);
                _owned.Add(entity);
                actor.PetOwner = owner.Identity;
                _playerPet = (owner, actor, petId);
                return actor;
            }
        }

        /// <summary>在本机会话的宠物上执行召唤兽指令。</summary>
        internal bool TryHandlePetCommand(Character owner, PetCommand command, Vector3? destination)
        {
            lock (_gate)
            {
                var (actor, petId) = GetPlayerPet(owner);
                if (actor == null || !GameDataService.Instance.GetSheet<Pet>().GetRow(petId).NonCombatSummon)
                    return false;

                switch (command)
                {
                    case PetCommand.回收:
                        DismissPet(actor);
                        return true;
                    case PetCommand.跟随:
                    case PetCommand.截击:
                    case PetCommand.等待指示:
                        GameChat.SendEcho($"<se.11> 暂未实现召唤兽{command}");
                        return true;
                    case PetCommand.移动 when destination is Vector3 position:
                        // 宝石兽的跑动速度参数 60 对应约 6 米/秒。
                        // 沿用网络移动的水平路径，到达后同步落点高度和停止状态。
                        actor.MoveNetworkTo(new Vector2(position.X, position.Y), speedParam: 60, onArrived: () =>
                            actor.ActorMove(position, actor.Heading, 0));
                        break;
                    case PetCommand.待命:
                        actor.StopMoving();
                        break;
                    default:
                        return false;
                }

                owner.ActorControl(ActorControlCategory.UpdatePetState, a1: petId, a2: (uint)command);
                return true;
            }
        }

        private void ClearPlayerPet(EntityIdentity? pet = null)
        {
            lock (_gate)
            {
                if (!_playerPet.HasValue || (pet.HasValue && _playerPet.Value.Actor.Entity.Identity != pet.Value))
                    return;

                var current = _playerPet.Value;
                if (current.Owner.IsAlive)
                    SetPlayerPetState(current.Owner, 0, 0xE0000000);
                _playerPet = null;
            }
        }

        private static void SetPlayerPetState(Character owner, byte petId, uint entityId)
        {
            // SetCompanionEntity 的 a5=1 更新小队的 PetEntityId；UpdatePetState 同步本机 PetInfo 的类型。
            PacketDispatcher.HandleActorControl(owner.Id, ActorControlCategory.SetCompanionEntity,
                owner.Id, petId, entityId, 1, 1, 0, 0, 0, 0xE0000000, 0);
            owner.ActorControl(ActorControlCategory.UpdatePetState, a1: petId, a2: (uint)PetCommand.跟随);
        }

        internal SimActor[] GetPets(Character owner)
        {
            lock (_gate)
                return _actors.Values.Where(actor => actor.IsActive && actor.PetOwner == owner.Identity).ToArray();
        }

        /// <summary>生成网络玩家，默认复制自身外貌并优先采用已知的职业装备；就绪后在调度线程交付。</summary>
        public void SpawnNetworkPlayer(Job job, Action<SimActor> onReady, double timeoutSeconds = 5)
            => SpawnNetworkPlayer(new NetworkPlayerSpawnSpec
            {
                Job = job
            }, onReady, timeoutSeconds);

        public void SpawnNetworkPlayer(NetworkPlayerSpawnSpec spec, Action<SimActor> onReady, double timeoutSeconds = 5)
        {
            if (spec == null)
                throw new ArgumentNullException(nameof(spec));

            SimTimeline.ValidateAction(onReady, nameof(onReady));
            QueueNetworkSpawn((out NetworkCharacterSpawnRequest request) => _spawner.BeginSpawnNetworkPlayer(spec, out request),
                onReady, timeoutSeconds);
        }

        /// <summary>先预留整队槽位和实际 ID，在发送第一个生成包之前交付名单。</summary>
        internal SimActor[] PrepareNetworkParty(IReadOnlyList<NetworkPlayerSpawnSpec> specs, Action<uint[]> beforeDispatch)
        {
            var batch = new PendingNetworkSpawn[specs.Count];
            lock (_gate)
            {
                EnsureAcceptingEntities();
                const double timeoutSeconds = 5;
                var ids = new uint[specs.Count];

                try
                {
                    for (var i = 0; i < specs.Count; i++)
                    {
                        var spec = specs[i];
                        if (spec == null)
                            continue;

                        CheckPreparation();
                        batch[i] = QueueNetworkSpawn(
                            (out NetworkCharacterSpawnRequest request) => _spawner.BeginSpawnNetworkPlayer(spec, out request, deferDispatch: true),
                            null, timeoutSeconds);
                        ids[i] = batch[i].Request.EntityId;
                    }

                    beforeDispatch(ids);
                    foreach (var pending in batch)
                    {
                        if (pending == null)
                            continue;
                        CheckPreparation();
                        pending.Deadline = _scheduler.ElapsedSeconds + timeoutSeconds;
                        _spawner.DispatchNetworkCharacter(pending.Request);
                    }
                }
                catch
                {
                    foreach (var pending in batch)
                    {
                        if (pending == null)
                            continue;
                        if (TryCleanup(() => _spawner.CancelNetworkCharacter(pending.Request)))
                            _networkSpawns.Remove(pending);
                        else
                        {
                            // 发包可能部分成功，保留失败的请求供会话清理，禁止继续交付。
                            _acceptingEntities = false;
                            _networkPoll?.Cancel();
                            _networkPoll = null;
                        }
                    }
                    throw;
                }
            }

            return WaitForSpawns(batch);
        }

        private PendingNetworkSpawn QueueNetworkSpawn(BeginNetworkSpawn begin, Action<SimActor> onReady, double timeoutSeconds,
            Action<SimActor> onSpawned = null)
        {
            if (double.IsNaN(timeoutSeconds) || double.IsInfinity(timeoutSeconds) || timeoutSeconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(timeoutSeconds), "等待生成的超时必须是有限正数。");

            lock (_gate)
            {
                EnsureAcceptingEntities();
                var deadline = _scheduler.ElapsedSeconds + timeoutSeconds;

                if (double.IsInfinity(deadline))
                    throw new ArgumentOutOfRangeException(nameof(timeoutSeconds), "等待生成的截止时间超出范围。");

                var pending = new PendingNetworkSpawn
                {
                    OnReady = onReady,
                    OnSpawned = onSpawned,
                    Deadline = deadline
                };

                try
                {
                    begin(out pending.Request);
                }
                catch
                {
                    if (pending.Request != null && !pending.Request.Released)
                    {
                        // 发包内部回滚失败时仍保留原请求，只允许清理，不再轮询或交付结果。
                        pending.OnReady = null;
                        _networkSpawns.Add(pending);
                        _acceptingEntities = false;
                        _networkPoll?.Cancel();
                        _networkPoll = null;
                    }

                    throw;
                }

                _networkSpawns.Add(pending);
                if (onReady == null)
                    return pending;

                try
                {
                    ScheduleNetworkPoll();
                }
                catch (Exception scheduleError)
                {
                    _acceptingEntities = false;
                    pending.OnReady = null;

                    try
                    {
                        _spawner.CancelNetworkCharacter(pending.Request);
                        _networkSpawns.Remove(pending);
                    }
                    catch (Exception cleanupError)
                    {
                        throw new AggregateException("等待生成节点入队失败，取消请求也失败；已保留请求供清理重试。",
                            scheduleError, cleanupError);
                    }

                    throw;
                }

                return pending;
            }
        }

        /// <summary>只在开场准备期间等待本批。队员数组中本机对应的请求为空。</summary>
        private SimActor[] WaitForSpawns(PendingNetworkSpawn[] batch)
        {
            var actors = new SimActor[batch.Length];
            var remaining = batch.Count(pending => pending != null);
            while (remaining > 0)
            {
                _scheduler.WaitForPreparation(NetworkPollMilliseconds);
                lock (_gate)
                {
                    EnsureAcceptingEntities();
                    for (var i = 0; i < batch.Length; i++)
                    {
                        var pending = batch[i];
                        if (pending == null || !TryCompleteSpawn(pending))
                            continue;

                        actors[i] = pending.Actor;
                        _networkSpawns.Remove(pending);
                        batch[i] = null;
                        remaining--;
                    }
                }
            }

            // 最后一次原生查询期间也可能收到停止请求，停止后由会话回收这批实体。
            CheckPreparation();
            return actors;
        }

        private void CheckPreparation()
        {
            if (!_scheduler.IsRunning)
                throw new OperationCanceledException("模拟已停止，取消开场准备。");
        }

        private bool TryCompleteSpawn(PendingNetworkSpawn pending)
        {
            var entity = _spawner.TryCompleteNetworkCharacter(pending.Request);
            if (entity == null)
            {
                if (_scheduler.ElapsedSeconds < pending.Deadline)
                    return false;

                // 保留请求记录，异常处理停止会话时仍会重试取消原生队列。
                _spawner.CancelNetworkCharacter(pending.Request);
                throw new TimeoutException($"网络实体 {pending.Request.EntityId:X8} 未在期限内进入战斗列表。");
            }

            pending.Actor = Own(entity);
            pending.OnSpawned?.Invoke(pending.Actor);
            CombatLog?.Targetable(entity.Id, entity, pending.Request.Targetable ? 1u : 0u);
            return true;
        }

        private void ScheduleNetworkPoll()
        {
            if (_networkPoll != null && _networkPoll.IsCompleted)
                _networkPoll = null;

            if (_networkPoll != null || _networkSpawns.Count == 0 || !_acceptingEntities)
                return;

            var generation = _networkGeneration;
            _networkPoll = _scheduler.ScheduleAfter(NetworkPollMilliseconds / 1000.0, () => PollNetworkSpawns(generation), "等待网络实体就绪");
        }

        private void PollNetworkSpawns(long generation)
        {
            List<PendingNetworkSpawn> ready = null;

            lock (_gate)
            {
                if (!_acceptingEntities || generation != _networkGeneration)
                    return;

                _networkPoll = null;

                foreach (var pending in _networkSpawns)
                {
                    if (pending.Actor != null || !TryCompleteSpawn(pending))
                        continue;

                    if (ready == null)
                        ready = new List<PendingNetworkSpawn>();
                    ready.Add(pending);
                }

                ScheduleNetworkPoll();
            }

            if (ready == null)
                return;

            foreach (var pending in ready)
            {
                Action<SimActor> callback;

                lock (_gate)
                {
                    if (!_acceptingEntities || !_scheduler.IsRunning || generation != _networkGeneration ||
                        !_networkSpawns.Remove(pending))
                        continue;

                    // 这里领取回调；调用方可以在回调中清理会话，取消其他尚未领取的结果。
                    callback = pending.OnReady;
                    pending.OnReady = null;

                    if (_networkSpawns.Count == 0)
                    {
                        _networkPoll?.Cancel();
                        _networkPoll = null;
                    }
                }

                callback(pending.Actor);
            }
        }
    }
}
