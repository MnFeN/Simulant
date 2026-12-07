using Simulant.Game;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;
using System.Linq;

namespace Simulant.Content.U7a.Presets
{
    /// <summary>同一推进节点下，场景就绪、可选中、开战和机制原点的目标秒数。</summary>
    internal sealed class SoloJunctionTiming
    {
        internal double SceneReadyAt { get; }
        internal double TargetableAt { get; }
        internal double EngagedAt { get; }
        internal double OriginAt { get; }
        internal double PrepareAt { get; }
        internal double ReadyTimeout { get; }
        internal bool TargetableAfterEngaged { get; }

        internal SoloJunctionTiming(double sceneReadyAt, double targetableAt, double engagedAt, double originAt,
            double prepareAt, bool targetableAfterEngaged = false, double readyTimeout = 5)
        {
            SceneReadyAt = sceneReadyAt;
            TargetableAt = targetableAt;
            EngagedAt = engagedAt;
            OriginAt = originAt;
            PrepareAt = prepareAt;
            ReadyTimeout = readyTimeout;
            TargetableAfterEngaged = targetableAfterEngaged;
        }

        internal double TargetableTime(double anchor, double readyAt) => Math.Max(anchor + TargetableAt, readyAt);

        internal double EngageTime(double anchor, double readyAt, double targetableAt, double environmentAt)
        {
            var afterScene = TargetableAfterEngaged ? readyAt : targetableAt + (EngagedAt - TargetableAt);
            return Math.Max(anchor + EngagedAt, Math.Max(afterScene, environmentAt));
        }

        internal double MechanicOrigin(double actualEngageAt) => actualEngageAt + (OriginAt - EngagedAt);
    }

    internal sealed partial class SoloEncounterLogic
    {
        private sealed class Junction
        {
            internal readonly SoloStage Next;
            internal readonly SoloJunctionTiming Timing;
            internal readonly double? EarliestReleaseAt;
            internal readonly Action<JunctionRun, SimActor> Play;
            internal readonly bool PreserveTargetable, WaitsForPresentation;
            internal readonly Func<SimActor, SimActor[]> RetainActors;
            internal readonly Action<JunctionRun> OnEngaged;

            internal Junction(SoloStage next, SoloJunctionTiming timing, Action<JunctionRun, SimActor> play,
                bool preserveTargetable = false, bool waitsForPresentation = false,
                Func<SimActor, SimActor[]> retainActors = null, Action<JunctionRun> onEngaged = null, double? earliestReleaseAt = null)
            {
                Next = next;
                Timing = timing;
                Play = play;
                PreserveTargetable = preserveTargetable;
                WaitsForPresentation = waitsForPresentation;
                RetainActors = retainActors;
                OnEngaged = onEngaged;
                EarliestReleaseAt = earliestReleaseAt;
            }
        }

        // 国服 7.59 R2 第三把，起读和结算各按原包定位。
        private static readonly SoloJunctionTiming J1 = new SoloJunctionTiming(4.235, 4.235, 10.459, 10.459, 0.346);
        private static readonly SoloJunctionTiming J2 = new SoloJunctionTiming(35.760, 35.760, 36.776, 36.776, 31.935);
        private static readonly SoloJunctionTiming J3 = new SoloJunctionTiming(11.236, 27.592, 27.684, 27.684, 7.236);
        private static readonly SoloJunctionTiming J4 = new SoloJunctionTiming(18.942, 18.942, 24.168, 24.168, 14.075);
        private static readonly double[] IceFreezeOffsets = { 13.719, 13.755, 13.806, 13.842, 13.895, 13.943, 13.979, 14.026 };

        // 时间轴伤害 Hit 列，「绝对零度」和「连结」。
        internal const uint AbsoluteZeroRecordedDamage = 185_000;
        internal const uint FusionLightRecordedDamage = 180_000;
        private const double IceSpeakerSpawnLead = 2.978;
        private const double MemoryEndActorDespawnAt = 26.132;

