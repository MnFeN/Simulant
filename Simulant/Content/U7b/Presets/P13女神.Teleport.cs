using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    internal sealed partial class P13女神
    {
        private readonly List<Portal> _portals = new List<Portal>();
        private readonly double[] _warpUntil = new double[8];

        private sealed class Portal
        {
            public int Slot;
            public Vector2 Center;
            public EventObject Object;
        }

        private void ScheduleArrows(SimTimeline timeline)
        {
            var arrows = new (int Dir4, bool Turn, Vector2 Point)[2, 8];
            var sameGroup = SelfArrow == Arrow.Same ? Self / 4 : 1 - Self / 4;
            for (var group = 0; group < 2; group++)
            {
                var directions = Random.Shuffled(0, 1, 2, 3);
                for (var i = 0; i < 4; i++)
                {
                    var slot = group * 4 + i;
                    var dir4 = directions[i];
                    if (group == sameGroup)
                    {
                        var side = dir4 + (Clockwise ? 1 : 3);
                        arrows[0, slot] = (dir4, false, Center + new Vector2(0, -12).RotateDir(side, 4));
                        arrows[1, slot] = (dir4, false, Center + new Vector2(Clockwise ? -6 : 6, -12).RotateDir(side, 4));
                    }
                    else
                    {
                        // 逆时针用小编号箭头放角，顺时针用大编号箭头放角。另一枚在同一边，距角 6 米。
                        var corner = Random.Next(2);
                        var turnDir4 = (dir4 + 3) % 4;
                        var cornerDir4 = Clockwise ? turnDir4 : dir4;
                        var edgeDir4 = Clockwise ? dir4 : turnDir4;
                        var side = cornerDir4 + 2;
                        arrows[corner, slot] = (cornerDir4, Clockwise, Center + new Vector2(Clockwise ? 12 : -12, -12).RotateDir(side, 4));
                        arrows[1 - corner, slot] = (edgeDir4, !Clockwise, Center + new Vector2(Clockwise ? 6 : -6, -12).RotateDir(side, 4));
                    }
                }
            }

            timeline.At(5.68, GiveArrows, "分配传送箭头");
            timeline.At(5.85, () => MoveToArrow(0, 12.25, 12.8), "第一轮放阵");
            timeline.At(12.76, () => DropArrows(0, 0.78), "第一轮唰啦啦传送");
            timeline.At(12.85, () => MoveToArrow(1, 15.25, 15.8), "第二轮放阵");
            timeline.At(15.73, () => DropArrows(1, 0.64), "第二轮唰啦啦传送");

            void GiveArrows()
            {
                // 同向组的两条状态编号相同，靠两个独立来源分别计时。
                var first = Scene.NextDummy(Center);
                var second = Scene.NextDummy(Center);
                foreach (var slot in AllSlots)
                    for (var round = 0; round < 2; round++)
                    {
                        var arrow = arrows[round, slot];
                        var buff = (arrow.Turn ? Statuses.转向箭头 : Statuses.传送箭头)[arrow.Dir4];
                        Scene.Party[slot].SetStatus(buff.Duration(round == 0 ? 7 : 10), source: round == 0 ? first : second);
                    }
            }

            void MoveToArrow(int round, double arrive, double hold)
                => MoveAll(slot => SimPosition.Ellipse(arrows[round, slot].Point, 0.5f),
                    (arrive - 1, arrive), hold, urgent: round == 1, straight: true);

            void DropArrows(int round, double delay)
            {
                var drops = new List<Portal>();
                foreach (var slot in AllSlots)
                {
                    var target = Scene.Party[slot];
                    var hit = Scene.NextDummy(target.JudgementPosition).Execute(Actions.唰啦啦传送, target);
                    Scene.Run(new AreaCheck($"第 {round + 1} 轮唰啦啦传送", hit).RequireSlots(slot).ReportTo(this, slot));
                    drops.Add(new Portal { Slot = slot, Center = hit.Center });
                }
                Scheduler.ScheduleRelativeToNode(delay, () => PlacePortals(round, drops), "按传送判定位置生成法阵");
            }

            void PlacePortals(int round, List<Portal> drops)
            {
                // 半径 2 米的阵相交时两两抵消。同批都不生成，跨批直接移除旧阵，不播放踩阵动画。
                foreach (var drop in drops)
                {
                    var other = _portals.OrderBy(p => Vector2.DistanceSquared(p.Center, drop.Center)).FirstOrDefault();
                    if (other == null || Distance(other.Center, drop.Center) >= 4)
                    {
                        _portals.Add(drop);
                        continue;
                    }

                    _portals.Remove(other);
                    if (other.Object != null)
                        Scene.RemoveEObj(other.Object);
                    var kind = other.Object == null ? "同轮" : "前后两轮";
                    var error = MechanicError.Rule($"第 {round + 1} 轮唰啦啦传送", new[] { other.Slot, drop.Slot },
                        $"{kind}传送阵重叠抵消，阵心相距 {Distance(other.Center, drop.Center):0.###} 米，应至少相隔 4 米。");
                    if (other.Slot == drop.Slot)
                        error.WithAttribution(new[] { drop.Slot });
                    Report(error);
                }

                foreach (var portal in _portals)
                    if (portal.Object == null)
                        SpawnPortal(portal, round, arrows[round, portal.Slot].Dir4);
            }
        }

        private void SpawnPortal(Portal portal, int round, int dir4)
        {
            var index = (ushort)(20 + round * 8 + portal.Slot);
            var center = portal.Center;
            var area = Actions.唰啦啦传送.Area;
            portal.Object = Scene.SpawnEObj(index, 2015267, new Vector3(center, 0), (float)dir4.Dir4ToRad());

            // 放阵者有短暂离开时间，暂按生成后 2 秒启用。混乱前也能踩阵。
            Poll(0.1, CheckEntry, "检查传送阵", firstDelay: 2);

            bool CheckEntry()
            {
                var now = Now;
                if (now >= 33.45 || !_portals.Contains(portal))
                    return false;

                foreach (var member in AllSlots)
                {
                    var actor = Scene.Party[member];
                    if (now < _warpUntil[member] || !area.Contains(actor.Pos, center, 0))
                        continue;

                    _portals.Remove(portal);
                    var bind = Statuses.传送止步;
                    actor.SuspendBehavior(bind.Seconds);
                    actor.ActorControl(ActorControlCategory.GainEffect, bind.Id);
                    actor.SetStatus(bind);

                    // 从阵心沿箭头传送 6 米。远端角色每跳都要在下一跳前解除特殊移动和渲染抑制。
                    actor.Entity.WarpWithAnimation(new Vector3(center + PolarDir4(6, dir4), 0), actor.Heading, 6192);
                    if (member != Self)
                        Scheduler.ScheduleAfter(0.95, () => actor.ActorControl(ActorControlCategory.ReleaseRemoteSpecialMove),
                            "结束远端传送", finishOnMechanicFailure: true);
                    _warpUntil[member] = Now + bind.Seconds;
                    Scene.RemoveEObj(portal.Object, 7, 3.25, "传送阵消失");
                    return false;
                }
                return true;
            }
        }

        private void Confuse(SimActor actor, SimActor source)
        {
            var status = Statuses.混乱;
            actor.SuspendBehavior(status.Seconds);
            Scene.EntityManager.SetMovementLockStatus(actor, status.Id, status.Seconds, 0, source);

            // 混乱者向最近的同伴接近，路径和实际踩阵都按箭头圈判定。
            var start = actor.Pos;
            var nearest = Scene.Snapshot().Alive().Nearest(start, actor);
            if (!nearest.HasValue)
                return;
            var target = nearest.Value.Position;
            var heading = (float)start.HeadingTo(target);
            var direction = Polar(1, heading);
            var distance = Distance(start, target);
            var area = Actions.唰啦啦传送.Area;
            foreach (var portal in _portals)
            {
                var along = Math.Max(0, Math.Min(distance, Vector2.Dot(portal.Center - start, direction)));
                if (area.Contains(start + direction * along, portal.Center, 0))
                    distance = along;
            }

            var duration = distance / 6;
            if (distance > 0)
                SimKnockback.Resolve(Scheduler, new[] { actor }, KnockbackEffect.Directional(heading, distance, duration), ignoreImmunity: true);
        }

        private void CheckPortals()
        {
            if (_portals.Count == 0)
                return;

            var remaining = _portals.Select(portal => portal.Slot).Distinct();
            Report(MechanicError.Rule("唰啦啦传送", remaining, $"混乱结束时仍有 {_portals.Count} 个传送阵未触发，名单为放阵者。"));
        }
    }
}
