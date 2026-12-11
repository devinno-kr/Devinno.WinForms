using System.ComponentModel;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 콤보 상자: 고른 항목을 보이고, 누르면 아래(자리가 모자라면 위)에 목록을 펼친다. 목록에서 누르면 고르고 닫힌다.
    /// 목록 밖을 누르거나, 폼이 비활성화·이동되거나, Esc 를 누르면 그냥 닫힌다. ↑/↓ 는 이전/다음 항목을 고른다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(SelectedIndexChanged)), DefaultProperty(nameof(Items))]
    public class DvComboBox : DvControl
    {
        #region Properties
        /// <summary>항목. 코드로 바꿨으면 <see cref="Control.Invalidate()"/> 를 부른다.</summary>
        [Category("Behavior"), Description("항목"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvListItem> Items
        {
            get => items;
            set { items = value ?? []; Invalidate(); }
        }

        /// <summary>고른 항목의 위치. 없으면 -1.</summary>
        /// <exception cref="ArgumentOutOfRangeException">-1 ~ Items.Count-1 밖이거나 null 항목일 때.</exception>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectedIndex
        {
            get => selectedIndex >= 0 && selectedIndex < items.Count && items[selectedIndex] != null ? selectedIndex : -1;
            set
            {
                if (value != -1 && (value < 0 || value >= items.Count || items[value] is null))
                    throw new ArgumentOutOfRangeException(nameof(value), value, "Items 범위 밖이거나 빈(null) 항목입니다.");
                if (selectedIndex == value) return;
                selectedIndex = value;
                if (popup?.Controls[0] is DvListBox l) { l.SelectedIndex = value; if (value >= 0) l.ScrollToItem(value); }
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>고른 항목. 없으면 null.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DvListItem? SelectedItem => SelectedIndex >= 0 ? items[SelectedIndex] : null;

        /// <summary>목록이 펼쳐져 있는지. 넣으면 펼치거나 닫는다(항목이 없거나 폼에 없으면 펼치지 않는다).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool DroppedDown
        {
            get => popup != null;
            set { if (value) Open(); else CloseList(); }
        }

        /// <summary>펼친 목록에 한 번에 보이는 최대 행 수. 넘치면 목록이 스크롤된다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">1 보다 작을 때.</exception>
        [Category("Behavior"), Description("펼친 목록에 보이는 최대 행 수"), DefaultValue(8)]
        public int MaximumViewCount
        {
            get => maximumViewCount;
            set { if (value < 1) throw new ArgumentOutOfRangeException(nameof(value), value, "1 이상이어야 합니다."); maximumViewCount = value; }
        }

        /// <summary>펼친 목록의 행 높이(px, 96 DPI 기준).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하이거나 유한하지 않을 때.</exception>
        [Category("Appearance"), Description("펼친 목록의 행 높이"), DefaultValue(30F)]
        public float ItemHeight
        {
            get => itemHeight;
            set { if (!(value > 0) || !float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "0 보다 큰 유한한 값이어야 합니다."); itemHeight = value; }
        }

        /// <summary>상자·목록 색(색 문자열).</summary>
        [Category("Appearance"), Description("상자·목록 색"), DefaultValue("surface.ev3")]
        public string? BoxColor
        {
            get => boxColor;
            set { value = Util.Normalize(value); if (boxColor != value) { boxColor = value; Invalidate(); } }
        }

        /// <summary>목록에서 고른 항목 색(색 문자열).</summary>
        [Category("Appearance"), Description("목록에서 고른 항목 색"), DefaultValue("surface.ev7")]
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
        protected override Size DefaultSize => new(160, 32);
        #endregion

        #region Event
        /// <summary>고른 항목이 바뀌었을 때(목록·키·코드 모두).</summary>
        public event EventHandler? SelectedIndexChanged;
        #endregion

        #region Member Variables
        private const float Pad = 10, Gap = 2;   // 96 DPI 기준 px

        private List<DvListItem> items = [];
        private int selectedIndex = -1, maximumViewCount = 8;
        private float itemHeight = 30, borderWidth = 1;
        private string? boxColor = "surface.ev3", selectedColor = "surface.ev7", borderColor = "border.op8";
        private bool hot, down;
        private DropDownWindow? popup;   // 내용 = 목록(DvListBox) 하나
        #endregion

        #region Constructor
        /// <summary>DvComboBox 를 만든다.</summary>
        public DvComboBox()
        {
            SetStyle(ControlStyles.Selectable, true);   // ↑/↓·Esc 를 받으려고
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            var box = SKRect.Create(Width, Height);
            var fill = Util.ToColor(boxColor);
            (SKRect, SKColor)[] parts = (hot || down) && fill.Alpha > 0 ? [(box, Oklab.ShiftLightness(fill, theme.HotList(down)))] : [];
            InputBox.Draw(canvas, box, boxColor, borderColor, borderWidth, theme.Corner, DpiScale, parts);

            float pad = Pad * DpiScale, btn = Math.Min(Height, Width);
            var chev = new SKRect(Width - btn, 0, Width, Height);
            Util.DrawIcon(canvas, DroppedDown ? "fa-chevron-up" : "fa-chevron-down", FontPx * 0.7F, chev, Util.ToColor("subtext"));
            if (SelectedItem is { } it)
                Util.DrawTextIcon(canvas, it.Text, Util.ToFontFamily(FontName), FontPx, FontStyle, it.IconString, FontPx, DvIconPosition.Left, FontPx / 2,
                                  new SKRect(pad, 0, chev.Left, Height), Util.ToColor(TextColor), ContentAlignment.MiddleLeft, false);
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (CanFocus) Focus();
            down = true; Invalidate();
            if (DesignMode) return;
            if (DroppedDown) CloseList(); else Open();
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (down) { down = false; Invalidate(); }
        }

        /// <inheritdoc/>
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hot = true; Invalidate(); }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hot = false; Invalidate(); }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (down) { down = false; Invalidate(); } }

        /// <inheritdoc/>
        protected override bool IsInputKey(Keys keyData)
            => keyData is Keys.Up or Keys.Down || (DroppedDown && keyData is Keys.Escape or Keys.Enter) || base.IsInputKey(keyData);

        /// <inheritdoc/>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.KeyCode)
            {
                case Keys.Up: Step(-1); e.Handled = true; break;
                case Keys.Down: Step(+1); e.Handled = true; break;
                case Keys.Escape or Keys.Enter when DroppedDown: CloseList(); e.Handled = true; break;
            }
        }

        /// <inheritdoc/>
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); CloseList(); }

        /// <inheritdoc/>
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); if (!Visible) CloseList(); }

        /// <inheritdoc/>
        protected override void OnParentChanged(EventArgs e) { base.OnParentChanged(e); CloseList(); }

        /// <inheritdoc/>
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); if (!Enabled) CloseList(); }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing) CloseList();
            base.Dispose(disposing);
        }
        #endregion

        #region Method
        // 이전/다음 null 아닌 항목으로
        private void Step(int dir)
        {
            for (int i = SelectedIndex + dir; i >= 0 && i < items.Count; i += dir)
                if (items[i] != null) { SelectedIndex = i; return; }
        }

        private void Open()
        {
            if (popup != null || !IsHandleCreated || FindForm() is not { } owner) return;
            int n = Math.Min(items.Count(i => i != null), maximumViewCount);
            if (n == 0) return;

            float s = DpiScale;
            int bw = (int)MathF.Ceiling(borderWidth * s);
            int h = n * (int)Math.Max(1, MathF.Round(itemHeight * s)) + bw * 2;
            var anchor = RectangleToScreen(ClientRectangle);
            var bounds = Place(anchor, new Size(Width, h), (int)MathF.Round(Gap * s), Screen.FromRectangle(anchor).WorkingArea);

            var list = new DvListBox
            {
                Dock = DockStyle.Fill,
                Items = items,
                ItemHeight = itemHeight,
                BoxColor = boxColor, SelectedColor = selectedColor, BorderColor = borderColor, BorderWidth = borderWidth,
                TextColor = TextColor, FontName = FontName, FontSize = FontSize, FontStyle = FontStyle,
            };
            popup = new DropDownWindow(owner, bounds, list, Util.ToColor(boxColor), this);
            if (SelectedIndex >= 0) { list.SelectedIndex = SelectedIndex; list.ScrollToItem(SelectedIndex); }   // 창에 넣어 크기가 정해진 뒤
            list.ItemClicked += (_, e) => { SelectedIndex = e.Index; CloseList(); };
            popup.FormClosed += (_, _) => { popup = null; if (!IsDisposed) Invalidate(); };
            popup.Show(owner);
            Invalidate();
        }

        private void CloseList() => popup?.Close();

        // 목록 창 자리 = DropDownWindow.Place
        internal static Rectangle Place(Rectangle anchor, Size size, int gap, Rectangle work) => DropDownWindow.Place(anchor, size, gap, work);
        #endregion
    }
}
