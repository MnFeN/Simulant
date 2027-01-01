using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Mechanics
{
    internal sealed class 真假机制
    {
        private readonly SimPresetBase<Scene> _preset;

        internal 真假机制(SimPresetBase<Scene> preset)
        {
            _preset = preset;
        }

        /// <summary>以实际外雷直条的中点定向。两条雷的中点分别在该方向 15 米和反向 5 米。</summary>
        internal void 雷(int dirN4, bool isReal)
        {
            单雷(dirN4, true, isReal);
            单雷((dirN4 + 2) % 4, false, isReal);
        }

        /// <summary>dirN4 指向这一条雷的实际判定中点。假雷在对侧另放一条仅有预兆的直条。</summary>
        private void 单雷(int dirN4, bool isOuter, bool isReal)
        {
            var offset = PolarDir(isOuter ? 15 : 5, dirN4, -4);
            var heading = (float)(dirN4 % 2 + 1).DirN4ToRad();
            var origin = Scene.Center - Polar(20, heading);
            if (!isReal)
                _preset.Scene.NextDummy(origin - offset, heading).Cast(Actions.假雷_预兆, heading: heading);

            _preset.Scene.NextDummy(origin + offset, heading).Cast(isReal ? Actions.真雷 : Actions.假雷_伤害, heading: heading)
                .OnHit(hit => Avoid("劈啪啪暴雷", hit));
        }

        /// <summary>主对角线为西北和东南，副对角线为西南和东北。按实际伤害方向指定。</summary>
        internal void 冰(bool isMainDiag, bool isReal)
        {
            var dirN4 = isMainDiag ? 0 : 1;
            单冰(dirN4, isReal);
            单冰(dirN4 + 2, isReal);
        }

        /// <summary>朝 dirN4 释放一个 90° 扇形。假冰的可见扇形与伤害方向相差 90°。</summary>
        private void 单冰(int dirN4, bool isReal)
        {
            if (!isReal)
            {
                var omen = (float)(dirN4 + 1).DirN4ToRad();
                _preset.Scene.NextDummy(Scene.Center, omen).Cast(Actions.假冰_预兆, heading: omen);
            }

            var heading = (float)dirN4.DirN4ToRad();
            _preset.Scene.NextDummy(Scene.Center, heading).Cast(isReal ? Actions.真冰 : Actions.假冰_伤害, heading: heading)
                .OnHit(hit => Avoid("扩大大冰封", hit));
        }

        /// <summary>每人脚下单独锁定一个钢铁或月环。火先结算，水后结算。</summary>
        internal void 水火(bool isFire, bool isReal)
        {
            var action = isFire
                ? (isReal ? Actions.混沌之炎_钢铁 : Actions.混沌之炎_月环)
                : (isReal ? Actions.混沌之水_月环 : Actions.混沌之水_钢铁);
            var name = (isFire ? "混沌之炎" : "混沌之水") + (isFire == isReal ? "（钢铁）" : "（月环）");
            foreach (var actor in _preset.Scene.Party)
            {
                var position = actor.JudgementPosition3D;
                _preset.Scene.NextDummy(position, actor.JudgementHeading).CastUntargeted(action, position)
                    .OnHit(hit => Avoid(name, hit));
            }
        }

        /// <summary>以艾克斯迪司为北。真假只改变显示颜色，生者暗黑光恒为实际紫色。</summary>
        internal void 无之泛滥(SimActor exdeath, int dir8, bool isReal, bool purpleLeft, Action<ActionResult> resolve)
        {
            var action = isReal
                ? (purpleLeft ? Actions.无之泛滥_真左紫 : Actions.无之泛滥_真右紫)
                : (purpleLeft ? Actions.无之泛滥_假左紫 : Actions.无之泛滥_假右紫);
            exdeath.Cast(action);

            var heading = (float)(dir8 + 4).DirToRad(8);
            // 艾在西南时，左侧实际施法点向中线偏 1 米、向场外偏 1 米。
            var left = dir8 == 3 ? new Vector2(-8.5f, -21) : new Vector2(-9.5f, -20);
            Half(left, purpleLeft);
            Half(new Vector2(9.5f, -20), !purpleLeft);
            _preset.Scene.NextDummy(Scene.Center + PolarDir8(20, dir8), heading)
                .Cast(Actions.生死之境, heading: heading).OnHit(hit => Avoid("生死之境", hit));

            void Half(Vector2 offset, bool purple)
            {
                var source = Scene.Center + offset.RotateDir(dir8, 8);
                _preset.Scene.NextDummy(source, heading).Cast(purple ? Actions.生者暗黑光 : Actions.死者暗黑光, heading: heading)
                    .OnHit(resolve);
            }
        }

        /// <summary>实际范围内除点名者外全员结算，真眼石化正视者，假眼石化没有正视的人。</summary>
        internal void 死亡尖叫(int round, int slot, bool isReal)
        {
            var scene = _preset.Scene;
            var target = scene.Party[slot];
            var action = isReal ? Actions.死亡尖叫 : Actions.假死亡尖叫;
            var center = target.JudgementPosition;
            var members = scene.Snapshot().InArea(action.Area, center, 0, target);
            var hit = scene.NextDummy(center).Execute(action, hits: members.Select(member => member.Actor));
            var cone = ActionArea.Cone(100, 90);
            var slots = new List<int>();
            for (var i = 0; i < members.Count; i++)
            {
                var member = members[i];
                if (cone.Contains(center, member.Position, member.Actor.JudgementHeading) != isReal)
                    continue;
                // 正确处理凝视的队员也占用命中序号，转向不改变已经判定的名单。
                slots.Add(member.Slot);
                _preset.Scheduler.ScheduleRelativeToNode(0.49 + i * 0.0444, () => Petrify(member.Actor),
                    "死亡尖叫石化", finishOnMechanicFailure: true);
            }
            if (slots.Count == 0)
                return;
            _preset.Report(MechanicError.Targeted($"第 {round + 1} 轮死亡尖叫", Array.Empty<int>(), slots, slot,
                isReal ? "真眼需要背对。" : "假眼需要面对。").WithAttribution(slots));

            void Petrify(SimActor actor)
            {
                scene.EntityManager.SetMovementLockStatus(actor, Statuses.石化.Id, Statuses.石化.Seconds, 0, hit.Caster);
                actor.SetStatus(Statuses.伤害降低, source: hit.Caster);
            }
        }

        private void Avoid(string name, ActionResult hit)
        {
            _preset.Scene.Run(new AreaCheck(name, hit)
            {
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Failed = result => _preset.Report(result.DescribeFailure(name, Array.Empty<int>())
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result)
            });
        }
    }
}
