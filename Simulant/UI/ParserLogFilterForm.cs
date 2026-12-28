using Simulant.ACT;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Simulant.UI
{
    internal sealed class ParserLogFilterForm : FormEx
    {
        private const string DocumentationUrl =
            "https://github.com/MnFeN/Simulant/blob/main/Simulant/Game/ActorControlCategory.cs";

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
            var unlisted = new CheckBoxEx
            {
                Text = "记录未列出的 ActorControl 子类",
                Checked = draft.LogUnlistedActorControl,
                Anchor = AnchorStyles.Left,
                AutoSize = true
            };
            var details = new ButtonEx { Text = "查看说明", AutoSize = true };
            enable.Click += (_, __) => SetSelected(true);
            disable.Click += (_, __) => SetSelected(false);
            details.Click += OpenDocumentation;
            var toolbar = MakeBar(DockStyle.Top, 2, enable, disable, unlisted, details);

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
            var description = TextColumn("说明");
            description.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            var frequency = TextColumn("频次", typeof(double));
            frequency.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            _grid.Columns.AddRange(_enabled, type, TextColumn("Hex"), TextColumn("名称"), description, frequency);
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

            var rows = ParserLog.ActorControlCategories.Select(pair =>
            {
                var id = pair.Key;
                var (name, descriptionText, rate) = pair.Value;
                var row = new DataGridViewRow();
                row.CreateCells(_grid, !draft.DisabledActorControlCategories.Contains(id), id,
                    id.ToString("X4"), name, descriptionText, rate);
                return row;
            });
            _grid.Rows.AddRange(rows.ToArray());
            _grid.Sort(type, ListSortDirection.Ascending);
            _grid.SetColumnWidthSamples((description, "用途待确认"));
            _grid.DpiChangedAfterParent += (_, __) => FitColumns();

            confirm.Click += (_, __) =>
            {
                draft.DisabledActorControlCategories = new HashSet<ushort>(_grid.Rows.Cast<DataGridViewRow>()
                    .Where(row => !(bool)row.Cells[_enabled.Index].Value)
                    .Select(row => (ushort)row.Cells[type.Index].Value));
                draft.LogUnlistedActorControl = unlisted.Checked;
                DialogResult = DialogResult.OK;
            };

            Controls.Add(_grid);
            Controls.Add(footer);
            Controls.Add(toolbar);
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
