using Simulant.Core.Entity;
using Simulant.Simulation.Mechanics;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    internal sealed partial class AbsoluteZeroLogic
    {
        private readonly Vector2[,] _stormCenters = new Vector2[Storms.Length, CrystalCount];
        private readonly float[] _blizzardHeadings = new float[CrystalCount];
        private readonly int[] _blizzardBaits = new int[CrystalCount];
        private readonly int?[] _rayTargets = new int?[CrystalCount];
        private readonly Vector2?[] _rayCenters = new Vector2?[CrystalCount];
        private readonly List<(EventObject Actor, Vector2 Position, int Target)> _rayPuddles
            = new List<(EventObject, Vector2, int)>();
        private readonly HashSet<int> _puddleHits = new HashSet<int>();
        private double _rayPuddleGraceUntil;

        private PartySnapshot CaptureLivingParty() => new PartySnapshot(PartySnapshot.Capture(Party).Members.Where(member => member.Actor.Entity.HP != 0));

        private void CastDarkCrystals()
        {
            for (var lane = 0; lane < CrystalCount; lane++)
            {
                var crystal = _darkCrystals[lane];
                var spec = DarkCrystals[lane];
                crystal.Cast(ActionId.罪冰封_读条, target: crystal, castTime: CrystalCastTime, omenHeading: spec.Facing,
                    omenPosition: new Vector3(spec.CastPosition, FloorHeight), executeOnFinish: false);
            }
        }

        private void CastBlizzardCones(int round)
        {
            var snapshot = CaptureLivingParty();
            for (var lane = 0; lane < CrystalCount; lane++)
            {
                var crystal = DarkCrystals[lane];
                var bait = snapshot.Nearest(crystal.Position);
                var heading = bait.HasValue ? Heading(bait.Value.Position - crystal.CastPosition) : crystal.Facing;
                _blizzardBaits[lane] = bait?.Slot ?? crystal.Slot;
                _blizzardHeadings[lane] = heading;
                var helper = Helper(lane, crystal.CastPosition, heading);
                helper.Cast(ActionId.罪冰封_连线, target: helper, castTime: CrystalCastTime, omenHeading: heading,
                    omenPosition: new Vector3(crystal.CastPosition, FloorHeight), executeOnFinish: false);
            }

            _blizzardRound = round;
            _blizzardActive = true;
            MoveCrystalBaits();
        }

        private void PlayDarkCrystalEffects()
        {
            foreach (var crystal in _darkCrystals)
                crystal.ExecuteActionEffect(ActionId.罪冰封_读条, crystal, null, new[] { crystal }, 1, CrystalHitLock, damageHits: false);
        }

        private void ResolveBlizzard(int round)
        {
            var mechanics = new List<SimMechanic>(CrystalCount);
            var livingCrystals = _lightCrystals.Where((actor, lane) => _lightAlive[lane])
                .Concat(_darkCrystals).Append(Oracle).ToArray();

            for (var lane = 0; lane < CrystalCount; lane++)
            {
                var origin = DarkCrystals[lane].CastPosition;
                var heading = _blizzardHeadings[lane];
                var helper = Helpers[lane];
                var mechanic = Avoid("罪冰封", ActionId.罪冰封_连线, origin, area: BlizzardArea, heading: heading,
                    severity: MechanicFailureSeverity.Warning);
                mechanic.Visual = result => helper.ExecuteActionEffect(ActionId.罪冰封_连线, helper, heading, result.HitActors, 1, CrystalHitLock);
                mechanics.Add(mechanic);

                var bait = _blizzardBaits[lane];
                if (livingCrystals.Any(actor => actor != _darkCrystals[lane] &&
                    BlizzardArea.IntersectsCircle(actor.Pos, actor.Entity.HitboxRadius, origin, heading)))
                    Report(MechanicError.Rule("罪冰封引导", new[] { bait }, "扇形扫到了其他水晶。").WithAttribution(new[] { bait }));
            }

            Run(mechanics);
            _blizzardActive = false;
            if (round + 1 < Blizzards.Length)
                MoveCrystalBaits(Blizzards[round + 1].Cone);
        }

        private void CastStorms(int round)
        {
            var snapshot = CaptureLivingParty();
            for (var lane = 0; lane < CrystalCount; lane++)
            {
                if (!_lightAlive[lane])
                    continue;

                var crystal = LightCrystals[lane];
                var position = snapshot.Nearest(crystal.Position)?.Position ?? StormBait(lane, round, _firstSide);
                _stormCenters[round, lane] = position;
                var helper = Helper(StormHelper(round, lane), position, (float)-System.Math.PI);
                helper.Cast(ActionId.严冬风暴_读条, castTime: CrystalCastTime, omenHeading: (float)-System.Math.PI,
                    omenPosition: new Vector3(position, FloorHeight), executeOnFinish: false);
            }

            _stormRound = round;
            _stormActive = Storms[round].Effect != 0;
            if (_stormActive)
                MoveCrystalBaits();
        }

        private void ResolveStorms(int round)
        {
            var mechanics = new List<SimMechanic>(CrystalCount);
            for (var lane = 0; lane < CrystalCount; lane++)
            {
                if (!_lightAlive[lane])
                    continue;

                var position = _stormCenters[round, lane];
                var helper = Helpers[StormHelper(round, lane)];
                var mechanic = Avoid("严冬风暴", ActionId.严冬风暴_读条, position, area: StormArea,
                    severity: MechanicFailureSeverity.Warning);
                mechanic.Visual = result => helper.ExecuteActionEffectAt(ActionId.严冬风暴_读条,
                    new Vector3(position, FloorHeight), (float)-System.Math.PI, CrystalHitLock, result.HitActors, 8);
                mechanics.Add(mechanic);
            }
            Run(mechanics);
            _stormActive = false;
        }

        private void PlayLightCrystalEffects()
        {
            for (var lane = 0; lane < CrystalCount; lane++)
                if (_lightAlive[lane])
                {
                    var crystal = _lightCrystals[lane];
                    crystal.ExecuteActionEffect(ActionId.严冬风暴_结算, crystal, null, new[] { crystal }, 1, LightFlashLock, damageHits: false);
                }
        }

        private void StartRays()
        {
            var snapshot = CaptureLivingParty();
            for (var lane = 0; lane < CrystalCount; lane++)
            {
                if (!_lightAlive[lane])
                    continue;

                var target = snapshot.Nearest(LightCrystals[lane].Position);
                if (!target.HasValue)
                    continue;

                _rayTargets[lane] = target.Value.Slot;
                _lightCrystals[lane].CancelTether();
                _lightCrystals[lane].TetherTo(target.Value.Actor, 84);
            }
        }

        private void ResolveRays()
        {
            var snapshot = CaptureLivingParty();
            var mechanics = new List<SimMechanic>(CrystalCount);
            for (var lane = 0; lane < CrystalCount; lane++)
            {
                var picked = _rayTargets[lane];
                if (!_lightAlive[lane] || !picked.HasValue)
                    continue;

                var target = snapshot.Members.FirstOrDefault(member => member.Slot == picked.Value);
                if (target.Actor == null)
                    continue;

                var light = LightCrystals[lane];
                _rayCenters[lane] = target.Position;
                _lightCrystals[lane].CancelTether();
                _lightCrystals[lane].TetherTo(Oracle, 8);
                var helper = Helper(StormHelper(2, lane), light.Position, light.Facing);
                // 点名者必吃射线，只有波及额外队友才会报错。
                var mechanic = HitArea("严冬射线", RayArea, target.Position, 0, result =>
                    helper.ExecuteActionEffect(ActionId.严冬射线, target.Actor, light.Facing, result.HitActors, 1, CrystalHitLock),
                    new[] { picked.Value });
                mechanic.LockedSnapshot = snapshot;
                mechanics.Add(mechanic);
            }
            Run(mechanics);
            _raysResolved = true;
        }

        private void SpawnRayPuddles()
        {
            _rayPuddleGraceUntil = Now + RayExitGrace;
            for (var lane = 0; lane < CrystalCount; lane++)
            {
                if (!_rayCenters[lane].HasValue)
                    continue;

                var targetSlot = _rayTargets[lane].Value;
                var target = Party[targetSlot];
                var position = target.IsActive && target.Entity.HP != 0 ? target.Pos : _rayCenters[lane].Value;
                _rayCenters[lane] = position;
                var puddle = EntityManager.SpawnEObj(new EventObjectSpawnSpec
                {
                    // R2 #82613–82614，残留底模及两种地景动画。槽位避开副本常驻物件。
                    Index = (byte)(24 + lane),
                    BaseId = 2007499,
                    EventId = 0x800375BF,
                    Heading = 0,
                    Pos = new Vector3(position, 0),
                    SharedGroupState = lane == 0 ? 0x510003u : 0x500003u
                });
                _rayPuddles.Add((puddle, position, targetSlot));

                if (RayArea.IntersectsCircle(Oracle.Pos, Oracle.Entity.HitboxRadius, position))
                {
                    var bait = new[] { targetSlot };
                    Report(MechanicError.Rule("严冬射线引导", bait, "残留覆盖永久冰晶。").WithAttribution(bait));
                }
            }

            MoveCrystalBaits();
            if (_rayPuddles.Count > 0)
                Scheduler.ScheduleAfter(0.12, CheckRayPuddles, "检查严冬射线残留");
        }

        private void CheckRayPuddles()
        {
            if (_rayPuddles.Count == 0)
                return;

            var snapshot = CaptureLivingParty();
            var graceRemaining = _rayPuddleGraceUntil - Now;
            var inGrace = graceRemaining > 0;
            var hits = snapshot.Members.Where(member => _rayPuddles.Any(puddle =>
            {
                // 本人的离圈限时从演出生成起算，以实时坐标判断是否已经出去。
                if (member.Slot == puddle.Target)
                    return !inGrace && RayArea.Contains(member.Actor.Pos, puddle.Position, 0);
                return RayArea.Contains(member.Position, puddle.Position, 0);
            }) &&
                _puddleHits.Add(member.Slot)).ToArray();
            if (hits.Length != 0)
            {
                EntityManager.ResolveDamageHits(hits.Select(member => member.Actor));
                var slots = hits.Select(member => member.Slot).ToArray();
                Report(MechanicError.Rule("严冬射线残留", slots, "进入了仍生效的残留。").WithAttribution(slots));
            }
            Scheduler.ScheduleAfter(inGrace ? System.Math.Min(0.12, graceRemaining) : 0.12,
                CheckRayPuddles, "检查严冬射线残留");
        }

        private void RemoveRayPuddles()
        {
            foreach (var puddle in _rayPuddles)
                EntityManager.Delete(puddle.Actor);
            _rayPuddles.Clear();
            System.Array.Clear(_rayCenters, 0, _rayCenters.Length);
            MoveCrystalBaits();
        }
    }
}