        private Junction GetJunction(SoloStage from)
        {
            switch (from)
            {
                case SoloStage.P1:
                    return new Junction(SoloStage.P2, J1, PlayWarriorDeath);
                case SoloStage.P2:
                    return new Junction(SoloStage.P25, J2, PlayAbsoluteZero, preserveTargetable: true,
                        waitsForPresentation: true, onEngaged: HandOffReplayShiva);
                case SoloStage.P25:
                    return new Junction(SoloStage.P3, J3, PlayFusionLight, waitsForPresentation: true,
                        retainActors: RetainFusionActors);
                case SoloStage.P3:
                    return new Junction(SoloStage.P4, J4, PlayMemoryEnd, preserveTargetable: true,
                        earliestReleaseAt: MemoryEndActorDespawnAt);
                case SoloStage.Crystallize:
                    return new Junction(SoloStage.P5, J5, PlayPandoraJunction, preserveTargetable: true, waitsForPresentation: true,
                        retainActors: _ => _crystal.RetainedActors);
                default: throw new InvalidOperationException($"{StageName(from)}没有独立交界。");
            }
        }

        private SimActor[] RetainFusionActors(SimActor speaker)
        {
            var ice = (AbsoluteZeroLogic)_activeRun.Logic;
            return new[] { speaker, _replayShiva ?? ice.JunctionShiva, ice.JunctionActor }.Concat(ice.JunctionDarkCrystals)
                .Where(actor => actor != null).ToArray();
        }

        private void HandOffReplayShiva(JunctionRun run)
        {
            if (_replayShiva != null)
                EntityManager.TransferStageActors(run.Scope, run.Next.Scope, new[] { _replayShiva });
        }

        private static SimActor NextBoss(JunctionRun run) => (run.Next.Logic as U7aExerciseLogic)?.JunctionActor;

        private void ReplayTalk(uint text, uint name, SimActor speaker = null)
            => U7aExerciseLogic.ShowDialogue(Party[(int)_playerRole - 1], _host.ZoneService.ContentDirectorId, text, name, speaker);

        private void ReplayDirector(uint command, uint param1, uint param2 = 0)
            => Party[(int)_playerRole - 1].ActorControlSelf(ActorControlCategory.DirectorUpdate,
                _host.ZoneService.ContentDirectorId, command, param1, param2);

        private void PlayWarriorDeath(JunctionRun run, SimActor warrior)
        {
            At(run, 3.067, () => warrior.ActorControl(ActorControlCategory.DeadFadeOut), "绝命战士死亡淡出");
            At(run, J1.TargetableAt, warrior.Entity.DisableDraw, "隐藏绝命战士模型");
            At(run, 4.763, () => EntityManager.Delete(warrior), "回收绝命战士");
            At(run, 0.179, () =>
            {
                WriteReplayBgm(U7a.P2.BGM);
                WriteReplayEnvironment(() => PlayMapEffect(0x17, 2, 1));
                WriteReplayWeather(U7a.P2.Weather, 0);
                run.EnvironmentAt = Scheduler.ElapsedSeconds;
                TryEngage(run);
            }, "播放 P2 BGM 并切换环境");
            At(run, 0.213, () => ReplayDirector(0x8000001E, 789), "P2 导演配置");
        }

        private void PrepareIceSpeaker(StageRun next, double at)
        {
            if (next.IntroSpeakerQueued)
                return;
            next.IntroSpeakerQueued = true;
            Scheduler.Schedule(at, () =>
            {
                if (Session.Result.HasValue)
                    return;
                var spec = AbsoluteZeroLogic.SpeakerSpec(0);
                spec.EventId = _host.ZoneService.ContentDirectorId;
                spec.DisplayFlags = 0x6000B;
                EntityManager.SpawnNetworkBNpc(spec, speaker =>
                {
                    speaker.Entity.DisableDraw();
                    next.IntroSpeaker = speaker;
                });
            }, "预备冰晶交界台词演员", finishOnMechanicFailure: false, scope: next.Scope);
        }

