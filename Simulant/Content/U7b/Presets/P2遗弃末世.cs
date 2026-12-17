using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.StatusDefs;
using static Simulant.Content.U7b.Presets.ForsakenTiming;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using static Simulant.Utils.Maths;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(2.5)]
    internal sealed class P2遗弃末世 : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 1363;
        public override string Name => "P2遗弃末世";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 13);
        public override PhaseData Phase => Scene.P2_2;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 100;
        public override string Description =>
            "按国服通用解法，A 组踩 1238 轮塔，B 组踩 4567 轮塔；攻略选项支持选择奇数轮站位、闲人左右分组方式。\n\n" +
            "半场刀引导偏离超过 30° 时判定为错误，半场刀偏离及命中队员不中断机制，其他错误中断机制。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Assignment), "自己的点名", ForsakenAssignment.Random,
                "限定自己所选职能的初始点名和踩塔组别，其余分配继续随机。分摊选项中的“同组”指与自己两两配对的队员。",
                (ForsakenAssignment.Random, "全随机"),
                (ForsakenAssignment.GroupARandom, "A组随机（1238）"),
                (ForsakenAssignment.GroupBRandom, "B组随机（4567）"),
                (ForsakenAssignment.GroupAFan, "A组初始扇形"),
                (ForsakenAssignment.GroupACircle, "A组初始钢铁"),
                (ForsakenAssignment.GroupAStackWithFan, "A组初始分摊、同组扇形"),
                (ForsakenAssignment.GroupAStackWithCircle, "A组初始分摊、同组钢铁"),
                (ForsakenAssignment.GroupBFan, "B组初始扇形"),
                (ForsakenAssignment.GroupBCircle, "B组初始钢铁")),
            Choice(nameof(HelpersByRole), "[遗弃末世] 闲人处理机制时的左右分组方式", true,
                "“闲人”指的是当前不踩塔的人；指定处理奇数轮分摊、引导扇形和偶数轮超级跳的左右分组方式。",
                (false, "初始扇形左 初始钢铁右"),
                (true, "TH 左 DPS 右")),
            Choice(nameof(OptimizeMelee), "[遗弃末世] 奇数轮的站位", false,
                (false, "原版站位（分摊在两侧）"),
                (true, "近战优化（分摊在前方）")),
        };

        private const int HelperCount = 10;
        private readonly ForsakenMarker[] _markers = new ForsakenMarker[8];
        private readonly List<int>[] _triggered = new List<int>[8];
        private readonly Vector2[] _cleaveOrigins = new Vector2[4];
        private readonly float[] _cleaveHeadings = new float[4];
        private int[] _jumpTargets;
        private bool _weatherChanged;

        internal ForsakenAssignment Assignment { get; set; }

        internal bool HelpersByRole { get; set; }

        internal bool OptimizeMelee { get; set; }

        protected override void OnStart()
        {
            var me = _host.EntityProvider.GetMyself();

            if (me == null || !me.IsAlive)
                throw new InvalidOperationException("未找到自身玩家，无法准备遗弃末世。");

            if (Self < 0 || Self >= 8)
                throw new InvalidOperationException("遗弃末世的职能必须在 MT 至 D4 范围内。");

            AssignPositions(Random, Self, Assignment, OptimizeMelee, HelpersByRole);

            for (var i = 0; i < 8; i++)
            {
                _markers[i] = InitialMarkers[i];
                _triggered[i] = new List<int>();
            }

            _host.LogSim($"[遗弃末世] 你的职能为 {Roles[Self]}，{(GroupA[Self] ? "A 组（1238）" : "B 组（4567）")}，初始{MarkerName(InitialMarkers[Self])}；假队员自行安排走位，在目标时间前到达。");

            // 开场全队按职能预站位；进入机制后只控制假队员，真实玩家自行走位。
            PrepareParty();
            PlaceParty(slot => InitialPosition(slot, SimJobActions.For(Scene.Party[slot].Job)?.Melee == true), Center);
            Scene.PrepareForsakenCasters();
            Scene.SpawnHelpers(HelperCount, new Vector3(Center, 0), Scene.BossNameId);
            Scene.StartForsakenCombat();
            Scheduler.ScheduleAfter(3, StartMechanic, "演出实体就绪后开始遗弃末世");
        }

        private void ApplyMarker(int slot, ForsakenMarker marker)
        {
            var actor = Scene.Party[slot];
            actor.RemoveStatus(Statuses.咏唱危机_分摊);
            actor.RemoveStatus(Statuses.咏唱危机_圆形);
            actor.RemoveStatus(Statuses.咏唱危机_扇形);

            if (marker == ForsakenMarker.None)
                return;

            var status = marker == ForsakenMarker.Stack ? Statuses.咏唱危机_分摊 :
                marker == ForsakenMarker.Circle ? Statuses.咏唱危机_圆形 : Statuses.咏唱危机_扇形;
            actor.SetStatus(status, source: Scene.ForsakenCasters[0]);
            // 头标本身使用原生收包入口；第二参数是被点名者 ID。
            actor.ActorControl(ActorControlCategory.TargetIcon, (uint)marker, actor.Id);
        }

        protected override void OnStop()
        {
            if (!_weatherChanged)
                return;

            // 切地图或切进程会先使旧实体身份失效。
            if (Scene.ForsakenCasters[0] != null && Scene.ForsakenCasters[0].Entity.IsAlive)
                _host.EnvironmentService.SetWeather(_preset.Phase.Weather, 0);
            _weatherChanged = false;
        }

        /// <summary>制裁之光结算时检查剩余层数，再显示本轮结果。</summary>
        private void CompleteMechanic(ActionResult hit)
        {
            var remaining = hit.Hits.Where(member => member.Actor.HasStatus(Statuses.咏唱危机)).Select(member => member.Slot).ToArray();
            if (remaining.Length != 0)
                Fail(MechanicError.Rule("制裁之光", remaining, "结算时仍有咏唱危机层数。")
                    .WithAttribution(remaining, "自身未完成规定的踩塔消层"));

            if (Mistakes == 0)
                MarkCorrect(Scene.Party[Self]);

            _host.LogSim($"[遗弃末世] 八轮塔与四轮前后刀结束，记录 {Mistakes} 项失误，已标记 {MarkedCount} 名队员的个人失误；3 秒后回收。");
        }

        private void ReportTowerFailure(int index, int tower, CheckResult result)
        {
            var round = Rounds[index];
            var expected = Enumerable.Range(0, 8).Where(slot => round.TowerBySlot[slot] == tower).ToArray();
            var error = result.DescribeFailure($"第 {index + 1} 轮第 {tower + 1} 座塔", expected);
            var noStacks = error.Actual.Where(slot => !Scene.Party[slot].HasStatus(Statuses.咏唱危机)).ToArray();
            // 实际塔范围已经确定；只把快照中存在却未入塔的分配队员视作个人漏踩。
            var missing = error.Missing.Where(slot => result.Snapshot.Members.Any(member => member.Slot == slot)).ToArray();

            if (missing.Length != error.Missing.Count)
                error.WithDetail("部分应踩塔队员不在判定快照中，需检查实体状态，不按个人漏踩标记");

            if (noStacks.Length != 0)
                error.WithDetail("无层数踩塔：" + string.Join(" ", noStacks.Select(slot => Roles[slot])));

            Fail(error.WithAttribution(missing.Concat(error.Extra).Concat(noStacks),
                noStacks.Contains(Self) ? "自身无层数时踩塔" : null));
        }

        private MechanicError DescribeMarkerFailure(int index, int source, string description, ActionArea area,
            CheckResult result, int? baitSlot)
        {
            var positions = Rounds[index].Positions;
            var expectedHeading = 0f;
            var expectedTarget = source;
            var degrees = 0.0;

            if (baitSlot.HasValue)
            {
                expectedTarget = Enumerable.Range(0, positions.Length).Where(slot => slot != source)
                    .OrderBy(slot => Vector2.DistanceSquared(positions[source], positions[slot])).ThenBy(slot => slot).First();
                expectedHeading = (float)positions[source].HeadingTo(positions[expectedTarget]);
                // 比较同一轮世界坐标中的方向，取跨越正负 π 后的最小夹角。
                degrees = AngleBetween(expectedHeading, result.Heading).ToDeg();

                if (result.Success && degrees <= 30)
                    return null;
            }

            // 预设点位只用于推导解法名单；名单差异不足以确认是哪位队员移动有误。
            var expected = Enumerable.Range(0, positions.Length).Where(slot => (!baitSlot.HasValue || slot != source) &&
                area.Contains(positions[slot], positions[source], expectedHeading));
            var error = baitSlot.HasValue
                ? result.DescribeBaitFailure(description, expected, expectedTarget, baitSlot, source)
                : result.DescribeFailure(description, expected, source);

            if (degrees > 30)
                error.WithDetail(FormattableString.Invariant($"扇形偏离解法方向 {degrees:0.0}°，超过 30°；") +
                    $"实际由 {Roles[baitSlot.Value]} 引导，约定由 {Roles[expectedTarget]} 引导");

            return error;
        }

        private static string MarkerName(ForsakenMarker marker)
            => marker == ForsakenMarker.Stack ? "分摊" : marker == ForsakenMarker.Fan ? "扇形" : "钢铁";

        protected override string FormatFailure(MechanicError error) => TimedFailure("遗弃末世", error);

        private SimCheck CreateTowers(int index)
            => new CheckGroup(CreateTower(index, 0), CreateTower(index, 1))
            {
                Name = $"第 {index + 1} 轮双人塔",
                ResolveAfter = TowerHit(index) - TowerShow(index)
            };

        /// <summary>只检查人数和层数，后续点名按实际入塔者结算。</summary>
        private AreaCheck CreateTower(int index, int tower)
        {
            var round = Rounds[index];
            var mapIndex = round.TowerMapIndices[tower];
            return new AreaCheck($"第 {index + 1} 轮第 {tower + 1} 座塔", Actions.光之波动, round.TowerCenters[tower])
            {
                RequiredPlayers = 2,
                Rule = players => players.Any(player => !player.Actor.HasStatus(Statuses.咏唱危机)) ? "踩塔者已没有咏唱危机层数。" : null,
                Started = ShowTower,
                Visual = PlayTower,
                Failed = result => ReportTowerFailure(index, tower, result),
                Resolved = RecordSoakers,
                Cleanup = _ => Scene.PlayMapEffect(mapIndex, 4)
            };

            void ShowTower(CheckContext context)
            {
                Scene.PlayMapEffect(mapIndex, 2);
                context.ScheduleAfter(3.03, () => Scene.PlayMapEffect(mapIndex, 8), "塔动画转换");
            }

            void PlayTower(CheckResult result)
            {
                var caster = Scene.PlaceHelper(8 + tower, result.Center);
                if (result.Success)
                    result.ApplyUntargeted(caster, Actions.光之波动);
                else
                    caster.ExecuteUntargeted(Actions.光之大波动, snapshot: result.Snapshot);
            }

            void RecordSoakers(CheckResult result)
            {
                var triggered = _triggered[index];
                foreach (var player in result.Participants)
                {
                    if (!triggered.Contains(player.Slot))
                        triggered.Add(player.Slot);

                    if (round.TowerBySlot[player.Slot] != tower)
                        _host.LogSim($"[遗弃末世] {Roles[player.Slot]} 的踩塔分工与约定解法不同，已按实际入塔者结算。");
                }
            }
        }

        private void ResolveSpells(int index)
        {
            var spells = _triggered[index].Where(slot => _markers[slot] != ForsakenMarker.None)
                .Select(source => CreateSpell(index, source)).ToArray();
            if (spells.Length == 0)
            {
                FinishSpells(index);
                return;
            }

            Scene.Run(new CheckGroup(spells)
            {
                Name = $"第 {index + 1} 轮钢铁、扇形与分摊",
                Resolved = ResolveHits
            });

            void ResolveHits(CheckResult result)
            {
                ApplyMagicHits(result, $"第 {index + 1} 轮钢扇分摊");
                FinishSpells(index);
            }
        }

        /// <summary>扇形按判定快照锁定引导者，演出朝向该队员的当前位置。</summary>
        private AreaCheck CreateSpell(int index, int source)
        {
            var marker = _markers[source];
            var fan = marker == ForsakenMarker.Fan;
            var action = marker == ForsakenMarker.Stack ? Actions.咏唱危机ꞏ驱动 : fan ? Actions.咏唱危机ꞏ波动 : Actions.咏唱危机ꞏ散碎;
            var name = $"第 {index + 1} 轮 {Roles[source]} 的{MarkerName(marker)}点名";
            int? baitSlot = null;
            var spell = new AreaCheck(name, action, centerSlot: source)
            {
                RequiredPlayers = marker == ForsakenMarker.Stack ? 3 : 1,
                Visual = ShowSpell,
                Failed = result => Fail(DescribeMarkerFailure(index, source, name, action.Area, result, baitSlot))
            };
            if (fan)
            {
                spell.Exclude = Scene.Party[source];
                spell.HeadingAtResolve = AimFan;
            }
            return spell;

            float AimFan(PartySnapshot snapshot)
            {
                var center = snapshot.Get(source).Position;
                var bait = snapshot.Nearest(center, Scene.Party[source])
                    ?? throw new InvalidOperationException("扇形没有可引导的队员。");
                baitSlot = bait.Slot;
                return (float)center.HeadingTo(bait.Position);
            }

            void ShowSpell(CheckResult result)
            {
                var center = Scene.Party[source].Pos;
                var heading = baitSlot.HasValue ? (float)center.HeadingTo(Scene.Party[baitSlot.Value].Pos) : 0;
                result.ApplyUntargeted(Scene.PlaceHelper(source, center, heading), action);

                // 人数也失败时，方向说明随 Failed 的中断提示一起发送。
                if (fan && result.Success)
                {
                    var error = DescribeMarkerFailure(index, source, name, action.Area, result, baitSlot);
                    if (error != null)
                        WarnWithEcho(RecordMistake(error));
                }
            }
        }

        private void FinishSpells(int index)
        {
            // 只有本轮判定全部通过，才更新实际入塔者的层数与后续点名。
            var remaining = new string[MemberCount];
            for (var slot = 0; slot < MemberCount; slot++)
            {
                var soaked = _triggered[index].Contains(slot);
                var stacks = Scene.Party[slot].AdjustStatusStacks(Statuses.咏唱危机, soaked ? -1 : 0, source: Scene.ForsakenCasters[0]);
                remaining[slot] = Roles[slot] + ":" + stacks;
                if (soaked)
                {
                    _markers[slot] = stacks == 0 ? ForsakenMarker.None : Rounds[index].MarkersAfter[slot];
                    ApplyMarker(slot, _markers[slot]);
                }
            }
            _host.LogSim($"[遗弃末世] 第 {index + 1}/8 轮完成；剩余层数 {string.Join("、", remaining)}。");
        }

        /// <summary>本体取最近者，三个分身依次取第二至第四近者，不按动作包先后重新选人。</summary>
        private void SelectJumpTargets()
            => _jumpTargets = Scene.Snapshot().Nearest(Center, 4).Select(player => player.Slot).ToArray();

        private void ResolveJumps(ForsakenRound round, IEnumerable<int> sources)
        {
            var name = $"第 {round.Number} 轮近点圆";
            var jumps = sources.Select(source => CreateJump(round, source));
            Scene.Run(new CheckGroup(jumps)
            {
                Name = name,
                Resolved = result => ApplyMagicHits(result, name)
            });
        }

        /// <summary>圆形伤害以锁定目标为中心，施法者沿场中心到目标的方向停在目标前四米。</summary>
        private AreaCheck CreateJump(ForsakenRound round, int source)
        {
            var target = _jumpTargets[source];
            var actor = Scene.ForsakenCasters[source];
            var action = source == 0
                ? (round.FutureEnd ? Actions.未来终结_本体 : Actions.过去终结_本体)
                : (round.FutureEnd ? Actions.未来终结_分身 : Actions.过去终结_分身);
            var name = $"第 {round.Number} 轮 {Roles[target]} 的跳跃圆形伤害";
            return new AreaCheck(name, action, centerSlot: target)
            {
                RequiredPlayers = 1,
                Failed = result => Fail(result.DescribeFailure(name, new[] { target }, target)),
                Visual = PlayJump
            };

            void PlayJump(CheckResult result)
            {
                // 落点在动作触发时锁定，延迟发送移动包时不再次追踪玩家。
                var targetPosition = Scene.Party[target].Pos;
                Center.MoveTowards(targetPosition, 4, out var landing);
                var position = new Vector3(landing, actor.Pos3D.Z);
                var heading = Distance(Center, targetPosition) > 0.0001f ? (float)Center.HeadingTo(targetPosition) : πf;
                actor.StopCasting();
                actor.Entity.ResetBaseTimeline();
                actor.FaceNetwork(heading);
                result.Apply(actor, action, Scene.Party[target]);
                Scheduler.ScheduleAfter(0.65, () =>
                {
                    if (actor.IsActive)
                        actor.ActorMove(position, heading, 90);
                }, $"第 {round.Number} 轮跳跃落地 {source + 1}", finishOnMechanicFailure: true);
            }
        }

        private void LockCleave(ForsakenRound round, int source)
        {
            var actor = Scene.ForsakenCasters[source];
            var snapshot = Scene.Snapshot();
            var origin = actor.Pos;
            var target = snapshot.Nearest(origin) ?? throw new InvalidOperationException("前后刀没有可引导的队员。");
            var heading = Vector2.DistanceSquared(origin, target.Position) < 0.0001f ? πf : (float)origin.HeadingTo(target.Position);
            var visualTarget = Scene.Party[target.Slot].Pos;
            var visualHeading = Vector2.DistanceSquared(origin, visualTarget) < 0.0001f ? π : origin.HeadingTo(visualTarget);

            // 判定和演出各自在原锁定时刻保存方向，读条期间均不继续追踪。
            actor.FaceNetwork((float)visualHeading);
            _cleaveOrigins[source] = origin;
            // 判定保存锁定的目标角度，不读取客户端尚在插值的当前朝向。
            _cleaveHeadings[source] = heading + (round.FutureEnd ? 0 : πf);
            actor.BeginCastUntargeted(round.FutureEnd ? Actions.消灭之脚_前方 : Actions.消灭之脚_后方);
        }

        private void ResolveCleaves(ForsakenRound round, IEnumerable<int> sources)
        {
            var action = round.FutureEnd ? Actions.消灭之脚_前方 : Actions.消灭之脚_后方;
            var side = round.FutureEnd ? "前刀" : "后刀";
            var name = $"第 {round.Number} 轮{side}";
            var cleaves = sources.Select(source => new AreaCheck(name, action, _cleaveOrigins[source])
            {
                Heading = _cleaveHeadings[source],
                RequiredPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Failed = WarnCleave
            }.Untargeted(Scene.ForsakenCasters[source]));
            Scene.Run(cleaves);

            void WarnCleave(CheckResult result)
            {
                var error = result.DescribeFailure(name, Array.Empty<int>());
                error.WithAttribution(error.Actual, $"自身未避开{side}范围");
                _host.LogWarning(RecordMistake(error));
            }
        }

        private void ApplyMagicHits(CheckResult result, string description)
        {
            // 组名单已按槽位去重，从各子技能的名单保留重复受击。
            var hitsBySlot = result.Children.SelectMany(child => child.Participants)
                .GroupBy(member => member.Slot).OrderBy(group => group.Key);

            foreach (var hits in hitsBySlot)
            {
                var slot = hits.Key;

                if (hits.Count() > 1 || Scene.Party[slot].HasStatus(Statuses.魔法受伤加重))
                    Fail(MechanicError.Rule(description + "重复魔法伤害", new[] { slot }, "短时间内受到多次魔法伤害。")
                        .WithDetail("仅凭受伤次数无法确定责任人，需结合各次伤害的位置与点名检查"));

                Scene.Party[slot].SetStatus(Statuses.魔法受伤加重.Duration(1.96f), source: Scene.ForsakenCasters[0]);
            }
        }

        private void StartMechanic()
        {
            BeginTimeline();
            var timeline = new SimTimeline();

            timeline.At(0, () =>
            {
                Scene.PlayMapEffect(0x11, 8);
                Scene.ForsakenCasters[0].CastUntargeted(Actions.遗弃末世);
            }, "遗弃末世读条");

            timeline.At(6.961, () => Scene.PlayMapEffect(0x11, 2), "遗弃末世全屏效果");
            timeline.At(7.9, () =>
            {
                _weatherChanged = true;
                _host.EnvironmentService.SetWeather(89, 2);
            }, "遗弃末世天气变化");

            timeline.At(8.568, ApplyInitialMarkers, "四层咏唱危机与初始钢扇分摊点名");

            for (var round = 0; round < 8; round++)
                AddTowerRound(timeline, round);

            for (var pair = 0; pair < 4; pair++)
                AddEndAttacks(timeline, pair);

            timeline.At(108.043, () => Scene.ForsakenCasters[0].CastUntargeted(Actions.制裁之光)
                .OnHit(CompleteMechanic), "制裁之光读条与剩余层数检查");

            timeline.At(116.043, FinishTimeline, "回收遗弃末世实体与状态");

            // 使用显式原点，使移动的绝对截止时刻与整条机制轴一致。
            QueueFromOrigin(timeline, "播放遗弃末世时间轴");
        }

        /// <summary>场地动画开始时同步咏唱危机层数和首轮点名。</summary>
        private void ApplyInitialMarkers()
        {
            // 原始 101 行在 0x12 的动画 4 使用低位 1（00040001）。
            Scene.PlayMapEffect(0x12, 4, 1);
            for (var slot = 0; slot < 8; slot++)
            {
                Scene.Party[slot].SetStatus(Statuses.咏唱危机, 4, Scene.ForsakenCasters[0]);
                ApplyMarker(slot, _markers[slot]);
            }
        }

        private void AddTowerRound(SimTimeline timeline, int index)
        {
            var round = Rounds[index];
            var towers = CreateTowers(index);
            timeline.At(TowerShow(index), () => Scene.Run(towers), towers.Name);

            // 奇数轮（第一轮除外）必须等前后刀全部锁面向；偶数轮则等待上一轮点名伤害结束。
            var earliest = TowerMovementAvailable(index);
            var arrival = TowerArrival(index);
            timeline.At(earliest, () => MoveAll(round.SafePositions,
                arrival, SpellHit(index) + 0.1, northHeading: round.NorthHeading),
                $"安排第 {index + 1} 轮队员站位");
            timeline.At(SpellHit(index), () => ResolveSpells(index), $"第 {index + 1} 轮钢铁、扇形与分摊判定");
        }

        private void AddEndAttacks(SimTimeline timeline, int pair)
        {
            var round = Rounds[pair * 2 + 1];
            // 集合按下一轮塔的相对北布置；最后一轮集合与穿背使用场地正北。
            var northHeading = pair < 3 ? Rounds[pair * 2 + 2].NorthHeading : π;

            timeline.At(EndCast(pair), () =>
            {
                // 上轮跳跃已改变实际落点；新一轮通过收包恢复中心与朝北面向。
                Scene.ForsakenCasters[0].ActorMove(new Vector3(Center, Scene.ForsakenCasters[0].Pos3D.Z), πf);
                Scene.ForsakenCasters[0].CastUntargeted(round.FutureEnd ? Actions.未来终结_读条 : Actions.过去终结_读条);
            }, $"第 {pair + 1} 次{(round.FutureEnd ? "未来" : "过去")}终结读条");

            timeline.At(RowMin(JumpHit, pair) - 0.09, ShowClones, $"第 {pair + 1} 次复制体出现");

            timeline.At(RowMin(JumpHit, pair), SelectJumpTargets, $"第 {pair + 1} 次选取最近四人");

            timeline.AtEach(Enumerable.Range(0, 4).GroupBy(source => JumpHit(pair, source)), moment => moment.Key,
                moment => ResolveJumps(round, moment), _ => $"第 {pair + 1} 次近点圆判定");

            timeline.AtEach(Enumerable.Range(0, 4).GroupBy(source => CleaveHit(pair, source)), moment => moment.Key,
                moment => ResolveCleaves(round, moment), _ => $"第 {pair + 1} 次消灭之脚判定");

            for (var caster = 0; caster < 4; caster++)
            {
                var source = caster;
                timeline.At(CleaveLock(pair, caster), () => LockCleave(round, source), $"第 {pair + 1} 次消灭之脚锁朝向 {caster + 1}");

                if (caster != 0)
                {
                    timeline.At(CleaveHit(pair, caster) + 3, () => Scene.ForsakenCasters[source].PlayTimeline(0x1E39),
                        $"第 {pair + 1} 次复制体 {caster} 退场动画");
                    timeline.At(CleaveHit(pair, caster) + 4.5, () => Scene.ForsakenCasters[source].Entity.DisableDraw(),
                        $"第 {pair + 1} 次隐藏复制体 {caster}");
                }
            }

            timeline.At(SpellHit(pair * 2 + 1) + 0.15, () =>
                MoveAll(slot => round.GatheringPosition(SimJobActions.For(Scene.Party[slot].Job)?.Melee == true),
                    GatheringArrival(pair), RowMax(CleaveLock, pair), northHeading: northHeading),
                $"安排第 {pair + 1} 次前后刀集合");

            if (pair == 3 && round.FutureEnd)
            {
                var firstHit = RowMin(CleaveHit, pair);
                timeline.At(RowMax(CleaveLock, pair) + 0.1, () =>
                    MoveAll(slot => round.GatheringPosition(SimJobActions.For(Scene.Party[slot].Job)?.Melee == true, finalDodge: true),
                        firstHit, RowMax(CleaveHit, pair) + 0.2, urgent: true, northHeading: northHeading),
                    "四名施法者锁定后安排最终穿背");
            }
        }

        /// <summary>分身仍隐藏时初始化出场位置，出现后的跳跃落地使用 ActorMove。</summary>
        private void ShowClones()
        {
            foreach (var clone in Scene.ForsakenCasters.Skip(1))
            {
                clone.Pos = Center;
                clone.EnableDraw();
                clone.SetReadyToDraw();
            }
        }

        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal const float TowerRadius = 4;
        internal const float SpellRadius = 5;
        internal const int MemberCount = 8;
        private static readonly Vector2[] LocalTowerCenters =
        {
            PolarDir8(8, 3), // 左下
            PolarDir8(8, 5), // 右下
        };

        private static readonly double InitialDirection = (-51).Deg();

        internal static SimPosition InitialPosition(int slot, bool melee)
        {
            if (slot < 0 || slot >= MemberCount)
                throw new ArgumentOutOfRangeException(nameof(slot), "职能下标必须在 0 至 7 之间。");

            var direction = slot < 4 ? InitialDirection : InitialDirection / 3;

            if (slot % 2 != 0)
                direction = -direction;

            return SimPosition.AnnularSector(Center, melee ? 5 : 7, direction, 1, Math.Abs(InitialDirection) / 6);
        }

        // 全部数组均使用 MT、ST、H1、H2、D1、D2、D3、D4 的零起始下标。
        private static readonly int[] Partners =
        {
            2, 3, 0, 1, 6, 7, 4, 5
        };
        private static readonly bool[] IsGroupAByRound =
        {
            true, true, true, false, false, false, false, true
        };

        // 三套布局都用相对坐标，数值最多保留两位小数。
        // 普通站位从半径 1 m 的圆向内收，沿塔边的站位用以塔心为圆心的扇环，最外缘的切向半宽最多 0.5 m。
        // 八人各自在范围内任意取点，踩塔者仍须在自己的塔内，闲人仍须在两塔外，离塔边至少 0.05 m。
        // 指定的扇形引导者须始终最近，且只有他吃扇形。分摊只打指定三人，钢铁只打自己。
        // 偶数轮离场心最近的四人须是四个闲人，各自的近点圆只打自己。
        private static readonly SimPosition[] OddSoakers =
        {
            SimPosition.Ellipse(new Vector2(-5.66f, 9.16f), 0.13f),
            SimPosition.Ellipse(new Vector2(2.2f, 6.5f), 0.39f),
            SimPosition.Ellipse(new Vector2(-6.3f, 4.7f), 0.3f),
            SimPosition.Ellipse(new Vector2(8.19f, 3.66f), 0.72f),
        };
        private static readonly SimPosition[] OddHelpers =
        {
            // 左侧闲人避开半场刀。右侧近战与左侧坦克点位镜像，远程从近战点沿右塔圆周退两米。
            SimPosition.Ellipse(new Vector2(-10.14f, 5.11f), 0.46f),
            SimPosition.Ellipse(new Vector2(-5.66f, 11.66f), 1),
            SimPosition.Ellipse(new Vector2(10.14f, 5.11f), 0.46f),
            SimPosition.Ellipse(new Vector2(9.94f, 7.08f), 0.37f),
        };
        private static readonly SimPosition[] OddMeleeSoakers =
        {
            SimPosition.Ellipse(new Vector2(-8, 8), 0.24f),
            SimPosition.Ellipse(new Vector2(8.13f, 8.13f), 0.45f),
            SimPosition.Ellipse(new Vector2(-4.95f, 4.95f), 0.38f),
            SimPosition.Ellipse(new Vector2(4.95f, 2.87f), 0.64f),
        };
        private static readonly SimPosition[] OddMeleeHelpers =
        {
            SimPosition.Ellipse(new Vector2(-2.45f, 2.45f), 0.48f),
            SimPosition.Ellipse(new Vector2(-9, 9), 0.28f),
            SimPosition.Ellipse(new Vector2(2.25f, 2.65f), 0.49f),
            SimPosition.Ellipse(new Vector2(2.65f, 2.25f), 0.49f),
        };
        private static readonly SimPosition[] EvenSoakers =
        {
            // 左塔两扇环相向偏转，外侧角边界分别经过原点位 (-9.51, 6.27)、(-8.30, 8.52)。
            SimPosition.AnnularSector(LocalTowerCenters[0], 3.65f, (-78.62).Deg(), 0.07f, 2.34.Deg()),
            SimPosition.AnnularSector(LocalTowerCenters[0], 3.65f, (-45.05).Deg(), 0.07f, 2.34.Deg()),
            SimPosition.Ellipse(new Vector2(4.71f, 7.72f), 0.31f),
            SimPosition.AnnularSector(LocalTowerCenters[1], 3.5f, 128.78.Deg(), 0.16f, 3.09.Deg()),
        };
        private static readonly SimPosition[] EvenHelpers =
        {
            SimPosition.Ellipse(new Vector2(-1.9f, -3.5f), 0.34f),
            SimPosition.AnnularSector(LocalTowerCenters[0], 4.5f, 142.97.Deg(), 0.17f, 2.56.Deg()),
            SimPosition.Ellipse(new Vector2(3.97f, -3.55f), 0.46f),
            SimPosition.AnnularSector(LocalTowerCenters[1], 4.5f, (-142.97).Deg(), 0.12f, 1.86.Deg()),
        };

        internal ForsakenMarker[] InitialMarkers { get; private set; }
        internal bool[] GroupA { get; private set; }
        internal ForsakenRound[] Rounds { get; private set; }

        /// <summary>按预设选项分配八轮塔。初始北向从正北顺时针计数，塔每轮转过 45 度（数据源：宝宝椅触发器）。</summary>
        internal void AssignPositions(Random random, int selfSlot = 0,
            ForsakenAssignment assignment = ForsakenAssignment.Random, bool optimizeMelee = false, bool helpersByRole = true)
        {
            if (random == null)
                throw new ArgumentNullException(nameof(random));

            if (selfSlot < 0 || selfSlot >= MemberCount)
                throw new ArgumentOutOfRangeException(nameof(selfSlot), "职能下标必须在 0 至 7 之间。");

            // 初始点名只有 32 种合法组合：TH/DPS 扇形钢铁互换，各自再抽一人分摊。
            // 先筛选再等概率抽取，避免反复重抽，也不偏向点名种类较多的 A 组。
            var candidates = (
                from fan in new[]
                {
                    true,
                    false
                }

                from support in Enumerable.Range(0, 4)
                from damage in Enumerable.Range(4, 4)
                where MatchesAssignment(assignment, selfSlot, fan, support, damage)
                select (SupportFan: fan, SupportStack: support, DamageStack: damage)).ToArray();
            var initial = candidates[random.Next(candidates.Length)];
            var supportFan = initial.SupportFan;
            var markers = Enumerable.Range(0, MemberCount)
                .Select(slot => (slot < 4) == supportFan ? ForsakenMarker.Fan : ForsakenMarker.Circle)
                .ToArray();
            var supportStack = initial.SupportStack;
            var damageStack = initial.DamageStack;
            markers[supportStack] = markers[damageStack] = ForsakenMarker.Stack;

            var coneStack = supportFan ? supportStack : damageStack;
            var circleStack = supportFan ? damageStack : supportStack;
            var activeA = new[]
            {
                Partners[coneStack],
                Partners[circleStack],
                coneStack,
                circleStack
            };
            var groupA = Enumerable.Range(0, MemberCount).Select(activeA.Contains).ToArray();
            var activeB = Enumerable.Range(0, MemberCount).Where(slot => !groupA[slot])
                .OrderBy(slot => MarkerOrder(markers[slot])).ThenBy(slot => slot).ToArray();
            var stacks = Enumerable.Repeat(4, MemberCount).ToArray();
            var initialNorth = random.Next(8);
            var rotation = random.Next(2) == 0 ? -1 : 1;
            var oddSoakers = optimizeMelee ? OddMeleeSoakers : OddSoakers;
            var oddHelpers = optimizeMelee ? OddMeleeHelpers : OddHelpers;
            InitialMarkers = (ForsakenMarker[])markers.Clone();
            GroupA = groupA;
            Rounds = new ForsakenRound[8];

            for (var index = 0; index < Rounds.Length; index++)
            {
                var odd = index % 2 == 0;
                var active = IsGroupAByRound[index] ? activeA : activeB;
                var north = Mod(initialNorth + rotation * index, 8);
                var localPositions = new SimPosition[MemberCount];
                var towerBySlot = Enumerable.Repeat(-1, MemberCount).ToArray();

                for (var slot = 0; slot < MemberCount; slot++)
                {
                    var positionIndex = Array.IndexOf(active, slot);

                    if (positionIndex < 0)
                    {
                        // 按初始点名分边时，扇形组在左、钢铁组在右；组内仍是 T/近战在前、H/远程在后。
                        var helperIndex = slot / 2;

                        if (!helpersByRole && !supportFan)
                            helperIndex = (helperIndex + 2) % 4;

                        localPositions[slot] = (odd ? oddHelpers : EvenHelpers)[helperIndex];
                        continue;
                    }

                    localPositions[slot] = (odd ? oddSoakers : EvenSoakers)[positionIndex];
                    towerBySlot[slot] = odd ? positionIndex % 2 : positionIndex / 2;
                }

                var beforeMarkers = (ForsakenMarker[])markers.Clone();
                var beforeStacks = (int[])stacks.Clone();
                var nextMarkers = odd
                    ? new[]
                {
                    ForsakenMarker.Fan,
                    ForsakenMarker.Fan,
                    ForsakenMarker.Circle,
                    ForsakenMarker.Circle
                }

                : new[]
                {
                    ForsakenMarker.Fan,
                    ForsakenMarker.Circle,
                    ForsakenMarker.Stack,
                    ForsakenMarker.Stack
                };
                AssignmentRandom.Shuffle(nextMarkers, random);

                for (var i = 0; i < active.Length; i++)
                {
                    var slot = active[i];
                    stacks[slot]--;
                    markers[slot] = stacks[slot] == 0 ? ForsakenMarker.None : nextMarkers[i];
                }

                // 同类头标以刚才踩塔时的左右顺序决定下一次的位置，不再按职业重新排序。
                var nextActive = active.OrderBy(slot => MarkerOrder(markers[slot]))
                    .ThenBy(slot => localPositions[slot].Midpoint().X).ThenBy(slot => slot).ToArray();

                if (IsGroupAByRound[index])
                    activeA = nextActive;
                else
                    activeB = nextActive;

                var future = !odd && random.Next(2) == 0;
                var baitDir8 = index == 7 ? 0 : -(north + rotation) + (future ? 0 : 4);
                var bait = Center + PolarDir8(8, baitDir8);
                Rounds[index] = new ForsakenRound(
                    index + 1, north, (int[])active.Clone(), towerBySlot,
                    localPositions.Select(position => position.WithPosition(Transform(position.Pos, north))).ToArray(),
                    LocalTowerCenters.Select(position => Transform(position, north)).ToArray(),
                    new[]
                {
                    (byte)(Mod(5 + north, 8) + 1), (byte)(Mod(3 + north, 8) + 1)
                },
                    beforeMarkers, (ForsakenMarker[])markers.Clone(), beforeStacks, (int[])stacks.Clone(),
                    future, bait, index == 7 && future ? Center + new Vector2(0, 5) : bait);
            }

        }

        private static bool MatchesAssignment(ForsakenAssignment assignment, int slot, bool supportFan, int supportStack, int damageStack)
        {
            var stack = slot == supportStack || slot == damageStack;
            var groupA = stack || Partners[slot] == supportStack || Partners[slot] == damageStack;
            var fanGroup = (slot < 4) == supportFan;

            switch (assignment)
            {
                case ForsakenAssignment.Random:
                    return true;
                case ForsakenAssignment.GroupARandom:
                    return groupA;
                case ForsakenAssignment.GroupBRandom:
                    return !groupA;
                case ForsakenAssignment.GroupAFan:
                    return groupA && !stack && fanGroup;
                case ForsakenAssignment.GroupACircle:
                    return groupA && !stack && !fanGroup;
                case ForsakenAssignment.GroupAStackWithFan:
                    return stack && fanGroup;
                case ForsakenAssignment.GroupAStackWithCircle:
                    return stack && !fanGroup;
                case ForsakenAssignment.GroupBFan:
                    return !groupA && fanGroup;
                case ForsakenAssignment.GroupBCircle:
                    return !groupA && !fanGroup;
                default:
                    throw new ArgumentOutOfRangeException(nameof(assignment), "未识别的遗弃末世点名选项。");
            }
        }

        /// <summary>局部坐标的上方为 Boss，左右塔位于下方；返回游戏水平 XY 坐标。</summary>
        internal static Vector2 Transform(Vector2 position, int northDirection)
            => Center + position.RotateDir(-northDirection, 8);

        private static int MarkerOrder(ForsakenMarker marker) => marker == ForsakenMarker.Fan ? 0 : marker == ForsakenMarker.Circle ? 1 : 2;
    }

    /// <summary>以 BABC 开始读条为零点的机制时间轴。</summary>
    internal static class ForsakenTiming
    {
        // 每组包含两轮塔，强制移动前后两轮各有自己的起始时刻。
        private const double TowerPairInterval = 21.027;
        internal static double TowerShow(int index) => (index % 2 == 0 ? 10.047 : 20.072) + TowerPairInterval * (index / 2);
        internal static double TowerHit(int index) => (index % 2 == 0 ? 20.183 : 30.215) + TowerPairInterval * (index / 2);
        internal static double SpellHit(int index) => (index % 2 == 0 ? 20.851 : 30.860) + TowerPairInterval * (index / 2);
        internal static double EndCast(int pair) => 23.140 + 20.928 * pair;

        private const double FirstCleaveSpacing = 0.0447;
        internal static double JumpHit(int pair, int source) => JumpHits[pair, source];
        internal static double CleaveLock(int pair, int source) => pair == 0
            ? 36.079 - FirstCleaveSpacing * source : LaterCleaveLocks[pair - 1, source];
        internal static double CleaveHit(int pair, int source) => pair == 0
            ? 41.0373 - FirstCleaveSpacing * source : LaterCleaveHits[pair - 1, source];

        // 二维数组的来源下标始终为本体、复制体一、复制体二、复制体三。
        private static readonly double[,] JumpHits =
        {
            {
                29.835,
                29.789,
                29.879,
                29.923
            },
            {
                50.713,
                50.891,
                50.757,
                50.757
            },
            {
                71.626,
                71.671,
                71.805,
                71.671
            },
            {
                92.799,
                92.576,
                92.620,
                92.620
            },
        };
        private static readonly double[,] LaterCleaveLocks =
        {
            {
                56.955,
                56.999,
                56.999,
                56.779
            },
            {
                77.862,
                77.682,
                77.907,
                77.907
            },
            {
                99.015,
                98.656,
                98.611,
                98.836
            },
        };
        private static readonly double[,] LaterCleaveHits =
        {
            {
                61.912,
                61.955,
                61.955,
                61.777
            },
            {
                82.852,
                82.674,
                82.897,
                82.897
            },
            {
                103.976,
                103.618,
                103.573,
                103.797
            },
        };

        // 偶数轮跳跃早于踩塔；全队必须先就位，避免跑动中的踩塔者误接近点圆。
        internal static double TowerPositionSnapshot(int index) => index % 2 == 0
            ? TowerHit(index) : Math.Min(TowerHit(index), RowMin(JumpHit, index / 2));
        internal static double TowerArrival(int index) => index > 0 && index % 2 == 0
            ? Math.Min(TowerHit(index), RowMin(CleaveHit, index / 2 - 1))
            : TowerPositionSnapshot(index);
        // 这里只声明机制允许离开和要求到位的时刻，具体何时出发、提前多久到达由实体决定。
        internal static double TowerMovementAvailable(int index) => index == 0 ? 8.7 : index % 2 == 0
            ? RowMax(CleaveLock, index / 2 - 1) + 0.01 : SpellHit(index - 1) + 0.15;
        internal static double GatheringArrival(int pair) => RowMin(CleaveLock, pair);
        internal static double RowMin(Func<int, int, double> time, int pair) => Enumerable.Range(0, 4).Min(source => time(pair, source));
        internal static double RowMax(Func<int, int, double> time, int pair) => Enumerable.Range(0, 4).Max(source => time(pair, source));
    }

    internal enum ForsakenMarker : ushort
    {
        None = 0,
        Stack = 0x2CB,
        Circle = 0x2CC,
        Fan = 0x2CD,
    }

    /// <summary>自己的初始点名限制；其余分配仍从符合机制规则的组合中随机选择。</summary>
    internal enum ForsakenAssignment
    {
        [RandomEnum(GroupARandom, GroupBRandom)]
        Random,
        [RandomEnum(GroupAFan, GroupACircle, GroupAStackWithFan, GroupAStackWithCircle)]
        GroupARandom,
        [RandomEnum(GroupBFan, GroupBCircle)]
        GroupBRandom,
        GroupAFan,
        GroupACircle,
        GroupAStackWithFan,
        GroupAStackWithCircle,
        GroupBFan,
        GroupBCircle,
    }

    /// <summary>一轮塔的头标、层数和固定解法站位；不包含任何原生实体或计时器。</summary>
    internal sealed class ForsakenRound
    {
        internal int Number { get; }
        internal int NorthDirection { get; }
        /// <summary>本轮相对北在场地中的 ACT 朝向；点位范围使用它解释相对角度。</summary>
        internal double NorthHeading => (-NorthDirection).Dir8ToRad();
        internal int[] Soakers { get; }
        internal int[] TowerBySlot { get; }
        /// <summary>实际移动使用的容差范围；角度相对于 NorthHeading，不随中心坐标重复旋转。</summary>
        internal SimPosition[] SafePositions { get; }
        /// <summary>范围的代表落点，仅用于顺位、解法名单与诊断；不作为随机落点缓存。</summary>
        internal Vector2[] Positions { get; }
        internal Vector2[] TowerCenters { get; }
        internal byte[] TowerMapIndices { get; }
        internal ForsakenMarker[] MarkersBefore { get; }
        internal ForsakenMarker[] MarkersAfter { get; }
        internal int[] StacksBefore { get; }
        internal int[] StacksAfter { get; }
        internal bool FutureEnd { get; }
        internal Vector2 BaitPosition { get; }
        internal Vector2 FinalDodgePosition { get; }

        /// <summary>前三次按下一轮塔的相对北集合，最后一次按场地正北；最终前刀单独去背面圆形范围。</summary>
        internal SimPosition GatheringPosition(bool melee, bool finalDodge = false)
        {
            if (Number == 8 && FutureEnd && finalDodge)
                return SimPosition.Ellipse(FinalDodgePosition, 3);

            var heading = Number == 8 || FutureEnd ? π : 0;
            return SimPosition.AnnularSector(P2遗弃末世.Center, melee ? 8 : 9.5f, heading, melee ? 1 : 1.5f, 8.Deg());
        }

        internal ForsakenRound(int number, int northDirection, int[] soakers, int[] towerBySlot,
            SimPosition[] safePositions, Vector2[] towerCenters, byte[] towerMapIndices,
            ForsakenMarker[] markersBefore, ForsakenMarker[] markersAfter, int[] stacksBefore, int[] stacksAfter,
            bool futureEnd, Vector2 baitPosition, Vector2 finalDodgePosition)
        {
            Number = number;
            NorthDirection = northDirection;
            Soakers = soakers;
            TowerBySlot = towerBySlot;
            SafePositions = safePositions;
            Positions = safePositions.Select(position => position.Midpoint(NorthHeading)).ToArray();
            TowerCenters = towerCenters;
            TowerMapIndices = towerMapIndices;
            MarkersBefore = markersBefore;
            MarkersAfter = markersAfter;
            StacksBefore = stacksBefore;
            StacksAfter = stacksAfter;
            FutureEnd = futureEnd;
            BaitPosition = baitPosition;
            FinalDodgePosition = finalDodgePosition;
        }
    }
}
