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
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 27);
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
        internal virtual int BaitSlot(int group) => (int)FirstBait - 1;

        protected virtual (int MT, int ST) InitialTankEnmity => (100, 92);

        protected override void OnStart()
        {
            PrepareParty();
            var front = Random.Next(4).Dir4ToRad();
            Scene.PrepareThordan(Center, (float)front);
            PreparePhase(front);
        }

        protected void PreparePhase(double front, double leadIn = 2, Action transition = null)
        {
            Scene.ThordanP7.FollowTopEnmity = EnmityFollowMode.FacingOnly;
            var radius = Scene.ThordanP7.Entity.HitboxRadius;
            PositionParty(slot => InitialPosition(slot, front, radius), Center);
            StartCombat(Begin);

            void Begin()
            {
                Scene.StartThordanCombat(InitialTankEnmity);
                BeginTimeline(leadIn);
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

        // 死亡轮回剑和无尽顿悟剑均为右塔先亮、左塔次之、后塔最后，单位为秒。
        protected static readonly float[] TowerOmenDelays = { 2, 1, 3 };
    }
}
