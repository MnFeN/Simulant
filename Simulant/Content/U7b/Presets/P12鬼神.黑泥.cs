using Simulant.Content.U7b.ActionDefs;
using Simulant.Core.Entity;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    internal sealed partial class P12鬼神
    {
        private const double ArmAt = 40.48;
        private const double MudDeadline = 47.90;
        private readonly List<(EventObject Object, Vector2 Center)> _mud = new List<(EventObject, Vector2)>();

        private void DropMud(int round, int slot)
        {
            var hit = Scene.StatuesP1[slot].Execute(Actions.重力弹, Scene.Party[slot]);
            var expected = AllSlots.Where(other => Side(other) == Side(slot)).ToArray();
            var check = new AreaCheck($"第 {round} 轮重力弹", hit) { FailureSeverity = MechanicFailureSeverity.Warning };
            Scene.Run(check.RequireSlots(expected).ReportTo(this, slot));
            // 岩石弹分散在物件出现前就会起跑，重力弹判定时先记录本轮所有落点。
            var index = _mud.Count;
            _mud.Add((null, hit.Center));
            Scheduler.ScheduleRelativeToNode(0.8, () => SpawnMud(index, hit.Area), "重力弹落点生成黑泥");
        }

        private void SpawnMud(int index, ActionArea area)
        {
            var center = _mud[index].Center;
            var obj = Scene.SpawnEObj(new EventObjectSpawnSpec
            {
                Index = (byte)(20 + index),
                BaseId = 2015266,
                Pos = new Vector3(center, 0),
                SharedTimelineState = 1
            });
            _mud[index] = (obj, center);
            Poll(0.1, CheckStep, "黑泥接触", firstDelay: 2);

            // 黑泥出现后有约 2 秒离开时间。变色前踩入会引爆，变色后逐块触发延迟分摊。
            bool CheckStep()
            {
                if (Now >= MudDeadline)
                    return false;
                var stepping = Scene.Snapshot().InArea(area, center);
                if (stepping.Count == 0)
                    return true;

                if (Now < ArmAt)
                {
                    Scene.NextDummy(center).Execute(Actions.重力爆发);
                    var offenders = stepping.Select(member => member.Slot);
                    Fail(MechanicError.Rule("重力爆发", offenders, "黑泥变色前提前踩入。").WithAttribution(offenders));
                }
                _mud.Remove((obj, center));
                Scheduler.ScheduleRelativeToNode(1.6, () => StrongGravity(obj, center), "强重力分摊");
                return false;
            }
        }

        private void DropRock(int round, int slot)
        {
            var hit = Scene.StatuesP1[slot].Execute(Actions.岩石弹, Scene.Party[slot]);
            Scene.Run(new AreaCheck($"第 {round} 轮岩石弹", hit).RequireSlots(slot).ReportTo(this, slot));

            // 岩石弹和黑泥半径各 5 米。每压到一块黑泥，就在岩石弹落点触发一次全屏重力爆发。
            var count = _mud.Count(pool => Vector2.Distance(pool.Center, hit.Center) < 10);
            for (var i = 0; i < count; i++)
                Scene.NextDummy(hit.Center).Execute(Actions.重力爆发);
            if (count > 0)
            {
                var source = new[] { slot };
                Fail(MechanicError.Rule($"第 {round} 轮岩石弹", source,
                    $"岩石弹与 {count} 块黑泥重叠，中心距离应至少为 10 米。").WithAttribution(source));
            }
        }

        private void ArmMud()
        {
            foreach (var pool in _mud)
                Scene.PlayEObjAnimation(pool.Object, 0x10, 0x20);
        }

        private void StrongGravity(EventObject obj, Vector2 center)
        {
            Scene.PlayEObjAnimation(obj, 4, 8);
            Scene.RemoveEObj(obj, 4, 1, "黑泥消失");
            var hit = Scene.NextDummy(center).Execute(Actions.强重力);
            if (hit.Hits.Count == 0)
                Fail(MechanicError.Rule("强重力", Array.Empty<int>(), "触发黑泥后，结算时 5 米内无人分摊。"));
        }

        private void CheckMud()
        {
            if (_mud.Count > 0)
                Fail(MechanicError.Rule("强重力", Array.Empty<int>(), $"仍有 {_mud.Count} 块黑泥未触发。"));
        }
    }
}
