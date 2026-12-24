using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(5)]
    internal class P51一运 : SimPresetBase, IRerollOnRetry
    {
        public override int TerritoryId => 1122;
        public override string Name => "P5-1 一运";
        public override string Author => "Simulant / P5维护";
        public override DateTime LastUpdated => new DateTime(2026, 12, 21);
        public override PhaseData Phase => U6b.P5;
        public override WaymarkLayout Waymarks => U6b.Waymarks;
        public override int Level => 90;
        public override Type SimLogicType => typeof(U6b5_一运Logic);
        public override string Description =>
            "P5 一运 v0.40，随机重开会重新抽取；按住 Shift 点主面板重开可复用种子。\n按莫灵喵分工，使用11/2原始ACT记录校准。\n\n" +
            "以场外大眼睛为12点，光头在3点，蟑螂在9点。攻击1–4为四名绿线，锁链1/2为蓝线远/近世界，禁止1/2为蓝线两名搭档。\n" +
            "AI队员按飞拳换位、六臂引导、投盾/三蓝分摊、小电视、一传和回中断线移动。本人全程手动移动、手动调整电视朝向。\n\n" +
            "包含开场、真实时序读条与独立落点、距离触发断线及错误提示。机制用位置与人数检查，练习时不会因失误强制杀死角色。\n" +
            "潜能量只由你好世界命中增加。此构建尚需客户端画面验证。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            P5Practice.RoleOption(nameof(U6b5_一运Logic.PlayerSlot)),
            new ComboBoxOption<int>(nameof(U6b5_一运Logic.Focus), "指定练习分工", -1,
                new Map<int> { [-1]="随机分工", [0]="攻击1", [1]="攻击2", [2]="攻击3", [3]="攻击4", [4]="锁链1（远世界）", [5]="禁止1（内蓝）", [6]="锁链2（近世界）", [7]="禁止2（外蓝）" }),
            new ComboBoxOption<int>(nameof(U6b5_一运Logic.TvPractice), "小电视练习", 0,
                new Map<int> { [0]="随机点名蓝线", [1]="自机为蓝线时必点自机" }),
            new ComboBoxOption<int>(nameof(U6b5_一运Logic.Opener), "开场", 0,
                new Map<int> { [0]="从双人退场开始", [1]="保留完整登场间隔" }),
            new ComboBoxOption<int>(nameof(U6b5_一运Logic.EyeDirection), "大眼睛方位", -1,
                new Map<int> { [-1]="随机正点", [0]="北", [1]="东", [2]="南", [3]="西" }),
        };
    }

    internal partial class U6b5_一运Logic : SimLogicBase
    {
        [SimOption] internal int PlayerSlot { get; set; }
        [SimOption(Optional = true)] internal int EyeDirection { get; set; } = -1;
        [SimOption(Optional = true)] internal int Focus { get; set; } = -1;
        [SimOption(Optional = true)] internal int TvPractice { get; set; }
        [SimOption(Optional = true)] internal int Opener { get; set; }
        protected virtual void AfterDelta(int[] potential) => FinishTimeline();
        private int Self => PlayerSlot - 1;
        private DeltaPlan _plan;
        private double _origin;
        private SimActor _male, _female, _bug, _omega, _laser;
        private readonly SimActor[] _helpers = new SimActor[10];
        private readonly SimActor[] _arms = new SimActor[6];
        private readonly SimActor[] _fists = new SimActor[8];
        private readonly Vector2[] _fistSnapshot = new Vector2[8];
        private readonly float[] _armHeading = new float[6];
        private readonly bool[] _broken = new bool[4];
        private readonly double[] _doomTwoUntil = new double[8];
        private readonly HashSet<int>[] _worldVisited = { new HashSet<int>(), new HashSet<int>() };
        private readonly int[] _worldCurrent = new int[2];
        private readonly int[] _potential = new int[8];
        private readonly Vector2[] _previousWorld = new Vector2[2];
        private readonly bool[] _tetherOwned = new bool[4];
        private bool _armReleased, _fistsReleased;
        private double _patchUntil;
        private int _mistakes;
        private int _shieldSeat => _plan.ShieldSeat;
        private bool _activeLines;
        private readonly HashSet<MarkerType> _marks = new HashSet<MarkerType>();
        private static readonly MarkerType[] DeltaMarks = {MarkerType.Attack1,MarkerType.Attack2,MarkerType.Attack3,MarkerType.Attack4,
            MarkerType.Bind1,MarkerType.Stop1,MarkerType.Bind2,MarkerType.Stop2};
        private static readonly string[] Roles = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };

        public U6b5_一运Logic(PluginHost host, SimPresetBase preset) : base(host, preset) { }

        protected override void BuildTimeline(SimTimeline timeline)
        {
            PlayerSlot = PracticeRoleOption.Fixed(PlayerSlot);
            if (Self < 0 || Self >= 8) throw new InvalidOperationException("职能必须为MT至D4。");
            if (EyeDirection < -1 || EyeDirection > 3) throw new InvalidOperationException("眼睛方位必须为随机或四正点。");
            _plan = new DeltaPlan(Random, EyeDirection, Self, Focus);
            if(TvPractice == 1 && _plan.Seat(Self) >= 4) _plan.TvSeat = _plan.Seat(Self);
            timeline.At(0, () => GeneratePartyMembers(PlayerSlot, PrepareActors), "准备一运小队");
        }

        private SimActor Actor(int seat) => Party[_plan.Slot(seat)];
        private Vector2 W(float x, float y) => _plan.World(new Vector2(x, y));
        private static Vector3 V(Vector2 p) => new Vector3(p.X, p.Y, 0);
        private double Now => Scheduler.ElapsedSeconds - _origin;
        private void D(SimTimeline t, double seconds, Action action, string label)
            => t.At(DeltaPlan.DeltaAt + seconds, action, label);
        private void Note(string message) => _host.LogSim("[一运 v0.40] " + message);
        private void Error(string message)
        {
            _mistakes++;
            _host.LogWarning(FormattableString.Invariant($"[一运判定 Δ{Now-DeltaPlan.DeltaAt:+0.00;-0.00;0.00}s] {message}"));
        }

        private void PrepareActors()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                if (slot == Self) continue;
                Party[slot].Pos = TankFormation(slot, false);
                Party[slot].Heading = DeltaPlan.Aim(Party[slot].Pos, DeltaPlan.Center);
                Party[slot].ConfigureBehavior(new SimActorBehaviorOptions { AttackTarget = false, DelayArrival = false, IdleRadius = 0, RouteAngleDegrees = 0 });
            }
            var ready = WhenAllActorsReady(3 + _helpers.Length, () => Scheduler.ScheduleAfter(0.3, BeginOpening, "初始演员就绪"));
            Spawn(15720, 12257, new Vector2(97,100), 0, false, actor => { _male = actor; ready(); });
            Spawn(15722, 12258, new Vector2(103,100), 0, false, actor => { _female = actor; ready(); });
            Spawn(15716, 7640, W(-45,0), _plan.Heading(Math.PI / 2), false, actor => { _laser = actor; ready(); });
            SpawnHelpers(_helpers, V(DeltaPlan.Center), ready, 12257);
        }

        private void BeginOpening()
        {
            if (Opener != 1) { StartMechanic(); return; }
            var entrance = new SimTimeline();
            entrance.At(7.344, () => { _male.ExecuteActionEffect(0x7B85,_male); _female.ExecuteActionEffect(0x7B86,_female); }, "双人登场");
            entrance.At(13.492,StartMechanic,"开场转移");
            Play(entrance);
        }
        private void SpawnTrio()
        {
            // 只在本体实际可见阶段加载；9020和视觉组模型均为0，眼睛画面由场地动画负责。
            Spawn(15724,7695,W(0,20),_plan.Heading(Math.PI),false, actor=>
            { _bug=actor; Animation(actor,0x1E43); },0x10);
            Spawn(14669,7636,W(0,-20),_plan.Heading(0),false, actor=>
            { _omega=actor; Animation(actor,0x1E43); });
        }
        private static Vector2 TankFormation(int slot, bool swapped)
        {
            if (slot < 2) return (slot == 0) ^ swapped ? new Vector2(100,94.8f) : new Vector2(93,96.4f);
            return new Vector2(100+(slot-4.5f)*0.9f,105.5f);
        }
        private void RegroupTanks()
        {
            for(var slot=0;slot<8;slot++) MoveWorld(slot,TankFormation(slot,true),DeltaPlan.DeltaAt+64.9,DeltaPlan.DeltaAt+82);
        }
        private void Spawn(uint baseId, uint nameId, Vector2 pos, float heading, bool targetable,
            Action<SimActor> ready, byte animation = 0)
        {
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId, BNpcNameId = nameId, Level = 90,
                Pos = V(pos), Heading = heading, Targetable = targetable,
                EnemyListVisibility = baseId == 15720 ? (bool?)null : false, AnimationState = animation,
                MaxHealthPoints = baseId == 15720 ? 13707136u : 10380000u,
            }, actor =>
            {
                actor.FollowTopEnmity = EnmityFollowMode.Disabled;
                ready(actor);
            });
        }
        private static void Animation(SimActor actor, uint id)
        { if (actor != null && actor.IsActive) actor.ActorControl(ActorControlCategory.PlayActionTimeline, id); }
        private static void Place(SimActor actor, Vector2 pos, float heading)
        { if (actor != null && actor.IsActive) actor.ActorSetPos(V(pos), heading); }
        private SimActor Helper(int index, Vector2 pos, float heading = 0)
        { var actor = _helpers[index]; Place(actor, pos, heading); return actor; }
        private void Move(int seat, Vector2 local, double arrival, double hold, float tolerance = 0.12f)
        {
            var slot = _plan.Slot(seat);
            if (slot == Self || !Party[slot].IsActive) return;
            Party[slot].MoveForMechanic(SimPosition.Ellipse(_plan.World(local), tolerance),
                _origin + DeltaPlan.DeltaAt + arrival, _origin + DeltaPlan.DeltaAt + Math.Max(arrival, hold), urgent: true);
        }
        private void MoveWorld(int slot, Vector2 position, double arrival, double hold)
        {
            if (slot == Self || !Party[slot].IsActive) return;
            Party[slot].MoveForMechanic(SimPosition.Ellipse(position,0.12f), _origin + arrival, _origin + Math.Max(arrival,hold), urgent:true);
        }

        private void StartMechanic()
        {
            _origin = Scheduler.ElapsedSeconds;
            EntityManager.SetPartyEnmity(_male, 100,90,30,30,50,50,50,50);
            Note("已生成小队。自机手动操作，AI按机制移动。场外眼睛、光头和蟑螂使用统一旋转坐标。");
            var t = new SimTimeline();
            // 原日志21:59:52.648瞬移退场动画为压缩开场的0秒，开场间隔保留实测值。
            t.At(0, () => { Animation(_male,0x1E39); Animation(_female,0x1E39); }, "M/F退场");
            t.At(2.14, () =>
            {
                if (_female.IsActive) EntityManager.Delete(_female);
                Place(_male,DeltaPlan.Center,(float)Math.PI); Animation(_male,0x1E43); _male.SetTargetable(true);
                _male.FollowTopEnmity=EnmityFollowMode.MoveAndFace;
            }, "M移至场中");
            t.At(6.327, () => SolarCast(0), "第一次太阳射线");
            t.At(11.310, () => SolarHit(0,0x81AC), "第一段死刑");
            t.At(14.472, () => SolarHit(0,0x7B01), "第二段死刑");
            t.At(17.498, () => SolarHit(0,0x7C01), "死刑后续1");
            t.At(20.526, () => SolarHit(0,0x7C01), "死刑后续2");
            t.At(21.641, CloseSolar, "开场收尾动作");
            t.At(DeltaPlan.DeltaAt, () => _male.Cast(0x7B88u,castTime:4.7f,executeOnFinish:false), "德尔塔读条");
            D(t,4.989, () => {
                _male.ExecuteActionEffect(0x7B88,_male,hitTargets:Party,packetTargetCapacity:8);
                _male.FollowTopEnmity=EnmityFollowMode.MoveAndFace;
            }, "德尔塔结算");
            D(t,7.761, SpawnTrio, "场边双本体现身");
            D(t,8.063, EnterTrio, "本体显现与分线");
            D(t,DeltaPlan.SmellAt, AssignStatuses, "远近线及世界标记");
            D(t,8.20, () => { for(var s=0;s<8;s++) Move(s,DeltaPlan.Initial[s],14.5,18); }, "初始双排站位");
            D(t,15.322, () => _bug.ExecuteActionEffect(0x7B8C,_bug), "生成外设");
            D(t,DeltaPlan.FistSpawnAt, SpawnFists, "八只飞拳");
            D(t,18.309, () => _omega.ExecuteActionEffect(0x7F76,_omega), "手臂归档");
            D(t,17.2, SwapFistPositions, "外组按相邻拳色换位");
            D(t,20.7, PairGreenFists, "同侧绿线合拳");
            D(t,21.339, SpawnArms, "六只臂组显现");
            D(t,23.344, MarkArmDirections, "六臂旋向头标");
            D(t,24.100, () => EyeEffect(0x80,0x40), "眼睛蓄力场地特效");
            D(t,DeltaPlan.ActiveAt, ActivateLines, "回归方程生效");
            D(t,26.283, () => { for(var s=4;s<6;s++) Move(s,_plan.FistMeet(s),27.9,31.2); }, "内蓝断线后合拳");
            D(t,26.237, () =>
            {
                Place(_male,DeltaPlan.Center,0); _male.ActorControl(ActorControlCategory.SetModelAttributes,0x31);
                _male.ActorControl(ActorControlCategory.SetModelState,4); Animation(_male,0x1E43);
            }, "投盾M返场");
            D(t,26.816, () => EyeEffect(0x1000,1), "眼睛直线闪光");
            D(t,26.905, CastEyeLaser, "视觉组直线AOE");
            D(t,DeltaPlan.FistLockAt, LockFists, "飞拳锁定实际落点");
            D(t,DeltaPlan.TvStartAt, BeginTv, "Boss与玩家小电视读条");
            D(t,28.465, () => _omega.Cast(_plan.BossTvWest?0x7B96u:0x7B97u,castTime:9.7f,executeOnFinish:false),"光头电视读条");
            D(t,33.367, () => _male.ExecuteActionEffect(0x7B27,_male), "盾连击S动作");
            D(t,38.445, () => _omega.ExecuteActionEffect(_plan.BossTvWest?0x7B96u:0x7B97u,_omega),"光头小电视发动");
            D(t,28.509, () => _male.Cast(0x7B27u,castTime:4.6f,executeOnFinish:false), "盾连击S读条");
            D(t,DeltaPlan.FistHitAt, ResolveFists, "八拳爆炸与异色抵消");
            D(t,28.36, BaitArms, "六人引导转转手，内蓝到中");
            D(t,DeltaPlan.ShieldHitAt, ResolveShield, "随机最近两人投盾");
            D(t,DeltaPlan.ArmCastAt, CastArms, "超能脉冲方向锁定");
            for(var wave=0;wave<DeltaPlan.ArmTimes.Length;wave++)
            { var w=wave; D(t,DeltaPlan.ArmTimes[w],()=>ResolveArmWave(w),"六臂第"+(w+1)+"发"); }
            D(t,33.81, TvPartyPositions, "引导锁定后回电视/分摊位");
            D(t,38.18, FaceTv, "小电视AI转向");
            D(t,DeltaPlan.TvHitAt, ResolveTv, "Boss及玩家电视各打两人");
            D(t,DeltaPlan.StackHitAt, ResolveStack, "三名蓝线分摊");
            D(t,39.60, () => { for(var i=0;i<6;i++) Animation(_arms[i],DeltaPlan.ArmBases[i]==15718?0x1E3Au:0x1E39u); }, "六臂退场");
            D(t,42.10, () => { _armReleased=true;foreach(var arm in _arms) DeleteActor(arm); }, "回收六臂");
            D(t,43.504, () => DeleteActor(_omega), "回收光头");
            D(t,DeltaPlan.SwivelAt, BeginOnePass, "回旋炮与一传路线");
            D(t,41.830, () => EyeEffect(8,4), "场外眼睛特效退场");
            D(t,41.605, () => Animation(_omega,0x1E39), "光头退场");
            D(t,41.919, () => Animation(_male,0x1E39), "M短暂离场");
            D(t,46.25, BeginNearOuterBreak, "刻印消失后外绿靠近");
            D(t,48.10, PlaceWorldParty, "世界近远完整队形");
            D(t,50.451, () => Note("最后黄区：攻击2确认半场刀边缘。"), "回旋炮提示");
            D(t,DeltaPlan.SwivelHitAt, ResolveSwivel, "回旋炮命中");
            D(t,51.985, ReturnMale, "M返场准备太阳射线");
            D(t,56.172, () => { _male.SetTargetable(true); EntityManager.SetPartyEnmity(_male,90,100,30,30,50,50,50,50); _male.FollowTopEnmity=EnmityFollowMode.MoveAndFace; }, "M恢复可选");
            D(t,52.030, () => { Actor(4).RemoveStatus(3443); Actor(6).RemoveStatus(3442); }, "初始世界状态结束");
            for(var phase=0;phase<DeltaPlan.WorldTimes.Length;phase++)
            {var index=phase; D(t,DeltaPlan.WorldTimes[index],()=>ResolveWorld(index),"世界第"+(index+1)+"轮");}
            D(t,55.30, ReturnParty, "世界结束回中并保持最后一根绿线");
            D(t,54.613, () => Animation(_bug,0x1E39), "蟑螂退场");
            D(t,56.687, () => { DeleteActor(_bug); DeleteActor(_laser); }, "回收蟑螂与视觉组");
            D(t,60.10, () => { Move(0,new Vector2(-2.2f,1.5f),60.85,64);Move(1,new Vector2(2.2f,1.5f),60.85,64); }, "内绿末两秒靠近断线");
            D(t,61.65, RegroupTanks,"双T分开，人群回南");
            D(t,DeltaPlan.FinalSolarAt, () => SolarCast(1), "收尾太阳射线");
            D(t,70.255, () => SolarHit(1,0x81AC), "收尾死刑1");
            D(t,73.508, () => SolarHit(0,0x7B01), "收尾死刑换T");
            D(t,77.561, () => SolarHit(1,0x7C01), "收尾死刑后续");
            D(t,80.680, CloseSolar, "收尾动作");
            D(t,DeltaPlan.EndAt, EndDelta, "一运结束进入西格玛");
            Play(t);
        }

        private void CloseSolar()
        {
            _male.FollowTopEnmity=EnmityFollowMode.Disabled;
            _male.ExecuteActionEffect(0x7B42,_male);
            if(Vector2.DistanceSquared(_male.Pos,DeltaPlan.Center)>.01f) Place(_male,DeltaPlan.Center,(float)Math.PI);
        }
        private void SolarCast(int tank)
        {
            _male.FollowTopEnmity=EnmityFollowMode.Disabled;
            Party[tank].ActorControl(ActorControlCategory.TargetIcon,0x157,Party[tank].Id);
            _male.FaceNetwork(DeltaPlan.Aim(_male.Pos,Party[tank].Pos));
            _male.Cast(0x81ACu,target:Party[tank],castTime:4.7f,executeOnFinish:false);
            Note("太阳射线，双T换仇恨分担死刑。");
        }
        private void SolarHit(int tank,uint action)
        {
            if(action==0x7C01)
            {
                var top=EntityManager.GetPartyEnmityOrder(_male).FirstOrDefault(a=>a.IsActive);
                if(top!=null) _male.ExecuteActionEffect(action,top,hitTargets:new[]{top},packetTargetCapacity:8);
                return;
            }
            var target=Party[tank]; var hit=Party.Where(a=>Vector2.Distance(a.Pos,target.Pos)<=5).ToArray();
            _male.ExecuteActionEffect(action,target,hitTargets:hit,packetTargetCapacity:8);
            if(action==0x7B01) _male.FollowTopEnmity=EnmityFollowMode.MoveAndFace;
            if(hit.Length>1) Error("太阳射线与其他队员重叠，注意死刑范围。");
        }
        private void EnterTrio()
        {
            _male.FollowTopEnmity=EnmityFollowMode.Disabled;
            _male.SetTargetable(false); Animation(_male,0x1E39);
            EntityManager.SetCombatTarget(null);
            EyeEffect(2,1);
            var cardinal=new[]{"北","东","南","西"}[_plan.EyeQuarter];
            Note("眼在"+cardinal+"。以眼为12点，光头3点、蟑螂9点。你的分工为"+DeltaPlan.Label(_plan.Seat(Self))+"。");
        }
        private uint EyeMapSlot => _plan.EyeMapSlot;
        private void EyeEffect(ushort play,ushort save) => PlayMapEffect(EyeMapSlot,play,save);

        private void AssignStatuses()
        {
            for(var s=0;s<8;s++)
            {
                Actor(s).SetStatus(s<4?(ushort)3440:(ushort)3504,18);
                if(s==4) Actor(s).SetStatus(3443,44);
                if(s==6) Actor(s).SetStatus(3442,44);
                EntityManager.Mark(DeltaMarks[s], Actor(s).Id);
                _marks.Add(DeltaMarks[s]);
                Note(Roles[_plan.Slot(s)]+" — "+DeltaPlan.Label(s));
            }
            for(var p=0;p<4;p++) { Actor(_plan.PairA[p]).TetherTo(Actor(_plan.PairB[p]),p<2?200u:201u); _tetherOwned[p]=true; }
        }
        private void ActivateLines()
        {
            _activeLines=true;
            for(var s=0;s<8;s++)
            {
                Actor(s).RemoveStatus(s<4?(ushort)3440:(ushort)3504);
                Actor(s).SetStatus(s<4?(ushort)1672:(ushort)1673,s<4?36:12);
            }
            for(var p=0;p<4;p++)
            { Actor(_plan.PairA[p]).CancelTether();Actor(_plan.PairA[p]).TetherTo(Actor(_plan.PairB[p]),p<2?224u:225u); }
            CheckLines();
        }
        private void CheckLines()
        {
            if(!_activeLines) return;
            var rel=Now-DeltaPlan.DeltaAt;
            for(var p=0;p<4;p++)
            {
                if(_broken[p])continue;
                var a=Actor(_plan.PairA[p]);var b=Actor(_plan.PairB[p]);
                var distance=Vector2.Distance(a.Pos,b.Pos);
                var broke=DeltaPlan.InBreakRange(p,distance);
                if(broke) BreakLine(p);
                else if(rel>DeltaPlan.ActiveAt+(p<2?36:12))
                { Error("第"+(p+1)+"根"+(p<2?"绿":"蓝")+"线超时未解除。");BreakLine(p); }
            }
            if(_broken.Any(b=>!b))Scheduler.ScheduleAfter(0.08,CheckLines,"远近线距离检查");
        }
        private void BreakLine(int pair)
        {
            _broken[pair]=true;
            var a=Actor(_plan.PairA[pair]); var b=Actor(_plan.PairB[pair]);
            a.CancelTether(); _tetherOwned[pair]=false;
            a.RemoveStatus(pair<2?(ushort)1672:(ushort)1673);b.RemoveStatus(pair<2?(ushort)1672:(ushort)1673);
            var now=Now;
            if ((pair==2 && now-DeltaPlan.DeltaAt>28.2) || (pair==3 && !_broken[2]) || (pair==1 && now-DeltaPlan.DeltaAt<45.5) || (pair==0 && now-DeltaPlan.DeltaAt<58.0))
                Error("断线时机不符合莫灵喵次序：内蓝、外蓝、外绿、内绿。");
            if(now<_patchUntil)Error("两条线在约一秒内同时拉断，刻印叠加。");
            if(_doomTwoUntil.Any(end=>end>now))Error("尚有队员带破灭之印贰，断线过早，请错开。");
            _patchUntil=now+0.96;
            for(var slot=0;slot<8;slot++)
            {
                Party[slot].SetStatus(2530,0.96f,2);
                Party[slot].SetStatus(3516,0.96f,2);
            }
            var p1=a.Pos;var p2=b.Pos;
            Scheduler.ScheduleAfter(0.09,()=>
            {
                Helper(8,p1).ExecuteActionEffect(0x7B63,a,hitTargets:Party,packetTargetCapacity:8);
                Helper(9,p2).ExecuteActionEffect(0x7B63,b,hitTargets:Party,packetTargetCapacity:8);
            },"断线两端补丁");
            Note((pair<2?"绿":"蓝")+"线第"+(pair%2+1)+"组解除，间隔刻印约1秒。");
        }

        private void SpawnFists()
        {
            for(var s=0;s<8;s++)
            {
                var seat=s; var pos=Actor(s).Pos;
                Spawn(_plan.BlueFist[s]?15709u:15710u,_plan.BlueFist[s]?7696u:7697u,pos,
                    Actor(s).Heading,false,actor=>{ if(_fistsReleased) DeleteActor(actor); else _fists[seat]=actor; });
            }
            var seatSelf=_plan.Seat(Self);
            var change=seatSelf>=2 && seatSelf<=3 ? _plan.SwapGreen : seatSelf>=6 && _plan.SwapBlue;
            Note("八拳：外组比较同侧相邻内组。你"+(change?"需与同线队友交换":"保持原侧")+"，"+
                (seatSelf<4?"同侧内外绿贴合。":seatSelf<6?"等内蓝拉断后迅速找同侧外蓝。":"向中一步等内蓝贴合。"));
        }
        private void SwapFistPositions()
        {
            for(var s=2;s<4;s++) if(_plan.SwapGreen) Move(s,DeltaPlan.Initial[s^1],20.5,20.7);
            for(var s=6;s<8;s++) if(_plan.SwapBlue) Move(s,DeltaPlan.Initial[s^1],19.9,20.1);
        }
        private void PairGreenFists()
        {
            for(var s=0;s<4;s++)Move(s,_plan.FistMeet(s),22.8,31.2);
            for(var s=6;s<8;s++)Move(s,_plan.FistMeet(s),22.8,31.2);
        }
        private void LockFists()
        {
            for(var s=0;s<8;s++)
            {
                _fistSnapshot[s]=Actor(s).Pos;
                var fist=_fists[s]; if(fist==null||!fist.IsActive){Error("飞拳尚未就绪。");continue;}
                fist.Cast(0x7AFAu,omenPosition:V(_fistSnapshot[s]),castTime:2.7f,executeOnFinish:false);
            }
        }
        private void ResolveFists()
        {
            var consumed=new bool[8];
            for(var s=0;s<8;s++)
            {
                var fist=_fists[s];if(fist==null||!fist.IsActive)continue;
                var heading=DeltaPlan.Aim(fist.Pos,_fistSnapshot[s]);
                fist.FaceNetwork(heading);
                fist.ExecuteActionEffectAt(0x7AFA,V(_fistSnapshot[s]),heading,hitTargets:new SimActor[0],packetTargetCapacity:1);

            }
            for(var s=0;s<8;s++)
            {
                if(consumed[s])continue;
                var other=Enumerable.Range(0,8).Where(j=>j!=s&&!consumed[j]&&_plan.BlueFist[j]!=_plan.BlueFist[s])
                    .OrderBy(j=>Vector2.DistanceSquared(_fistSnapshot[s],_fistSnapshot[j])).DefaultIfEmpty(-1).First();
                if(other>=0&&Vector2.Distance(_fistSnapshot[s],_fistSnapshot[other])<2.2f)
                { consumed[s]=true;consumed[other]=true; }
                else Error(Roles[_plan.Slot(s)]+"的飞拳未与异色飞拳重合。");
            }
            Scheduler.ScheduleAfter(3.085,()=>{_fistsReleased=true;for(var s=0;s<8;s++)DeleteActor(_fists[s]);},"回收飞拳");
        }

        private void SpawnArms()
        {
            for(var i=0;i<6;i++)
            {
                var index=i; var p=_plan.World(DeltaPlan.Arms[i]);
                Spawn(DeltaPlan.ArmBases[i],DeltaPlan.ArmNames[i],p,DeltaPlan.Aim(p,DeltaPlan.Center),false,actor=>
                { if(_armReleased){DeleteActor(actor);return;} _arms[index]=actor;Animation(actor,DeltaPlan.ArmBases[index]==15718?0x1E44u:0x1E43u); });
            }
        }
        private void MarkArmDirections()
        {
            for(var i=0;i<6;i++)
                if(_arms[i]!=null&&_arms[i].IsActive)
                    _arms[i].ActorControl(ActorControlCategory.TargetIcon,_plan.ClockwiseArm[i]?0x9Du:0x9Cu,_arms[i].Id);
        }
        private void BaitArms()
        {
            for(var s=0;s<8;s++)
            {
                var arm=_plan.ArmIndex(s);
                if(arm>=0)Move(s,_plan.ArmBait(arm),33.3,36.15);
                else Move(s,new Vector2(s==4?-4.8f:4.8f,0),33.1,34.0);
            }
            Note("六人引导转转手，面向场外橙左蓝右。内蓝两人场中分开准备投盾。");
        }
        private void CastArms()
        {
            for(var i=0;i<6;i++)
            {
                var arm=_arms[i];if(arm==null||!arm.IsActive){Error("手臂未就绪");continue;}
                var target=Party.OrderBy(a=>Vector2.DistanceSquared(a.Pos,arm.Pos)).First();
                _armHeading[i]=DeltaPlan.Aim(arm.Pos,target.Pos);
                arm.FaceNetwork(_armHeading[i]);
                arm.Cast(0x7B70u,omenHeading:_armHeading[i],castTime:2.2f,executeOnFinish:false);
            }
        }
        private void ResolveArmWave(int wave)
        {
            for(var i=0;i<6;i++)
            {
                var arm=_arms[i];if(arm==null||!arm.IsActive)continue;
                var h=DeltaPlan.Normalize(_armHeading[i]+(float)((_plan.ClockwiseArm[i]?1:-1)*wave*Math.PI/9));
                var action=wave==0?0x7B70u:0x7B71u;
                var area=ActionArea.FromAction(action);
                var hit=Party.Where(a=>area.Contains(a.JudgementPosition,arm.Pos,h)).ToArray();
                arm.FaceNetwork(h);arm.ExecuteActionEffectAt(action,V(arm.Pos),h,hitTargets:hit,packetTargetCapacity:8);
                if(hit.Any(a=>a==Party[Self]))Error("被转转手第"+(wave+1)+"发扫中。");
            }
        }
        private void CastEyeLaser()
        {
            Place(_laser,W(-45,0),_plan.Heading(Math.PI/2));
            _laser.Cast(0x7B21u,castTime:1,executeOnFinish:false);
            Scheduler.ScheduleAfter(1.294,()=>
            {
                var area=ActionArea.FromAction(0x7B21);
                var hit=Party.Where(a=>area.Contains(a.JudgementPosition,_laser.Pos,_laser.Heading)).ToArray();
                _laser.ExecuteActionEffectAt(0x7B21,V(_laser.Pos),_laser.Heading,hitTargets:hit,packetTargetCapacity:8);
                if(hit.Any(a=>a==Party[Self]))Error("过早进入眼睛直线范围。");
            },"光学射线命中");
        }

        private void BeginTv()
        {
            Actor(_plan.TvSeat).SetStatus(_plan.PlayerTvLeft?(ushort)3453:(ushort)3452,10.069f);

            Note("小电视点名"+Roles[_plan.Slot(_plan.TvSeat)]+"，以光头为正前，Boss屏幕在"+(_plan.BossTvWest?"左":"右")+"半场。分摊组三蓝去相反半场。");
            if(_plan.Slot(_plan.TvSeat)==Self)
                Note("你是"+(_plan.PlayerTvLeft?"左":"右")+"侧发射的小电视，"+(_plan.PlayerTvLeft==_plan.BossTvWest?"背对":"面向")+"光头，让屏幕只扫安全半场的两名绿线。");
        }
        private void ResolveShield()
        {
            var closest=Enumerable.Range(0,8).OrderBy(s=>Vector2.DistanceSquared(Actor(s).Pos,DeltaPlan.Center)).Take(2).ToArray();
            _plan.ShieldSeat=closest[Random.Next(closest.Length)];
            var victim=Actor(_shieldSeat);
            var hit=Party.Where(a=>Vector2.Distance(a.Pos,victim.Pos)<=5).ToArray();
            _male.ExecuteActionEffect(0x7B28,victim,hitTargets:hit,packetTargetCapacity:8);
            foreach(var a in hit)DoomTwo(a);
            if(hit.Length!=1)Error("投盾命中"+hit.Length+"人，应只有被点名者。");
            if(_shieldSeat<4||_shieldSeat>5)Error("盾连击由最近两人引导，本次未由内蓝正确引导。");
            Note("投盾给"+Roles[_plan.Slot(_shieldSeat)]+"，该玩家去光头正点附近，其余三蓝准备分摊。");
        }
        private void TvPartyPositions()
        {
            for(var s=0;s<8;s++)Move(s,_plan.TvPosition(s),38.0,40.0);
        }
        private void FaceTv()
        {
            var actor=Actor(_plan.TvSeat);
            if(_plan.Slot(_plan.TvSeat)!=Self)
                actor.FaceNetwork(_plan.Heading(_plan.TvFace()));
        }
        private void ResolveTv()
        {
            var tv=Actor(_plan.TvSeat);
            tv.RemoveStatus(_plan.PlayerTvLeft?(ushort)3453:(ushort)3452);
            var bossCandidates=Enumerable.Range(0,8).Where(s=>_plan.BossTvWest?_plan.Local(Actor(s).Pos).X<0:_plan.Local(Actor(s).Pos).X>0)
                .OrderBy(s=>Vector2.DistanceSquared(Actor(s).Pos,_omega.Pos)).Take(2).ToArray();
            var shot=tv.Heading+(_plan.PlayerTvLeft?(float)(Math.PI/2):(float)(-Math.PI/2));
            var dir=new Vector2((float)Math.Sin(shot),(float)Math.Cos(shot));
            var playerCandidates=Enumerable.Range(0,8).Where(s=>s!=_plan.TvSeat&&Vector2.Dot(Actor(s).Pos-tv.Pos,dir)>0)
                .OrderBy(s=>Vector2.DistanceSquared(Actor(s).Pos,tv.Pos)).Take(2).ToArray();
            if (Enumerable.Range(0,8).Count(s=>s!=_plan.TvSeat && Vector2.Dot(Actor(s).Pos-tv.Pos,dir)>0)!=2)
                Error("玩家电视应只覆盖两名绿线。检查朝向和站位是否比同组队友更靠外。");
            var all=new HashSet<int>();
            int sourceIndex=0;
            foreach(var seat in bossCandidates.Concat(playerCandidates))
            {
                if(!all.Add(seat))Error("同一玩家被两次小电视覆盖。");
                var target=Actor(seat);var from=sourceIndex<bossCandidates.Length?_omega.Pos:tv.Pos;var src=Helper(sourceIndex++,from,DeltaPlan.Aim(from,target.Pos));
                var hit=Party.Where(a=>Vector2.Distance(a.Pos,target.Pos)<=7).ToArray();
                src.ExecuteActionEffect(0x7B6D,target,hitTargets:hit,packetTargetCapacity:8);
                foreach(var a in hit) { DoomTwo(a); a.SetStatus(2941,4.96f); }
            }
            if(all.Count!=4||all.Any(s=>s>=4))Error("电视应覆盖4名绿线玩家，目前目标分配不符。");
            Note("电视结算。电视伤害不增加潜能量，潜能量来自后续你好世界。");
        }
        private void ResolveStack()
        {
            var target=Party.OrderBy(a=>Vector2.DistanceSquared(a.Pos,DeltaPlan.Center)).First();
            var hit=Party.Where(a=>Vector2.Distance(a.Pos,target.Pos)<=6).ToArray();
            _male.ExecuteActionEffect(0x7B29,target,hitTargets:hit,packetTargetCapacity:8);
            foreach(var a in hit)DoomTwo(a);
            if(hit.Length!=3||hit.Contains(Actor(_shieldSeat))||Enumerable.Range(0,4).Any(s=>hit.Contains(Actor(s))))Error("能量投射应由未吃盾的3名蓝线分摊。");
        }
        private void DoomTwo(SimActor actor)
        {
            var slot=Party.IndexOf(actor);
            if(slot>=0)
            {
                if(_doomTwoUntil[slot]>Now)Error(Roles[slot]+"重复获得破灭之印贰。");
                _doomTwoUntil[slot]=Now+6.96;
            }
            actor.SetStatus(2534,6.96f,1);
        }

        private void BeginOnePass()
        {
            // 实战263读条朝向相对本体内向旋转90°，264结算恢复内向；动画显示包括转身。
            _bug.Cast(_plan.SafeWest?0x7B94u:0x7B95u,omenHeading:_plan.Heading(_plan.SafeWest?Math.PI/2:-Math.PI/2),
                omenDelay:8.70f,castTime:9.7f,executeOnFinish:false);
            for(var s=0;s<8;s++)
            {
                if(s==2||s==3)continue;
                Move(s,_plan.OnePass(s),47.5,54.8);
            }
            Note("回旋炮一传，安全侧"+(_plan.SafeWest?"靠眼":"远眼")+"。你要"+DeltaPlan.PassHint(_plan.Seat(Self))+"。");
        }
        private void BeginNearOuterBreak()
        {
            var sign=_plan.SafeWest?-1f:1f;
            Move(2,new Vector2(sign*9.5f,11.5f),47.5,48.1);
            Move(3,new Vector2(sign*9.7f,11.7f),47.5,48.1);
        }
        private void PlaceWorldParty()
        {
            for(var s=0;s<8;s++)Move(s,_plan.OnePass(s),50.2,54.8);
        }
        private void ResolveSwivel()
        {
            var hit=Party.Where(a=>DeltaPlan.InSwivel(_plan.Local(a.JudgementPosition),_plan.SafeWest)).ToArray();
            _bug.ExecuteActionEffectAt(_plan.SafeWest?0x7B94u:0x7B95u,V(_bug.Pos),_plan.Heading(Math.PI),hitTargets:hit,packetTargetCapacity:8);
            if(hit.Contains(Party[Self]))Error("回旋炮仍在危险半场，请观察最后一秒黄区。");
        }
        private void ReturnMale()
        {
            Place(_male,DeltaPlan.Center,(float)Math.PI);
            _male.ActorControl(ActorControlCategory.SetModelState,0);
            _male.ActorControl(ActorControlCategory.SetModelAttributes,0x32);
            Animation(_male,0x1E43);
        }
        private void ResolveWorld(int step)
        {
            if(step==0)
            {
                _worldCurrent[0]=6;_worldCurrent[1]=4;
                _worldVisited[0].Clear();_worldVisited[1].Clear();
            }
            var next=new int[2];var centers=new Vector2[2];
            for(var chain=0;chain<2;chain++)
            {
                var carrier=_worldCurrent[chain];
                if(step>0)
                {
                    var prior=Actor(carrier).Pos;
                    var possible=Enumerable.Range(0,8).Where(s=>!_worldVisited[chain].Contains(s));
                    next[chain]=chain==0?possible.OrderBy(s=>Vector2.DistanceSquared(Actor(s).Pos,prior)).First():
                        possible.OrderByDescending(s=>Vector2.DistanceSquared(Actor(s).Pos,prior)).First();
                }
                else next[chain]=carrier;
                centers[chain]=Actor(next[chain]).Pos;
            }
            for(var chain=0;chain<2;chain++)
            {
                var seat=next[chain];var target=Actor(seat);var slot=_plan.Slot(seat);
                var action=chain==0?(step==0?0x7B89u:0x7B8Au):(step==0?0x8110u:0x8111u);
                var radius=step==0?8f:4f;
                var hit=Party.Where(a=>Vector2.Distance(a.Pos,centers[chain])<=radius).ToArray();
                var from=step==0?centers[chain]:_previousWorld[chain];
                var src=Helper(4+chain+2*(step%2),from,DeltaPlan.Aim(from,centers[chain]));
                _previousWorld[chain]=centers[chain];
                src.ExecuteActionEffect(action,target,hitTargets:hit,packetTargetCapacity:8);
                foreach(var a in hit)
                {
                    var i=Party.IndexOf(a);
                    if(_potential[i]>0)Error(Roles[i]+"重复吃到你好世界。");
                    _potential[i]++;
                    a.SetStatus(3444,0,(ushort)_potential[i]); a.SetStatus(2941,4.96f);
                }
                if(hit.Length!=1)Error("世界"+(chain==0?"近":"远")+"第"+(step+1)+"轮命中"+hit.Length+"人，应只命中一人。");
                if(step>0 && seat != (chain==0 ? step+1 : step-1))Error("传递目标与莫灵喵一传分工不符，请检查间距。");
                _worldCurrent[chain]=seat;_worldVisited[chain].Add(seat);
                Note((chain==0?"近":"远")+"世界第"+(step+1)+"次命中 "+Roles[slot]+"。");
            }
            if(step==2&&_potential.Count(v=>v>0)!=6)Error("一运应该有6名玩家获得潜能量。");
        }
        private void ReturnParty()
        {
            ClearMarkers();
            for(var s=0;s<8;s++)
            {
                if(s==0)Move(s,new Vector2(-2.5f,7),58.5,60.1);
                else if(s==1)Move(s,new Vector2(2.5f,-7),58.5,60.1);
                else Move(s,new Vector2((s-4.5f)*0.75f,4.5f),58.5,64.5);
            }
        }
        private void EndDelta()
        {
            _activeLines=false;
            for(var p=0;p<4;p++)if(!_broken[p])Error("结束时仍有未解除的连线。");
            Note("一运时间轴结束，记录"+_mistakes+"项练习错误提示，"+_potential.Count(v=>v>0)+"人获得潜能量。");
            ClearMarkers();
            AfterDelta((int[])_potential.Clone());
        }
        private void ClearMarkers()
        {
            foreach(var mark in _marks.ToArray())
            {
                try { EntityManager.Mark(mark,SimCombatLog.NoTarget); _marks.Remove(mark); }
                catch(Exception ex){ _host.LogWarning("[一运] 头标回收失败："+ex.Message); }
            }
        }
        private void DeleteActor(SimActor actor) { if(actor!=null&&actor.IsActive)EntityManager.Delete(actor); }
        protected override void OnStop()
        {
            if(_male?.IsActive==true) _male.FollowTopEnmity=EnmityFollowMode.Disabled;
            _activeLines=false;
            if (_plan != null && Party.Count==8)
                for(var p=0;p<4;p++)
                {
                    if(!_tetherOwned[p]) continue;
                    try { var source=Actor(_plan.PairA[p]); if(source!=null&&source.IsActive)source.CancelTether(); }
                    catch(Exception ex){_host.LogWarning("[一运] 连线回收失败："+ex.Message);}
                }
            ClearMarkers();
        }

        protected void ReleaseDelta()
        {
            // 阶段切换只释放本阶段的演员，保留小队、职能、潜能量和同一随机源。
            _activeLines=false;
            for(int p=0;p<4;p++)
                if(_tetherOwned[p]) { Actor(_plan.PairA[p]).CancelTether(); _tetherOwned[p]=false; }
            EntityManager.SetCombatTarget(null);
            foreach(var actor in _helpers.Concat(_arms).Concat(_fists)) DeleteActor(actor);
            DeleteActor(_male); DeleteActor(_female); DeleteActor(_bug); DeleteActor(_omega); DeleteActor(_laser);
        }
    }
}
