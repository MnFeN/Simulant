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
using System.Runtime.CompilerServices;
using CharacterModes = Simulant.Game.FFCS.Client.Game.Character.CharacterModes;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using Pet = Lumina.Excel.Sheets.Pet;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        private delegate void BeginNetworkSpawn(out NetworkCharacterSpawnRequest request);

        private sealed class PendingNetworkSpawn
        {
            internal NetworkCharacterSpawnRequest Request;
            internal Action<SimActor> OnReady;
            internal double Deadline;
            internal SimActor Actor;
            internal Action<SimActor> OnSpawned;
            internal SimScheduleScope Scope;
        }

        private readonly List<PendingNetworkSpawn> _networkSpawns = new List<PendingNetworkSpawn>();
        private SimScheduledAction _networkPoll;
        private long _networkGeneration;
        private (Character Owner, SimActor Actor, byte PetId)? _playerPet;

        /// <summary>
        /// 通过网络包生成战斗实体。实体进入战斗列表后，在本会话调度线程执行一次回调。
        /// 停止会话会取消尚未领取的回调和原生生成队列；已领取的回调可以完成。
        /// </summary>
        public void SpawnNetworkBNpc(NetworkNpcSpawnSpec spec, Action<SimActor> onReady, double timeoutSeconds = 5)
        {
            if (spec == null)
                throw new ArgumentNullException(nameof(spec));

            // OverlayPlugin 的 272 行读取生成包 0x58、0x7C 和 0x95；这里对应连接对端、连线类型和动画状态。
            var parent = spec.TetherTargetId;
            var tether = spec.TetherId;
            var animation = spec.AnimationState;
            var enemyListVisibility = spec.EnemyListVisibility;
            QueueNetworkSpawn((out NetworkCharacterSpawnRequest request) => _spawner.BeginSpawnNetworkBNpc(spec, out request),
                onReady, timeoutSeconds, actor =>
                {
                    RegisterEnemy(actor, enemyListVisibility);
                    CombatLog?.AddEncounterNpc(actor.Entity, spec);
                    CombatLog?.SpawnNpc(actor.Id, parent, tether, animation);
                });
        }

        /// <summary>生成归属指定施法者的网络宠物。宠物持有独立实体 ID，不加入小队或敌对列表。</summary>
        internal void SpawnPet(Character owner, NetworkNpcSpawnSpec spec, Action<SimActor> onReady, double duration = 0)
        {
            SimTimeline.ValidateSeconds(duration, nameof(duration));
            QueueNetworkSpawn((out NetworkCharacterSpawnRequest request) => _spawner.BeginSpawnNetworkBNpc(spec, out request, owner.Id),
                actor =>
                {
                    if (!owner.IsAlive)
                    {
                        Delete(actor);
                        return;
                    }

                    if (duration > 0)
                        _scheduler.ScheduleAfter(duration, () => Delete(actor), "回收召唤物");
                    onReady?.Invoke(actor);
                }, timeoutSeconds: 5, onSpawned: actor =>
                {
                    actor.PetOwner = owner.Identity;
                    actor.BossBehaviorController = null;
                    actor.Entity.Native.IsHostile.Set(false);
                    CombatLog?.SpawnNpc(actor.Id, spec.TetherTargetId, spec.TetherId, spec.AnimationState);
                });
        }

        /// <summary>停止宠物技能和命令，保留实体直到退场演出完成。</summary>
        internal void DismissPet(SimActor pet)
        {
            ClearPlayerPet(pet.Entity.Identity);
            pet.PetOwner = null;
            pet.StopMoving();

            // 回放中重新召唤宝石兽时，旧实体先播放死亡动作并切到死亡模式，
            // 约 2 秒后收到 DeadFadeOut，约 4 秒后才从角色表回收。
            pet.ActorControl(ActorControlCategory.DeathAnimation);
            pet.ActorControl(ActorControlCategory.SetStatus, (uint)CharacterModes.Dead);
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
                        // 国服 7.58 回放中宝石兽常规跑动使用的速度参数为 60，约 6 米/秒。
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

                owner.ActorControl(ActorControlCategory.ShowPetHotbar, a1: petId, a2: (uint)command);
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
            // SetCompanionEntity 的 a5=1 更新小队的 PetEntityId；ShowPetHotbar 同步本机 PetInfo 的类型。
            PacketDispatcher.HandleActorControl(owner.Id, ActorControlCategory.SetCompanionEntity,
                owner.Id, petId, entityId, 1, 1, 0, 0, 0, 0xE0000000, 0);
            owner.ActorControl(ActorControlCategory.ShowPetHotbar, a1: petId, a2: (uint)PetCommand.跟随);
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

            QueueNetworkSpawn((out NetworkCharacterSpawnRequest request) => _spawner.BeginSpawnNetworkPlayer(spec, out request),
                onReady, timeoutSeconds);
        }

        /// <summary>先预留整队槽位和实际 ID，在发送第一个生成包之前交付名单。</summary>
        internal void SpawnNetworkParty(IReadOnlyList<NetworkPlayerSpawnSpec> specs, Action<uint[]> beforeDispatch,
            Action<int, SimActor> onReady)
        {
            lock (_gate)
            {
                EnsureAcceptingEntities();
                const double timeoutSeconds = 5;
                var ids = new uint[specs.Count];
                var prepared = new List<PendingNetworkSpawn>(specs.Count);

                try
                {
                    for (var i = 0; i < specs.Count; i++)
                    {
                        var spec = specs[i];
                        if (spec == null)
                            continue;

                        var slot = i;
                        var pending = QueueNetworkSpawn(
                            (out NetworkCharacterSpawnRequest request) => _spawner.BeginSpawnNetworkPlayer(spec, out request, deferDispatch: true),
                            actor => onReady(slot, actor), timeoutSeconds,
                            onSpawned: actor => CombatLog?.AddEncounterPlayer(actor.Entity, spec.Name), deferDispatch: true);
                        prepared.Add(pending);
                        ids[slot] = pending.Request.EntityId;
                    }

                    beforeDispatch(ids);
                    foreach (var pending in prepared)
                    {
                        pending.Deadline = _scheduler.ElapsedSeconds + timeoutSeconds;
                        _spawner.DispatchNetworkCharacter(pending.Request);
                    }
                    ScheduleNetworkPoll();
                }
                catch
                {
                    foreach (var pending in prepared)
                    {
                        pending.OnReady = null;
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
        }

        private PendingNetworkSpawn QueueNetworkSpawn(BeginNetworkSpawn begin, Action<SimActor> onReady, double timeoutSeconds,
            Action<SimActor> onSpawned = null, bool deferDispatch = false)
        {
            if (onReady == null)
                throw new ArgumentNullException(nameof(onReady));

            foreach (var callback in onReady.GetInvocationList())
                if (callback.Method.IsDefined(typeof(AsyncStateMachineAttribute), false))
                    throw new ArgumentException("生成完成回调必须同步执行；延迟操作请另排时间轴节点。", nameof(onReady));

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
                    Scope = _scheduler.CurrentScope,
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
                if (deferDispatch)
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

        private void ScheduleNetworkPoll()
        {
            if (_networkPoll != null && _networkPoll.IsCompleted)
                _networkPoll = null;

            if (_networkPoll != null || _networkSpawns.Count == 0 || !_acceptingEntities)
                return;

            var generation = _networkGeneration;
            _networkPoll = _scheduler.ScheduleAfter(0.016, () => PollNetworkSpawns(generation), "等待网络实体就绪",
                finishOnMechanicFailure: false, scope: _scheduler.RootScope);
        }

        private void PollNetworkSpawns(long generation)
        {
            List<PendingNetworkSpawn> ready = null;

            lock (_gate)
            {
                if (!_acceptingEntities || generation != _networkGeneration || IsCurrentWorld?.Invoke() == false)
                    return;

                _networkPoll = null;

                foreach (var pending in _networkSpawns.ToArray())
                {
                    if (pending.Scope.IsCancelled)
                    {
                        if (_networkSpawns.Contains(pending))
                            CancelPendingNetworkSpawn(pending);
                        continue;
                    }

                    if (pending.Actor != null)
                        continue;

                    var entity = _spawner.TryCompleteNetworkCharacter(pending.Request);

                    if (entity != null)
                    {
                        AdoptNetworkSpawn(pending, entity);

                        if (ready == null)
                            ready = new List<PendingNetworkSpawn>();

                        ready.Add(pending);
                    }
                    else if (_scheduler.ElapsedSeconds >= pending.Deadline)
                    {
                        // 保留请求记录，异常处理停止会话时仍会重试取消原生队列。
                        _spawner.CancelNetworkCharacter(pending.Request);
                        throw new TimeoutException($"网络实体 {pending.Request.EntityId:X8} 未在期限内进入战斗列表。");
                    }
                }

                ScheduleNetworkPoll();
            }

            if (ready != null)
                DeliverNetworkSpawns(ready, generation);
        }

        private void AdoptNetworkSpawn(PendingNetworkSpawn pending, Character entity)
        {
            _scheduler.RunInScope(pending.Scope, () =>
            {
                pending.Actor = Own(entity, pending.Scope);
                pending.OnSpawned?.Invoke(pending.Actor);
                CombatLog?.Targetable(entity.Id, entity, pending.Request.Targetable ? 1u : 0u);
            });
        }

        private void DeliverNetworkSpawns(List<PendingNetworkSpawn> ready, long generation)
        {
            foreach (var pending in ready)
            {
                Action<SimActor> callback;

                lock (_gate)
                {
                    if (!_acceptingEntities || !_scheduler.IsRunning || generation != _networkGeneration ||
                        pending.Scope.IsCancelled || IsCurrentWorld?.Invoke() == false ||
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

                _scheduler.RunInScope(pending.Scope, () => callback(pending.Actor));
            }
        }

        private void CancelPendingNetworkSpawn(PendingNetworkSpawn pending)
        {
            pending.OnReady = null;
            pending.OnSpawned = null;
            if (pending.Actor == null)
                _spawner.CancelNetworkCharacter(pending.Request);
            _networkSpawns.Remove(pending);
        }
    }
}