        private void PlayAbsoluteZero(JunctionRun run, SimActor shiva)
        {
            const double hit = 10.861, cold = 13.188, freeze = 13.719, thaw = 29.647;
            const float coldBaitRadius = 2.25f;
            var center = P42时间结晶Plan.Center;
            var self = (int)_playerRole - 1;
            _replayShiva = shiva;
            PrepareIceSpeaker(run.Next, run.Anchor);
            // R2 #79563、#80077：寒波前先靠近场心，D3 从西北内圈被击退到西北 12 米处。
            for (var slot = 0; slot < Party.Count; slot++)
            {
                if (slot == self)
                    continue;

                var outward = Vector2.Normalize(U7aP2ExerciseLogic.BanishOffset(slot, spread: true));
                Party[slot].MoveForMechanic(center + outward * coldBaitRadius, run.Anchor + hit,
                    run.Anchor + cold, urgent: true);
            }

            // R2 #78819–78874：冰巫女回到中央并转向南，接绝对零度。
            shiva.ActorControl(ActorControlCategory.FinishTimelineMoveAtServerPosition);
            shiva.ActorSetPos(new Vector3(center, 0), 0);
            shiva.Cast(ActionId.绝对零度_读条, target: shiva, castTime: 9.7f, executeOnFinish: false);
            At(run, 5.915, () => ReplayTalk(17, 9347, shiva), "绝对零度台词");
            At(run, 9.970, () =>
            {
                shiva.ExecuteActionEffect(ActionId.绝对零度_读条, shiva);
                shiva.SetTargetable(false);
            }, "绝对零度结算并禁选希瓦");
            At(run, 12.551, () =>
            {
                var speaker = run.Next.IntroSpeaker;
                PlayAfterDrawReady(run, speaker, () =>
                {
                    shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 3238);
                    speaker.ActorControl(ActorControlCategory.PlayActionTimeline, 4565);
                    shiva.ActorControl(ActorControlCategory.SetModelState, 7);
                    speaker.ActorControl(ActorControlCategory.SetModelState, 4);
                });
            }, "希瓦冻结演出");
            At(run, 12.816, () => ReplayTalk(18, 9347, shiva), "希瓦冻结台词");
            At(run, 15.054, () => ReplayDirector(0x40000007, 1, 1), "冰晶交界导演指令");
            At(run, 17.548, () => ReplayTalk(19, 9326, run.Next.IntroSpeaker), "冰晶交界台词十九");
            At(run, 21.571, () => ReplayTalk(20, 9326, run.Next.IntroSpeaker), "冰晶交界台词二十");
            At(run, 26.128, () => WriteReplayEnvironment(() => PlayMapEffect(0x18, 2, 1)), "开放场中冰块");
            At(run, 26.310, () => ReplayTalk(21, 9326, run.Next.IntroSpeaker), "冰晶交界台词二十一");
            At(run, 28.228, () =>
            {
                foreach (var member in Party)
                    member.RemoveStatus(StatusId.过量光);
            }, "解除过量光");
            At(run, 33.663, () => ReplayTalk(22, 9326, run.Next.IntroSpeaker), "冰晶交界台词二十二");
            At(run, 33.757, () => (run.Next.Logic as AbsoluteZeroLogic)?.PlaySpeakerChannel(), "冰晶台词演员开始引导");
            At(run, 34.692, () => run.Next.IntroSpeaker?.ActorControl(ActorControlCategory.SetModelState, 5), "冰晶台词演员蓄力姿态");

            PrepareJunctionHelper(helper =>
            {
                At(run, hit, () =>
                {
                    Raidwide(helper, ActionId.绝对零度_结算);
                    After(run, cold - hit, () =>
                    {
                        Raidwide(helper, ActionId.寒波, damageHits: false);
                        foreach (var member in Party)
                        {
                            var direction = member.Pos - center;
                            member.ApplyKnockback((float)Math.Atan2(direction.X, direction.Y), center, 10, 0.45f);
                        }
                        After(run, freeze - cold, () =>
                        {
                            for (var slot = 0; slot < Party.Count; slot++)
                            {
                                var member = Party[slot];
                                After(run, IceFreezeOffsets[slot] - freeze,
                                    () => EntityManager.SetMovementLockStatus(member, (ushort)StatusId.冻结, 0, 0, helper),
                                    "交界辅助施加冻结");
                            }
                            After(run, thaw - freeze, () =>
                            {
                                foreach (var member in Party)
                                    member.RemoveStatus(StatusId.冻结, helper);
                                run.PresentationReady = true;
                                TryEngage(run);
                            }, "全队解除冻结");
                        }, "冻结全队");
                    }, "寒波");
                }, "绝对零度命中");
            }, height: 0.04f);
        }

