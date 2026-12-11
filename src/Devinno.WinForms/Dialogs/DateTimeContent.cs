using Devinno.WinForms.Controls;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Dialogs
{
    /// <summary>
    /// 날짜·시간 고르기 내용(<see cref="DvDateTimePickerBox"/>·그리드 펼침 창 공용). 위 달력(◀ ▶ 로 달 이동, 날짜를 눌러 고름), 아래 시·분·초(▲▼ 로 하나씩, 값을 누르면 키패드).
    /// 날짜만·시간만이면 다른 쪽이 없다(시간만이면 시·분·초를 세로 세 칸으로). 바꾸지 않는 부분은 처음 값 그대로 돌려준다.
    /// </summary>
    internal sealed class DateTimeContent : PickerContent
    {
        private const float Gap = 6, LabelHeight = 24, MaxCell = 52, CalPad = 6, RowHeight = 44, SpinHeight = 32, ColonWidth = 28;   // 96 DPI 기준 px
        private static readonly string[] Units = ["시", "분", "초"];
        private static readonly int[] Maxes = [23, 59, 59];

        private readonly DialogButton[] ups = new DialogButton[3], downs = new DialogButton[3];
        private readonly CalendarView view = new();
        private readonly int[] time = new int[3];
        private readonly SKRect[] valueBoxes = new SKRect[3], labels = new SKRect[3];
        private DateTime origin, date;
        private float scale = 1;
        private SKRect calBox;
        private SKRect[] colons = [];   // 날짜+시간에서 시·분·초 사이 ':' 자리
        private CalendarView.Hit hover, press;
        private bool pressing;
        private int pressValue = -1;   // 누른 시·분·초 값 칸

        public DateTimeContent()
        {
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                ups[i] = new(() => Spin(k, +1)) { Icon = "fa-chevron-up" };
                downs[i] = new(() => Spin(k, -1)) { Icon = "fa-chevron-down" };
            }
        }

        /// <summary>다루는 부분. <see cref="Buttons"/> 가 달라지므로 그리는 쪽이 버튼을 모으기 전에 정한다.</summary>
        public DvDateTimeMode Mode { get; set; }

        /// <summary>넣으면 처음 값(누름·올림 상태도 처음으로). 읽으면 고른 값(<see cref="Mode"/> 가 다루지 않는 부분은 처음 값).</summary>
        public DateTime Value
        {
            get
            {
                var t = new TimeSpan(time[0], time[1], time[2]);
                return Mode switch
                {
                    DvDateTimeMode.Date => date + origin.TimeOfDay,
                    DvDateTimeMode.Time => origin.Date + t,
                    _ => date + t,
                };
            }
            set
            {
                origin = value;
                date = value.Date;
                view.Show(date.Year, date.Month);
                time[0] = value.Hour; time[1] = value.Minute; time[2] = value.Second;
                hover = press = default; pressing = false; pressValue = -1;
            }
        }

        /// <summary>▲ 셋, ▼ 셋(날짜만이면 없음).</summary>
        public override IReadOnlyList<DialogButton> Buttons => Mode == DvDateTimeMode.Date ? [] : [.. ups, .. downs];

        public override SizeF MinimumSize(float scale) => Mode switch
        {
            DvDateTimeMode.Date => new SizeF(280 * scale, 240 * scale),
            DvDateTimeMode.Time => new SizeF(280 * scale, 150 * scale),
            _ => new SizeF(280 * scale, 360 * scale),
        };

        public override void Layout(SKRect content, float s)
        {
            scale = s;
            float g = Gap * s;
            calBox = SKRect.Empty;
            colons = [];
            if (Mode == DvDateTimeMode.Date) { calBox = content; return; }
            if (Mode == DvDateTimeMode.DateTime)
            {
                // 위 달력, 아래 시·분·초 세 칸(▲ / 값 / ▼), 값 사이에 ':'
                float rh = RowHeight * s, sh = SpinHeight * s, cw = ColonWidth * s;
                float y = content.Bottom - sh * 2 - rh - g * 2, fw = (content.Width - cw * 2) / 3;
                calBox = new SKRect(content.Left, content.Top, content.Right, y - g);
                colons = new SKRect[2];
                for (int i = 0; i < 3; i++)
                {
                    float x = content.Left + i * (fw + cw);
                    labels[i] = SKRect.Empty;
                    ups[i].Bounds = SKRect.Create(x, y, fw, sh);
                    valueBoxes[i] = SKRect.Create(x, y + sh + g, fw, rh);
                    downs[i].Bounds = SKRect.Create(x, y + sh + rh + g * 2, fw, sh);
                    if (i < 2) colons[i] = SKRect.Create(x + fw, y + sh + g, cw, rh);
                }
                return;
            }

            // 시간만: 시·분·초 세 줄: 이름, ▲, 값, ▼ (세로 가운데)
            var timeArea = content;
            float lh = LabelHeight * s;
            float ch = Math.Max(1, Math.Min(MaxCell * s, (timeArea.Height - lh - g * 3) / 3));
            float y0 = timeArea.MidY - (lh + ch * 3 + g * 3) / 2;
            for (int i = 0; i < 3; i++)
            {
                var (x, w) = DvDialog.Cell(timeArea.Left, timeArea.Width, 3, i, 1, g);
                labels[i] = SKRect.Create(x, y0, w, lh);
                ups[i].Bounds = SKRect.Create(x, y0 + lh + g, w, ch);
                valueBoxes[i] = SKRect.Create(x, y0 + lh + g * 2 + ch, w, ch);
                downs[i].Bounds = SKRect.Create(x, y0 + lh + g * 3 + ch * 2, w, ch);
            }
        }

        public override void Draw(SKCanvas canvas, DvTheme theme, float fontPx, SKColor back)
        {
            float s = scale;
            string family = Util.ToFontFamily(null);
            var text = Util.ToColor("text");
            if (!calBox.IsEmpty)
            {
                var fill = back.WithAlpha(255);   // 달력은 상자 없이 바탕 위에 그린다(DvCalendar 기본과 같게)
                view.Draw(canvas, theme, CalArea(), s, fontPx, family, DvFontStyle.Normal, fill, text, Util.ToColor("primary"),
                          d => d == date, pressing ? press : hover, pressing);
            }
            if (Mode == DvDateTimeMode.Date) return;
            foreach (var c in colons) Util.DrawText(canvas, ":", family, fontPx * 1.6F, DvFontStyle.Normal, c, Util.ToColor("subtext"), ContentAlignment.MiddleCenter, false);
            for (int i = 0; i < 3; i++)
            {
                if (!labels[i].IsEmpty) Util.DrawText(canvas, Units[i], family, fontPx, DvFontStyle.Normal, labels[i], Util.ToColor("subtext"), ContentAlignment.MiddleCenter, false);
                InputBox.Draw(canvas, valueBoxes[i], "surface.ev3", pressValue == i ? "primary" : "border", 1, theme.Corner, s);
                Util.DrawText(canvas, time[i].ToString("00"), family, fontPx * 1.6F, DvFontStyle.Normal, valueBoxes[i], text, ContentAlignment.MiddleCenter, false);
            }
        }

        public override void Down(Point p)
        {
            press = calBox.IsEmpty ? default : view.HitTest(CalArea(), p);
            pressing = press.Part != CalendarView.Part.None;
            pressValue = Mode == DvDateTimeMode.Date ? -1 : Array.FindIndex(valueBoxes, r => r.Contains(p.X, p.Y));
            Redraw();
        }

        public override void Move(Point p)
        {
            var h = calBox.IsEmpty ? default : view.HitTest(CalArea(), p);
            if (h != hover) { hover = h; Redraw(); }
        }

        public override void Up(Point p)
        {
            if (pressing)
            {
                pressing = false;
                var h = view.HitTest(CalArea(), p);
                if (h == press)
                {
                    if (h.Part == CalendarView.Part.Prev) view.Step(-1);
                    else if (h.Part == CalendarView.Part.Next) view.Step(+1);
                    else if (h.Part == CalendarView.Part.Day) { date = h.Day; if (h.Day.Month != view.Month || h.Day.Year != view.Year) view.Show(h.Day.Year, h.Day.Month); }
                }
                Redraw();
            }
            if (pressValue >= 0)
            {
                int i = pressValue; pressValue = -1; Redraw();
                if (valueBoxes[i].Contains(p.X, p.Y) && InputDialogs.Keypad.ShowKeypad<int>(Units[i], time[i], 0, Maxes[i]) is { } v) { time[i] = v; Redraw(); }
            }
        }

        public override void Leave() { if (hover != default) { hover = default; Redraw(); } }

        private SKRect CalArea() { var r = calBox; float k = CalPad * scale; r.Inflate(-k, -k); return r; }

        // ▲▼: 한 칸씩, 끝에서는 반대쪽 끝으로(윗자리로 넘기지 않는다)
        private void Spin(int i, int d)
        {
            time[i] = (time[i] + d + Maxes[i] + 1) % (Maxes[i] + 1);
            Redraw();
        }
    }
}
