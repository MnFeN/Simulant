using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>三次运动会都从代码：＊能＊起读开始。单练补齐前序层数，连续练习沿用现场状态。</summary>
    internal abstract class P5DynamisPresetBase : U6bPreset
    {
        public override PhaseData Phase => Scene.P5;

        // 单练始终自行标记。完整阶段关闭标记后，只在各轮决定走位时读取外部头标。
        internal bool AutoMark { get; set; } = true;

        /// <summary>运动会序号从 1 开始，用于选择开场形态、读条和对白。</summary>
        protected abstract int Operation { get; }
        protected abstract double EndAt { get; }
        protected override double StartDelay => 3;

        // 一运跳过了用于初始化的 7B86。二运仅六人有潜能量，补层前先清空触发器的旧层数表。
        protected override string TriggernometryInitLog => Operation == 3 ? null : $"U6b:P5{Operation}";

        protected override void PrepareBosses()
        {
            Scene.PrepareP5Omega(Operation);
            if (Operation == 3)
                OmegaMF.ApplyP5FemaleForm(Scene.OmegaM);
            else
                Scene.OmegaM.SetStatus(Statuses.欧米茄M);
        }

        internal override SimPosition InitialPartyPosition(int slot) => SimPosition.Ellipse(Center, 8);

        /// <summary>两端都可能贴场边时，途经两点中点向场中收 10% 的位置，避免随机绕路走进电网。</summary>
        protected void MoveViaInside(int slot, SimPosition destination, ArrivalWindow arrive, double hold)
        {
            if (slot == Self)
                return;

            var actor = Scene.Party[slot];
            var turn = Vector2.Lerp((actor.Pos + destination.Midpoint()) * 0.5f, Center, 0.1f);
            actor.MoveForMechanic(destination, new[] { turn }, arrive.FromOrigin(TimelineOrigin), TimelineOrigin + hold,
                urgent: false);
        }

        protected override void SetOpeningEnmity()
        {
            Scene.OmegaM.SetPartyEnmity(100, 90, 30, 30, 50, 50, 50, 50);
            MoveAll(slot => Scene.Party[slot].Pos, Now, Now + StartDelay);
        }

        /// <summary>单练在初始化日志之后、起读之前还原已有潜能量。子预设保留前一轮的实有层数。</summary>
        protected virtual void SeedEnergy()
        {
        }

        protected int Energy(int slot) => Scene.Party[slot].StatusStacks(Statuses.潜能量高涨);

        protected void SetEnergy(int slot, int stacks)
            => Scene.Party[slot].SetStatus(Statuses.潜能量高涨, (ushort)stacks, Scene.OmegaM);

        /// <summary>二至四传的近世界均由锁链 2 传给攻击 3、4，三人依照各轮的相对北站位。</summary>
        protected static SimPosition NearWorldSpot(int index, double north)
        {
            // 攻击 3 必须在锁链 2 的 8 米首发外，又要比攻击 4 更靠近锁链 2。
            // 第二跳仍可传回锁链 2，因此攻击 3 到攻击 4 要比到锁链 2 更近，且相距超过 4 米。
            if (index == 6)
                return SimPosition.AnnularSector(Center, 12.9f, 8.5.Deg().ToWorldHeading(north), 0.75f, 2.25.Deg());

            // 两个贴边点沿用宝宝椅给出的方向。沿切向散开，径向限制在 17.75～19.95 米。
            var offset = index == 1 ? new Vector2(-7.13f, 17.61f) : new Vector2(6, 18);
            var heading = offset.Heading().ToWorldHeading(north);
            return SimPosition.Ellipse(Center + Polar(18.85, heading), 1.3f, 1.1f, heading + π / 2);
        }

        internal sealed override SimTimeline BuildExercise()
        {
            SeedEnergy();
            var timeline = BuildMechanic();
            timeline.At(EndAt, Complete, Name + "结束");
            return timeline;
        }

        /// <summary>起读时本体位于场中面北。三次运动会各自接续本轮演出和判定。</summary>
        internal virtual SimTimeline BuildMechanic()
        {
            var timeline = new SimTimeline();
            timeline.At(0, StartOperation, Name + "潜能量读条");
            return timeline;
        }

        private void StartOperation()
        {
            var boss = Scene.OmegaM;
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            boss.ActorMove(boss.Pos3D, πf, 0);
            boss.BattleTalk((ushort)(35816 + Operation), 6000);
            boss.Cast(Actions.潜能量[Operation - 1], heading: πf);
        }

        // 按远世界、近世界、两名引导者、四名接世界者排列（宝宝椅）。
        private static readonly MarkerType[] EnergyMarkers =
        {
            MarkerType.Bind1, MarkerType.Bind2, MarkerType.Stop1, MarkerType.Stop2,
            MarkerType.Attack1, MarkerType.Attack2, MarkerType.Attack3, MarkerType.Attack4
        };

        protected void MarkEnergyGroup(int[] slots) => MarkGroup(EnergyMarkers, slots);

        protected void ClearEnergyGroup() => ClearGroup(EnergyMarkers);

        protected void MarkGroup(MarkerType[] markers, int[] slots)
        {
            if (AutoMark)
                Scene.MarkParty(slots.Select((slot, i) => (Scene.Party[slot], markers[i])).ToArray());
        }

        protected void ClearGroup(MarkerType[] markers)
        {
            if (!AutoMark)
                return;
            foreach (var marker in markers)
                Scene.ClearMark(marker);
        }

        /// <summary>外部八个头标齐全时按标指派走位，缺标时沿用已有分工。</summary>
        protected int[] ReadEnergyGroup() => AutoMark ? null : Scene.ReadPartyMarkers(EnergyMarkers);
    }
}
