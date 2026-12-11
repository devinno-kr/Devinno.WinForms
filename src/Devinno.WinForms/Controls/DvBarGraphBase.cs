using System.ComponentModel;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// <see cref="DvBarGraphV"/>·<see cref="DvBarGraphH"/> 의 공통 부분: 항목마다 시리즈(<see cref="Series"/>) 값을 막대로 그린다.
    /// 자동 범위는 0 을 포함하고 막대는 0 에서 시작한다. 나머지(스크롤·값 보기·범례)는 <see cref="DvGraphBase"/>.
    /// </summary>
    [ToolboxItem(false), DefaultProperty(nameof(Series))]
    public abstract class DvBarGraphBase : DvGraphBase
    {
        #region Properties
        /// <summary>시리즈 목록. 이름이 데이터 객체의 숫자 속성 이름이다. 실행 중에 항목 값을 바꿨으면 Invalidate 를 부른다.</summary>
        [Category("Behavior"), Description("시리즈 목록"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvGraphSeries> Series
        {
            get => series;
            set { series = value ?? []; Invalidate(); }
        }

        /// <summary>시리즈 막대를 나란히(List) 또는 쌓아서(Stack).</summary>
        [Category("Behavior"), Description("막대 놓는 방식"), DefaultValue(DvBarGraphMode.List)]
        public DvBarGraphMode Mode
        {
            get => mode;
            set { if (mode != value) { mode = value; scroller.Clamp(); Invalidate(); } }
        }

        /// <summary>막대 두께(px, 96 DPI).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Appearance"), Description("막대 두께"), DefaultValue(20F)]
        public float BarSize
        {
            get => barSize;
            set { ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value); if (barSize != value) { barSize = value; scroller.Clamp(); Invalidate(); } }
        }

        /// <summary>항목 양쪽 여백(px, 96 DPI). 항목 하나 길이 = 여백 × 2 + 막대 두께 × 막대 수 + 막대 사이 4px × (막대 수 − 1).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("항목 양쪽 여백"), DefaultValue(8F)]
        public float BarGap
        {
            get => barGap;
            set { ArgumentOutOfRangeException.ThrowIfNegative(value); if (barGap != value) { barGap = value; scroller.Clamp(); Invalidate(); } }
        }

        #endregion

        #region Member Variables
        private const float BarInner = 4;   // 한 항목 안 막대 사이(96 DPI px)

        private List<DvGraphSeries> series = [];
        private DvBarGraphMode mode;
        private float barSize = 20, barGap = 8;
        #endregion

        /// <inheritdoc/>
        private protected override IReadOnlyList<DvGraphSeries> GraphSeries => series;

        #region Layout
        /// <inheritdoc/>
        private protected override float Natural()
        {
            int k = mode == DvBarGraphMode.List ? Math.Max(1, series.Count(x => x.Visible)) : 1;
            return (barGap * 2 + barSize * k + BarInner * (k - 1)) * DpiScale;
        }


        // 값 축 범위: 0 포함(막대는 0 에서 시작), 쌓기는 양수 합. 음수가 없으면 0 이 고정 아래 끝
        private protected override (double Min, double Max, int Div) Range()
        {
            var vis = series.Where(x => x.Visible).ToList();
            var items = Shown();
            double lo = 0, hi = 0;
            if (vis.Count > 0)
                foreach (var it in items)
                {
                    if (mode == DvBarGraphMode.Stack) hi = Math.Max(hi, vis.Sum(x => Math.Max(0, Value(it, x))));
                    else foreach (var x in vis) { var v = Value(it, x); lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
                }
            return NiceRange(lo, hi, Minimum ?? (lo >= 0 ? 0 : null), Maximum, GraduationCount);
        }
        #endregion

        #region Draw
        // 세로 쌓기는 화면처럼 위 조각부터
        private protected override IEnumerable<DvGraphSeries> BoxOrder(List<DvGraphSeries> vis) => Vertical && mode == DvBarGraphMode.Stack ? Enumerable.Reverse(vis) : vis;

        /// <inheritdoc/>
        private protected override void DrawItems(SKCanvas canvas, SKPaint p, Lay l, int first, int last, List<Item> items, List<DvGraphSeries> vis, DvTheme theme)
        {
            for (int i = first; i <= last; i++) DrawItem(canvas, p, l, i, items[i], vis, theme);
        }

        private void DrawItem(SKCanvas canvas, SKPaint p, Lay l, int i, Item it, List<DvGraphSeries> vis, DvTheme theme)
        {
            if (vis.Count == 0) return;
            var c = Cell(l, i);
            float k0 = DpiScale * Math.Min(1, l.Cat / Natural());
            float bw = barSize * k0, inner = BarInner * k0, r = theme.CornerSmall * DpiScale;
            float cross0 = Vertical ? c.Left : c.Top, catLen = l.Cat;
            float zero = Map(l, Math.Clamp(0, l.Min, l.Max));
            if (mode == DvBarGraphMode.List)
            {
                float start = cross0 + (catLen - bw * vis.Count - inner * (vis.Count - 1)) / 2;
                for (int k = 0; k < vis.Count; k++)
                {
                    float a = start + k * (bw + inner), end = Map(l, Value(it, vis[k]));
                    DrawBar(canvas, p, a, a + bw, zero, end, Util.ToColor(vis[k].Color), r, r);
                }
            }
            else
            {
                float a = cross0 + (catLen - bw) / 2;
                double acc = 0;
                var pos = vis.Where(x => Value(it, x) > 0).ToList();
                for (int k = 0; k < pos.Count; k++)
                {
                    double next = acc + Value(it, pos[k]);
                    DrawBar(canvas, p, a, a + bw, Map(l, acc), Map(l, next), Util.ToColor(pos[k].Color), k == 0 ? r : 0, k == pos.Count - 1 ? r : 0);
                    acc = next;
                }
            }
        }

        // 막대 하나: 가로 위치 a~b(값 축과 직각), 값 축 from~to. from 쪽 모서리 rFrom, to 쪽 모서리 rTo
        private void DrawBar(SKCanvas canvas, SKPaint p, float a, float b, float from, float to, SKColor color, float rFrom, float rTo)
        {
            if (from == to) return;
            var rt = Vertical ? new SKRect(a, Math.Min(from, to), b, Math.Max(from, to)) : new SKRect(Math.Min(from, to), a, Math.Max(from, to), b);
            float lim = Math.Min(rt.Width, rt.Height) / 2;
            rFrom = Math.Min(rFrom, lim); rTo = Math.Min(rTo, lim);
            p.Color = color;
            if (rFrom <= 0.5F && rTo <= 0.5F) { canvas.DrawRect(rt, p); return; }
            // 값 축에서 작은 쪽(V 는 위, H 는 왼쪽)·큰 쪽 모서리
            bool toLow = to < from;
            var lo = new SKPoint(toLow ? rTo : rFrom, toLow ? rTo : rFrom); var hi = new SKPoint(toLow ? rFrom : rTo, toLow ? rFrom : rTo);
            // 순서: 왼쪽 위, 오른쪽 위, 오른쪽 아래, 왼쪽 아래
            SKPoint[] radii = Vertical ? [lo, lo, hi, hi] : [lo, hi, hi, lo];
            using var rr = new SKRoundRect();
            rr.SetRectRadii(rt, radii);
            canvas.DrawRoundRect(rr, p);
        }
        #endregion
    }
}
