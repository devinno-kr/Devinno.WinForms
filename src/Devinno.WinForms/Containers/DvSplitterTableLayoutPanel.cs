using System.ComponentModel;
using Devinno.WinForms.Utils;

namespace Devinno.WinForms.Containers
{
    /// <summary>
    /// 행·열 경계를 마우스로 끌어 칸 크기를 바꾸는 <see cref="DvTableLayoutPanel"/>. 끄는 동안은 선만 따라오고, 놓을 때 칸 크기가 바뀐다.
    /// </summary>
    /// <remarks>
    /// 끌 수 있는 경계는 양쪽 칸이 모두 절대·백분율 크기일 때다(자동 크기 칸 옆 경계는 끌 수 없다). 바꾼 뒤에도 절대 칸은 px, 백분율 칸은 백분율로 남는다.
    /// 마우스는 자식 사이 빈틈(자식 Margin)에서만 받으므로 자식 Margin 이 0 이면 끌 곳이 없다.
    /// 디자이너에서는 TableLayoutPanel 디자이너가 경계 끌기를 직접 한다.
    /// </remarks>
    [ToolboxItem(true)]
    public class DvSplitterTableLayoutPanel : DvTableLayoutPanel
    {
        #region Properties
        /// <summary>끌 수 있는 경계에 그리는 막대 색(색 문자열). 비우면 그리지 않는다. 끄는 동안의 선 색이기도 하다(비우면 primary).</summary>
        [Category("Appearance"), Description("경계 막대 색"), DefaultValue(null)]
        public string? SplitterColor
        {
            get => splitterColor;
            set { value = Util.Normalize(value); if (splitterColor != value) { splitterColor = value; Invalidate(); } }
        }

        /// <summary>끌어서 줄일 수 있는 칸의 최소 크기(px, 96 DPI 기준). 모든 칸에 같다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Behavior"), Description("끌어서 줄일 수 있는 칸의 최소 크기"), DefaultValue(0)]
        public int SplitterMinSize
        {
            get => splitterMinSize;
            set { ArgumentOutOfRangeException.ThrowIfNegative(value); splitterMinSize = value; }
        }
        #endregion

        #region Member Variables
        private string? splitterColor;
        private int splitterMinSize;
        private (bool Col, int Index, int Start)? drag;   // 끄는 경계(Index 와 Index+1 칸 사이)와 누른 위치
        private int dragDelta;
        private Control? preview;
        #endregion

        #region Event
        /// <summary>경계를 끌어 놓아 칸 크기가 바뀐 뒤.</summary>
        public event EventHandler? SplitterMoved;
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var c = Util.ToColor(splitterColor);
            if (c.Alpha == 0) return;
            using var b = new SolidBrush(Util.ToGdiColor(c));
            foreach (var r in Bars()) e.Graphics.FillRectangle(b, r);
        }

