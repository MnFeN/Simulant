using Simulant.Core;
using Simulant.Simulation.Timeline;
using Simulant.Simulation.Runtime;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Presets.P2Plan;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P2Logic
    {
        private const double FirstCastAt = 36.476, FirstHitAt = 37.944;
        private readonly object _sideOmens = new object();
        private uint EyeSlot => (uint)Plan.EyeIndex + 1;
        private void AddPT(SimTimeline t)
        {
            t.At(19, () => {
                Note("PT 排队：H1 MT ST D1 D2 D3 D4 H2，你到 " + XY(LineUp(Self)));
                Move(LineUp, 24, 31);
            }, "PT 横排");
            t.At(24.592, () => { Cast(_twins[0],0x7B3E,2.7f); Cast(_twins[1],0x7B3F,2.7f); }, "协作程序 PT");
            t.At(27.575, () => TwinAction(0x7B3E), "PT 读条结束");
            t.At(30.645, PairUp, "故障、眼与同标配对");
            t.At(32.828, () => {
                Double(false,Center+Plan.FirstM*10,a=>_first[0]=a,Plan.Shield);
                Double(true,Plan.Female,a=>_first[1]=a,!Plan.Ice);
                Note("第一变形：M" + (Plan.Shield ? "盾" : "剑") + "，F" + (Plan.Ice ? "冰封" : "剑连击B") + "，先到 " + XY(Plan.Transform(Self)));
                Move(Plan.Transform,37.45,37.95);
            }, "变形安全位");
            t.At(FirstCastAt, () => {
                _first[0].Cast(MaleSkill,omenPosition:V(Center+Plan.FirstM*10),omenHeading:Aim(-Plan.FirstM),castTime:1.2f,executeOnFinish:false);
                _first[1].Cast(FemaleSkill,omenPosition:V(Plan.Female),omenHeading:Aim(Plan.FirstM),castTime:1.2f,executeOnFinish:false);
                if (!Plan.Ice)
                    try
                    {
                        for (int side=1;side>=-1;side-=2)
                            VfxManager.ShowOmen("general02f",V(Plan.SideStart(side)),Aim(Plan.FirstM),
                                new Vector3(SideWidth,SideLength,1),FirstHitAt-FirstCastAt,_sideOmens);
                    }
                    catch (Exception ex) { _host.LogWarning("[P2] 女性两侧预兆显示失败："+ex.Message); }
            }, "第一组合读条");
            t.At(37.143, () => {
                Place(_twins[1], Plan.Sword(0), Center);
                _twins[1].ExecuteActionEffect(0x7B1C,_twins[1]);
                Note("第二变形 M 在" + Direction(Plan.SecondM) + "，稍后以此为十二点。");
            }, "第二变形 M");
            t.At(37.187, () => { Place(_twins[0], Center, Center); _twins[0].ExecuteActionEffect(0x7B1B,_twins[0]); }, "第二变形 F");
            t.At(FirstHitAt, () => {
                var p = Positions(); Check(Arena(p) ?? Plan.FirstCheck(p));
                Ground(_first[0],MaleSkill,Center+Plan.FirstM*10,All.Where(j=>Plan.UnsafeFirst(p[j],0)),Aim(-Plan.FirstM));
                if (Plan.Ice)
                    Ground(_first[1],FemaleSkill,Plan.Female,All.Where(j=>Plan.UnsafeFirst(p[j],1)),Aim(Plan.FirstM));
                else
                {
                    ClearSideOmens();
                    _first[1].ExecuteActionEffect(FemaleSkill,_first[1],hitTargets:Array.Empty<SimActor>());
                    for (int i=0;i<2;i++) Ground(_first[1],(uint)(0x7B2B+i),Plan.SideStart(i==0 ? 1 : -1),
                        All.Where(j=>Plan.UnsafeFirst(p[j],1+i)),Aim(Plan.FirstM));
                }
                Note("烈炎：眼为北，你在" + (Plan.Column[Self]<0 ? "左" : "右") + "列第" + (Plan.Row(Self)+1) + "排 " + XY(Plan.Fire(Self)));
                Move(Plan.Fire,43.9,44.8);
            }, "第一变形结算");
            t.At(40.5, () => Retire(_first), "回收第一变形");
            t.At(40.662, () => PlayMapEffect(EyeSlot,0x80,0x40), "眼蓄力");
            t.At(43.378, () => PlayMapEffect(EyeSlot,0x1000,1), "眼闪光");
            t.At(43.466, () => Cast(Helper(8,Center+Plan.Eye*45),0x7B21,1), "光学射线 F");
            t.At(44.403, () => {
                var p = Positions(); Check(Arena(p) ?? Plan.FireCheck(p));
                for (int i=0;i<8;i++) Hit(Helper(i,Center),0x7B2F,i,Circle(p,p[i],6));
            }, "烈炎八人散开");
            t.At(44.760, () => {
                var p = Positions(); var hit = All.Where(i => Plan.InBeam(p[i])).ToArray();
                Ground(_helper[8],0x7B21,Center+Plan.Eye*45,hit);
                if (hit.Length>0) Check("光学射线扫到 " + string.Join("/",hit.Select(i => Roles[i])));
            }, "眼线独立判定");
            t.At(45.250, () => {
                Focus(Plan.Spotlights);
                foreach (int i in Plan.Spotlights) Icon(i,0x64);
                string exchange = Plan.SwapMark < 0 ? "不用换组" : "同侧，标 " + (0x1A0+Plan.SwapMark).ToString("X") + " 对换";
                Note("聚光灯 " + string.Join("/",Plan.Spotlights.Select(i => Roles[i])) + "。" + exchange + "，你去 M 的" +
                    (Plan.FinalSide(Self)<0 ? "左" : Plan.Far ? "右" : "后") + "，放出起点 " + XY(Plan.BeforePush(Self)));
                Move(Plan.BeforePush,50.8,51.6);
            }, "双聚光灯与换组");
            t.At(49.486, () => PlayMapEffect(EyeSlot,8,4), "眼退场");
            t.At(51.579, () => {
                var p = Party.Select(a=>a.Pos).ToArray(); Check(Arena(p) ?? Plan.PushCheck(p));
                Ground(_twins[0],0x7B2E,Center,All);
                SimKnockback.Resolve(Scheduler,Party,KnockbackEffect.Radial(Center,PushDistance,.75f),ignoreImmunity:true);
                Note("能量放出：击退后检查实际落点，分摊位 " + XY(Plan.Stack(Self)));
            }, "放出径向击退");
            t.At(52.65, () => Check(Arena(Party.Select(a=>a.Pos).ToArray())), "实际落点边界");
            t.At(54.474, () => { for (int i=0;i<5;i++) Cast(Helper(i,Plan.Sword(i)),0x7B26,1.2f); }, "五剑");
            t.At(55.855, () => {
                var p = Positions(); Check(Arena(p) ?? Plan.StackCheck(p));
                for (int i=0;i<2;i++) {
                    int slot = Plan.Spotlights[i];
                    Hit(Helper(6+i,Center),0x7B30,slot,Circle(p,p[slot],6));
                }
            }, "聚光灯两组独立判定");
            t.At(55.943, () => {
                var p = Positions(); Check(Plan.SwordCheck(p));
                for (int i=0;i<5;i++) Ground(_helper[i],0x7B26,Plan.Sword(i),Circle(p,Plan.Sword(i),10));
            }, "五剑独立判定");
            t.At(57.645, ReleasePairs, "故障结束");
            t.At(59.108, () => {
                Place(_twins[0],Center+new Vector2(-5.3f,0.54f),Center); Place(_twins[1],Center+new Vector2(5.3f,0.54f),Center);
                foreach (var twin in _twins) twin.SetTargetable(true);
                Follow(true);
                EntityManager.SetCombatTarget(_twins[0]); // re-use both live enmity tables
                Formation();
                Move(Plan.Gather,65,85);
                Note("PT 完成，北侧集合 " + XY(Plan.Gather(Self)) + "，准备 LB。");
            }, "双体归位");
        }
        private void ClearSideOmens()
        {
            try { VfxManager.Remove(_sideOmens); }
            catch (Exception ex) { _host.LogWarning("[P2] 女性两侧预兆清理失败："+ex.Message); }
        }
        private uint MaleSkill => Plan.Shield ? 0x7B25u : 0x7B26u;
        private uint FemaleSkill => Plan.Ice ? 0x7B2Du : 0x7B2Au;
        private void PairUp()
        {
            Follow(false);
            EntityManager.SetCombatTarget(null);
            MarkAll(i=>Numbers[Plan.Mark[i]+(Plan.Column[i]<0 ? 0 : 4)]);
            Note("攻击1–4左列、5–8右列；编号相差4为固定搭档。聚光灯出现后锁链1/2为分摊目标。");
            foreach (var twin in _twins) twin.SetTargetable(false);
            PlayMapEffect(EyeSlot,2,1);
            for (int i=0;i<8;i++) {
                if (Alive(i)) Party[i].SetStatus(Plan.Glitch,27);
                Icon(i,(uint)(0x1A0+Plan.Mark[i]));
                if (i < Plan.Pair[i]) { Party[i].TetherTo(Party[Plan.Pair[i]],0xDE); _linked[i]=true; }
            }
            Note("眼在" + Direction(Plan.Eye) + (Plan.Far ? "，远线" : "，中线") + "，标 " + (0x1A0+Plan.Mark[Self]).ToString("X") +
                "，搭档 " + Roles[Plan.Pair[Self]] + "。同标先左后右；眼近到远左 0312，右 " + (Plan.Far ? "2130" : "0312"));
        }
        private void ReleasePairs()
        {
            for (int i=0;i<8;i++) {
                if (!_linked[i]) continue;
                if (i < Party.Count && Party[i].IsActive) Party[i].CancelTether();
                _linked[i]=false;
            }
        }
    }
}
