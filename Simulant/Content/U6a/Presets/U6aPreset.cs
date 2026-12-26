using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Mechanics;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Presets
{
    /// <summary>为龙威骑神练习准备小队和首领，开战后启动本段时间轴并处理结算反馈。</summary>
    internal abstract class U6aPreset : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 968;
        public override PhaseData Phase => Scene.P7;
        public override int Level => 90;

        protected static ComboBoxOption<Role8> BaitPairOption(Role8 first)
            => Choice(nameof(FirstBait), "本轮接刀", first,
                (Role8.H1, "H1-H2"),
                (Role8.D1, "D1-D2"),
                (Role8.D3, "D3-D4"));

        internal static readonly Vector2 Center = new Vector2(100, 100);
        private static readonly Vector2 North = new Vector2(0, -1);

        // 按本轮左前、右前、后方三剑的顺序记录演出起点和朝向。
        internal (Vector2 Point, float Heading)[] SwordOrigins { get; set; }

        public Role8 FirstBait { get; set; }
        protected int FirstBaitSlot => (int)FirstBait - 1;

        protected virtual (int MT, int ST) InitialTankEnmity => (100, 92);

        protected override void OnStart()
        {
            PrepareParty();
            var front = Random.Next(4).Dir4ToRad();
            Scene.PrepareThordan(Center, (float)front);
            PreparePhase(front);
        }

        protected void PreparePhase(double front, Action transition = null)
        {
            Scene.ThordanP7.FollowTopEnmity = EnmityFollowMode.FacingOnly;
            var radius = Scene.ThordanP7.Entity.HitboxRadius;
            PositionParty(slot => InitialPosition(slot, front, radius), Center);
            StartCombat(Begin);

            void Begin()
            {
                Scene.StartThordanCombat(InitialTankEnmity);
                BeginTimeline(StartDelay);
                transition?.Invoke();
                PlayFromOrigin(BuildExercise());
            }
        }

        /// <summary>在目标圈外 0 至 3 米的扇环内站位。</summary>
        internal static SimPosition OutsideHitbox(float radius, double heading, double halfAngle = 0)
            => SimPosition.AnnularSector(Center, radius + 1.5f, heading, 1.5f, halfAngle);

        /// <summary>在目标圈内侧或外侧 0.1 至 1 米的扇环内站位。</summary>
        internal SimPosition SwordSector(Vector2 direction, bool inside, double halfAngle)
        {
            var radius = Scene.ThordanP7.Entity.HitboxRadius + (inside ? -0.55f : 0.55f);
            return SimPosition.AnnularSector(Center, radius, direction.Heading(), 0.45f, halfAngle);
        }

        internal SimPosition TowerPosition(Vector2 direction, bool inside)
            => SwordSector(direction, inside, 18.Deg());

        internal static SimPosition InitialPosition(int slot, double front, float radius)
        {
            if (slot < 2)
                return OutsideHitbox(radius, front);
            var angle = slot == 4 ? π / 2 : slot == 5 ? -π / 2 : π;
            return OutsideHitbox(radius, front + angle, 15.Deg());
        }

        protected abstract SimTimeline BuildExercise();

        protected static double OffTankHeading(Vector2 front, Vector2 current)
        {
            var side = front.RelAngleTo(current - Center) < 0 ? -1 : 1;
            return front.Heading() + side * 45.Deg();
        }

        internal static Vector2 OffTankPosition(Vector2 front, Vector2 current, float radius, Random random)
        {
            var area = OutsideHitbox(radius, OffTankHeading(front, current), 30.Deg());
            var point = area.Sample(random);
            // 一仇可在正面整段径向范围内站位，二仇要避开距自己最近的一仇落点。
            var nearest = Center + front * Math.Max(radius, Vector2.Dot(point - Center, front));
            return Actions.三剑一体_一仇暗刀.Area.Contains(point, nearest, 0) ? area.Midpoint() : point;
        }

        internal static double PartyHeading(Vector2 front, Vector2 current, bool melee)
        {
            var angle = front.RelAngleTo(current - Center);
            // 近战就近站在背后 120° 内。其他人距二仇最靠侧面的 75° 至少留出 22°，避开三米光刀。
            var offset = (angle < 0 ? -1 : 1) * Math.Max(Math.Abs(angle), melee ? 120.Deg() : 97.Deg());
            return front.Heading() + offset;
        }

        protected static bool IsMelee(int slot) => slot == 4 || slot == 5;

        protected const double TrinityLead = 3.8;
        protected const double TrinityInterval = 4.05;

        /// <summary>按本轮接刀顺序安排站位和交换引导，双坦在每次就位时读取当前仇恨。</summary>
        protected SimTimeline BuildTrinity(int group, double firstHit = TrinityLead,
            (Vector2 Point, float Heading)? firstBaitOrigin = null, Func<int, bool> moveOutside = null)
        {
            var timeline = new SimTimeline();
            var firstBait = FirstBaitSlot;
            var secondBait = firstBait + 1;
            (int First, int Second) tanks = default;
            var name = $"第 {group + 1} 组三剑一体";
            Vector2 front = default;
            timeline.At(0, PositionBaits, name + "准备首刀引导");
            timeline.At(firstHit + 0.12, ExchangeBaits, name + "交换第二刀引导");
            timeline.At(0, 三剑一体.Build(this, name, firstHit, 1, firstBait, firstBaitOrigin));
            timeline.At(0, 三剑一体.Build(this, name, firstHit + TrinityInterval, 2, secondBait));
            return timeline;

            SimPosition Bait() => SimPosition.Ellipse(Center - 2 * front, 2);

            SimPosition Outside(int slot) => OutsideHitbox(Scene.ThordanP7.Entity.HitboxRadius,
                PartyHeading(front, Scene.Party[slot].Pos, IsMelee(slot)));

            void PositionBaits()
            {
                front = UnitVector(firstBaitOrigin?.Heading ?? Scene.ThordanP7.Heading);
                tanks = Scene.EnmitySlots();
                PositionTanks(firstHit - 0.12);
                // 地火第四拍后距首刀只剩约 2.6 秒，接刀者和近战立即转移。
                var urgent = firstHit < TrinityLead;
                var arrival = (firstHit - 2.4, firstHit - (urgent ? 0.12 : 0.55));
                foreach (var slot in AllSlots)
                {
                    if (slot == tanks.First || slot == tanks.Second)
                        continue;
                    if (slot != firstBait && moveOutside?.Invoke(slot) == false)
                        continue;
                    var hold = slot == firstBait || slot == secondBait ? firstHit + 0.12 : firstHit + 4.18;
                    Move(slot, slot == firstBait ? Bait() : Outside(slot), arrival, hold, urgent);
                }
            }

            void ExchangeBaits()
            {
                var order = Scene.EnmitySlots();
                if (order != tanks)
                {
                    tanks = order;
                    PositionTanks(firstHit + 3.9);
                }
                var arrival = (firstHit + 1.9, firstHit + 3.6);
                Move(firstBait, Outside(firstBait), arrival, firstHit + 4.22);
                Move(secondBait, Bait(), arrival, firstHit + 4.22);
            }

            void PositionTanks(double arrive)
            {
                var radius = Scene.ThordanP7.Entity.HitboxRadius;
                var second = OffTankPosition(front, Scene.Party[tanks.Second].Pos, radius, MovementRandom);
                Move(tanks.First, OutsideHitbox(radius, front.Heading()), arrive, firstHit + 4.18, urgent: true);
                Move(tanks.Second, second, arrive, firstHit + 4.18, urgent: true);
            }
        }

        internal void ReportFlareDamage(string name, int damage, int maxHp)
        {
            var message = $"{name}：自身承伤 {damage}（{100.0 * damage / maxHp:0.###}%）";
            var limit = Self < 2 ? 100 : 120;
            if (damage > maxHp * limit / 100)
            {
                RecordMistake(MechanicError.Rule(name, new[] { Self }, $"自身承伤超过最大血量的 {limit}%。"));
                message += " 伤害过高<se.11>";
            }
            GameChat.SendEcho(message);
        }

        /// <summary>以首领正面为相对北，依次取左前、右前、后方三剑的单位方向。</summary>
        protected static Vector2[] P7SwordDirections(Vector2 front)
        {
            var rotation = North.RelAngleTo(front);
            Vector2 Direction(int dirN3) => PolarDirN3(1, dirN3).Rotate(rotation);
            return new[] { Direction(0), Direction(2), Direction(1) };
        }

        /// <summary>取得地火和塔共用的八米落点。</summary>
        protected static Vector2 SwordCenter(Vector2 direction) => Center + 8 * direction;
    }
}