        /// <inheritdoc/>
        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (splitterColor is not null) Invalidate();   // 칸이 바뀌면 막대 자리도 바뀐다
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (DesignMode || e.Button != MouseButtons.Left || HitTest(e.Location) is not (bool col, int index)) return;
            drag = (col, index, col ? e.X : e.Y);
            dragDelta = 0;
            ShowPreview();
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (drag is not { } d) return;
            dragDelta = Clamp(d.Col, d.Index, (d.Col ? e.X : e.Y) - d.Start);
            MovePreview();
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (drag is not { } d) return;
            EndDrag();
            if (dragDelta != 0) { Apply(d.Col, d.Index, dragDelta); SplitterMoved?.Invoke(this, EventArgs.Empty); }
        }

        /// <summary>놓기 전에 마우스를 뺏기면(다른 창 활성화 등) 바꾸지 않고 끝낸다.</summary>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (drag is not null && !Capture) EndDrag();
        }

        /// <inheritdoc/>
        protected override void WndProc(ref Message m)
        {
            const int WM_SETCURSOR = 0x20, HTCLIENT = 1;
            // Cursor 속성은 자식이 물려받으므로 커서는 경계 위에 있을 때만 그때그때 바꾼다
            if (m.Msg == WM_SETCURSOR && !DesignMode && m.WParam == Handle && (m.LParam.ToInt64() & 0xFFFF) == HTCLIENT
                && HitTest(PointToClient(Cursor.Position)) is (bool col, _))
            {
                Cursor.Current = col ? Cursors.SizeWE : Cursors.SizeNS;
                m.Result = 1;
                return;
            }
            base.WndProc(ref m);
        }
        #endregion

        #region Method
        private float DpiScale => DeviceDpi / 96F;

        // 경계 위치(이 컨트롤 좌표). i 번째 = i 칸과 i+1 칸 사이
        private int[] Edges(bool col)
        {
            var size = col ? GetColumnWidths() : GetRowHeights();
            var r = DisplayRectangle;
            int p = col ? r.X : r.Y;
            var edges = new int[Math.Max(0, size.Length - 1)];
            for (int i = 0; i < edges.Length; i++) edges[i] = p += size[i];
            return edges;
        }

        // 끌 수 있는 경계 = 양쪽 칸 모두 절대·백분율 스타일이 있다
        private bool CanDrag(bool col, int i)
        {
            TableLayoutStyleCollection styles = col ? ColumnStyles : RowStyles;
            return i + 1 < styles.Count && styles[i].SizeType != SizeType.AutoSize && styles[i + 1].SizeType != SizeType.AutoSize;
        }

        private (bool, int)? HitTest(Point pt)
        {
            int half = (int)Math.Max(3, 3 * DpiScale);
            foreach (bool col in new[] { true, false })
            {
                var edges = Edges(col);
                for (int i = 0; i < edges.Length; i++)
                    if (Math.Abs((col ? pt.X : pt.Y) - edges[i]) <= half && CanDrag(col, i)) return (col, i);
            }
            return null;
        }

        private IEnumerable<Rectangle> Bars()
        {
            int w = Math.Max(1, (int)Math.Round(2 * DpiScale));
            var r = DisplayRectangle;
            foreach (bool col in new[] { true, false })
            {
                var edges = Edges(col);
                for (int i = 0; i < edges.Length; i++)
                    if (CanDrag(col, i)) yield return col ? new Rectangle(edges[i] - w / 2, r.Y, w, r.Height) : new Rectangle(r.X, edges[i] - w / 2, r.Width, w);
            }
        }

        // 두 칸이 모두 최소 크기 이상 남도록 끈 거리를 자른다(이미 최소보다 작은 칸은 더 줄이지 않는다)
        private int Clamp(bool col, int i, int delta)
        {
            var size = col ? GetColumnWidths() : GetRowHeights();
            int min = (int)Math.Round(splitterMinSize * DpiScale);
            return Math.Clamp(delta, -Math.Max(0, size[i] - min), Math.Max(0, size[i + 1] - min));
        }

        // 두 칸의 px 를 바꾸고 스타일 종류대로 되돌려 적는다. 다른 칸의 px 는 그대로다
        private void Apply(bool col, int i, int delta)
        {
            var size = col ? GetColumnWidths() : GetRowHeights();
            size[i] += delta;
            size[i + 1] -= delta;

            TableLayoutStyleCollection styles = col ? ColumnStyles : RowStyles;
            int n = Math.Min(styles.Count, size.Length);
            float percentPx = 0;
            for (int k = 0; k < n; k++) if (styles[k].SizeType == SizeType.Percent) percentPx += size[k];

            SuspendLayout();
            for (int k = 0; k < n; k++)
            {
                float v;
                if (styles[k].SizeType == SizeType.Absolute && (k == i || k == i + 1)) v = size[k];
                else if (styles[k].SizeType == SizeType.Percent && percentPx > 0) v = size[k] / percentPx * 100F;   // 백분율 칸 전체를 px 비율로 다시 맞춘다
                else continue;
                if (styles[k] is ColumnStyle cs) cs.Width = v; else ((RowStyle)styles[k]).Height = v;
            }
            ResumeLayout(true);
        }

        // 끄는 동안의 선. 표 안에 넣으면 표가 칸에 배치하므로 폼 맨 위에 둔다
        private void ShowPreview()
        {
            var form = FindForm();
            if (form is null) return;
            var c = Util.ToColor(splitterColor);
            if (c.Alpha == 0) c = Util.ToColor("primary");
            preview = new Control { BackColor = Color.FromArgb(c.Red, c.Green, c.Blue) };   // 일반 Control 은 반투명 바탕색을 받지 않는다(예외)
            form.Controls.Add(preview);
            preview.BringToFront();
            MovePreview();
        }

        private void MovePreview()
        {
            if (preview?.Parent is not { } form || drag is not { } d) return;
            int w = Math.Max(1, (int)Math.Round(2 * DpiScale));
            int edge = Edges(d.Col)[d.Index] + dragDelta;
            var r = ClientRectangle;
            var local = d.Col ? new Rectangle(edge - w / 2, r.Y, w, r.Height) : new Rectangle(r.X, edge - w / 2, r.Width, w);
            preview.Bounds = form.RectangleToClient(RectangleToScreen(local));
        }

        private void EndDrag()
        {
            drag = null;
            preview?.Dispose();   // Dispose 가 부모에서도 뺀다
            preview = null;
        }
        #endregion
    }
}
