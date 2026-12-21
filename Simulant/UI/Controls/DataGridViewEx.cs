using System;
using System.Drawing;
using System.Windows.Forms;

namespace Simulant.UI
{
    public class DataGridViewEx : DataGridView
    {
        private double _rowHeightFactor = 1.4;
        private int _headerHeight;

        public DataGridViewEx()
        {
            DoubleBuffered = true;
            BackgroundColor = WorkbenchTheme.Canvas;
            BorderStyle = BorderStyle.None;
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            GridColor = WorkbenchTheme.Surface;
            EnableHeadersVisualStyles = false;
            DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = WorkbenchTheme.Canvas,
                ForeColor = WorkbenchTheme.Text,
                SelectionBackColor = WorkbenchTheme.Selection,
                SelectionForeColor = WorkbenchTheme.Text,
                Padding = new Padding(9, 0, 4, 0)
            };
            AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = WorkbenchTheme.Alternate };
            var header = new DataGridViewCellStyle
            {
                BackColor = WorkbenchTheme.Field,
                ForeColor = WorkbenchTheme.Muted,
                SelectionBackColor = WorkbenchTheme.Field,
                SelectionForeColor = WorkbenchTheme.Text,
                Font = WorkbenchTheme.SmallFont,
                Padding = new Padding(9, 0, 0, 0)
            };
            ColumnHeadersDefaultCellStyle = header;
            RowHeadersDefaultCellStyle = new DataGridViewCellStyle(header);
            ScrollBarTheme.Attach(VerticalScrollBar);
            ScrollBarTheme.Attach(HorizontalScrollBar);
            DpiChangedAfterParent += (_, __) => UpdateRowHeights();
            UpdateRowHeights();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            // 基类在触发 FontChanged 后才把新字体同步到表头。
            base.OnFontChanged(e);
            UpdateRowHeights();
        }

        /// <summary>行高按实测字高的倍数向上取整。可另传 96 DPI 下的表头高度，省略时保留原设置。</summary>
        public void SetRowHeights(double rowHeightFactor, int? headerHeight = null)
        {
            _rowHeightFactor = rowHeightFactor;
            _headerHeight = headerHeight ?? _headerHeight;
            UpdateRowHeights();
        }

        /// <summary>按表头和样本文本中较宽的一项设置列宽，填充列以此作为最小宽度。</summary>
        public void SetColumnWidthSamples(params (DataGridViewColumn Column, string Sample)[] samples)
        {
            void FitColumns(object sender, EventArgs e)
            {
                foreach (var (column, sample) in samples)
                {
                    var style = column.InheritedStyle;
                    var textWidth = TextRenderer.MeasureText(sample, style.Font).Width + style.Padding.Horizontal;
                    var width = Math.Max(column.HeaderCell.PreferredSize.Width, textWidth);
                    if (column.InheritedAutoSizeMode == DataGridViewAutoSizeColumnMode.Fill)
                        column.MinimumWidth = width;
                    else
                        column.Width = width;
                }
            }

            HandleCreated += FitColumns;
            ColumnHeadersDefaultCellStyleChanged += FitColumns;
            DpiChangedAfterParent += FitColumns;
            if (IsHandleCreated)
                FitColumns(this, EventArgs.Empty);
        }

        private void UpdateRowHeights()
        {
            if (_headerHeight > 0)
                ColumnHeadersHeight = Math.Max(LogicalToDeviceUnits(_headerHeight),
                    TextRenderer.MeasureText("国", ColumnHeadersDefaultCellStyle.Font).Height + 2);

            var textHeight = TextRenderer.MeasureText("国", Font).Height;
            var height = (int)Math.Ceiling(textHeight * _rowHeightFactor);
            if (RowTemplate.Height == height)
                return;

            RowTemplate.Height = height;
            if (RowCount == 0)
                return;

            // 统一行高的虚拟表保留共享行，只刷新滚动范围。
            if (VirtualMode && !AllowUserToResizeRows)
                UpdateRowHeightInfo(0, true);
            else
                foreach (DataGridViewRow row in Rows)
                    row.Height = height;
        }

        protected override void OnRowHeightInfoNeeded(DataGridViewRowHeightInfoNeededEventArgs e)
        {
            if (!AllowUserToResizeRows)
                e.Height = RowTemplate.Height;
            base.OnRowHeightInfoNeeded(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!VerticalScrollBar.Visible || !HorizontalScrollBar.Visible)
                return;

            using (var fill = new SolidBrush(WorkbenchTheme.Canvas))
                e.Graphics.FillRectangle(fill, VerticalScrollBar.Left, HorizontalScrollBar.Top,
                    VerticalScrollBar.Width, HorizontalScrollBar.Height);
        }
    }
}
