using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P1Logic
    {
        private void ScheduleEnd(SimTimeline t)
        {
            t.At(90.85, () => Note("末段：双坦 A 外重合，准备无敌。其余从西经南到东 D3、H1、D1、D2、H2、D4。"), "末段站位");
            t.At(P1Course.FirstRed, () => RedBatch(1), "第一批红标");
            t.At(P1Course.SecondRed, () => RedBatch(2), "第二批红标");
            for (int i = 1; i <= 5; i++)
            {
                int n = i;
                t.At(P1Course.FanTime(n), () => TankFans(n), "最远双扇 " + n);
            }
            t.At(P1Course.FirstSpread, () => Spread(1), "第一批分散");
            t.At(P1Course.SecondSpread, () => Spread(2), "第二批分散");
        }
        private void RedBatch(int batch)
        {
            // 27:0017 is a target icon. No independent 20:7B11 cast was observed.
            ClearMarks();
            Mark(MarkerType.Bind1, 0); Mark(MarkerType.Bind2, 1);
            int index = 0, marked = 0, idle = 3;
            for (int s = 2; s < 8; s++)
            {
                if (plan.Red[s] != batch) { Mark(Numbers[idle++], s); continue; }
                Mark(Numbers[index], s);
                Place(index++,Center);
                Party[s].ActorControl(ActorControlCategory.TargetIcon,0x17u,Party[s].Id);
                marked |= 1 << s;
            }
            Note($"红标 {batch}（攻击 1–3）：{Roles(marked)}。六人保持分散，双坦留在北侧。");
        }
        private void TankFans(int n)
        {
            var p = Sample();
            var far = Enumerable.Range(0,8).Where(Alive).OrderByDescending(i => Vector2.DistanceSquared(p[i], Center)).Take(2).ToArray();
            if (far.Length < 2) { Fail("双坦扇形可选目标不足两人。"); return; }
            if ((1 << far[0] | 1 << far[1]) != 3)
                Fail($"双坦第 {n} 波最远两人应为 MT/ST，实际 {Role(far[0])}/{Role(far[1])}。");
            if (Vector2.Distance(p[0],p[1]) > 2 || Vector2.Distance(p[0],plan.EndPoints[0]) > 3 ||
                Vector2.Distance(p[1],plan.EndPoints[1]) > 3)
                Fail($"双坦第 {n} 波未在 A 外重合。");
            int marked = 0;
            void Resolve(int k)
            {
                int s = far[k];
                int hit = ActiveMask(Cone(p,p[s]-Center,Math.PI/6));
                float heading = Aim(p[s]);
                var source = Place(8+k,Center,heading);
                source.ExecuteActionEffect(0x7B10u, Party[s], heading, hitTargets:Members(hit), packetTargetCapacity:8);
                // Each cone deals damage. Same-frame status applications coalesce in the logs.
                Damage(0x7B10u, hit, source);
                foreach (var a in Members(ActiveMask(hit & ~marked))) a.SetStatus(0xB7D,1.96f,source:source);
                marked |= hit;
                if (hit != 3) Fail($"双坦扇形 {n} 应只覆盖 MT/ST，实际 {Roles(hit)}。");
            }
            Resolve(0);
            double dt = P1Course.FanTime(n,1)-P1Course.FanTime(n);
            if (dt > 0) Scheduler.ScheduleAfter(dt, () => { marked=0; Resolve(1); }, "双坦扇形第二击");
            else Resolve(1);
        }
        private void Spread(int batch)
        {
            var p = Sample();
            int index = 0;
            for (int s = 2; s < 8; s++)
            {
                if (Vector2.Distance(p[s],plan.EndPoints[s]) > 2)
                    Fail($"分散 {batch}：{Role(s)} 未到指定内圈点。");
                if (plan.Red[s] != batch) continue;
                int hit = ActiveMask(Cone(p,p[s]-Center,Math.PI/12));
                var source = helpers[index++];
                source.ExecuteActionEffect(0x7B11u, Party[s], Aim(p[s]), hitTargets:Members(hit), packetTargetCapacity:8);
                Damage(0x7B11u, hit, source, 0xB7D, 9.96f);
                if (hit != (1 << s)) Fail($"红标 {batch} 的 {Role(s)} 扇形重叠：{Roles(hit)}。");
            }
            FormationMarks(true);
        }
    }
}
