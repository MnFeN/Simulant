using Simulant.Core;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P1Logic
    {
        private readonly int[] holders = { -1, -1 };
        private readonly double[] nextTransfer = new double[2];
        private readonly bool[,] touching = new bool[2,8];
        private const float TowerRadius = 3, ShockRadius = 15;
        private Vector2[] Sample()
        {
            var p = new Vector2[8];
            for (int i = 0; i < 8; i++) p[i] = Party[i].JudgementPosition;
            return p;
        }
        private static int Inside(Vector2[] p, Func<Vector2,bool> contains)
        {
            int mask = 0;
            for (int i = 0; i < 8; i++) if (contains(p[i])) mask |= 1 << i;
            return mask;
        }
        private static int Circle(Vector2[] p, Vector2 center, float radius)
            => Inside(p, v => Vector2.DistanceSquared(v, center) <= radius * radius);
        private bool Alive(int i) => Party[i].IsActive && Party[i].Entity.HP > 0;
        private int ActiveMask(int mask)
        {
            for (int i = 0; i < 8; i++) if ((mask & (1 << i)) != 0 && !Alive(i)) mask &= ~(1 << i);
            return mask;
        }
        // One call per real attack, never one call per target or a second call for a status.
        private void Damage(uint id, int mask, SimActor source, ushort status = 0, float duration = 0)
        {
            var slots = new List<int>(8);
            for (int i = 0; i < 8; i++) if ((mask & (1 << i)) != 0) slots.Add(i);
            if (slots.Count == 0) return;
            _battle.Hit(id, slots);
            if (status != 0)
                foreach (var i in slots)
                    if (Alive(i)) Party[i].SetStatus(status, duration, (ushort)(status == 0x9E6 ? 1 : 0), source);
        }
        private IEnumerable<SimActor> Members(int mask)
        {
            for (int i = 0; i < 8; i++) if ((mask & (1 << i)) != 0) yield return Party[i];
        }
        private static string Roles(int mask)
        {
            if (mask == 0) return "无人";
            var names = new List<string>();
            for (int i = 0; i < 8; i++) if ((mask & (1 << i)) != 0) names.Add(Role(i));
            return string.Join("/", names);
        }
        private void ScheduleLoop(SimTimeline t)
        {
            for (int round = 1; round <= 4; round++)
            {
                int n = round;
                double show = P1Course.ShowTime(n);
                t.At(n == 1 ? 10.03 : show, () =>
                {
                    for (int k = 0; k < 2; k++)
                    {
                        Place(10 + k, Center);
                        nextTransfer[k] = 0;
                        for (int s=0; s<8; s++) touching[k,s] = false;
                        SetHolder(k, plan.Loop.Pairs.Slot(n, k == 0));
                    }
                }, "循环亮线");
                t.At(show, () => ShowTowers(n), "循环塔 " + n);
                // The last returning player can still cross the middle on the first movement tick.
                // Allow the tower pair to leave the waiting ring before enabling pickup.
                double open = show + 3.55;
                int polls = (int)Math.Ceiling((P1Course.LineTime(n) - open) / .05 - 1e-6);
                t.Repeat(open, .05, polls, _ => Intercept(n), "接线检测");
                t.At(P1Course.TowerTime(n), () => Towers(n), "踩塔 " + n);
                t.At(P1Course.LineTime(n), () => BossEffect(n == 4 ? 0x7B09u : 0x7B08u), "循环程序波次 " + n);
                t.At(P1Course.LineTime(n), () => Lines(n), "冲击波 " + n);
            }
        }
        private void ShowTowers(int n)
        {
            var loop = plan.Loop;
            bool high = loop.Pairs.High(Self);
            string duty;
            switch (loop.Duty(n, Self))
            {
                case P1Duty.Tower: duty = "先踩 " + P1Loop.Marks[loop.Direction(n,true,high)] + " 偏移塔"; break;
                case P1Duty.Line: duty = "等塔出发，过场中接线后去 " + P1Loop.Marks[loop.Direction(n,false,high)] + " 外侧"; break;
                default: duty = "内侧待机，避开场心接线点"; break;
            }
            Note($"循环 {n}：{duty}。");
            int next = 24;
            for (int k = 0; k < 2; k++)
            {
                var pos = loop.Tower(n, k == 0);
                Place(8+k, pos);
                // P1's 7B04 is instant: it cannot supply a persistent tower preview.
                try
                {
                    const int eventStart = 449; // EntitySpawner.EventObjectSlotStart
                    while (next < 40 && _host.EntityRegistry.Get((ushort)(eventStart+next)) != null) next++;
                    if (next >= 40 || towers[k] != null) throw new InvalidOperationException("场地对象槽已占用");
                    towers[k] = EntityManager.SpawnEObj((ushort)next++, 0x1EB83Cu, V(pos));
                    if (towers[k] == null) throw new InvalidOperationException("未生成塔");
                }
                catch (Exception ex) { Note("塔对象不可用，保留辅助圆：" + ex.Message); }
                try
                {
                    VfxManager.ShowOmen("general_1bf", V(pos), 0, new Vector3(TowerRadius,TowerRadius,1),
                        P1Course.TowerTime(n)-P1Course.ShowTime(n), this, new Vector4(1,.84f,.18f,.55f));
                }
                catch (Exception ex) { Note("塔辅助圆不可用：" + ex.Message); }
            }
        }
        private void ClearTowers()
        {
            for (int k = 0; k < 2; k++)
            {
                if (towers[k] == null) continue;
                try { EntityManager.Delete(towers[k]); towers[k] = null; }
                catch (Exception ex) { _host.LogWarning("[P1] 回收塔失败：" + ex.Message); }
            }
            try { VfxManager.Remove(this); }
            catch (Exception ex) { _host.LogWarning("[P1] 回收辅助圆失败：" + ex.Message); }
        }
        private void SetHolder(int k, int slot)
        {
            int old = holders[k];
            if (old == slot) return;
            if (old >= 0 && Party[old].IsActive) Party[old].CancelTether(0, 0x59);
            var marker = k == 0 ? MarkerType.Bind1 : MarkerType.Bind2;
            if (old >= 0)
            {
                Unmark(marker);
                Mark(PairSign(plan.Loop.Pairs, old), old);
            }
            holders[k] = -1;
            if (slot < 0) return;
            Party[slot].TetherTo(anchor, 0x59);
            holders[k] = slot;
            Unmark(PairSign(plan.Loop.Pairs, slot));
            Mark(marker, slot);
            if (old == Self) Note("线已转给 " + Role(slot) + "。");
            if (slot == Self) Note(old < 0 ? "起线在你身上，等接线人穿线。" : "你已接线，按本轮分工外拉或交回。");
        }
        private void ReleaseLines()
        {
            for (int k = 0; k < 2; k++)
                try { SetHolder(k, -1); }
                catch (Exception ex) { _host.LogWarning("[P1] 收线失败：" + ex.Message); }
        }
        private void Intercept(int n)
        {
            // Use live endpoints for interception, judgement snapshots only for the hit.
            var p = new Vector2[8];
            for (int i=0; i<8; i++) p[i] = Party[i].Pos;
            Vector2 source = anchor.Pos;
            double now = Scheduler.ElapsedSeconds;
            int unavailable = (1 << holders[0]) | (1 << holders[1]);
            for (int k=0; k<2; k++)
            {
                int wanted = plan.Loop.Pairs.Slot(P1Pairs.Opposite(n), k == 0);
                int other = plan.Loop.Pairs.Slot(P1Pairs.Opposite(n), k != 0);
                Vector2 ray = p[holders[k]] - source;
                float length = ray.Length();
                if (length > .01f) ray /= length;
                int pick = -1;
                float best = float.MaxValue;
                for (int i=0; i<8; i++)
                {
                    Vector2 v = p[i] - source;
                    float along = Vector2.Dot(v, ray), lateral = (v-ray*along).Length();
                    bool center = v.Length() <= 1.05f;
                    bool onLine = along >= 3 && along < length-.50f && lateral <= .85f;
                    bool entered = !touching[k,i] && (center || onLine);
                    touching[k,i] = center || onLine;
                    if (!entered || now < nextTransfer[k] || (unavailable & (1<<i)) != 0 || !Alive(i)) continue;
                    // At the common origin the two strands coincide. Resolve this ambiguity only there.
                    if (center && i == other) continue;
                    float score = center ? (i == wanted ? -2 : -1) : lateral;
                    if (score < best) { best = score; pick = i; }
                }
                if (pick < 0) continue;
                SetHolder(k,pick);
                unavailable |= 1 << pick;
                nextTransfer[k] = now + .25;
            }
        }
        private void Towers(int n)
        {
            var p = Sample();
            for (int k = 0; k < 2; k++)
            {
                int slot = plan.Loop.Pairs.Slot(n, k == 0);
                Vector2 tower = plan.Loop.Tower(n, k == 0);
                int hit = ActiveMask(Circle(p, tower, TowerRadius));
                helpers[8+k].ExecuteActionEffectAt(0x7B04u, V(tower), 0, hitTargets:Members(hit), packetTargetCapacity:8);
                Damage(0x7B04u, hit, helpers[8+k], 0x9E6, 10.96f);
                if ((hit & (1 << slot)) != 0 && Party[slot].IsActive)
                {
                    Party[slot].RemoveStatus(0xD80, anchor);
                    ClearNumber(slot,n);
                }
                if (hit != (1 << slot)) Fail($"循环 {n} 塔应由 {Role(slot)} 单踩，实际：{Roles(hit)}。");
            }
            ClearTowers();
        }
        private void Lines(int n)
        {
            Intercept(n);
            var p = Sample();
            for (int k = 0; k < 2; k++)
            {
                int slot = plan.Loop.Pairs.Slot(P1Pairs.Opposite(n), k == 0), owner = holders[k];
                int hit = ActiveMask(Circle(p, p[owner], ShockRadius));
                var source = Place(10+k,anchor.Pos,Aim(p[owner]));
                source.ExecuteActionEffect(0x7B0Au,Party[owner],Aim(p[owner]),hitTargets:Members(hit),packetTargetCapacity:8);
                Damage(0x7B0Au, hit, source, 0x9E6, 10.96f);
                Scheduler.ScheduleAfter(.63, () =>
                {
                    foreach (var member in Members(ActiveMask(hit))) member.SetStatus(0xD49, 9, source:source);
                }, "接线后最大体力降低");
                if (owner != slot) Fail($"循环 {n} 线应由 {Role(slot)} 过中接取，实际：{Role(owner)}。");
                else if (Vector2.Distance(p[slot], plan.Loop.Line(n, k == 0)) > 3)
                    Fail($"循环 {n} 线：{Role(slot)} 未到指定无塔外侧。");
                if (hit != (1 << owner)) Fail($"循环 {n} 冲击波重叠：{Roles(hit)}。");
            }
            ReleaseLines();
        }
    }
}
