using Simulant.ACT;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Simulant.UI
{
    internal sealed class ParserLogFilterForm : FormEx
    {
        private const string DocumentationUrl =
            "https://github.com/MnFeN/Simulant/blob/main/Simulant/Game/ActorControlCategory.cs";

        private readonly DataGridViewRow[] _rows;
        private readonly DataGridViewEx _grid = new DataGridViewEx
        {
            Dock = DockStyle.Fill,
            RowHeadersVisible = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize
        };

        private readonly DataGridViewCheckBoxColumn _enabled = new DataGridViewCheckBoxColumn
        {
            HeaderText = "记录",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.ColumnHeader,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };

        internal ParserLogFilterForm(Configuration draft)
        {
            Text = "筛选解析日志";
            Icon = PluginWindowIcon;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.Font;
            Padding = new Padding(Font.Height / 2);

            var enable = new ButtonEx { Text = "启用选中项", AutoSize = true };
            var disable = new ButtonEx { Text = "禁用选中项", AutoSize = true };
            var temporary = new CheckBoxEx
            {
                Text = "临时启用全部分类",
                Checked = draft.LogAllActorControlTemporarily,
                Anchor = AnchorStyles.Left,
                AutoSize = true
            };
            var filterLabel = new LabelEx { Text = "筛选（正则）", Anchor = AnchorStyles.Left, AutoSize = true };
            var filter = new TextBoxEx { Anchor = AnchorStyles.Left | AnchorStyles.Right };
            var details = new ButtonEx { Text = "查看说明", AutoSize = true };
            enable.Click += (_, __) => SetSelected(true);
            disable.Click += (_, __) => SetSelected(false);
            details.Click += OpenDocumentation;
            var toolbar = MakeBar(DockStyle.Top, 4, enable, disable, temporary, filterLabel, filter, details);

            var hint = new LabelEx
            {
                Text = "频次为回放中平均每 1000 秒的出现次数。Ctrl+A 全选，空格切换选中项。",
                Tone = LabelTone.Muted,
                Anchor = AnchorStyles.Left,
                AutoSize = true
            };
            var confirm = new ButtonEx { Text = "确定", AutoSize = true, Tone = ButtonTone.Primary };
            var cancel = new ButtonEx { Text = "取消", AutoSize = true, DialogResult = DialogResult.Cancel };
            var footer = MakeBar(DockStyle.Bottom, 0, hint, confirm, cancel);
            AcceptButton = confirm;
            CancelButton = cancel;

            var type = TextColumn("类型", typeof(ushort));
            var hex = TextColumn("Hex");
            var name = TextColumn("名称");
            var description = TextColumn("说明");
            description.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            var frequency = TextColumn("频次", typeof(double));
            frequency.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            _grid.Columns.AddRange(_enabled, type, hex, name, description, frequency);
            filter.TextChanged += (_, __) => FilterRows(filter, type, hex, name, description);
            _grid.CellFormatting += (_, e) =>
            {
                if (e.ColumnIndex == frequency.Index && e.Value is double value)
                {
                    e.Value = FormatFrequency(value);
                    e.FormattingApplied = true;
                }
            };
            _grid.CurrentCellDirtyStateChanged += (_, __) =>
            {
                if (_grid.IsCurrentCellDirty)
                    _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            _grid.KeyDown += GridKeyDown;

            _rows = ParserLog.ActorControlCategories.Select(pair =>
            {
                var id = pair.Key;
                var (categoryName, descriptionText, rate) = pair.Value;
                var row = new DataGridViewRow();
                row.CreateCells(_grid, !draft.DisabledActorControlCategories.Contains(id), id,
                    id.ToString("X4"), categoryName, descriptionText, rate);
                return row;
            }).ToArray();
            _grid.Rows.AddRange(_rows);
            _grid.Sort(type, ListSortDirection.Ascending);
            _grid.SetColumnWidthSamples((description, "用途待确认"));
            _grid.DpiChangedAfterParent += (_, __) => FitColumns();

            confirm.Click += (_, __) =>
            {
                draft.DisabledActorControlCategories = new HashSet<ushort>(_rows
                    .Where(row => !(bool)row.Cells[_enabled.Index].Value)
                    .Select(row => (ushort)row.Cells[type.Index].Value));
                draft.LogAllActorControlTemporarily = temporary.Checked;
                DialogResult = DialogResult.OK;
            };

            Controls.Add(_grid);
            Controls.Add(footer);
            Controls.Add(toolbar);
            ActiveControl = filter;
            Load += (_, __) =>
            {
                var width = FitColumns() + SystemInformation.VerticalScrollBarWidth;
                var barWidth = Math.Max(toolbar.PreferredSize.Width, footer.PreferredSize.Width);
                var area = Screen.FromControl(Owner ?? this).WorkingArea;
                var desired = SizeFromClientSize(new Size(Math.Max(width, barWidth) + Padding.Horizontal,
                    _grid.ColumnHeadersHeight + _grid.RowTemplate.Height * 20 + toolbar.Height + footer.Height + Padding.Vertical));
                var minimum = SizeFromClientSize(new Size(barWidth + Padding.Horizontal,
                    _grid.ColumnHeadersHeight + _grid.RowTemplate.Height + toolbar.Height + footer.Height + Padding.Vertical));
                MinimumSize = new Size(Math.Min(minimum.Width, area.Width), Math.Min(minimum.Height, area.Height));
                Size = new Size(Math.Min(desired.Width, area.Width), Math.Min(desired.Height, area.Height * 3 / 4));
                CenterToParent();
            };
        }

        private void FilterRows(TextBoxEx filter, params DataGridViewColumn[] columns)
        {
            DataGridViewRow[] matches;
            try
            {
                var regex = new Regex(filter.Text, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                    TimeSpan.FromMilliseconds(50));
                var timer = Stopwatch.StartNew();
                bool Matches(DataGridViewRow row)
                {
                    if (timer.ElapsedMilliseconds >= 200)
                        throw new TimeoutException();

                    return columns.Any(column => regex.IsMatch(row.Cells[column.Index].Value.ToString()));
                }

                matches = _rows.Where(Matches).ToArray();
            }
            catch (Exception error) when (error is ArgumentException || error is TimeoutException)
            {
                filter.IsInvalid = true;
                return;
            }

            filter.IsInvalid = false;
            var sortColumn = _grid.SortedColumn;
            var direction = _grid.SortOrder == SortOrder.Descending
                ? ListSortDirection.Descending : ListSortDirection.Ascending;
            _grid.Rows.Clear();
            _grid.Rows.AddRange(matches);
            _grid.Sort(sortColumn, direction);
        }

        // 按表头和全部内容测量一次，避免批量勾选时每次都重新测量整张表。
        private int FitColumns()
        {
            var width = 0;
            foreach (DataGridViewColumn column in _grid.Columns)
            {
                var preferred = column.GetPreferredWidth(DataGridViewAutoSizeColumnMode.AllCells, true);
                if (column.AutoSizeMode == DataGridViewAutoSizeColumnMode.None)
                    column.Width = preferred;
                width += preferred;
            }

            return width;
        }

        private static DataGridViewTextBoxColumn TextColumn(string title, Type numericType = null)
            => new DataGridViewTextBoxColumn
            {
                HeaderText = title,
                ReadOnly = true,
                ValueType = numericType ?? typeof(string),
                SortMode = numericType == null ? DataGridViewColumnSortMode.NotSortable : DataGridViewColumnSortMode.Automatic,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            };

        private static TableLayoutPanel MakeBar(DockStyle dock, int fillColumn, params Control[] controls)
        {
            var bar = new TableLayoutPanel
            {
                Dock = dock,
                AutoSize = true,
                ColumnCount = controls.Length,
                RowCount = 1
            };
            for (var i = 0; i < controls.Length; i++)
            {
                bar.ColumnStyles.Add(i == fillColumn ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.AutoSize));
                bar.Controls.Add(controls[i], i, 0);
            }

            return bar;
        }

        private static string FormatFrequency(double value)
        {
            if (value == -1)
                return "未记录";
            if (value < 0.01)
                return "< 0.01";

            var format = value >= 10 ? "F0" : value >= 0.1 ? "F1" : "0.0#";
            return value.ToString(format, CultureInfo.InvariantCulture);
        }

        private void GridKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Space || _grid.SelectedRows.Count == 0)
                return;

            e.SuppressKeyPress = true;
            SetSelected(!_grid.SelectedRows.Cast<DataGridViewRow>().All(row => (bool)row.Cells[_enabled.Index].Value));
        }

        private void SetSelected(bool enabled)
        {
            foreach (DataGridViewRow row in _grid.SelectedRows)
                row.Cells[_enabled.Index].Value = enabled;
        }

        private void OpenDocumentation(object sender, EventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(DocumentationUrl) { UseShellExecute = true });
            }
            catch (Win32Exception error)
            {
                MessageBox.Show(this, "打开说明失败：" + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
