using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Design;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 버튼. 클릭은 표준 <see cref="Control.Click"/> 이벤트로 받는다(버튼 위에서 눌렀다 버튼 위에서 떼면 발생, 빠르게 연달아 눌러도 매번 발생).
    /// <list type="bullet">
    /// <item>테마 모서리로 둥글린 몸체를 <see cref="ButtonColor1"/>(→ <see cref="ButtonColor2"/> 왼쪽에서 오른쪽 그라데이션)로 칠하고 <see cref="BorderColor"/> 로 테두리를 그린다.</item>
    /// <item>마우스를 올리거나 누르면 명도를 바꾼다(테마 BrStep: 다크는 올리면 밝게·누르면 어둡게, 라이트는 올리면 어둡게·누르면 더 어둡게) 그리고 누르면 버튼 몸체째(글자·아이콘 포함) 1px 내린다.</item>
    /// <item>Tab 으로 포커스를 받고 Space·Enter 로 클릭한다. 폼의 AcceptButton·CancelButton 으로 지정할 수 있다.</item>
    /// <item><see cref="LongClickTime"/> 이 0 보다 크면 길게 누르기: 누르는 동안 반투명(15%) 흰색이 왼쪽에서 오른쪽으로 차오르고, 다 차면 <see cref="LongClick"/> 이 발생한다(그 뒤 떼도 Click 은 없음).</item>
    /// </list>
    /// </summary>
    [ToolboxItem(true)]
    public class DvButton : DvControl, IButtonControl
    {
        #region Properties
        /// <summary>글자. 줄바꿈 문자로 여러 줄을 쓸 수 있다.</summary>
        [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", typeof(UITypeEditor))]
        [AllowNull]
        public override string Text { get => base.Text; set => base.Text = value; }

        /// <summary>글자(와 아이콘 묶음)의 정렬.</summary>
        [Category("Appearance"), Description("글자 정렬"), DefaultValue(ContentAlignment.MiddleCenter)]
        public ContentAlignment TextAlign
        {
            get => textAlign;
            set { if (textAlign != value) { textAlign = value; Invalidate(); } }
        }

        /// <summary>아이콘(아이콘 문자열, 예: fa-play). 글자 크기로 그린다. 비우거나 찾을 수 없으면 글자만.</summary>
        [Category("Appearance"), Description("아이콘"), DefaultValue(null)]
        public string? Icon
        {
            get => icon;
            set { value = Util.Normalize(value); if (icon != value) { icon = value; Invalidate(); } }
        }

        /// <summary>아이콘 위치(왼쪽 아이콘·오른쪽 글자, 또는 위 아이콘·아래 글자).</summary>
        [Category("Appearance"), Description("아이콘 위치"), DefaultValue(DvIconPosition.Left)]
        public DvIconPosition IconPosition
        {
            get => iconPosition;
            set { if (iconPosition != value) { iconPosition = value; Invalidate(); } }
        }

        /// <summary>버튼 색(색 문자열). 비우면 칠하지 않는다.</summary>
        [Category("Appearance"), Description("버튼 색"), DefaultValue("surface.br9")]
        public string? ButtonColor1
        {
            get => buttonColor1;
            set { value = Util.Normalize(value); if (buttonColor1 != value) { buttonColor1 = value; Invalidate(); } }
        }

        /// <summary>그라데이션 끝 색(색 문자열). 있으면 <see cref="ButtonColor1"/> 에서 이 색으로 왼쪽→오른쪽 그라데이션, 비우면 단색.</summary>
        [Category("Appearance"), Description("버튼 그라데이션 끝 색"), DefaultValue(null)]
        public string? ButtonColor2
        {
            get => buttonColor2;
            set { value = Util.Normalize(value); if (buttonColor2 != value) { buttonColor2 = value; Invalidate(); } }
        }

        /// <summary>테두리 색(색 문자열). <see cref="BorderWidth"/> 가 0 이면 그리지 않는다.</summary>
        [Category("Appearance"), Description("테두리 색"), DefaultValue("border.op6")]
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

        /// <summary>몸체 아래 작은 그림자(테마 방향·색). 켜면 그림자 자리만큼 몸체가 컨트롤 안쪽으로 줄어든다. 버튼 색이 투명이면 그리지 않는다.</summary>
        [Category("Appearance"), Description("그림자"), DefaultValue(true)]
        public bool EnableShadow
        {
            get => enableShadow;
            set { if (enableShadow != value) { enableShadow = value; Invalidate(); } }
        }

        /// <summary>클릭했을 때 폼의 <see cref="Form.DialogResult"/> 에 넣을 값.</summary>
        [Category("Behavior"), Description("대화상자 결과"), DefaultValue(DialogResult.None)]
        public DialogResult DialogResult { get; set; }

        /// <summary>길게 누르기 시간(ms). 0 이면 쓰지 않는다. 마우스(터치)로 누를 때만 동작한다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Behavior"), Description("길게 누르기 시간(ms, 0 이면 안 씀)"), DefaultValue(0)]
        public int LongClickTime
        {
            get => longClickTime;
            set { ArgumentOutOfRangeException.ThrowIfNegative(value); longClickTime = value; }
        }

        /// <summary>Tab 키로 포커스를 받을지.</summary>
        [DefaultValue(true)]
        public new bool TabStop { get => base.TabStop; set => base.TabStop = value; }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(100, 36);
        #endregion

        #region Event
        /// <summary><see cref="LongClickTime"/> 동안 누르고 있으면 발생한다.</summary>
        public event EventHandler? LongClick;
        #endregion

        #region Member Variables
        private ContentAlignment textAlign = ContentAlignment.MiddleCenter;
        private DvIconPosition iconPosition;
        private string? icon, buttonColor1 = "surface.br9", buttonColor2, borderColor = "border.op6";
        private float borderWidth = 1;   // shadcn outline 처럼 기본 1px
        private bool enableShadow = true;
        private int longClickTime;

        // 길게 누르기: 누른 시각부터 경과 시간으로 차오름을 그린다. longFired: 발생했으니 이번 떼기의 Click 은 버린다
        private System.Windows.Forms.Timer? longTimer;
        private long longStart;
        private bool longFired;

        // hover: 마우스가 위에 있음. mouseDown: 왼쪽 버튼을 몸체에서 누름(끌고 나가도 유지). mouseInside: 누른 채 아직 몸체 안. keyDown: Space 누름
        private bool hover, mouseDown, mouseInside, keyDown;
        #endregion

        #region Constructor
        /// <summary>DvButton 을 만든다.</summary>
        public DvButton()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);   // 빠르게 두 번 눌러도 Click 두 번(더블클릭으로 바뀌어 클릭을 잃지 않게)
            TabStop = true;
        }
        #endregion

        #region IButtonControl
        /// <summary>폼이 기본 버튼(Enter)인지 알려 준다. 모양은 바꾸지 않는다.</summary>
        public void NotifyDefault(bool value) { }

        /// <summary>코드로 클릭한다(사용할 수 있을 때만).</summary>
        public void PerformClick()
        {
            if (CanSelect) OnClick(EventArgs.Empty);
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnClick(EventArgs e)
        {
            if (longFired) return;
            OnClicked(e);
            if (DialogResult != DialogResult.None && FindForm() is { } form) form.DialogResult = DialogResult;
            base.OnClick(e);
        }

        /// <inheritdoc/>
        protected override void OnTextChanged(EventArgs e)
        {
            Invalidate();
            base.OnTextChanged(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true; Invalidate();
            base.OnMouseEnter(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false; Invalidate();
            base.OnMouseLeave(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                mouseDown = mouseInside = true; longFired = false;
                if (longClickTime > 0) StartLong();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (mouseDown)
            {
                bool inside = ClientRectangle.Contains(e.Location);
                if (inside != mouseInside) { mouseInside = inside; if (!inside) StopLong(); Invalidate(); }   // 밖으로 나가면 길게 누르기 취소
            }
            base.OnMouseMove(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && mouseDown) { mouseDown = mouseInside = false; StopLong(); Invalidate(); }
            base.OnMouseUp(e);
            longFired = false;   // Click 은 OnMouseUp 보다 먼저 발생하므로(Control.WmMouseUp) 여기서 풀어도 된다
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (mouseDown && !Capture) { mouseDown = mouseInside = false; StopLong(); Invalidate(); }   // 다른 창이 마우스를 가져감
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
            if (e.KeyCode == Keys.Space && keyDown) { keyDown = false; Invalidate(); PerformClick(); }
            base.OnKeyUp(e);
        }

        /// <inheritdoc/>
        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        /// <inheritdoc/>
        protected override void OnLostFocus(EventArgs e)
        {
            keyDown = false; Invalidate();
            base.OnLostFocus(e);
        }

        /// <inheritdoc/>
        protected override void OnEnabledChanged(EventArgs e)
        {
            ResetState();
            base.OnEnabledChanged(e);
        }

        /// <inheritdoc/>
        protected override void OnVisibleChanged(EventArgs e)
        {
            ResetState();
            base.OnVisibleChanged(e);
        }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            bool pressed = (mouseDown && mouseInside) || keyDown;
            var body = SKRect.Create(Width, Height);
            float corner = theme.Corner * DpiScale;

            var (fill1, fill2, borderStr, textStr) = Palette();
            if (enableShadow && theme.Shadow.Alpha > 0 && (Util.ToColor(fill1).Alpha > 0 || Util.ToColor(fill2).Alpha > 0))
            {   // 작은 그림자(σ 1px, 아래 1px, 테마 방향): 컨트롤 밖으로는 못 그리니 몸체를 줄여 자리를 만든다. 그림자 쪽은 2σ, 반대쪽은 1σ(거의 안 보이는 꼬리는 잘라 옆 입력칸과 윗변을 맞춘다)
                float sg = DpiScale, dy = DpiScale, dx = theme.ShadowOffsetY > 0 ? dy * theme.ShadowOffsetX / theme.ShadowOffsetY : 0;
                body = new SKRect(MathF.Ceiling(Math.Max(0, sg - dx)), MathF.Ceiling(Math.Max(0, sg - dy)), Width - MathF.Ceiling(2 * sg + dx), Height - MathF.Ceiling(2 * sg + dy));
                using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, sg);   // MaskFilter: ImageFilter 그림자와 같은 그림인데 훨씬 빠르다
                using var p = new SKPaint { IsAntialias = true, Color = theme.Shadow.WithAlpha((byte)(theme.Shadow.Alpha / 2)), MaskFilter = blur };   // 바닥에 붙은 몸체라 패널처럼 테마 그림자의 절반
                var rs = body; rs.Offset(dx, dy);
                canvas.DrawRoundRect(rs, corner, corner, p);
            }
            if (pressed)   // 누르면 몸체째 1px 아래(그림자는 제자리라 가려져 눌린 것처럼 보인다). 아래 자리가 없으면(그림자 끔) 아랫변이 잘리지 않게 윗변만 내린다
            {
                if (body.Bottom + DpiScale <= Height) body.Offset(0, DpiScale);
                else body.Top += DpiScale;
            }
            float progress = longTimer is { Enabled: true } ? Math.Min(1F, (float)Stopwatch.GetElapsedTime(longStart).TotalMilliseconds / longClickTime) : 0F;   // 발생하면 지운다
            DrawFace(canvas, body, Util.ToColor(fill1), fill2 is null ? null : Util.ToColor(fill2), Util.ToColor(borderStr), borderWidth * DpiScale, corner, theme.Hot(pressed, hover), progress);

            var pad = Padding;
            var rt = new SKRect(body.Left + pad.Left, body.Top + pad.Top, body.Right - pad.Right, body.Bottom - pad.Bottom);
            DrawContent(canvas, rt, Util.ToColor(textStr));

            if (Focused && ShowFocusCues)   // 키보드로 옮겼을 때만(마우스·터치로 누르면 표시 안 함)
            {
                float fw = 2 * DpiScale;
                var r = body; r.Inflate(-fw / 2F, -fw / 2F);
                using var p = new SKPaint { Color = theme.Primary, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = fw };
                canvas.DrawRoundRect(r, Math.Max(0, corner - fw / 2F), Math.Max(0, corner - fw / 2F), p);
            }
        }
        #endregion

        #region Method
        /// <summary>
        /// 버튼 면: 몸체(c2 가 있으면 c1→c2 왼쪽에서 오른쪽 그라데이션) → 길게 누르기 차오름(progress 0~1) → 테두리(몸체 안쪽).
        /// 색은 hot(명도 이동)만큼 바꾼다(투명은 그대로). 표(DvDataGrid)의 단추 셀도 쓴다.
        /// </summary>
        internal static void DrawFace(SKCanvas canvas, SKRect body, SKColor c1, SKColor? c2, SKColor border, float borderWidth, float corner, float hot, float progress = 0)
        {
            SKColor State(SKColor c) => hot == 0 || c.Alpha == 0 ? c : Oklab.ShiftLightness(c, hot);
            c1 = State(c1);
            var e2 = State(c2 ?? SKColors.Transparent);
            if (c1.Alpha > 0 || e2.Alpha > 0)
            {
                using var p = new SKPaint { IsAntialias = true };
                if (c2 is null) p.Color = c1;
                else p.Shader = SKShader.CreateLinearGradient(new SKPoint(body.Left, 0), new SKPoint(body.Right, 0), [c1, e2], SKShaderTileMode.Clamp);
                canvas.DrawRoundRect(body, corner, corner, p);
            }

            if (progress > 0)
            {
                using var p = new SKPaint { Color = SKColors.White.WithAlpha(38), IsAntialias = true };   // 15%
                canvas.Save();
                canvas.ClipRoundRect(new SKRoundRect(body, corner), antialias: true);
                canvas.DrawRect(SKRect.Create(body.Left, body.Top, body.Width * progress, body.Height), p);
                canvas.Restore();
            }

            border = State(border);
            if (borderWidth > 0 && border.Alpha > 0)
            {
                float bw = borderWidth;
                var r = body; r.Inflate(-bw / 2F, -bw / 2F);   // 선이 몸체 안쪽에 오도록
                using var p = new SKPaint { Color = border, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = bw };
                canvas.DrawRoundRect(r, Math.Max(0, corner - bw / 2F), Math.Max(0, corner - bw / 2F), p);
            }
        }

        /// <summary>몸체 색·그라데이션 끝 색·테두리 색·글자색(색 문자열, 마우스 상태로 밝기를 바꾸기 전). 파생(토글)이 켜졌을 때 바꾼다.</summary>
        private protected virtual (string? fill1, string? fill2, string? border, string? text) Palette() => (buttonColor1, buttonColor2, borderColor, TextColor);

        /// <summary>글자·아이콘을 그린다(rt = Padding 안쪽, 누르면 1px 내려온 것). 파생(램프 버튼)이 바꾼다.</summary>
        private protected virtual void DrawContent(SKCanvas canvas, SKRect rt, SKColor color) => DrawText(canvas, rt, color, Text);

        /// <summary>글자(와 아이콘)를 <see cref="TextAlign"/> 으로 그린다.</summary>
        private protected void DrawText(SKCanvas canvas, SKRect rt, SKColor color, string? text)
        {
            float px = FontPx;
            Util.DrawTextIcon(canvas, text, Util.ToFontFamily(FontName), px, FontStyle, icon, px, iconPosition, Util.DefaultIconGap(px), rt, color, textAlign);
        }

        /// <summary>클릭이 확정됐을 때(길게 누르기로 끝난 떼기는 제외), Click 이벤트 직전. 파생(토글)이 상태를 바꾼다.</summary>
        private protected virtual void OnClicked(EventArgs e) { }

        private void ResetState()
        {
            hover = mouseDown = mouseInside = keyDown = longFired = false;
            StopLong();
            Invalidate();
        }

        private void StartLong()
        {
            if (longTimer is null)
            {
                longTimer = new System.Windows.Forms.Timer { Interval = 10 };   // UI 스레드 타이머. 시스템 틱(~15.6ms)보다 작게: 15 면 가끔 한 틱(30ms)을 건너뛴다
                longTimer.Tick += (_, _) =>
                {
                    Invalidate(); Update();   // 바로 그린다(WM_PAINT 는 우선순위가 낮아 밀리면 프레임이 빠진다)
                    if (Stopwatch.GetElapsedTime(longStart).TotalMilliseconds < longClickTime) return;
                    longTimer.Stop();
                    longFired = true;
                    Invalidate();   // 채움을 지운다
                    LongClick?.Invoke(this, EventArgs.Empty);
                };
            }
            longStart = Stopwatch.GetTimestamp();   // TickCount64 는 해상도가 ~15.6ms 라 차오름이 들쭉날쭉해진다
            longTimer.Start();
        }

        private void StopLong() => longTimer?.Stop();

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing) longTimer?.Dispose();
            base.Dispose(disposing);
        }
        #endregion
    }
}
