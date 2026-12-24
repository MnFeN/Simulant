using Simulant.Core.Entity;
using Simulant.Game;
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
        private SimActor anchor;
        // 0..3: alternating opposite casts; 4..7 and 12..23: two overlapping sets of eight drops.
        // 8..11: towers/lines, then missiles/stacks, then tank cones; 0..2 also reused after fire.
        private readonly SimActor[] helpers = new SimActor[24];
        private readonly HashSet<MarkerType> owned = new HashSet<MarkerType>();
        private static Vector3 V(Vector2 p) => new Vector3(p, 0);
        private readonly EventObject[] towers = new EventObject[2];
        private static float Aim(Vector2 p) => (float)Math.Atan2(p.X - Center.X, p.Y - Center.Y);
        private SimActor Place(int index, Vector2 p, float heading = 0)
        {
            var actor = helpers[index];
            actor.ActorSetPos(V(p), heading);
            return actor;
        }
        private void PrepareStage()
        {
            var ready = WhenAllActorsReady(helpers.Length + 1,
                () => Scheduler.ScheduleAfter(.3, StartCourse, "P1 演员就绪"));
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 15708, BNpcNameId = 7695, Level = 90,
                MaxHealthPoints = RaidBattle.P1Max, // ModelChara and faction come from the local BNpcBase row.
                Targetable = true, EnemyListVisibility = null, Pos = V(Center), Heading = (float)Math.PI
            }, actor =>
            {
                anchor = actor;
                actor.FollowTopEnmity = EnmityFollowMode.Disabled;
                ready();
            });
            SpawnHelpers(helpers, V(Center), ready);
        }
        private void Mark(MarkerType type, int slot)
        {
            EntityManager.Mark(type, Party[slot].Id);
            owned.Add(type);
        }
        private void Unmark(MarkerType type)
        {
            if (!owned.Contains(type)) return;
            EntityManager.Mark(type, SimCombatLog.NoTarget);
            owned.Remove(type);
        }
        private void ClearMarks()
        {
            foreach (var mark in new List<MarkerType>(owned))
            {
                try { EntityManager.Mark(mark, SimCombatLog.NoTarget); owned.Remove(mark); }
                catch(Exception ex) { _host.LogWarning("[P1] 头标回收失败：" + ex.Message); }
            }
        }
        protected override void OnStop()
        {
            _battle?.Stop();
            ReleaseLines();
            ClearTowers();
            ClearMarks();
        }
        private static string Side(bool high) => high ? "高" : "低";
        // Formation and recovery: numbered fan positions west to east, tanks bind 1/2.
        private static readonly MarkerType[] Numbers = { MarkerType.Attack1, MarkerType.Attack2,
            MarkerType.Attack3, MarkerType.Attack4, MarkerType.Attack5, MarkerType.Attack6 };
        private void FormationMarks(bool end)
        {
            ClearMarks();
            Mark(MarkerType.Bind1, 0); Mark(MarkerType.Bind2, 1);
            for (int i = 0; i < 6; ++i) Mark(Numbers[i], P1Course.SpreadSlot(i));
            Note(end ? "双坦锁链1/2，攻击1–6从西经南到东。红标时攻击1–3为当批，4–6待机。" : "整队标：双坦锁链1/2，非坦攻击1–6；等机制分组换标。");
        }
        private static readonly MarkerType[] LowSigns = { MarkerType.Attack5, MarkerType.Attack6, MarkerType.Attack7, MarkerType.Attack8 };
        private static MarkerType PairSign(P1Pairs pairs, int slot)
        {
            int index = pairs.Number(slot)-1;
            return pairs.High(slot) ? Numbers[index] : LowSigns[index];
        }
        private void PairMarks(P1Pairs pairs, bool announce = true)
        {
            ClearMarks();
            for (int slot = 0; slot < 8; slot++) Mark(PairSign(pairs, slot), slot);
            if (announce) Note("攻击 1–4 为高，5–8 为低（减 4 得号码）。本人 " + pairs.Number(Self) + " 号" + Side(pairs.High(Self)) + "。");
        }
        // 21:7BFD relative to 20:7B03. Use the same calibration draw as AI damage/mitigation.
        // A swing is an opportunity, not an assigned target: threat and death are read at execution.
        private void ScheduleAutos(SimTimeline pull, int sample)
        {
            double[] times;
            switch (sample)
            {
                case 1: times = new[] { -7.144, -4.107, -1.070, 7.001 }; break;
                case 3: times = new[] { -7.144, -4.111, -1.073, 5.983, 9.018 }; break;
                case 4: times = new[] { -7.116, -4.072, -1.072, 7.029 }; break;
                case 5: times = new[] { -10.174, -7.143, -4.110, -1.072, 7.011 }; break;
                case 8: times = new[] { -7.135, -4.102, -1.069, 7.007 }; break;
                case 9: times = new[] { -7.119, -4.097, -1.067, 6.989 }; break;
                case 10: times = new[] { -10.143, -7.124, -4.089, -1.063, 5.982, 8.999 }; break;
                case 12: times = new[] { -10.143, -7.115, -4.092, -1.067, 5.958, 8.982 }; break;
                case 13: times = new[] { -7.118, -4.094, -1.067, 5.969, 8.999 }; break;
                case 14: times = new[] { -10.161, -7.129, -4.099, -1.070, 5.965, 8.996 }; break;
                default: times = new[] { -7.130, -4.100, -1.070, 7.000 }; break;
            }
            foreach (double at in times) pull.At(P1Course.PullLead + at, OpeningAuto, "欧米茄普攻");
        }
        private void OpeningAuto()
        {
            if (!anchor.IsActive || _battle.Cleared) return;
            var target = Array.Find(EntityManager.GetPartyEnmityOrder(anchor), a => a.IsActive && a.Entity.HP > 0);
            if (target == null) return;
            int slot = Party.IndexOf(target);
            if (slot < 0) return;
            Vector2 pos = target.JudgementPosition;
            float facing = Vector2.DistanceSquared(pos, Center) > .01f ? Aim(pos) : anchor.Heading;
            anchor.FaceNetwork(facing);
            anchor.ExecuteActionEffect(0x7BFDu, target, facing, hitTargets:new[]{target}, packetTargetCapacity:1);
            _battle.Hit(0x7BFDu, new[] { slot });
        }
        private static readonly ushort[] NumberStatus = { 0xBBC, 0xBBD, 0xBBE, 0xD7B };
        private static readonly ushort[] MissileStatus = { 0xD60, 0xDA7, 0xDA8, 0xDA9 };
        private void PartyStatus(int slot, ushort id, float seconds)
        {
            if (Alive(slot)) Party[slot].SetStatus(id, seconds, source:anchor);
        }
        private void ClearNumber(int slot, int number)
        {
            if (Party[slot].IsActive) Party[slot].RemoveStatus(NumberStatus[number-1], anchor);
        }
        private void BossEffect(uint id) => anchor.ExecuteActionEffect(id, anchor, hitTargets:new[]{anchor}, packetTargetCapacity:1);
        private void Stage(SimTimeline t)
        {
            t.At(0, () => anchor.Cast(0x7B03u, castTime:3.7f, executeOnFinish:false), "循环程序");
            t.At(3.973, () => BossEffect(0x7B03u), "循环程序结算");
            t.At(4.728, () =>
            {
                PairMarks(plan.Loop.Pairs);
                for (int i = 0; i < 8; i++)
                {
                    int n = plan.Loop.Pairs.Number(i);
                    PartyStatus(i, 0xD80, 16 + 9 * (n - 1));
                    PartyStatus(i, NumberStatus[n-1], 9999);
                }
                Note("持线时临时显示锁链1/2，交出后恢复号码。按号码踩塔，隔两轮接线。高从 A 顺找，低从 D 逆找。");
            }, "循环分组");
            t.At(10.119, () => anchor.Cast(0x7B07u, castTime:7.6f, executeOnFinish:false), "循环程序续读");
            t.At(17.996, () => BossEffect(0x7B07u), "循环程序续读结算");
            t.At(45.42, () => FormationMarks(false), "回中整队");
            t.At(P1Course.FireCast, () => anchor.Cast(0x7B0Bu, castTime:4.7f, executeOnFinish:false), "全能之主");
            t.At(P1FireRoute.MarkSeconds, () =>
            {
                BossEffect(0x7B0Bu);
                for (int i = 0; i < 8; ++i)
                {
                    int n = plan.Fire[i].Number, split = plan.Fire[i].SplitNumber;
                    PartyStatus(i, MissileStatus[n-1], (float)P1FireRoute.Countdown(n));
                    PartyStatus(i, NumberStatus[n-1], 9999);
                    PartyStatus(i, (ushort)(0xDB3 + split - 1), (float)P1FireRoute.Countdown(split));
                }
                PairMarks(plan.FirePairs);
                var r = plan.Fire[Self];
                Note($"导弹第 {r.Number} 轮，直线点名第 {r.SplitNumber} 轮。非导弹轮都要分摊。");
            }, "火追点名");
            t.At(P1FireRoute.FirstCastSeconds, () =>
            {
                var r = plan.Fire[Self];
                anchor.ActorControl(ActorControlCategory.TargetIcon, plan.Clockwise ? 0x9Du : 0x9Cu, anchor.Id);
                Note("首喷 " + P1Course.Axes[plan.Axis] + (plan.Clockwise ? " 顺转" : " 逆转") +
                     "，先去 " + (plan.Axis == 0 ? (r.IsHigh ? "西" : "东") : (r.IsHigh ? "北侧" : "南侧")) + " 安全半区，之后跟转。");
            }, "首喷分区");
            t.At(90.8, () => FormationMarks(true), "末段站位标");
            t.At(P1Course.Enrage, () =>
            {
                if (_battle.Cleared) return;
                Note("狂暴读条，继续输出！");
                anchor.Cast(0x7AF8u, castTime:4.7f, executeOnFinish:false);
            }, "狂暴提示");
        }
    }
}
