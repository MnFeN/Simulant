using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;

namespace Simulant.Content.Training
{
    [SimTerritory(StrikingDummy.ArenaTerritoryId)]
    internal sealed class StrikingDummy : SimPresetBase
    {
        internal const int ArenaTerritoryId = 1083;

        public override int TerritoryId => ArenaTerritoryId;
        public override string Name => "打木桩";
        public override string Author => "Simulant";
        public override DateTime LastUpdated => new DateTime(2026, 12, 4);
        public override PhaseData Phase => PhaseData.TerritoryDefaults;
        public override int Level => 100;
        public override Type SimLogicType => typeof(StrikingDummyLogic);
        public override string Description => "用于测试战斗循环";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new CheckBoxOption(nameof(StrikingDummyLogic.FollowPlayer), "跟随玩家", false),
            new ComboBoxOption<int>(nameof(StrikingDummyLogic.SheepCount), "羊的数量", 1, new Map<int>
            {
                [1] = "1 只",
                [2] = "2 只",
                [4] = "4 只",
                [9] = "9 只",
                [25] = "你不要过来啊"
            })
        };
    }

    internal sealed class StrikingDummyLogic : SimLogicBase
    {
        private const uint SheepBaseId = 18344;
        private const uint SheepNameId = 13832;
        private const uint SheepMaxHp = 2_835_798;
        private const uint SheepAutoAttack = 0x9420;
        private const int GridSize = 10;
        private const int HalfGrid = GridSize / 2;
        private const float SheepHitboxRadius = 6;
        private const float AttackReach = 5;
        private const double AttackInterval = 3;
        private const double RangeCheckInterval = 0.1;
        private static readonly Vector2 Center = new Vector2(100, 100);

        [SimOption] public bool FollowPlayer { get; set; }
        [SimOption] public int SheepCount { get; set; }

        public StrikingDummyLogic(PluginHost host, SimPresetBase preset) : base(host, preset)
        {
        }

        protected override void BuildTimeline(SimTimeline timeline)
            => timeline.At(0, SpawnSheep, "生成羊");

        private void SpawnSheep()
        {
            var player = EntityManager.Attach(_host.EntityProvider.GetMyself());
            Party.Add(player);
            EntityManager.EnterCombatOnHostileAction = true;
            var playerPosition = player.Pos;
            var offsets = GetSheepOffsets().ToArray();
            var sheep = new List<(SimActor Actor, double? AttackAt)>(offsets.Length);
            var allReady = WhenAllActorsReady(offsets.Length, () => CheckAttacks(player, sheep));
            var followMode = FollowPlayer ? EnmityFollowMode.MoveAndFace : EnmityFollowMode.FacingOnly;

            foreach (var offset in offsets)
            {
                var position = Center + offset;
                var direction = playerPosition - position;
                EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = SheepBaseId,
                    BNpcNameId = SheepNameId,
                    MaxHealthPoints = SheepMaxHp,
                    Level = 100,
                    Pos = new Vector3(position, 0),
                    Heading = (float)Math.Atan2(direction.X, direction.Y)
                }, actor =>
                {
                    actor.Entity.HitboxRadius = SheepHitboxRadius;
                    EntityManager.SetPartyEnmity(actor, alsoSetCombatTarget: false, 100);
                    actor.FollowTopEnmity = followMode;
                    sheep.Add((actor, null));
                    allReady();
                });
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

        private void CheckAttacks(SimActor player, List<(SimActor Actor, double? AttackAt)> sheep)
        {
            if (!player.IsActive)
                return;

            var position = player.Pos;
            var hp = player.Entity.HP;
            var now = Scheduler.ElapsedSeconds;
            var nextCheck = now + RangeCheckInterval;
            for (var index = 0; index < sheep.Count; index++)
            {
                var (actor, attackAt) = sheep[index];
                // 每只羊在玩家进入自己的攻击范围后起算，出圈后重置。
                if (hp == 0 || !actor.IsActive || !IsInAttackRange(actor, position))
                {
                    sheep[index] = (actor, null);
                    continue;
                }

                var due = attackAt ?? now + AttackInterval;
                if (now >= due)
                {
                    Attack(actor, player);
                    hp = player.Entity.HP;
                    due = Scheduler.ElapsedSeconds + AttackInterval;
                }
                sheep[index] = (actor, due);
                nextCheck = Math.Min(nextCheck, due);
            }
            Scheduler.Schedule(nextCheck, () => CheckAttacks(player, sheep), "检查羊的普攻");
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
            PlayerActionRules.AddDamage(effects, SheepAutoAttack, weaponAttackType: 3, amount: damage);
            EntityManager.ResolveActionResults(sheep.Entity, null, player.Entity, SheepAutoAttack,
                new[] { (player.Entity, effects) }, animationLockOverride: 0.1f);
            player.TakeDamage(damage);
        }
    }
}
