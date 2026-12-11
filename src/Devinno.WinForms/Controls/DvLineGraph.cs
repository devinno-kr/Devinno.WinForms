using System.ComponentModel;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 선 그래프: 항목(<see cref="DvItemGraphBase.SetDataSource{T}"/>)마다 시리즈(<see cref="Series"/>) 값을 점으로 잇는다. 값 축은 세로, 항목은 <see cref="PointWidth"/> 간격으로 가로로 놓인다.
    /// 선은 점을 지나는 단조 곡선. 자동 범위는 0 을 넣지 않는다. 값이 NaN(또는 없음)이면 선이 끊긴다. 값 보기에서는 가리킨 항목에 세로선과 점을 그린다.
    /// </summary>
    [ToolboxItem(true), DefaultProperty(nameof(Series))]
    public class DvLineGraph : DvGraphBase
    {
        #region Properties
        /// <summary>시리즈 목록. 이름이 데이터 객체의 숫자 속성 이름이다.</summary>
        [Category("Behavior"), Description("시리즈 목록"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvLineGraphSeries> Series
        {
            get => series;
            set { series = value ?? []; Invalidate(); }
        }

        /// <summary>값 축 방식: 모두 같은 축(기본) 또는 시리즈별 축.</summary>
        [Category("Behavior"), Description("값 축 방식"), DefaultValue(DvGraphAxisMode.Shared)]
        public DvGraphAxisMode AxisMode
        {
            get => axisMode;
            set { if (axisMode != value) { axisMode = value; Invalidate(); } }
        }

        /// <summary>항목 간격(px, 96 DPI). 남으면 늘어나고, Scrollable = false 로 모자라면 줄어든다.</summary>
        [Category("Appearance"), Description("항목 간격"), DefaultValue(50F)]
        public float PointWidth
        {
            get => pointWidth;
            set { ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value); if (pointWidth != value) { pointWidth = value; scroller.Clamp(); Invalidate(); } }
        }
        #endregion

        #region Member Variables
        private const float Line = 2, Dot = 8, DotRing = 2, AxisGap = 12;   // 96 DPI px

        private List<DvLineGraphSeries> series = [];
        private DvGraphAxisMode axisMode;
        private float pointWidth = 50;
        #endregion

        /// <inheritdoc/>
        private protected override IReadOnlyList<DvGraphSeries> GraphSeries => series;

        /// <inheritdoc/>
        private protected override bool Vertical => true;

        #region Layout
        /// <inheritdoc/>
        private protected override float Natural() => pointWidth * DpiScale;

        // 시리즈별 축: 보이는 시리즈가 둘 이상일 때만(하나면 공통 축과 같은 배치)
        private bool PerSeries => axisMode == DvGraphAxisMode.PerSeries && series.Count(x => x.Visible) > 1;

        // 값 축 범위: 공통 = 보이는 시리즈의 유한 값(0 은 넣지 않는다). 시리즈별 = 첫 보이는 시리즈(격자선용)
        private protected override (double Min, double Max, int Div) Range()
        {
            if (axisMode == DvGraphAxisMode.PerSeries && series.FirstOrDefault(x => x.Visible) is { } first) return SeriesRange(first);
            return Fit(Shown().SelectMany(it => series.Where(x => x.Visible).Select(x => Raw(it, x))), Minimum, Maximum, false);
        }

        // 시리즈 하나의 축 범위(그 시리즈의 Minimum/Maximum). 시리즈별 축이 여럿이면 칸 수를 맞춘다(격자선 하나)
        private (double Min, double Max, int Div) SeriesRange(DvLineGraphSeries ser) => Fit(Shown().Select(it => Raw(it, ser)), ser.Minimum, ser.Maximum, PerSeries);

        // 값들의 범위(값이 없으면 0, 폭 0 이고 지정한 끝이 없으면 ±1 로 가운데) → NiceRange
        private (double Min, double Max, int Div) Fit(IEnumerable<double> values, double? min, double? max, bool fixedDiv)
        {
            double lo = double.PositiveInfinity, hi = double.NegativeInfinity;
            foreach (var v in values) if (!double.IsNaN(v)) { lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
            if (lo > hi) lo = hi = 0;
            if (lo == hi && min == null && max == null) { lo -= 1; hi += 1; }   // 지정한 끝이 있으면 그쪽이 폭을 만든다
            return NiceRange(lo, hi, min, max, GraduationCount, fixedDiv);
        }

        // 시리즈를 그릴 범위
        private (double Min, double Max) Scale(Lay l, DvGraphSeries ser)
        {
            if (!PerSeries) return (l.Min, l.Max);
            var (lo, hi, _) = SeriesRange((DvLineGraphSeries)ser);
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

        /// <inheritdoc/>
        private protected override float AxisWidth()
        {
            if (!PerSeries) return base.AxisWidth();
            var axes = Axes();
            return axes.Count == 0 ? 0 : axes.Sum(a => a.Width) + (axes.Count - 1) * AxisGap * DpiScale;
        }

        /// <inheritdoc/>
        private protected override float AxisHead() => PerSeries ? Lh() + Gap * DpiScale : 0;
        #endregion

        #region Draw
        // 시리즈별 축: 축마다 맨 위 표시 이름 + 눈금 글자, 시리즈 색, 오른쪽 정렬
        private protected override void DrawAxis(SKCanvas canvas, Lay l, string family, float px, SKColor cSub)
        {
            if (!PerSeries) { base.DrawAxis(canvas, l, family, px, cSub); return; }
            float spacing = l.Bars.Height / l.Div, x = Content().Left;
            int every = Math.Max(1, (int)Math.Ceiling((l.Lh + Gap * DpiScale) / Math.Max(1, spacing)));
            foreach (var (ser, ticks, w) in Axes())
            {
                var c = Util.ToColor(ser.Color);
                Util.DrawText(canvas, ser.DisplayName, family, px, FontStyle, SKRect.Create(x, Content().Top, w, l.Lh), c, ContentAlignment.MiddleRight, false);
                for (int i = 0; i <= l.Div; i += every)
                {
                    float y = l.Bars.Bottom - l.Bars.Height * i / l.Div;
                    Util.DrawText(canvas, ticks[i], family, px, FontStyle, SKRect.Create(x, y - l.Lh / 2, w, l.Lh), c, ContentAlignment.MiddleRight, false);
                }
                x += w + AxisGap * DpiScale;
            }
        }

        /// <inheritdoc/>
        private protected override void DrawItems(SKCanvas canvas, SKPaint p, Lay l, int first, int last, List<Item> items, List<DvGraphSeries> vis, DvTheme theme)
        {
            if (items.Count == 0) return;
            // 두 칸 바깥까지: 가장자리 선이 보이고, 보이는 점의 곡선 기울기가 스크롤해도 같다
            int a = Math.Max(0, first - 2), b = Math.Min(items.Count - 1, last + 2);
            p.Style = SKPaintStyle.Stroke; p.StrokeWidth = Line * DpiScale; p.StrokeJoin = SKStrokeJoin.Round; p.StrokeCap = SKStrokeCap.Round;
            foreach (var ser in vis)
            {
                var (lo, hi) = Scale(l, ser);
                using var pb = new SKPathBuilder();
                var run = new List<SKPoint>();
                for (int i = a; i <= b + 1; i++)
                {
                    double v = i <= b ? Raw(items[i], ser) : double.NaN;
                    if (!double.IsNaN(v)) { run.Add(new SKPoint(Cell(l, i).MidX, Map(l, v, lo, hi))); continue; }
                    Curve(pb, run);   // NaN 에서 끊는다
                    run.Clear();
                }
                using var path = pb.Detach();
                p.Color = Util.ToColor(ser.Color);
                canvas.DrawPath(path, p);
            }
            p.Style = SKPaintStyle.Fill; p.StrokeJoin = SKStrokeJoin.Miter; p.StrokeCap = SKStrokeCap.Butt;
        }

        // 끊김 없는 점들을 단조 3차 곡선으로(점 사이에서 두 점의 값 범위를 넘지 않는다). 점 하나면 안 그린다
        private static void Curve(SKPathBuilder pb, List<SKPoint> pts)
        {
            if (pts.Count < 2) return;
            var m = DvSparkline.Slopes(pts);
            pb.MoveTo(pts[0]);
            for (int i = 0; i < pts.Count - 1; i++)
            {
                float h = (pts[i + 1].X - pts[i].X) / 3F;
                pb.CubicTo(pts[i].X + h, pts[i].Y + m[i] * h, pts[i + 1].X - h, pts[i + 1].Y - m[i + 1] * h, pts[i + 1].X, pts[i + 1].Y);
            }
        }

        // 가리킨 항목: 칸 가운데 세로선(격자색 그대로, 1px)
        private protected override void DrawViewCursor(SKCanvas canvas, SKPaint p, Lay l, int i, SKColor cText, SKColor cGrid)
        {
            float x = MathF.Floor(Cell(l, i).MidX) + 0.5F, w = Math.Max(1, MathF.Round(DpiScale));
            p.Style = SKPaintStyle.Stroke; p.StrokeWidth = w; p.Color = cGrid;
            canvas.DrawLine(x, l.Bars.Top, x, l.Bars.Bottom, p);
            p.Style = SKPaintStyle.Fill;
        }

        // 가리킨 항목의 점: 시리즈 색 원 + 바탕색 테두리
        private protected override void DrawViewMarks(SKCanvas canvas, SKPaint p, Lay l, int i, Item it, List<DvGraphSeries> vis, SKColor cBack)
        {
            float s = DpiScale, x = Cell(l, i).MidX;
            foreach (var ser in vis)
            {
                double v = Raw(it, ser);
                if (double.IsNaN(v)) continue;
                var (lo, hi) = Scale(l, ser);
                float y = Map(l, v, lo, hi);
                p.Color = cBack; canvas.DrawCircle(x, y, (Dot / 2 + DotRing) * s, p);
                p.Color = Util.ToColor(ser.Color); canvas.DrawCircle(x, y, Dot / 2 * s, p);
            }
        }
        #endregion
    }
}
