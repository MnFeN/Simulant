using Lumina.Excel.Sheets;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.Character;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Simulant.UI
{
    internal sealed class JobSelectionForm : FormEx
    {
        // 带边框的职业图标从 062101 开始，编号对应 ClassJob 行号。
        private const int JobIconBase = 62100;

        private enum ImplementationStatus
        {
            Unimplemented,
            Untested,
            Implemented
        }

        private static readonly Dictionary<Job, ImplementationStatus> JobStatuses = new Dictionary<Job, ImplementationStatus>
        {
            [Job.PLD] = ImplementationStatus.Implemented,
            [Job.WAR] = ImplementationStatus.Implemented,
            [Job.DRK] = ImplementationStatus.Implemented,
            [Job.GNB] = ImplementationStatus.Implemented,
            [Job.WHM] = ImplementationStatus.Implemented,
            [Job.AST] = ImplementationStatus.Untested,
            [Job.DRG] = ImplementationStatus.Implemented,
            [Job.MCH] = ImplementationStatus.Untested,
            [Job.SMN] = ImplementationStatus.Implemented,
            [Job.RDM] = ImplementationStatus.Untested,
            [Job.PCT] = ImplementationStatus.Implemented
        };

        private static readonly (int JobType, string Name)[] Roles =
        {
            (1, "防护职业"),
            (2, "治疗职业"),
            (3, "近战职业"),
            (4, "远程物理"),
            (5, "远程魔法")
        };

        internal JobSelectionForm(GameDataService data, Action<Job> selectJob)
        {
            AutoScaleMode = AutoScaleMode.Font;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Opacity = 0.96;
            Text = "职业选择";
            BackColor = WorkbenchTheme.QuickControl.Background;
            DoubleBuffered = true;
            AutoScroll = true;

            // 纯治疗和护盾治疗在同一行显示。
            var jobs = data.GetSheet<ClassJob>()
                .Where(job => job.JobIndex > 0)
                .OrderBy(job => job.UIPriority)
                .ToLookup(job => job.JobType == 6 ? 2 : job.JobType);

            var spacing = WorkbenchTheme.SmallFont.Height / 4;
            var layout = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Margin = Padding.Empty,
                Padding = new Padding(spacing * 4, spacing * 3, spacing * 4, spacing * 3)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.Controls.Add(MakeLabel(Text, WorkbenchTheme.PresetTitleFont, ForeColor), 0, 0);

            var close = new PickerButton
            {
                Text = "×",
                AccessibleName = "关闭职业选择",
                Font = WorkbenchTheme.SectionFont,
                Anchor = AnchorStyles.Right,
                Padding = new Padding(spacing),
                Margin = Padding.Empty
            };
            close.Click += (_, __) => Hide();
            layout.Controls.Add(close, 1, 0);

            var legend = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, spacing, 0, spacing)
            };
            var implemented = MakeLabel("已实现", WorkbenchTheme.SmallFont, WorkbenchTheme.Green);
            var untested = MakeLabel("未测试", WorkbenchTheme.SmallFont, WorkbenchTheme.Yellow);
            var legendMargin = new Padding(0, 0, spacing * 4, 0);
            implemented.Margin = legendMargin;
            untested.Margin = legendMargin;
            legend.Controls.Add(implemented);
            legend.Controls.Add(untested);
            legend.Controls.Add(MakeLabel("未实现", WorkbenchTheme.SmallFont, WorkbenchTheme.Red));
            layout.Controls.Add(legend, 0, 1);
            layout.SetColumnSpan(legend, 2);

            var hint = MakeLabel("可用指令调整职业和等级，如：/e sim PLD 100",
                WorkbenchTheme.SmallFont, WorkbenchTheme.Muted);
            hint.Margin = new Padding(0, 0, 0, spacing * 2);
            layout.Controls.Add(hint, 0, 2);
            layout.SetColumnSpan(hint, 2);

            var grid = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1 + Roles.Max(role => jobs[role.JobType].Count()),
                RowCount = Roles.Length,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Padding = new Padding(0, spacing, 0, 0)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            for (var column = 1; column < grid.ColumnCount; column++)
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 1));
            grid.Paint += (_, e) =>
            {
                using (var border = new Pen(WorkbenchTheme.Stroke))
                    e.Graphics.DrawLine(border, 0, 0, grid.ClientSize.Width, 0);
            };
            for (var i = 0; i < Roles.Length; i++)
            {
                var (jobType, name) = Roles[i];
                var role = MakeLabel(name, WorkbenchTheme.SmallFont, WorkbenchTheme.Muted);
                role.Margin = new Padding(0, 0, spacing * 3, 0);
                grid.Controls.Add(role, 0, i);
                var column = 1;
                foreach (var row in jobs[jobType])
                {
                    var job = (Job)row.RowId;
                    JobStatuses.TryGetValue(job, out var status);
                    var tile = new PickerButton
                    {
                        Text = row.Name.ExtractText(),
                        ForeColor = StatusColor(status),
                        Font = WorkbenchTheme.SmallFont,
                        Image = GameIcon.Load(data, JobIconBase + (int)row.RowId),
                        Anchor = AnchorStyles.Left | AnchorStyles.Right,
                        Padding = new Padding(spacing * 2, spacing, spacing * 2, spacing),
                        Margin = Padding.Empty
                    };
                    tile.Click += (_, __) =>
                    {
                        Hide();
                        selectJob(job);
                    };
                    grid.Controls.Add(tile, column, i);
                    column++;
                }
            }
            layout.Controls.Add(grid, 0, 3);
            layout.SetColumnSpan(grid, 2);
            Controls.Add(layout);
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                parameters.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                return parameters;
            }
        }

        internal void PlaceNear(Rectangle anchor)
        {
            var area = Screen.FromRectangle(anchor).WorkingArea;
            MaximumSize = area.Size;
            PerformLayout();
            var gap = LogicalToDeviceUnits(8);
            var y = anchor.Top + (anchor.Height - Height) / 2;
            int x;
            if (anchor.Right + gap + Width <= area.Right)
                x = anchor.Right + gap;
            else if (anchor.Left - gap - Width >= area.Left)
                x = anchor.Left - gap - Width;
            else
            {
                x = anchor.Right - Width;
                var below = area.Bottom - anchor.Bottom;
                var above = anchor.Top - area.Top;
                y = below >= Height + gap || below >= above ? anchor.Bottom + gap : anchor.Top - gap - Height;
            }

            Location = new Point(Math.Max(area.Left, Math.Min(x, area.Right - Width)),
                Math.Max(area.Top, Math.Min(y, area.Bottom - Height)));
        }

        private static Label MakeLabel(string text, Font font, Color color)
            => new Label
            {
                Text = text,
                Font = font,
                ForeColor = color,
                AutoSize = true,
                UseMnemonic = false,
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty
            };

        private static Color StatusColor(ImplementationStatus status)
        {
            switch (status)
            {
                case ImplementationStatus.Implemented:
                    return WorkbenchTheme.Green;
                case ImplementationStatus.Untested:
                    return WorkbenchTheme.Yellow;
                default:
                    return WorkbenchTheme.Red;
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return;

            using (var outline = WorkbenchTheme.RoundedRect(ClientRectangle, LogicalToDeviceUnits(12)))
            {
                var old = Region;
                Region = new Region(outline);
                old?.Dispose();
            }
        }

        private sealed class PickerButton : Button
        {
            private const TextFormatFlags TextFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

            internal PickerButton()
            {
                AutoSize = true;
                AutoSizeMode = AutoSizeMode.GrowAndShrink;
                SetStyle(ControlStyles.Selectable, false);
                SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
                TabStop = false;
                UseMnemonic = false;
                FlatStyle = FlatStyle.Flat;
                Cursor = Cursors.Hand;
            }

            private int IconSize => Image == null ? 0 : Font.Height * 2;

            public override Size GetPreferredSize(Size proposedSize)
            {
                var text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFlags);
                return new Size(Math.Max(text.Width, IconSize) + Padding.Horizontal,
                    text.Height + IconSize + Padding.Vertical);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
                var iconSize = IconSize;
                if (Image != null)
                {
                    e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    e.Graphics.DrawImage(Image, (Width - iconSize) / 2, Padding.Top, iconSize, iconSize);
                }

                var caption = new Rectangle(Padding.Left, Padding.Top + iconSize,
                    Width - Padding.Horizontal, Height - Padding.Vertical - iconSize);
                TextRenderer.DrawText(e.Graphics, Text, Font, caption, ForeColor,
                    TextFlags | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                    Image?.Dispose();
                base.Dispose(disposing);
            }
        }
    }
}
