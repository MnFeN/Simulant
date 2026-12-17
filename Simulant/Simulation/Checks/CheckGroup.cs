using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation.Checks
{
    /// <summary>同组各项默认共用一份站位快照。先完成全部判定，再播放演出，最后依次处理各项和整组的结果。</summary>
    public sealed class CheckGroup : SimCheck
    {
        private readonly IReadOnlyList<SimCheck> _children;
        private readonly List<SimCheck> _claimedChildren = new List<SimCheck>();
        protected override IReadOnlyList<SimCheck> Children => _claimedChildren;

        public CheckGroup(params SimCheck[] children)
            : this((IEnumerable<SimCheck>)children)
        {
        }

        /// <summary>按传入顺序保存同一时刻结算的各项判定。</summary>
        public CheckGroup(IEnumerable<SimCheck> children)
        {
            var snapshot = children?.ToArray() ?? throw new ArgumentNullException(nameof(children));

            if (snapshot.Length == 0 || snapshot.Any(child => child == null) || snapshot.Distinct().Count() != snapshot.Length)
                throw new ArgumentException("判定组不能为空，各项判定必须有效且不能重复。", nameof(children));

            _children = Array.AsReadOnly(snapshot);
            Name = "判定组";
        }

        protected override void OnStart()
        {
            // 全部子判定先登记生命周期，再进入任何可能生成实体或显示特效的开始回调。
            foreach (var child in _children)
            {
                if (child.ResolveAfter != 0)
                    throw new InvalidOperationException("同组判定的延迟由组统一指定，各项延迟必须为零。");

                child.Claim(Context);
                _claimedChildren.Add(child);
            }

            foreach (var child in _children)
                child.Begin(false);
        }

        internal override PartySnapshot SharedSnapshot
        {
            get
            {
                if (LockedSnapshot != null)
                    return LockedSnapshot;

                var first = _children[0].SharedSnapshot;
                return first != null && _children.All(child => child.SharedSnapshot == first) ? first : null;
            }
        }

        protected override CheckResult Evaluate(PartySnapshot snapshot)
        {
            var results = _children.Select(child => child.EvaluateForGroup(snapshot)).ToArray();
            var participants = results.SelectMany(result => result.Participants).GroupBy(member => member.Slot).Select(group => group.First());
            // 只汇总实际失败项；仅提示的子判定不能被外层判定组升级为中断。
            var severity = results.Any(result => !result.Success && result.FailureSeverity == MechanicFailureSeverity.Fatal)
                ? MechanicFailureSeverity.Fatal : MechanicFailureSeverity.Warning;
            return new CheckResult(snapshot, participants, results.All(result => result.Success),
                string.Join("；", results.Where(result => !result.Success).Select(result => result.Reason)),
                children: results, failureSeverity: severity);
        }

        internal override void PresentForGroup(CheckResult result)
        {
            for (var i = 0; i < _children.Count; i++)
                _children[i].PresentForGroup(result.Children[i]);

            base.PresentForGroup(result);
        }

        internal override void PublishForGroup(CheckResult result)
        {
            for (var i = 0; i < _children.Count; i++)
                _children[i].PublishForGroup(result.Children[i]);

            base.PublishForGroup(result);
        }
    }
}
