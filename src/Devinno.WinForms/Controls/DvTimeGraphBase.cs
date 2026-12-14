using System.ComponentModel;
using System.Reflection;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 시간 축 선 그래프(<see cref="DvTimeGraph"/>·<see cref="DvTrendGraph"/>)의 공통 부분.
    /// <list type="bullet">
    /// <item>왼쪽 값 축(시리즈별 또는 공통), 아래 시계에 맞춘 시간 눈금(<see cref="XAxisGraduation"/>), 오른쪽 위 범례.</item>
    /// <item>그래프 폭에 <see cref="XScale"/> 만큼의 시간이 들어간다. 표시 범위가 더 길면 가로 스크롤(끌기·휠·관성·스크롤 막대).</item>
    /// <item>선은 기록 점을 잇는 직선이고 NaN 에서 끊긴다. 지정한 최솟값·최댓값을 넘는 값은 그 끝에 붙여 그린다(저장 값·값 상자는 실제 값).</item>
    /// <item>범례 아래 둥근 값 보기 버튼(<see cref="ValueView"/>)을 켜면 마우스 아래에서 가장 가까운 기록 점의 시각·값을 보여 준다(그동안 끌기로는 스크롤하지 않는다).</item>
    /// <item>범례를 더블클릭하면 보일 시리즈를 고른다.</item>
    /// </list>
    /// </summary>
    [ToolboxItem(false), DefaultEvent(nameof(ValueViewChanged))]
    public abstract class DvTimeGraphBase : DvSeriesGraphBase
    {
        #region Properties
        /// <summary>시리즈 목록. 이름이 데이터 객체의 숫자 속성 이름이다.</summary>
        [Category("Behavior"), Description("시리즈 목록"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvLineGraphSeries> Series
        {
            get => series;
            set { series = value ?? []; scroller.Clamp(); Invalidate(); }
        }

        /// <summary>값 축 방식: 시리즈별 축(기본) 또는 모두 같은 축.</summary>
        [Category("Behavior"), Description("값 축 방식"), DefaultValue(DvGraphAxisMode.PerSeries)]
        public DvGraphAxisMode AxisMode
        {
            get => axisMode;
            set { if (axisMode != value) { axisMode = value; scroller.Clamp(); Invalidate(); } }
        }

        /// <summary>공통 축 최솟값(시리즈별 축이면 시리즈의 값을 쓴다). 지정하면 축 고정: 더 작은 값은 아래 끝에 붙여 그린다. 비우면 데이터로 정한다.</summary>
        [Category("Behavior"), Description("최솟값(비우면 자동)"), DefaultValue(null)]
        public double? Minimum
        {
            get => minimum;
            set { if (minimum != value) { minimum = value; Invalidate(); } }
        }

        /// <summary>공통 축 최댓값(시리즈별 축이면 시리즈의 값을 쓴다). 지정하면 축 고정: 더 큰 값은 위 끝에 붙여 그린다. 비우면 데이터로 정한다.</summary>
        [Category("Behavior"), Description("최댓값(비우면 자동)"), DefaultValue(null)]
        public double? Maximum
        {
            get => maximum;
            set { if (maximum != value) { maximum = value; Invalidate(); } }
        }

        /// <summary>값 축 눈금 칸 수(대략). 최솟값·최댓값을 둘 다 지정하면 정확히 이 칸 수, 아니면 간격이 1·2·5 × 10ⁿ 이 되는 가장 가까운 칸 수.</summary>
        /// <exception cref="ArgumentOutOfRangeException">1 보다 작을 때.</exception>
        [Category("Appearance"), Description("눈금 칸 수"), DefaultValue(10)]
        public int YAxisGraduationCount
        {
            get => graduationCount;
            set { ArgumentOutOfRangeException.ThrowIfLessThan(value, 1); if (graduationCount != value) { graduationCount = value; Invalidate(); } }
        }

        /// <summary>눈금선·범례 테두리 색(색 문자열).</summary>
        [Category("Appearance"), Description("눈금선 색"), DefaultValue("border")]
        public string? GridColor
        {
            get => gridColor;
            set { value = Util.Normalize(value); if (gridColor != value) { gridColor = value; Invalidate(); } }
        }

        /// <summary>그래프 폭에 들어가는 시간.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Behavior"), Description("화면 폭의 시간"), DefaultValue(typeof(TimeSpan), "01:00:00")]
        public TimeSpan XScale
        {
            get => timeScale;
            set { ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero); if (timeScale != value) { timeScale = value; Sync(); Invalidate(); } }
        }

        /// <summary>시간 눈금 간격. 눈금은 시계에 맞춘다(그날 0시부터 이 간격의 배수). 글자가 겹치면 건너뛴다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Appearance"), Description("시간 눈금 간격"), DefaultValue(typeof(TimeSpan), "00:10:00")]
        public TimeSpan XAxisGraduation
        {
            get => timeGrad;
            set { ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero); if (timeGrad != value) { timeGrad = value; Invalidate(); } }
        }

        /// <summary>시간 눈금 글자 형식(DateTime.ToString 형식). 비우면 눈금 간격이 1분 이상이면 "HH:mm", 아니면 "HH:mm:ss".</summary>
        [Category("Appearance"), Description("시간 글자 형식"), DefaultValue(null)]
        public string? TimeFormatString
        {
            get => timeFormat;
            set { value = Util.Normalize(value); if (timeFormat != value) { timeFormat = value; Invalidate(); } }
        }

        /// <summary>값 보기. 켜면 마우스 아래에서 가장 가까운 기록 점의 시각·값을 보여 준다(그래프 위 둥근 버튼과 같은 상태).</summary>
        [Category("Behavior"), Description("값 보기"), DefaultValue(false)]
        public bool ValueView
        {
            get => valueView;
            set
            {
                if (valueView == value) return;
                valueView = value;
                viewAt = null; viewDown = false;
                Invalidate();
                ValueViewChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>스크롤 위치(px). 0 ~ 넘친 길이.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float ScrollPosition
        {
            get => scroller.Position;
            set { scroller.Position = value; syncW = 0; Record(); }   // 폭이 없을 때 넣어도 전에 보던 시각으로 돌아가지 않게
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(400, 250);
        #endregion

        #region Event
        /// <summary><see cref="ValueView"/> 가 바뀌었을 때.</summary>
        public event EventHandler? ValueViewChanged;
        #endregion

        #region Member Variables
        private const float Line = 2, Dot = 8, DotRing = 2, AxisGap = 12;   // 96 DPI px

        private List<DvLineGraphSeries> series = [];
        private DvGraphAxisMode axisMode = DvGraphAxisMode.PerSeries;
        private double? minimum, maximum;
        private int graduationCount = 10;
        private string? gridColor = "border", timeFormat;
        private TimeSpan timeScale = TimeSpan.FromHours(1), timeGrad = TimeSpan.FromMinutes(10);
        private bool valueView, fabDown, fab2Down, viewDown;
        private Point? viewAt;   // 값 보기: 마우스 위치(다시 그릴 때마다 가장 가까운 점을 새로 찾는다)
        private protected readonly RowScroll scroller;

        /// <summary>기록 점 하나: 시각과 숫자 속성 값.</summary>
        private protected readonly record struct TimePoint(DateTime Time, Dictionary<string, double> Values);

        /// <summary>기록 점(시간 오름차순).</summary>
        private protected readonly List<TimePoint> points = [];

        // 마지막으로 맞춘 그래프 폭·XScale 과 그때 보던 시각(끝이었는지). 폭·XScale 이 바뀌면 이 시각으로 다시 맞춘다(스크롤 위치는 px 라서)
        private float syncW;   // 0 = 아직 없음, -1 = 폭이 없어졌음(최소화 등)
        private TimeSpan syncScale;
        private DateTime syncVs;
        private bool syncEnd;

        // 시리즈 이름별 유한 값 범위(그릴 때마다 전체를 다시 세지 않게). 기록이 바뀌면 비운다
        private readonly Dictionary<string, (double Lo, double Hi)> extents = [];

        // 한 번 그리기에 쓰는 배치(픽셀)
        private protected readonly record struct TLay(SKRect Graph, SKRect Times, SKRect Legend, SKRect Fab, SKRect Fab2, float Lh, double Min, double Max, int Div);
        #endregion

        #region Constructor
        private protected DvTimeGraphBase()
        {
            scroller = new RowScroll(this, View, ContentLength, WheelRow, horizontal: true);
        }
        #endregion

        /// <inheritdoc/>
        private protected override IReadOnlyList<DvGraphSeries> GraphSeries => series;

        /// <summary>표시 범위가 화면보다 짧을 때 오른쪽(최신)에 붙이면 true.</summary>
        private protected abstract bool AnchorRight { get; }

        /// <summary>그릴 기록 점(시간 오름차순). 디자이너에서는 예시.</summary>
        private protected virtual IReadOnlyList<TimePoint> Points => DesignMode ? Sample() : points;

        /// <summary>표시(스크롤) 범위. 없으면 null(시간 눈금 없음).</summary>
        private protected virtual (DateTime Start, DateTime End)? Span()
        {
            var ps = Points;
            return ps.Count == 0 ? null : (ps[0].Time, ps[^1].Time);
        }

        /// <summary>둘째 둥근 버튼 아이콘(값 보기 버튼 아래). null 이면 없음.</summary>
        private protected virtual string? Fab2Icon => null;

        /// <summary>둘째 둥근 버튼이 켜졌는지.</summary>
        private protected virtual bool Fab2On => false;

        /// <summary>둘째 둥근 버튼을 눌렀다 뗐을 때.</summary>
        private protected virtual void Fab2Click() { }

        #region Hooks
        /// <summary>값 보기 가리킴을 지운다.</summary>
        private protected void ClearView() { viewAt = null; Invalidate(); }

        /// <summary>기록 점이 바뀐 뒤.</summary>
        private protected void OnPointsChanged()
        {
            extents.Clear();
            scroller.Clamp();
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
            if (l.Graph.Width <= 0 || l.Graph.Height <= 0) return;
            var vis = series.Where(x => x.Visible).ToList();
            string family = Util.ToFontFamily(FontName);
            float px = FontPx, s = DpiScale, gap = Gap * s;
            var cText = Util.ToColor(TextColor);
            var cGrid = Util.ToColor(gridColor);
            var cSub = Util.ToColor("subtext");
            using var p = new SKPaint { IsAntialias = true };

            var vs = ViewStart(l);
            var pts = Points;

            // 시간 눈금: 글자가 겹치지 않게 눈금 간격의 배수로 건너뛴다(시계에 맞춘 배수라 스크롤해도 같은 눈금)
            List<(float X, string Text)> ticks = [];
            if (Span() != null)
            {
                string fmt = timeFormat ?? (timeGrad >= TimeSpan.FromMinutes(1) ? "HH:mm" : "HH:mm:ss");
                float tw = Util.MeasureText(vs.ToString(fmt), family, px, FontStyle).Width;
                float spacing = (float)(timeGrad / timeScale) * l.Graph.Width;
                long every = Math.Max(1, (long)Math.Ceiling((tw + gap) / Math.Max(spacing, 1e-3F)));
                foreach (var t in TimeTicks(vs, vs + timeScale, TimeSpan.FromTicks(timeGrad.Ticks * every)))
                    ticks.Add((X(l, vs, t), t.ToString(fmt)));
            }

            DrawGrid(canvas, p, l, ticks, cGrid);
            if (vis.Count > 0) DrawAxis(canvas, l, family, px, cSub);

            canvas.Save();
            float ov = gap / 2;   // 값 축 방향은 조금 넓게(끝 값의 선 두께가 잘리지 않게)
            canvas.ClipRect(new SKRect(l.Graph.Left, l.Graph.Top - ov, l.Graph.Right, l.Graph.Bottom + ov));
            int? vi = ViewIndex(l);
            float vx = vi is { } i0 ? MathF.Floor(X(l, vs, pts[i0].Time)) + 0.5F : 0;
            if (vi != null)
            {
                p.Style = SKPaintStyle.Stroke; p.StrokeWidth = Math.Max(1, MathF.Round(s)); p.Color = cGrid;
                canvas.DrawLine(vx, l.Graph.Top, vx, l.Graph.Bottom, p);
                p.Style = SKPaintStyle.Fill;
            }
            DrawLines(canvas, p, l, vs, pts, vis);
            canvas.Restore();

            // 시간 글자: 반쯤 잘리는 끝 글자는 그리지 않는다(왼쪽은 값 축 글자와 겹친다)
            foreach (var (x, text) in ticks)
            {
                float w = Util.MeasureText(text, family, px, FontStyle).Width + 2;
                if (x - w / 2 < l.Times.Left - gap || x + w / 2 > l.Times.Right + gap) continue;
                Util.DrawText(canvas, text, family, px, FontStyle, new SKRect(x - w / 2, l.Times.Top, x + w / 2, l.Times.Bottom), cSub, ContentAlignment.TopCenter, false);
            }

            if (vi is { } i1) DrawValueView(canvas, p, l, vx, pts[i1], vis, family, px, cText, cSub, cGrid, back.Alpha > 0 ? back : Util.ToColor("surface"), theme);

            scroller.Draw(canvas, p, cGrid, cSub, Math.Max(1, MathF.Round(s)));
            DrawLegend(canvas, p, l.Legend, family, px, cText);
            DrawFab(canvas, p, l.Fab, "fa-magnifying-glass-chart", valueView, theme);
            if (Fab2Icon is { } icon) DrawFab(canvas, p, l.Fab2, icon, Fab2On, theme);
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            var l = Arrange();
            if (Hit(l.Fab, e.Location)) { fabDown = true; return; }
            if (Hit(l.Fab2, e.Location)) { fab2Down = true; return; }
            if (valueView && !(scroller.Max > 0 && scroller.Track().Contains(e.X, e.Y)))
            {
                if (Hit(l.Graph, e.Location)) { viewDown = true; SetViewAt(e.Location); }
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
                if (viewDown || Hit(Arrange().Graph, e.Location)) SetViewAt(e.Location);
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
            if (fab2Down)
            {
                fab2Down = false;
                if (Hit(Arrange().Fab2, e.Location)) { Fab2Click(); Invalidate(); }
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
            fabDown = false; fab2Down = false; viewDown = false;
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
            Sync();
            scroller.Clamp();
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing) scroller.Dispose();
            base.Dispose(disposing);
        }
        #endregion

        #region Data
        // T 의 숫자 속성들. 시리즈 이름의 숫자 속성이 없으면 ArgumentException
        private protected List<PropertyInfo> NumericProps(Type t, string paramName)
        {
            var nums = t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanRead && p.GetIndexParameters().Length == 0 && numericTypes.Contains(p.PropertyType)).ToList();
            var missing = series.Select(s => s.Name).Where(n => !nums.Any(p => p.Name == n)).Distinct().ToList();
            if (missing.Count > 0) throw new ArgumentException($"데이터에 이 이름의 숫자 속성이 없습니다: {string.Join(", ", missing)}", paramName);
            return nums;
        }

        // 없거나 유한하지 않으면 NaN(선 끊김·값 상자 "-")
        private protected static double Raw(TimePoint p, DvGraphSeries ser) => p.Values.TryGetValue(ser.Name, out var v) && double.IsFinite(v) ? v : double.NaN;

        // 디자이너 예시: 오늘 11:00~12:00, 1분 간격, 시리즈 축 범위의 15~85% 완만한 곡선
        private List<TimePoint> Sample()
        {
            var end = DateTime.Today.AddHours(12);
            var ls = new List<TimePoint>();
            for (int i = 0; i <= 60; i++)
            {
                var vals = new Dictionary<string, double>();
                for (int k = 0; k < series.Count; k++)
                {
                    double lo = series[k].Minimum ?? minimum ?? 0, hi = series[k].Maximum ?? maximum ?? 100;
                    if (hi <= lo) hi = lo + 100;
                    vals.TryAdd(series[k].Name, lo + (hi - lo) * (0.15 + 0.7 * (Math.Sin(i * 0.1 + k * 1.3) + 1) / 2));
                }
                ls.Add(new TimePoint(end.AddMinutes(i - 60), vals));
            }
            return ls;
        }

        // t 이상인 첫 점(없으면 Count)
        private static int Lower(IReadOnlyList<TimePoint> pts, DateTime t)
        {
            int lo = 0, hi = pts.Count;
            while (lo < hi) { int m = (lo + hi) / 2; if (pts[m].Time < t) lo = m + 1; else hi = m; }
            return lo;
        }
        #endregion

        #region Layout
        // 시리즈별 축: 보이는 시리즈가 둘 이상일 때만(하나면 공통 축과 같은 배치)
        private bool PerSeries => axisMode == DvGraphAxisMode.PerSeries && series.Count(x => x.Visible) > 1;

        // 값 축 범위(격자선용): 공통 = 보이는 시리즈의 유한 값. 시리즈별 = 첫 보이는 시리즈
        private (double Min, double Max, int Div) Range()
        {
            if (axisMode == DvGraphAxisMode.PerSeries && series.FirstOrDefault(x => x.Visible) is { } first) return SeriesRange(first);
            double lo = double.PositiveInfinity, hi = double.NegativeInfinity;
            foreach (var x in series.Where(x => x.Visible)) { var e = Extent(x); lo = Math.Min(lo, e.Lo); hi = Math.Max(hi, e.Hi); }
            return Fit(lo, hi, minimum, maximum, false);
        }

        // 시리즈 하나의 축 범위(그 시리즈의 Minimum/Maximum). 시리즈별 축이 여럿이면 칸 수를 맞춘다(격자선 하나)
        private (double Min, double Max, int Div) SeriesRange(DvLineGraphSeries ser)
        {
            var (lo, hi) = Extent(ser);
            return Fit(lo, hi, ser.Minimum, ser.Maximum, PerSeries);
        }

        // 시리즈의 유한 값 범위(없으면 lo > hi)
        private (double Lo, double Hi) Extent(DvGraphSeries ser)
        {
            if (extents.TryGetValue(ser.Name, out var e) && !DesignMode) return e;
            double lo = double.PositiveInfinity, hi = double.NegativeInfinity;
            foreach (var pt in Points) { double v = Raw(pt, ser); if (!double.IsNaN(v)) { lo = Math.Min(lo, v); hi = Math.Max(hi, v); } }
            if (!DesignMode) extents[ser.Name] = (lo, hi);
            return (lo, hi);
        }

        // 값 범위 → NiceRange. 지정한 끝이 있으면 그 안으로 눌러 넘친 값이 축을 넓히지 않게 한다.
        // 값이 없으면(lo > hi) 0, 폭 0 이고 지정한 끝이 없으면 ±1
        private (double Min, double Max, int Div) Fit(double lo, double hi, double? min, double? max, bool fixedDiv)
        {
            if (lo > hi) lo = hi = 0;
            if (min is { } a) { lo = Math.Max(lo, a); hi = Math.Max(hi, a); }
            if (max is { } b) { lo = Math.Min(lo, b); hi = Math.Min(hi, b); }
            if (lo == hi && min == null && max == null) { lo -= 1; hi += 1; }
            return NiceRange(lo, hi, min, max, graduationCount, fixedDiv);
        }

        // 시리즈를 그릴 범위
        private (double Min, double Max) Scale(TLay l, DvLineGraphSeries ser)
        {
            if (!PerSeries) return (l.Min, l.Max);
            var (lo, hi, _) = SeriesRange(ser);
            return (lo, hi);
        }

        // 그릴 시리즈별 축(앞에서부터, 축 칸 폭 합이 범례 왼쪽까지 폭의 절반을 넘기 전까지). 시리즈별이 아니면 빈 목록
        private List<(DvLineGraphSeries Ser, string[] Ticks, float Width)> Axes()
        {
            var ls = new List<(DvLineGraphSeries, string[], float)>();
            if (!PerSeries) return ls;
            string family = Util.ToFontFamily(FontName);
            float W(string t) => Util.MeasureText(t, family, FontPx, FontStyle).Width;
            var c = Content(); var lg = LegendRect();
            float limit = ((lg.IsEmpty ? c.Right : lg.Left - Pad * DpiScale) - c.Left) / 2, sum = 0;
            foreach (var x in series.Where(v => v.Visible))
            {
                var (lo, hi, div) = SeriesRange(x);
                var t = Ticks(lo, hi, div);
                float w = Math.Max(W(x.DisplayName), t.Max(W));
                float next = sum + (ls.Count > 0 ? AxisGap * DpiScale : 0) + w;
                if (next > limit) break;
                ls.Add((x, t, w)); sum = next;
            }
            return ls;
        }

        // 왼쪽 값 축 글자 칸 폭
        private float AxisWidth()
        {
            if (!PerSeries)
            {
                var (lo, hi, div) = Range();
                return Ticks(lo, hi, div).Max(t => Util.MeasureText(t, Util.ToFontFamily(FontName), FontPx, FontStyle).Width);
            }
            var axes = Axes();
            return axes.Count == 0 ? 0 : axes.Sum(a => a.Width) + (axes.Count - 1) * AxisGap * DpiScale;
        }

        // 시리즈별 축 위 이름 줄
        private float AxisHead() => PerSeries ? Lh() + Gap * DpiScale : 0;

        // 스크롤 영역(시간 글자 줄·스크롤 칸 포함)
        private SKRect View()
        {
            var c = Content();
            float s = DpiScale, lh = Lh(), gap = Gap * s;
            var lg = LegendRect();
            float right = lg.IsEmpty ? c.Right : lg.Left - Pad * s;
            return new SKRect(c.Left + AxisWidth() + gap, c.Top + lh / 2 + AxisHead(), right, c.Bottom);
        }

        // 스크롤 길이 = 표시 범위 ÷ XScale × 그래프 폭
        private float ContentLength()
        {
            if (Span() is not { } sp || sp.End <= sp.Start) return 0;
            return (float)((sp.End - sp.Start) / timeScale) * scroller.Area(false).Width;
        }

        // 휠 한 칸(3행) = 시간 눈금 한 칸
        private float WheelRow() => (float)(timeGrad / timeScale) * scroller.Area(false).Width / 3;

        private protected TLay Arrange()
        {
            Sync();
            float s = DpiScale, lh = Lh(), gap = Gap * s;
            var area = scroller.Area();
            var (lo, hi, div) = Range();
            var graph = new SKRect(area.Left, area.Top, area.Right, area.Bottom - lh - gap);
            var times = new SKRect(area.Left, graph.Bottom + gap / 2, area.Right, area.Bottom);
            // 둥근 버튼: 범례 아래 가운데, 둘째는 그 아래. 시리즈가 없으면 없음
            var lg = LegendRect();
            float d = Fab * s;
            var fab = lg.IsEmpty ? SKRect.Empty : SKRect.Create(lg.MidX - d / 2, lg.Bottom + Pad * s, d, d);
            var fab2 = fab.IsEmpty || Fab2Icon == null ? SKRect.Empty : SKRect.Create(fab.Left, fab.Bottom + Pad * s, d, d);
            return new TLay(graph, times, lg, fab, fab2, lh, lo, hi, div);
        }

        /// <summary>그래프 왼쪽 끝 시각. 표시 범위가 화면보다 짧으면 시작(오른쪽에 붙이면 끝 − <see cref="XScale"/>).</summary>
        private protected DateTime ViewStart(TLay l) => ViewStartAt(l.Graph.Width);

        private DateTime ViewStartAt(float width)
        {
            if (Span() is not { } sp) return DateTime.Today;
            if (AnchorRight && scroller.Max <= 0) return sp.End - timeScale;
            if (width <= 0) return sp.Start;
            return sp.Start + timeScale * (scroller.Position / width);
        }

        /// <summary>끝(가장 새 쪽)을 보고 있는지. 왼쪽에 붙는 그래프는 넘칠 때만.</summary>
        private protected bool AtEnd() => (AnchorRight || scroller.Max > 0) && scroller.Position >= scroller.Max - 1;

        /// <summary>끝이면 끝으로, 아니면 vs 가 왼쪽 끝이 되게 스크롤한다(관성은 이어진다). 그 뒤 기록.</summary>
        private protected void Hold(bool atEnd, DateTime vs)
        {
            float w = scroller.Area(false).Width;
            float target = atEnd ? scroller.Max : Span() is { } sp && w > 0 ? (float)((vs - sp.Start) / timeScale) * w : 0;
            scroller.Shift(target - scroller.Position);
            Record();
        }

        // 폭·XScale 이 지난번과 다르면 그때 보던 시각으로 다시 맞춘다
        private void Sync()
        {
            float w = scroller.Area(false).Width;
            if (w <= 0) { if (syncW != 0) syncW = -1; return; }   // 폭이 돌아오면 마지막에 보던 시각으로 맞춘다
            if (syncW != 0 && (w != syncW || timeScale != syncScale)) Hold(syncEnd, syncVs);
            else Record();
        }

        // 지금 폭·TimeScale·보는 시각을 기억한다
        private protected void Record()
        {
            float w = scroller.Area(false).Width;
            if (w <= 0) return;
            syncW = w; syncScale = timeScale;
            syncVs = ViewStartAt(syncW); syncEnd = AtEnd();
        }

        /// <summary>시각 → x.</summary>
        private protected float X(TLay l, DateTime t) => X(l, ViewStart(l), t);

        private float X(TLay l, DateTime vs, DateTime t) => l.Graph.Left + (float)((t - vs) / timeScale) * l.Graph.Width;

        /// <summary>값 보기로 가리킨 점: 마우스 x 의 시각에 가장 가까운 기록 점(같으면 앞 점). 그 점이 그래프 밖이거나 가리킴·데이터가 없으면 null.</summary>
        private protected int? ViewIndex(TLay l)
        {
            var pts = Points;
            if (!valueView || viewAt is not { } at || pts.Count == 0 || l.Graph.Width <= 0) return null;
            var vs = ViewStart(l);
            var t = vs + timeScale * ((Math.Clamp(at.X, l.Graph.Left, l.Graph.Right) - l.Graph.Left) / l.Graph.Width);
            int i = Lower(pts, t);
            if (i == pts.Count || (i > 0 && t - pts[i - 1].Time <= pts[i].Time - t)) i--;
            float x = X(l, vs, pts[i].Time);
            return x >= l.Graph.Left - 0.5F && x <= l.Graph.Right + 0.5F ? i : null;
        }

        private void SetViewAt(Point pt)
        {
            if (viewAt != pt) { viewAt = pt; Invalidate(); }
        }

        // 값 → y(범위 밖은 끝에 붙인다: 표시만)
        private static float Map(TLay l, double v, double lo, double hi)
        {
            float t = hi > lo ? (float)Math.Clamp((v - lo) / (hi - lo), 0, 1) : 0.5F;
            return l.Graph.Bottom - t * l.Graph.Height;
        }

        // 시계에 맞춘 눈금: 그날 0시부터 grad 의 배수(하루보다 짧은 간격은 날마다 0시에서 다시)
        private static List<DateTime> TimeTicks(DateTime from, DateTime to, TimeSpan grad)
        {
            var ls = new List<DateTime>();
            long g = grad.Ticks;
            bool daily = grad < TimeSpan.FromDays(1);
            // 하루보다 짧으면 그날 0시부터, 아니면 0001-01-01 부터의 배수(보는 날이 바뀌어도 같은 자리)
            long q = daily ? (from - from.Date).Ticks : from.Ticks;
            var t = (daily ? from.Date : DateTime.MinValue).AddTicks((q + g - 1) / g * g);
            while (t <= to)
            {
                ls.Add(t);
                var next = t + grad;
                if (daily && next > t.Date.AddDays(1)) next = t.Date.AddDays(1);
                t = next;
            }
            return ls;
        }
        #endregion

        #region Draw
        // 눈금선: 옅은 실선(값 눈금은 가로, 시간 눈금은 세로)
        private static void DrawGrid(SKCanvas canvas, SKPaint p, TLay l, List<(float X, string Text)> ticks, SKColor cGrid)
        {
            p.Style = SKPaintStyle.Stroke; p.StrokeWidth = 1; p.Color = cGrid.WithAlpha((byte)(cGrid.Alpha / 2));
            for (int i = 0; i <= l.Div; i++)
            {
                float y = MathF.Floor(Map(l, l.Min + (l.Max - l.Min) * i / l.Div, l.Min, l.Max)) + 0.5F;
                canvas.DrawLine(l.Graph.Left, y, l.Graph.Right, y, p);
            }
            foreach (var (tx, _) in ticks)
            {
                float x = MathF.Floor(tx) + 0.5F;
                if (x >= l.Graph.Left && x <= l.Graph.Right) canvas.DrawLine(x, l.Graph.Top, x, l.Graph.Bottom, p);
            }
            p.Style = SKPaintStyle.Fill;
        }

        // 값 축 글자: 공통 = 왼쪽 눈금(겹치면 건너뛴다), 시리즈별 = 축마다 맨 위 표시 이름 + 눈금 글자, 시리즈 색, 오른쪽 정렬
        private void DrawAxis(SKCanvas canvas, TLay l, string family, float px, SKColor cSub)
        {
            float spacing = l.Graph.Height / l.Div, x = Content().Left;
            int every = Math.Max(1, (int)Math.Ceiling((l.Lh + Gap * DpiScale) / Math.Max(1, spacing)));
            if (!PerSeries)
            {
                var ticks = Ticks(l.Min, l.Max, l.Div);
                float tw = ticks.Max(t => Util.MeasureText(t, family, px, FontStyle).Width);
                for (int i = 0; i <= l.Div; i += every)
                {
                    float y = Map(l, l.Min + (l.Max - l.Min) * i / l.Div, l.Min, l.Max);
                    Util.DrawText(canvas, ticks[i], family, px, FontStyle, SKRect.Create(x, y - l.Lh / 2, tw, l.Lh), cSub, ContentAlignment.MiddleRight, false);
                }
                return;
            }
            foreach (var (ser, ticks, w) in Axes())
            {
                var c = Util.ToColor(ser.Color);
                Util.DrawText(canvas, ser.DisplayName, family, px, FontStyle, SKRect.Create(x, Content().Top, w, l.Lh), c, ContentAlignment.MiddleRight, false);
                for (int i = 0; i <= l.Div; i += every)
                {
                    float y = l.Graph.Bottom - l.Graph.Height * i / l.Div;
                    Util.DrawText(canvas, ticks[i], family, px, FontStyle, SKRect.Create(x, y - l.Lh / 2, w, l.Lh), c, ContentAlignment.MiddleRight, false);
                }
                x += w + AxisGap * DpiScale;
            }
        }

        // 값 보기: 시리즈마다 점(끝에 붙인 위치, 시리즈 색 + 바탕색 테두리) + 값 상자(제목 = 시각, 값 = 실제 값). 상자는 세로선 오른쪽, 넘치면 왼쪽
        private void DrawValueView(SKCanvas canvas, SKPaint p, TLay l, float x, TimePoint pt, List<DvLineGraphSeries> vis, string family, float px,
                                   SKColor cText, SKColor cSub, SKColor cGrid, SKColor cBack, DvTheme theme)
        {
            float s = DpiScale, gap = Gap * s;
            foreach (var ser in vis)
            {
                double v = Raw(pt, ser);
                if (double.IsNaN(v)) continue;
                var (lo, hi) = Scale(l, ser);
                float y = Map(l, v, lo, hi);
                p.Color = cBack; canvas.DrawCircle(x, y, (Dot / 2 + DotRing) * s, p);
                p.Color = Util.ToColor(ser.Color); canvas.DrawCircle(x, y, Dot / 2 * s, p);
            }
            var rows = vis.Select(x => (x.DisplayName, Fmt(Raw(pt, x)), Util.ToColor(x.Color))).ToList();
            string title = pt.Time.ToString("yyyy.MM.dd HH:mm:ss");
            var (bw, bh) = ValueBoxSize(title, rows, family, px);
            float bx = x + gap + bw <= l.Graph.Right ? x + gap : x - gap - bw;
            DrawValueBox(canvas, p, SKRect.Create(bx, l.Graph.Top + gap, bw, bh), title, rows, family, px, cText, cSub, cGrid, cBack, theme);
        }

        // 선: 보이는 구간 + 양쪽 바깥 점 하나씩을 직선으로 잇는다(NaN 에서 끊김).
        // 한 픽셀 열에 점이 셋 이상이면 첫·최소·최대·끝(시간 순서)만 그린다(스파이크 유지)
        private void DrawLines(SKCanvas canvas, SKPaint p, TLay l, DateTime vs, IReadOnlyList<TimePoint> pts, List<DvLineGraphSeries> vis)
        {
            if (pts.Count == 0) return;
            int a = Math.Max(0, Lower(pts, vs) - 1), b = Math.Min(pts.Count - 1, Lower(pts, (vs + timeScale).AddTicks(1)));
            p.Style = SKPaintStyle.Stroke; p.StrokeWidth = Line * DpiScale; p.StrokeJoin = SKStrokeJoin.Round; p.StrokeCap = SKStrokeCap.Round;
            var keep = new int[4];
            foreach (var ser in vis)
            {
                var (lo, hi) = Scale(l, ser);
                using var pb = new SKPathBuilder();
                bool pen = false;
                int col = int.MinValue, cf = -1, cMin = -1, cMax = -1, cl = -1;
                double vMin = 0, vMax = 0;
                void Emit(int i)
                {
                    var pt = new SKPoint(X(l, vs, pts[i].Time), Map(l, Raw(pts[i], ser), lo, hi));
                    if (pen) pb.LineTo(pt); else { pb.MoveTo(pt); pen = true; }
                }
                void Flush()
                {
                    if (cf < 0) return;
                    int n = 0;
                    void Add(int i) { if (n == 0 || keep[n - 1] != i) keep[n++] = i; }
                    Add(cf); Add(Math.Min(cMin, cMax)); Add(Math.Max(cMin, cMax)); Add(cl);
                    for (int k = 0; k < n; k++) Emit(keep[k]);
                    cf = -1;
                }
                for (int i = a; i <= b; i++)
                {
                    double v = Raw(pts[i], ser);
                    if (double.IsNaN(v)) { Flush(); pen = false; col = int.MinValue; continue; }
                    int c = (int)MathF.Floor(X(l, vs, pts[i].Time));
                    if (c != col) { Flush(); col = c; cf = cMin = cMax = cl = i; vMin = vMax = v; continue; }
                    cl = i;
                    if (v < vMin) { cMin = i; vMin = v; }
                    if (v > vMax) { cMax = i; vMax = v; }
                }
                Flush();
                using var path = pb.Detach();
                p.Color = Util.ToColor(ser.Color);
                canvas.DrawPath(path, p);
            }
            p.Style = SKPaintStyle.Fill; p.StrokeJoin = SKStrokeJoin.Miter; p.StrokeCap = SKStrokeCap.Butt;
        }
        #endregion
    }
}
