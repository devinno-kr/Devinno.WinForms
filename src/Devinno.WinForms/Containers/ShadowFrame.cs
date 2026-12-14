using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Margin = System.Windows.Forms.Padding;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;
using Devinno.WinForms.Controls;

namespace Devinno.WinForms.Containers
{
    internal delegate void WndProcHandler(ref Message m);

    /// <summary>
    /// 컨트롤 둘레에 그림자 자리를 비클라이언트 여백으로 두고 거기를 그린다. DvTabControl·DvPanel 이 같이 쓴다.
    /// 클라이언트 영역 = 몸체(자식 좌표·Dock 기준). 여백은 방향마다: 왼쪽·위 = 흐림 − 오프셋, 오른쪽·아래 = 흐림 + 오프셋(테마 값 × DPI).
    /// 여백(그림자 자리)을 누르면 아래 창으로 넘어간다(디자인 모드 제외).
    /// 여백이 뒤에 있는 형제 컨트롤(그림자 컨트롤이면 몸체)과 겹치면 그 부분을 창 영역(<see cref="Control.Region"/>)에서 뺀다.
    /// 안 그러면 여백을 부모 바탕으로 칠해 형제를 지운다(카드 간격 10px &lt; 아래 여백 11px 일 때 아래 카드 윗줄).
    /// </summary>
    internal sealed class ShadowFrame
    {
        private static readonly ConditionalWeakTable<Control, ShadowFrame> frames = new();   // 형제의 몸체를 알아내려고
        private readonly Control owner;
        private readonly Func<bool> enabled;
        private readonly Action<PaintEventArgs, Point> paintParent;
        private readonly Action<SKCanvas> draw;
        private Control? parent;                     // Layout 을 구독한 부모
        private (Size, Margin, Rectangle[]) cut = (Size.Empty, Margin.Empty, []);   // 지금 창 영역에서 뺀 것

        /// <param name="owner">그림자를 다는 컨트롤</param>
        /// <param name="enabled">그림자를 켰는지(컨트롤의 EnableShadow)</param>
        /// <param name="paintParent">부모 바탕을 그린다. 두 번째 인자 = 그 Graphics 의 원점이 창 왼위에서 떨어진 거리</param>
        /// <param name="draw">클라이언트 좌표로 컨트롤을 그린다(그림자 포함). 여백은 캔버스를 옮겨 같은 함수로 그린다</param>
        public ShadowFrame(Control owner, Func<bool> enabled, Action<PaintEventArgs, Point> paintParent, Action<SKCanvas> draw)
        {
            this.owner = owner; this.enabled = enabled; this.paintParent = paintParent; this.draw = draw;
            frames.AddOrUpdate(owner, this);
            // 형제의 이동·크기·보이기·추가·제거·순서 바꿈은 모두 부모의 Layout 으로 온다
            owner.ParentChanged += (_, _) =>
            {
                if (parent != null) parent.Layout -= OnParentLayout;
                parent = owner.Parent;
                if (parent != null) parent.Layout += OnParentLayout;
                UpdateRegion();
            };
            owner.HandleCreated += (_, _) => { cut = (Size.Empty, Margin.Empty, []); UpdateRegion(); };   // 새 창에는 자른 모양이 없다
            // 크기가 바뀔 때 첫 WM_NCPAINT 는 ClientSize 가 갱신되기 전에 와서 옛 크기 몸체를 여백에 그린다(줄어들면 아래에 테두리 잔상). 갱신 뒤 여백을 다시 그린다
            owner.ClientSizeChanged += (_, _) => Redraw();
        }

        /// <summary>지금 잡혀 있는 여백(px). 그림자가 없으면 Empty.</summary>
        public Margin Margin { get; private set; }

        /// <summary>클라이언트에서 아직 빠지지 않은 여백: 핸들 전에는 곧 잡힐 여백(클라이언트 = 창 전체), 핸들 후에는 Empty.</summary>
        public Margin Pending => owner.IsHandleCreated ? Margin.Empty : Measure();

