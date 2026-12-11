using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 달력 한 달 그리기·판정(달력 컨트롤과 날짜 대화상자가 함께 쓴다).
    /// 8 줄 = 머리(◀ 2026년 12월 ▶) + 요일 + 6 주, 7 칸(일요일부터).
    /// </summary>
    internal sealed class CalendarView
    {
        public enum Part { None, Prev, Next, Day }

        public readonly record struct Hit(Part Part, DateTime Day);

        private const float CellInset = 2;   // 96 DPI 기준 px
        private static readonly string[] WeekNames = ["일", "월", "화", "수", "목", "금", "토"];

        /// <summary>보이는 달.</summary>
        public int Year { get; private set; } = DateTime.Today.Year;
        public int Month { get; private set; } = DateTime.Today.Month;

        /// <summary>보이는 달을 바꾼다(0001-01 ~ 9999-12 밖이면 끝으로).</summary>
        public void Show(int year, int month)
        {
            int m = Math.Clamp(year, 1, 9999) * 12 + Math.Clamp(month, 1, 12) - 1;
            Year = m / 12; Month = m % 12 + 1;
        }

        /// <summary>달을 앞뒤로 옮긴다. 끝이면 그대로. 옮겼으면 true.</summary>
        public bool Step(int months)
        {
            int m = Year * 12 + Month - 1 + months;
            if (m < 12 || m > 9999 * 12 + 11) return false;
            Year = m / 12; Month = m % 12 + 1;
            return true;
        }

        // 칸 i(0~41)의 날짜. DateTime 범위 밖이면 null(0001-01 앞쪽 칸 등)
        private DateTime? DayAt(int i)
        {
            var first = new DateTime(Year, Month, 1);
            double d = i - (int)first.DayOfWeek;
            if ((first - DateTime.MinValue).TotalDays + d < 0 || (DateTime.MaxValue.Date - first).TotalDays < d) return null;
            return first.AddDays(d);
        }

        private static SKRect Cell(SKRect r, int row, int col)
        {
            float cw = r.Width / 7, rh = r.Height / 8;
            return new SKRect(r.Left + col * cw, r.Top + row * rh, r.Left + (col + 1) * cw, r.Top + (row + 1) * rh);
        }

        private static SKRect PrevRect(SKRect r) => Cell(r, 0, 0);
        private static SKRect NextRect(SKRect r) => Cell(r, 0, 6);

        /// <summary>칸 판정. 머리의 ◀ ▶, 날짜 칸.</summary>
        public Hit HitTest(SKRect r, Point p)
        {
            if (!r.Contains(p.X, p.Y)) return default;
            if (PrevRect(r).Contains(p.X, p.Y)) return new(Part.Prev, default);
            if (NextRect(r).Contains(p.X, p.Y)) return new(Part.Next, default);
            int row = (int)((p.Y - r.Top) / (r.Height / 8)), col = Math.Clamp((int)((p.X - r.Left) / (r.Width / 7)), 0, 6);
            if (row < 2 || row > 7) return default;
            return DayAt((row - 2) * 7 + col) is { } d ? new(Part.Day, d) : default;
        }

        /// <summary>
        /// 그린다. <paramref name="box"/> = 칸 바탕색(올림 표시를 이 색에서 밝게), <paramref name="selColor"/> = 고른 날 색.
        /// </summary>
        public void Draw(SKCanvas canvas, DvTheme theme, SKRect r, float scale, float px, string family, DvFontStyle style,
                         SKColor box, SKColor text, SKColor selColor, Func<DateTime, bool> isSelected, Hit hot, bool down)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            var sub = Util.ToColor("subtext");
            var sun = Util.ToColor("danger");
            var sat = Util.ToColor("info");
            var prim = Util.ToColor("primary");
            float inset = CellInset * scale, cr = theme.CornerSmall * scale;
            using var p = new SKPaint { IsAntialias = true };

            SKColor Hot(SKColor c) => Oklab.ShiftLightness(c, theme.HotList(down));
            void Back(SKRect c, SKColor color) { c.Inflate(-inset, -inset); p.Color = color; p.Style = SKPaintStyle.Fill; canvas.DrawRoundRect(c, cr, cr, p); }

            // 머리
            foreach (var (part, rect, icon) in new[] { (Part.Prev, PrevRect(r), "fa-chevron-left"), (Part.Next, NextRect(r), "fa-chevron-right") })
            {
                bool enabled = part == Part.Prev ? Year * 12 + Month > 13 : Year * 12 + Month < 9999 * 12 + 12;
                if (enabled && hot.Part == part && box.Alpha > 0) Back(rect, Hot(box));
                Util.DrawIcon(canvas, icon, px * 0.8F, rect, enabled ? text : sub.WithAlpha(90));
            }
            var head = Cell(r, 0, 0); head.Left = PrevRect(r).Right; head.Right = NextRect(r).Left;
            Util.DrawText(canvas, $"{Year}년 {Month}월", family, px * 1.1F, DvFontStyle.Bold, head, text, ContentAlignment.MiddleCenter, false);

            // 요일
            for (int c = 0; c < 7; c++)
                Util.DrawText(canvas, WeekNames[c], family, px * 0.9F, style, Cell(r, 1, c), c == 0 ? sun : c == 6 ? sat : sub, ContentAlignment.MiddleCenter, false);

            // 날짜
            var today = DateTime.Today;
            for (int i = 0; i < 42; i++)
            {
                if (DayAt(i) is not { } d) continue;
                var cell = Cell(r, 2 + i / 7, i % 7);
                bool sel = isSelected(d), other = d.Month != Month, isHot = hot.Part == Part.Day && hot.Day == d;
                if (sel) Back(cell, isHot ? Hot(selColor) : selColor);
                else if (isHot && box.Alpha > 0) Back(cell, Hot(box));
                if (d == today && !sel)
                {
                    var ring = cell; ring.Inflate(-inset - scale / 2, -inset - scale / 2);
                    p.Color = prim; p.Style = SKPaintStyle.Stroke; p.StrokeWidth = Math.Max(1, MathF.Round(1.5F * scale));
                    canvas.DrawRoundRect(ring, cr, cr, p);
                }
                var fore = sel ? SKColors.White : other ? sub.WithAlpha(140) : d.DayOfWeek == DayOfWeek.Sunday ? sun : d.DayOfWeek == DayOfWeek.Saturday ? sat : text;
                Util.DrawText(canvas, d.Day.ToString(), family, px, style, cell, fore, ContentAlignment.MiddleCenter, false);
            }
        }
    }
}
