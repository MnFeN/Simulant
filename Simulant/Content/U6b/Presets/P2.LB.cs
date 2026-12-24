using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Presets.P2Plan;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P2Logic
    {
        private readonly BladeTransfer[] _transfer = { new BladeTransfer(), new BladeTransfer() };
        private void AddLB(SimTimeline t)
        {
            t.At(68.341, () => { MaleForm(true); Cast(_twins[1],0x7E71,0.7f); }, "合成盾");
            t.At(69.320, () => _twins[1].ExecuteActionEffect(0x7E71,_twins[1]), "合成盾结束");
            t.At(74.626, () => {
                Cast(_twins[1],0x7B38,4.7f); Cast(_twins[0],0x7B39,4.7f);
                Note("LB 北侧集合，双坦分别接北、南刀线，其他人留在人群。");
            }, "协作程序 LB");
            t.At(79.625, () => {
                TwinAction(0x7B38,true);
                Follow(false); // 固定站位，不退出战斗；两体分别打至 1 HP 才不可选。
            }, "LB 读条结束");
            t.At(82.746, () => PlayMapEffect(1,2,1), "北眼出现");
            t.At(82.790, () => {
                TwinAction(0x7B42,true);
                Double(false,Plan.Blade(0),a=>_blade[0]=a);
                Double(true,Plan.Blade(1),a=>_blade[1]=a,true);
                Double(false,Plan.Arrow,a=>_arrow=a);
                Double(false,Plan.ShieldSource,a=>_shield=a,true);
                Double(true,Plan.MeteorSource,a=>_meteor=a);
            }, "LB 锚点");
            t.At(84.662, () => {
                MaleForm(true);
                _twins[1].ExecuteActionEffect(0x7B44,_twins[1]);
                Place(_twins[0],Center+new Vector2(0,-10),Center);
                Cast(_twins[0],0x7B45,59.7f);
            }, "武装戍卫、激光骤雨长读条");
            t.At(BladeTransfer.Open, () => {
                // 初始持线可为非坦。这里用两名不同非坦起线，允许坦克在外拉前穿线夺取。
                for (int i=0;i<2;i++) { _transfer[i].Reset(); SetOwner(i,2+(Plan.Pattern+i)%6); }
                PickUp();
                Note("刀线可交接至 +87.4，穿过实际连线；参考 " + XY(Plan.Intercept(Self)) + "。接到后 MT 北 ST 南。");
                Move(Plan.Intercept,86.6,87.4);
            }, "双刀起线");
            t.At(84.929, () => { Cast(_blade[0],0x7B34,7.6f); Cast(_blade[1],0x7B35,7.6f); }, "刀光剑舞");
            t.At(84.973, () => Cast(_shield,0x7E71,0.7f), "合成盾");
            t.At(85.062, () => Cast(_arrow,0x7B33,7.7f,heading:Plan.ArrowHeading), "射手天箭按预兆朝向");
            t.At(85.955, () => _shield.ExecuteActionEffect(0x7E71,_shield), "合成盾结束");
            for (int i=1;BladeTransfer.Open+i*0.05<BladeTransfer.Lock;i++) t.At(BladeTransfer.Open+i*0.05, PickUp, "刀线接取采样");
            t.At(BladeTransfer.Lock, () => {
                Note("刀线锁定：" + Roles[_owners[0]] + "/" + Roles[_owners[1]] + "。天箭从" + Direction(Plan.Arrow-Center) + "射来，你去 " + XY(Plan.Dodge(Self)) + "；刀线不可扫人群。");
                Move(Plan.Dodge,92.35,93.3);
            }, "坦克外拉与天箭避让");
            t.At(92.813, () => {
                for (int i=0;i<2;i++) _blade[i].ExecuteActionEffect((uint)(0x7B34+i),_blade[i]);
            }, "刀光起手");
            t.At(93.036, () => {
                var p = Positions(); Check(Arena(p) ?? Plan.ArrowCheck(p));
                Ground(_arrow,0x7B33,Plan.Arrow, All.Where(i=>Math.Abs(Plan.ArrowOffset(p[i]))<=5),Plan.ArrowHeading);
            }, "天箭判定");
            t.At(93.080, () => {
                var p = Positions(); Check(Plan.BladeCheck(p,_owners, i => _blade[i].Pos));
                for (int i=0;i<2;i++) Hit(_blade[i],0x7F75,_owners[i],new[] { _owners[i] });
            }, "双刀点名");
            t.At(93.125, () => {
                var p = Positions();
                for (int i=0;i<2;i++) {
                    int owner = _owners[i];
                    var source = _blade[i].Pos;
                    var clips = All.Where(j => j != owner && InBladeFrom(source,p[owner],p[j])).ToArray();
                    Ground(_blade[i],(uint)(0x7B36+i),source,clips,Aim(p[owner]-source));
                }
                ReleaseBlades();
            }, "刀线扫场");
            t.At(93.35, () => {
                ShieldMarks();
                Move(Plan.ShieldBait,98.6,104.3);
                Note("盾在" + Direction(Plan.ShieldSource-Center) + "，双坦近盾分开，其余人集合。你到 " + XY(Plan.ShieldBait(Self)));
            }, "投盾站位");
            t.At(98.915, () => {
                MeteorMarks();
                foreach (int i in Plan.Meteors) Icon(i,0x15A);
                Note("陨石 " + string.Join("/",Plan.Meteors.Select(i=>Roles[i])) + "。连续三次全队命中，注意减伤和治疗。");
            }, "陨石三标");
            t.At(99.004, () => Cast(_meteor,0x7B31,7.7f), "陨石流星");
            t.At(99.138, () => Cast(_shield,0x7B27,4.6f), "盾连击 S");
            t.At(104.036, () => _shield.ExecuteActionEffect(0x7B27,_shield), "盾读条结束");
            t.At(104.258, ResolveShield, "投盾与破灭之印贰");
            t.At(106.978, () => _meteor.ExecuteActionEffect(0x7B31,_meteor), "陨石流星读条结束");
            t.At(107.069, () => {
                Check(Arena(Positions()));
                for (int j=0;j<3;j++) Hit(_meteor,0x7B32,Plan.Meteors[j],All);
            }, "三次陨石全员命中");
            t.At(107.382, () => {
                var p = Positions(); Check(Arena(p) ?? Plan.ProjectCheck(p,_victim));
                int near = NearestCenter(p);
                var hit = Circle(p,p[near],6);
                Hit(_shield,0x7B29,near,hit);
                foreach (int i in hit.Where(Alive)) Party[i].SetStatus(0x9E6,6.96f);
            }, "七人能量投射");
        }
        private void SetOwner(int tank, int slot)
        {
            if (_owners[tank] >= 0) _blade[tank].CancelTether();
            _blade[tank].TetherTo(Party[slot],0x54);
            _owners[tank] = slot;
            if (_owners[0]>=0 && _owners[1]>=0) Focus(_owners);
        }
        private void PickUp()
        {
            double now = Scheduler.ElapsedSeconds - _origin;
            var p = Party.Select(a => a.Pos).ToArray();
            for (int i=0;i<2;i++)
            {
                int next = _transfer[i].Sample(now,_blade[i].Pos,p,_owners[i],_owners[1-i]);
                if (next != _owners[i]) SetOwner(i,next);
            }
        }
        private void ReleaseBlades()
        {
            for (int i=0;i<2;i++) {
                if (_owners[i]>=0 && _blade[i].IsActive) _blade[i].CancelTether();
                _owners[i]=-1; _transfer[i].Reset();
            }
        }
        private void ResolveShield()
        {
            var p = Positions();
            _victim = Plan.ClosestTwo(p)[Plan.ShieldChoice];
            MeteorMarks(_victim);
            Check(Arena(p) ?? Plan.ShieldCheck(p,_victim));
            var hit = Circle(p,p[_victim],5);
            Hit(_shield,0x7B28,_victim,hit);
            foreach (int i in hit.Where(Alive)) Party[i].SetStatus(0x9E6,6.96f);
            Note("吃盾 " + Roles[_victim] + " 单独离开；其余七人回中。你到 " + XY(Plan.Project(Self,_victim)));
            Move(i => Plan.Project(i,_victim),106.85,107.5);
        }
        private void AddMemory(SimTimeline t)
        {
            t.At(107.603, () => {
                Formation();
                Move(Memory,110.8,EnrageAt);
                Note("宇宙记忆全队命中，提前安排减伤。继续输出，双体均降至 1 HP 才能退场。");
            }, "收队");
            t.At(96, () => Retire(_blade[0],_blade[1],_arrow), "回收刀与天箭");
            t.At(109, () => {
                Retire(_shield,_meteor);
                MaleForm(false);
                Double(false,Center+new Vector2(-4,-14),a=>_first[0]=a);
                Double(true,Center+new Vector2(4,-14),a=>_first[1]=a);
            }, "回收投盾陨石、宇宙记忆双体就位");
            t.At(110.949, () => PlayMapEffect(1,0x80,0x40), "北眼蓄力");
            t.At(111.037, () => {
                for (int i=0;i<2;i++) {
                    Cast(_first[i],(uint)(0x7B22+i),4.7f);
                }
            }, "宇宙记忆双读条");
            t.At(116.027, () => { for (int i=0;i<2;i++) _first[i].ExecuteActionEffect((uint)(0x7B22+i),_first[i]); PlayMapEffect(1,0x800,1); }, "双体发动");
            t.At(116.116, () => Cast(Helper(8,Center+new Vector2(0,-45)),0x7B24,1.2f), "宇宙记忆场外读条");
            t.At(117.585, () => {
                Check(Arena(Positions()));
                Ground(_helper[8],0x7B24,Center+new Vector2(0,-45),All);
                Note("宇宙记忆结算，激光骤雨前打完双体。");
            }, "全员宇宙记忆");
            t.At(119, () => { Retire(_first); ClearMarks(); }, "回收宇宙记忆双体与头标");
            t.At(119, () => CheckTwins(119), "双体血量检查");
        }
        private const double EnrageAt = 144.662; // 84.662 + 59.7 秒读条 + 0.3 秒结算
        private void CheckTwins(double at)
        {
            if (!_battle.Cleared)
            {
                if (at < EnrageAt)
                {
                    double next = Math.Min(EnrageAt, at + 0.05);
                    Scheduler.Schedule(_origin + next, () => CheckTwins(next), "双体血量检查");
                    return;
                }
                Note("激光骤雨：双体未全部降至 1 HP，输出不足，狂暴结算。");
                _battle.Enrage();
                FinishTimeline();
                return;
            }
            // 相对达标时刻保留实战取消、收尾和退场间隔，不再用固定时间兜底成功。
            _twins[0].StopCasting();
            var exit = new SimTimeline();
            exit.At(0.090, () => _twins[0].ExecuteActionEffect(0x7B13,_twins[0]), "双体收尾");
            exit.At(1.562, () => _twins[0].ExecuteActionEffect(0x7B15,_twins[0]), "退场一");
            exit.At(2.141, () => _twins[0].ExecuteActionEffect(0x7B17,_twins[0]), "退场二");
            exit.At(9.233, () => { Note("全段完成，判定提示 " + _mistakes + " 次，停止于 P3 入场前。"); FinishTimeline(); }, "P2 完成");
            Play(exit);
        }
    }
}
