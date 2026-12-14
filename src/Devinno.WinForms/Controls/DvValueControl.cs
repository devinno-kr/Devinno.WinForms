using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 값 라벨·값 입력의 바탕: 제목 [값 단위] [버튼].
    /// <list type="bullet">
    /// <item>제목은 상자 밖 왼쪽에 글자만(보조 글자색 subtext). 비우면 상자가 왼쪽 끝부터.
    /// <see cref="TitlePosition"/> 이 Border 면 상자 위 테두리에 걸쳐 쓰고, 값 입력은 편집 중에 테두리·제목이 primary 색이 된다.</item>
    /// <item>상자(<see cref="BoxColor"/>) 안에 값(<see cref="ValueAlign"/>, 기본 오른쪽 정렬), 단위는 오른쪽 끝에 보조 글자색으로.</item>
    /// <item>버튼(<see cref="ButtonIcon"/>)은 상자 오른쪽 옆에 따로. 비우면 없다.</item>
    /// </list>
    /// </summary>
    [ToolboxItem(false), DefaultEvent(nameof(ButtonClicked))]
    public abstract class DvValueControl : DvControl
    {
        #region Properties
        /// <summary>제목(상자 왼쪽 바깥). 비우면 제목 자리가 없다.</summary>
        [Category("Appearance"), Description("제목"), DefaultValue(null)]
        public string? Title
        {
            get => title;
            set { value = Util.Normalize(value); if (title != value) { title = value; Invalidate(); } }
        }

        /// <summary>
        /// 제목 글자 크기(<see cref="DvControl.FontSize"/> 와 같은 형식: md, 12pt, 12px …). 비우면 자동:
        /// Left 는 <see cref="DvControl.FontSize"/> 그대로, Border 는 그 0.85 배.
        /// </summary>
        /// <exception cref="ArgumentException">형식이 맞지 않거나 0 이하일 때.</exception>
        [Category("Appearance"), Description("제목 글자 크기(비우면 자동)")]
        [TypeConverter(typeof(FontSizeConverter)), DefaultValue(null)]
        public string? TitleFontSize
        {
            get => titleFontSize;
            set
            {
                value = Util.Normalize(value);
                if (value != null && !Util.TryParseFontSize(value, out _))
                    throw new ArgumentException($"글자 크기 형식이 아닙니다: \"{value}\" (예: md, 12pt, 12px)", nameof(value));
                if (titleFontSize != value) { titleFontSize = value; Invalidate(); }
            }
        }

        /// <summary>제목 가로 정렬(제목 자리 안에서). <see cref="TitlePosition"/> 이 Left 일 때만 쓴다(Border 는 늘 왼쪽).</summary>
        [Category("Appearance"), Description("제목 정렬"), DefaultValue(HorizontalAlignment.Left)]
        public HorizontalAlignment TitleAlign
        {
            get => titleAlign;
            set { if (titleAlign != value) { titleAlign = value; Invalidate(); } }
        }

        /// <summary>값 가로 정렬. 단위는 늘 상자 오른쪽 끝(오른쪽 정렬이면 값 바로 뒤).</summary>
        [Category("Appearance"), Description("값 정렬"), DefaultValue(HorizontalAlignment.Right)]
        public HorizontalAlignment ValueAlign
        {
            get => valueAlign;
            set { if (valueAlign != value) { valueAlign = value; Invalidate(); } }
        }

        /// <summary>제목 위치: 상자 왼쪽 바깥(Left) 또는 상자 위 테두리(Border).</summary>
        [Category("Appearance"), Description("제목 위치"), DefaultValue(DvTitlePosition.Left)]
        public DvTitlePosition TitlePosition
        {
            get => titlePosition;
            set { if (titlePosition != value) { titlePosition = value; Invalidate(); } }
        }

        /// <summary>제목 자리 너비(px, 96 DPI 기준, <see cref="TitlePosition"/> 이 Left 일 때). 상자는 이만큼 오른쪽에서 시작한다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("제목 자리 너비"), DefaultValue(70F)]
        public float TitleWidth
        {
            get => titleWidth;
            set { ArgumentOutOfRangeException.ThrowIfNegative(value); if (titleWidth != value) { titleWidth = value; Invalidate(); } }
        }

        /// <summary>단위(값 바로 뒤, 보조 글자색). 비우면 없다.</summary>
        [Category("Appearance"), Description("단위"), DefaultValue(null)]
        public string? Unit
        {
            get => unit;
            set { value = Util.Normalize(value); if (unit != value) { unit = value; Invalidate(); } }
        }

        /// <summary>버튼 아이콘(상자 오른쪽 옆, 예: fa-magnifying-glass). 비우면 버튼이 없다. 누르면 <see cref="ButtonClicked"/>.</summary>
        [Category("Appearance"), Description("버튼 아이콘"), DefaultValue(null)]
        public string? ButtonIcon
        {
            get => buttonIcon;
            set { value = Util.Normalize(value); if (buttonIcon != value) { buttonIcon = value; Invalidate(); } }
        }

        /// <summary>버튼 너비(px, 96 DPI 기준).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("버튼 너비"), DefaultValue(36F)]
        public float ButtonWidth
        {
            get => buttonWidth;
            set { ArgumentOutOfRangeException.ThrowIfNegative(value); if (buttonWidth != value) { buttonWidth = value; Invalidate(); } }
        }

        /// <summary>버튼 색(색 문자열).</summary>
        [Category("Appearance"), Description("버튼 색"), DefaultValue("surface.br9")]
        public string? ButtonColor
        {
            get => buttonColor;
            set { value = Util.Normalize(value); if (buttonColor != value) { buttonColor = value; Invalidate(); } }
        }

        /// <summary>상자 색(색 문자열). 값 입력 칸 배경도 이 색이다.</summary>
        [Category("Appearance"), Description("상자 색"), DefaultValue("surface.ev3")]
        public string? BoxColor
        {
            get => boxColor;
            set { value = Util.Normalize(value); if (boxColor != value) { boxColor = value; Invalidate(); } }
        }

        /// <summary>테두리 색(색 문자열). 상자와 버튼에 쓴다.</summary>
        [Category("Appearance"), Description("테두리 색"), DefaultValue("border.op8")]
        public string? BorderColor
        {
            get => borderColor;
            set { value = Util.Normalize(value); if (borderColor != value) { borderColor = value; Invalidate(); } }
        }

        /// <summary>테두리 두께(px, 96 DPI 기준). 0 이면 없음.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("테두리 두께(0 이면 없음)"), DefaultValue(1F)]
        public float BorderWidth
        {
            get => borderWidth;
            set { ArgumentOutOfRangeException.ThrowIfNegative(value); if (borderWidth != value) { borderWidth = value; Invalidate(); } }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(200, 32);

        /// <summary>값 칸에 쓸 글자.</summary>
        private protected abstract string ValueText { get; }

        /// <summary>값을 받는 글자 칸(값 입력만). null 이면 값을 보여 주기만 한다.</summary>
        private protected InputEditor? Editor { get; init; }
        #endregion

        #region Event
        /// <summary>버튼(<see cref="ButtonIcon"/>)을 눌렀다 뗐을 때.</summary>
        public event EventHandler? ButtonClicked;
        #endregion

        #region Member Variables
        private const float TextPad = 12, UnitGap = 6, ButtonGap = 6, UnitScale = 0.9F, TitleScale = 0.85F, NotchPad = 4, TitleGap = 8;
        private DvTitlePosition titlePosition = DvTitlePosition.Left;
        private string? titleFontSize;
        private HorizontalAlignment valueAlign = HorizontalAlignment.Right, titleAlign = HorizontalAlignment.Left;
        private string? title, unit, buttonIcon, buttonColor = "surface.br9", boxColor = "surface.ev3", borderColor = "border.op8";
        private float titleWidth = 70, buttonWidth = 36, borderWidth = 1;
        private bool hover, down, downInside;
        #endregion

        #region Constructor
        /// <summary>파생 클래스에서 부른다.</summary>
        protected DvValueControl() { }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Areas().Button.Contains(e.X, e.Y)) { down = downInside = true; Invalidate(); }
            base.OnMouseDown(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool inside = Areas().Button.Contains(e.X, e.Y);
            if (down) { if (inside != downInside) { downInside = inside; Invalidate(); } }
            else if (inside != hover) { hover = inside; Invalidate(); }
            base.OnMouseMove(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                var a = Areas();
                if (down)
                {
                    down = downInside = false;
                    Invalidate();
                    if (a.Button.Contains(e.X, e.Y)) { Editor?.Commit(); ButtonClicked?.Invoke(this, EventArgs.Empty); }   // 버튼을 눌러도 포커스는 글자 칸에 남으므로 치던 값을 먼저 반영
                }
                else if (a.Box.Contains(e.X, e.Y)) OnBoxClick();
            }
            base.OnMouseUp(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e) { if (hover) { hover = false; Invalidate(); } base.OnMouseLeave(e); }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (down && !Capture) { down = downInside = false; Invalidate(); }   // 다른 창이 마우스를 가져감
            base.OnMouseCaptureChanged(e);
        }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            float s = DpiScale, px = FontPx;
            var (rtTitle, rtBox, rtButton) = Areas();
            string family = Util.ToFontFamily(FontName);
            var sub = Util.ToColor("subtext");
            var fore = Util.ToColor(TextColor);
            bool onBorder = titlePosition == DvTitlePosition.Border;
            string? lineColor = onBorder && Editor is { Focused: true } ? "primary" : borderColor;   // 편집 중 표시(Border 일 때)

            if (rtButton.Width > 0)
            {
                bool pressed = down && downInside;
                float shift = theme.Hot(pressed, hover && !down);
                var bc = Util.ToColor(buttonColor);
                if (shift != 0 && bc.Alpha > 0) bc = Oklab.ShiftLightness(bc, shift);
                var rb = rtButton; if (pressed) rb.Top += s;   // 누르면 몸체째 내려간다(아랫변은 컨트롤 끝이라 윗변만 1px 내린다. DvButton 그림자 끔과 같음)
                InputBox.Draw(canvas, rb, buttonColor, borderColor, borderWidth, theme.Corner, s, (rb, bc));   // 몸체 전체를 칸 하나로(밝기만 바꿔 칠함)
                Util.DrawIcon(canvas, buttonIcon, px, rb, fore);
            }

            SKColor back = default;
            if (rtBox.Width > 0)
            {
                canvas.Save();
                if (onBorder && rtTitle.Width > 0)   // 제목 자리만큼 위 테두리를 끊는다(상자 안쪽은 테두리 아래부터라 겹치지 않음)
                    canvas.ClipRect(new SKRect(rtTitle.Left - NotchPad * s, 0, rtTitle.Right + NotchPad * s, rtBox.Top + borderWidth * s), SKClipOperation.Difference, true);
                back = InputBox.Draw(canvas, rtBox, boxColor, lineColor, borderWidth, theme.Corner, s);
                canvas.Restore();
            }

            if (rtTitle.Width > 0)
                Util.DrawText(canvas, title, family, TitlePx, FontStyle, rtTitle,
                              lineColor == "primary" ? Util.ToColor("primary") : sub, onBorder ? ContentAlignment.MiddleLeft : InputBox.ToContent(titleAlign), false);

            if (rtBox.Width <= 0) return;

            // 단위는 오른쪽 끝, 값은 그 앞 칸에 정렬
            var rt = rtBox; rt.Inflate(-TextPad * s, 0);
            if (unit != null)
            {
                float upx = px * UnitScale, uw = Util.MeasureText(unit, family, upx, FontStyle).Width;
                Util.DrawText(canvas, unit, family, upx, FontStyle, new SKRect(rt.Right - uw, rt.Top, rt.Right, rt.Bottom), sub, ContentAlignment.MiddleRight, false);
                rt.Right -= uw + UnitGap * s;
            }
            Editor?.Sync(rt, Enabled && !theme.TouchMode && !DesignMode, valueAlign, back, fore, family, px, FontStyle);
            if (Editor is not { Visible: true }) Util.DrawText(canvas, ValueText, family, px, FontStyle, rt, fore, InputBox.ToContent(valueAlign), false);
        }
        #endregion

        #region Method
        private protected (SKRect Title, SKRect Box, SKRect Button) Areas()
        {
            float s = DpiScale, w = Width, h = Height;
            if (titlePosition == DvTitlePosition.Border)
            {
                // 제목 글자 높이의 가운데에 상자 윗변이 지나간다
                float bw0 = buttonIcon != null ? Math.Min(MathF.Round(buttonWidth * s), w) : 0;
                float gap0 = bw0 > 0 ? MathF.Round(ButtonGap * s) : 0;
                float right = Math.Max(0, w - bw0 - gap0);
                if (title == null) return (SKRect.Empty, new SKRect(0, 0, right, h), new SKRect(w - bw0, 0, w, h));
                var size = Util.MeasureText(title, Util.ToFontFamily(FontName), TitlePx, FontStyle);
                float top = Math.Min(MathF.Round(size.Height / 2), h), pad = TextPad * s;
                float lw = Math.Max(0, Math.Min(size.Width, right - pad * 2));   // 상자보다 길면 잘린다
                var rtTitle = new SKRect(pad, 0, pad + lw, top * 2);
                return (rtTitle, new SKRect(0, top, right, h), new SKRect(w - bw0, top, w, h));
            }
            float tw = title != null ? Math.Min(MathF.Round(titleWidth * s), w) : 0;
            float bw = buttonIcon != null ? Math.Min(MathF.Round(buttonWidth * s), w - tw) : 0;
            float gap = bw > 0 ? MathF.Round(ButtonGap * s) : 0;
            var box = new SKRect(tw, 0, Math.Max(tw, w - bw - gap), h);
            float tgap = titleAlign == HorizontalAlignment.Right ? MathF.Round(TitleGap * s) : 0;   // 오른쪽 정렬 제목이 상자에 붙지 않게
            return (new SKRect(0, 0, Math.Max(0, tw - tgap), h), box, new SKRect(w - bw, 0, w, h));
        }

        private float TitlePx => titleFontSize != null ? Util.ToFontSize(titleFontSize) * DeviceDpi / 72F
                               : titlePosition == DvTitlePosition.Border ? FontPx * TitleScale : FontPx;

        /// <summary>값 칸(상자)을 눌렀다 뗐을 때. 기본: 글자 칸 편집(터치 모드면 입력 다이얼로그).</summary>
        private protected virtual void OnBoxClick() => Editor?.Activate();

        /// <summary>터치 모드 입력 다이얼로그의 제목.</summary>
        private protected string DialogTitle => title ?? "입력";
        #endregion
    }
}
