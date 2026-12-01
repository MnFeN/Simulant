using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Simulant.UI
{
    internal sealed class TraySliderForm : FormEx
    {
        private const int CornerRadius = 14;
        private const int SlideDurationMs = 220;
        private const int FadeDurationMs = 140;
        private const int FrameIntervalMs = 15;
        private readonly Timer _dismissTimer = new Timer { Interval = 15000 };
        private Timer _animationTimer;

        internal TraySliderForm(string title, string message, string confirmText, Action confirm = null)
        {
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Opacity = 0;
            BackColor = WorkbenchTheme.Surface;
            Text = title;
            DoubleBuffered = true;

            var workArea = Screen.PrimaryScreen.WorkingArea;
            var margin = LogicalToDeviceUnits(16);
            var inset = LogicalToDeviceUnits(20);
            var width = Math.Min(LogicalToDeviceUnits(420), workArea.Width - 2 * margin);
            var contentWidth = width - 2 * inset;
            var markSize = LogicalToDeviceUnits(38);

            var mark = new SimulantMark
            {
                Location = new Point(inset, inset),
                Size = new Size(markSize, markSize)
            };
            var heading = new Label
            {
                Text = title,
                Font = WorkbenchTheme.PresetTitleFont,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(mark.Right + LogicalToDeviceUnits(8), mark.Top),
                Size = new Size(contentWidth - markSize - LogicalToDeviceUnits(8), mark.Height)
            };
            var body = new Label
            {
                Text = message,
                Font = WorkbenchTheme.BodyFont,
                ForeColor = WorkbenchTheme.Muted,
                UseMnemonic = false,
                UseCompatibleTextRendering = false,
                Location = new Point(inset, mark.Bottom + LogicalToDeviceUnits(10))
            };
            body.Size = new Size(contentWidth, body.GetPreferredSize(new Size(contentWidth, 0)).Height);

            var divider = new Panel
            {
                BackColor = WorkbenchTheme.Stroke,
                Location = new Point(inset, body.Bottom + LogicalToDeviceUnits(16)),
                Size = new Size(contentWidth, 1)
            };
            var buttonTop = divider.Bottom + LogicalToDeviceUnits(14);
            var buttonHeight = LogicalToDeviceUnits(34);
            var confirmButton = new ButtonEx
            {
                Text = confirmText,
                Tone = ButtonTone.Primary,
                Cursor = Cursors.Hand,
                Size = new Size(LogicalToDeviceUnits(128), buttonHeight)
            };
            confirmButton.Location = new Point(width - inset - confirmButton.Width, buttonTop);
            confirmButton.Click += (_, __) =>
            {
                Close();
                confirm?.Invoke();
            };

            ClientSize = new Size(width, confirmButton.Bottom + inset);
            Location = new Point(workArea.Right - Width - margin, workArea.Bottom - Height - margin);
            Controls.AddRange(new Control[]
            {
                mark, heading, body, divider
            });
            if (confirm != null)
            {
                var cancelButton = new ButtonEx
                {
                    Text = "取消",
                    Cursor = Cursors.Hand,
                    Size = new Size(LogicalToDeviceUnits(70), buttonHeight)
                };
                cancelButton.Location = new Point(confirmButton.Left - LogicalToDeviceUnits(8) - cancelButton.Width, buttonTop);
                cancelButton.Click += (_, __) => FadeOut();
                Controls.Add(cancelButton);
            }
            Controls.Add(confirmButton);
            using (var outline = WorkbenchTheme.RoundedRect(ClientRectangle, LogicalToDeviceUnits(CornerRadius)))
                Region = new Region(outline);

            _dismissTimer.Tick += (_, __) =>
            {
                if (Bounds.Contains(MousePosition))
                    _dismissTimer.Interval = 250;
                else
                    FadeOut();
            };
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

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            var targetTop = Top;
            var distance = LogicalToDeviceUnits(20);
            Top += distance;
            Animate(SlideDurationMs, progress =>
            {
                var remaining = 1 - progress;
                var offset = remaining * remaining * remaining;
                Top = targetTop + (int)Math.Round(distance * offset);
                Opacity = 1 - offset;
            }, _dismissTimer.Start);
        }

        private void FadeOut()
        {
            _dismissTimer.Stop();
            var opacity = Opacity;
            Animate(FadeDurationMs, progress => Opacity = opacity * (1 - progress), Close);
        }

        private void Animate(int durationMs, Action<double> drawFrame, Action completed)
        {
            _animationTimer?.Dispose();

            var clock = Stopwatch.StartNew();
            var timer = new Timer { Interval = FrameIntervalMs };
            _animationTimer = timer;
            timer.Tick += (_, __) =>
            {
                var progress = Math.Min(1, clock.Elapsed.TotalMilliseconds / durationMs);
                drawFrame(progress);
                if (progress < 1)
                    return;

                timer.Dispose();
                _animationTimer = null;
                completed();
            };
            timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new RectangleF(0.5F, 0.5F, ClientSize.Width - 1, ClientSize.Height - 1);
            using (var outline = WorkbenchTheme.RoundedRect(bounds, LogicalToDeviceUnits(CornerRadius)))
            using (var border = new Pen(WorkbenchTheme.Stroke))
                e.Graphics.DrawPath(border, outline);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animationTimer?.Dispose();
                _dismissTimer.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
