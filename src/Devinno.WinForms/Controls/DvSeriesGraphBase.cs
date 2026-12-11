using System.ComponentModel;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Dialogs;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 시리즈(<see cref="DvGraphSeries"/>) 값을 그리는 그래프(<see cref="DvItemGraphBase"/>·<see cref="DvTimeGraphBase"/>)의 공통 부분.
    /// 값 글자 형식·눈금 계산, 오른쪽 위 범례(더블클릭하면 보일 시리즈를 고른다), 값 상자, 둥근 버튼.
    /// </summary>
    [ToolboxItem(false)]
    public abstract class DvSeriesGraphBase : DvControl
    {
        #region Properties
        /// <summary>
        /// 값 글자 형식(double.ToString 형식, 예: "0.0", "N0"). 축 눈금·값 상자·원형 그래프 가운데 값에 쓴다.
        /// 비우면 축 눈금은 눈금 간격에 맞춘 같은 소수 자릿수, 나머지는 "0.##".
        /// </summary>
        [Category("Appearance"), Description("값 글자 형식"), DefaultValue(null)]
        public string? FormatString
        {
            get => format;
            set { value = Util.Normalize(value); if (format != value) { format = value; Invalidate(); } }
        }

        #endregion

        #region Member Variables
        private protected const float Pad = 10, Gap = 6, Swatch = 8, BoxPad = 8, Fab = 40;   // 96 DPI 기준 px

        private string? format;

        private protected static readonly HashSet<Type> numericTypes =
            [typeof(double), typeof(float), typeof(decimal), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong)];
        #endregion

        #region Constructor
        private protected DvSeriesGraphBase() { }
        #endregion

        /// <summary>시리즈 목록(자식의 Series).</summary>
        private protected abstract IReadOnlyList<DvGraphSeries> GraphSeries { get; }

        /// <summary>데이터를 넣은 뒤.</summary>
        private protected virtual void OnDataChanged() => Invalidate();

        /// <summary>보일 시리즈를 바꾼 뒤(범례 더블클릭).</summary>
        private protected virtual void OnSeriesVisibleChanged() => Invalidate();

        #region Layout
        private protected string Fmt(double v) => double.IsFinite(v) ? v.ToString(format ?? "0.##") : "-";

        private protected SKRect Content()
        {
            float pad = Pad * DpiScale;
            var p = Padding;
            return new SKRect(p.Left + pad, p.Top + pad, Width - p.Right - pad, Height - p.Bottom - pad);
        }

        private protected float Lh() => Util.MeasureText("0", Util.ToFontFamily(FontName), FontPx, FontStyle).Height;

        // 범례 칸(오른쪽 위). 시리즈가 없으면 빈 칸
        private protected SKRect LegendRect()
        {
            if (GraphSeries.Count == 0) return SKRect.Empty;
            float s = DpiScale, lh = Lh(), pad = Pad * s;
            string family = Util.ToFontFamily(FontName);
            float tw = GraphSeries.Max(x => Util.MeasureText(x.DisplayName, family, FontPx, FontStyle).Width);
            var c = Content();
            float w = pad * 2 + lh + Gap * s + tw, h = pad * 2 + GraphSeries.Count * lh + (GraphSeries.Count - 1) * Gap * s;
            return new SKRect(c.Right - w, c.Top, c.Right, c.Top + h);
        }

        private protected static bool Hit(SKRect r, Point p) => !r.IsEmpty && r.Contains(p.X, p.Y);
        #endregion

        #region Scale
        // 값 축 범위·칸 수. 데이터 lo~hi 를 min/max(지정한 끝)까지 넓힌다.
        // 지정한 끝은 데이터가 넘치지 않으면 그대로 끝이 되고(둘 다면 칸 수 = count), 나머지 끝은 간격의 배수로 맞춘다.
        // 간격은 1·2·5 × 10ⁿ 중 칸 수가 count 에 가장 가까운 것(같으면 큰 간격).
        // fixedDiv 면 칸 수를 count 로 고정하고 데이터를 담는 가장 작은 간격을 쓴다(여러 축이 격자선을 같이 쓸 때)
        private protected static (double Min, double Max, int Div) NiceRange(double lo, double hi, double? min, double? max, int count, bool fixedDiv = false)
        {
            // 범위 폭의 10⁻⁹ 이내로 넘친 건 부동소수 오차로 본다(24 − 4.4 − 0.2 를 다시 쌓으면 24.000000000000004)
            double tol = (Math.Max(hi, max ?? hi) - Math.Min(lo, min ?? lo)) * 1e-9;
            bool fixLo = min is { } mn && lo >= mn - tol, fixHi = max is { } mx && hi <= mx + tol;
            if (min is { } a) lo = fixLo ? a : Math.Min(lo, a);
            if (max is { } b) hi = fixHi ? b : Math.Max(hi, b);
            if (hi <= lo) { hi = lo + 1; fixHi = false; }
            if (fixLo && fixHi) return (lo, hi, count);

            double e0 = Math.Pow(10, Math.Floor(Math.Log10((hi - lo) / count)));
            if (fixedDiv)
            {
                foreach (var e in (double[])[e0, e0 * 10, e0 * 100])
                    foreach (var m in (double[])[1, 2, 5])
                    {
                        double step = m * e, s0 = fixLo ? lo : fixHi ? hi - step * count : Math.Floor(lo / step + 1e-9) * step, s1 = s0 + step * count;
                        if (s0 > lo + step * 1e-9 || s1 < hi - step * 1e-9) continue;
                        int d = Math.Min(15, Decimals(step) + 2);
                        return (Math.Round(s0, d), Math.Round(s1, d), count);
                    }
                return (lo, hi, count);
            }
            (double Lo, double Hi, int Div)? best = null; int bestDiff = int.MaxValue;
            foreach (var e in (double[])[e0 / 10, e0, e0 * 10])
                foreach (var m in (double[])[1, 2, 5])
                {
                    double step = m * e, s0, s1; int n;
                    if (fixLo) { n = (int)Math.Ceiling((hi - lo) / step - 1e-9); s0 = lo; s1 = lo + n * step; }
                    else if (fixHi) { n = (int)Math.Ceiling((hi - lo) / step - 1e-9); s1 = hi; s0 = hi - n * step; }
                    else { s0 = Math.Floor(lo / step + 1e-9) * step; s1 = Math.Ceiling(hi / step - 1e-9) * step; n = (int)Math.Round((s1 - s0) / step); }
                    if (n < 1) continue;
                    int diff = Math.Abs(n - count);
                    if (diff <= bestDiff)   // 작은 간격부터 보므로 같으면 큰 간격
                    {
                        int d = Math.Min(15, Decimals(step) + 2);   // 부동소수 오차 정리(예: 6.000000000000001 → 6)
                        best = (Math.Round(s0, d), Math.Round(s1, d), n); bestDiff = diff;
                    }
                }
            return best ?? (lo, hi, count);
        }

        // 눈금 글자: 형식이 없으면 모든 눈금을 같은 소수 자릿수로(오른쪽 정렬하면 소수점이 맞는다). 끝이 간격의 배수가 아닐 수 있어 끝 값의 자릿수도 본다
        private protected string[] Ticks(double lo, double hi, int div)
        {
            string f = FormatString ?? $"F{Math.Max(Decimals((hi - lo) / div), Decimals(lo))}";
            return [.. Enumerable.Range(0, div + 1).Select(i =>
            {
                double v = lo + (hi - lo) * i / div;
                return (Math.Abs(v) < (hi - lo) * 1e-9 ? 0 : v).ToString(f);   // 부동소수 오차로 "-0.00" 이 되지 않게
            })];
        }

        // x 를 정확히 쓰는 데 필요한 소수 자릿수(크기 자릿수 + 최대 6, 최대 15)
        private static int Decimals(double x)
        {
            x = Math.Abs(x);
            if (x == 0 || !double.IsFinite(x)) return 0;
            int d0 = Math.Max(0, -(int)Math.Floor(Math.Log10(x))), cap = Math.Min(15, d0 + 6);
            for (int d = d0; d < cap; d++)
            {
                double v = x * Math.Pow(10, d);
                if (Math.Abs(v - Math.Round(v)) < 1e-6 * v) return d;
            }
            return cap;
        }
        #endregion

        #region Draw
        private protected void DrawLegend(SKCanvas canvas, SKPaint p, SKRect legend, string family, float px, SKColor cText)
        {
            if (legend.IsEmpty) return;
            float s = DpiScale, pad = Pad * s, gap = Gap * s, lh = Lh(), sw = Swatch * s;
            var cSub = Util.ToColor("subtext");
            float y = legend.Top + pad;
            foreach (var ser in GraphSeries)
            {
                var sq = SKRect.Create(legend.Left + pad + (lh - sw) / 2, y + (lh - sw) / 2, sw, sw);
                p.Color = ser.Visible ? Util.ToColor(ser.Color) : cSub;
                p.Style = ser.Visible ? SKPaintStyle.Fill : SKPaintStyle.Stroke;
                canvas.DrawRoundRect(sq, 2 * s, 2 * s, p);
                Util.DrawText(canvas, ser.DisplayName, family, px, FontStyle, new SKRect(legend.Left + pad + lh + gap, y, legend.Right - pad, y + lh), ser.Visible ? cText : cSub, ContentAlignment.MiddleLeft, false);
                y += lh + gap;
            }
            p.Style = SKPaintStyle.Fill;
        }

        private protected DvFontStyle Bold => FontStyle is DvFontStyle.Italic or DvFontStyle.BoldItalic ? DvFontStyle.BoldItalic : DvFontStyle.Bold;

        // 값 상자 크기: 제목(굵게, 없으면 생략) + 줄마다 [색] 이름(흐리게) ... 값(굵게)
        private protected (float W, float H) ValueBoxSize(string? title, IReadOnlyList<(string Name, string Value, SKColor Color)> rows, string family, float px)
        {
            float s = DpiScale, lh = Lh(), pad = BoxPad * s, gap = Gap * s, sw = Swatch * s;
            float nw = rows.Count == 0 ? 0 : rows.Max(x => Util.MeasureText(x.Name, family, px, FontStyle).Width);
            float vw = rows.Count == 0 ? 0 : rows.Max(x => Util.MeasureText(x.Value, family, px, Bold).Width);
            float tw = Math.Max(title == null ? 0 : Util.MeasureText(title, family, px, Bold).Width, rows.Count == 0 ? 0 : sw + gap + nw + gap * 3 + vw);
            int lines = rows.Count + (title == null ? 0 : 1);
            return (tw + pad * 2, pad * 2 + lh * lines + gap * Math.Max(0, lines - 1));
        }

        // 값 상자: 떠 있는 둥근 상자(그림자·옅은 테두리)
        private protected void DrawValueBox(SKCanvas canvas, SKPaint p, SKRect box, string? title, IReadOnlyList<(string Name, string Value, SKColor Color)> rows, string family, float px,
                                            SKColor cText, SKColor cSub, SKColor cGrid, SKColor cBack, DvTheme theme)
        {
            float s = DpiScale, lh = Lh(), pad = BoxPad * s, gap = Gap * s, sw = Swatch * s;
            float nw = rows.Count == 0 ? 0 : rows.Max(x => Util.MeasureText(x.Name, family, px, FontStyle).Width);
            float tw = box.Width - pad * 2;
            float rr = theme.CornerSmall * s;
            using (var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8 * s))   // 옮겨 흐리게 칠한 그림자(MaskFilter: ImageFilter 그림자와 같은 그림인데 훨씬 빠르다). 진하기는 면의 불투명도를 따른다
            using (var ps = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(70 * cBack.Alpha / 255)), MaskFilter = blur })
            {
                var rs = box; rs.Offset(0, 4 * s);
                canvas.DrawRoundRect(rs, rr, rr, ps);
            }
            p.Color = cBack;
            canvas.DrawRoundRect(box, rr, rr, p);
            p.Style = SKPaintStyle.Stroke; p.StrokeWidth = 1; p.Color = cGrid.WithAlpha((byte)(cGrid.Alpha / 2));
            canvas.DrawRoundRect(box, rr, rr, p);
            p.Style = SKPaintStyle.Fill;

            float ty = box.Top + pad, left = box.Left + pad;
            if (title != null) Util.DrawText(canvas, title, family, px, Bold, SKRect.Create(left, ty, tw, lh), cText, ContentAlignment.MiddleLeft, false);
            else ty -= lh + gap;
            foreach (var (name, value, color) in rows)
            {
                ty += lh + gap;
                p.Color = color;
                canvas.DrawRoundRect(SKRect.Create(left, ty + (lh - sw) / 2, sw, sw), 2 * s, 2 * s, p);
                Util.DrawText(canvas, name, family, px, FontStyle, SKRect.Create(left + sw + gap, ty, nw, lh), cSub, ContentAlignment.MiddleLeft, false);
                Util.DrawText(canvas, value, family, px, Bold, SKRect.Create(left, ty, tw, lh), cText, ContentAlignment.MiddleRight, false);
            }
        }

        // 둥근 버튼(값 보기 등): 떠 있는 원(그림자). 끔 = surface.br9, 켬 = primary
        private protected void DrawFab(SKCanvas canvas, SKPaint p, SKRect r, string icon, bool on, DvTheme theme)
        {
            if (r.IsEmpty) return;
            float s = DpiScale, rad = r.Width / 2;
            var fill = Util.ToColor(on ? "primary" : "surface.br9");
            float dy = 2 * s, dx = theme.ShadowOffsetY > 0 ? dy * theme.ShadowOffsetX / theme.ShadowOffsetY : 0;
            using (var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3 * s))   // 옮겨 흐리게 칠한 그림자(MaskFilter: ImageFilter 그림자와 같은 그림인데 훨씬 빠르다)
            using (var ps = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(90 * fill.Alpha / 255)), MaskFilter = blur })
                canvas.DrawCircle(r.MidX + dx, r.MidY + dy, rad, ps);
            p.Color = fill;
            canvas.DrawCircle(r.MidX, r.MidY, rad, p);
            var ic = on ? Util.ToColor("white") : Util.ToColor(TextColor);
            Util.DrawIcon(canvas, icon, rad * 0.8F, r, ic);
        }
        #endregion

        #region Input
        // 범례 더블클릭: 보일 시리즈 고르기
        private protected void ChooseSeries()
        {
            if (GraphSeries.Count == 0) return;
            var items = GraphSeries.Select(x => new DvListItem { Text = x.DisplayName, Tag = x }).ToList();
            using var dlg = new DvSelectorBox();
            var ret = dlg.ShowCheck("시리즈", items, items.Where(x => ((DvGraphSeries)x.Tag!).Visible));
            if (ret != null) ApplyVisible(ret.Select(x => (DvGraphSeries)x.Tag!));
        }

        private protected void ApplyVisible(IEnumerable<DvGraphSeries> on)
        {
            var set = on.ToHashSet();
            foreach (var ser in GraphSeries) ser.Visible = set.Contains(ser);
            OnSeriesVisibleChanged();
        }
        #endregion
    }
}
