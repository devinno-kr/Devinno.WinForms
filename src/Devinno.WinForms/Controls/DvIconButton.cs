using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 상자 없이 아이콘이 곧 버튼인 컨트롤. 아이콘은 컨트롤 크기에 맞춰 그리고, <see cref="Control.Text"/> 가 있으면 아이콘 옆이나 아래에 글자를 둔다.
    /// 마우스를 올리거나 누르면 명도를 바꾸고(DvButton 과 같은 규칙) 누르면 1px 내린다. 클릭은 표준 <see cref="Control.Click"/>(Tab 으로 포커스, Space 로 누름).
    /// </summary>
    /// <remarks>
    /// 아이콘 크기(<see cref="IconSize"/> 를 비웠을 때): 글자가 없으면 안쪽(Padding 제외)의 짧은 변, 글자가 아래면 높이 − 글자 높이 − 간격(너비를 넘지 않게), 글자가 옆이면 높이.
    /// </remarks>
    [ToolboxItem(true)]
    public class DvIconButton : DvControl
    {
        #region Properties
        /// <summary>아이콘(아이콘 문자열, 예: fa-power-off). 비우거나 찾을 수 없으면 글자만.</summary>
        [Category("Appearance"), Description("아이콘"), DefaultValue(null)]
        public string? Icon
        {
            get => icon;
            set { value = Util.Normalize(value); if (icon != value) { icon = value; Invalidate(); } }
        }

        /// <summary>글자가 있을 때 아이콘 위치(왼쪽 아이콘·오른쪽 글자, 또는 위 아이콘·아래 글자).</summary>
        [Category("Appearance"), Description("아이콘 위치"), DefaultValue(DvIconPosition.Left)]
        public DvIconPosition IconPosition
        {
            get => iconPosition;
            set { if (iconPosition != value) { iconPosition = value; Invalidate(); } }
        }

        /// <summary>아이콘 크기(px, 96 DPI 기준). 비우면 컨트롤 크기에 맞춘다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Appearance"), Description("아이콘 크기(비우면 컨트롤에 맞춤)"), DefaultValue(null)]
        public int? IconSize
        {
            get => iconSize;
            set
            {
                if (value is { } v) ArgumentOutOfRangeException.ThrowIfNegativeOrZero(v);
                if (iconSize != value) { iconSize = value; Invalidate(); }
            }
        }

        /// <summary>Tab 키로 포커스를 받을지.</summary>
        [DefaultValue(true)]
        public new bool TabStop { get => base.TabStop; set => base.TabStop = value; }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(40, 40);
        #endregion

        #region Member Variables
        private string? icon;
        private DvIconPosition iconPosition;
        private int? iconSize;
        // hover: 마우스가 위에 있음. mouseDown: 왼쪽 버튼으로 누름(끌고 나가도 유지). mouseInside: 누른 채 아직 안. keyDown: Space 누름
        private bool hover, mouseDown, mouseInside, keyDown;
        #endregion

        #region Constructor
        /// <summary>DvIconButton 을 만든다.</summary>
        public DvIconButton()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);   // 빠르게 두 번 눌러도 Click 두 번
            TabStop = true;
        }
        #endregion

        #region Override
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
            DrawBehind(canvas, theme, hover);

            bool pressed = (mouseDown && mouseInside) || keyDown;
            float shift = theme.Hot(pressed, hover);
            var c = ContentColor();
            if (shift != 0 && c.Alpha > 0) c = Oklab.ShiftLightness(c, shift);

            var pad = Padding;
            var rt = new SKRect(pad.Left, pad.Top, Width - pad.Right, Height - pad.Bottom);
            string family = Util.ToFontFamily(FontName);
            float px = FontPx, gap = Util.DefaultIconGap(px);
            var text = Text;
            float size;
            if (iconSize is { } fixedSize) size = fixedSize * DpiScale;
            else
            {
                if (string.IsNullOrEmpty(text)) size = Math.Min(rt.Width, rt.Height);
                else if (iconPosition == DvIconPosition.Top) size = Math.Min(rt.Height - Util.MeasureText(text, family, px, FontStyle).Height - gap, rt.Width);
                else size = rt.Height;
                size -= 2 * DpiScale;   // 가장자리에 붙지 않게, 눌렀을 때 1px 내려갈 자리
            }
            if (pressed) rt.Offset(0, DpiScale);
            Util.DrawTextIcon(canvas, text, family, px, FontStyle, icon, Math.Max(0, size), iconPosition, gap, rt, c, ContentAlignment.MiddleCenter, false);

            if (Focused && ShowFocusCues)   // 키보드로 옮겼을 때만
            {
                float fw = 2 * DpiScale, corner = theme.CornerSmall * DpiScale;
                var r = SKRect.Create(Width, Height); r.Inflate(-fw / 2F, -fw / 2F);
                using var p = new SKPaint { Color = theme.Primary, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = fw };
                canvas.DrawRoundRect(r, corner, corner, p);
            }
        }
        #endregion

        #region Method
        /// <summary>아이콘·글자 색(마우스 상태로 밝기를 바꾸기 전). 기본은 <see cref="DvControl.TextColor"/>.</summary>
        protected virtual SKColor ContentColor() => Util.ToColor(TextColor);

        /// <summary>바탕 위, 아이콘·글자 아래에 그린다(DvNavItem 의 선택 표시).</summary>
        private protected virtual void DrawBehind(SKCanvas canvas, DvTheme theme, bool hover) { }

        private void ResetState()
        {
            hover = mouseDown = mouseInside = keyDown = false;
            Invalidate();
        }
        #endregion
    }
}
