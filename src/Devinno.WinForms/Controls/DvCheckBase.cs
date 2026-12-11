using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// <see cref="DvCheckBox"/>·<see cref="DvRadioBox"/> 의 공통 부분: 상자(표시)와 글자 배치, 마우스·키 상태, 포커스 링.
    /// 컨트롤 어디를 눌러도(왼쪽 클릭·Space) 동작한다. 마우스를 올리거나 누르면 명도를 바꾼다(DvButton 과 같은 규칙).
    /// </summary>
    [ToolboxItem(false), DefaultEvent(nameof(CheckedChanged)), DefaultProperty(nameof(Checked))]
    public abstract class DvCheckBase : DvControl
    {
        #region Properties
        /// <summary>켜짐 여부. 바뀌면 <see cref="CheckedChanged"/> 가 발생한다(코드로 바꿔도).</summary>
        [Category("Appearance"), Description("켜짐"), DefaultValue(false)]
        public bool Checked
        {
            get => isChecked;
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                Invalidate();
                OnCheckedChanged(EventArgs.Empty);
            }
        }

        /// <summary>꺼졌을 때 상자 테두리 색(색 문자열). 기본 subtext: 입력 경계라 border 보다 진하게(대비 3:1 이상).</summary>
        [Category("Appearance"), Description("상자 색"), DefaultValue("subtext")]
        public string? BoxColor
        {
            get => boxColor;
            set { value = Util.Normalize(value); if (boxColor != value) { boxColor = value; Invalidate(); } }
        }

        /// <summary>켜졌을 때 표시 색(색 문자열).</summary>
        [Category("Appearance"), Description("켜짐 색"), DefaultValue("primary")]
        public string? CheckColor
        {
            get => checkColor;
            set { value = Util.Normalize(value); if (checkColor != value) { checkColor = value; Invalidate(); } }
        }

        /// <summary>상자 크기(px, 96 DPI 기준).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Appearance"), Description("상자 크기"), DefaultValue(20)]
        public int BoxSize
        {
            get => boxSize;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
                if (boxSize != value) { boxSize = value; Invalidate(); }
            }
        }

        /// <summary>상자와 글자 묶음의 정렬.</summary>
        [Category("Appearance"), Description("정렬"), DefaultValue(ContentAlignment.MiddleLeft)]
        public ContentAlignment TextAlign
        {
            get => textAlign;
            set { if (textAlign != value) { textAlign = value; Invalidate(); } }
        }

        /// <summary>Tab 키로 포커스를 받을지.</summary>
        [DefaultValue(true)]
        public new bool TabStop { get => base.TabStop; set => base.TabStop = value; }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(100, 24);
        #endregion

        #region Event
        /// <summary><see cref="Checked"/> 가 바뀌면 발생한다.</summary>
        public event EventHandler? CheckedChanged;
        #endregion

        #region Member Variables
        private bool isChecked;
        private string? boxColor = "subtext", checkColor = "primary";
        private int boxSize = 20;
        private ContentAlignment textAlign = ContentAlignment.MiddleLeft;
        // hover: 마우스가 위에 있음. mouseDown: 왼쪽 버튼으로 누름(끌고 나가도 유지). mouseInside: 누른 채 아직 안. keyDown: Space 누름
        private bool hover, mouseDown, mouseInside, keyDown;
        #endregion

        #region Constructor
        /// <summary>DvCheckBase 를 만든다.</summary>
        protected DvCheckBase()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);   // 빠르게 두 번 눌러도 두 번 바뀐다
            TabStop = true;
        }
        #endregion

        #region Override
        /// <summary><see cref="CheckedChanged"/> 를 일으킨다.</summary>
        protected virtual void OnCheckedChanged(EventArgs e) => CheckedChanged?.Invoke(this, e);

        /// <inheritdoc/>
        protected override void OnClick(EventArgs e)
        {
            if (e is not MouseEventArgs m || m.Button == MouseButtons.Left) Toggle();   // 마우스면 왼쪽만(Space 는 EventArgs.Empty)
            base.OnClick(e);
        }

        /// <inheritdoc/>
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        /// <inheritdoc/>
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { mouseDown = mouseInside = true; Invalidate(); }
            base.OnMouseDown(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (mouseDown)
            {
                bool inside = ClientRectangle.Contains(e.Location);
                if (inside != mouseInside) { mouseInside = inside; Invalidate(); }
            }
            base.OnMouseMove(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && mouseDown) { mouseDown = mouseInside = false; Invalidate(); }
            base.OnMouseUp(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (mouseDown && !Capture) { mouseDown = mouseInside = false; Invalidate(); }   // 다른 창이 마우스를 가져감
            base.OnMouseCaptureChanged(e);
        }

        /// <inheritdoc/>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space && !keyDown) { keyDown = true; Invalidate(); }
            base.OnKeyDown(e);
        }

        /// <inheritdoc/>
        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space && keyDown) { keyDown = false; Invalidate(); OnClick(EventArgs.Empty); }
            base.OnKeyUp(e);
        }

        /// <inheritdoc/>
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }

        /// <inheritdoc/>
        protected override void OnLostFocus(EventArgs e) { keyDown = false; Invalidate(); base.OnLostFocus(e); }

        /// <inheritdoc/>
        protected override void OnEnabledChanged(EventArgs e) { ResetState(); base.OnEnabledChanged(e); }

        /// <inheritdoc/>
        protected override void OnVisibleChanged(EventArgs e) { ResetState(); base.OnVisibleChanged(e); }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            float s = DpiScale, px = FontPx, box = boxSize * s;
            var pad = Padding;
            var rt = new SKRect(pad.Left, pad.Top, Width - pad.Right, Height - pad.Bottom);
            string family = Util.ToFontFamily(FontName);
            var text = Text;
            bool hasText = !string.IsNullOrEmpty(text);
            var (rtBox, rtText, textSize) = Util.MarkTextLayout(text, family, px, FontStyle, box, rt, textAlign);

            bool pressed = (mouseDown && mouseInside) || keyDown;
            float shift = theme.Hot(pressed, hover);
            SKColor Shift(SKColor c) => shift != 0 && c.Alpha > 0 ? Oklab.ShiftLightness(c, shift) : c;
            DrawMark(canvas, theme, rtBox, isChecked, Shift(Util.ToColor(boxColor)), Shift(Util.ToColor(checkColor)));

            if (hasText) Util.DrawText(canvas, text, family, px, FontStyle, rtText, Util.ToColor(TextColor), ContentAlignment.TopLeft, true);

            if (Focused && ShowFocusCues)   // 키보드로 옮겼을 때만. 글자 둘레(상자 바깥은 자리가 없다, Windows 체크박스와 같은 자리), 글자가 없으면 컨트롤 둘레
            {
                float fw = 2 * s, corner = theme.CornerSmall * s;
                var all = SKRect.Create(Width, Height); all.Inflate(-fw / 2F, -fw / 2F);
                var r = all;
                if (hasText)
                {
                    r = SKRect.Create(rtText.Left, rtText.Top, Math.Min(textSize.Width, rtText.Width), Math.Min(textSize.Height, rtText.Height));
                    r.Inflate(3 * s, 2 * s);   // 상자와는 간격(글자 크기 절반)에서 띄운다
                    r.Intersect(all);
                }
                using var p = new SKPaint { Color = Util.ToColor(TextColor), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = fw };
                canvas.DrawRoundRect(r, corner, corner, p);
            }
        }
        #endregion

        #region Method
        /// <summary>눌렀을 때 할 일(체크박스는 뒤집기, 라디오는 켜기).</summary>
        private protected abstract void Toggle();

        /// <summary>상자와 표시를 그린다. 색은 마우스 상태로 밝기를 바꾼 것.</summary>
        private protected abstract void DrawMark(SKCanvas canvas, DvTheme theme, SKRect box, bool isChecked, SKColor boxColor, SKColor checkColor);

        private void ResetState()
        {
            hover = mouseDown = mouseInside = keyDown = false;
            Invalidate();
        }
        #endregion
    }
}
