using System;
using System.Collections.Generic;
using System.Linq;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class U6b3_屏幕探测Logic
    {
        private static readonly MarkerType[] EntryMarks = {
            MarkerType.Attack1, MarkerType.Attack2, MarkerType.Attack3, MarkerType.Attack4,
            MarkerType.Bind1, MarkerType.Bind2, MarkerType.Stop1, MarkerType.Stop2
        };
        private static readonly MarkerType[] ScreenMarks = {
            MarkerType.Bind1, MarkerType.Bind2, MarkerType.Bind3, MarkerType.Attack1,
            MarkerType.Attack2, MarkerType.Attack3, MarkerType.Attack4, MarkerType.Attack5
        };
        private readonly HashSet<MarkerType> _marks = new HashSet<MarkerType>();
        private void MarkGroup(int[] order, MarkerType[] marks)
        {
            for (int i = 0; i < marks.Length; i++)
            {
                EntityManager.Mark(marks[i], Party[order[i]].Id);
                _marks.Add(marks[i]);
            }
        }
        private void ClearMarks()
        {
            foreach (var mark in _marks.ToArray())
                try { EntityManager.Mark(mark, SimCombatLog.NoTarget); _marks.Remove(mark); }
                catch (Exception ex) { _host.LogWarning("[P3] 头标回收失败：" + ex.Message); }
        }
    }
}
