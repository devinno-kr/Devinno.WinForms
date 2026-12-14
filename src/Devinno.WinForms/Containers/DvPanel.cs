using System.ComponentModel;
using Margin = System.Windows.Forms.Padding;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Datas;

namespace Devinno.WinForms.Containers
{
    /// <summary>
    /// 둥근 카드. 자식을 담는 컨테이너(<see cref="DvContainer"/>)에 몸체·테두리·그림자, 제목 줄, 왼쪽 강조 띠를 더했다.
    /// 몸체 색은 <see cref="BackgroundColor"/>, 모서리는 테마 반경. 안에 넣은 일반 WinForms 컨트롤은 몸체 색을 바탕으로 물려받는다.
    /// </summary>
    /// <remarks>
    /// 자식 배치 영역(Dock 기준) = 몸체 − 강조 띠(왼쪽) − 제목 줄(위) − <see cref="Control.Padding"/>.
    /// 제목 줄은 <see cref="Control.Text"/>·<see cref="Icon"/>·<see cref="Buttons"/> 중 하나라도 있을 때만 생긴다. 글자는 Padding 왼쪽만큼 들여 그리고(내용과 줄이 맞게),
    /// 버튼은 Padding 오른쪽 안에서 오른쪽부터 제목 줄 높이의 정사각형 칸에 하나씩 놓는다(패널 크기가 바뀌어도 오른쪽에 붙어 있다).
    /// 그림자: 둘레에 그림자가 닿는 만큼 비클라이언트 여백을 둔다(DvTabControl 과 같은 방식). 클라이언트 영역 = 몸체라서 자식 좌표·Dock·Padding 은 몸체 기준이다.
    /// 여백(그림자 자리)을 누르면 아래 창으로 넘어간다(디자인 모드 제외). <see cref="EnableShadow"/> 를 끄거나 테마 그림자 흐림이 0 이거나 그림자 색이 투명이면 여백도 0.
    /// </remarks>
    [ToolboxItem(true), DefaultEvent(nameof(ButtonClicked))]
    public class DvPanel : DvContainer
    {
        #region Properties
        /// <summary>몸체 색(색 문자열). 비우면 몸체·그림자를 그리지 않는다(부모가 보인다).</summary>
        [Category("Appearance"), Description("몸체 색"), DefaultValue("surface.ev6")]
        public new string? BackgroundColor
        {
            get => base.BackgroundColor;
            set { base.BackgroundColor = value; OnBackColorChanged(EventArgs.Empty); Invalidate(true); }
        }

        /// <summary>테두리 색(색 문자열). <see cref="BorderWidth"/> 가 0 이면 그리지 않는다.</summary>
        [Category("Appearance"), Description("테두리 색"), DefaultValue("border.op5")]
        public string? BorderColor
        {
            get => borderColor;
            set { value = Util.Normalize(value); if (borderColor != value) { borderColor = value; Invalidate(); } }
        }

        /// <summary>테두리 두께(px, 96 DPI 기준). 0 이면 테두리 없음.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("테두리 두께(0 이면 없음)"), DefaultValue(1F)]
        public float BorderWidth
        {
            get => borderWidth;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                if (borderWidth != value) { borderWidth = value; Invalidate(); }
            }
        }

        /// <summary>제목 아이콘(아이콘 문자열, 예: fa-chart-line). 글자 크기로 제목 글자 왼쪽에 그린다.</summary>
        [Category("Appearance"), Description("제목 아이콘"), DefaultValue(null)]
        public string? Icon
        {
            get => icon;
            set { value = Util.Normalize(value); if (icon != value) { icon = value; PerformLayout(); Invalidate(); } }
        }

