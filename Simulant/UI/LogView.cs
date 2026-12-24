#pragma warning disable IDE1006
using Simulant.Core;
using System;
using System.Globalization;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Simulant.UI
{
    public partial class LogView : UserControlEx
    {
        private PluginHost _host;
        private readonly System.Windows.Forms.Timer _refreshTimer;
        private int _refreshRequested;
        private string _regexPattern;
        private Regex _regex;
        private bool _invalidRegex;
        private readonly ErrorProvider _filterErrors;
        private readonly string _allLogsLabel;
        private readonly Dictionary<LogType, (CheckBoxEx Chip, string Label)> _logFilters;

        public LogView()
        {
            InitializeComponent();
            _allLogsLabel = chkLogFilterAll.Text;
            _logFilters = new Dictionary<LogType, (CheckBoxEx Chip, string Label)>
            {
                { LogType.Error, (chkLogFilterError, chkLogFilterError.Text) },
                { LogType.Warning, (chkLogWarning, chkLogWarning.Text) },
                { LogType.Runtime, (chkLogFilterRuntime, chkLogFilterRuntime.Text) },
                { LogType.Sim, (chkLogFilterSim, chkLogFilterSim.Text) },
                { LogType.Verbose, (chkLogFilterVerbose, chkLogFilterVerbose.Text) }
            };
            UpdateLogCounts();
            _filterErrors = new ErrorProvider(components)
            {
                ContainerControl = this,
                BlinkStyle = ErrorBlinkStyle.NeverBlink,
            };
            // The component container stops and disposes the timer with this control.
            _refreshTimer = new System.Windows.Forms.Timer(components)
            {
                Interval = 100
            };
            _refreshTimer.Tick += (sender, e) => RefreshPendingLogs();
        }

        internal void Bind(PluginHost host)
        {
            _host = host;
            _refreshTimer.Start();
            RefreshLogView();
        }

        private Dictionary<LogType, List<LogItem>> _logSnapshot = new Dictionary<LogType, List<LogItem>>();
        private List<LogItem> _virtualData = new List<LogItem>();

        internal void RefreshLogView()
        {
            // Logging can originate on the simulation thread. Coalesce all requests
            // without posting one Windows message and rebuilding the list per line.
            Interlocked.Exchange(ref _refreshRequested, 1);
        }

        private void RefreshPendingLogs()
        {
            if (IsDisposed || Disposing || _host == null ||
                Interlocked.Exchange(ref _refreshRequested, 0) == 0)
                return;

            _logSnapshot = _host.PluginLog.Snapshot();
            UpdateLogCounts();
            ApplyLogFilter();
        }

        private void UpdateLogCounts()
        {
            toolbar.SuspendLayout();
            chkLogFilterAll.Text = FormattableString.Invariant($"{_allLogsLabel} {_logSnapshot.Values.Sum(logs => logs.Count)}");
            foreach (var pair in _logFilters)
            {
                var count = _logSnapshot.TryGetValue(pair.Key, out var logs) ? logs.Count : 0;
                var (chip, label) = pair.Value;
                chip.Text = FormattableString.Invariant($"{label} {count}");
            }
            toolbar.ResumeLayout();
        }

        private bool IsLogTypeEnabled(LogType type)
            => _logFilters.TryGetValue(type, out var filter) && filter.Chip.Checked;

        private void ApplyLogFilter()
        {
            var pattern = txtLogRegex.Text ?? string.Empty;

            if (!string.Equals(pattern, _regexPattern, StringComparison.Ordinal))
            {
                _regexPattern = pattern;
                _regex = null;
                _invalidRegex = false;
                _filterErrors.SetError(txtLogRegex, string.Empty);

                try
                {
                    if (pattern.Length > 0)
                        _regex = new Regex(pattern, RegexOptions.Compiled | RegexOptions.IgnoreCase,
                            TimeSpan.FromMilliseconds(50));
                }
                catch (ArgumentException)
                {
                    RejectLogFilter("正则表达式格式不正确，请修改后重试。");
                }
            }

            txtLogRegex.IsInvalid = _invalidRegex;
            logSearchField.BackColor = txtLogRegex.BackColor;

            if (_invalidRegex)
                return;

            // 单条匹配和整批筛选都限时，避免日志增加时反复阻塞界面。
            var filtered = new List<LogItem>();
            var timer = Stopwatch.StartNew();

            try
            {
                foreach (var pair in _logSnapshot)
                {
                    if (!IsLogTypeEnabled(pair.Key))
                        continue;

                    foreach (var log in pair.Value)
                    {
                        if (_regex != null)
                        {
                            if (timer.ElapsedMilliseconds >= 200)
                            {
                                RejectLogFilter("正则筛选耗时过长，已暂停筛选并保留原列表。请简化或清空表达式后重试。");
                                return;
                            }

                            if (!_regex.IsMatch(log.Message ?? string.Empty))
                                continue;
                        }

                        filtered.Add(log);
                    }
                }
            }
            catch (RegexMatchTimeoutException)
            {
                RejectLogFilter("正则匹配超时，已暂停筛选并保留原列表。请简化或清空表达式后重试。");
                return;
            }

            ReplaceLogRows(filtered.OrderBy(log => log.Timestamp).ToList());
        }

        private void ReplaceLogRows(List<LogItem> logs)
        {
            var firstRow = dgvLog.FirstDisplayedScrollingRowIndex;
            var visibleItems = new HashSet<LogItem>(firstRow < 0 ? Enumerable.Empty<LogItem>() :
                _virtualData.Skip(firstRow).Take(Math.Max(1, dgvLog.DisplayedRowCount(true))));
            var followTail = _virtualData.Count == 0 ||
                (firstRow >= 0 && firstRow + dgvLog.DisplayedRowCount(false) >= _virtualData.Count);
            var currentRow = dgvLog.CurrentCell?.RowIndex ?? -1;
            var currentItem = currentRow >= 0 && currentRow < _virtualData.Count ? _virtualData[currentRow] : null;
            var currentColumn = dgvLog.CurrentCell?.ColumnIndex ?? 0;
            var selected = new HashSet<LogItem>(dgvLog.SelectedRows.Cast<DataGridViewRow>()
                .Where(row => row.Index >= 0 && row.Index < _virtualData.Count)
                .Select(row => _virtualData[row.Index]));

            _virtualData = logs;
            dgvLog.RowCount = logs.Count;
            var restoredFirstRow = -1;
            var restoredCurrentRow = -1;
            var selectedRows = new List<int>(selected.Count);

            for (var index = 0; index < logs.Count; index++)
            {
                if (restoredFirstRow < 0 && visibleItems.Contains(logs[index]))
                    restoredFirstRow = index;

                if (ReferenceEquals(logs[index], currentItem))
                    restoredCurrentRow = index;

                if (selected.Contains(logs[index]))
                    selectedRows.Add(index);
            }

            if (restoredCurrentRow >= 0)
                dgvLog.CurrentCell = dgvLog.Rows[restoredCurrentRow].Cells[currentColumn];
            else
                dgvLog.CurrentCell = null;

            dgvLog.ClearSelection();

            foreach (var row in selectedRows)
                dgvLog.Rows[row].Selected = true;

            dgvLog.Invalidate();

            if (logs.Count > 0)
            {
                // 用日志对象恢复位置，旧日志淘汰或筛选后也不会把选中项误映射到别的消息。
                try
                {
                    if (dgvLog.Visible && dgvLog.DisplayedRowCount(false) > 0)
                        dgvLog.FirstDisplayedScrollingRowIndex = followTail ? logs.Count - 1 :
                            restoredFirstRow >= 0 ? restoredFirstRow : Math.Max(0, Math.Min(firstRow, logs.Count - 1));
                }
                catch (InvalidOperationException)
                {
                    // 没有可供显示行的空间时，稍后显示窗口再滚动。
                }
            }
        }

        private void RejectLogFilter(string message)
        {
            _invalidRegex = true;
            txtLogRegex.IsInvalid = true;
            logSearchField.BackColor = txtLogRegex.BackColor;
            _filterErrors.SetError(txtLogRegex, message);
        }

        private void txtLogRegex_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter)
                return;

            ApplyLogFilter();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        private void btnLogSearch_Click(object sender, EventArgs e)
        {
            ApplyLogFilter();
        }

        private void dgvLog_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _virtualData.Count)
                return;

            var type = _virtualData[e.RowIndex].Type;
            if (e.ColumnIndex > 1 && type != LogType.Error)
                return;
            var ink = WorkbenchTheme.Muted;

            if (e.ColumnIndex > 0)
                switch (type)
                {
                    case LogType.Error: ink = WorkbenchTheme.Red; break;
                    case LogType.Warning: ink = WorkbenchTheme.Yellow; break;
                    case LogType.Runtime: ink = WorkbenchTheme.Green; break;
                    case LogType.Sim: ink = WorkbenchTheme.Blue; break;
                }

            e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = ink;
        }

        private void dgvLog_CellValueNeeded(object sender, DataGridViewCellValueEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _virtualData.Count)
                return;

            var item = _virtualData[e.RowIndex];

            switch (e.ColumnIndex)
            {
                case 0:
                    e.Value = item.Timestamp.ToString("HH:mm:ss.f", CultureInfo.InvariantCulture);
                    break;
                case 1:
                    e.Value = item.TypeDescription;
                    break;
                case 2:
                    e.Value = item.Message;
                    break;
            }
        }

        private IEnumerable<CheckBoxEx> GetLogFilterItems()
            => _logFilters.Values.Select(filter => filter.Chip);

        private void chkLogFilterAll_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
                chkLogFilterAll_Click(sender, e);
        }

        private void chkLogFilterAll_Click(object sender, EventArgs e)
        {
            var newChecked = chkLogFilterAll.CheckState != CheckState.Checked;

            chkLogFilterAll.CheckState = newChecked
                ? CheckState.Checked
                : CheckState.Unchecked;

            foreach (var item in GetLogFilterItems())
            {
                item.Checked = newChecked;
            }

            ApplyLogFilter();
        }

        private void chkLogFilters_Click(object sender, EventArgs e)
        {
            var current = (CheckBox)sender;
            current.Checked = !current.Checked;
            SyncLogFilterAllState();
            ApplyLogFilter();
        }

        private void chkLogFilters_MouseDown(object sender, MouseEventArgs e)
        {
            if (!(sender is CheckBox current))
                return;

            if (e.Button == MouseButtons.Right)
            {
                foreach (var item in GetLogFilterItems())
                {
                    item.Checked = item == current;
                }

                SyncLogFilterAllState();
                ApplyLogFilter();
                return;
            }
        }

        private void SyncLogFilterAllState()
        {
            var totalCount = GetLogFilterItems().Count();
            var checkedCount = GetLogFilterItems().Count(x => x.Checked);

            if (checkedCount == 0)
            {
                chkLogFilterAll.CheckState = CheckState.Unchecked;
            }
            else if (checkedCount == totalCount)
            {
                chkLogFilterAll.CheckState = CheckState.Checked;
            }
            else
            {
                chkLogFilterAll.CheckState = CheckState.Indeterminate;
            }
        }

        /// <summary>
        /// 右键选中行
        /// </summary>
        private void dgvLog_CellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right)
                return;

            if (e.RowIndex < 0)
                return;

            dgvLog.ClearSelection();
            dgvLog.Rows[e.RowIndex].Selected = true;

            if (e.ColumnIndex >= 0)
                dgvLog.CurrentCell = dgvLog.Rows[e.RowIndex].Cells[e.ColumnIndex];
        }

        /// <summary>
        /// 菜单项：复制选中行文本（格式：时间 类型 消息）
        /// </summary>
        private void mnuLogCopySelected_Click(object sender, EventArgs e)
        {
            if (dgvLog.SelectedRows.Count == 0)
                return;

            var lines = dgvLog.SelectedRows
                .Cast<DataGridViewRow>()
                .OrderBy(r => r.Index)
                .Where(r => r.Index >= 0 && r.Index < _virtualData.Count)
                .Select(r =>
            {
                var item = _virtualData[r.Index];
                return FormattableString.Invariant($"{item.Timestamp:HH:mm:ss.fff} {item.TypeDescription} {item.Message}");
            });

            var text = string.Join(Environment.NewLine, lines);

            if (!string.IsNullOrEmpty(text))
                Clipboard.SetText(text);
        }

        /// <summary>
        /// 删除选中行日志
        /// </summary>
        private void mnuLogDeleteSelected_Click(object sender, EventArgs e)
        {
            if (_host == null)
                return;

            var selectedItems = dgvLog.SelectedRows
                .Cast<DataGridViewRow>()
                .Select(r => r.Index)
                .Where(i => i >= 0 && i < _virtualData.Count)
                .Select(i => _virtualData[i])
                .ToList();

            if (selectedItems.Count == 0)
                return;

            _host.PluginLog.Remove(selectedItems);
            _logSnapshot = _host.PluginLog.Snapshot();
            UpdateLogCounts();
            var removed = new HashSet<LogItem>(selectedItems);
            // 无效正则会暂停自动筛选，但用户明确删除的日志仍应立即从当前列表移除。
            ReplaceLogRows(_virtualData.Where(item => !removed.Contains(item)).ToList());
            RefreshLogView();
        }

        /// <summary>
        /// 清空
        /// </summary>
        private void mnuLogClearAll_Click(object sender, EventArgs e)
        {
            _host?.PluginLog?.Clear();
            _logSnapshot.Clear();
            UpdateLogCounts();
            _virtualData.Clear();

            dgvLog.RowCount = 0;
            dgvLog.ClearSelection();
            dgvLog.Invalidate();
        }
    }
}
#pragma warning restore IDE1006
