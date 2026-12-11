using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Dialogs
{
    /// <summary>
    /// 날짜·시간 선택 다이얼로그. 위 달력(◀ ▶ 로 달 이동, 날짜를 눌러 고름), 아래 시·분·초(▲▼ 로 하나씩, 값을 누르면 키패드).
    /// 날짜만·시간만 고를 때는 다른 쪽이 없다(시간만이면 시·분·초를 세로 세 칸으로). 바꾸지 않는 부분은 처음 값 그대로 돌려준다.
    /// Enter = 확인, Esc·창 닫기 = 취소. 크기는 <see cref="DvDialog.DialogSize"/>(기본: 날짜+시간 340×500, 날짜 340×380, 시간 340×240).
    /// </summary>
    [DesignerCategory("Code")]
    public class DvDateTimePickerBox : DvDialog
    {
        #region Member Variables
        private const float Gap = 6, ButtonHeight = 40;   // 96 DPI 기준 px

        private readonly DialogButton ok, cancel;
        private readonly DateTimeContent content = new();
        #endregion

        #region Constructor
        /// <summary>다이얼로그를 만든다. 한 번 만들어 여러 번 띄워도 된다.</summary>
        public DvDateTimePickerBox()
        {
            ok = new(() => DialogResult = DialogResult.OK) { Text = "확인" };
            cancel = new(() => DialogResult = DialogResult.Cancel) { Text = "취소" };
            content.Invalidated += Invalidate;
        }
        #endregion

        #region Method
        /// <summary>날짜와 시각을 고른다.</summary>
        /// <param name="title">제목</param>
        /// <param name="value">처음 값. 비우면 지금</param>
        /// <returns>고른 값. 취소하면 null.</returns>
        public DateTime? ShowDateTimePicker(string title, DateTime? value = null) => Show(title, value, DvDateTimeMode.DateTime);

        /// <summary>날짜를 고른다. 돌려주는 값의 시각은 처음 값 그대로(비웠으면 0시).</summary>
        public DateTime? ShowDatePicker(string title, DateTime? value = null) => Show(title, value, DvDateTimeMode.Date);

        /// <summary>시각을 고른다. 돌려주는 값의 날짜는 처음 값 그대로(비웠으면 오늘).</summary>
        public DateTime? ShowTimePicker(string title, DateTime? value = null) => Show(title, value, DvDateTimeMode.Time);

        /// <summary><paramref name="mode"/> 에 맞는 것을 고른다(<see cref="DvDateTimePicker"/> 가 쓴다).</summary>
        public DateTime? Show(string title, DateTime? value, DvDateTimeMode mode)
        {
            var origin = value ?? (mode == DvDateTimeMode.Date ? DateTime.Today : DateTime.Now);
            content.Mode = mode;
            Text = title ?? "";
            TitleIcon = mode == DvDateTimeMode.Time ? "fa-clock" : "fa-calendar-days";
            content.Value = origin;

            Buttons.Clear();
            Buttons.AddRange([ok, cancel]);
            Buttons.AddRange(content.Buttons);   // 시·분·초 ▲▼(날짜만이면 없음)
            foreach (var b in content.Buttons) b.Color = BackgroundColor;   // ▲▼ 는 바탕과 같은 납작한 버튼(올리면 밝게)

            var size = mode switch { DvDateTimeMode.Date => new Size(340, 380), DvDateTimeMode.Time => new Size(340, 240), _ => new Size(340, 500) };
            if (ShowCentered(size) != DialogResult.OK) return null;
            return content.Value;
        }

        private protected override void LayoutContent(SKRect area)
        {
            float s = DpiScale, g = Gap * s, bh = ButtonHeight * s;
            float top = area.Bottom - bh;
            for (int i = 0; i < 2; i++)
            {
                var (x, w) = Cell(area.Left, area.Width, 2, i, 1, g);
                Buttons[i].Bounds = SKRect.Create(x, top, w, bh);   // 확인, 취소
            }
            content.Layout(new SKRect(area.Left, area.Top, area.Right, top - g * 2), s);
        }

        private protected override void DrawContent(SKCanvas canvas, DvTheme theme) => content.Draw(canvas, theme, FontPx, Util.ToColor(BackgroundColor));

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || Buttons.Any(b => b.Bounds.Contains(e.X, e.Y))) return;
            content.Down(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            content.Move(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left) content.Up(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); content.Leave(); }

        private protected override void OnEnterKey() => ok.Click();
        #endregion
    }
}
