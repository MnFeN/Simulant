using Simulant.Core.Entity;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    // Only the two opt-in presets create a battle. Schedule everything on the encounter clock;
    // a fresh object per pull owns the windows, absorbs and one-shot boss transitions.
    internal sealed class RaidBattle
    {
        internal const uint P1Max=8557964, P2Max=4314620;
        internal readonly int Sample;
        internal bool Cleared { get; private set; }
        internal bool Failed { get; private set; }
        internal int Prevented { get; private set; }
        internal long Absorbed, Effective, Overheal, PlayerDamage, TeamDamage;
        private readonly int phase, self;
        private readonly bool immortal;
        private readonly SimActor[] party, bosses;
        private readonly SimEntityManager manager;
        private readonly SimScheduler clock;
        private readonly Action<string> note;
        private readonly Action complete;
        private readonly double origin;
        private readonly uint initialHp;
        private volatile bool stopped;
        private readonly double[] frail=new double[8], vulnerable=new double[8], doom=new double[8];
        private readonly int[] lastAuto=new int[8];
        // Additional HP from WAR Thrill (28) is held locally. Never rewrite the attached player's MaxHP.
        private readonly int[] extraHp=new int[8];
        private readonly double[] extraEnd=new double[8];
        private readonly HashSet<uint> warned = new HashSet<uint>();
        private readonly List<Window> windows = new List<Window>();
        private sealed class Window
        {
            internal int Slot, Source, Amount;
            internal uint Id;
            internal string Kind;
            internal double Until;
        }
        private double Now => clock.ElapsedSeconds-origin;
        private bool Live(int i) => i>=0 && i<8 && party[i].IsActive && party[i].Entity.HP!=0;
        private bool Active => !stopped && !Failed && !Cleared;
        private static readonly string[] Roles={"MT","ST","H1","H2","D1","D2","D3","D4"};
        private int Scale(int slot,int amount) => Math.Max(0,(int)Math.Round(amount*(double)party[slot].Entity.MaxHP/RaidRecords.Caps[Sample][slot]));
        internal RaidBattle(int p,int sample,int manual,bool protect,List<SimActor> members,SimActor[] enemies,
            SimEntityManager entities,SimScheduler scheduler,double zero,Action<string> log,Action clear)
        {
            phase=p; Sample=sample; self=manual; immortal=protect; party=members.ToArray(); bosses=enemies;
            manager=entities; clock=scheduler; origin=zero; note=log; complete=clear;
            if (party.Length!=8||bosses.Length!=phase||self<0||self>=8) throw new InvalidOperationException("P1/P2 队伍未就绪");
            initialHp=party[self].Entity.HP;
            for(int i=0;i<8;i++) { frail[i]=vulnerable[i]=doom[i]=double.NegativeInfinity; lastAuto[i]=int.MinValue; }
        }
        internal void Start()
        {
            manager.PracticeHit=Manual;
            manager.PracticeBuff=Buff;
            manager.PracticeHealCap=HealCap;
            manager.EnterCombatOnHostileAction=true;
            note($"实战 S{Sample:00}｜自机 {Roles[self]} 手动，七人按职能行动。全队保命：{(immortal?"开":"关")}；减伤与盾量为校准估算。");
            var rows=RaidRecords.For(phase,Sample).ToArray();
            foreach(var group in rows.Where(r=>r.Source!=self).GroupBy(r=>r.Ms))
            {
                var batch=group.ToArray();
                At(group.Key/1000.0,()=> { foreach(var e in batch) { if(!Active) return; Play(e); } });
            }
            // A slow group still attacks after the sampled kill. Reuse recent skill intervals,
            // never replay the finisher, reflect, aggregate dots or a predetermined HP delta.
            for(int b=0;b<bosses.Length;b++)
            {
                int boss=b;
                var damage=rows.Where(r=>r.Kind=="dmg"&&r.Target==boss&&r.Id!=0x7BFD).ToArray();
                int end=damage.Max(r=>r.Ms), limit=phase==1?117000:144660;
                const int period=12000;
                foreach(var r in damage.Where(x=>x.Source!=self&&x.Ms>end-period))
                    for(int t=r.Ms+period;t<limit;t+=period)
                        At(t/1000.0,()=> { if(Live(r.Source)&&bosses[boss].IsActive&&bosses[boss].Entity.IsTargetable) Deal(boss,r.Amount,false); });
            }
            // Local player has its own tick service. Only synthetic teammates need this tick.
            for(double t=phase==1?-9.64:1.5;t<(phase==1?117:144.66);t+=3)
                At(t,()=>{ for(int i=0;i<8;i++) if(i!=self&&Live(i)) Heal(i,(int)party[i].Entity.MaxHP/100,false); });
            foreach(var t in phase==1?new[]{0,18,46,59,90,107,112}:new[]{3,30,60,80,105,118,137})
                At(t,()=>note($"+{t}s Boss HP {string.Join(" / ",bosses.Select(b=>b.Entity.HP))}，自机输出 {PlayerDamage}，AI 输出 {TeamDamage}，有效治疗 {Effective}，吸收约 {Absorbed}。"));
        }
        private void At(double t,Action f) => clock.Schedule(Math.Max(0,origin+t),()=>{if(Active)f();},"实战结算");
        private void Dispatch(Action f)
        {
            if(stopped||!clock.IsRunning)return;
            try { clock.ScheduleAfter(0,()=>{if(Active)f();},"本机技能确认"); }
            catch(InvalidOperationException) when(stopped||!clock.IsRunning) { }
        }
        private void Manual(Character source,Character target,uint id,uint amount,bool periodic)
        {
            if(stopped||target==null||source==null||source.Identity!=party[self].Entity.Identity&&
                !OwnPet(source))return;
            int b=Array.FindIndex(bosses,x=>x.Entity.Identity==target.Identity);
            if(b<0)return;
            Dispatch(()=>{
                if(!Live(self)||!bosses[b].IsActive||(!periodic&&!bosses[b].Entity.IsTargetable))return;
                Deal(b,RaidRecords.Manual(self,id,amount,periodic),true);
            });
        }
        internal Func<Character,bool> IsOwnPet;
        private bool OwnPet(Character source) => IsOwnPet!=null && IsOwnPet(source);
        private void Buff(Character source,Character target,ushort id,float seconds)
        {
            if(stopped||source.Identity!=party[self].Entity.Identity||seconds<=0)return;
            int i=Array.FindIndex(party,x=>x.Entity.Identity==target.Identity);
            if(i<0&&!bosses.Any(x=>x.Entity.Identity==target.Identity))return;
            string kind; int amount;
            if(RaidRecords.Mitigation.TryGetValue(id,out amount))kind="mit";
            else if(i>=0&&RaidRecords.Shields.TryGetValue(id,out amount))kind="shield";
            else if(i>=0&&(id==0x199||id==0x52||id==0x72C||id==810||id==811)){kind="immune";amount=10000;}
            else return;
            Dispatch(()=>WindowFor(self,i,kind,id,amount,Now+seconds));
        }
        private void WindowFor(int source,int i,string kind,uint id,int amount,double until)
        {
            windows.RemoveAll(w=>w.Until<=Now||(w.Slot==i&&w.Id==id&&w.Kind==kind));
            if(until<=Now)return;
            if(kind=="shield") amount=Scale(i,amount);
            windows.Add(new Window { Slot=i,Source=source,Kind=kind,Id=id,Amount=amount,Until=until });
            if(kind=="immune"&&id==0x72C&&source!=self&&Live(i)) party[i].SetHp(1);
        }
        private void Play(RaidRecords.Row e)
        {
            int s=e.Source,i=e.Target,amount=e.Amount;
            if(s==self)return;
            if(e.Kind=="dot"||e.Kind=="hot"&&s<0)
            {
                // Unknown mixed HoT is not a reliable automatic heal. Count identifiable AI shares only.
                int mask=0;for(int j=0;j<8;j++)if(j!=self&&Live(j))mask|=1<<j;
                amount=RaidRecords.Share(amount,e.Mask,mask);
                if(amount<=0)return;
            }
            if(s>=0&&!Live(s)&&e.Kind!="hot")return;
            if(e.Kind=="dmg"||e.Kind=="dot")
            {
                if(e.Id==0x7BFD&&(lastAuto[s]==int.MinValue||Math.Abs(e.Ms-lastAuto[s]-535)>200||
                    !windows.Any(w=>w.Id==0x59&&w.Slot==s&&w.Until>Now))) return;
                // These timestamps are confirmed effects: in-flight attacks and DoTs may land during PT downtime.
                Deal(i,amount,false);return;
            }
            if(i>=0&&!Live(i))return;
            if(s>=0&&i>=0&&s!=i&&e.Kind!="hot"&&Vector2.Distance(party[s].JudgementPosition,party[i].JudgementPosition)>30)return;
            if(e.Kind=="heal"&&e.Id==0x28&&s==i)
            {
                extraEnd[i]=e.Ms/1000.0+9.375; // 26 precedes the matched heal by ~625 ms
                extraHp[i]=0;
            }
            if(e.Kind=="heal"||e.Kind=="hot") Heal(i,Scale(i,amount),true);
            else WindowFor(s,i,e.Kind,e.Id,amount,(e.Ms+e.Duration)/1000.0);
        }
        private void Deal(int b,int amount,bool manual)
        {
            var boss=bosses[b]; if(!Active||!boss.IsActive||amount<=0||boss.Entity.HP<=1)return;
            uint lost=boss.TakeDamage(Math.Min((uint)amount,boss.Entity.HP-1));
            if(manual) PlayerDamage+=lost; else TeamDamage+=lost;
            if(boss.Entity.HP!=1)return;
            boss.SetTargetable(false);
            note($"+{Now:F3}s {(phase==1?"欧米茄":b==0?"F":"M")} 锁 1 HP。自机 {PlayerDamage}，AI {TeamDamage}。");
            Cleared=bosses.All(x=>x.IsActive&&x.Entity.HP==1);
            if(Cleared) complete?.Invoke();
        }
        private uint HealCap(Character actor)
        {
            var max=actor.MaxHP;
            if(stopped||phase!=1)return max;
            int i=Array.FindIndex(party,x=>x.Entity.Identity==actor.Identity);
            return i>=0&&System.Threading.Volatile.Read(ref frail[i])>Now?Math.Max(1u,max/100):max;
        }
        private void Heal(int i,int amount,bool track)
        {
            if(!Live(i)||amount<=0)return;
            var a=party[i]; uint cap=frail[i]>Now?Math.Max(1u,a.Entity.MaxHP/100):a.Entity.MaxHP;
            uint before=a.Entity.HP;
            uint gain=before>=cap?0:Math.Min((uint)amount,cap-before);
            int bonus=0;
            if(extraEnd[i]>0&&extraEnd[i]>Now&&frail[i]<=Now)
            {
                bonus=Math.Max(0,Math.Min(amount-(int)gain,(int)a.Entity.MaxHP/5-extraHp[i]));
                extraHp[i]+=bonus;
            }
            if(track){Effective+=gain+bonus;Overheal+=amount-gain-bonus;}
            if(gain!=0)a.SetHp(before+gain);
        }
        private static int Reduction(uint id,int points,bool magical)
        {
            if(!magical&&(id==0x13D||id==0x753||id==0x72F))return 0;
            return id==(magical?0x4ABu:0x4B3u)?500:points;
        }
        internal void Hit(uint id,IEnumerable<int> slots)
        {
            if(!Active)return;
            var live=slots.Distinct().Where(Live).ToArray();
            if(live.Length==0||id==0x7B40||id==0x7B41||id==0x7B2E)return;
            double at=Now;
            if(id==0x7B28) { foreach(int i in live)doom[i]=at+6.96;return; } // observed 0 damage + 9E6
            if(!RaidRecords.Hits.TryGetValue(id,out var strike))
            {
                // No one took these hits in the clear set: explicit practice penalty, NOT measured damage.
                if(warned.Add(id))note($"{id:X} 缺过本承伤样本，误入按训练致死处理。");
                foreach(int i in live) Lose(i,party[i].Entity.MaxHP,id,false);
                return;
            }
            windows.RemoveAll(w=>w.Until<=at);
            int shares=id==0x7B0F?3:id==0x7B30?4:id==0x7B29?7:0;
            bool magical=id!=0x7BFD&&id!=0x7BFE&&id!=0x7F75;
            foreach(int i in live)
            {
                if(id==0x7BFD)lastAuto[i]=(int)Math.Round(at*1000);
                double amount=strike.Raw(i<2);
                if(shares!=0)amount*=shares/(double)live.Length;
                if((id==0x7B10||id==0x7B11||id==0x7B0F||id==0x7B0E||id==0x7B2F||id==0x7B30||id==0x7E6A||id==0x7E6B))
                {
                    if(vulnerable[i]>at)amount*=16; // double tank cone amplification observed in 7B10
                    vulnerable[i]=at+1.96;
                }
                if(id==0x7B04||id==0x7B0A||id==0x7B29)
                {
                    if(doom[i]>at)amount=Math.Max(amount,RaidRecords.Caps[Sample][i]*3);
                    if(id!=0x7B29)doom[i]=at+10.96;
                }
                foreach(var w in windows)
                {
                    if(w.Slot!=i&&w.Slot!=-1)continue;
                    if(w.Kind=="mit")amount*=1-Reduction(w.Id,w.Amount,magical)/10000.0;
                }
                int pending=Scale(i,(int)Math.Round(amount));
                At(at+strike.Delay/1000.0,()=>Resolve(i,id,pending));
            }
        }
        private void Resolve(int i,uint id,int amount)
        {
            if(!Live(i))return;
            // S09: Holmgang starts between the cone snapshot and the 37 confirmation.
            bool floor=false;
            foreach(var w in windows.Where(x=>x.Kind=="immune"&&x.Slot==i&&x.Until>Now))
            {
                if(w.Id==0x199||w.Id==810||w.Id==811)floor=true;
                else amount=0;
            }
            int shield=0;
            foreach(var w in windows.Where(x=>x.Kind=="shield"&&x.Slot==i&&x.Amount>0&&x.Until>Now).OrderBy(x=>x.Until))
            {
                int take=Math.Min(amount,w.Amount);shield+=take;amount-=take;w.Amount-=take;
                if(amount==0)break;
            }
            Absorbed+=shield;
            if(extraEnd[i]>Now&&extraHp[i]>0)
            {
                int take=Math.Min(amount,extraHp[i]);extraHp[i]-=take;amount-=take;
            }
            if(id==0x7B0A)
            {
                System.Threading.Volatile.Write(ref frail[i],Now+9);
                amount=Math.Max(amount,(int)party[i].Entity.HP-(int)Math.Max(1u,party[i].Entity.MaxHP/100));
            }
            Lose(i,(uint)amount,id,floor);
            if(i==self) note($"+{Now:F2}s {id:X} 承伤 {amount} / 盾吸收约 {shield} / HP {party[i].Entity.HP}。");
        }
        private void Lose(int i,uint damage,uint id,bool floor)
        {
            var a=party[i]; if(!Live(i))return;
            if(damage>=a.Entity.HP)
            {
                if(floor)damage=a.Entity.HP-1;
                else if(immortal){Prevented++;damage=a.Entity.HP-1;note($"+{Now:F2}s {Roles[i]} {id:X} 本应致死，练习保命。");}
                else note($"+{Now:F2}s {Roles[i]} {id:X} 倒地。");
            }
            if(damage>0)a.TakeDamage(damage);
            if(a.Entity.HP==0) { windows.RemoveAll(w=>w.Slot==i);extraHp[i]=0;extraEnd[i]=0; }
        }
        internal void Enrage()
        {
            if(!Active)return;
            Failed=true;
            note($"狂暴，剩余 HP {string.Join(" / ",bosses.Select(b=>b.Entity.HP))}，未达标。自机输出 {PlayerDamage}，AI {TeamDamage}。");
            for(int i=0;i<8;i++)if(Live(i))Lose(i,party[i].Entity.HP,phase==1?0x7AF8u:0x7B45u,false);
        }
        internal void Stop()
        {
            if(stopped)return;
            stopped=true;
            manager.PracticeHit=null;manager.PracticeBuff=null;manager.PracticeHealCap=null;manager.EnterCombatOnHostileAction=false;
            windows.Clear();
            note($"结算：自机输出 {PlayerDamage}，AI {TeamDamage}，AI 有效治疗 {Effective} / 过量 {Overheal}，盾吸收约 {Absorbed}，保命 {Prevented} 次。");
            var actor=party[self];
            if(actor.IsActive&&actor.Entity.Identity.Slot==0&&initialHp>0)
            {
                var hp=Math.Min(initialHp,actor.Entity.MaxHP);
                if(actor.Entity.HP==0)actor.Revive(hp);
                else if(actor.Entity.HP!=hp)actor.SetHp(hp);
            }
        }
    }
}
