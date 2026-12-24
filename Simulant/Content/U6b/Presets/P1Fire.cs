using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Timeline;
using System;
using System.Numerics;
using Fire = Simulant.Content.U6b.Presets.P1FireRoute;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P1Logic
    {
        private const float YellowRadius = 5, MissileRadius = 8, StackHalfWidth = 3;
        private const double StackWarning = 2.5;
        private readonly Vector2[,] yellow = new Vector2[10,8];
        private static int YellowSource(int n, int slot)
        {
            int index = (n-1)%2 * 8 + slot;
            return index < 4 ? 4 + index : 8 + index; // leave helpers 8..11 to missiles and shares
        }
        private static int FrontSource(int n, int side) => (n-1)%2 * 2 + side;
        private static uint FrontAction(int round) => round == 1 ? 0x7B0Du : 0x7E70u;
        private static int Cone(Vector2[] p, Vector2 direction, double halfAngle)
        {
            if (direction.LengthSquared() < .0001f) return 255;
            Vector2 unit = Vector2.Normalize(direction);
            double cos = Math.Cos(halfAngle);
            return Inside(p, pos =>
            {
                var delta = pos - Center;
                return Vector2.Dot(delta, unit) >= delta.Length() * cos;
            });
        }
        private void ScheduleFire(SimTimeline t)
        {
            for (int i = 1; i <= Fire.FireRounds; i++)
            {
                int n = i;
                double hit = Fire.FireTime(n);
                t.At(Fire.FirstCastSeconds + (n-1)*Fire.CastInterval, () => Fronts(n, false), "双向火预告 " + n);
                t.At(hit, () => Fronts(n, true), "双向火 " + n);
            }
            for (int i = 1; i <= 10; i++)
            {
                int n = i;
                t.At(P1Course.SnapshotTime(n), () => Snapshot(n), "黄圈快照 " + n);
                t.At(P1Course.DropTime(n), () => Drop(n), "黄圈落点 " + n);
            }
            for (int i = 1; i <= 4; i++)
            {
                int n = i;
                // Each bait must come through the inner lane before placing its outside missile.
                double lead = plan.Fire[plan.FirePairs.Slot(n,true)].LeadSeconds;
                t.At(lead, () => CheckEntry(n), "检查内侧前出 " + n);
                t.At(Fire.ResolveTime(n) - StackWarning, () => WarnShare(n), "分摊预告 " + n);
                t.At(Fire.MarkSeconds + Fire.Countdown(n), () =>
                {
                    ClearNumber(plan.FirePairs.Slot(n,true),n);
                    ClearNumber(plan.FirePairs.Slot(n,false),n);
                }, "导弹号码结束 " + n);
                t.At(Fire.ResolveTime(n), () => ResolveFire(n), "导弹及分摊 " + n);
            }
            t.At(Fire.FireTime(2), () => Note("一号从内侧前出，外放后跟转归队。"), "首轮出发");
        }
        private void Fronts(int n, bool resolve)
        {
            var directions = Fire.OpposedFireFronts(Vector2.Zero, plan.Fire[0].StartRadians,
                plan.Clockwise, (n-1)*Fire.CastInterval, 1);
            var p = resolve ? Sample() : null;
            for (int k = 0; k < 2; k++)
            {
                int index = FrontSource(n,k);
                float heading = Aim(Center + directions[k]);
                if (!resolve)
                {
                    Place(index, Center, heading).Cast(FrontAction(n), omenHeading:heading,
                        castTime:3.7f, executeOnFinish:false);
                    continue;
                }
                int hit = ActiveMask(Cone(p, directions[k], Math.PI / 4));
                helpers[index].ExecuteActionEffectAt(FrontAction(n), V(Center), heading,
                    hitTargets:Members(hit), packetTargetCapacity:8);
                Damage(FrontAction(n), hit, helpers[index]);
                if (hit != 0) Fail($"双向火 {n} 扫中 {Roles(hit)}，跟随旋向。");
            }
        }
        private void CheckEntry(int n)
        {
            var p = Sample();
            for (int k = 0; k < 2; k++)
            {
                int slot = plan.FirePairs.Slot(n, k == 0);
                Vector2 expected = P1Path.At(plan,slot,plan.Fire[slot].LeadSeconds);
                if (Vector2.Distance(expected, p[slot]) > 2.5f)
                    Fail($"导弹 {n}：{Role(slot)} 未从本侧内圈前出。");
            }
        }
        private void Snapshot(int n)
        {
            var p = Sample();
            for (int k = 0; k < 8; k++)
            {
                Vector2 at = yellow[n-1,k] = p[k];
                Place(YellowSource(n,k),at).Cast(0x7B0Cu, omenPosition:V(at), castTime:2.7f, executeOnFinish:false);
            }
        }
        private void Drop(int n)
        {
            var p = Sample();
            for (int k = 0; k < 8; k++)
            {
                Vector2 at = yellow[n-1,k];
                int hit = ActiveMask(Circle(p, at, YellowRadius));
                var source = helpers[YellowSource(n,k)];
                source.ExecuteActionEffectAt(0x7B0Cu, V(at), 0,
                    hitTargets:Members(hit), packetTargetCapacity:8);
                Damage(0x7B0Cu, hit, source);
                if (hit != 0) Fail($"黄圈 {n} 命中 {Roles(hit)}，避开已锁定的落点。");
            }
        }
        private void WarnShare(int n)
        {
            ClearMarks();
            for (int k = 0; k < 2; k++)
            {
                int missile = plan.FirePairs.Slot(n, k == 0);
                int target = plan.FirePairs.Slot(P1Pairs.Opposite(n), k == 0);
                Mark(k == 0 ? MarkerType.Attack1 : MarkerType.Attack2, missile);
                Mark(k == 0 ? MarkerType.Bind1 : MarkerType.Bind2, target);
                // The four non-targets are still participating in the two line stacks.
                int next = k == 0 ? 2 : 4;
                for (int j = 1; j <= 4; j++)
                    if (j != n && j != P1Pairs.Opposite(n)) Mark(Numbers[next++], plan.FirePairs.Slot(j, k == 0));
                // Markers are practice guidance; 7B0E/7B0F have no independent 20: cast.
                Place(8+k,Center);
                Place(10+k,Center,Aim(Party[target].Pos));
            }
            var r = plan.Fire[Self];
            string duty = r.Number == n ? "攻击1/2：外放导弹" : r.SplitNumber == n ? "锁链标：引导直线三人分摊" :
                "攻击3–6：陪同 " + Role(plan.FirePairs.Slot(P1Pairs.Opposite(n), r.IsHigh)) + " 分摊";
            Note($"第 {n} 轮，2.5 秒后：{duty}。先结算再出发。");
        }
        private void ResolveFire(int n)
        {
            var p = Sample();
            for (int k = 0; k < 2; k++)
            {
                int missile = plan.FirePairs.Slot(n, k == 0);
                int target = plan.FirePairs.Slot(P1Pairs.Opposite(n), k == 0);
                int splash = ActiveMask(Circle(p, p[missile], MissileRadius));
                helpers[8+k].ExecuteActionEffect(0x7B0Eu, Party[missile], hitTargets:Members(splash), packetTargetCapacity:8);
                Damage(0x7B0Eu, splash, helpers[8+k], 0xB7D, 1.96f);
                Vector2 expected = P1Path.At(plan,missile,Fire.ResolveTime(n));
                if (splash != (1 << missile) || Vector2.Distance(p[missile],expected) > 3 ||
                    Vector2.Distance(p[missile],Center) < 11)
                    Fail($"导弹 {n} 需 {Role(missile)} 在前方外侧单吃，实际命中 {Roles(splash)}。");
                Vector2 ray = p[target] - Center;
                var dir = ray.LengthSquared() < .0001f ? Vector2.Zero : Vector2.Normalize(ray);
                int hit = Inside(p, pos =>
                {
                    Vector2 v = pos - Center;
                    float d = Vector2.Dot(v,dir);
                    return d >= 0 && d <= 40 && (v - dir * d).Length() <= StackHalfWidth;
                });
                hit = ActiveMask(hit);
                int needed = 0;
                for (int j = 1; j <= 4; j++) if (j != n) needed |= 1 << plan.FirePairs.Slot(j,k==0);
                helpers[10+k].ExecuteActionEffect(0x7B0Fu, Party[target], Aim(p[target]),
                    hitTargets:Members(hit), packetTargetCapacity:8);
                Damage(0x7B0Fu, hit, helpers[10+k], 0xB7D, 1.96f);
                if (hit != needed || Vector2.Distance(p[target],P1Path.At(plan,target,Fire.ResolveTime(n))) > 3)
                    Fail($"直线分摊 {n} 应为 {Roles(needed)}，实际 {Roles(hit)}。");
            }
            PairMarks(plan.FirePairs, false);
            if (n < 4) Note($"第 {n} 轮已结算，{n+1} 号内侧前出，其余跟转。");
        }
    }
}
