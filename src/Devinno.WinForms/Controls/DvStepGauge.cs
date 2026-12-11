using System.ComponentModel;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 단계 게이지: [− | ▮▮▮▯▯▯▯ | +]. 1 ~ <see cref="Value"/> 칸이 켜진다(0 이면 모두 꺼짐).
    /// 버튼은 눌렀다 같은 버튼 위에서 떼면 한 칸 바꾼다. 포커스가 있으면 ←/→ 로도 바꾼다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
    public class DvStepGauge : DvControl
    {
        #region Properties
        /// <summary>켜진 칸 수(0 ~ <see cref="StepCount"/>). 범위 밖이면 끝으로 맞춘다. 바뀌면 <see cref="ValueChanged"/> 가 발생한다.</summary>
        [Category("Behavior"), Description("켜진 칸 수(0 ~ StepCount)"), DefaultValue(0)]
        public int Value
        {
            get => value;
            set
            {
                value = Math.Clamp(value, 0, stepCount);
                if (this.value == value) return;
                this.value = value;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>칸 수. 줄이면 값을 범위 안으로 옮긴다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">1 보다 작을 때.</exception>
        [Category("Behavior"), Description("칸 수"), DefaultValue(7)]
        public int StepCount
        {
            get => stepCount;
            set
            {
                ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
                if (stepCount == value) return;
                stepCount = value;
                Value = this.value;
                Invalidate();
            }
        }

        /// <summary>−/+ 버튼을 보일지.</summary>
        [Category("Behavior"), Description("−/+ 버튼 사용"), DefaultValue(true)]
        public bool UseButton
        {
            get => useButton;
            set { if (useButton != value) { useButton = value; EndPress(); hover = 0; Invalidate(); } }
        }

        /// <summary>켜진 칸 색(색 문자열).</summary>
        [Category("Appearance"), Description("켜진 칸 색"), DefaultValue("primary")]
        public string? OnColor
        {
            get => onColor;
            set { value = Util.Normalize(value); if (onColor != value) { onColor = value; Invalidate(); } }
        }

        /// <summary>꺼진 칸 색(색 문자열).</summary>
        [Category("Appearance"), Description("꺼진 칸 색"), DefaultValue("border")]
        public string? OffColor
        {
            get => offColor;
            set { value = Util.Normalize(value); if (offColor != value) { offColor = value; Invalidate(); } }
        }

        /// <summary>버튼 색(색 문자열).</summary>
        [Category("Appearance"), Description("버튼 색"), DefaultValue("surface.br9")]
        public string? ButtonColor
        {
            get => buttonColor;
            set { value = Util.Normalize(value); if (buttonColor != value) { buttonColor = value; Invalidate(); } }
        }

        /// <summary>테두리 색(색 문자열).</summary>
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

        /// <summary>칸 사이·버튼과 칸 사이 간격(px, 96 DPI 기준).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("칸 간격"), DefaultValue(4F)]
        public float Gap
        {
            get => gap;
            set { ArgumentOutOfRangeException.ThrowIfNegative(value); if (gap != value) { gap = value; Invalidate(); } }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(200, 32);
        #endregion

        #region Event
        /// <summary><see cref="Value"/> 가 바뀌었을 때.</summary>
        public event EventHandler? ValueChanged;
        #endregion

        #region Member Variables
        private int value, stepCount = 7;
        private bool useButton = true;
        private string? onColor = "primary", offColor = "border", buttonColor = "surface.br9", borderColor = "border.op8";
        private float borderWidth = 1, gap = 4;
        private int hover, down;   // 0 = 없음, -1 = 빼기, 1 = 더하기
        private bool downInside;
        #endregion

        #region Constructor
        /// <summary>DvStepGauge 를 만든다.</summary>
        public DvStepGauge()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);

        /// <inheritdoc/>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && e.KeyCode is Keys.Left or Keys.Right) { Value += e.KeyCode == Keys.Right ? 1 : -1; e.Handled = true; }
            base.OnKeyDown(e);
        }

        /// <inheritdoc/>
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }

        /// <inheritdoc/>
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                int b = Hit(e.Location);
                if (b != 0) { down = b; downInside = true; Invalidate(); }
            }
            base.OnMouseDown(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = Hit(e.Location);
            if (down != 0) { bool inside = h == down; if (inside != downInside) { downInside = inside; Invalidate(); } }
            else if (h != hover) { hover = h; Invalidate(); }
            base.OnMouseMove(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && down != 0)
            {
                if (Hit(e.Location) == down) Value += down;
                EndPress();
            }
            base.OnMouseUp(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e) { if (hover != 0) { hover = 0; Invalidate(); } base.OnMouseLeave(e); }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e) { if (down != 0 && !Capture) EndPress(); base.OnMouseCaptureChanged(e); }

        /// <inheritdoc/>
        protected override void OnEnabledChanged(EventArgs e) { EndPress(); hover = 0; base.OnEnabledChanged(e); }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            var (minus, plus, cells) = Areas();
            if (useButton)
            {
                DrawButton(minus, -1, "fa-minus");
                DrawButton(plus, 1, "fa-plus");
            }
            for (int i = 0; i < cells.Length; i++)
                if (!cells[i].IsEmpty) InputBox.Draw(canvas, cells[i], i < value ? onColor : offColor, borderColor, borderWidth, theme.Corner, DpiScale);

            if (Focused && ShowFocusCues && !cells[0].IsEmpty)   // 키보드로 옮겼을 때만: 칸 묶음 둘레
            {
                float fw = 2 * DpiScale, c = theme.Corner * DpiScale;
                var rf = new SKRect(cells[0].Left, 0, cells[^1].Right, Height); rf.Inflate(-fw / 2F, -fw / 2F);
                using var pf = new SKPaint { Color = Util.ToColor("primary"), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = fw };
                canvas.DrawRoundRect(rf, Math.Max(0, c - fw / 2F), Math.Max(0, c - fw / 2F), pf);
            }

            void DrawButton(SKRect rt, int which, string icon)
            {
                bool pressed = down == which && downInside;
                var rb = rt; if (pressed) rb.Top += DpiScale;   // 누르면 몸체째 내려간다(아랫변은 컨트롤 끝이라 윗변만 1px 내린다)
                InputBox.Draw(canvas, rb, buttonColor, borderColor, borderWidth, theme.Corner, DpiScale, (rb, ButtonFill(theme, which)));
                if (pressed) rt.Offset(0, DpiScale);
                Util.DrawIcon(canvas, icon, FontPx, rt, Util.ToColor(TextColor));
            }
        }
        #endregion

        #region Method
        // 버튼 = 양 끝 정사각(높이), 칸 = 그 사이를 간격 두고 같은 폭으로. 칸 폭이 0 이하면 모두 Empty.
        private (SKRect Minus, SKRect Plus, SKRect[] Cells) Areas()
        {
            float g = gap * DpiScale, bw = useButton ? MathF.Floor(Math.Min(Height, Width / 2F)) : 0;   // 좁고 높으면 버튼이 겹치지 않게
            var minus = useButton ? new SKRect(0, 0, bw, Height) : SKRect.Empty;
            var plus = useButton ? new SKRect(Width - bw, 0, Width, Height) : SKRect.Empty;
            float left = useButton ? bw + g : 0, right = useButton ? Width - bw - g : Width;
            float cw = (right - left - g * (stepCount - 1)) / stepCount;
            var cells = new SKRect[stepCount];
            if (cw > 0)
                for (int i = 0; i < stepCount; i++) { float x = left + i * (cw + g); cells[i] = new SKRect(MathF.Round(x), 0, MathF.Round(x + cw), Height); }   // 정수 경계: 1px 테두리가 번지지 않게
            return (minus, plus, cells);
        }

        private int Hit(Point p)
        {
            if (!useButton) return 0;
            var (minus, plus, _) = Areas();
            return minus.Contains(p.X, p.Y) ? -1 : plus.Contains(p.X, p.Y) ? 1 : 0;
        }

        // 버튼 몸체 색: 마우스를 올리거나 누르면 명도를 바꾼다(DvNumberBox 와 같다)
        private SKColor ButtonFill(DvTheme theme, int which)
        {
            float shift = theme.Hot(down == which && downInside, hover == which && down == 0);
            var fill = Util.ToColor(buttonColor);
            return shift != 0 && fill.Alpha > 0 ? Oklab.ShiftLightness(fill, shift) : fill;
        }

        private void EndPress()
        {
            if (down != 0) { down = 0; downInside = false; Invalidate(); }
        }
        #endregion
    }
}
