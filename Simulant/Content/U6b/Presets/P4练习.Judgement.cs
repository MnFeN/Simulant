using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Presets.P4Wave;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P4Logic
    {
        // All beams at one timestamp share one read of the party, including the manual player's judgement history.
        private Vector2[] Snapshot() => Slots.Select(s => Party[s].JudgementPosition).ToArray();
        private SimActor[] Actors(IEnumerable<int> slots) => slots.Select(s => Party[s]).ToArray();
        private string Names(IEnumerable<int> slots) => string.Join("/", slots.Select(s => s == Self ? Roles[s] + "(你)" : Roles[s]));
        private void Check(string label, Vector2[] pos, params string[] problems)
        {
            var issues = problems.Where(p => !string.IsNullOrEmpty(p)).ToList();
            var outside = Slots.Where(s => !InArena(pos[s])).ToArray();
            if (outside.Length != 0) issues.Add("出界 " + Names(outside));
            if (issues.Count == 0) return;
            _errors++;
            Note(label + "：" + string.Join("；", issues), true);
        }

        private void LockLines(P4Round round)
        {
            var pos = Snapshot();
            foreach (int s in Slots)
            {
                _locked[s] = Ray(pos[s]);
                float h = Heading(_locked[s]);
                _emitters[s].ActorSetPos(Origin, h);
                _emitters[s + 8].FaceNetwork(h); // 提前转好八线的瞬发源，避免出炮时还在从旧方向插值。
                _emitters[s].Cast(0x7B80u, target: _emitters[s], omenHeading: h, castTime: 5, executeOnFinish: false);
            }
            var wrong = Slots.Where(s => !InLane(pos[s], s)).ToArray();
            Check($"第{round.Index + 1}轮锁向", pos, wrong.Length == 0 ? null :
                "分散位错误 " + Names(wrong) + (wrong.Contains(Self) ? "，应在" + Lane(Self) + "、12~16米之间" : ""));
        }

        // heading 参数只写技能包，不能代替原生发射器转向。让动画与本次命中使用同一条射线。
        private void FireBeam(uint action, int target, Vector2 ray, int[] hits)
        {
            var emitter = _emitters[8 + target];
            float heading = Heading(ray);
            emitter.FaceNetwork(heading);
            emitter.ExecuteActionEffect(action, Party[target], heading, Actors(hits), 8);
        }

        private void ResolveSpread(P4Round round)
        {
            var pos = Snapshot();
            var clips = new HashSet<int>();
            foreach (int s in Slots)
            {
                var hits = Hits(pos, _locked[s]);
                foreach (int other in hits.Where(x => x != s)) { clips.Add(s); clips.Add(other); }
                FireBeam(0x7B7Eu, s, _locked[s], hits);
            }
            var early = Slots.Where(s => !InLine(pos[s], _locked[s]) || !InLane(pos[s], s)).ToArray();
            Check($"第{round.Index + 1}轮分散", pos,
                clips.Count == 0 ? null : "八线重叠 " + Names(clips.OrderBy(s => s)),
                early.Length == 0 ? null : "未保持分散位 " + Names(early));
        }

        private void ResolveRepeat(P4Round round)
        {
            var pos = Snapshot();
            var clipped = new HashSet<int>();
            foreach (int s in Slots)
            {
                var hits = Hits(pos, _locked[s]);
                clipped.UnionWith(hits);
                _emitters[s].ExecuteActionEffectAt(0x7B80u, Origin, Heading(_locked[s]), hitTargets: Actors(hits), packetTargetCapacity: 8);
            }
            Check($"第{round.Index + 1}轮旧线", pos, clipped.Count == 0 ? null : "旧线命中 " + Names(clipped.OrderBy(s => s)));
        }

        private void ResolveStack(P4Round round)
        {
            var pos = Snapshot();
            var problems = new List<string>();
            int[] coverage = new int[8];
            foreach (int side in new[] { -1, 1 })
            {
                int target = round.Target(side);
                var ray = Ray(pos[target]); // Stack lines aim through the actual mark, not the nominal safe point.
                int[] hits = Hits(pos, ray);
                foreach (int s in hits) coverage[s]++;
                FireBeam(0x7B7Fu, target, ray, hits);
                if (!hits.SequenceEqual(round.Group(side)))
                    problems.Add($"{SideName(side)}线 {Roles[target]} 实到{hits.Length}/4 [{Names(hits)}]");
            }
            int[] missing = Slots.Where(s => coverage[s] != 1).ToArray();
            if (missing.Length != 0) problems.Add("漏摊或双吃 " + Names(missing));
            var wrong = Slots.Where(s => !InStack(pos[s], round.StackSide(s))).ToArray();
            if (wrong.Length != 0) problems.Add("分摊站错 " + Names(wrong) + "；本轮 " + round.Exchange);
            Check($"第{round.Index + 1}轮分摊", pos, problems.ToArray());
        }

        private void ResolvePulse(int set, int pulse)
        {
            var pos = Snapshot();
            int[] hits = Slots.Where(s => InRapid(pos[s], pulse)).ToArray();
            Ring.ExecuteActionEffectAt(0x7B4Fu + (uint)pulse, Origin, 0, hitTargets: Actors(hits), packetTargetCapacity: 8);
            string reason = pulse < 2 ? "进圈过早" : "未及时进圈";
            Check($"速射 {set + 1}-{pulse + 1}", pos, hits.Length == 0 ? null : reason + " " + Names(hits));
        }

        private void ResolveBlue()
        {
            var pos = Snapshot();
            Ring.ExecuteActionEffect(0x7B7Cu, Ring, hitTargets: Actors(Slots), packetTargetCapacity: 8);
            Check("蓝屏", pos); // No invented stack or HP gate for an all-party hit.
        }
    }
}
