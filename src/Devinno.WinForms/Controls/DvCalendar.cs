using System.ComponentModel;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 달력: 한 달을 7×6 칸으로 보이고, 날짜를 누르면 <see cref="SelectionMode"/> 대로 고른다. 머리의 ◀ ▶ 로 달을 옮긴다.
    /// 다른 달 날짜(흐리게)를 누르면 그 달로 옮기고 고른다. 오늘은 테두리로, 일요일·토요일은 색으로 구분한다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(SelectedChanged))]
    public class DvCalendar : DvControl
    {
        #region Properties
        /// <summary>고르는 방식. 바꾸면 맞지 않는 선택은 푼다(Single 이면 가장 이른 날만 남긴다).</summary>
        [Category("Behavior"), Description("고르는 방식"), DefaultValue(DvSelectionMode.Single)]
        public DvSelectionMode SelectionMode
        {
            get => selectionMode;
            set
            {
                if (selectionMode == value) return;
                selectionMode = value;
                SetSelection(value switch { DvSelectionMode.None => [], DvSelectionMode.Single => SelectedDays.Take(1).ToList(), _ => SelectedDays.ToList() });
            }
        }

        /// <summary>고른 날(날짜만, 이른 순).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<DateTime> SelectedDays => [.. selected.Order()];

        /// <summary>고른 가장 이른 날. 없으면 null. 넣으면 그 날 하나만 고르고 그 달을 보인다(null = 모두 풂). 시각은 버린다.</summary>
        /// <exception cref="InvalidOperationException">SelectionMode 가 None 인데 고르려 할 때.</exception>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DateTime? SelectedDate
        {
            get => selected.Count > 0 ? selected.Min() : null;
            set
            {
                if (value is not { } d) { SetSelection([]); return; }
                CheckSelectable();
                view.Show(d.Year, d.Month);
                SetSelection([d.Date]);
            }
        }

        /// <summary>보이는 해(1 ~ 9999).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int CurrentYear
        {
            get => view.Year;
            set { view.Show(value, view.Month); Invalidate(); }
        }

        /// <summary>보이는 달(1 ~ 12).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int CurrentMonth
        {
            get => view.Month;
            set { view.Show(view.Year, value); Invalidate(); }
        }

        /// <summary>상자(바탕·테두리)를 그릴지. 기본 false(부모 위에 날짜만 그린다).</summary>
        [Category("Appearance"), Description("상자 그리기"), DefaultValue(false)]
        public bool BoxDraw
        {
            get => boxDraw;
            set { if (boxDraw != value) { boxDraw = value; Invalidate(); } }
        }

        /// <summary>상자 색(색 문자열). <see cref="BoxDraw"/> 가 켜져 있을 때 쓴다.</summary>
        [Category("Appearance"), Description("상자 색"), DefaultValue("surface.ev3")]
        public string? BoxColor
        {
            get => boxColor;
            set { value = Util.Normalize(value); if (boxColor != value) { boxColor = value; Invalidate(); } }
        }

        /// <summary>고른 날 색(색 문자열). 글자는 흰색.</summary>
        [Category("Appearance"), Description("고른 날 색"), DefaultValue("primary")]
        public string? SelectedColor
        {
            get => selectedColor;
            set { value = Util.Normalize(value); if (selectedColor != value) { selectedColor = value; Invalidate(); } }
        }

        /// <summary>테두리 색(색 문자열).</summary>
        [Category("Appearance"), Description("테두리 색"), DefaultValue("border.op8")]
        public string? BorderColor
        {
            get => borderColor;
            set { value = Util.Normalize(value); if (borderColor != value) { borderColor = value; Invalidate(); } }
        }

        /// <summary>테두리 두께(px, 96 DPI 기준). 0 이면 테두리 없음.</summary>
        /// <exception cref="ArgumentOutOfRangeException">음수이거나 유한하지 않을 때.</exception>
        [Category("Appearance"), Description("테두리 두께"), DefaultValue(1F)]
        public float BorderWidth
        {
            get => borderWidth;
            set { if (!(value >= 0) || !float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "0 이상의 유한한 값이어야 합니다."); if (borderWidth != value) { borderWidth = value; Invalidate(); } }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(280, 260);
        #endregion

        #region Event
        /// <summary>고른 날이 바뀌었을 때(누름·코드 모두).</summary>
        public event EventHandler? SelectedChanged;
        #endregion

        #region Member Variables
        private const float Pad = 6;   // 96 DPI 기준 px
        private readonly CalendarView view = new();
        private readonly HashSet<DateTime> selected = [];
        private DvSelectionMode selectionMode = DvSelectionMode.Single;
        private string? boxColor = "surface.ev3", selectedColor = "primary", borderColor = "border.op8";
        private float borderWidth = 1;
        private CalendarView.Hit hover, press;
        private bool pressing, boxDraw;
        private int downClicks;
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);
            // 상자가 없으면 눌림·올림 표시를 보이는 바탕(몸체 색, 없으면 부모 색)에서 밝힌다
            var fill = boxDraw ? InputBox.Draw(canvas, SKRect.Create(Width, Height), boxColor, borderColor, borderWidth, theme.Corner, DpiScale)
                     : back.Alpha > 0 ? back : new SKColor(BackColor.R, BackColor.G, BackColor.B);
            var hot = pressing ? press : hover;
            view.Draw(canvas, theme, Area(), DpiScale, FontPx, Util.ToFontFamily(FontName), FontStyle, fill, Util.ToColor(TextColor), Util.ToColor(selectedColor),
                      selected.Contains, hot, pressing);
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            press = view.HitTest(Area(), e.Location);
            pressing = press.Part != CalendarView.Part.None;
            downClicks = e.Clicks;
            Invalidate();
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var h = view.HitTest(Area(), e.Location);
            if (h != hover) { hover = h; Invalidate(); }
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !pressing) return;
            pressing = false;
            var h = view.HitTest(Area(), e.Location);
            if (h == press)
            {
                switch (h.Part)
                {
                    case CalendarView.Part.Prev: view.Step(-1); break;   // 빠르게 두 번 누르면 두 달
                    case CalendarView.Part.Next: view.Step(+1); break;
                    case CalendarView.Part.Day when downClicks == 1:     // 더블클릭의 두 번째 누름은 고르기가 아니다
                        if (h.Day.Month != view.Month || h.Day.Year != view.Year) view.Show(h.Day.Year, h.Day.Month);
                        Pick(h.Day);
                        break;
                }
            }
            hover = view.HitTest(Area(), e.Location);
            Invalidate();
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = default; Invalidate(); }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (pressing && !Capture) { pressing = false; Invalidate(); } }
        #endregion

        #region Method
        /// <summary>날을 고르거나 푼다(시각은 버린다). Single 이면 고를 때 다른 날은 풀린다. 보이는 달은 그대로.</summary>
        /// <exception cref="InvalidOperationException">SelectionMode 가 None 인데 고르려 할 때.</exception>
        public void SetSelected(DateTime day, bool value)
        {
            day = day.Date;
            var next = selected.ToList();
            if (!value) next.Remove(day);
            else
            {
                CheckSelectable();
                if (selectionMode == DvSelectionMode.Single) next = [day];
                else if (!next.Contains(day)) next.Add(day);
            }
            SetSelection(next);
        }

        private SKRect Area()
        {
            var r = SKRect.Create(Width, Height);
            float k = ((boxDraw ? borderWidth : 0) + Pad) * DpiScale;
            r.Inflate(-k, -k);
            return r;
        }

        private void Pick(DateTime d)
        {
            switch (selectionMode)
            {
                case DvSelectionMode.Single: SetSelection([d]); break;
                case DvSelectionMode.Multi:
                    var next = selected.ToList();
                    if (!next.Remove(d)) next.Add(d);
                    SetSelection(next);
                    break;
            }
        }

        private void CheckSelectable()
        {
            if (selectionMode == DvSelectionMode.None) throw new InvalidOperationException("SelectionMode 가 None 이면 고를 수 없습니다.");
        }

        private void SetSelection(List<DateTime> next)
        {
            var before = SelectedDays;
            selected.Clear();
            foreach (var d in next) selected.Add(d.Date);
            Invalidate();
            if (!before.SequenceEqual(SelectedDays)) SelectedChanged?.Invoke(this, EventArgs.Empty);
        }
        #endregion
    }
}