        /// <summary>제목 줄 오른쪽 아이콘 버튼(왼쪽부터). 누르면 <see cref="ButtonClicked"/>. 실행 중에 목록이나 항목 값을 바꿨으면 Invalidate 를 부른다.</summary>
        [Category("Behavior"), Description("제목 줄 버튼"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvPanelButton> Buttons
        {
            get => buttons;
            set { buttons = value ?? []; PerformLayout(); Invalidate(); }
        }

        /// <summary>제목 줄 높이(px, 96 DPI 기준). 0 이면 제목 줄 없음.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("제목 줄 높이(0 이면 없음)"), DefaultValue(40)]
        public int TitleHeight
        {
            get => titleHeight;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                if (titleHeight != value) { titleHeight = value; PerformLayout(); Invalidate(); }
            }
        }

        /// <summary>왼쪽 강조 띠 색(색 문자열, 상태·분류 표시). <see cref="AccentWidth"/> 가 0 이면 그리지 않는다.</summary>
        [Category("Appearance"), Description("강조 띠 색"), DefaultValue("primary")]
        public string? AccentColor
        {
            get => accentColor;
            set { value = Util.Normalize(value); if (accentColor != value) { accentColor = value; PerformLayout(); Invalidate(); } }
        }

        /// <summary>왼쪽 강조 띠 너비(px, 96 DPI 기준). 0 이면 없음. 띠가 있으면 제목·자식이 그만큼 오른쪽으로 밀린다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("강조 띠 너비(0 이면 없음)"), DefaultValue(0F)]
        public float AccentWidth
        {
            get => accentWidth;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                if (accentWidth != value) { accentWidth = value; PerformLayout(); Invalidate(); }
            }
        }

        /// <summary>그림자. 켜면 둘레에 그림자 여백(비클라이언트)이 생겨 그만큼 몸체가 안쪽으로 들어간다.</summary>
        [Category("Appearance"), Description("그림자"), DefaultValue(true)]
        public bool EnableShadow
        {
            get => enableShadow;
            set { if (enableShadow != value) { enableShadow = value; frame.FrameChanged(); Invalidate(); } }
        }

        /// <summary>자식이 물려받는 바탕색 = 불투명 몸체 색. 몸체가 없으면 부모 바탕색. 직접 정하지 않는다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color BackColor
        {
            get
            {
                var c = Util.ToColor(BackgroundColor);
                return c.Alpha > 0 ? Color.FromArgb(255, c.Red, c.Green, c.Blue) : Parent?.BackColor ?? SystemColors.Control;   // 자식 바탕은 불투명이어야 한다
            }
            set { }
        }

