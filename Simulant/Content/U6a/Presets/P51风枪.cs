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
    [PhaseSelectionOrder(5.1)]
    internal sealed class P51风枪 : U6aPreset
    {
        internal enum WindSide
        {
            [RandomEnum(Front, Rear)]
            Random, Front, Rear
        }

        internal enum WindMark
        {
            [RandomEnum(Left, Right, Blue, Green, None, None, None, None)]
            Random, Left, Right, Blue, Green, None
        }

        internal enum WindChase
        {
            Random, Lightning, Chase, None
        }

        public override PhaseData Phase => Scene.P5;
        public override string Name => "P5-1 至天之阵：风枪";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2027, 1, 2);
        public override string Description => "两雷按 THD 优先级，面向场中高左低右。"; // todo: 旋风和火圈判定位置和伤害的时间点可能与实战有一定出入
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Direction), "旋风龙方位", Dir4.Random,
                (Dir4.Random, "随机"), 
                (Dir4.North, "北"), 
                (Dir4.East, "东"),
                (Dir4.South, "南"), 
                (Dir4.West, "西")),
            Choice(nameof(SafeSide), "格里诺方位", WindSide.Random,
                (WindSide.Random, "随机"), 
                (WindSide.Front, "旋风龙同侧"), 
                (WindSide.Rear, "旋风龙对侧")),
            Choice(nameof(Mark), "自身风枪点名", WindMark.Random,
                (WindMark.Random, "随机"), 
                (WindMark.Left, "左侧风枪"), 
                (WindMark.Right, "右侧风枪"),
                (WindMark.Blue, "蓝标穿天"), 
                (WindMark.Green, "绿标俯冲"), 
                (WindMark.None, "无标")),
            Choice(nameof(Chase), "自身后续点名", WindChase.Random,
                (WindChase.Random, "随机"), 
                (WindChase.Lightning, "雷翼"),
                (WindChase.Chase, "大圈或喷火"), 
                (WindChase.None, "无点名"))
        };

        private static readonly (uint Start, uint Departure) FormationHp = (4183470, 3995184);
        protected override int HelperCount => 14;

        public Dir4 Direction { get; set; }
        public WindSide SafeSide { get; set; }
        public WindMark Mark { get; set; }
        public WindChase Chase { get; set; }

        private Vector2 _north;
        private Vector2 _east;
        private int _left;
        private int _right;
        private int _blue;
        private int _green;
        private int[] _lightning;
        private int _flare;
        private int _fire;
        private int SafeSign => SafeSide == WindSide.Front ? 1 : -1;

        protected override string FormatFailure(MechanicError error) => TimedFailure(_preset.Name, error);

        protected override void OnStart()
        {
            Scene.PrepareThordanP5(FormationHp.Start, windSpear: true);
            StartP5();
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            BuildMechanic(timeline);
            // 回场后，最后一道核爆仍会结算。
            timeline.At(27.2, Complete, "风枪结束");
            return timeline;
        }

        internal void BuildMechanic(SimTimeline timeline)
        {
            timeline.At(0, 至天之阵.Build(this, Actions.至天之阵风枪, FormationHp));
            timeline.At(4.56, PositionFormation, "风枪就位，双枪和旋风龙出现");
            timeline.At(5.68, MarkLances, "双枪连线与穿天蓝标");
            timeline.At(5.868, () => 旋风冲.Cast(this), "旋风冲");
            timeline.At(6.78, () => Scene.暗鳞黑龙.PlayTimeline(7748), "黑龙出现");
            timeline.At(9.46, ApplyLightning, "雷光链");
            timeline.At(10.90, DeployKnights, "格里诺、沙里贝尔和白龙出现");
            // 每人独立提前 0～0.7 秒向内跑，旋风按各自跑到的位置取点。
            foreach (var slot in AllSlots)
                timeline.At(12.57 - 0.7 * MovementRandom.NextDouble(),
                    () => EvadeTwister(slot), $"{Roles[slot]} 躲旋风起跑");
            timeline.At(11.75, CancelLances, "螺旋枪消线");
            timeline.At(11.892, SkywardLeap, "穿天");
            timeline.At(11.961, () => Lance(Scene.圣骑士伊尼亚斯, _right, "右枪"), "伊尼亚斯螺旋枪");
            timeline.At(11.961, () => Lance(Scene.圣骑士韦尔吉纳, _left, "左枪"), "韦尔吉纳螺旋枪");
            timeline.At(11.962, MarkDive, "双龙俯冲绿标");
            timeline.At(11.99, () => Scene.骑神托尔丹.PlayTimeline(7747), "骑神出现");
            timeline.At(13.65, Spread, "旋风后分散");
            timeline.At(13.86, DismissLances, "三枪离场");
            timeline.At(13.98, MoveVedrfolnir, "维德佛尔尼尔转场");
            timeline.At(14.108, () => Scene.骑神托尔丹.Cast(Actions.阿斯卡隆之仁_揭示起手), "阿斯卡隆之仁·揭示");
            timeline.At(17.85, AimDives, "双龙锁定绿标方位");
            timeline.At(18.17, BeginChases, "圣坛核爆");
            foreach (var slot in AllSlots)
                timeline.At(18.18, () => Cone(slot), $"阿斯卡隆之仁·揭示（{Roles[slot]}）");
            timeline.At(18.234, () => Fire(1), "第 1 次苍天火液");
            timeline.At(18.25, LeaveSpread, "扇形后引导追击，其他人进入无维空间");
            timeline.At(19.054, Dive, "黑白双龙俯冲");
            timeline.At(19.387, () => Fire(2), "第 2 次苍天火液");
            timeline.At(19.679, () => Flare(2), "第 2 次圣坛核爆");
            timeline.At(20.251, () => Scene.圣骑士格里诺.Cast(Actions.无维空间).OnHit(ResolveDonut), "无维空间");
            timeline.At(20.540, () => Fire(3), "第 3 次苍天火液");
            timeline.At(21.186, () => Flare(3), "第 3 次圣坛核爆");
            timeline.At(21.709, () => Fire(4), "第 4 次苍天火液");
            timeline.At(LastFlare, () => Flare(4), "第 4 次圣坛核爆");
            timeline.At(LastFlare, () => Move(_flare, DonutSpot(), 24.8, 27.2), "末次核爆取点后回人群");
            timeline.At(LastFire, () => Fire(5), "第 5 次苍天火液");
            timeline.At(LastFire, () => Move(_fire, DonutSpot(), 24.8, 27.2), "末次火液取点后回人群");
            timeline.At(23.96, () => Scene.维德佛尔尼尔.PlayTimeline(7737), "维德佛尔尼尔离场");
            timeline.At(26.23, Scene.LandThordanP5, "骑神恢复可选中");
        }

        private Vector2 Point(float east, float north) => Center + east * _east + north * _north;

        private void PositionFormation()
        {
            _north = UnitVector(((int)Direction).Dir4ToRad());
            _east = _north.RotateDir(-1, 4);
            // 格里诺和旋风龙同时定位，双枪连线前就能确定月环方向。
            Scene.PositionP5(Scene.维德佛尔尼尔, Point(0, 23));
            Scene.PositionP5(Scene.圣骑士韦尔吉纳, Center + _north.RotateDir(1, 12) * 23);
            Scene.PositionP5(Scene.圣骑士伊尼亚斯, Center + _north.RotateDir(-1, 12) * 23);
            Scene.PositionP5(Scene.维德弗尼尔, Point(23, 0));
            Scene.PositionP5(Scene.暗鳞黑龙, Point(-23, 0));
            Scene.PositionP5(Scene.圣骑士格里诺, Point(0, GrinnauxDistance * SafeSign));
            Scene.PositionP5(Scene.圣骑士沙里贝尔, Point(0, -GrinnauxDistance * SafeSign));
            Scene.PositionP5(Scene.骑神托尔丹, Center);

            Scene.圣骑士伊尼亚斯.PlayTimeline(7747);
            Scene.圣骑士韦尔吉纳.PlayTimeline(7747);
            Scene.维德佛尔尼尔.PlayTimeline(7747);
        }

        private void DeployKnights()
        {
            Scene.圣骑士沙里贝尔.PlayTimeline(7747);
            Scene.圣骑士格里诺.PlayTimeline(7747);
            Scene.维德弗尼尔.PlayTimeline(7748);
        }

        private void MoveVedrfolnir()
        {
            Scene.PositionP5(Scene.维德佛尔尼尔, Point(0, -23));
            Scene.维德佛尔尼尔.PlayTimeline(7747);
        }

        private int[] AliveSlots() => Scene.Snapshot().Alive().Members.Select(member => member.Slot).ToArray();

        // 指定自身点名只占用对应的一个名额，余下的每个名额都从当时可选的队员中等概率抽取。
        private int[] Draw(IEnumerable<int> candidates, int count, int? selfIndex)
        {
            var slots = candidates.ToList();
            var candidate = selfIndex.HasValue && slots.Remove(Self);
            AssignmentRandom.Shuffle(slots, Random);
            if (candidate && selfIndex.Value >= 0)
                slots.Insert(selfIndex.Value, Self);
            return slots.Take(count).ToArray();
        }

        private void MarkLances()
        {
            var selfIndex = Mark == WindMark.Left ? 0 : Mark == WindMark.Right ? 1 : Mark == WindMark.Blue ? 2 : -1;
            var marked = Draw(AliveSlots(), 3, selfIndex);
            _left = marked[0];
            _right = marked[1];
            _blue = marked[2];
            Scene.圣骑士伊尼亚斯.TetherTo(Scene.Party[_right], 5);
            Scene.圣骑士韦尔吉纳.TetherTo(Scene.Party[_left], 5);
            Icon(_blue, 14);

            // 双枪交叉到对侧，蓝标和东侧五人贴近场边，避开宽 16 米的冲锋带。
            FirstSpot(_left, Point(7.5f, -18.5f));
            FirstSpot(_right, Point(-7.5f, -18.5f));
            FirstSpot(_blue, Point(-17.6f, 9.2f));
            var east = AllSlots.Except(marked).ToArray();
            for (var i = 0; i < east.Length; i++)
                FirstSpot(east[i], Center + _east.Rotate((2 - i) * 13.Deg()) * 20);

            void FirstSpot(int slot, Vector2 point)
            {
                // 以旋风冲结算为准，各自提前 0.5～5 秒到位。
                const double hit = 11.868;
                Move(slot, SimPosition.Ellipse(point, 0.25f), (hit - 5, hit - 0.5), 12.57);
            }
        }

        // 排除雷翼后，两组还剩 2～4 人。随机追击必须等实际名单确定后再抽。
        private int? SelfIndex(WindChase option, int count)
            => Chase == WindChase.Random ? (int?)null : Chase == option ? Random.Next(count) : -1;

        private void ApplyLightning()
        {
            _lightning = Draw(AliveSlots(), 2, SelfIndex(WindChase.Lightning, 2));
            Array.Sort(_lightning);
            var action = Actions.雷光链_点名;
            action.HitStatus = Statuses.雷翼.OnExpire(ResolveLightning);
            Scene.暗鳞黑龙.Execute(action, hits: _lightning.Select(slot => Scene.Party[slot]));
        }

        private void ResolveLightning(SimActor holder)
        {
            var center = holder.JudgementPosition;
            var action = Actions.雷光链_到期;
            var hits = Scene.Snapshot().Alive().InArea(action.Area, center, exclude: holder);
            var result = Scene.NextDummy(center, holder.Heading).Execute(action, hits: hits.Select(member => member.Actor));
            foreach (var actor in result.HitActors)
                actor.SetStatus(Statuses.伤害降低.Delay(0.3, 4.0 / 30), source: result.Caster);
            if (hits.Count != 0)
                Fail(MechanicError.Targeted("雷光链", Array.Empty<int>(), hits.Select(member => member.Slot),
                    Scene.Party.IndexOf(holder),
                    "雷翼到期时与其他队员保持 5 米以上距离。"));
        }

        private void EvadeTwister(int slot)
        {
            // 最早起跑时，取点前已跑近 5.4 米。沿半径向内跑 6.5 米，越过自己的旋风后就停。
            var start = Scene.Party[slot].Pos;
            Move(slot, start + 6.5f * Vector2.Normalize(Center - start), 14.1, 17.55, urgent: true);
        }

        private void CancelLances()
        {
            Scene.圣骑士伊尼亚斯.CancelTether();
            Scene.圣骑士韦尔吉纳.CancelTether();
        }

        private void SkywardLeap()
        {
            var target = Scene.Party[_blue];
            var point = target.JudgementPosition;
            Scene.圣骑士波勒克兰.ActorSetPos(new Vector3(point, 0), (float)(point - Center).Heading());
            var hit = Scene.圣骑士波勒克兰.Execute(Actions.穿天_风枪, target, snapshot: Scene.Snapshot().Alive());
            foreach (var actor in hit.HitActors)
                actor.SetStatus(Statuses.物理受伤加重.Duration(3), source: hit.Caster);
            CheckSingle("穿天", _blue, hit, "蓝标半径 24 米内不能有其他人。");
        }

        private void Lance(SimActor knight, int slot, string name)
        {
            var target = Scene.Party[slot];
            var hit = knight.Execute(Actions.螺旋枪, target, snapshot: Scene.Snapshot().Alive());
            knight.ActorSetPos(target.JudgementPosition3D, hit.Heading);
            CheckSingle($"螺旋枪（{name}）", slot, hit, "骑士至连线者的冲锋带左右各宽 8 米，不能打到其他人。");
        }

        private void CheckSingle(string name, int slot, ActionResult result, string reason)
        {
            if (result.Hits.Count != 1 || result.Hits[0].Slot != slot)
                Fail(MechanicError.Targeted(name, new[] { slot }, result.Hits.Select(member => member.Slot), slot, reason));
        }

        private void MarkDive()
        {
            var pool = AliveSlots().Except(new[] { _left, _right, _blue });
            _green = Draw(pool, 1, Mark == WindMark.Green ? 0 : -1)[0];
            Icon(_green, 20);
        }

        private void DismissLances()
        {
            Scene.圣骑士波勒克兰.PlayTimeline(4573);
            Scene.圣骑士伊尼亚斯.PlayTimeline(4573);
            Scene.圣骑士韦尔吉纳.PlayTimeline(4573);
        }

        private void Spread()
        {
            // 以旋风龙为北，西侧三人相隔 45°，东侧四人分站正东两侧 9°、37.5°。
            ConeSpot(_blue, _north.RotateDir(1, 8));
            ConeSpot(_right, -_east);
            ConeSpot(_left, _north.RotateDir(3, 8));
            ConeSpot(_green, -_north * SafeSign);
            var east = AllSlots.Except(new[] { _left, _right, _blue, _green }).ToArray();
            ConeSpot(east[0], _east.RotateDir(5, 48));
            ConeSpot(east[1], _east.RotateDir(1, 40));
            ConeSpot(east[2], _east.RotateDir(-1, 40));
            ConeSpot(east[3], _east.RotateDir(-5, 48));

            void ConeSpot(int slot, Vector2 direction)
                => Move(slot, SimPosition.Ellipse(Center + 14 * direction, 0.25f), (13.65, 17.35), 18.25, straight: true);
        }

        private void AimDives()
        {
            // 两龙共用读条前约 1.2 秒的绿标坐标，读条与伤害时均保持这次朝向。
            var point = Scene.Party[_green].JudgementPosition;
            Scene.暗鳞黑龙.FaceNetwork((float)(point - Scene.暗鳞黑龙.Pos).Heading());
            Scene.维德弗尼尔.FaceNetwork((float)(point - Scene.维德弗尼尔.Pos).Heading());
        }

        private void Dive()
        {
            Scene.暗鳞黑龙.Cast(Actions.漆黑俯冲).OnHit(hit => ReportHits("漆黑俯冲", hit));
            Scene.维德弗尼尔.Cast(Actions.洁白俯冲).OnHit(hit => ReportHits("洁白俯冲", hit));
        }

        private void Cone(int slot)
        {
            var target = Scene.Party[slot];
            if (target.Entity.Hp == 0)
                return;

            var heading = (float)(target.JudgementPosition - Center).Heading();
            var hit = Scene.NextDummy(Center, heading).Execute(Actions.阿斯卡隆之仁_揭示扇形, snapshot: Scene.Snapshot().Alive());
            CheckSingle("阿斯卡隆之仁·揭示", slot, hit, "以场中为顶点，每道 30° 扇形只应命中一人。");
        }

        private void ResolveDonut(ActionResult hit)
        {
            foreach (var actor in hit.HitActors)
                actor.SetStatus(Statuses.伤害降低.Delay(34.0 / 30), source: hit.Caster);
            ReportHits("无维空间", hit);
        }

        // 以旋风龙为北，靠月环一侧的西北或西南分散位距同侧雷位约 6.15 米。
        // 面向场中时，北月环的西侧是右雷，南月环的西侧是左雷。
        private int? BoltInFirstFlare
        {
            get
            {
                if (SafeSign > 0 && _flare == _blue)
                    return _lightning[1];
                if (SafeSign < 0 && _flare == _left)
                    return _lightning[0];
                return null;
            }
        }

        private void BeginChases()
        {
            var marks = new[] { _left, _right, _blue, _green };
            var pool = AliveSlots().Except(_lightning).ToArray();
            var selfIndex = SelfIndex(WindChase.Chase, 1);
            _flare = Draw(pool.Intersect(marks), 1, selfIndex)[0];
            _fire = Draw(pool.Except(marks), 1, selfIndex)[0];
            Scene.圣骑士沙里贝尔.Cast(Actions.圣坛核爆_本体);
            var first = Flare(1);
            if (BoltInFirstFlare is int bolt)
                first.OnHit(_ => Move(bolt, DonutSpot(bolt), 24.8, 27.2));
        }

        private SimCast Flare(int round)
        {
            // 原目标死亡后的换人规则按幸存者随机抽取近似。核爆换人后继续追击新目标。
            if (Scene.Party[_flare].Entity.Hp == 0)
            {
                var alive = AliveSlots();
                _flare = alive[Random.Next(alive.Length)];
            }

            var slot = _flare;
            var position = Scene.Party[slot].JudgementPosition3D;
            return Scene.NextDummy(position, (float)π).CastUntargeted(Actions.圣坛核爆_追击, position)
                .OnHit(hit => ReportHits($"圣坛核爆第 {round} 圈（追击{Roles[slot]}）", hit));
        }

        private void Fire(int round)
        {
            // 火液原目标死亡后，即使上一轮替代者存活也会换点，按每轮重新抽取幸存者近似。
            var snapshot = Scene.Snapshot().Alive();
            var target = Scene.Party[_fire].Entity.Hp == 0
                ? snapshot.Members[Random.Next(snapshot.Members.Count)]
                : snapshot.Get(_fire);
            var position = target.Position;
            // 多人同时被火液命中时，宝宝椅按第一条受击日志识别追击目标。
            snapshot = new PartySnapshot(snapshot.Members.OrderByDescending(member => member.Slot == target.Slot));
            var hit = Scene.维德佛尔尼尔.ExecuteAt(Actions.苍天火液, new Vector3(position, 0), Scene.维德佛尔尼尔.Heading, snapshot);
            Scene.维德佛尔尼尔.FaceNetwork((float)(position - Scene.维德佛尔尼尔.Pos).Heading());
            // 取点后 1.3 秒显示火圈，每个火圈从出现时起有 3 秒安全期。
            EventObject fire = null;
            Scheduler.ScheduleAfter(1.30, Spawn, $"第 {round} 处火液出现");

            void Spawn()
            {
                fire = Scene.SpawnEObj((ushort)(15 + round), ArenaObjects.苍天火液, new Vector3(hit.Center, 0));
                Poll(0.10, Check, $"第 {round} 处火液接触", firstDelay: 3.0);
                Scheduler.ScheduleAfter(12.88, Expire, $"第 {round} 处火液消失");
            }

            void Expire()
            {
                Scene.RemoveEObj(fire);
                fire = null;
            }

            bool Check()
            {
                if (fire == null)
                    return false;

                foreach (var member in Scene.Snapshot().Alive().InArea(hit.Area, hit.Center))
                {
                    if (member.Actor.HasStatus(Statuses.火伤))
                        continue;

                    member.Actor.SetStatus(Statuses.火伤.Duration(30).Delay(0));
                    Report(MechanicError.Boundary($"苍天火液第 {round} 圈的地面残留，获得火伤", member.Slot));
                }
                return true;
            }
        }

        private const double LastFlare = 22.705;
        private const double LastFire = 22.882;

        private const float GrinnauxDistance = 9;
        private const float DonutRadius = 4.5f;

        // 以格里诺为圆心，人群靠场中，两雷在背后。三个半径 1 米的站位区相隔 120°，
        // 最外沿距格里诺 5.5 米，任意两区最近仍相隔约 5.79 米。
        private SimPosition DonutSpot(int? slot = null)
        {
            // 格里诺面向场中，雷 1 逆时针转 120° 到左侧，雷 2 顺时针转到右侧。
            var towardCenter = -_north * SafeSign;
            var dir3 = slot == _lightning[0] ? 1 : slot == _lightning[1] ? -1 : 0;
            return SimPosition.Ellipse(Scene.圣骑士格里诺.Pos + towardCenter.RotateDir(dir3, 3) * DonutRadius, 1);
        }

        private void LeaveSpread()
        {
            var north = _north * SafeSign;
            foreach (var slot in AllSlots)
            {
                if (slot == Self)
                    continue;

                var actor = Scene.Party[slot];
                if (slot == _flare || slot == _fire)
                {
                    // 以无维空间为北，核爆和火液各自向外为横轴正向，共用同一条曲线。
                    var outward = slot == _flare ? -_east : _east;
                    var delta = actor.Pos - Center;
                    var path = ChaseRoute(new Vector2(Vector2.Dot(delta, outward), Vector2.Dot(delta, north)));
                    for (var i = 0; i < path.Length; i++)
                        path[i] = Center + outward * path[i].X + north * path[i].Y;
                    var last = TimelineOrigin + (slot == _flare ? LastFlare : LastFire);
                    actor.MoveForMechanic(path.Last(), path.Take(path.Length - 1).ToArray(), last, last);
                    continue;
                }

                var waitForFlare = slot == BoltInFirstFlare;
                // 途经场中，首圈火液生效前离开分散位。
                var arrive = waitForFlare ? 21.9 : 23;
                actor.MoveForMechanic(waitForFlare ? DonutSpot() : DonutSpot(slot), new[] { Center }, TimelineOrigin + arrive, TimelineOrigin + 27.2, urgent: false);
            }
        }

        /// <summary>以月环为北，横轴指向各自外侧。返回起跑后到末圈停留点的途经点。</summary>
        internal static Vector2[] ChaseRoute(Vector2 start)
        {
            var x = start.X;
            var y = start.Y;
            // 3.3 米只控制两条追击弧线向外展开的幅度，末次取点后都直返人群。
            const float lane = 3.3f;
            var end = new Vector2(0, GrinnauxDistance - DonutRadius);
            var origin = new Vector2(lane, Math.Min(y, end.Y));
            Vector2 a, b, c;
            float width;
            if (x < lane && y < end.Y)
            {
                // 从中线南端起跑时，沿弦的法线向本侧展开，给另一侧追击留出空间。
                var chord = new Vector2(lane, end.Y) - start;
                var normal = new Vector2(chord.Y, -chord.X);
                width = Math.Min(1, Math.Min((lane - x) / lane, (end.Y - y) / 10));
                a = Bend(0.10f, 0.47f);
                b = Bend(0.34f, 0.73f);
                c = Bend(0.57f, 0.56f);

                Vector2 Bend(float along, float across)
                {
                    var p = start + chord * along + normal * across;
                    return Vector2.Lerp(origin, p * (21.5f / Math.Max(21.5f, p.Length())), width);
                }
            }
            else
            {
                // 距场中超过 15.5 米的起点少往南绕。越靠南侧场边，起跑方向越早转向中线。
                var outside = Math.Max(0, start.Length() - 15.5f);
                var inward = outside * Math.Max(0, Math.Min(1, -y / 15));
                var height = Math.Max(-20, Math.Min(16, y - 2.5f + inward / 3));
                var rim = new Vector2((float)Math.Sqrt(21.5 * 21.5 - height * height) - inward, height);
                // 回程在月环南侧收窄，避开绿标脚下半径 8 米的首圈核爆。
                var bottom = new Vector2(lane, -7.2f);
                var bisector = Vector2.Normalize(Vector2.Normalize(rim) + Vector2.Normalize(bottom));
                var radius = 16 - inward;

                // 斜向分散位距中线约 9.9 米，留出站位浮动后仍展开整段弧线，内侧近点按横纵距离收窄。
                width = Math.Max(0, Math.Min(1, Math.Max((x - lane) / (9.5f - lane), (y - GrinnauxDistance) / 6)));
                a = Vector2.Lerp(origin, rim, width);
                b = Vector2.Lerp(origin, bisector * radius, width);
                c = Vector2.Lerp(origin, bottom, width);
                // 窄弧提前向北转，避免在最南端急折。
                c.Y += 12 * width * (1 - width);
            }

            // 用相邻控制点的中点拼接三段二次贝塞尔曲线，末段切线指向人群中心。
            // 常规分散位留出 9.6 米回场，避开半径 8 米的末圈核爆并容纳 1 米站位浮动。
            var tail = c - end;
            var stop = end + tail * (9.6f / Math.Max(12, tail.Length()));
            if (width == 0)
                return new[] { stop };

            const int steps = 8;
            var path = new List<Vector2>(steps * 3);
            var previous = start;
            var ab = (a + b) / 2;
            var bc = (b + c) / 2;
            Append(start, a, ab);
            Append(ab, b, bc);
            Append(bc, c, stop);
            return path.ToArray();

            void Append(Vector2 from, Vector2 control, Vector2 to)
            {
                for (var i = 1; i <= steps; i++)
                {
                    var t = (float)i / steps;
                    var point = Vector2.Lerp(Vector2.Lerp(from, control, t), Vector2.Lerp(control, to, t), t);
                    if (point == previous)
                        continue;

                    path.Add(point);
                    previous = point;
                }
            }
        }
    }
}
