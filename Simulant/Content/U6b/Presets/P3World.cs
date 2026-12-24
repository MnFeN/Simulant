using System;
using System.Linq;
using System.Numerics;
using Simulant.Simulation.Timeline;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class U6b3_屏幕探测Logic
    {
        private readonly bool[] _ownsLine = new bool[8];
        private double _patchUntil;
        private void HelloWorld(SimTimeline t)
        {
            const double w = P3Plan.World;
            t.At(w, () => Boss.Cast(0x7B55u,castTime:4.7f,executeOnFinish:false), "你好，世界");
            t.At(w+4.995, GiveSmells, "初始代码异味");
            t.At(w+P3Plan.FirstPoison, () => {
                var first = _plan.Rounds[0];
                var pos = Positions();
                for (int i = 0; i < 4; i++)
                {
                    int s = first.Slot[i];
                    Party[s].SetStatus(P3Round.Shape(i),21);
                    GivePoison(first,i);
                    if (Enumerable.Range(0,8).Any(j=>s!=j && Vector2.Distance(pos[j],pos[s]) <= P3Round.Contact))
                        Check(P3Plan.Roles[s] + " 开局色毒贴人");
                }
            }, "初始两形两色");
            foreach (var round in _plan.Rounds) ScheduleRound(t,round);
            t.At(w+Math.Max(101.6,P3Plan.LastPoisonHit(3)+.2), () => {
                var home = Enumerable.Range(0,8).Select(i=>P3Plan.Polar(5,i*45)).ToArray();
                Move(home,w+106,w+120);
                Note("回中，准备严重错误。检查上溢抗体。");
            }, "回中");
            t.At(w+105.415, () => Boss.Cast(0x7B64u,castTime:7.7f,executeOnFinish:false), "严重错误读条");
            t.At(w+113.388, () => {
                Boss.ExecuteActionEffect(0x7B64u,Boss,hitTargets:Party,packetTargetCapacity:8);
                string error = _history.Critical();
                if (error == null) Note("严重错误：四轮抗体齐全。"); else Check("严重错误："+error);
                foreach (var a in Party) a.RemoveStatus(0xD67);
            }, "严重错误结算");
            t.At(w+123.587, () => Boss.ExecuteActionEffect(0x7B46u,Boss), "电视前置");
        }
        private void GiveSmells()
        {
            Boss.ExecuteActionEffect(0x7B55u,Boss,hitTargets:Party,packetTargetCapacity:8);
            var first = _plan.Rounds[0];
            for (int i=0;i<8;i++)
            {
                var actor = Party[first.Slot[i]];
                actor.SetStatus(0xD6A,69);
                actor.SetStatus(0xDAF,P3Plan.NearSeconds[i/2]);
                actor.SetStatus(0xD71,P3Plan.FarSeconds[i/2]);
                if (i==4 || i==5) actor.SetStatus(0xDC7,27);
                if (i>=4) continue;
                actor.SetStatus(i<2 ? (ushort)0xD6D : (ushort)0xD6C,3);
                actor.SetStatus(first.Performance(i) ? (ushort)0xD6F : (ushort)0xD6E,3);
            }
            int seat = first.Seat(Self);
            Note("初始"+P3Round.Role(seat)+"，近 "+P3Plan.NearSeconds[seat/2]+" 秒，远 "+P3Plan.FarSeconds[seat/2]+
                " 秒；大圈配"+(_plan.LargePerformance ? "性能" : "下溢")+"塔。");
        }

        private void ScheduleRound(SimTimeline t,P3Round r)
        {
            int n = r.Number;
            double cast = P3Plan.World+P3Plan.TowerCast[n];
            double hit = P3Plan.World+P3Plan.Resolve[n];
            double hold = P3Plan.World+P3Plan.LastPoisonHit(n)+.2;
            double preview = P3Plan.World+(n==0 ? P3Plan.FirstPoison : P3Plan.Resolve[n-1]+0.05);
            string prefix = "第"+(n+1)+"轮 ";
            var broken = new bool[2];
            t.At(preview, () => Lines(r,false),prefix+"预备线");
            t.At(cast, () => {
                int seat = r.Seat(Self);
                string color = r.Performance(seat) ? "性能" : "下溢";
                string task = seat < 4 ? "踩"+color+"塔" : r.Last ? "三人分摊" : "接"+color+"毒";
                Note(prefix+P3Round.Role(seat)+"，"+task+At(r.Resolve[Self])+
                    (r.Last ? "；先近后远，末轮不传毒。" : "；先远后近，结算后贴合再离开。"));
                Move(r.Resolve,hit-2,hit+0.1,avoidPoison:true);
                Boss.Cast(0x7B6Fu,castTime:8.7f,executeOnFinish:false);
                for (int i=0;i<4;i++) Source(i,r.Tower[i]).Cast(r.TowerId(i),castTime:9.7f,executeOnFinish:false);
            },prefix+"潜在错误与四座双色塔");
            t.At(hit-1.18, () => Lines(r,true),prefix+"激活近远线");
            t.At(cast+8.98, () => Boss.ExecuteActionEffect(0x7B6Fu,Boss),prefix+"潜在错误结算");
            t.At(hit, () => ResolveRound(r,prefix),prefix+"踩塔与圈");
            t.At(hit+0.15, () => {
                if (r.Last) return;
                Note(prefix+"贴合交毒"+At(r.Touch[Self]));
                Move(r.Touch,hit+2.05,hit+2.48,s=>r.Seat(s)==4 || r.Seat(s)==5);
            },prefix+"近线接大圈毒");
            t.At(hit+1.05, () => {
                if (!r.Last) Move(r.Touch,hit+2.05,hit+2.48,s=>r.Seat(s)>=6);
            },prefix+"远线等刻印结束再接分摊毒");
            // 逐帧窗口采样断线；接毒允许先到先传，不将一次晚到硬编码为成功。
            var passed = new bool[4];
            bool wrong = false;
            t.Repeat(hit-1.12,0.08,84, tick => {
                var pos = Positions();
                double now = Scheduler.ElapsedSeconds-_start;
                for (int j=0;j<2;j++)
                {
                    if (broken[j] || !r.Breaks(pos,j==0)) continue;
                    broken[j] = true;
                    if (now<_patchUntil || (now<hit+0.96 && !(r.Last && j==0 && now<=hit-0.96)))
                        Check(prefix+"补丁与其他结算相距不足 0.96 秒");
                    if (!broken[1-j] && (j==0)!=r.Last) Check(prefix+"近远断线顺序错误");
                    _patchUntil = now+0.96;
                    Patch(r,j);
                }
                if (r.Last || now < hit+0.08 || now > hit+P3Plan.ContactEnd+.001) return;
                for (int i=0;i<4;i++)
                {
                    int src = r.Slot[i], dst = r.Slot[i+4];
                    if (!wrong && Enumerable.Range(0,8).Any(s=>s!=src && s!=dst && Vector2.Distance(pos[src],pos[s])<=P3Round.Contact))
                    { wrong=true; Check(prefix+"交毒时误碰"); }
                    if (passed[i] || !_history.TryTransfer(r,pos,i)) continue;
                    passed[i] = true;
                    GivePoison(_plan.Rounds[n+1],i);
                }
            },prefix+"断线与接触");
            t.At(hit+2.5, () => {
                Note(prefix+"离开毒点，断线"+At(r.Exit[Self]));
                Move(r.Exit,hit+5.05,hold,avoidPoison:true);
            },prefix+"离开毒点");
            // 不为迟到者补毒；保留原 AI 离开时间，移动中仍按实际距离采样。
            if (!r.Last) t.At(hit+P3Plan.ContactEnd+.04, () => {
                if (passed.Any(ok=>!ok)) Check(prefix+"交毒缺失："+
                    string.Join("、",Enumerable.Range(0,4).Where(i=>!passed[i]).Select(i=>P3Plan.Roles[r.Slot[i+4]])));
            },prefix+"核对接毒");
            t.At(P3Plan.World+P3Plan.PatchCheck[n], () => {
                if (broken.Any(b=>!b)) Check(prefix+"补丁未在窗口内解除");
                var pos = Positions();
                if (!r.Breaks(pos,true) || !r.Breaks(pos,false)) Check(prefix+"仍有补丁线未解除");
                for (int j=0;j<2;j++) DropLine(r.Slot[4+2*j]);
            },prefix+"补丁收线");
        }
        private void Lines(P3Round r,bool active)
        {
            for (int j=0;j<2;j++)
            {
                int a = r.Slot[4+2*j], b = r.Slot[5+2*j];
                if (active)
                {
                    DropLine(a);
                    foreach (int s in new[]{a,b})
                    {
                        Party[s].RemoveStatus(j==0 ? (ushort)0xDAF : (ushort)0xD71);
                        Party[s].SetStatus((ushort)(0xDC9+j),10);
                    }
                }
                Party[a].TetherTo(Party[b],(uint)((active ? 0xE0 : 0xC8)+j));
                _ownsLine[a] = true;
            }
        }
        private void DropLine(int s)
        {
            if (!_ownsLine[s]) return;
            if (Party[s].IsActive) Party[s].CancelTether();
            _ownsLine[s] = false;
        }
        private void Patch(P3Round r,int j)
        {
            DropLine(r.Slot[4+2*j]);
            for (int i=0;i<2;i++)
            {
                var a = Party[r.Slot[4+2*j+i]];
                a.RemoveStatus((ushort)(0xDC9+j));
                Source(4+i,a.Pos-Center).ExecuteActionEffect(0x7B63u,a,hitTargets:Party,packetTargetCapacity:8);
            }
            foreach (var a in Party) { a.SetStatus(0xDBC,0.96f,2); a.SetStatus(0x9E2,0.96f,2); }
        }
        private void ResolveRound(P3Round r,string prefix)
        {
            var pos = Positions();
            string error = r.CheckResolve(pos);
            if (error != null) Check(prefix+error);
            _history.Resolve(r,pos);
            for (int i=0;i<4;i++)
            {
                int owner = r.Slot[i];
                var actor = Party[owner];
                var inTower = Party.Where((a,s)=>r.InTower(i,pos[s])).ToArray();
                _actors[i].ExecuteActionEffectAt(r.TowerId(i),new Vector3(Center+r.Tower[i],0),0,
                    hitTargets:inTower,packetTargetCapacity:8);
                if (_history.Latent[owner]) actor.SetStatus(r.Latent(i),10);
                var targets = Party.Where((a,s)=>r.InShape(i,pos,s)).ToArray();
                Source(4+i,pos[owner]).ExecuteActionEffect(i<2 ? 0x7B57u : 0x7B56u,actor,hitTargets:targets,packetTargetCapacity:8);
                actor.RemoveStatus(P3Round.Shape(i));
                if (i<2 ? _history.Overflow[owner] : _history.Synchronized[owner]) actor.SetStatus(P3Round.Repair(i),0);
                if (i>=2) foreach (var a in targets)
                {
                    a.RemoveStatus(0xD6A);
                    if (r.Last && a!=actor) a.RemoveStatus(0xD66);
                }
                int dst = r.Slot[i+4];
                if (!r.Last && _history.Shape[dst]) Party[dst].SetStatus(P3Round.Shape(i),21);
                if (r.Number == 0 && _history.Shape[dst]) Party[dst].RemoveStatus(0xDC7);
            }
        }
        // 当前轮接毒者正是下一轮同序号的塔担当；每份毒从实际获得时刻独立计时。
        private void GivePoison(P3Round r,int seat)
        {
            int slot = r.Slot[seat];
            var actor = Party[slot];
            string label = "第"+(r.Number+1)+"轮 "+P3Plan.Roles[slot];
            actor.SetStatus(r.Poison(seat),P3Round.PoisonDuration);
            double gained = Scheduler.ElapsedSeconds;
            // 色毒由运行时按 27 秒自然移除；日志中同一人此时获得抗体，随后才发生伤害。
            Scheduler.Schedule(gained+P3Round.AntibodyDelay, () => {
                if (_history.Expire(r,seat)) actor.SetStatus(r.Antibody(seat),0);
                else Check(label+" 塔毒未正确解除");
            },label+" 色毒抗体");
            Scheduler.Schedule(gained+P3Round.PoisonHitDelay, () => {
                var pos = Positions();
                var hits = Enumerable.Range(0,8).Where(j=>r.InPoison(seat,pos,j)).ToArray();
                Source(seat,pos[slot]).ExecuteActionEffect(r.Performance(seat) ? 0x7B5Bu : 0x7B5Au,actor,
                    hitTargets:hits.Select(j=>Party[j]),packetTargetCapacity:8);
                actor.RemoveStatus(r.Latent(seat));
                if (hits.Length>1) Check(label+" 色毒爆炸波及 "+string.Join("、",
                    hits.Where(j=>j!=slot).Select(j=>P3Plan.Roles[j])));
            },label+" 色毒爆炸");
        }
        protected override void OnStop()
        {
            ClearMarks();
            if (Party.Count == 8) for (int i=0;i<8;i++) DropLine(i);
        }
    }
}