        /// <summary>자식 배치 영역 = 몸체 − 강조 띠 − 제목 줄 − Padding.</summary>
        public override Rectangle DisplayRectangle
        {
            get
            {
                var r = base.DisplayRectangle;   // 몸체 − Padding
                int left = AccentPx(), top = TitlePx();
                // 핸들 전에는 클라이언트 = 창 전체라 그림자 여백이 아직 안 빠졌다. 빼지 않으면 InitializeComponent 의 Anchor 가 여백만큼 밀린다
                var pm = frame?.Pending ?? Margin.Empty;   // 기본 생성자가 배치를 부를 때는 frame 이 아직 없다
                return new Rectangle(r.X + left, r.Y + top, Math.Max(0, r.Width - left - pm.Horizontal), Math.Max(0, r.Height - top - pm.Vertical));
            }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(200, 100);

        /// <inheritdoc/>
        protected override Margin DefaultPadding => new(10);
        #endregion

        #region Event
        /// <summary><see cref="Buttons"/> 의 버튼을 누르면(그 버튼 위에서 눌렀다 떼면) 발생한다.</summary>
        public event EventHandler<DvPanelButtonEventArgs>? ButtonClicked;
        #endregion

        #region Member Variables
        private string? borderColor = "border.op5", icon, accentColor = "primary";
        private float borderWidth = 1, accentWidth;
        private int titleHeight = 40;
        private bool enableShadow = true;
        private List<DvPanelButton> buttons = [];
        private int hoverButton = -1, downButton = -1;   // 제목 줄 버튼 번호(-1 없음). downButton: 왼쪽 버튼으로 누른 버튼
        private readonly ShadowFrame frame;
        #endregion

        #region Constructor
        /// <summary>DvPanel 을 만든다.</summary>
        public DvPanel()
        {
            frame = new ShadowFrame(this, () => enableShadow, PaintParent, DrawWithState);
            base.BackgroundColor = "surface.ev6";
            DvTheme.Watch(this, OnThemeChanged);
        }
        #endregion

        #region Override
        /// <summary>바탕: 부모를 대신 그려 채운다. 클라이언트는 그림자 여백만큼 창 안쪽에 있다.</summary>
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Parent is null) { base.OnPaintBackground(e); return; }
            PaintParent(e, new Point(frame.Margin.Left, frame.Margin.Top));
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            SetHover(ButtonAt(e.Location));
            base.OnMouseMove(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e)
        {
            SetHover(-1);
            base.OnMouseLeave(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && ButtonAt(e.Location) is var i and >= 0) { downButton = i; Invalidate(); }
            base.OnMouseDown(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && downButton >= 0)
            {
                int i = downButton;
                downButton = -1; Invalidate();
                if (ButtonAt(e.Location) == i)
                {
                    var button = buttons[i];   // 값이 반영되며 불린 처리기가 목록을 바꿀 수 있다
                    Util.LeaveInput(this);
                    ButtonClicked?.Invoke(this, new DvPanelButtonEventArgs(button));
                }
            }
            base.OnMouseUp(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (downButton >= 0 && !Capture) { downButton = -1; Invalidate(); }   // 다른 창이 마우스를 가져감
            base.OnMouseCaptureChanged(e);
        }

        /// <inheritdoc/>
        protected override void OnTextChanged(EventArgs e)
        {
            PerformLayout();   // 제목 줄이 생기거나 없어지면 자식 영역이 바뀐다
            Invalidate();
            base.OnTextChanged(e);
        }

        /// <inheritdoc/>
        protected override void WndProc(ref Message m)
        {
            if (!frame.WndProc(ref m, base.WndProc)) base.WndProc(ref m);
        }

        /// <inheritdoc/>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            frame.FrameChanged();
            base.OnDpiChangedAfterParent(e);
        }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var cBody = Util.ToColor(BackgroundColor);
            if (cBody.Alpha == 0) { base.OnDraw(canvas, theme); return; }   // 몸체 없음: 디자이너 점선만

