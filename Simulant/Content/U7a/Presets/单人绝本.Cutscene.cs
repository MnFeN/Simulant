using System;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Simulation.Runtime;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    internal sealed partial class SoloEncounterLogic
    {
        private const uint PandoraDirectorId = 0x800375BF;
        private const uint PandoraDirectorStart = 0x8000001A, PandoraDirectorEnd = 0x8000001B;
        private const double PandoraEndAfterEngage = 2, PandoraBossDespawnAfterEnd = 0.085, PandoraWyrmReleaseAfterEnd = 0.483;

        // 国服 7.59 R2 第三把，以末段绝对零度起读为零点。
        private const double ShivaActionAt = 8.751, KnockdownAt = 9.647;
        private const double PandoraPrepareAt = 3.530, PandoraTargetableAt = 77.086;
        private const double DirectorDelay = 1.125, CrystalDelay = 3.123, PhantomDespawnDelay = 3.520;
        private const double FirstMusicDelay = 16.141, FloorDelay = 23.178, SecondMusicDelay = 55.710;
        private const double PandoraAttractDelay = 0.456;
        private const uint PandoraAttractRow = 57;
        private static readonly SoloJunctionTiming J5 = new SoloJunctionTiming(PandoraPrepareAt, PandoraTargetableAt,
            PandoraTargetableAt - PandoraLogic.ReplayOpeningLeadInSeconds, PandoraTargetableAt, PandoraPrepareAt,
            targetableAfterEngaged: true);

        private uint _pandoraPresentationListener;

        private void PlayPandoraJunction(JunctionRun run, SimActor actor)
        {
            var retained = _crystal.RetainedActors;
            var shiva = retained[0];
            var gaia = retained[1];
            var listener = Party[(int)_playerRole - 1];
            BeforeKnockdown(KnockdownAt, () =>
            {
                gaia.ActorControl(ActorControlCategory.PlayActionTimeline, 4576);
                shiva.Cast(ActionId.绝对零度_转场读条, target: shiva, castTime: 9.7f, executeOnFinish: false);
            }, "末段绝对零度起读");
            BeforeKnockdown(8.620, () =>
            {
                shiva.StopCasting();
                shiva.SetTargetable(false);
            }, "希瓦转场前收读条并禁选");
            BeforeKnockdown(8.528, () => shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 4581),
                "希瓦转场前动作");
            BeforeKnockdown(6.337, () =>
            {
                shiva.ActorSetPos(new Vector3(94.5f, 100, 0), 0);
                gaia.ActorSetPos(new Vector3(105.5f, 100, 0), 0);
                listener.ActorControlSelf(ActorControlCategory.DirectorUpdate, PandoraDirectorId, 0x8000001E, 791);
            }, "转场双 Boss 站位");
            BeforeKnockdown(6.117, () =>
            {
                gaia.ActorControl(ActorControlCategory.PlayActionTimeline, 4564);
                shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 7747);
            }, "转场双 Boss 显现");
            BeforeKnockdown(4.016,
                () => U7aExerciseLogic.ShowDialogue(listener, PandoraDirectorId, 54, 12809, shiva), "希瓦转场台词");

            var shivaPlayed = false;
            SimActor knockdownSource = null;
            At(run, ShivaActionAt, () =>
            {
                _crystal.PlayExitAction();
                shivaPlayed = true;
                ScheduleKnockdown();
            }, "希瓦转场演出");
            Dummy(new Vector3(100, 115, 0), 0, helper =>
            {
                knockdownSource = helper;
                ScheduleKnockdown();
            }, nameId: 12809);

            void BeforeKnockdown(double lead, Action play, string name)
                => At(run, KnockdownAt - lead, play, name);

            void ScheduleKnockdown()
            {
                var helper = knockdownSource;
                if (!shivaPlayed || helper == null)
                    return;

                After(run, KnockdownAt - ShivaActionAt, () =>
                {
                    helper.ExecuteActionEffectAt(ActionId.转场击倒, helper.Pos3D, helper.Heading,
                        hitTargets: Party, packetTargetCapacity: 8, damageHits: false);
                    foreach (var member in Party)
                        member.SetStatus(StatusId.击倒, seconds: 0, param: 3783, source: helper);

                    After(run, PandoraAttractDelay, () => AttractPartyToPandoraEntrance(helper), "牵引全队至南侧");
                    run.FinishPresentation = () => EndPandoraJunction(run, helper);
                    SchedulePandoraPresentation(run, listener, shiva, gaia);
                }, "交界辅助施加击倒");
            }
        }

        private void AttractPartyToPandoraEntrance(SimActor source)
        {
            // R2 #122573 的 40232 对八人带 Attract 57，#122582 开始牵引。
            var attract = GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Attract>().GetRow(PandoraAttractRow);
            foreach (var member in Party)
            {
                var direction = source.Pos - member.Pos;
                var remaining = (float)attract.MinRemainingDistance;
                if (attract.UseDistanceBetweenHitboxes)
                    remaining += source.Entity.HitboxRadius + member.Entity.HitboxRadius;
                var distance = Math.Min(direction.Length() - remaining, attract.MaxDistance);
                if (distance > 0)
                    member.ApplyKnockback((float)Math.Atan2(direction.X, direction.Y), null, distance, distance / attract.Speed);
            }
        }

        private void SchedulePandoraPresentation(JunctionRun run, SimActor listener, SimActor shiva, SimActor gaia)
        {
            var knockdownAt = Scheduler.ElapsedSeconds;
            After(run, DirectorDelay, () =>
            {
                if (run.OpeningScheduled)
                    StartPresentation();
                else
                    run.WhenSceneReady = StartPresentation;
            }, "导演启动 P4→P5 演出");
            void StartPresentation()
            {
                run.WhenSceneReady = null;
                _pandoraReadyAt = run.Next.ReadyAt;
                _pandoraPresentationListener = listener.Id;
                listener.ActorControlSelf(ActorControlCategory.DirectorUpdate, PandoraDirectorId, PandoraDirectorStart, 1, 1);
                shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 4578);
                gaia.ActorControl(ActorControlCategory.PlayActionTimeline, 4573);
                ((PandoraLogic)run.Next.Logic).JunctionActor.ActorControl(ActorControlCategory.PlayActionTimeline, 4561);
                run.PresentationReady = true;

                Schedule(run, knockdownAt + CrystalDelay, () =>
                {
                    WriteReplayEnvironment(() => PlayMapEffect(0x2E, 8, 4));
                    _crystal.HideJunctionCrystal();
                }, "隐藏正北水晶");
                if (_crystal.BorrowedScene is P4场景 scene)
                    Schedule(run, knockdownAt + PhantomDespawnDelay, () =>
                    {
                        EntityManager.Delete(scene.Gaia);
                        EntityManager.Delete(scene.Ryne);
                    }, "回收北侧幻影");
                Schedule(run, knockdownAt + FirstMusicDelay, () => WriteReplayBgm(1), "转场切换 BGM");
                Schedule(run, knockdownAt + FloorDelay, () =>
                {
                    WriteReplayEnvironment(() =>
                    {
                        PlayMapEffect(0x28, 8, 4);
                        PlayMapEffect(0x29, 4, 4);
                        PlayMapEffect(0x2F, 2, 1);
                    });
                    WriteReplayWeather(U7a.P5.Weather, 0);
                }, "切换 P5 场地和天气");
                Schedule(run, knockdownAt + SecondMusicDelay, () =>
                {
                    WriteReplayBgm(U7a.P5.BGM);
                    run.EnvironmentAt = Scheduler.ElapsedSeconds;
                    TryEngage(run);
                }, "播放 P5 BGM");
            }
        }

        private void EndPandoraJunction(JunctionRun run, SimActor knockdownSource)
        {
            foreach (var member in Party)
                member.RemoveStatus(StatusId.击倒, knockdownSource);

            After(run, PandoraEndAfterEngage, () =>
            {
                FinishPandoraPresentation();
                After(run, PandoraBossDespawnAfterEnd, () =>
                {
                    var bosses = _crystal.RetainedActors;
                    EntityManager.Delete(bosses[1]);
                    EntityManager.Delete(bosses[0]);
                }, "回收转场双 Boss");
                After(run, PandoraWyrmReleaseAfterEnd, () => ReleaseTransition(run), "回收圣龙和转场辅助");
            }, "导演结束 P4→P5 演出");
        }

        private void FinishPandoraPresentation()
        {
            if (_pandoraPresentationListener == 0)
                return;

            if (Session.IsCurrentWorld)
            {
                // P5 序曲在正常解锁时已写同一条 Director 日志。
                PacketDispatcher.HandleActorControl(_pandoraPresentationListener, ActorControlCategory.DirectorUpdate,
                    PandoraDirectorId, PandoraDirectorEnd, 1, 0, 0, 0, 0, 0, SimCombatLog.NoTarget, 0);
            }
            _pandoraPresentationListener = 0;
        }
    }
}
