using System;
using System.Linq;
using System.Numerics;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class U6b3_屏幕探测Logic
    {
        private readonly SimActor[] _openingHands = new SimActor[6];

        private void PrepareOpeningHands(Action ready)
        {
            for (int i = 0; i < _openingHands.Length; i++)
            {
                int index = i;
                bool left = _plan.LeftArm[i];
                EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = left ? 15718u : 15719u, BNpcNameId = left ? 7637u : 7638u, Level = 90,
                    Pos = new Vector3(Center,0), Heading = (float)Math.PI,
                    Targetable = false, EnemyListVisibility = false
                }, actor => {
                    actor.FollowTopEnmity = EnmityFollowMode.Disabled;
                    actor.Entity.DisableDraw();
                    _openingHands[index] = actor;
                    ready();
                });
            }
        }

        private void ReleaseOpeningHands(int group)
        {
            int first = 3 * group;
            for (int i = first; i < first + 3; i++)
            {
                EntityManager.Delete(_openingHands[i]);
                _openingHands[i] = null;
            }
        }

        private void Entrance(SimTimeline t)
        {
            t.At(0, () => {
                // 分摊 0/1，白板 2/3，分散 4..7。状态、头标、判定共用同一份抽签。
                for (int i = 0; i < 8; i++)
                    if (i < 2 || i >= 4) Party[_plan.Entry[i]].SetStatus(i < 2 ? (ushort)0xD62 : (ushort)0xD61,19);
            }, "转场狙击状态");
            t.At(P3Plan.EntryMarkOn, () => {
                // 日志顺序为攻击 1–4、锁链 1–2、禁止 1–2；不改变 Entry 的机制座次。
                MarkGroup(_plan.Entry.Skip(4).Concat(_plan.Entry.Take(4)).ToArray(), EntryMarks);
                int seat = Array.IndexOf(_plan.Entry,Self);
                string mine = seat < 2 ? $"锁链{seat+1}（与同号禁止分摊）" :
                    seat < 4 ? $"禁止{seat-1}（白板找同号锁链）" : $"攻击{seat-3}（分散）";
                Note("转场：" + mine +
                    "，首爆含正" + (_plan.FirstNorth ? "北" : "南") + "。扩散两组，按半径 9→14→19→16.6 穿环。" +
                    "外圈等待" + At(_plan.Wait[Self]*19) + "，第二组第三环后转至" + At(_plan.Finish[Self]));
            }, "转场点名");
            t.At(P3Plan.EntryMarkOff, ClearMarks, "转场收标");
            t.At(0.089, CastRing, "首轮速射");
            t.At(8.242, CastRing, "次轮速射");
            for (int i = 0; i < 8; i++)
            {
                int wave = i;
                double when = P3Plan.RingAt[wave];
                t.At(i == 0 ? 0.1 : P3Plan.RingAt[i-1]+0.09, () => {
                    float radius = new[]{9f,14,19,16.6f}[wave%4];
                    var spots = wave == 7 ? _plan.Finish : _plan.Wait.Select(p=>p*radius).ToArray();
                    Move(spots,when-0.35,when+0.1);
                    if (wave==7) Note("第三环结束，转至" + At(_plan.Finish[Self]) + " 处理分摊分散。");
                }, "AI 穿环");
                t.At(when, () => {
                    var pos = Positions();
                    var victims = Party.Where((a,s)=>P3Plan.InRing(wave,pos[s])).ToArray();
                    _actors[6].ExecuteActionEffectAt((uint)(0x7B4F+wave%4),new Vector3(Center,0),0,
                        hitTargets:victims,packetTargetCapacity:8);
                    if (victims.Contains(Party[Self])) Check("速射第"+(wave+1)+"环或中央危险区");
                }, "速射逐环结算");
            }
            // 52 场 D61/D62 起算：271 定位后约 89ms 收到 273 出场动作，远早于 7B4E 读条。
            Arms(t,0,3.032,3.121,15.149,17.110);
            Arms(t,1,6.064,6.153,17.690,19.646);
            t.At(19.111, () => {
                var pos = Positions();
                Check(_plan.CheckEntry(pos));
                for (int i = 0; i < 8; i++)
                {
                    if (i==2 || i==3) continue;
                    int target = _plan.Entry[i];
                    var hit = Party.Where((a,s)=>Vector2.Distance(pos[target],pos[s])<=6).ToArray();
                    Source(i < 2 ? i : i + 3,pos[target]).ExecuteActionEffect(i<2 ? 0x7B54u : 0x7B53u,Party[target],hitTargets:hit,packetTargetCapacity:8);
                }
            }, "狙击与双分摊");
            t.At(20, () => {
                var spots = new[]{0,180,270,90,225,135,315,45}.Select(d=>P3Plan.Polar(10,d)).ToArray();
                Move(spots,26,35.6);
                Note("八方散开，避免提前传毒。" + At(spots[Self]));
            }, "八方");
        }
        private void CastRing() => Source(6,Vector2.Zero).Cast(0x7B4Fu,castTime:4.7f,executeOnFinish:false);
        private void Arms(SimTimeline t,int group,double place,double appear,double cast,double hit)
        {
            int first = 3*group;
            t.At(place, () => {
                for (int i=0;i<3;i++)
                {
                    var offset = _plan.Arms[group][i];
                    var hand = _openingHands[first+i];
                    hand.ActorSetPos(new Vector3(Center+offset,0), (float)Math.Atan2(-offset.X,-offset.Y));
                    hand.EnableDraw();
                    hand.SetReadyToDraw();
                }
            }, "巨能爆散手臂就位");
            t.At(appear, () => {
                for (int i=first;i<first+3;i++)
                    _openingHands[i].ActorControl(ActorControlCategory.PlayActionTimeline, _plan.LeftArm[i] ? 0x1E44u : 0x1E43u);
            }, "巨能爆散手臂出场");
            t.At(cast, () => {
                for (int i=first;i<first+3;i++) _openingHands[i].Cast(0x7B4Eu,castTime:1.7f,executeOnFinish:false);
            }, "巨能爆散读条");
            t.At(hit, () => {
                var pos = Positions();
                if (_plan.InBlast(group,pos[Self])) Check("巨能爆散第"+(group+1)+"组");
                for (int i=0;i<3;i++)
                {
                    var center = _plan.Arms[group][i];
                    var victims = Party.Where((a,s)=>Vector2.Distance(center,pos[s])<=10).ToArray();
                    _openingHands[first+i].ExecuteActionEffectAt(0x7B4Eu,new Vector3(Center+center,0),0,
                        hitTargets:victims,packetTargetCapacity:8);
                }
                ReleaseOpeningHands(group);
            }, "巨能爆散命中");
        }
    }
}
