using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    internal sealed partial class AbsoluteZeroLogic
    {
        private readonly SimActor[] _lightCrystals = new SimActor[CrystalCount];
        private readonly SimActor[] _darkCrystals = new SimActor[CrystalCount];
        private readonly bool[] _lightAlive = new bool[CrystalCount];
        private readonly Vector2?[] _moveTargets = new Vector2?[2 * CrystalCount];
        private SimActor _gaia;
        private int _firstSide;
        private int _stormRound = -1, _blizzardRound = -1;
        private bool _stormActive, _blizzardActive, _raysResolved, _speakerChannelPlayed;

        private static int StormHelper(int round, int lane) => CrystalCount * (1 + round % 2) + lane;

        protected override void PreparePlan()
        {
            _firstSide = Random.Next(2) == 0 ? 1 : -1;
            _stormRound = _blizzardRound = -1;
            _stormActive = _blizzardActive = _raysResolved = _speakerChannelPlayed = false;
            Array.Clear(_moveTargets, 0, _moveTargets.Length);
            Array.Clear(_rayTargets, 0, _rayTargets.Length);
            Array.Clear(_rayCenters, 0, _rayCenters.Length);
            _rayPuddles.Clear();
            _puddleHits.Clear();
            if (!IsStage)
                _gaia = null;
        }

        protected override void PrepareAdditionalActors(Action ready)
        {
            var needsFrozenShiva = IsStage && !PreparedByStage;
            var actorReady = WhenAllActorsReady(2 * CrystalCount + (_gaia == null ? 1 : 0) + (needsFrozenShiva ? 1 : 0), ready);
            for (var i = 0; i < CrystalCount; i++)
            {
                var lane = i;
                var light = LightCrystals[lane];
                var dark = DarkCrystals[lane];
                SpawnSceneNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17827,
                    BNpcNameId = 13555,
                    ModelCharaId = 4353,
                    LayoutId = 10836987,
                    EventId = PreparedByStage ? _host.ZoneService.ContentDirectorId : 0,
                    DisplayFlags = PreparedByStage ? 0x40003u : 0x4000Bu,
                    MaxHealthPoints = PreparedByStage ? 1628795u : 10000u,
                    Pos = new Vector3(light.Position, 0),
                    Heading = light.Facing,
                    Level = 100
                }, actor =>
                {
                    _lightCrystals[lane] = actor;
                    _lightAlive[lane] = true;
                    actorReady();
                });
                SpawnSceneNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17828,
                    BNpcNameId = 13556,
                    ModelCharaId = 4354,
                    LayoutId = 10836988,
                    EventId = PreparedByStage ? _host.ZoneService.ContentDirectorId : 0,
                    DisplayFlags = PreparedByStage ? 0x40003u : 0x4000Bu,
                    MaxHealthPoints = PreparedByStage ? 625156u : 10000u,
                    Pos = new Vector3(dark.Position, 0),
                    Heading = dark.Facing,
                    Level = 100
                }, actor =>
                {
                    _darkCrystals[lane] = actor;
                    actorReady();
                });
            }

            if (_gaia == null)
                SpawnSceneNpc(SpeakerSpec(4), actor =>
                {
                    _gaia = actor;
                    actorReady();
                });
            if (needsFrozenShiva)
            {
                // 直接从 P2.5 起跑时没有 J2 可交接，按冻结后的状态补齐旧希瓦。
                SpawnSceneNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17823,
                    BNpcNameId = 12809,
                    LayoutId = 0xA55BF8,
                    ModelCharaId = U7aP2ExerciseLogic.LightShivaModel,
                    Battalion = 4,
                    ModelAttributeFlags = U7aP2ExerciseLogic.LightShivaModelAttributes,
                    ModelState = 7,
                    EventId = _host.ZoneService.ContentDirectorId,
                    Pos = new Vector3(Center, 0),
                    Level = 100,
                    Targetable = false,
                    EnemyListVisibility = false
                }, actor =>
                {
                    U7aP2ExerciseLogic.SetLightShivaWeaponState(actor);
                    JunctionShiva = actor;
                    actorReady();
                });
            }
        }

        /// <summary>创建 J2 导演及 P2.5 共用的台词演员。</summary>
        internal static NetworkNpcSpawnSpec SpeakerSpec(byte modelState) => new NetworkNpcSpawnSpec
        {
            BNpcBaseId = 17830,
            BNpcNameId = GaiaName,
            // R2 #78742：人形 4436 必须和生成包的身体装备、外观一起传。
            ModelCharaId = 4436,
            LayoutId = 0xA55BFE,
            Battalion = 0,
            CharacterDataFlags = 1,
            MaxHealthPoints = 188300,
            MainhandWeaponModel = 0x100041F53,
            Equipment = new uint[] { 0x10001, 0x10001, 0x10001, 0x10001, 0x10001, 0, 0, 0, 0, 0 },
            Customize = new byte[]
            {
                0x01, 0x01, 0x01, 0xFF, 0x01, 0xD5, 0x98, 0x01, 0x98, 0x15, 0x06, 0, 0,
                0, 0x03, 0x15, 0x04, 0, 0, 0, 0, 0, 0, 0, 0, 0
            },
            Pos = new Vector3(100, 110, 0),
            Heading = (float)Math.PI,
            Level = 100,
            ModelState = modelState,
            Targetable = false,
            EnemyListVisibility = false
        };

        protected override SimTimeline BuildExercise()
        {
            if (IsStage)
                PrewarmNextStage(_defeatAt - Origin);

            var timeline = new SimTimeline();
            timeline.At(0, BeginCrystals, "打开水晶战与盖娅演出");
            timeline.At(ReplayAt(FloodCast), () =>
                Oracle.Cast(ActionId.光之泛滥, target: Oracle, castTime: FloodCastTime, executeOnFinish: false), "永久冰晶光之泛滥读条");
            timeline.At(ReplayAt(FloodCancel), Oracle.StopCasting, "永久冰晶取消光之泛滥");
            timeline.At(ReplayAt(RayTetherAt), StartRays, "四颗光水晶转移连线");
            timeline.At(ReplayAt(RayHitAt), ResolveRays, "严冬射线结算");
            timeline.At(ReplayAt(RayPuddleAt), SpawnRayPuddles, "严冬射线残留生成");
            timeline.At(ReplayAt(RayPuddleEnd), RemoveRayPuddles, "严冬射线残留消失");
            timeline.At(ReplayAt(GaiaYellAt), PowerUpGaia, "盖娅喊话与暗晶转接");
            timeline.At(ReplayAt(DarkUntargetableAt), DisableDarks, "四颗暗水晶禁选");
            timeline.At(ReplayAt(GaiaStrikeAt), GaiaStrike, "盖娅击打永久冰晶");

            for (var i = 0; i < CrystalCount; i++)
            {
                var lane = i;
                timeline.At(ReplayAt(LightCrystals[lane].Death), () => DefeatLight(lane), "光水晶倒下");
                if (IsStage)
                    timeline.At(ReplayAt(LightCrystals[lane].Fade),
                        () => _lightCrystals[lane].ActorControl(ActorControlCategory.DeadFadeOut), "光水晶死亡淡出");
                timeline.At(ReplayAt(LightCrystals[lane].Despawn), () => EntityManager.Delete(_lightCrystals[lane]), "光水晶移除");
            }

            for (var i = 0; i < Blizzards.Length; i++)
            {
                var round = i;
                var wave = Blizzards[round];
                timeline.At(ReplayAt(wave.Cast), CastDarkCrystals, "暗水晶罪冰封读条");
                timeline.At(ReplayAt(wave.Cone), () => CastBlizzardCones(round), "锁定罪冰封扇形预兆");
                timeline.At(ReplayAt(wave.Effect), PlayDarkCrystalEffects, "暗水晶罪冰封动作");
                timeline.At(ReplayAt(wave.ConeEffect), () => ResolveBlizzard(round), "结算罪冰封扇形");
            }

            for (var i = 0; i < Storms.Length; i++)
            {
                var round = i;
                var wave = Storms[round];
                timeline.At(ReplayAt(wave.Cast), () => CastStorms(round), "严冬风暴地面预兆");
                if (wave.Effect == 0)
                    continue;
                timeline.At(ReplayAt(wave.Effect), () => ResolveStorms(round), "结算严冬风暴");
                timeline.At(ReplayAt(wave.Flash), PlayLightCrystalEffects, "光水晶严冬风暴动作");
            }
            return timeline;
        }

        private void BeginCrystals()
        {
            if (!PreparedByStage)
            {
                OpenCrystalLinks();
                ShowDialogue(GaiaOpeningTalk, GaiaName, _gaia);
            }

            PlaySpeakerChannel();
            if (!PreparedByStage)
                _gaia.ActorControl(ActorControlCategory.SetModelState, 5);

            MoveCrystalBaits(FirstBlizzard);
        }

        internal void PlaySpeakerChannel()
        {
            if (_speakerChannelPlayed || _gaia == null || Oracle == null)
                return;
            _speakerChannelPlayed = true;
            _gaia.TetherTo(Oracle, 112);
            Play(_gaia, GaiaChannelTimeline);
        }

        private void MoveCrystalBaits(int arriveBefore = DarkUntargetableAt)
        {
            if (_stormActive)
                arriveBefore = Math.Min(arriveBefore, Storms[_stormRound].Effect);
            if (_blizzardActive)
                arriveBefore = Math.Min(arriveBefore, Blizzards[_blizzardRound].ConeEffect);

            var arrive = ReplayAt(arriveBefore) - 0.25;
            var lightSide = Math.Min(_stormRound + 1, Storms.Length - 1);
            for (var lane = 0; lane < CrystalCount; lane++)
            {
                var light = _lightAlive[lane] && !_raysResolved
                    ? StormBait(lane, lightSide, _firstSide) : LightReturn(lane);
                MoveCrystalBait(LightCrystals[lane].Slot, light, arrive);
                MoveCrystalBait(DarkCrystals[lane].Slot, BlizzardBait(lane, _blizzardRound + 1, _firstSide), arrive);
            }
        }

        private void MoveCrystalBait(int slot, Vector2 preferred, double arrive)
        {
            if (slot == Self)
                return;

            var planned = _moveTargets[slot];
            var safe = FindSafePosition(preferred, planned, Party[slot].Pos);
            if (planned == safe)
                return;

            _moveTargets[slot] = safe;
            Move(slot, Spot(safe, 0.05f), arrive, ReplayAt(FloodCancel), urgent: true);
        }

        private void OpenCrystalLinks()
        {
            Oracle.SetStatus(IceVeilInvulnerability, 0);
            foreach (var crystal in _lightCrystals)
                crystal.TetherTo(Oracle, 8);
            foreach (var crystal in _darkCrystals)
                crystal.TetherTo(Oracle, 8);
        }

        private void DefeatLight(int lane)
        {
            var crystal = _lightCrystals[lane];
            _lightAlive[lane] = false;
            crystal.CancelTether();
            if (IsStage)
            {
                crystal.ActorControl(ActorControlCategory.DeathAnimation);
                crystal.ActorControl(ActorControlCategory.SetStatus, 2);
                crystal.SetScriptedDefeat();
                EntityManager.SetEnemyListVisibility(crystal, false);
            }
            else
                MarkCrystalDefeated(crystal);
            for (var round = 2; round < Storms.Length; round++)
                if (Now >= ReplayAt(Storms[round].Cast) &&
                    (Storms[round].Effect == 0 || Now < ReplayAt(Storms[round].Effect)))
                    Helpers[StormHelper(round, lane)].StopCasting();

            MoveCrystalBaits();
        }

        private void PowerUpGaia()
        {
            Yell(_gaia, GaiaYellVoice, GaiaName, GaiaYell);
            Oracle.RemoveStatus(IceVeilInvulnerability);
            Oracle.SetStatus(IceVeilResistance, 0);
            _darkCrystals[0].TetherTo(_darkCrystals[1], 37);
            _darkCrystals[1].TetherTo(_gaia, 37);
            _darkCrystals[2].TetherTo(_gaia, 37);
            _darkCrystals[3].TetherTo(_darkCrystals[2], 37);
        }

        private void DisableDarks()
        {
            foreach (var crystal in _darkCrystals)
            {
                crystal.CancelTether();
                crystal.SetTargetable(false);
                EntityManager.SetEnemyListVisibility(crystal, false);
            }
            _gaia.CancelTether();
            _gaia.ActorControl(ActorControlCategory.SetModelState, 0);
        }

        private void GaiaStrike()
        {
            _gaia.ExecuteActionEffect(Icecrusher, Oracle, (float)Math.PI, new[] { Oracle }, 1, IcecrusherLock);
            Voice(_gaia, GaiaStrikeVoice);
        }
    }
}
