using System.ComponentModel;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 도넛 그래프. 항목 하나(<see cref="SelectedIndex"/>)의 시리즈(<see cref="Series"/>) 값을 조각으로 보여 준다(12시에서 시계 방향, 크기는 비율, 조각 안에 비율).
    /// <list type="bullet">
    /// <item>아래 ◀ 항목 이름 ▶ 으로 항목을 넘긴다(끝에서 멈춤).</item>
    /// <item>가운데에 합계를 크게 쓴다. 조각에 마우스를 올리면 마우스 옆에 값 상자가 뜬다(그래프는 움직이지 않는다). 조각은 틈 없이 이어 붙는다.</item>
    /// <item>보이는 시리즈의 값이 0 보다 큰 것만 조각이 된다. 범례를 더블클릭하면 보일 시리즈를 고른다.</item>
    /// </list>
    /// 데이터는 바·라인 그래프와 같다(<see cref="DvItemGraphBase.SetDataSource{T}"/>).
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(SelectedIndexChanged)), DefaultProperty(nameof(Series))]
    public class DvCircleGraph : DvItemGraphBase
    {
        #region Properties
        /// <summary>시리즈 목록(조각). 이름이 데이터 객체의 숫자 속성 이름이다. 실행 중에 항목 값을 바꿨으면 Invalidate 를 부른다.</summary>
        [Category("Behavior"), Description("시리즈 목록"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvGraphSeries> Series
        {
            get => series;
            set { series = value ?? []; hover = null; Invalidate(); }
        }

        /// <summary>보여 주는 항목 번호(<see cref="DvItemGraphBase.Names"/> 순서). 데이터가 없으면 -1. 범위 밖 값은 가장 가까운 번호로 맞춘다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectedIndex
        {
            get => selIndex;
            set => Select(datas.Count == 0 ? -1 : Math.Clamp(value, 0, datas.Count - 1));
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(320, 260);
        #endregion

        #region Event
        /// <summary><see cref="SelectedIndex"/> 가 바뀌었을 때(화살표·코드·데이터 넣기).</summary>
        public event EventHandler? SelectedIndexChanged;
        #endregion

        #region Member Variables
        private const float Hole = 0.6F;   // 구멍 = 바깥 지름 비율

        private List<DvGraphSeries> series = [];
        private int selIndex = -1;
        private int? hover;   // 가리킨 조각의 시리즈 번호
        private Point? mouse; // 값 상자 자리
        private int press;    // 누른 화살표(-1 ◀, 1 ▶)
        #endregion

        #region Constructor
        /// <summary>새 원형 그래프.</summary>
        public DvCircleGraph() { }
        #endregion

        private protected override IReadOnlyList<DvGraphSeries> GraphSeries => series;

        #region Hooks
        private protected override void OnDataChanged()
        {
            hover = null;
            Select(datas.Count == 0 ? -1 : Math.Clamp(selIndex, 0, datas.Count - 1));
            Invalidate();
        }

        private protected override void OnSeriesVisibleChanged()
        {
            hover = null;
            Invalidate();
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            float s = DpiScale, px = FontPx;
            string family = Util.ToFontFamily(FontName);
            var cText = Util.ToColor(TextColor);
            var cSub = Util.ToColor("subtext");
            using var p = new SKPaint { IsAntialias = true };
            var l = Parts();
            var items = Items();
            int idx = Current();

            DrawLegend(canvas, p, LegendRect(), family, px, cText);
            var (c, r, ri) = Ring();
            if (r > 0)
            {
                var slices = idx >= 0 ? Slices(items[idx]) : [];
                if (slices.Count == 0)
                {
                    // 빈 상태: 트랙 색 고리 + 문구
                    p.Style = SKPaintStyle.Stroke; p.StrokeWidth = r - ri; p.Color = Util.ToColor("border");
                    canvas.DrawCircle(c, (r + ri) / 2, p);
                    p.Style = SKPaintStyle.Fill;
                    Util.DrawText(canvas, "데이터 없음", family, px, FontStyle, l.Graph, cSub, ContentAlignment.MiddleCenter, false);
                }
                else
                {
                    double sum = slices.Sum(x => x.Value);
                    float mr = (r + ri) / 2;
                    foreach (var sl in slices)
                    {
                        using var path = SlicePath(c, r, ri, sl.Start, sl.Sweep, slices.Count == 1);
                        p.Color = Util.ToColor(series[sl.Series].Color);
                        canvas.DrawPath(path, p);

                        // 조각 안 비율: 가운데 호에 들어갈 때만
                        string pct = (sl.Value / sum).ToString("0%");
                        var sz = Util.MeasureText(pct, family, px, FontStyle);
                        float a = (sl.Start + sl.Sweep / 2) * MathF.PI / 180;
                        if (sz.Width <= mr * sl.Sweep * MathF.PI / 180 * 0.8F && sz.Height <= r - ri)
                        {
                            var at = new SKPoint(c.X + mr * MathF.Cos(a), c.Y + mr * MathF.Sin(a));
                            Util.DrawText(canvas, pct, family, px, FontStyle, SKRect.Create(at.X - sz.Width, at.Y - sz.Height, sz.Width * 2, sz.Height * 2), SKColors.White, ContentAlignment.MiddleCenter, false);
                        }
                    }

                    // 가운데: 합계(크게 굵게) + "합계"(흐리게). 큰 글자는 구멍에 맞게 줄인다
                    float big = Math.Min(px * 2.2F, ri * 0.4F), lh = Lh();
                    float bh = Util.MeasureText("0", family, big, Bold).Height;
                    float top = c.Y - (bh + lh) / 2;
                    Util.DrawText(canvas, Fmt(sum), family, big, Bold, SKRect.Create(c.X - ri, top, ri * 2, bh), cText, ContentAlignment.MiddleCenter, false);
                    Util.DrawText(canvas, "합계", family, px, FontStyle, SKRect.Create(c.X - ri, top + bh, ri * 2, lh), cSub, ContentAlignment.MiddleCenter, false);

                    // 가리킨 조각: 마우스 옆 값 상자([색] 이름 ... 값). 그래프는 그대로
                    if (hover is { } hv && mouse is { } m && slices.FirstOrDefault(x => x.Series == hv) is { Sweep: > 0 } hs)
                    {
                        (string, string, SKColor)[] rows = [(series[hv].DisplayName, Fmt(hs.Value), Util.ToColor(series[hv].Color))];
                        var (bw, bhh) = ValueBoxSize(null, rows, family, px);
                        float off = 10 * s;
                        float x = m.X + off + bw <= Width ? m.X + off : m.X - off - bw;
                        float y = m.Y + off + bhh <= Height ? m.Y + off : m.Y - off - bhh;
                        var box = SKRect.Create(Math.Max(0, x), Math.Max(0, y), bw, bhh);
                        DrawValueBox(canvas, p, box, null, rows, family, px, cText, cSub, Util.ToColor("border"), back.Alpha > 0 ? back : Util.ToColor("surface"), theme);
                    }
                }
            }

            // 아래 줄: ◀ 항목 이름 ▶
            if (idx >= 0)
            {
                Util.DrawText(canvas, items[idx].Name, family, px, FontStyle, l.Name, cText, ContentAlignment.MiddleCenter, false);
                if (items.Count > 1)
                {
                    var cOff = cSub.WithAlpha((byte)(cSub.Alpha * 0.4F));
                    var rp = l.Prev; if (press < 0) rp.Offset(0, 1);
                    var rn = l.Next; if (press > 0) rn.Offset(0, 1);
                    Util.DrawIcon(canvas, "fa-chevron-left", px, rp, idx > 0 ? cText : cOff);
                    Util.DrawIcon(canvas, "fa-chevron-right", px, rn, idx < items.Count - 1 ? cText : cOff);
                }
            }

        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || datas.Count < 2) return;
            var l = Parts();
            if (Hit(l.Prev, e.Location) && selIndex > 0) press = -1;
            else if (Hit(l.Next, e.Location) && selIndex < datas.Count - 1) press = 1;
            if (press != 0) Invalidate();
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || press == 0) return;
            var l = Parts();
            int d = press; press = 0;
            if (Hit(d < 0 ? l.Prev : l.Next, e.Location)) SelectedIndex = selIndex + d;
            Invalidate();
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var h = HitSlice(e.Location);
            mouse = e.Location;
            if (h != hover || h != null) { hover = h; Invalidate(); }   // 가리키는 동안은 상자가 마우스를 따라간다
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            mouse = null;
            if (hover != null) { hover = null; Invalidate(); }
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (press != 0) { press = 0; Invalidate(); }
        }

        /// <inheritdoc/>
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && Hit(LegendRect(), e.Location)) ChooseSeries();
        }
        #endregion

        #region Layout
        // 그릴 항목: 디자이너에서 데이터가 없으면 시리즈에 맞춘 예시
        private List<Item> Items()
        {
            if (datas.Count > 0 || !DesignMode) return datas;
            return [.. Enumerable.Range(0, 3).Select(i => new Item($"{i + 1:00}", series.Select((x, k) => (x.Name, V: 2.0 + (i + k * 2) % 5)).DistinctBy(x => x.Name).ToDictionary(x => x.Name, x => x.V)))];
        }

        private int Current() => datas.Count == 0 && DesignMode && Items().Count > 0 ? 0 : selIndex;

        // 그래프·◀·이름·▶ 칸
        private (SKRect Graph, SKRect Prev, SKRect Name, SKRect Next) Parts()
        {
            float s = DpiScale, lh = Lh(), gap = Gap * s;
            var c = Content();
            var lg = LegendRect();
            float right = lg.IsEmpty ? c.Right : lg.Left - Pad * s;
            float bh = lh * 2;
            string family = Util.ToFontFamily(FontName);
            var items = Items();
            float nw = items.Count == 0 ? 0 : items.Max(x => Util.MeasureText(x.Name, family, FontPx, FontStyle).Width) + gap * 2;
            nw = Math.Min(nw, Math.Max(0, right - c.Left - bh * 2));
            float mx = (c.Left + right) / 2, y = c.Bottom - bh;
            var name = new SKRect(mx - nw / 2, y, mx + nw / 2, c.Bottom);
            return (new SKRect(c.Left, c.Top, right, y - gap), new SKRect(name.Left - bh, y, name.Left, c.Bottom), name, new SKRect(name.Right, y, name.Right + bh, c.Bottom));
        }

        // 도넛 중심·바깥 반지름·구멍 반지름(그래프 칸이 너무 작으면 0)
        private (SKPoint C, float R, float Ri) Ring()
        {
            var g = Parts().Graph;
            float r = Math.Min(g.Width, g.Height) / 2 - Pad * DpiScale;
            return r > 0 ? (new SKPoint(g.MidX, g.MidY), r, r * Hole) : (new SKPoint(g.MidX, g.MidY), 0, 0);
        }

        // 조각: 보이는 시리즈 중 값 > 0 인 것. 각도는 도(화면 좌표, 3시 = 0°, 시계 방향), 12시(−90°)에서 시작
        private List<(int Series, float Start, float Sweep, double Value)> Slices(Item it)
        {
            var vals = series.Select((x, i) => (i, v: x.Visible ? Value(it, x) : 0)).Where(x => x.v > 0).ToList();
            double sum = vals.Sum(x => x.v);
            var ls = new List<(int, float, float, double)>();
            float a = -90;
            for (int k = 0; k < vals.Count; k++)
            {
                var (i, v) = vals[k];
                float sw = k == vals.Count - 1 ? 270 - a : (float)(v / sum * 360);   // 마지막은 12시에 딱 맞게(부동소수 누적 오차)
                ls.Add((i, a, sw, v));
                a += sw;
            }
            return ls;
        }

        // 조각 경로(조각끼리 이어 붙는다). 조각이 하나면 고리
        private static SKPath SlicePath(SKPoint c, float r, float ri, float start, float sweep, bool whole)
        {
            var outer = new SKRect(c.X - r, c.Y - r, c.X + r, c.Y + r);
            var inner = new SKRect(c.X - ri, c.Y - ri, c.X + ri, c.Y + ri);
            using var pb = new SKPathBuilder();
            if (whole)
            {
                pb.FillType = SKPathFillType.EvenOdd;
                pb.AddOval(outer); pb.AddOval(inner);
                return pb.Detach();
            }
            pb.ArcTo(outer, start, sweep, true);
            pb.ArcTo(inner, start + sweep, -sweep, false);
            pb.Close();
            return pb.Detach();
        }

        // 점이 가리키는 조각의 시리즈 번호(구멍·원 밖·조각 없음이면 null)
        private int? HitSlice(Point pt)
        {
            var (c, r, ri) = Ring();
            int idx = Current();
            if (r <= 0 || idx < 0) return null;
            float dx = pt.X - c.X, dy = pt.Y - c.Y, d = MathF.Sqrt(dx * dx + dy * dy);
            if (d < ri || d > r) return null;
            float a = MathF.Atan2(dy, dx) * 180 / MathF.PI;
            if (a < -90) a += 360;   // −90° ~ 270°
            foreach (var sl in Slices(Items()[idx]))
                if (a >= sl.Start && a < sl.Start + sl.Sweep) return sl.Series;
            return null;
        }

        private void Select(int i)
        {
            if (selIndex == i) return;
            selIndex = i;
            hover = null;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
        #endregion
    }
}