        /// <summary>그림자 여백 메시지를 처리했으면 true(owner 는 base.WndProc 를 다시 부르지 않는다).</summary>
        public bool WndProc(ref Message m, WndProcHandler baseWndProc)
        {
            switch (m.Msg)
            {
                case 0x0083:   // WM_NCCALCSIZE: lParam 이 가리키는 첫 RECT 가 클라이언트 영역이 된다
                    baseWndProc(ref m);
                    Margin = Measure();
                    if (Margin != Margin.Empty)
                    {
                        var r = Marshal.PtrToStructure<RECT>(m.LParam);
                        r.Left += Margin.Left; r.Top += Margin.Top;
                        r.Right = Math.Max(r.Left, r.Right - Margin.Right); r.Bottom = Math.Max(r.Top, r.Bottom - Margin.Bottom);
                        Marshal.StructureToPtr(r, m.LParam, false);
                    }
                    return true;
                case 0x0085:   // WM_NCPAINT
                    PaintFrame();
                    m.Result = 0;
                    return true;
                case 0x0084:   // WM_NCHITTEST: 그림자 자리는 아래 창으로
                    baseWndProc(ref m);
                    if (Margin != Margin.Empty && owner.Site?.DesignMode != true)
                    {
                        int lp = unchecked((int)(long)m.LParam);
                        var pt = owner.PointToClient(new Point((short)(lp & 0xFFFF), (short)(lp >> 16)));
                        if (!owner.ClientRectangle.Contains(pt)) m.Result = -1;   // HTTRANSPARENT
                    }
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>여백 폭을 다시 잡는다(그림자 켜기·테마·DPI 가 바뀌었을 때).</summary>
        public void FrameChanged()
        {
            if (!owner.IsHandleCreated) return;
            SetWindowPos(owner.Handle, 0, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0020);   // NOSIZE|NOMOVE|NOZORDER|NOACTIVATE|FRAMECHANGED
            UpdateRegion();
            Redraw();   // 여백 폭이 바뀌면 전에 클라이언트였던 자리가 옛 그림으로 남는다(FRAMECHANGED 만으로는 다시 안 그림)
        }

        /// <summary>여백을 다시 그린다(몸체 모양이 바뀌어 그림자가 달라졌을 때).</summary>
        public void Redraw()
        {
            if (owner.IsHandleCreated && Margin != Margin.Empty) RedrawWindow(owner.Handle, 0, 0, 0x0400 | 0x0001);   // RDW_FRAME | RDW_INVALIDATE
        }

        /// <summary>윤곽의 그림자만 그린다: 테마 방향으로 옮겨 흐리게 칠한다(MaskFilter: ImageFilter 그림자와 같은 그림인데 훨씬 빠르다). 테마 그림자는 팝업용 진하기라 바닥에 붙은 몸체는 절반으로.</summary>
        public void DrawShadow(SKCanvas canvas, SKPath outline)
        {
            var theme = DvTheme.Current;
            float s = owner.DeviceDpi / 96F, sigma = theme.ShadowBlur * s / 3F;   // 3σ ≈ 흐림 폭 → 여백 안에 들어간다
            using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, sigma);
            using var p = new SKPaint { IsAntialias = true, Color = theme.Shadow.WithAlpha((byte)(theme.Shadow.Alpha / 2)), MaskFilter = blur };
            canvas.Save();
            canvas.Translate(theme.ShadowOffsetX * s, theme.ShadowOffsetY * s);
            canvas.DrawPath(outline, p);
            canvas.Restore();
        }

        private void OnParentLayout(object? sender, LayoutEventArgs e) => UpdateRegion();

        // 여백 중 뒤에 있는(z 순서가 아래인) 형제와 겹치는 곳을 창 영역에서 뺀다. 몸체(클라이언트)는 늘 남긴다
        private void UpdateRegion()
        {
            var p = owner.Parent;
            var mg = Margin;
            var list = new List<Rectangle>();
            if (p != null && owner.IsHandleCreated && mg != Margin.Empty)
            {
                var me = new Rectangle(0, 0, owner.Width, owner.Height);
                for (int i = p.Controls.GetChildIndex(owner) + 1; i < p.Controls.Count; i++)
                {
                    var sib = p.Controls[i];
                    if (!sib.Visible) continue;
                    var r = sib.Bounds;
                    if (frames.TryGetValue(sib, out var f))   // 그림자 컨트롤은 몸체만(여백끼리 겹친 곳은 앞쪽 그림자를 그린다)
                    {
                        var sm = f.Measure();
                        r = new Rectangle(r.Left + sm.Left, r.Top + sm.Top, Math.Max(0, r.Width - sm.Horizontal), Math.Max(0, r.Height - sm.Vertical));
                    }
                    r.Offset(-owner.Left, -owner.Top);   // 창 좌표
                    r.Intersect(me);
                    if (!r.IsEmpty) list.Add(r);
                }
            }

            var next = (owner.Size, mg, list.ToArray());
            if (next.Item1 == cut.Item1 && next.mg == cut.Item2 && next.Item3.SequenceEqual(cut.Item3)) return;
            cut = next;
            if (!owner.IsHandleCreated) return;
            if (list.Count == 0) Util.SetWindowRegion(owner, null);
            else
            {
                using var rg = new Region(new Rectangle(0, 0, owner.Width, owner.Height));
                foreach (var r in list) rg.Exclude(r);
                rg.Union(new Rectangle(mg.Left, mg.Top, owner.Width - mg.Horizontal, owner.Height - mg.Vertical));
                Util.SetWindowRegion(owner, rg);
            }
        }

        // 그림자가 윤곽 밖으로 번지는 폭: 흐림 폭에서 오프셋 쪽은 더하고 반대쪽은 뺀다
        private Margin Measure()
        {
            var theme = DvTheme.Current;
            if (!enabled() || theme.ShadowBlur <= 0 || theme.Shadow.Alpha == 0) return Margin.Empty;
            float s = owner.DeviceDpi / 96F, b = theme.ShadowBlur, x = theme.ShadowOffsetX, y = theme.ShadowOffsetY;
            int M(float v) => (int)Math.Ceiling(Math.Max(0, v) * s);
            return new Margin(M(b - x), M(b - y), M(b + x), M(b + y));
        }

        // 창 DC 에 클라이언트를 빼고, 부모 바탕 + 같은 그림을 버퍼에 그려 옮긴다
        private void PaintFrame()
        {
            var mg = Margin;
            if (mg == Margin.Empty || !owner.IsHandleCreated) return;
            nint hdc = GetWindowDC(owner.Handle);
            if (hdc == 0) return;
            try
            {
                var full = new Rectangle(0, 0, owner.Width, owner.Height);
                ExcludeClipRect(hdc, mg.Left, mg.Top, owner.Width - mg.Right, owner.Height - mg.Bottom);
                using var buf = BufferedGraphicsManager.Current.Allocate(hdc, full);
                var pe = new PaintEventArgs(buf.Graphics, full);
                if (owner.Parent is not null) paintParent(pe, Point.Empty);
                SkiaPaint.Paint(pe, full, canvas => { canvas.Translate(mg.Left, mg.Top); draw(canvas); });
                buf.Render();
            }
            finally
            {
                ReleaseDC(owner.Handle, hdc);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] private static extern nint GetWindowDC(nint hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(nint hWnd, nint hdc);
        [DllImport("gdi32.dll")] private static extern int ExcludeClipRect(nint hdc, int left, int top, int right, int bottom);
        [DllImport("user32.dll")] private static extern bool RedrawWindow(nint hWnd, nint rect, nint rgn, uint flags);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hWnd, nint after, int x, int y, int cx, int cy, uint flags);
    }
}