        private void PlayFusionLight(JunctionRun run, SimActor iceShiva)
        {
            const double fusionHit = 13.329;
            var ice = (AbsoluteZeroLogic)_activeRun.Logic;
            var crystal = ice.JunctionActor;
            At(run, 1.465, () =>
            {
                foreach (var dark in ice.JunctionDarkCrystals)
                    EntityManager.Delete(dark);
            }, "回收四颗暗水晶");
            if (crystal != null)
            {
                At(run, 8.060, () => crystal.ActorControl(ActorControlCategory.DeadFadeOut), "永久冰晶死亡淡出");
                At(run, 9.893, () => EntityManager.Delete(crystal), "回收永久冰晶");
            }
            var shiva = _replayShiva ?? ice.JunctionShiva;
            _replayShiva = null;
            var appearancePlayed = false;
            AbsoluteZeroLogic.GatherAtC(Party, (int)_playerRole - 1, run.Anchor, run.Anchor + fusionHit);
            At(run, 0.035, () =>
            {
                WriteReplayBgm(U7a.P3.BGM);
                shiva.ActorControl(ActorControlCategory.SetModelState, 31);
                foreach (var dark in ice.JunctionDarkCrystals)
                    dark.ActorControl(ActorControlCategory.ActorVisualControl, dark.Id, 1, 0, 100);
                WriteReplayEnvironment(() =>
                {
                    PlayMapEffect(0x18, 8, 4);
                    PlayMapEffect(0x19, 2, 1);
                });
            }, "隐藏冰晶并开启碎冰");
            At(run, 0.122, () => shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 3239), "希瓦解冻起手");
            At(run, 3.200, () => ReplayTalk(23, 9326, iceShiva), "融合光波台词二十三");
            At(run, 6.063, () => WriteReplayEnvironment(() => PlayMapEffect(0x19, 8, 4)), "关闭碎冰");
            At(run, 9.225, () => ReplayTalk(24, 12809, shiva), "融合光波台词二十四");
            At(run, 11.236, () =>
            {
                if (NextBoss(run) == null)
                    run.WhenSceneReady = PlayAppearance;
                else
                    PlayAppearance();
            }, "融合光波演员动作");
            PrepareJunctionHelper(helper =>
            {
                At(run, 13.238, () =>
                {
                    helper.ActorControl(ActorControlCategory.SetCompanionOwnerId, shiva.Id);
                    shiva.ActorControl(ActorControlCategory.SetModelState, 0);
                }, "融合光波前模型恢复");
                At(run, fusionHit, () => Raidwide(helper, ActionId.融合光波), "融合光波");
                At(run, 27.471, () => helper.ActorControl(ActorControlCategory.SetCompanionOwnerId, 0xE0000000),
                    "解除融合光波辅助归属");
            }, height: 0.04f);
            At(run, 16.225, () => ReplayTalk(25, 9326, iceShiva), "融合光波台词二十五");
            At(run, 24.257, () => ReplayTalk(26, 9832, NextBoss(run)), "巫女登场台词");
            At(run, 25.364, () => shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 4581), "旧希瓦退场动作");
            At(run, 27.556, () =>
            {
                EntityManager.Delete(shiva);
                EntityManager.Delete(iceShiva);
                WriteReplayEnvironment(() =>
                {
                    PlayMapEffect(0x17, 8, 4);
                    PlayMapEffect(0x28, 2, 1);
                    PlayMapEffect(0x29, 2, 1);
                    ReplayDirector(0x8000001E, 790);
                });
                WriteReplayWeather(U7a.P3.Weather, 0);
                run.EnvironmentAt = Scheduler.ElapsedSeconds;
                FinishPresentation();
            }, "切换 P3 地板和天气");

            void PlayAppearance()
            {
                run.WhenSceneReady = null;
                var oracle = NextBoss(run);
                PlayAfterDrawReady(run, oracle, () =>
                {
                    // R2 #84543：三名演员在同一个节点按包序起动作。
                    if (shiva.IsActive)
                        shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 3240);
                    if (iceShiva.IsActive)
                        iceShiva.ActorControl(ActorControlCategory.PlayActionTimeline, 4574);
                    oracle.ActorControl(ActorControlCategory.PlayActionTimeline, 4563);
                    appearancePlayed = true;
                    FinishPresentation();
                });
            }

            void FinishPresentation()
            {
                if (!appearancePlayed || !run.EnvironmentAt.HasValue)
                    return;
                run.PresentationReady = true;
                TryScheduleOpening(run);
                TryEngage(run);
            }
        }

        private void PlayAfterDrawReady(JunctionRun run, SimActor actor, Action play)
        {
            // 网络生成回调只确认对象表已登记，绘制对象还要等客户端更新。
            actor.SetReadyToDraw();
            actor.EnableDraw();
            var deadline = Scheduler.ElapsedSeconds + 1;
            CheckDraw();

            void CheckDraw()
            {
                if (!actor.IsActive)
                    return;
                if (actor.Entity.Native.DrawObject.Ptr != IntPtr.Zero)
                {
                    play();
                    return;
                }
                if (Scheduler.ElapsedSeconds >= deadline)
                {
                    _host.LogWarning($"交界演员 {actor.Id:X8} 的绘制对象仍未就绪，继续执行演出时间轴。");
                    play();
                    return;
                }
                After(run, 0.05, CheckDraw, "等待交界演员绘制就绪");
            }
        }

        private void PlayMemoryEnd(JunctionRun run, SimActor gaia)
        {
            gaia.Cast(ActionId.记忆终结, target: gaia, castTime: 9.7f, executeOnFinish: false);
            At(run, 9.958, () => gaia.ExecuteActionEffect(ActionId.记忆终结, gaia), "巫女记忆终结结算");
            PrepareJunctionHelper(helper => At(run, 10.052,
                () => Raidwide(helper, ActionId.记忆终结_结算), "记忆终结全屏"));
            At(run, 13.530, () => gaia.SetTargetable(false), "旧巫女禁选");
            At(run, 13.619, () => gaia.ActorControl(ActorControlCategory.PlayActionTimeline, 0x0C8D), "旧巫女退场动作");
            At(run, 14.564, () => gaia.ActorControl(ActorControlCategory.SetModelState, 4), "旧巫女模型变化");
            At(run, 15.904, () => ReplayTalk(28, 12809, NextBoss(run)), "希瓦登场台词");
            At(run, 20.052, () => gaia.ActorControl(ActorControlCategory.PlayActionTimeline, 0x0C8E), "旧巫女转场动作");
            At(run, 20.502, () => WriteReplayBgm(1), "淡出 P3 BGM");
            At(run, 20.995, () => gaia.ActorControl(ActorControlCategory.SetModelState, 0), "旧巫女模型恢复");
            At(run, 21.662, () => gaia.ActorControl(ActorControlCategory.PlayActionTimeline, 0x11E0), "旧巫女最后动作");
            At(run, 22.508, () =>
            {
                WriteReplayBgm(U7a.P4.BGM);
                run.EnvironmentAt = Scheduler.ElapsedSeconds;
                TryEngage(run);
            }, "播放 P4 BGM");
            At(run, 24.033, () => ReplayTalk(29, 12809, NextBoss(run)), "赋形前台词");
            At(run, 24.753, () => gaia.ActorControl(ActorControlCategory.ActorVisualControl, gaia.Id, 1, 0, 100), "旧巫女淡出");
            At(run, MemoryEndActorDespawnAt, () => EntityManager.Delete(gaia), "回收旧巫女");
        }

        private void PrepareJunctionHelper(Action<SimActor> ready, float height = 0)
            => Dummy(new Vector3(P42时间结晶Plan.Center, height), 0, ready, nameId: 12809);

        private void Raidwide(SimActor source, ActionId skill, bool damageHits = true)
            => source.ExecuteActionEffectAt(skill, source.Pos3D, source.Heading, hitTargets: Party, packetTargetCapacity: 8,
                damageHits: damageHits);
    }
}
