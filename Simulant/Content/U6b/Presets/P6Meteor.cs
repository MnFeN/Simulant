using System;
using System.Linq;
using System.Numerics;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using static Simulant.Content.U6b.Presets.CosmoArrowPlan;
using static Simulant.Content.U6b.Presets.P6Plan;

namespace Simulant.Content.U6b.Presets
{
    internal partial class U6b6_宇宙天箭Logic
    {
        private readonly SimActor[] _rocks=new SimActor[8];
        private bool _meteorActive, _cometsCleared, _meteorsCleared, _flareMarks;
        private void Meteor(SimTimeline t)
        {
            var f=Shuffle(Random).Take(3).ToArray();
            var spots=Flares(f);
            int stack=All.Except(f).First();
            t.At(171.9,()=>{
                _boss.FaceNetwork((float)Math.PI);
                _boss.Cast(0x7BB0u);
                MoveFormation(i=>Center,176.6,176.9,"流星：靠中心引导，圈锁定后散开到八方，D3 正北");
            },"宇宙流星");
            Puddles(t,180.9,0,true);
            t.At(176.95,()=>MoveFormation(Clock,180.5,191.9,"离开流星圈，八方分散"),"八方散开");
            for(int set=0;set<2;set++)
            {
                var order=Shuffle(Random);
                for(int n=0;n<2;n++)
                {
                    var targets=order.Skip(n*4).Take(4).ToArray();
                    t.At(182+set*6+n,()=>MeteorSpread(targets),"四人散点流星");
                }
            }
            t.At(184.6,SpawnRocks,"两颗大流星、六颗小彗星");
            LimitWindow(t,186.2,7,"中心地面 LB3，覆盖六小并打伤两大",refuel:true);
            LimitWindow(t,192.2,6,"正北朝南 LB3，贯穿南北两颗大流星",refuel:true);
            t.At(191.9,()=>{
                _flareMarks=true;
                var marks=new[]{MarkerType.Attack1,MarkerType.Attack2,MarkerType.Attack3};
                for(int i=0;i<f.Length;i++){
                    Party[f[i]].ActorControl(ActorControlCategory.TargetIcon,0x15A,Party[f[i]].Id);
                    EntityManager.Mark(marks[i],Party[f[i]].Id);
                }
                MoveFormation(i=>spots[i],199.6,200.1,f.Contains(SelfSlot)?"核爆，去分配的外侧":"没被点核爆，跟五人组分摊");
            },"核爆点名");
            t.At(200,()=>{
                FlareAndStack(f,stack);
                ClearFlares();
            },"三个距离衰减与五人分摊");
            t.At(201,()=>_boss.ExecuteActionEffect(0x7BB1u,_boss),"宇宙流星收尾");
            t.At(202.3,()=>{
                if(!_meteorsCleared || !_cometsCleared)
                {
                    foreach(var rock in _rocks.Where(a=>a!=null && a.IsActive))
                        rock.ExecuteActionEffect(0x7BB5u,rock,hitTargets:Party,packetTargetCapacity:8);
                    Fail("宇宙流星窗口失败："+(!_cometsCleared?"D4 LB3 未覆盖六小和两大；":"")+(!_meteorsCleared?"D3 LB3 未在 D4 后贯穿两大。":""));
                }
                CloseMeteor();
            },"检查陨石并回收");
        }
        private void MeteorSpread(int[] targets)
        {
            var pos=Snapshot();
            foreach(int i in targets)
            {
                var hit=Hits(pos,ActionArea.Circle(5),pos[i]);
                _boss.ExecuteActionEffect(0x7FBBu,Party[i],hitTargets:hit.Select(s=>Party[s]),packetTargetCapacity:8);
                if(hit.Length!=1) Fail("流星散点："+Roles[i]+" 溅射队友。");
            }
        }
        private void SpawnRocks()
        {
            _meteorActive=true;
            for(int i=0;i<_rocks.Length;i++)
            {
                int n=i;
                bool big=i==0 || i==4;
                EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec {
                    BNpcBaseId=big?15726u:15727u, BNpcNameId=big?12259u:12260u,Level=90,
                    Pos=new Vector3(Point(i*45,big?12:8),0),Targetable=true,
                    EnemyListVisibility=false,MaxHealthPoints=big?10000000u:1000000u
                },a=>{
                    if(!_meteorActive){EntityManager.Delete(a);return;}
                    _rocks[n]=a; a.FollowTopEnmity=EnmityFollowMode.Disabled;
                    EntityManager.SetPartyEnmity(a,false,1,1,1,1,1,1,1,1);
                });
            }
        }
        private void RecordMeteorLimit(int slot,uint[] targets)
        {
            if(!_meteorActive) return;
            bool BothBig() => new[]{0,4}.All(i=>_rocks[i]!=null && targets.Contains(_rocks[i].Id));
            if(slot==7 && !_cometsCleared)
            {
                if(!BothBig() || All.Where(i=>i!=0 && i!=4).Any(i=>_rocks[i]==null || !targets.Contains(_rocks[i].Id)))
                { Fail("法系 LB3 未命中全部流星和彗星：选中心落点。"); return; }
                _cometsCleared=true;
                foreach(int i in All.Where(i=>i!=0 && i!=4)) DeleteRock(i);
                Note("中心 LB3 清掉彗星，剩下南北两颗大流星。");
            }
            if(slot==6 && !_meteorsCleared)
            {
                if(!_cometsCleared || !BothBig()){Fail("远敏 LB3 要在法系之后从北／南一线贯穿两颗大流星。"); return;}
                _meteorsCleared=true; DeleteRock(0); DeleteRock(4);
                Note("两颗大流星已清除。");
            }
        }
        private void FlareAndStack(int[] flares,int stack)
        {
            var pos=Snapshot();
            var expected=All.Except(flares).ToArray();
            var hit=Hits(pos,ActionArea.Circle(6),pos[stack]);
            _boss.ExecuteActionEffect(0x7BB3u,Party[stack],hitTargets:hit.Select(i=>Party[i]),packetTargetCapacity:8);
            if(!hit.SequenceEqual(expected)) Fail("流星分摊：需要未被核爆点名的五人一起分摊。");
            foreach(int i in flares)
            {
                _boss.ExecuteActionEffect(0x7BB4u,Party[i],hitTargets:Party,packetTargetCapacity:8);
                if(All.Any(j=>j!=i && Vector2.Distance(pos[i],pos[j])<20))
                    Fail("核爆："+Roles[i]+" 离他人不足 20m（距离衰减的练习阈值）。");
            }
        }
        private void ClearFlares()
        {
            if(!_flareMarks) return;
            _flareMarks=false;
            foreach(var mark in new[]{MarkerType.Attack1,MarkerType.Attack2,MarkerType.Attack3})
                EntityManager.Mark(mark,SimCombatLog.NoTarget);
        }
        private void DeleteRock(int i)
        {
            if(_rocks[i]?.IsActive==true) EntityManager.Delete(_rocks[i]);
            _rocks[i]=null;
        }
        private void CloseMeteor()
        {
            _meteorActive=false;
            ClearFlares();
            for(int i=0;i<_rocks.Length;i++) DeleteRock(i);
        }
    }
}
