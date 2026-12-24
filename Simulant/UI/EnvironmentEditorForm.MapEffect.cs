using Simulant.Game.Data;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Simulant.UI
{
    internal sealed partial class EnvironmentEditorForm
    {
        private const int ResourceColumn = 2;
        private const int PositionColumn = 3;
        private const int FirstStateColumn = 4;
        private const int StateCount = 16;
        private const string LogFieldSeparator = "????:";
        private const int LogFieldLength = 11;
        private const string ActiveStateMarker = "●";
        private const string AvailableStateMarker = "·";
        private readonly LabelEx _effectNow = MakeLabel(string.Empty, LabelTone.Muted);
        private readonly LabelEx _maskLabel = new LabelEx { AutoSize = true, Tone = LabelTone.Muted, Margin = new Padding(0, 10, 5, 0) };
        private readonly ButtonEx _stopAnimation = new ButtonEx { Text = "停止", Width = 64, Margin = new Padding(8, 4, 0, 0) };
        private readonly MapEffectSlotGrid _slots = ConfigureGrid(new MapEffectSlotGrid(), 32);
        private readonly MapEffectDetailGrid _bits = ConfigureGrid(new MapEffectDetailGrid(), 32);
        private readonly CheckBoxEx _showDetails = new CheckBoxEx
        {
            Text = "详细信息", Style = CheckBoxStyle.Switch, Checked = true, Size = new Size(130, 30),
            Margin = new Padding(0, 5, 12, 0)
        };
        private readonly TextBoxEx _mask = new TextBoxEx { Width = 124, MaxLength = LogFieldLength, TextAlign = HorizontalAlignment.Center };
        private readonly TableLayoutPanel _mapSplit = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty
        };

        private SceneAnimationRow _inspectedSlot;
        private (int? Index, uint LayoutId)[] _animationTargets = Array.Empty<(int?, uint)>();
        private bool _readingEffects;
        private bool _applyingEffects;
        private bool _syncingBits;
        private bool _fittingMapColumns;
        private int _effectRevision;

        private TabPageEx BuildMapTab()
        {
            _slots.MultiSelect = true;
            _slots.ScrollBars = ScrollBars.Both;
            _slots.Columns.Add(MakeContentColumn("布局ID"));
            _slots.Columns.Add(MakeContentColumn("槽位"));
            _slots.Columns.Add(MakeContentColumn("场景资源"));
            _slots.Columns.Add(MakeContentColumn("位置"));
            for (var bit = 0; bit < StateCount; bit++)
            {
                var column = MakeColumn(bit.ToString("X", CultureInfo.InvariantCulture), 32);
                column.HeaderCell.Style = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter, Padding = new Padding(4, 0, 4, 0)
                };
                column.DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter, Padding = new Padding(3, 0, 3, 0)
                };
                _slots.Columns.Add(column);
            }

            _slots.CurrentCellChanged += (_, __) =>
            {
                if (_slots.CurrentCell?.ColumnIndex < FirstStateColumn)
                    ShowSlotDetails(_slots.CurrentRow?.Tag as SceneAnimationRow);
            };
            _slots.QuickApplyRequested += QuickApplyMapEffect;

            _bits.ScrollBars = ScrollBars.Both;
            _bits.Margin = new Padding(12, 0, 0, 0);
            _showDetails.CheckedChanged += (_, __) =>
            {
                var showDetails = _showDetails.Checked;
                _slots.Columns[ResourceColumn].Visible = showDetails;
                _slots.Columns[PositionColumn].Visible = showDetails;
                _bits.Visible = showDetails;
                SizeMapGrid();
            };
            _bits.Columns.Add(MakeContentColumn("位"));
            _bits.Columns.Add(MakeContentColumn("值"));
            _bits.Columns.Add(MakeColumn("名称", 0));
            _bits.CurrentCellChanged += (_, __) =>
            {
                if (!_syncingBits && _inspectedSlot != null && _bits.CurrentRow?.Tag is ushort state)
                    _mask.Text = _inspectedSlot.FormatMask(state);
            };

            _bits.CellMouseClick += (_, e) =>
            {
                if (e.Button == MouseButtons.Left && e.RowIndex >= 0)
                    ApplyEffectRow(_bits.Rows[e.RowIndex]);
            };
            _bits.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    ApplyEffectRow(_bits.CurrentRow);
                }
            };

            _mask.TextChanged += (_, __) => UpdateMask();
            _mask.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    if (_inspectedSlot != null && TryReadMask(out var state))
                        ApplySceneAnimations(new[] { _inspectedSlot }, state);
                }
            };

            _mapSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0));
            _mapSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _mapSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _mapSplit.Controls.Add(_slots, 0, 0);
            _mapSplit.Controls.Add(_bits, 1, 0);
            _mapSplit.SizeChanged += (_, __) => SizeMapGrid();
            _mapSplit.VisibleChanged += (_, __) => SizeMapGrid();
            _slots.ColumnWidthChanged += (_, __) => SizeMapGrid();
            _slots.HandleCreated += (_, __) => FitMapStateColumns();
            _slots.FontChanged += (_, __) => FitMapStateColumns();
            _slots.DpiChangedAfterParent += (_, __) => FitMapStateColumns();

            var tab = new TabPageEx { Text = "场地动画", Padding = new Padding(14) };
            var layout = MakeRows();
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(BuildMapToolbar(layout), 0, 0);
            layout.Controls.Add(_mapSplit, 0, 1);
            tab.Controls.Add(layout);
            return tab;
        }

        private TableLayoutPanel BuildMapToolbar(TableLayoutPanel layout)
        {
            var inputs = new FlowLayoutPanel
            {
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false,
                Anchor = AnchorStyles.Right, Margin = Padding.Empty
            };
            inputs.Controls.Add(_maskLabel);
            _mask.Margin = new Padding(0, 7, 0, 0);
            inputs.Controls.Add(_mask);
            inputs.Controls.Add(_stopAnimation);
            _stopAnimation.Click += (_, __) =>
            {
                if (_inspectedSlot != null && !_inspectedSlot.Index.HasValue)
                    ApplySceneAnimations(new[] { _inspectedSlot }, 0);
            };

            var toolbar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 3, RowCount = 2
            };
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            toolbar.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            toolbar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            toolbar.Controls.Add(_effectNow, 0, 0);
            toolbar.Controls.Add(_showDetails, 1, 0);
            toolbar.Controls.Add(inputs, 2, 0);
            void ResizeToolbar(object sender, EventArgs args)
            {
                var actionWidth = _showDetails.Width + _showDetails.Margin.Horizontal + inputs.PreferredSize.Width;
                var wrap = layout.ClientSize.Width < actionWidth;
                if (wrap == (toolbar.GetRow(inputs) == 1))
                    return;

                toolbar.SuspendLayout();
                if (wrap)
                {
                    toolbar.SetCellPosition(inputs, new TableLayoutPanelCellPosition(0, 1));
                    toolbar.SetColumnSpan(inputs, 3);
                }
                else
                {
                    toolbar.SetColumnSpan(inputs, 1);
                    toolbar.SetCellPosition(inputs, new TableLayoutPanelCellPosition(2, 0));
                }
                layout.RowStyles[0].Height = toolbar.RowStyles[0].Height + (wrap ? inputs.PreferredSize.Height : 0);
                toolbar.ResumeLayout();
            }
            layout.SizeChanged += ResizeToolbar;
            inputs.SizeChanged += ResizeToolbar;
            return toolbar;
        }

        private static DataGridViewTextBoxColumn MakeContentColumn(string title)
        {
            var column = MakeColumn(title, 80);
            column.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            return column;
        }

        private void FitMapStateColumns()
        {
            if (_fittingMapColumns)
            {
                return;
            }

            var style = _slots.Columns[FirstStateColumn].DefaultCellStyle;
            var font = style.Font ?? _slots.Font;
            var markerWidth = Math.Max(TextRenderer.MeasureText(ActiveStateMarker, font).Width,
                TextRenderer.MeasureText(AvailableStateMarker, font).Width);
            var markerCellWidth = markerWidth + style.Padding.Horizontal + _slots.LogicalToDeviceUnits(6);
            var columns = _slots.Columns.Cast<DataGridViewColumn>().Skip(FirstStateColumn);
            var width = Math.Max(markerCellWidth,
                columns.Max(column => column.GetPreferredWidth(DataGridViewAutoSizeColumnMode.ColumnHeader, true)));

            // Keep all state columns the same width regardless of which markers are visible.
            _fittingMapColumns = true;
            _mapSplit.SuspendLayout();
            try
            {
                foreach (var column in columns)
                {
                    if (column.Width != width)
                    {
                        column.Width = width;
                    }
                }
            }
            finally
            {
                _fittingMapColumns = false;
                SizeMapGrid();
                _mapSplit.ResumeLayout(true);
            }
        }

        private void SizeMapGrid()
        {
            if (!_mapSplit.Visible || _fittingMapColumns)
            {
                return;
            }

            var left = _mapSplit.ClientSize.Width;
            if (_showDetails.Checked)
            {
                var height = _mapSplit.ClientSize.Height;
                var width = _slots.Columns.GetColumnsWidth(DataGridViewElementStates.Visible) + GetGridScrollbarWidth(_slots, height);
                var right = Math.Min(GetGridContentWidth(_bits, height), left / 2);
                left = Math.Min(width, Math.Max(0, left - _bits.Margin.Horizontal - right));
            }
            if (_mapSplit.ColumnStyles[0].Width != left)
                _mapSplit.ColumnStyles[0].Width = left;
        }

        private void SetSceneAnimationTargets((int Index, uint LayoutId)[] slots)
        {
            var slotLayouts = new HashSet<uint>(slots.Select(slot => slot.LayoutId));
            _animationTargets = slots.Select(slot => (Index: (int?)slot.Index, slot.LayoutId))
                .Concat(_resources.Data.SharedGroups.OrderBy(entry => entry.Key)
                    .Where(entry => entry.Value.Resource.Timelines.Length != 0 && !slotLayouts.Contains(entry.Key))
                    .Select(entry => (Index: (int?)null, LayoutId: entry.Key)))
                .ToArray();
            _effectRevision++;
            if (_animationTargets.Length == 0)
                ShowAnimationRows(_animationTargets);
        }

        private void ShowAnimationRows((int? Index, uint LayoutId)[] slots)
        {
            if (_slots.Rows.Count > 0 && _slots.Rows.Cast<DataGridViewRow>().Select(row => (SceneAnimationRow)row.Tag)
                .Select(slot => (slot.Index, slot.LayoutId)).SequenceEqual(slots))
                return;

            var selected = _inspectedSlot;
            DataGridViewRow selectedRow = null;
            _slots.Rows.Clear();
            foreach (var slot in slots)
            {
                _resources.Data.SharedGroups.TryGetValue(slot.LayoutId, out var placement);
                var resource = placement.Resource;
                var values = new object[FirstStateColumn + StateCount];
                values[0] = $"0x{slot.LayoutId:X}";
                values[1] = slot.Index is int index ? $"0x{index:X2}" : null;
                values[ResourceColumn] = resource?.Name ?? $"布局 #{slot.LayoutId}";
                if (resource != null)
                {
                    var position = placement.Position;
                    values[PositionColumn] = $"{position.X:0.0}, {position.Y:0.0}, {position.Z:0.0}";
                }
                var row = _slots.Rows[_slots.Rows.Add(values)];
                var item = new SceneAnimationRow(slot.Index, slot.LayoutId, row, resource);
                row.Tag = item;
                row.Cells[0].ToolTipText = $"布局 ID {slot.LayoutId}";
                row.Cells[1].ToolTipText = slot.Index?.ToString(CultureInfo.InvariantCulture);
                row.Cells[ResourceColumn].ToolTipText = resource?.Path ?? $"布局 ID {slot.LayoutId}";
                PaintMapSlot(item);
                if (selected != null && selected.Index == slot.Index && selected.LayoutId == slot.LayoutId)
                    selectedRow = row;
            }

            if (selectedRow != null)
                _slots.CurrentCell = selectedRow.Cells[0];
            var first = _slots.CurrentRow ?? _slots.Rows.Cast<DataGridViewRow>().FirstOrDefault();
            ShowSlotDetails(first?.Tag as SceneAnimationRow);
            var nameColumn = _bits.Columns[2];
            var nameFont = nameColumn.InheritedStyle.Font;
            var namePadding = nameColumn.InheritedStyle.Padding.Horizontal + _bits.LogicalToDeviceUnits(6);
            nameColumn.MinimumWidth = Math.Max(5, _resources.Data.SharedGroups.Values.SelectMany(group => group.Resource.Timelines)
                .Select(state => TextRenderer.MeasureText(state.Name, nameFont).Width + namePadding).DefaultIfEmpty(0).Max());
            FitMapStateColumns();
        }

        private void ShowSlotDetails(SceneAnimationRow slot)
        {
            if (slot != null && slot == _inspectedSlot)
                return;

            _inspectedSlot = slot;
            _syncingBits = true;
            try
            {
                _bits.Rows.Clear();
                _mask.Clear();
                if (slot != null)
                {
                    for (var bit = 0; bit < StateCount; bit++)
                    {
                        var state = StateAt(bit);
                        var name = slot.Names[bit];
                        var row = _bits.Rows[_bits.Rows.Add(bit.ToString("X", CultureInfo.InvariantCulture), ToStateValue(state), name ?? "—")];
                        if (name != null)
                            row.Tag = state;
                    }

                    if (slot.State.HasValue && IsSingleState(slot.State.Value))
                        _mask.Text = slot.FormatMask(slot.State.Value);
                }
            }
            finally
            {
                _syncingBits = false;
            }

            _effectNow.Text = slot?.Label ??
                (_resources == null || _slots.Rows.Count > 0 ? string.Empty : "当前场景没有可预览的场地动画");
            PaintMapDetails();
            UpdateMask();
        }

        /// <summary>刷新当前播放与槽位记录，保留右侧尚未应用的选择。</summary>
        private async void RefreshSceneAnimations()
        {
            if (_readingEffects || _applyingEffects || _tabs.SelectedIndex != 1 || _resources == null || !_hasSnapshot || _animationTargets.Length == 0)
                return;

            var resources = _resources;
            var shown = _shown;
            var revision = _effectRevision;
            var simulated = _host.ZoneService?.IsInSimulatedTerritory == true;
            var targets = _animationTargets;
            _readingEffects = true;
            try
            {
                var current = await Task.Run(() => _host.EnvironmentService.ReadSceneAnimationPlayback(shown, targets));
                if (current != null && !IsDisposed && !Disposing && _tabs.SelectedIndex == 1 && ReferenceEquals(_resources, resources) &&
                    _shown.IsSameLayout(shown) && revision == _effectRevision)
                {
                    ShowAnimationRows(targets.Where((_, i) => current[i].HasValue).ToArray());
                    var detailsChanged = false;
                    var row = 0;
                    for (var i = 0; i < current.Length; i++)
                    {
                        if (current[i].HasValue)
                        {
                            var (recorded, playing, lastStarted) = current[i].Value;
                            var slot = (SceneAnimationRow)_slots.Rows[row++].Tag;
                            if (slot.Observe(recorded, playing, lastStarted, simulated))
                            {
                                PaintMapSlot(slot);
                                detailsChanged |= slot == _inspectedSlot;
                            }
                        }
                    }
                    if (detailsChanged)
                    {
                        PaintMapDetails();
                    }
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !Disposing && ReferenceEquals(_resources, resources) && revision == _effectRevision)
                    SetFeedback("读取场地效果失败。", ex);
            }
            finally
            {
                _readingEffects = false;
            }
        }

        private void ApplyEffectRow(DataGridViewRow row)
        {
            if (_inspectedSlot != null && row?.Tag is ushort state)
                ApplySceneAnimations(new[] { _inspectedSlot }, state);
        }

        private void QuickApplyMapEffect(int rowIndex, int bit)
        {
            if (rowIndex >= 0 && !_slots.Rows[rowIndex].Selected)
            {
                var clicked = _slots.Rows[rowIndex];
                _slots.ClearSelection();
                _slots.CurrentCell = clicked.Cells[0];
                clicked.Selected = true;
            }

            var rows = rowIndex < 0 ? _slots.Rows.Cast<DataGridViewRow>() : _slots.SelectedRows.Cast<DataGridViewRow>();
            var slots = rows.Select(row => row.Tag).OfType<SceneAnimationRow>()
                .Where(slot => slot.Names[bit] != null && (rowIndex >= 0 || slot.Index.HasValue))
                .OrderBy(slot => slot.Index).ThenBy(slot => slot.LayoutId).ToArray();
            if (slots.Length > 0)
                ApplySceneAnimations(slots, StateAt(bit));
        }

        private async void ApplySceneAnimations(SceneAnimationRow[] slots, ushort mask)
        {
            if (_switchingSceneVariant || _applyingEffects || !_hasSnapshot || _resources == null)
                return;

            var resources = _resources;
            var shown = _shown;
            var service = _host.EnvironmentService;
            var applied = new bool[slots.Length];
            _effectRevision++;
            _applyingEffects = true;
            RefreshEffectInput();
            RefreshSceneVariantAvailability();
            Exception failure = null;
            try
            {
                await Task.Run(() =>
                {
                    for (var i = 0; i < slots.Length; i++)
                        applied[i] = service.ApplySceneAnimation(shown, slots[i].Index, slots[i].LayoutId, mask);
                });
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                _applyingEffects = false;
            }

            if (IsDisposed || Disposing)
                return;

            RefreshEffectInput();
            RefreshSceneVariantAvailability();
            if (!ReferenceEquals(_resources, resources) || !_shown.IsSameLayout(shown))
                return;

            var count = 0;
            for (var i = 0; i < slots.Length; i++)
            {
                if (!applied[i])
                    continue;

                slots[i].Apply(mask);
                PaintMapSlot(slots[i]);
                if (_inspectedSlot == slots[i])
                    _mask.Text = slots[i].FormatMask(mask);
                count++;
            }

            PaintMapDetails();
            var message = mask == 0 && !slots[0].Index.HasValue
                ? $"已停止 {count} / {slots.Length} 项场地动画。"
                : $"状态 {ToStateValue(mask)} 已应用到 {count} / {slots.Length} 项场地动画。";
            SetFeedback(message, failure, failed: count != slots.Length);
            RefreshSceneAnimations();
        }

        private static ushort StateAt(int bit) => (ushort)(1 << bit);
        private static string ToStateValue(ushort value) => $"0x{value:X}";
        private static string FormatActLogField(ushort mask, int index) => $"{mask:X4}{LogFieldSeparator}{index:X2}";
        private static bool IsSingleState(ushort value) => (value & (value - 1)) == 0;

        private static void PaintMapSlot(SceneAnimationRow slot)
        {
            for (var bit = 0; bit < StateCount; bit++)
            {
                var state = StateAt(bit);
                var cell = slot.Row.Cells[FirstStateColumn + bit];
                var active = (slot.State.GetValueOrDefault() & state) != 0;
                var name = slot.Names[bit];
                cell.Value = active ? ActiveStateMarker : name == null ? null : AvailableStateMarker;
                cell.Style.BackColor = active ? WorkbenchTheme.Blue : Color.Empty;
                cell.Style.ForeColor = active ? WorkbenchTheme.Canvas : WorkbenchTheme.Muted;
                cell.Style.SelectionBackColor = active ? WorkbenchTheme.Blue : Color.Empty;
                cell.Style.SelectionForeColor = active ? WorkbenchTheme.Canvas : WorkbenchTheme.Muted;
                cell.ToolTipText = name == null ? $"{ToStateValue(state)} · 此槽位没有对应的时间轴" :
                    $"{ToStateValue(state)}  {name}" + (active ? $"  ·  {slot.StateSource}" : string.Empty);
            }
        }

        private void PaintMapDetails()
        {
            if (_inspectedSlot != null)
            {
                var info = _inspectedSlot.StateSource;
                _effectNow.Text = string.IsNullOrEmpty(info) ? _inspectedSlot.Label : $"{_inspectedSlot.Label}  ·  {info}";
            }

            var active = _inspectedSlot?.State ?? 0;
            foreach (DataGridViewRow row in _bits.Rows)
            {
                var isActive = (active & StateAt(row.Index)) != 0;
                row.DefaultCellStyle.BackColor = isActive ? WorkbenchTheme.AccentOutline : Color.Empty;
                row.DefaultCellStyle.ForeColor = isActive ? WorkbenchTheme.Text : row.Tag == null ? WorkbenchTheme.Dim : Color.Empty;
            }
        }

        private void UpdateMask()
        {
            var valid = TryReadMask(out var mask);
            _mask.IsInvalid = _mask.TextLength > 0 && !valid;
            if (!_syncingBits)
            {
                _syncingBits = true;
                try
                {
                    var row = valid
                        ? _bits.Rows.Cast<DataGridViewRow>().FirstOrDefault(item => item.Tag is ushort state && state == mask)
                        : null;
                    if (row != _bits.CurrentRow)
                        _bits.CurrentCell = row?.Cells[0];
                    if (row == null)
                        _bits.ClearSelection();
                }
                finally
                {
                    _syncingBits = false;
                }
            }
            RefreshEffectInput();
        }

        private bool TryReadMask(out ushort mask)
        {
            var text = _mask.Text.Trim();
            if (text.Length == LogFieldLength && text.IndexOf(LogFieldSeparator, StringComparison.Ordinal) == 4)
            {
                return ushort.TryParse(text.Substring(0, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out mask)
                    && byte.TryParse(text.Substring(9), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var slot)
                    && slot == _inspectedSlot?.Index && IsSingleState(mask);
            }

            var parsed = text.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                ? ushort.TryParse(text.Substring(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out mask)
                : ushort.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out mask);
            return parsed && IsSingleState(mask);
        }

        private void RefreshEffectInput()
        {
            var selected = _inspectedSlot != null;
            var slot = _inspectedSlot?.Index.HasValue == true;
            var enabled = selected && !_switchingSceneVariant && !_applyingEffects && _resources != null;
            _maskLabel.Text = slot ? "ACT日志字段" : "动画掩码";
            _mask.Enabled = enabled;
            _stopAnimation.Visible = selected && !slot;
            _stopAnimation.Enabled = enabled && !slot;
        }

        private sealed class SceneAnimationRow
        {
            private ushort? _recorded;
            private ushort? _applied;
            private ushort? _lastPlayed;
            private ushort? _lastStarted;

            internal SceneAnimationRow(int? index, uint layoutId, DataGridViewRow row, SharedGroupResource resource)
            {
                Index = index;
                LayoutId = layoutId;
                Row = row;
                if (resource != null)
                    foreach (var timeline in resource.Timelines)
                        for (var bit = 0; bit < StateCount; bit++)
                            if (timeline.Mask == StateAt(bit))
                                Names[bit] = timeline.Name;
            }

            internal int? Index { get; }
            internal uint LayoutId { get; }
            internal string Label => Index is int index ? $"槽位 0x{index:X2}" : $"布局 0x{LayoutId:X}";
            internal DataGridViewRow Row { get; }
            internal string[] Names { get; } = new string[StateCount];
            internal ushort? State { get; private set; }
            internal string StateSource { get; private set; }

            internal string FormatMask(ushort mask) => Index is int index ? FormatActLogField(mask, index) : ToStateValue(mask);

            internal bool Observe(ushort? recorded, ushort? playing, ushort? lastStarted, bool simulated)
            {
                if (!Index.HasValue)
                    return playing.GetValueOrDefault() != 0 ? SetState(playing, "正在播放") : SetState(null, null);

                if (recorded.HasValue && recorded != _recorded)
                {
                    _applied = null;
                    _lastPlayed = null;
                }
                _recorded = recorded;

                if (lastStarted.HasValue && lastStarted != _lastStarted)
                {
                    if (_lastStarted.HasValue && _applied.HasValue && _applied != lastStarted)
                        _applied = null;
                    _lastStarted = lastStarted;
                }
                if (playing.GetValueOrDefault() != 0)
                {
                    if (_applied.HasValue && (_applied.Value & playing.Value) == 0)
                        _applied = null;
                    _lastPlayed = playing;
                    return SetState(playing, "正在播放");
                }

                if (_applied.HasValue)
                    return SetState(_applied, "最近应用");

                // Phase data calls the playback routine directly. The packet's stored state can predate it.
                if (simulated && _lastStarted.HasValue)
                    return SetState(_lastStarted, "最近启动");
                if (recorded.HasValue)
                    return SetState(recorded, "槽位记录");
                if (_lastStarted.HasValue || _lastPlayed.HasValue)
                    return SetState(_lastStarted ?? _lastPlayed, "最近启动");
                return SetState(null, playing.HasValue ? "场景默认，未记录时间轴" : null);
            }

            internal void Apply(ushort state)
            {
                if (!Index.HasValue)
                {
                    if (state == 0)
                        SetState(null, null);
                    else
                        SetState(state, "最近应用");
                    return;
                }

                _applied = state;
                _lastPlayed = null;
                SetState(state, "最近应用");
            }

            private bool SetState(ushort? state, string source)
            {
                var changed = State != state || StateSource != source;
                State = state;
                StateSource = source;
                return changed;
            }
        }

        private sealed class MapEffectDetailGrid : DataGridViewEx
        {
            protected override void OnMouseDown(MouseEventArgs e)
            {
                var hit = HitTest(e.X, e.Y);
                if (e.Button == MouseButtons.Left && hit.Type == DataGridViewHitTestType.Cell && Rows[hit.RowIndex].Tag == null)
                    return;

                base.OnMouseDown(e);
            }
        }

        private sealed class MapEffectSlotGrid : DataGridViewEx
        {
            internal event Action<int, int> QuickApplyRequested;

            protected override void OnMouseDown(MouseEventArgs e)
            {
                var hit = HitTest(e.X, e.Y);
                if (e.Button == MouseButtons.Left && hit.ColumnIndex >= FirstStateColumn &&
                    (hit.Type == DataGridViewHitTestType.Cell || hit.Type == DataGridViewHitTestType.ColumnHeader))
                {
                    // Handle state clicks before the grid changes the selection for a batch.
                    if (e.Clicks == 1)
                        QuickApplyRequested?.Invoke(hit.RowIndex, hit.ColumnIndex - FirstStateColumn);
                    return;
                }

                base.OnMouseDown(e);
            }
        }
    }
}
