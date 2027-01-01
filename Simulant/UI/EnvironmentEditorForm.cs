using Simulant.Core;
using Simulant.Core.Environment;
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
    internal sealed partial class EnvironmentEditorForm : FormEx
    {
        private readonly PluginHost _host;
        private readonly Timer _poll = new Timer { Interval = 500 };
        private readonly LabelEx _region = MakeLabel("等待游戏区域", LabelTone.Heading);
        private readonly LabelEx _feedback = MakeLabel(string.Empty, LabelTone.Muted);
        private readonly LabelEx _weatherNow = MakeLabel(string.Empty, LabelTone.Muted);
        private readonly DataGridViewEx _weather = ConfigureGrid(new DataGridViewEx(), 2.2);
        private readonly TableLayoutPanel _timeBar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, Margin = Padding.Empty, ColumnCount = 4, RowCount = 1, Enabled = false
        };
        private readonly LabelEx _timeNow = new LabelEx
        {
            Text = "--:--", Tone = LabelTone.Heading, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
            Cursor = Cursors.Hand, AccessibleName = "编辑艾欧泽亚时间"
        };
        private readonly TextBoxEx _timeInput = new TextBoxEx
        {
            AccessibleName = "艾欧泽亚时间", Visible = false, Font = WorkbenchTheme.SectionFont,
            TextAlign = HorizontalAlignment.Center, BorderStyle = BorderStyle.None
        };
        private readonly ButtonEx _restoreTime = new ButtonEx
        {
            Text = "恢复时间", Enabled = false, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Left, Padding = new Padding(6, 1, 6, 1), Margin = new Padding(8, 0, 10, 0)
        };
        private readonly TimeSlider _timeSlider = new TimeSlider
        {
            AccessibleName = "艾欧泽亚时间（分钟）", Anchor = AnchorStyles.Left | AnchorStyles.Right,
            AutoSize = false, Height = 24, TickStyle = TickStyle.None, Maximum = 24 * 60 - 1, LargeChange = 60,
            BackColor = WorkbenchTheme.Surface, Margin = Padding.Empty
        };
        private readonly TabControlEx _tabs = new TabControlEx
        {
            Dock = DockStyle.Fill, Margin = Padding.Empty
        };
        private readonly CheckBoxEx _keepOnTop = new CheckBoxEx
        {
            Text = "窗口置顶", Style = CheckBoxStyle.Switch, Dock = DockStyle.Right, Width = 130, Margin = Padding.Empty
        };
        private readonly ButtonEx _refresh = new ButtonEx { Text = "刷新", Dock = DockStyle.Right, Width = 76, Margin = Padding.Empty };
        private readonly FlowLayoutPanel _sceneVariants = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 8), Visible = false
        };
        private readonly ComboBoxEx _sceneVariant = new ComboBoxEx { DropDownStyle = ComboBoxStyle.DropDownList, Width = 128 };

        private LiveEnvironment _shown;
        private LiveEnvironment? _timeEdit;
        private GameDataService _gameData;
        private EditorResources _resources;
        private bool _hasSnapshot;
        private bool _loading;
        private bool _switchingSceneVariant;
        private bool _reloadRequested;
        private int _weatherId = -1;

        internal EnvironmentEditorForm(PluginHost host)
        {
            SuspendLayout();
            _host = host;
            _collisionInspector = new CollisionInspector(host);
            Text = "场景调整";
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            Icon = PluginWindowIcon;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1100, 800);
            MinimumSize = new Size(400, 200);
            Padding = new Padding(16);

            _keepOnTop.CheckedChanged += (_, __) => TopMost = _keepOnTop.Checked;
            _keepOnTop.Checked = true;
            _refresh.Click += (_, __) => UpdateView(true);
            var header = new PanelEx { Dock = DockStyle.Fill, Padding = new Padding(14, 10, 10, 10), Margin = new Padding(0, 0, 0, 10) };
            header.Controls.Add(_region);
            header.Controls.Add(_keepOnTop);
            header.Controls.Add(_refresh);

            _sceneVariants.Controls.Add(new LabelEx
            {
                Text = "场景版型", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 5, 0)
            });
            _sceneVariants.Controls.Add(_sceneVariant);
            _sceneVariant.SelectionChangeCommitted += ApplySceneVariant;
            _sceneVariant.FontChanged += (_, __) => FitSceneVariant();
            _sceneVariant.DpiChangedAfterParent += (_, __) => FitSceneVariant();

            _tabs.TabPages.Add(BuildWeatherTab());
            _tabs.TabPages.Add(BuildMapTab());
            _studioTab = BuildStudioTab();
            _tabs.TabPages.Add(_studioTab);
            _collisionTab = BuildCollisionTab();
            RefreshCollisionResults();
            _tabs.SelectedIndexChanged += (_, __) =>
            {
                RefreshSceneAnimations();
                RefreshStudioState();
            };

            var root = MakeRows();
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            root.Controls.Add(header, 0, 0);
            root.Controls.Add(_sceneVariants, 0, 1);
            root.Controls.Add(_tabs, 0, 2);
            root.Controls.Add(_feedback, 0, 3);
            Controls.Add(root);

            _poll.Tick += (_, __) =>
            {
                RefreshCollisionResults();
                RefreshStudioState();
                UpdateView();
            };
            RefreshEffectInput();
            ResumeLayout(true);
        }

        private TabPageEx BuildWeatherTab()
        {
            var icon = new DataGridViewImageColumn
            {
                HeaderText = "",
                Width = _weather.LogicalToDeviceUnits(56),
                ImageLayout = DataGridViewImageCellLayout.Zoom,
                DefaultCellStyle = new DataGridViewCellStyle { NullValue = null, Padding = new Padding(8, 4, 8, 4) }
            };
            _weather.DpiChangedAfterParent += (_, __) => icon.Width = _weather.LogicalToDeviceUnits(56);
            _weather.Columns.Add(icon);
            _weather.Columns.Add(MakeColumn("天气", DataGridViewAutoSizeColumnMode.Fill));
            _weather.Columns.Add(MakeColumn("ID"));
            _weather.Columns.Add(MakeColumn("状态"));
            _weather.CellMouseClick += (_, e) =>
            {
                if (e.Button == MouseButtons.Left && e.RowIndex >= 0)
                    ApplyWeather(_weather.Rows[e.RowIndex]);
            };
            _weather.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    ApplyWeather(_weather.CurrentRow);
                }
            };

            var tab = new TabPageEx { Text = "天气", Padding = new Padding(14) };
            var layout = MakeRows();
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(BuildTimeBar(), 0, 0);
            layout.Controls.Add(_weatherNow, 0, 1);
            layout.Controls.Add(_weather, 0, 2);
            tab.Controls.Add(layout);
            return tab;
        }

        private TableLayoutPanel BuildTimeBar()
        {
            var clock = new Panel
            {
                Size = new Size(62, 26), Anchor = AnchorStyles.Left, Margin = Padding.Empty
            };
            clock.Controls.Add(_timeNow);
            clock.Controls.Add(_timeInput);
            clock.Layout += (_, __) => _timeInput.SetBounds(0, (clock.Height - _timeInput.Height) / 2, clock.Width, _timeInput.Height);
            _timeBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _timeBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _timeBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _timeBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _timeBar.Controls.Add(new LabelEx
            {
                Text = "ET", ForeColor = WorkbenchTheme.Muted, AutoSize = true, Anchor = AnchorStyles.Left, Margin = Padding.Empty
            }, 0, 0);
            _timeBar.Controls.Add(clock, 1, 0);
            _timeBar.Controls.Add(_restoreTime, 2, 0);
            _timeBar.Controls.Add(_timeSlider, 3, 0);

            _timeNow.Click += (_, __) =>
            {
                _timeEdit = _shown;
                _timeInput.Text = _timeNow.Text;
                _timeNow.Hide();
                _timeInput.Show();
                _timeInput.Focus();
                _timeInput.SelectAll();
            };
            _timeInput.KeyDown += TimeInputKeyDown;
            _timeInput.Leave += (_, __) => FinishTimeEdit(_timeInput.Text != _timeNow.Text);
            _restoreTime.Click += (_, __) => ApplyEorzeaTime(null);
            _timeSlider.Scroll += (_, __) => ApplyEorzeaTime(_timeSlider.Value);
            return _timeBar;
        }

        private static TableLayoutPanel MakeRows()
        {
            var layout = new TableLayoutPanel { ColumnCount = 1, Dock = DockStyle.Fill, Margin = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return layout;
        }

        private static TableLayoutPanel MakeBar(LabelEx status, Control action)
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = Padding.Empty, ColumnCount = 2, RowCount = 1 };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panel.Controls.Add(status, 0, 0);
            action.Anchor = AnchorStyles.Right;
            panel.Controls.Add(action, 1, 0);
            return panel;
        }

        private static LabelEx MakeLabel(string text, LabelTone tone) => new LabelEx
        {
            Text = text,
            Tone = tone,
            Dock = DockStyle.Fill,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };

        private static T ConfigureGrid<T>(T grid, double rowHeightFactor) where T : DataGridViewEx
        {
            grid.Dock = DockStyle.Fill;
            grid.Margin = Padding.Empty;
            grid.ReadOnly = true;
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AllowUserToResizeColumns = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.ScrollBars = ScrollBars.Vertical;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.SetRowHeights(rowHeightFactor, headerHeight: 29);
            return grid;
        }

        private static DataGridViewTextBoxColumn MakeColumn(string title,
            DataGridViewAutoSizeColumnMode sizeMode = DataGridViewAutoSizeColumnMode.AllCells)
            => new DataGridViewTextBoxColumn
            {
                HeaderText = title,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                ReadOnly = true,
                AutoSizeMode = sizeMode
            };

        protected override void OnLoad(EventArgs e)
        {
            var area = Screen.FromControl(this).WorkingArea;
            var width = Math.Min(Width, area.Width);
            var height = Math.Min(Height, area.Height);
            if (width != Width || height != Height)
            {
                Bounds = new Rectangle(area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2, width, height);
            }
            base.OnLoad(e);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UpdateView();
            _poll.Start();
        }

        private static int GetGridContentWidth(DataGridView grid, int height)
        {
            return grid.Columns.Cast<DataGridViewColumn>().Where(column => column.Visible)
                .Sum(column => column.AutoSizeMode == DataGridViewAutoSizeColumnMode.None ? column.Width :
                    Math.Max(column.MinimumWidth, column.GetPreferredWidth(DataGridViewAutoSizeColumnMode.AllCells, true)))
                + GetGridScrollbarWidth(grid, height);
        }

        private static int GetGridScrollbarWidth(DataGridView grid, int height)
            => grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + grid.ColumnHeadersHeight > height
                ? SystemInformation.VerticalScrollBarWidth : 0;

        /// <summary>区域或副本槽列表变化时重读资源。常规刷新读取生效的天气、日照时间和场地动画。</summary>
        private async void UpdateView(bool reload = false)
        {
            if (_loading || _switchingSceneVariant)
            {
                _reloadRequested |= reload;
                return;
            }

            var environment = _host.EnvironmentService;
            _loading = true;
            EditorResources pendingResources = null;
            try
            {
                var (available, current) = await Task.Run(() =>
                {
                    LiveEnvironment region = default;
                    return (environment != null && environment.TryReadCurrent(out region), region);
                });
                if (IsDisposed || Disposing || _switchingSceneVariant)
                    return;

                if (!available)
                {
                    if (_hasSnapshot)
                        ResetView();
                    _region.Text = _host.PluginReady ? "等待区域加载" : "等待连接游戏";
                    return;
                }

                var game = GameDataService.Instance;
                if (_resources != null && _shown.IsSameMapEffectList(current) && ReferenceEquals(game, _gameData) && !reload)
                {
                    var changed = _shown.LayerFilterKey != current.LayerFilterKey;
                    if (changed)
                    {
                        var slots = await Task.Run(() => ReadSlots(current));
                        if (IsDisposed || Disposing || _switchingSceneVariant ||
                            !environment.TryReadCurrent(out var live) || !current.IsSameLayout(live))
                            return;

                        _shown = live;
                        _sceneVariant.SelectedIndex = CurrentSceneVariant(_resources.Data.LayerSetKeys);
                        SetSceneAnimationTargets(slots);
                    }
                    else
                    {
                        _shown = current;
                    }

                    RefreshCurrent();
                    return;
                }

                if (_hasSnapshot)
                    ResetView();

                _hasSnapshot = true;
                _shown = current;
                _gameData = game;
                _region.Text = $"区域 {current.TerritoryId} · 正在读取资源";
                var loaded = await Task.Run(() =>
                {
                    var slots = ReadSlots(current);
                    var resources = EditorResources.Load(game, current.TerritoryId);
                    try
                    {
                        var matches = environment.TryReadCurrent(out var live) && current.IsSameLayout(live);
                        return (Slots: slots, Resources: resources, Matches: matches, Live: live);
                    }
                    catch
                    {
                        resources.Dispose();
                        throw;
                    }
                });
                pendingResources = loaded.Resources;
                if (IsDisposed || Disposing || _switchingSceneVariant)
                {
                    return;
                }

                if (!_hasSnapshot || !_shown.IsSameLayout(current) || !loaded.Matches ||
                    !ReferenceEquals(game, GameDataService.Instance))
                {
                    ResetView();
                    return;
                }

                _resources = pendingResources;
                pendingResources = null;
                _shown = loaded.Live;
                ShowResources(loaded.Slots);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    _region.Text = _hasSnapshot ? $"区域 {_shown.TerritoryId}" : "等待游戏区域";
                    SetFeedback("无法读取场景数据。", ex);
                }
            }
            finally
            {
                pendingResources?.Dispose();
                _loading = false;
                if (_reloadRequested && !IsDisposed && !Disposing)
                {
                    _reloadRequested = false;
                    UpdateView(true);
                }
            }
        }

        private static (int Index, uint LayoutId)[] ReadSlots(LiveEnvironment current)
        {
            var slots = new List<(int Index, uint LayoutId)>();
            for (var index = 0; index < current.SlotCount; index++)
            {
                var id = current.MapEffects.GetItem(index).LayoutId.Get();
                if (id != 0)
                    slots.Add((index, id));
            }
            return slots.ToArray();
        }

        private void ShowResources((int Index, uint LayoutId)[] slots)
        {
            var resources = _resources;
            _region.Text = $"{resources.Data.Name}  ·  区域 {_shown.TerritoryId}";
            foreach (var item in resources.Data.Weather)
            {
                resources.Icons.TryGetValue(item.Icon, out var icon);
                _weather.Rows[_weather.Rows.Add(icon, item.Name, item.Id)].Tag = item;
            }
            SetSceneAnimationTargets(slots);
            ShowSceneVariants(resources.Data.LayerSetKeys);

            if (_weather.Rows.Count > 0)
            {
                var active = _weather.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => ((WeatherChoice)row.Tag).Id == _shown.WeatherId);
                _weather.CurrentCell = (active ?? _weather.Rows[0]).Cells[1];
            }

            RefreshCurrent();
            RefreshEffectInput();
        }

        private void RefreshCurrent()
        {
            RefreshTimeControls();
            if (_weatherId != _shown.WeatherId)
            {
                _weatherId = _shown.WeatherId;
                string active = null;
                foreach (DataGridViewRow row in _weather.Rows)
                {
                    var choice = (WeatherChoice)row.Tag;
                    var selected = choice.Id == _weatherId;
                    row.Cells[3].Value = selected ? "生效中" : null;
                    if (selected)
                    {
                        active = choice.Name;
                        row.Cells[3].Style.ForeColor = WorkbenchTheme.Accent;
                    }
                }

                _weatherNow.Text = active != null ? $"当前天气  {active}" : $"当前天气 ID  {_weatherId}";
                if (_resources?.Data.Weather.Length == 0)
                    _weatherNow.Text += "   ·   当前区域没有可选天气";
            }
            RefreshSceneAnimations();
            RefreshSceneVariantAvailability();
        }

        private void RefreshTimeControls()
        {
            var available = !_switchingSceneVariant && _resources != null && _shown.Scene.Ptr != IntPtr.Zero;
            if (_timeEdit.HasValue && (!available || !_timeEdit.Value.IsSameScene(_shown)))
                FinishTimeEdit(false);
            _timeBar.Enabled = available;
            if (!available)
            {
                _timeNow.Text = "--:--";
                _restoreTime.Enabled = false;
                return;
            }

            // 部分地图用 86400 秒表示午夜。
            if (!_timeEdit.HasValue && !_timeSlider.Capture)
                ShowEorzeaTime((int)_shown.DayTimeSeconds / 60 % (24 * 60), _host.EnvironmentService.HasTimeOverride(_shown));
        }

        private void TimeInputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Escape)
                return;

            e.SuppressKeyPress = true;
            FinishTimeEdit(e.KeyCode == Keys.Enter, keepInvalid: true);
        }

        private void FinishTimeEdit(bool apply, bool keepInvalid = false)
        {
            if (!_timeEdit.HasValue)
                return;

            int? minute = null;
            if (apply)
            {
                var input = _timeInput.Text.Trim().Replace('：', ':');
                if (DateTime.TryParseExact(input, new[] { "H:mm", "HHmm" }, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var time))
                    minute = time.Hour * 60 + time.Minute;
                else if (keepInvalid)
                {
                    _timeInput.IsInvalid = true;
                    _timeInput.SelectAll();
                    SetFeedback("请输入 00:00 至 23:59 的时间，例如 13:46。", failed: true);
                    return;
                }
            }

            _timeEdit = null;
            _timeInput.Hide();
            _timeNow.Show();
            if (_timeInput.IsInvalid)
            {
                _timeInput.IsInvalid = false;
                SetFeedback(string.Empty);
            }
            if (minute.HasValue)
                ApplyEorzeaTime(minute.Value);
        }

        private void ShowEorzeaTime(int minute, bool adjusted)
        {
            _timeSlider.Value = minute;
            _timeNow.Text = $"{minute / 60:00}:{minute % 60:00}";
            _timeNow.ForeColor = adjusted ? WorkbenchTheme.Accent : WorkbenchTheme.Text;
            _restoreTime.Enabled = adjusted;
        }

        private void ApplyEorzeaTime(int? minute)
        {
            var environment = _host.EnvironmentService;
            try
            {
                if (!minute.HasValue)
                {
                    environment.RestoreEorzeaTime();
                    _restoreTime.Enabled = false;
                    SetFeedback("已恢复场景时间。");
                    UpdateView();
                }
                else if (environment.TrySetEorzeaTime(_shown, minute.Value))
                {
                    ShowEorzeaTime(minute.Value, true);
                    SetFeedback("日照已固定。关闭场景调整窗口或切换区域时自动恢复。");
                }
                else
                {
                    SetFeedback("场景已变化，请刷新后重试。", failed: true);
                }
            }
            catch (Exception ex)
            {
                SetFeedback("调整艾欧泽亚时间失败。", ex);
            }
        }

        private void ShowSceneVariants(uint[] keys)
        {
            _sceneVariant.Items.Clear();
            _sceneVariants.Visible = keys.Length > 1;
            if (keys.Length <= 1)
                return;

            for (var index = 0; index < keys.Length; index++)
                _sceneVariant.Items.Add(index == 0 ? $"{keys[index]} （默认）" : keys[index].ToString());

            FitSceneVariant();
            _sceneVariant.SelectedIndex = CurrentSceneVariant(keys);
        }

        private void FitSceneVariant()
        {
            if (_sceneVariant.Items.Count == 0)
                return;

            _sceneVariant.Width = Math.Max(_sceneVariant.LogicalToDeviceUnits(128), _sceneVariant.PreferredFieldWidth);
        }

        private int CurrentSceneVariant(uint[] keys)
            => _shown.LayerFilterKey == 0 ? 0 : Array.IndexOf(keys, _shown.LayerFilterKey);

        private void RefreshSceneVariantAvailability()
            => _sceneVariant.Enabled = !_switchingSceneVariant && !_applyingEffects && _resources != null &&
                _host.FirewallEnabled && _host.ZoneService.IsInSimulatedTerritory && !_host.IsSwitchingTerritory;

        private async void ApplySceneVariant(object sender, EventArgs e)
        {
            var keys = _resources?.Data.LayerSetKeys;
            var index = _sceneVariant.SelectedIndex;
            if (keys == null || index < 0 || index == CurrentSceneVariant(keys))
                return;

            var key = index == 0 ? 0u : keys[index];
            var territoryId = _shown.TerritoryId;
            _switchingSceneVariant = true;
            RefreshTimeControls();
            RefreshSceneVariantAvailability();
            RefreshEffectInput();
            try
            {
                await Task.Run(() => _host.ZoneService.SwitchSceneVariantAsync(territoryId, key));
                _host.RefreshSpawnPointPicker();
                if (!IsDisposed && !Disposing)
                    SetFeedback("已切换场景版型。");
            }
            catch (Exception error)
            {
                if (!IsDisposed && !Disposing)
                {
                    _sceneVariant.SelectedIndex = CurrentSceneVariant(keys);
                    SetFeedback("切换场景版型失败。", error);
                }
            }
            finally
            {
                _switchingSceneVariant = false;
                if (!IsDisposed && !Disposing)
                    RefreshEffectInput();
            }
        }

        private void ApplyWeather(DataGridViewRow row)
        {
            if (_switchingSceneVariant || _resources == null || !_hasSnapshot || !(row?.Tag is WeatherChoice choice))
                return;

            try
            {
                if (_host.EnvironmentService.TrySetCurrentWeather(_shown, choice.Id))
                    SetFeedback($"已应用天气  {choice.Name}");
                else
                    SetFeedback("区域已变化，请刷新后重试。", failed: true);
            }
            catch (Exception ex)
            {
                SetFeedback("更改天气失败。", ex);
            }
        }

        private void ResetView()
        {
            _hasSnapshot = false;
            _gameData = null;
            _weather.Rows.Clear();
            _animationTargets = Array.Empty<(int? Index, uint LayoutId)>();
            _inspectedSlot = null;
            _slots.Rows.Clear();
            _sceneVariants.Visible = false;
            _sceneVariant.Items.Clear();
            ShowSlotDetails(null);
            _resources?.Dispose();
            _resources = null;
            _weatherId = -1;
            _weatherNow.Text = string.Empty;
            RefreshTimeControls();
            _effectNow.Text = string.Empty;
            SetFeedback(string.Empty);
            RefreshEffectInput();
        }

        private void SetFeedback(string text, Exception error = null, bool failed = false)
        {
            _feedback.ForeColor = failed || error != null ? WorkbenchTheme.PaleRed : WorkbenchTheme.Muted;
            _feedback.Text = error == null ? text : $"{text} {error.Message}";
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            (ActiveControl as NumericTextBoxEx)?.CommitEdit();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    _host.EnvironmentService.RestoreEorzeaTime();
                }
                catch (Exception error)
                {
                    _host.LogWarning("恢复场景时间失败：" + error.Message);
                }
                DisposeCollisionTools();
                FlushStudioSettings();
                _studioSaveTimer.Dispose();
                _studioHints.Dispose();
                _poll.Dispose();
                _resources?.Dispose();
            }
            base.Dispose(disposing);
        }

        private sealed class TimeSlider : TrackBar
        {
            private const int TbmGetThumbRect = 0x0400 + 25;
            private const int TbmGetChannelRect = 0x0400 + 26;

            internal TimeSlider()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnValueChanged(EventArgs e)
            {
                base.OnValueChanged(e);
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var track = GetTrackRect(TbmGetChannelRect);
                var thumb = GetTrackRect(TbmGetThumbRect);
                // 滑块中心的行程比轨道短一个滑块宽度，刻度沿实际行程排列。
                var left = track.Left + thumb.Width / 2;
                var length = track.Width - thumb.Width;
                var center = thumb.Left + thumb.Width / 2;
                var y = ClientSize.Height / 2;
                var thickness = LogicalToDeviceUnits(2);
                var g = e.Graphics;
                using (var rail = new SolidBrush(WorkbenchTheme.Dim))
                using (var minor = new SolidBrush(WorkbenchTheme.Muted))
                using (var major = new SolidBrush(WorkbenchTheme.Text))
                {
                    g.FillRectangle(rail, left, y - thickness / 2, length, thickness);
                    for (var hour = 0; hour <= 24; hour++)
                    {
                        var large = hour % 6 == 0;
                        var minute = Math.Min(hour * 60, Maximum);
                        var x = left + (int)Math.Round((double)length * minute / Maximum);
                        var height = LogicalToDeviceUnits(large ? 20 : 8);
                        var width = large ? thickness : LogicalToDeviceUnits(1);
                        g.FillRectangle(large ? major : minor, x - width / 2, y - height / 2, width, height);
                    }
                }

                var radius = LogicalToDeviceUnits(7);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var fill = new SolidBrush(Enabled ? WorkbenchTheme.Accent : WorkbenchTheme.Dim))
                using (var outline = new Pen(Focused ? WorkbenchTheme.Text : BackColor, thickness))
                {
                    g.FillEllipse(fill, center - radius, y - radius, 2 * radius, 2 * radius);
                    g.DrawEllipse(outline, center - radius, y - radius, 2 * radius, 2 * radius);
                }
            }

            private unsafe Rectangle GetTrackRect(int message)
            {
                int* rect = stackalloc int[4];
                var request = Message.Create(Handle, message, IntPtr.Zero, (IntPtr)rect);
                DefWndProc(ref request);
                return Rectangle.FromLTRB(rect[0], rect[1], rect[2], rect[3]);
            }
        }

        private sealed class EditorResources : IDisposable
        {
            internal TerritoryEnvironmentData Data { get; }
            internal Dictionary<int, Bitmap> Icons { get; } = new Dictionary<int, Bitmap>();

            private EditorResources(TerritoryEnvironmentData data) => Data = data;

            internal static EditorResources Load(GameDataService game, uint territory)
            {
                var resources = new EditorResources(TerritoryEnvironmentData.Load(game, territory));
                try
                {
                    foreach (var iconId in resources.Data.Weather.Select(weather => weather.Icon).Where(id => id > 0).Distinct())
                        resources.Icons.Add(iconId, GameIcon.Load(game, iconId));
                    return resources;
                }
                catch
                {
                    resources.Dispose();
                    throw;
                }
            }

            public void Dispose()
            {
                foreach (var icon in Icons.Values)
                    icon?.Dispose();
            }
        }
    }
}
