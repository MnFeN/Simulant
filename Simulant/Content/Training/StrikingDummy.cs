using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using static Simulant.Utils.Maths;

namespace Simulant.Content.Training
{
    [SimTerritory(ArenaTerritoryId)]
    internal sealed class StrikingDummy : SimPresetBase<SimScene>
    {
        protected override SimScene CreateScene(SimEntityManager entities) => new SimScene(_host, entities);

        internal const int ArenaTerritoryId = 1083;

        public override int TerritoryId => ArenaTerritoryId;
        public override string Name => "打木桩";
        public override string Author => "Simulant";
        public override DateTime LastUpdated => new DateTime(2026, 12, 4);
        public override PhaseData Phase => PhaseData.TerritoryDefaults;
        public override int Level => 100;
        public override string Description => "用于测试战斗循环";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new CheckBoxOption(nameof(FollowPlayer), "跟随玩家", false),
            Choice(nameof(SheepCount), "羊的数量", 1,
                (1, "1 只"),
                (2, "2 只"),
                (4, "4 只"),
                (9, "9 只"),
                (25, "你不要过来啊"))
        };

        private const uint SheepBaseId = 18344;
        private const uint SheepNameId = 13832;
        private const uint SheepMaxHp = 2_835_798;
        private static readonly ActionDef SheepAutoAttack = new ActionDef(0x9420);
        private const int GridSize = 10;
        private const int HalfGrid = GridSize / 2;
        private const float SheepHitboxRadius = 6;
        private const float AttackReach = 5;
        private const double AttackInterval = 3;
        private const double RangeCheckInterval = 0.1;
        private static readonly Vector2 Center = new Vector2(100, 100);

        public bool FollowPlayer { get; set; }
        public int SheepCount { get; set; }

        protected override void OnStart()
        {
            var player = Scene.PrepareSoloParty(enterCombatOnHostileAction: true);
            var sheep = Scene.EntityManager.PrepareNpcs(SheepSpecs(player.Pos).ToArray());
            var followMode = FollowPlayer ? EnmityFollowMode.MoveAndFace : EnmityFollowMode.FacingOnly;
            foreach (var actor in sheep)
            {
                actor.Entity.HitboxRadius = SheepHitboxRadius;
                actor.SetPartyEnmity(alsoSetCombatTarget: false, 100);
                actor.FollowTopEnmity = followMode;
            }

            var attackTimes = new double?[sheep.Length];
            CheckAttacks();

            void CheckAttacks()
            {
                if (!player.IsActive)
                    return;

                var position = player.Pos;
                var hp = player.Entity.HP;
                var now = Scheduler.ElapsedSeconds;
                var nextCheck = now + RangeCheckInterval;
                for (var index = 0; index < sheep.Length; index++)
                {
                    var actor = sheep[index];
                    // 每只羊在玩家进入自己的攻击范围后起算，出圈后重置。
                    if (hp == 0 || !actor.IsActive || !IsInAttackRange(actor, position))
                    {
                        attackTimes[index] = null;
                        continue;
                    }

                    var due = attackTimes[index] ?? now + AttackInterval;
                    if (now >= due)
                    {
                        Attack(actor, player);
                        hp = player.Entity.HP;
                        due = Scheduler.ElapsedSeconds + AttackInterval;
                    }
                    attackTimes[index] = due;
                    nextCheck = Math.Min(nextCheck, due);
                }
                Scheduler.Schedule(nextCheck, CheckAttacks, "检查羊的普攻");
            }
        }

        /// <summary>羊群按网格布置，初始朝向统一取玩家开场位置。</summary>
        private IEnumerable<NetworkNpcSpawnSpec> SheepSpecs(Vector2 playerPosition)
        {
            foreach (var offset in GetSheepOffsets())
            {
                var position = Center + offset;
                yield return new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = SheepBaseId,
                    BNpcNameId = SheepNameId,
                    Level = 100,
                    Pos = new Vector3(position, 0),
                    Heading = (float)position.HeadingTo(playerPosition),
                    MaxHealthPoints = SheepMaxHp,
                    Targetable = true
                };
            }
        }

        private IEnumerable<Vector2> GetSheepOffsets()
        {
            switch (SheepCount)
            {
                case 2:
                    return new[] { new Vector2(-HalfGrid, 0), new Vector2(HalfGrid, 0) };
                case 4:
                    return new[]
                    {
                        new Vector2(0, -HalfGrid),
                        new Vector2(HalfGrid, 0),
                        new Vector2(0, HalfGrid),
                        new Vector2(-HalfGrid, 0)
                    };
                case 9:
                    return GridOffsets(HalfGrid, HalfGrid);
                case 25:
                    return GridOffsets(GridSize + HalfGrid, GridSize).Concat(GridOffsets(GridSize, GridSize));
                default:
                    return new[] { Vector2.Zero };
            }
        }

        private static IEnumerable<Vector2> GridOffsets(int halfWidth, int spacing)
        {
            for (var x = -halfWidth; x <= halfWidth; x += spacing)
            {
                for (var y = -halfWidth; y <= halfWidth; y += spacing)
                    yield return new Vector2(x, y);
            }
        }

        private static bool IsInAttackRange(SimActor sheep, Vector2 playerPosition)
        {
            var range = sheep.Entity.HitboxRadius + AttackReach;
            return Vector2.DistanceSquared(sheep.Pos, playerPosition) <= range * range;
        }

        private void Attack(SimActor sheep, SimActor player)
        {
            // 当前血量的 2%，舍去不足 1 点的部分。
            var damage = player.Entity.HP / 50;
            var effects = new List<ActionEffect>(1);
            PlayerActionRules.AddDamage(effects, SheepAutoAttack.Id, weaponAttackType: 3, amount: damage);
            Scene.EntityManager.ResolveActionResults(sheep.Entity, null, player.Entity, SheepAutoAttack.Id,
                new[] { (player.Entity, effects) }, animationLockOverride: 0);
            player.TakeDamage(damage);
        }
    }
}
