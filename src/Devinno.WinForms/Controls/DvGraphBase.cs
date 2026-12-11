using System.ComponentModel;
using System.Reflection;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Dialogs;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 같은 간격으로 놓인 항목(<see cref="DvItemGraphBase.SetDataSource{T}"/>)의 시리즈 값을 그리는 그래프(<see cref="DvBarGraphBase"/>·<see cref="DvLineGraph"/>)의 공통 부분.
    /// <list type="bullet">
    /// <item>값 축(눈금 <see cref="GraduationCount"/>)·항목 이름 축·그래프·오른쪽 범례.</item>
    /// <item>항목이 영역보다 많으면 스크롤(끌기·휠·관성·스크롤 막대), 적으면 항목이 영역에 맞게 늘어난다(<see cref="Scrollable"/> = false 면 한 화면에 모두).</item>
    /// <item>범례 아래 둥근 값 보기 버튼(<see cref="ValueView"/>)을 켜면 끌기·마우스 이동으로 가리킨 항목의 값을 보여 준다(그동안 끌기로는 스크롤하지 않는다).</item>
    /// <item>범례를 더블클릭하면 보일 시리즈를 고른다.</item>
    /// </list>
    /// </summary>
    [ToolboxItem(false), DefaultEvent(nameof(ValueViewChanged))]
    public abstract class DvGraphBase : DvItemGraphBase
    {
        #region Properties
        /// <summary>값 축 최솟값. 지정하면 그 값이 아래 끝(데이터가 더 작으면 넓힌다). 비우면 데이터로 정한다.</summary>
        [Category("Behavior"), Description("최솟값(비우면 자동)"), DefaultValue(null)]
        public double? Minimum
        {
            get => minimum;
            set { if (minimum != value) { minimum = value; Invalidate(); } }
        }

        /// <summary>값 축 최댓값. 지정하면 그 값이 위 끝(데이터가 더 크면 넓힌다). 비우면 데이터로 정한다.</summary>
        [Category("Behavior"), Description("최댓값(비우면 자동)"), DefaultValue(null)]
        public double? Maximum
        {
            get => maximum;
            set { if (maximum != value) { maximum = value; Invalidate(); } }
        }

        /// <summary>값 축 눈금 칸 수(대략). 최솟값·최댓값을 둘 다 지정해 데이터가 그 안이면 정확히 이 칸 수, 아니면 간격이 1·2·5 × 10ⁿ 이 되는 가장 가까운 칸 수.</summary>
        /// <exception cref="ArgumentOutOfRangeException">1 보다 작을 때.</exception>
        [Category("Appearance"), Description("눈금 칸 수"), DefaultValue(10)]
        public int GraduationCount
        {
            get => graduationCount;
            set { ArgumentOutOfRangeException.ThrowIfLessThan(value, 1); if (graduationCount != value) { graduationCount = value; Invalidate(); } }
        }

        /// <summary>
        /// 넘치면 스크롤할지. false 면 모든 항목을 한 화면에 넣는다(칸이 좁아지면 막대 두께·여백을 같은 비율로 줄이고, 겹치는 항목 이름은 건너뛴다).
        /// </summary>
        [Category("Behavior"), Description("넘치면 스크롤(false = 한 화면에 모두)"), DefaultValue(true)]
        public bool Scrollable
        {
            get => scrollable;
            set { if (scrollable != value) { scrollable = value; scroller.Clamp(); Invalidate(); } }
        }

        /// <summary>눈금선·범례 테두리 색(색 문자열).</summary>
        [Category("Appearance"), Description("눈금선 색"), DefaultValue("border")]
        public string? GridColor
        {
            get => gridColor;
            set { value = Util.Normalize(value); if (gridColor != value) { gridColor = value; Invalidate(); } }
        }

        /// <summary>값 보기. 켜면 끌기·마우스 이동으로 가리킨 항목의 값을 보여 준다(그래프 위 둥근 버튼과 같은 상태).</summary>
        [Category("Behavior"), Description("값 보기"), DefaultValue(false)]
        public bool ValueView
        {
            get => valueView;
            set
            {
                if (valueView == value) return;
                valueView = value;
                viewIndex = null; viewDown = false;
                Invalidate();
                ValueViewChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>스크롤 위치(px). 0 ~ 넘친 길이.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float ScrollPosition
        {
            get => scroller.Position;
            set => scroller.Position = value;
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(400, 250);
        #endregion

        #region Event
        /// <summary><see cref="ValueView"/> 가 바뀌었을 때.</summary>
        public event EventHandler? ValueViewChanged;
        #endregion

        #region Member Variables
        private double? minimum, maximum;
        private int graduationCount = 10;
        private string? gridColor = "border";
        private bool scrollable = true, valueView, fabDown, viewDown;
        private protected int? viewIndex;
        private protected readonly RowScroll scroller;

        // 한 번 그리기에 쓰는 배치(픽셀)
        private protected readonly record struct Lay(SKRect Bars, SKRect Names, SKRect Legend, SKRect Fab, float Cat, float Lh, double Min, double Max, int Div);
        #endregion

        #region Constructor
        private protected DvGraphBase()
        {
            // 값 축이 세로면 항목은 가로로 스크롤한다
            scroller = new RowScroll(this, View, () => scrollable ? Natural() * Shown().Count : 0, Natural, horizontal: Vertical);
        }
        #endregion

        /// <summary>값 축이 세로면 true(항목은 가로로 놓인다).</summary>
        private protected abstract bool Vertical { get; }

        /// <summary>항목 하나의 자연 길이(px). 남으면 늘어나고, Scrollable = false 로 모자라면 줄어든다.</summary>
        private protected abstract float Natural();

        /// <summary>값 축 범위.</summary>
        private protected abstract (double Min, double Max, int Div) Range();

        /// <summary>first~last 항목을 그린다(막대 영역으로 잘린 상태).</summary>
        private protected abstract void DrawItems(SKCanvas canvas, SKPaint p, Lay l, int first, int last, List<Item> items, List<DvGraphSeries> vis, DvTheme theme);

        /// <summary>세로 값 축 글자 칸 폭(px).</summary>
        private protected virtual float AxisWidth()
        {
            var (lo, hi, div) = Range();
            return Ticks(lo, hi, div).Max(t => Util.MeasureText(t, Util.ToFontFamily(FontName), FontPx, FontStyle).Width);
        }

        /// <summary>세로 값 축 위에 둘 머리 줄 높이(px).</summary>
        private protected virtual float AxisHead() => 0;

        /// <summary>값 보기에서 가리킨 항목 표시(항목보다 먼저 그린다). 기본은 칸 전체 옅은 띠.</summary>
        private protected virtual void DrawViewCursor(SKCanvas canvas, SKPaint p, Lay l, int i, SKColor cText, SKColor cGrid)
        {
            p.Color = cText.WithAlpha(24);
            canvas.DrawRect(Cell(l, i), p);
        }

        /// <summary>값 보기에서 가리킨 항목 위에 더 그릴 것(값 상자 아래).</summary>
        private protected virtual void DrawViewMarks(SKCanvas canvas, SKPaint p, Lay l, int i, Item it, List<DvGraphSeries> vis, SKColor cBack) { }

        /// <summary>값 상자의 시리즈 순서.</summary>
        private protected virtual IEnumerable<DvGraphSeries> BoxOrder(List<DvGraphSeries> vis) => vis;

        #region Hooks
        /// <inheritdoc/>
        private protected override void OnDataChanged()
        {
            scroller.Clamp();
            if (viewIndex >= datas.Count) viewIndex = null;
            Invalidate();
        }

        /// <inheritdoc/>
        private protected override void OnSeriesVisibleChanged()
        {
            scroller.Clamp();
            Invalidate();
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            var l = Arrange();
            if (l.Bars.Width <= 0 || l.Bars.Height <= 0) return;
            var items = Shown();
            var vis = GraphSeries.Where(x => x.Visible).ToList();
            string family = Util.ToFontFamily(FontName);
            float px = FontPx, s = DpiScale;
            var cText = Util.ToColor(TextColor);
            var cGrid = Util.ToColor(gridColor);
            using var p = new SKPaint { IsAntialias = true };

            var cSub = Util.ToColor("subtext");
            bool viewing = valueView && viewIndex is { } vi && vi < items.Count;
            DrawGrid(canvas, p, l, cGrid);
            if (vis.Count > 0) DrawAxis(canvas, l, family, px, cSub);

            // 막대(값 보기: 가리킨 항목 칸에 옅은 띠를 먼저 깐다)
            canvas.Save();
            float ov = Gap * s / 2;   // 값 축 방향은 조금 넓게(끝 값의 선 두께가 잘리지 않게)
            canvas.ClipRect(Vertical ? new SKRect(l.Bars.Left, l.Bars.Top - ov, l.Bars.Right, l.Bars.Bottom + ov) : new SKRect(l.Bars.Left - ov, l.Bars.Top, l.Bars.Right + ov, l.Bars.Bottom));
            if (viewing) DrawViewCursor(canvas, p, l, viewIndex!.Value, cText, cGrid);
            var (si, ei) = VisibleRange(l, items.Count);
            DrawItems(canvas, p, l, si, ei, items, vis, theme);
            canvas.Restore();

            // 항목 이름: 겹치면 건너뛴다
            float nameLen = Vertical ? items.Select(x => Util.MeasureText(x.Name, family, px, FontStyle).Width).DefaultIfEmpty().Max() : l.Lh;
            int every = Math.Max(1, (int)Math.Ceiling((nameLen + Gap * s) / l.Cat));
            canvas.Save();
            // 스크롤하지 않으면 끝 항목 이름이 반쯤 나가도 보이게 바깥 여백까지 그린다
            var nc = Vertical ? new SKRect(l.Names.Left - Pad * s, l.Names.Top, l.Names.Right + Pad * s, l.Names.Bottom) : new SKRect(l.Names.Left, l.Names.Top - Pad * s, l.Names.Right, l.Names.Bottom + Pad * s);
            canvas.ClipRect(scrollable ? l.Names : nc);
            float half = Math.Max(l.Cat, nameLen) / 2;   // 칸이 글자보다 좁아도 글자를 다 그린다
            for (int i = si; i <= ei; i++)
            {
                if (i % every != 0) continue;
                var c = Cell(l, i);
                var rt = Vertical ? new SKRect(c.MidX - half, l.Names.Top, c.MidX + half, l.Names.Bottom) : new SKRect(l.Names.Left, c.MidY - half, l.Names.Right, c.MidY + half);
                Util.DrawText(canvas, items[i].Name, family, px, FontStyle, rt, cSub, Vertical ? ContentAlignment.TopCenter : ContentAlignment.MiddleRight, false);
            }
            canvas.Restore();

            var cBox = back.Alpha > 0 ? back : Util.ToColor("surface");
            if (viewing) DrawViewMarks(canvas, p, l, viewIndex!.Value, items[viewIndex.Value], vis, cBox);
            if (viewing) DrawValueView(canvas, p, l, viewIndex!.Value, items[viewIndex.Value], vis, family, px, cText, cSub, cGrid, cBox, theme);

            scroller.Draw(canvas, p, cGrid, Util.ToColor("subtext"), Math.Max(1, MathF.Round(s)));
            DrawLegend(canvas, p, l.Legend, family, px, cText);
            DrawFab(canvas, p, l.Fab, "fa-magnifying-glass-chart", valueView, theme);
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            var l = Arrange();
            if (Hit(l.Fab, e.Location)) { fabDown = true; return; }
            if (valueView && !(scroller.Max > 0 && scroller.Track().Contains(e.X, e.Y)))
            {
                if (Hit(l.Bars, e.Location)) { viewDown = true; UpdateView(l, e.Location); }
                return;
            }
            scroller.Down(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (valueView && (viewDown || !scroller.Pressing))
            {
                var l = Arrange();
                if (viewDown || Hit(l.Bars, e.Location)) UpdateView(l, e.Location);
                if (!viewDown) scroller.Move(e.Location);   // 썸 올림 표시
                return;
            }
            scroller.Move(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            if (fabDown)
            {
                fabDown = false;
                if (Hit(Arrange().Fab, e.Location)) ValueView = !valueView;
                return;
            }
            if (viewDown) { viewDown = false; return; }   // 값 보기 표시는 뗀 뒤에도 남긴다
            scroller.Up(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && Hit(Arrange().Legend, e.Location)) ChooseSeries();
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            fabDown = false; viewDown = false;
            scroller.Cancel();
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            scroller.Leave();
        }

        /// <inheritdoc/>
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            scroller.Wheel(e);
        }

        /// <inheritdoc/>
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            scroller.Clamp();
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing) scroller.Dispose();
            base.Dispose(disposing);
        }
        #endregion

        #region Layout
        // 그릴 항목: 디자이너에서는 시리즈에 맞춘 예시(Going 과 같은 식, 범위의 15~85%)
        private protected List<Item> Shown()
        {
            if (!DesignMode) return datas;
            double lo = minimum ?? 0, hi = maximum ?? 100;
            if (hi <= lo) hi = lo + 100;
            var ls = new List<Item>();
            for (int i = 0; i < 8; i++)
            {
                var vals = new Dictionary<string, double>();
                for (int k = 0; k < GraphSeries.Count; k++)
                    vals.TryAdd(GraphSeries[k].Name, lo + (hi - lo) * (0.15 + 0.7 * (Math.Sin(i * 0.7 + k * 1.3) + 1) / 2));
                ls.Add(new Item($"{i + 1:00}", vals));
            }
            return ls;
        }

        // 스크롤 영역(항목 이름 줄·스크롤 칸 포함)
        private SKRect View()
        {
            var c = Content();
            float s = DpiScale, lh = Lh(), gap = Gap * s;
            var lg = LegendRect();
            float right = lg.IsEmpty ? c.Right : lg.Left - Pad * s;
            if (Vertical)
            {
                return new SKRect(c.Left + AxisWidth() + gap, c.Top + lh / 2 + AxisHead(), right, c.Bottom);
            }
            return new SKRect(c.Left, c.Top, right, c.Bottom - lh - gap);
        }

        private protected Lay Arrange()
        {
            float s = DpiScale, lh = Lh(), gap = Gap * s;
            var area = scroller.Area();
            var (lo, hi, div) = Range();
            SKRect bars, names;
            if (Vertical)
            {
                bars = new SKRect(area.Left, area.Top, area.Right, area.Bottom - lh - gap);
                names = new SKRect(area.Left, bars.Bottom + gap / 2, area.Right, area.Bottom);
            }
            else
            {
                string family = Util.ToFontFamily(FontName);
                float nw = Math.Min(area.Width / 3, datas.Count == 0 && !DesignMode ? 0 : Shown().Max(x => Util.MeasureText(x.Name, family, FontPx, FontStyle).Width));
                float tw = Util.MeasureText(Ticks(lo, hi, div)[^1], family, FontPx, FontStyle).Width;
                bars = new SKRect(area.Left + nw + gap, area.Top, area.Right - tw / 2, area.Bottom);
                names = new SKRect(area.Left, area.Top, area.Left + nw, area.Bottom);
            }
            int n = Shown().Count;
            float avail = Vertical ? bars.Width : bars.Height;
            float cat = n == 0 ? Natural() : scrollable ? Math.Max(Natural(), avail / n) : Math.Max(0.01F, avail / n);
            // 값 보기 버튼: 범례 아래 가운데. 시리즈가 없으면 없음
            var lg = LegendRect();
            float d = Fab * s;
            var fab = lg.IsEmpty ? SKRect.Empty : SKRect.Create(lg.MidX - d / 2, lg.Bottom + Pad * s, d, d);
            return new Lay(bars, names, lg, fab, cat, lh, lo, hi, div);
        }

        // i 번째 항목 칸(스크롤 반영)
        private protected SKRect Cell(Lay l, int i)
        {
            float a = i * l.Cat - scroller.Position;
            return Vertical ? new SKRect(l.Bars.Left + a, l.Bars.Top, l.Bars.Left + a + l.Cat, l.Bars.Bottom)
                            : new SKRect(l.Bars.Left, l.Bars.Top + a, l.Bars.Right, l.Bars.Top + a + l.Cat);
        }

        private (int First, int Last) VisibleRange(Lay l, int n)
        {
            float len = Vertical ? l.Bars.Width : l.Bars.Height;
            int si = Math.Max(0, (int)Math.Floor(scroller.Position / l.Cat));
            int ei = Math.Min(n - 1, (int)Math.Ceiling((scroller.Position + len) / l.Cat));
            return (si, ei);
        }

        // 값 → 값 축 좌표
        private protected float Map(Lay l, double v) => Map(l, v, l.Min, l.Max);

        // 값 → 값 축 좌표(범위 lo~hi)
        private protected float Map(Lay l, double v, double lo, double hi)
        {
            float t = hi > lo ? (float)((v - lo) / (hi - lo)) : 0.5F;
            return Vertical ? l.Bars.Bottom - t * l.Bars.Height : l.Bars.Left + t * l.Bars.Width;
        }
        #endregion

        #region Draw
        // 눈금선: 옅은 실선
        private void DrawGrid(SKCanvas canvas, SKPaint p, Lay l, SKColor cGrid)
        {
            p.Style = SKPaintStyle.Stroke; p.StrokeWidth = 1; p.Color = cGrid.WithAlpha((byte)(cGrid.Alpha / 2));
            for (int i = 0; i <= l.Div; i++)
            {
                float v = MathF.Floor(Map(l, l.Min + (l.Max - l.Min) * i / l.Div)) + 0.5F;
                if (Vertical) canvas.DrawLine(l.Bars.Left, v, l.Bars.Right, v, p);
                else canvas.DrawLine(v, l.Bars.Top, v, l.Bars.Bottom, p);
            }
            p.Style = SKPaintStyle.Fill;
        }

        /// <summary>값 축 글자(세로 = 왼쪽, 가로 = 아래). 겹치면 건너뛴다.</summary>
        private protected virtual void DrawAxis(SKCanvas canvas, Lay l, string family, float px, SKColor cSub)
        {
            var ticks = Ticks(l.Min, l.Max, l.Div);
            float tw = ticks.Max(t => Util.MeasureText(t, family, px, FontStyle).Width);
            float spacing = (Vertical ? l.Bars.Height : l.Bars.Width) / l.Div;
            int every = Math.Max(1, (int)Math.Ceiling(((Vertical ? l.Lh : tw) + Gap * DpiScale) / Math.Max(1, spacing)));
            for (int i = 0; i <= l.Div; i += every)
            {
                float v = Map(l, l.Min + (l.Max - l.Min) * i / l.Div);
                if (Vertical) Util.DrawText(canvas, ticks[i], family, px, FontStyle, SKRect.Create(Content().Left, v - l.Lh / 2, tw, l.Lh), cSub, ContentAlignment.MiddleRight, false);
                else
                {
                    var w = Util.MeasureText(ticks[i], family, px, FontStyle).Width + 2;
                    Util.DrawText(canvas, ticks[i], family, px, FontStyle, SKRect.Create(v - w / 2, l.Bars.Bottom + Gap * DpiScale, w, l.Lh), cSub, ContentAlignment.MiddleCenter, false);
                }
            }
        }

        // 값 상자: 항목 이름(굵게) + 시리즈별 [색] 이름(흐리게) ... 값(굵게). 순서는 BoxOrder
        private void DrawValueView(SKCanvas canvas, SKPaint p, Lay l, int i, Item it, List<DvGraphSeries> vis, string family, float px, SKColor cText, SKColor cSub, SKColor cGrid, SKColor cBack, DvTheme theme)
        {
            float s = DpiScale;
            var c = Cell(l, i);
            var rows = BoxOrder(vis).Select(x => (x.DisplayName, Fmt(Raw(it, x)), Util.ToColor(x.Color))).ToList();
            float gap = Gap * s;
            var (bw, bh) = ValueBoxSize(it.Name, rows, family, px);
            SKRect box;
            if (Vertical)
            {
                float x = c.Right + gap + bw <= l.Bars.Right ? c.Right + gap : c.Left - gap - bw;
                box = SKRect.Create(x, l.Bars.Top + gap, bw, bh);
            }
            else
            {
                float y = c.Bottom + gap + bh <= l.Bars.Bottom ? c.Bottom + gap : c.Top - gap - bh;
                box = SKRect.Create(l.Bars.Right - gap - bw, y, bw, bh);
            }
            DrawValueBox(canvas, p, box, it.Name, rows, family, px, cText, cSub, cGrid, cBack, theme);
        }

        #endregion

        #region Input
        private void UpdateView(Lay l, Point pt)
        {
            int n = Shown().Count;
            float along = (Vertical ? pt.X - l.Bars.Left : pt.Y - l.Bars.Top) + scroller.Position;
            int? i = n > 0 ? Math.Clamp((int)Math.Floor(along / l.Cat), 0, n - 1) : null;
            if (viewIndex != i) { viewIndex = i; Invalidate(); }
        }
        #endregion
    }
}
