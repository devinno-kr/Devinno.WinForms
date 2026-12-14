using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 숫자 입력 상자: [− | 값 | +]. 버튼은 <see cref="Tick"/> 만큼 바꾸고, 누르고 있으면 반복한다.
    /// 값 칸은 상자 색 배경의 TextBox(Enter·포커스 이탈 때 반영, 숫자가 아니거나 범위 밖이면 되돌림).
    /// <see cref="DvTheme.TouchMode"/> 면 값 칸을 눌러 키패드(<see cref="Dialogs.DvKeypad"/>)로 받는다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
    public class DvNumberBox : DvControl
    {
        #region Properties
        /// <summary>값. 범위 밖이면 범위 끝으로 맞춘다. 바뀌면 <see cref="ValueChanged"/> 가 발생한다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">NaN 일 때.</exception>
        [Category("Behavior"), Description("값"), DefaultValue(0D)]
        public double Value
        {
            get => value;
            set
            {
                if (double.IsNaN(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "NaN 은 넣을 수 없습니다.");
                value = Math.Max(minimum, Math.Min(maximum, value));
                if (this.value == value) return;
                this.value = value;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>최솟값. 바꾸면 값을 범위 안으로 옮긴다.</summary>
        [Category("Behavior"), Description("최솟값"), DefaultValue(0D)]
        public double Minimum
        {
            get => minimum;
            set { if (minimum != value) { minimum = value; Value = this.value; Invalidate(); } }
        }

        /// <summary>최댓값. 바꾸면 값을 범위 안으로 옮긴다.</summary>
        [Category("Behavior"), Description("최댓값"), DefaultValue(100D)]
        public double Maximum
        {
            get => maximum;
            set { if (maximum != value) { maximum = value; Value = this.value; Invalidate(); } }
        }

        /// <summary>버튼 한 번에 바꿀 값.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Behavior"), Description("버튼 한 번에 바꿀 값"), DefaultValue(1D)]
        public double Tick
        {
            get => tick;
            set
            {
                if (!(value > 0)) throw new ArgumentOutOfRangeException(nameof(value), value, "간격은 0 보다 커야 합니다.");
                tick = value;
            }
        }

        /// <summary>값 서식(.NET 숫자 서식, 예: 0, 0.0, N1). 비우면 기본 서식.</summary>
        /// <exception cref="ArgumentException">서식이 잘못되었을 때.</exception>
        [Category("Behavior"), Description("값 서식"), DefaultValue("0")]
        public string? Format
        {
            get => format;
            set
            {
                value = Util.Normalize(value);
                try { _ = 0D.ToString(value); }
                catch (FormatException) { throw new ArgumentException($"숫자 서식이 아닙니다: \"{value}\" (예: 0, 0.0, N1)", nameof(value)); }
                if (format != value) { format = value; Invalidate(); }
            }
        }

        /// <summary>상자 색(색 문자열). 값 칸 배경도 이 색이다.</summary>
        [Category("Appearance"), Description("상자 색"), DefaultValue("surface.ev3")]
        public string? BoxColor
        {
            get => boxColor;
            set { value = Util.Normalize(value); if (boxColor != value) { boxColor = value; Invalidate(); } }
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

        /// <summary>버튼 너비(px, 96 DPI 기준). 컨트롤 너비의 1/3 을 넘지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Appearance"), Description("버튼 너비"), DefaultValue(36F)]
        public float ButtonWidth
        {
            get => buttonWidth;
            set { if (!(value > 0)) throw new ArgumentOutOfRangeException(nameof(value), value, "0 보다 커야 합니다."); if (buttonWidth != value) { buttonWidth = value; Invalidate(); } }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(150, 32);
        #endregion

        #region Event
        /// <summary><see cref="Value"/> 가 바뀌었을 때.</summary>
        public event EventHandler? ValueChanged;
        #endregion

        #region Member Variables
        private const int RepeatDelay = 400, RepeatInterval = 60;   // 누르고 있으면: 첫 반복까지, 그다음 간격(ms)
        private readonly InputEditor editor;
        private readonly System.Windows.Forms.Timer repeat = new();
        private double value, minimum, maximum = 100, tick = 1;
        private string? format = "0", boxColor = "surface.ev3", buttonColor = "surface.br9", borderColor = "border.op8";
        private float borderWidth = 1, buttonWidth = 36;
        private int hover, down;   // 0 = 없음, -1 = 빼기, 1 = 더하기
        private bool downInside;
        #endregion

        #region Constructor
        /// <summary>DvNumberBox 를 만든다.</summary>
        public DvNumberBox()
        {
            var culture = CultureInfo.CurrentCulture.NumberFormat;
            editor = new InputEditor(this, ValueText, Accept, ShowDialog, live: false)
            {
                Allow = c => char.IsAsciiDigit(c) || culture.NegativeSign.Contains(c) || culture.NumberDecimalSeparator.Contains(c),
            };
            repeat.Tick += (_, _) => { repeat.Interval = RepeatInterval; if (downInside) Step(down); };
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                var (minus, _, plus) = Areas();
                int b = Hit(e.Location, minus, plus);
                if (b != 0) { down = b; downInside = true; repeat.Interval = RepeatDelay; repeat.Start(); Invalidate(); Step(b); }   // Step 은 끝에: ValueChanged 처리기가 해제하거나 창을 띄우면 그때 타이머를 멈출 수 있게
            }
            base.OnMouseDown(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            var (minus, _, plus) = Areas();
            int h = Hit(e.Location, minus, plus);
            if (down != 0) { bool inside = h == down; if (inside != downInside) { downInside = inside; Invalidate(); } }
            else if (h != hover) { hover = h; Invalidate(); }
            base.OnMouseMove(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (down != 0) EndPress();
                else if (Areas().Value.Contains(e.X, e.Y)) editor.Activate();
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
            var box = SKRect.Create(Width, Height);
            var (minus, val, plus) = Areas();
            // 버튼은 테두리 안쪽 칸으로 칠한다(바깥쪽 모서리만 둥글게)
            // 누르면 버튼 면의 윗변을 테두리 안쪽에서 1px 내린다(아랫변은 상자 테두리라 그대로)
            SKRect mf = minus, pf = plus;
            if (down != 0 && downInside)
            {
                float top = ((borderWidth > 0 && Util.ToColor(borderColor).Alpha > 0) ? borderWidth : 0) * DpiScale + DpiScale;
                if (down < 0) mf.Top = top; else pf.Top = top;
            }
            var back = InputBox.Draw(canvas, box, boxColor, borderColor, borderWidth, theme.Corner, DpiScale,
                                     (mf, ButtonFill(theme, -1)), (pf, ButtonFill(theme, 1)));
            DrawButtonIcon(minus, -1, "fa-minus");
            DrawButtonIcon(plus, 1, "fa-plus");
            void DrawButtonIcon(SKRect rt, int which, string icon)
            {
                if (down == which && downInside) rt.Offset(0, DpiScale);
                Util.DrawIcon(canvas, icon, FontPx, rt, Util.ToColor(TextColor));
            }

            string family = Util.ToFontFamily(FontName);
            var fore = Util.ToColor(TextColor);
            editor.Sync(val, Enabled && !theme.TouchMode && !DesignMode, HorizontalAlignment.Center, back, fore, family, FontPx, FontStyle);
            if (!editor.Visible) Util.DrawText(canvas, ValueText(), family, FontPx, FontStyle, val, fore, ContentAlignment.MiddleCenter, false);
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing) repeat.Dispose();
            base.Dispose(disposing);
        }
        #endregion

        #region Method
        private (SKRect Minus, SKRect Value, SKRect Plus) Areas()
        {
            float bw = MathF.Round(Math.Min(buttonWidth * DpiScale, Width / 3F));
            return (new SKRect(0, 0, bw, Height), new SKRect(bw, 0, Width - bw, Height), new SKRect(Width - bw, 0, Width, Height));
        }

        private static int Hit(Point p, SKRect minus, SKRect plus) => minus.Contains(p.X, p.Y) ? -1 : plus.Contains(p.X, p.Y) ? 1 : 0;

        // 버튼 몸체 색: 마우스를 올리거나 누르면 명도를 바꾼다(DvButton 과 같은 규칙)
        private SKColor ButtonFill(DvTheme theme, int which)
        {
            float shift = theme.Hot(down == which && downInside, hover == which && down == 0);
            var fill = Util.ToColor(buttonColor);
            return shift != 0 && fill.Alpha > 0 ? Oklab.ShiftLightness(fill, shift) : fill;
        }

        // 치던 글자를 먼저 반영하고 거기서 더한다(버튼을 눌러도 포커스는 글자 칸에 남는다)
        private void Step(int dir) { editor.Commit(); Value += dir * tick; }

        private void EndPress()
        {
            repeat.Stop();
            if (down != 0) { down = 0; downInside = false; Invalidate(); }
        }

        private string ValueText() => value.ToString(format, CultureInfo.CurrentCulture);

        // 숫자가 아니거나 범위 밖이면 받지 않는다(편집기가 지금 값으로 되돌린다)
        private void Accept(string s)
        {
            if (double.TryParse(s, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var v) && v >= minimum && v <= maximum) Value = v;
        }

        private void ShowDialog()
        {
            if (InputDialogs.Keypad.ShowKeypad<double>("입력", value, minimum, maximum) is { } v) Value = v;
        }
        #endregion
    }
}
