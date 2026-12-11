using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing.Drawing2D;
using Microsoft.DotNet.DesignTools.Designers;
using Microsoft.DotNet.DesignTools.Designers.Behaviors;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 디자이너에서 <see cref="DvNavItem"/> 오른쪽 위에 작은 이동 버튼을 띄운다. 누르면 <see cref="DvNavItem.Page"/> 를 그 TabControl 의 보이는 페이지로 바꾼다.
    /// 속성 창에서 SelectedTab 을 고른 것과 같다. <see cref="DvNavItem.Page"/> 가 없으면 버튼도 없다.
    /// </summary>
    /// <remarks>
    /// .NET 디자이너(별도 프로세스 DesignToolsServer)용이라 Microsoft.WinForms.Designer.SDK 의 형식으로 쓴다(System.Windows.Forms.Design 의 것은 쓰이지 않는다).
    /// 컨트롤 쪽은 이 형식을 문자열로만 가리킨다: 실행 중에는 SDK DLL 이 없어 형식을 불러오면 실패한다.
    /// </remarks>
    internal sealed class DvNavItemDesigner : ControlDesigner
    {
        private Adorner? adorner;
        private IComponentChangeService? changes;

        /// <inheritdoc/>
        public override void Initialize(IComponent component)
        {
            base.Initialize(component);
            if (BehaviorService is { } bs)
            {
                adorner = new Adorner();
                adorner.Glyphs.Add(new PageGlyph(this));
                bs.Adorners.Add(adorner);
                Control.LocationChanged += Redraw;
                Control.SizeChanged += Redraw;
            }
            changes = GetService(typeof(IComponentChangeService)) as IComponentChangeService;
            if (changes != null) changes.ComponentChanged += OnComponentChanged;
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (adorner != null) { BehaviorService?.Adorners.Remove(adorner); Control.LocationChanged -= Redraw; Control.SizeChanged -= Redraw; adorner = null; }
                if (changes != null) { changes.ComponentChanged -= OnComponentChanged; changes = null; }
            }
            base.Dispose(disposing);
        }

        private void Redraw(object? sender, EventArgs e) => adorner?.Invalidate();

        // Page 를 넣거나 빼면 버튼이 생기거나 없어지고, 페이지가 바뀌면 선택 표시가 달라진다
        private void OnComponentChanged(object? sender, ComponentChangedEventArgs e) => adorner?.Invalidate();

        private DvNavItem Nav => (DvNavItem)Control;

        private void ShowPage()
        {
            if (Nav.Page is not { Parent: TabControl tc } page) return;
            if (tc.SelectedTab == page) return;
            // SelectedIndex 는 TabControl 디자이너가 가로채(저장용 값만 바뀜) 보이는 페이지가 안 바뀐다. SelectedTab 은 그대로 간다
            TypeDescriptor.GetProperties(tc)[nameof(TabControl.SelectedTab)]?.SetValue(tc, page);
            adorner?.Invalidate();
        }

        private sealed class PageGlyph(DvNavItemDesigner designer) : Glyph(new PageBehavior(designer))
        {
            private const int Size = 16, Inset = 2;

            public override Rectangle Bounds
            {
                get
                {
                    var nav = designer.Nav;
                    if (nav.Page is not { Parent: TabControl } || !nav.Visible || designer.BehaviorService is not { } bs) return Rectangle.Empty;
                    var p = bs.ControlToAdornerWindow(nav);
                    return new Rectangle(p.X + nav.Width - Size - Inset, p.Y + Inset, Size, Size);
                }
            }

            public override Cursor? GetHitTest(Point p) => Bounds.Contains(p) ? Cursors.Hand : null;

            public override void Paint(PaintEventArgs pe)
            {
                var r = Bounds;
                if (r.IsEmpty) return;
                var g = pe.Graphics;
                var old = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                bool shown = designer.Nav.Selected;   // 이미 보이는 페이지면 옅게
                using (var b = new SolidBrush(shown ? Color.FromArgb(140, SystemColors.Highlight) : SystemColors.Highlight)) g.FillEllipse(b, r);
                // → 화살표
                float cx = r.X + r.Width / 2F, cy = r.Y + r.Height / 2F;
                using (var pen = new Pen(SystemColors.HighlightText, 1.6F) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    g.DrawLine(pen, cx - 4, cy, cx + 4, cy);
                    g.DrawLines(pen, new[] { new PointF(cx + 1, cy - 3), new PointF(cx + 4, cy), new PointF(cx + 1, cy + 3) });
                }
                g.SmoothingMode = old;
            }
        }

        private sealed class PageBehavior(DvNavItemDesigner designer) : Behavior
        {
            public override bool OnMouseDown(Glyph? g, MouseButtons button, Point mouseLoc)
            {
                if (button != MouseButtons.Left) return false;
                designer.ShowPage();
                return true;   // 선택·끌기로 넘기지 않는다
            }
        }
    }
}
