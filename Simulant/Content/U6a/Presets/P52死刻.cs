using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.EntityDefs;
using Simulant.Content.U6a.Mechanics;
using Simulant.Content.U6a.StatusDefs;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Presets
{
    [PhaseSelectionOrder(5.2)]
    internal sealed partial class P52死刻 : U6aPreset
    {
        internal enum DoomSlot
        {
            Random,
            Marked1, Marked2, Marked3, Marked4,
            Clear1, Clear2, Clear3, Clear4
        }

        internal enum ChainIcon
        {
            Random,
            Circle = 281, Triangle, Square, Cross
        }

        private enum Flank
        {
            [RandomEnum(Left, Right)]
            Random,
            Left, Right
        }

        private enum EyeSlot
        {
            [RandomEnum(North, Northeast, East, Southeast, South, Southwest, West, Northwest)]
            Random = -1,
            North, Northeast, East, Southeast, South, Southwest, West, Northwest
        }

        private enum KingAngle
        {
            [RandomEnum(Left, Opposite, Right)]
            Random,
            Left, Opposite, Right
        }

        public override PhaseData Phase => Scene.P5;
        public override string Name => "P5-2 至天之阵：死刻";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2027, 1, 2);
        public override string Description => "死宣按全队 THD 优先级。"; // todo: 旋风判定位置和伤害的时间点可能与实战有一定出入
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Doom), "自身点名", DoomSlot.Random,
                (DoomSlot.Random, "随机"),
                (DoomSlot.Marked1, "死宣 1"),
                (DoomSlot.Marked2, "死宣 2"),
                (DoomSlot.Marked3, "死宣 3"),
                (DoomSlot.Marked4, "死宣 4"),
                (DoomSlot.Clear1, "无死宣 1"),
                (DoomSlot.Clear2, "无死宣 2"),
                (DoomSlot.Clear3, "无死宣 3"),
                (DoomSlot.Clear4, "无死宣 4")),
            Choice(nameof(Sony), "索尼点名", ChainIcon.Random,
                (ChainIcon.Random, "随机"),
                (ChainIcon.Circle, "○"),
                (ChainIcon.Triangle, "△"),
                (ChainIcon.Square, "□"),
                (ChainIcon.Cross, "×"))
        };

        public DoomSlot Doom { get; set; }
        public ChainIcon Sony { get; set; }

        private static readonly (uint Start, uint Departure) FormationHp = (1343819, 1128627);
        // 四处白圈读条期间还会轮到八次百雷、三环沉重冲击。
        protected override int HelperCount => 16;

        private double WhiteAngle { get; set; }
        private double North { get; set; }
        private EyeSlot Eye { get; set; }
        private double EyeAngle => π - (int)Eye * π / 4;
        private double KingOffset { get; set; }
        private Vector2 At(double forward, double right) => Center + Polar(forward, North) + Polar(right, North - π / 2);

        protected override string FormatFailure(MechanicError error) => TimedFailure(_preset.Name, error);

        protected override void OnStart()
        {
            (_marked, _clear) = DrawDoom();
            Scene.PrepareThordanP5(FormationHp.Start, windSpear: false);
            StartP5();
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            Scene.EntityManager.ShowLimitBreakGauge(Scene.Party[Self], 3, 20000);
            var landing = BuildMechanic(timeline);
            landing.After(0.05, Complete, "死刻结束");
            return timeline;
        }

        /// <summary>返回最后一颗流星圣纹击破后才启动的落地时间轴。</summary>
        internal SimTimeline BuildMechanic(SimTimeline timeline)
        {
            WhiteAngle = ((int)Dir4.Random.ResolveRandom(Random)).Dir4ToRad();
            North = WhiteAngle + (Flank.Random.ResolveRandom(Random) == Flank.Left ? π / 2 : -π / 2);
            Eye = EyeSlot.Random.ResolveRandom(Random);
            KingOffset = π + ((int)KingAngle.Random.ResolveRandom(Random) - (int)KingAngle.Opposite) * π / 4;

            timeline.At(0, 至天之阵.Build(this, Actions.至天之阵死刻, FormationHp));
            timeline.At(4.55, PositionFormation, "死刻阵型定位");
            timeline.At(4.64, DeployFormation, "骑神、三龙和两名骑士出现");
            timeline.At(6.86, () => Scene.PlayMapEffect((uint)Eye, 2, 1), "场外龙眼出现");
            timeline.At(6.96, DeathStorm, "死亡风暴");
            timeline.At(8.16, SpreadAfterDoom, "死宣点齐后分散");
            timeline.At(9.19, StartQuake, "沉重冲击读条");
            timeline.At(11.06, StartDives, "战女神之枪、旋风冲、漆黑俯冲、救世之翼、百雷读条");
            timeline.At(15.15, () => QuakeHit("中心", Actions.沉重冲击_中心), "沉重冲击中心");
            timeline.At(16.10, DeployKnights, "格里诺、沙里贝尔、努德内出现");
            timeline.At(16.59, () => Scene.圣骑士盖里克.PlayTimeline(4573), "盖里克退场");
            timeline.At(17.03, () => ReportHits("战女神之枪", Scene.圣骑士泽菲兰.Execute(Actions.战女神之枪_死刻, snapshot: Scene.Snapshot().Alive())), "战女神之枪");
            timeline.At(17.03, () => ReportHits("漆黑俯冲", Scene.暗鳞黑龙.Execute(Actions.漆黑俯冲, snapshot: Scene.Snapshot().Alive())), "漆黑俯冲");
            timeline.At(17.08, () => QuakeHit("第一环", Actions.沉重冲击_第一环), "沉重冲击第一环");
            timeline.At(17.15, LockWings, "救世之翼锁定白圈");
            timeline.At(17.25, () => Spread("百雷", Actions.百雷_分散), "百雷分散");
            timeline.At(17.32, EvadeTwisters, "百雷后躲旋风和第二环");
            timeline.At(18.96, () => QuakeHit("第二环", Actions.沉重冲击_第二环), "沉重冲击第二环");
            timeline.At(18.96, BaitCircles, "死宣穿过第二环后排队引圆");
            timeline.At(19.12, MoveClearInside, "无宣穿过第三环");
            timeline.At(20.84, () => QuakeHit("第三环", Actions.沉重冲击_第三环), "沉重冲击第三环");
            timeline.At(20.84, QueueClear, "无宣穿过第三环后排上排");
            timeline.At(21.13, () => Scene.圣骑士泽菲兰.PlayTimeline(4573), "泽菲兰退场");
            timeline.At(22.70, () => QuakeHit("第四环", Actions.沉重冲击_第四环), "沉重冲击第四环");
            timeline.At(25.12, MarkChains, "圣锁头标");
            timeline.At(25.20, () => Scene.圣骑士沙里贝尔.Cast(Actions.天火_起读), "天火读条");
            timeline.At(25.20, () => Scene.骑神托尔丹.Cast(Actions.龙眼之邪_读条), "龙眼之邪读条");
            timeline.At(26.3, () => Scene.圣骑士格里诺.BeginCast(Actions.坚定信仰), "坚定信仰读条");
            timeline.At(27.13, ResolveWings, "救世之翼结算");
            timeline.At(27.76, SpawnWings, "救世之翼白圈出现");
            timeline.At(29.16, LinkChains, "圣锁连线");
            timeline.At(29.40, () => Scene.维德弗尼尔.PlayTimeline(7738), "白龙退场");
            timeline.At(29.80, LookAway, "避开双凝视");
            timeline.At(30.29, Knockback, "坚定信仰击退");
            timeline.At(30.33, () => Gaze("龙眼之邪", Scene.骑神托尔丹.Pos, Actions.龙眼之邪_凝视), "龙眼之邪");
            timeline.At(30.33, () => Gaze("邪龙目光", Center + Polar(40, EyeAngle), Actions.邪龙目光), "邪龙目光");
            timeline.At(31.21, () => Scene.PlayMapEffect((uint)Eye, 0x40, 0x20), "龙眼消失");
            timeline.Repeat(32.28, 0, 4, ResolveChain, "圣锁结算");
            timeline.At(32.47, () => Scene.骑神托尔丹.PlayTimeline(7737), "骑神退场");
            timeline.At(32.80, () => Spread("天火", Actions.天火_分散), "天火分散");
            timeline.At(33.57, ClearWings, "关闭剩余白圈");
            timeline.At(35.55, () => Scene.圣骑士格里诺.PlayTimeline(4573), "格里诺退场");
            timeline.At(35.58, () => Scene.圣骑士沙里贝尔.PlayTimeline(4573), "沙里贝尔退场");
            var landing = new SimTimeline();
            landing.At(0, ReturnThordan, "最后一颗流星圣纹击破，骑神归中并恢复可选中");
            landing.At(0.1, () => Scene.骑神托尔丹.PlayTimeline(7747), "骑神落地");
            BuildMeteors(timeline, landing);
            return landing;
        }

        private void PositionFormation()
        {
            Scene.PositionP5(Scene.维德佛尔尼尔, Center + Polar(23, WhiteAngle + 5 * π / 6));
            Scene.PositionP5(Scene.暗鳞黑龙, Center + Polar(23, WhiteAngle - π / 2));
            Scene.PositionP5(Scene.圣骑士泽菲兰, Center + Polar(23, WhiteAngle + 7 * π / 6));
            Scene.PositionP5(Scene.圣骑士盖里克, At(9, 0));
            Scene.PositionP5(Scene.圣骑士努德内, At(-9, 0));
            Scene.PositionP5(Scene.圣骑士沙里贝尔, At(0, 9));
            Scene.PositionP5(Scene.维德弗尼尔, Center + Polar(23, WhiteAngle));
            Scene.PositionP5(Scene.圣骑士格里诺, Center);
            Scene.PositionP5(Scene.骑神托尔丹, Center + Polar(25, EyeAngle + KingOffset));

            // 盖里克定位后各自等 0.2～1.5 秒起跑。以他为北，MT 至 D4 从左 7 米排到右 7 米。
            foreach (var slot in AllSlots)
            {
                var position = SimPosition.Rectangle(At(0, 2 * slot - 7), 0.8f, 0.8f, North);
                Scheduler.ScheduleRelativeToNode(0.2 + 1.3 * MovementRandom.NextDouble(),
                    () => Move(slot, position, 8.16, 8.16, urgent: true), $"{Roles[slot]} 横排起跑");
            }
        }

        private void DeployFormation()
        {
            Scene.圣骑士盖里克.PlayTimeline(7747);
            Scene.圣骑士泽菲兰.PlayTimeline(7747);
            Scene.骑神托尔丹.PlayTimeline(7747);
            Scene.维德佛尔尼尔.PlayTimeline(7747);
            Scene.维德弗尼尔.PlayTimeline(7748);
            Scene.暗鳞黑龙.PlayTimeline(7748);
        }

        private void DeployKnights()
        {
            Scene.圣骑士努德内.PlayTimeline(7747);
            Scene.圣骑士沙里贝尔.PlayTimeline(7747);
            Scene.圣骑士格里诺.PlayTimeline(7747);
        }

        private void ReturnThordan()
        {
            Scene.PositionP5(Scene.骑神托尔丹, Center);
            Scene.LandThordanP5();
        }

        private int[] _marked;
        private int[] _clear;

        // 八选四共 70 种分组，组内均按 MT 至 D4 排序。
        private static readonly (int[] Marked, int[] Clear)[] DoomGroups =
            (from a in AllSlots
             from b in AllSlots where a < b
             from c in AllSlots where b < c
             from d in AllSlots where c < d
             let marked = new[] { a, b, c, d }
             select (marked, AllSlots.Except(marked).ToArray())).ToArray();

        /// <summary>开场联合抽取两项条件。只限制正常引圆时的分组，实际圆圈仍按出标时的距离判定。</summary>
        internal (int[] Marked, int[] Clear) DrawDoom()
        {
            if (Doom != DoomSlot.Random)
            {
                var rank = ((int)Doom - 1) % 4 + 1;
                var first = Math.Max(1, Self - 3);
                var last = Math.Min(4, Self + 1);
                if (rank < first || rank > last)
                {
                    var allowed = first == last ? $"第 {first} 位" : $"第 {first} 至 {last} 位";
                    throw new InvalidOperationException($"按 MT 至 D4 的优先级，{PlayerSlot} 在死宣或无死宣组中只能排{allowed}，不能排第 {rank} 位。");
                }
            }

            var candidates = new List<(int[] Marked, int[] Clear)>();
            foreach (var group in DoomGroups)
            {
                var index = Array.IndexOf(group.Marked, Self);
                var slot = index >= 0 ? DoomSlot.Marked1 + index : DoomSlot.Clear1 + Array.IndexOf(group.Clear, Self);
                if (Doom != DoomSlot.Random && Doom != slot)
                    continue;

                var circle = index == 0 || index == 3;
                if ((Sony == ChainIcon.Circle && !circle) || (Sony == ChainIcon.Cross && index >= 0))
                    continue;

                if (Sony == ChainIcon.Triangle || Sony == ChainIcon.Square)
                {
                    if (circle)
                        continue;

                    // 指定三角或方块时，死宣 2、3 拿到该标的概率是无死宣的两倍（1/2 对 1/4）。
                    if (index >= 0)
                        candidates.Add(group);
                }
                candidates.Add(group);
            }
            if (candidates.Count == 0)
                throw new InvalidOperationException("「自身点名」与「索尼点名」不匹配。死宣1、4 只能是圆圈，死宣2、3 可以是三角或方块，无死宣可以是三角、方块或叉。");

            return candidates[Random.Next(candidates.Count)];
        }

        private void RequireParty(string name, PartySnapshot alive)
        {
            if (alive.Members.Count != 8)
                Fail(MechanicError.Fixed(name, AllSlots, alive.Members.Select(member => member.Slot), "需要八名存活队员。"));
        }

        private void DeathStorm()
        {
            var alive = Scene.Snapshot().Alive();
            RequireParty("死亡风暴", alive);

            var selected = Random.Shuffled(_marked);
            var action = Actions.死亡风暴;
            action.HitStatus = Statuses.死亡宣告.OnExpire(DoomExpired);
            Scene.暗鳞黑龙.Execute(action, hits: selected.Select(slot => Scene.Party[slot]));
        }

        private void SpreadAfterDoom()
        {
            for (var i = 0; i < 4; i++)
            {
                // 以盖里克为北，ABCD 和 1234 各自从左到右排序，斜点距南北轴 37.5°（数据源：宝宝椅触发器）。
                var side = i < 2 ? -1 : 1;
                var axis = i == 0 || i == 3;
                var marked = axis ? At(0, side * 12) : Center + Polar(20.5, North - side * 37.5.Deg());
                var clear = axis ? At(0, side * 20.5) : Center + Polar(20.5, North + π + side * 37.5.Deg());
                Move(_marked[i], SimPosition.Ellipse(marked, 0.2f), (11, 14.25), 17.32);
                Move(_clear[i], SimPosition.Ellipse(clear, 0.2f), (11, 14.25), 17.32);
            }
        }

        private void DoomExpired(SimActor holder)
        {
            var slot = Scene.Party.IndexOf(holder);
            Fail(MechanicError.Rule("死亡宣告", new[] { slot }, "倒计时结束前没有踩到救世之翼白圈。"));
        }

        private void StartQuake()
        {
            Scene.圣骑士盖里克.Cast(Actions.沉重冲击_起手);
            Scene.NextDummy(Scene.圣骑士盖里克.Pos).BeginCast(Actions.沉重冲击_中心);
        }

        private void QuakeHit(string part, ActionDef action)
        {
            var hit = Scene.NextDummy(Scene.圣骑士盖里克.Pos).Execute(action, snapshot: Scene.Snapshot().Alive());
            ApplyDamageDown(hit);
            ReportHits("沉重冲击" + part, hit);
        }

        private static void ApplyDamageDown(ActionResult result)
        {
            var status = result.Action.HitStatus.Value;
            for (var i = 0; i < result.HitActors.Count; i++)
            {
                var delay = status.DelaySeconds + i * status.TargetInterval;
                result.HitActors[i].SetStatus(Statuses.伤害降低.Delay(delay), source: result.Caster);
            }
        }

        private void StartDives()
        {
            Scene.圣骑士泽菲兰.BeginCast(Actions.战女神之枪_死刻);
            旋风冲.Cast(this);
            Scene.暗鳞黑龙.BeginCast(Actions.漆黑俯冲);
            Scene.维德弗尼尔.Cast(Actions.救世之翼_本体);
            Scene.骑神托尔丹.Cast(Actions.百雷_读条);
        }

        private void Spread(string name, ActionDef action)
        {
            foreach (var target in Scene.Snapshot().Alive().Members)
            {
                var hit = Scene.NextDummy(Center).Execute(action, target.Actor, snapshot: Scene.Snapshot().Alive());
                Scene.Run(new AreaCheck(name, hit).RequireSlots(target.Slot).ReportTo(this, target.Slot));
            }
        }

        private void EvadeTwisters()
        {
            // 宣者在第二环前切进 12 米内，无宣者先沿外侧绕过旋风取点，第二环结束再回中。
            for (var i = 0; i < 4; i++)
            {
                var side = i < 2 ? -1 : 1;
                var axis = i == 0 || i == 3;
                var marked = axis ? At(3, side * 4) : At(5.5, side * 5);
                var clear = axis ? At(-9.3, side * 12.5) : At(-10.5, side);
                Move(_marked[i], marked, 18.9, 18.96, urgent: true);
                Move(_clear[i], clear, 18.9, 19.12, urgent: true);
            }
        }

        private void MoveClearInside()
        {
            foreach (var slot in _clear)
                Move(slot, Center, 22.7, 23.7, urgent: true);
        }

        private void BaitCircles()
        {
            // 索尼出标前 6～4 秒到位。两侧只需走约 3 米，安排在前一秒，避免穿圈后久等。
            Move(_marked[0], At(0, -5), (19.12, 20.12), 25.2);
            Move(_marked[3], At(0, 5), (19.12, 20.12), 25.2);

            // 下排外角距场中约 5.32 米，死宣 2、3 必须比两侧引圆者更靠近场中。
            var lower = SimPosition.Rectangle(At(-2.5, 0), 4, 1, North - π / 2);
            for (var i = 1; i <= 2; i++)
            {
                Vector2 point;
                do
                {
                    point = lower.Sample(MovementRandom);
                }
                while (Vector2.DistanceSquared(point, Center) >= 25);
                Move(_marked[i], point, (19.12, 21.12), 25.2);
            }
        }

        private void QueueClear()
        {
            // 索尼出标前 4～2 秒到位。无宣 2、3 穿圈后已接近场中，安排在前一秒。
            var upper = SimPosition.Rectangle(At(2.5, 0), 4, 1, North - π / 2);
            for (var i = 0; i < 4; i++)
            {
                var latest = i == 0 || i == 3 ? 23.12 : 22.12;
                Move(_clear[i], upper, (21.12, latest), 25.2);
            }
        }

        private readonly List<(int A, int B)> _pairs = new List<(int, int)>();
        private readonly Vector2[] _landings = new Vector2[8];
        private readonly List<(SimTether Line, float Initial)> _chains = new List<(SimTether, float)>();

        private void MarkChains()
        {
            var alive = Scene.Snapshot().Alive();
            RequireParty("圣锁头标", alive);

            var marked = alive.Members.Where(member => member.Actor.HasStatus(Statuses.死亡宣告))
                .OrderByDescending(member => Vector2.DistanceSquared(member.Position, Center)).ToArray();
            if (marked.Length != 4)
                Fail(MechanicError.Fixed("圣锁头标", _marked, marked.Select(member => member.Slot), "点名时需要四名死亡宣告持有者。"));

            // 先按实际距离点圆，再按小队顺序分左右，保证有宣 1 向左、4 向右。
            var circle = marked.Take(2).OrderBy(member => member.Slot).ToArray();
            var diagonal = DrawIcons(marked.Skip(2));
            var clear = DrawIcons(alive.Members.Where(member => !member.Actor.HasStatus(Statuses.死亡宣告)));

            // 叉按出标时的实际横向位置分工，左上右下。
            var right = UnitVector(North - π / 2);
            var cross = clear.Skip(2).OrderBy(member => Vector2.Dot(member.Position - Center, right)).ToArray();

            Pair(ChainIcon.Circle, circle[0].Slot, circle[1].Slot, 2);
            Pair(ChainIcon.Triangle, diagonal[0].Slot, clear[0].Slot, 5);
            Pair(ChainIcon.Square, diagonal[1].Slot, clear[1].Slot, 3);
            Pair(ChainIcon.Cross, cross[0].Slot, cross[1].Slot, 0);
        }

        // 两组前两人分别拿三角、方块，无宣剩余两人拿叉。
        private PartyMemberSnapshot[] DrawIcons(IEnumerable<PartyMemberSnapshot> members)
        {
            var group = members.ToArray();
            AssignmentRandom.Shuffle(group, Random);
            var self = Array.FindIndex(group, member => member.Slot == Self);
            if (self >= 0 && Sony != ChainIcon.Random && Sony != ChainIcon.Circle)
            {
                var target = Sony - ChainIcon.Triangle;
                (group[self], group[target]) = (group[target], group[self]);
            }
            return group;
        }

        private void Pair(ChainIcon icon, int first, int second, int dir8)
        {
            Icon(first, (uint)icon);
            Icon(second, (uint)icon);
            _pairs.Add((first, second));
            // 八方击退点距场中 3 米，坚定信仰再向外推 16 米。斜向击退与白圈方位相差 7.5°。
            var direction = UnitVector(North + dir8 * π / 4);
            _landings[first] = Center + 19 * direction;
            _landings[second] = Center - 19 * direction;

            // 本机是叉时让同标队友立即就位，方便本机判断方向。其余人各自随机到位。
            var urgent = icon == ChainIcon.Cross && (first == Self || second == Self);
            Move(first, SimPosition.Ellipse(Center + 3 * direction, 0.04f), (26.6, 28.6), 31.4, urgent);
            Move(second, SimPosition.Ellipse(Center - 3 * direction, 0.04f), (26.6, 28.6), 31.4, urgent);
        }

        private void LinkChains()
        {
            foreach (var (a, b) in _pairs)
            {
                var line = Scene.Party[a].TetherTo(Scene.Party[b], 9);
                _chains.Add((line, Vector2.Distance(line.Source.JudgementPosition, line.Target.JudgementPosition)));
            }
            Poll(0.03, CheckChains, "检查圣锁断线");
        }

        private bool CheckChains()
        {
            foreach (var (line, initial) in _chains)
            {
                if (line.IsActive && Vector2.Distance(line.Source.JudgementPosition, line.Target.JudgementPosition) >= initial + 30)
                    line.Cancel();
            }
            return _chains.Any(chain => chain.Line.IsActive);
        }

        private void ResolveChain(int index)
        {
            var (line, initial) = _chains[index];
            if (!line.IsActive)
                return;

            line.Cancel();
            var distance = Vector2.Distance(line.Source.JudgementPosition, line.Target.JudgementPosition);
            if (distance >= initial + 30)
                return;

            var hit = Scene.NextDummy(Center).Execute(Actions.圣锁, hits: new[] { line.Source, line.Target });
            Fail(MechanicError.Rule("圣锁", hit.Hits.Select(member => member.Slot),
                $"同标两人未拉断连线。挂线时相距 {initial:F1} 米，需再拉开 30 米，结算时相距 {distance:F1} 米。"));
        }

        private void Knockback()
        {
            Scene.PlayMapEffect((uint)Eye, 0x10, 1);
            var action = Actions.坚定信仰.OnForcedMovement(CollectWings);
            Scene.圣骑士格里诺.Execute(action, snapshot: Scene.Snapshot().Alive());

            void CollectWings()
            {
                foreach (var slot in AllSlots)
                {
                    var landing = _landings[slot];
                    var marked = _marked.Contains(slot);
                    var target = marked ? _wings.OrderBy(point => Vector2.DistanceSquared(point, landing)).First() : landing;
                    Move(slot, target, 32.5, 33.1, urgent: marked);
                }
            }
        }

        private void LookAway()
        {
            // 背向两处凝视之间的短弧；两者正对时，沿垂线看向场边。
            var heading = EyeAngle + KingOffset / 2 - (KingOffset < π ? π : 0);
            foreach (var slot in AllSlots)
            {
                if (slot != Self)
                    Scene.Party[slot].FaceNetwork((float)heading);
            }
        }

        private void Gaze(string name, Vector2 point, ActionDef action)
        {
            var hit = Scene.NextDummy(point, (float)(Center - point).Heading()).Execute(action, snapshot: Scene.Snapshot().Alive());
            ApplyDamageDown(hit);
            ReportHits(name, hit);
        }

        private Vector2[] _wings = Array.Empty<Vector2>();
        private EventObject[] _wingObjects;
        private readonly List<int> _openWings = new List<int>();
        private PartySnapshot _previous;

        private void LockWings()
        {
            _wings = Scene.Snapshot().Alive().Members.Where(member => !member.Actor.HasStatus(Statuses.死亡宣告))
                .Select(member => member.Position).ToArray();
            foreach (var point in _wings)
                Scene.NextDummy(point).BeginCastUntargeted(Actions.救世之翼_白圈, new Vector3(point, 0));
        }

        private void ResolveWings()
        {
            foreach (var point in _wings)
                Scene.NextDummy(point).ExecuteAt(Actions.救世之翼_白圈, new Vector3(point, 0));
        }

        private void SpawnWings()
        {
            _wingObjects = new EventObject[_wings.Length];
            for (var i = 0; i < _wings.Length; i++)
            {
                _wingObjects[i] = Scene.SpawnEObj((ushort)(24 + i), ArenaObjects.救世之翼, new Vector3(_wings[i], 0));
                _openWings.Add(i);
            }
            _previous = Scene.Snapshot();
            Poll(1.0 / 30, CheckWings, "踩白圈消除死亡宣告");
        }

        private bool CheckWings()
        {
            var current = Scene.Snapshot();
            var alive = current.Alive();
            for (var index = _openWings.Count - 1; index >= 0; index--)
            {
                var wing = _openWings[index];
                var first = double.PositiveInfinity;
                var slot = -1;
                foreach (var member in alive.Members)
                {
                    var entry = WingEntry(_previous.Get(member.Slot).Position, member.Position, _wings[wing]);
                    if (entry < first)
                    {
                        first = entry;
                        slot = member.Slot;
                    }
                }
                if (slot < 0)
                    continue;

                var actor = Scene.Party[slot];
                if (actor.HasStatus(Statuses.死亡宣告))
                    actor.RemoveStatus(Statuses.死亡宣告);
                else
                    Report(MechanicError.Rule("救世之翼", new[] { slot }, "没有死亡宣告却消耗了白圈。").WithAttribution(new[] { slot }));
                CloseWing(_wingObjects[wing]);
                _openWings.RemoveAt(index);
            }
            _previous = current;
            return _openWings.Count != 0;
        }

        // 白圈触碰半径暂按 1 米。沿击退轨迹求最早进入时刻，避免跨帧穿过白圈时漏判。
        private static double WingEntry(Vector2 start, Vector2 end, Vector2 point)
        {
            var offset = start - point;
            var c = offset.LengthSquared() - 1;
            if (c <= 0)
                return 0;

            var delta = end - start;
            var b = Vector2.Dot(offset, delta);
            if (b >= 0)
                return double.PositiveInfinity;

            var a = delta.LengthSquared();
            var discriminant = b * b - a * c;
            if (discriminant < 0)
                return double.PositiveInfinity;

            var entry = (-b - Math.Sqrt(discriminant)) / a;
            return entry <= 1 ? entry : double.PositiveInfinity;
        }

        private void ClearWings()
        {
            foreach (var wing in _openWings)
                CloseWing(_wingObjects[wing]);
            _openWings.Clear();
        }

        private void CloseWing(EventObject wing)
        {
            Scene.RemoveEObj(wing, 7, 3.2, "回收救世之翼白圈");
        }
    }
}