            var body = SKRect.Create(ClientSize.Width, ClientSize.Height);
            float corner = theme.Corner * DpiScale;
            if (frame.Margin != Margin.Empty)
            {
                // 몸체를 그림자 방향으로 옮겨 흐리게 칠한다(MaskFilter: ImageFilter 그림자와 같은 그림인데 훨씬 빠르다). 테마 그림자는 팝업용이라 절반 진하기
                float sigma = theme.ShadowBlur * DpiScale / 3F;
                using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, sigma);
                using var ps = new SKPaint { IsAntialias = true, Color = theme.Shadow.WithAlpha((byte)(theme.Shadow.Alpha / 2)), MaskFilter = blur };
                var rs = body; rs.Offset(theme.ShadowOffsetX * DpiScale, theme.ShadowOffsetY * DpiScale);
                canvas.DrawRoundRect(rs, corner, corner, ps);
            }
            using (var p = new SKPaint { Color = cBody, IsAntialias = true })
                canvas.DrawRoundRect(body, corner, corner, p);

            int accent = AccentPx();
            if (accent > 0)
            {
                using var p = new SKPaint { Color = Util.ToColor(accentColor), IsAntialias = true };
                canvas.Save();
                canvas.ClipRoundRect(new SKRoundRect(body, corner), antialias: true);   // 몸체 둥근 모서리를 따라
                canvas.DrawRect(SKRect.Create(0, 0, accent, body.Height), p);
                canvas.Restore();
            }

            var cBorder = Util.ToColor(borderColor);
            if (borderWidth > 0 && cBorder.Alpha > 0)
            {
                float bw = borderWidth * DpiScale;
                var r = body; r.Inflate(-bw / 2F, -bw / 2F);   // 선이 몸체 안쪽에 오도록
                using var p = new SKPaint { Color = cBorder, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = bw };
                canvas.DrawRoundRect(r, Math.Max(0, corner - bw / 2F), Math.Max(0, corner - bw / 2F), p);
            }

            int title = TitlePx();
            if (title > 0)
            {
                var pad = Padding;
                int n = buttons.Count;
                var rt = new SKRect(accent + pad.Left, 0, n > 0 ? ButtonRect(0).Left : body.Width - pad.Right, title);
                float px = FontPx;
                var cText = Util.ToColor(TextColor);
                Util.DrawTextIcon(canvas, Text, Util.ToFontFamily(FontName), px, FontStyle, icon, px, DvIconPosition.Left, Util.DefaultIconGap(px),
                                  rt, cText, ContentAlignment.MiddleLeft, false);

                for (int i = 0; i < n; i++)
                {
                    bool pressed = i == downButton && i == hoverButton;
                    float shift = theme.Hot(pressed, i == hoverButton);   // DvIconButton 과 같은 규칙
                    var c = shift == 0 || cText.Alpha == 0 ? cText : Oklab.ShiftLightness(cText, shift);
                    var rb = ButtonRect(i);
                    if (pressed) rb.Offset(0, DpiScale);
                    Util.DrawIcon(canvas, buttons[i].Icon, px, rb, c);
                }
            }
        }
        #endregion

        #region Method
        // 비클라이언트 여백(그림자)을 그릴 때: DvControl.OnPaint 와 같은 비활성 흐림 + OnDraw
        private void DrawWithState(SKCanvas canvas)
        {
            var theme = DvTheme.Current;
            if (!Enabled)
            {
                using var fade = new SKPaint { Color = SKColors.Black.WithAlpha((byte)Math.Round(255 * theme.DisabledOpacity)) };
                canvas.SaveLayer(fade);
            }
            OnDraw(canvas, theme);
        }

        // 제목 줄 높이(px). 글자·아이콘이 없으면 0
        private int TitlePx() => titleHeight > 0 && (!string.IsNullOrEmpty(Text) || icon is not null || buttons.Count > 0) ? (int)Math.Round(titleHeight * DpiScale) : 0;

        // 제목 줄 버튼 i 의 칸: 제목 줄 높이의 정사각형, Padding 오른쪽 안에서 오른쪽부터(목록 순서는 왼쪽부터)
        private SKRect ButtonRect(int i)
        {
            float t = TitlePx(), right = ClientSize.Width - Padding.Right;
            return SKRect.Create(right - (buttons.Count - i) * t, 0, t, t);
        }

        private int ButtonAt(Point pt)
        {
            if (TitlePx() == 0) return -1;
            for (int i = 0; i < buttons.Count; i++) if (ButtonRect(i).Contains(pt.X, pt.Y)) return i;
            return -1;
        }

        private void SetHover(int i) { if (hoverButton != i) { hoverButton = i; Invalidate(); } }

        // 강조 띠 너비(px). 색이 투명이면 0
        private int AccentPx() => accentWidth > 0 && Util.ToColor(accentColor).Alpha > 0 ? (int)Math.Ceiling(accentWidth * DpiScale) : 0;

        // 자식이 물려받는 BackColor 가 바뀌었음을 알린다. 그림자 폭이 바뀌었을 수 있어 여백도 다시 잡는다.
        private void OnThemeChanged() { OnBackColorChanged(EventArgs.Empty); frame.FrameChanged(); Invalidate(true); }
        #endregion
    }
}
