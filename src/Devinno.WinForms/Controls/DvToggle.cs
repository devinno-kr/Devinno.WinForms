using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 켜짐/꺼짐 스위치. 컨트롤 크기에 맞춘 둥근 트랙 위에서 폭 절반짜리 손잡이(그림자)가 좌우로 움직인다.
    /// 클릭(버튼 위에서 눌렀다 떼기)·Space 로 바뀌고, 바뀌면 <see cref="CheckedChanged"/> 가 발생한다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(CheckedChanged)), DefaultProperty(nameof(Checked))]
    public class DvToggle : DvControl
    {
        #region Properties
        /// <summary>켜짐 여부. 바꾸면 손잡이가 짧게 움직인다(디자이너에서는 바로).</summary>
        [Category("Appearance"), Description("켜짐"), DefaultValue(false)]
        public bool Checked
        {
            get => isChecked;
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                StartSlide();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>켜졌을 때 트랙 색(색 문자열).</summary>
        [Category("Appearance"), Description("켜짐 색"), DefaultValue("primary")]
        public string? OnColor
        {
            get => onColor;
            set { value = Util.Normalize(value); if (onColor != value) { onColor = value; Invalidate(); } }
        }

        /// <summary>꺼졌을 때 트랙 색(색 문자열).</summary>
        [Category("Appearance"), Description("꺼짐 색"), DefaultValue("border")]
        public string? OffColor
        {
            get => offColor;
            set { value = Util.Normalize(value); if (offColor != value) { offColor = value; Invalidate(); } }
        }

        /// <summary>손잡이 색(색 문자열).</summary>
        [Category("Appearance"), Description("손잡이 색"), DefaultValue("white")]
        public string? KnobColor
        {
            get => knobColor;
            set { value = Util.Normalize(value); if (knobColor != value) { knobColor = value; Invalidate(); } }
        }

        /// <summary>트랙 테두리 색(색 문자열). <see cref="BorderWidth"/> 가 0 이면 그리지 않는다. 손잡이에는 그리지 않는다.</summary>
        [Category("Appearance"), Description("트랙 테두리 색"), DefaultValue("border")]
        public string? BorderColor
        {
            get => borderColor;
            set { value = Util.Normalize(value); if (borderColor != value) { borderColor = value; Invalidate(); } }
        }

        /// <summary>트랙 테두리 두께(px, 96 DPI 기준). 0 이면 테두리 없음.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("트랙 테두리 두께(0 이면 없음)"), DefaultValue(0F)]
        public float BorderWidth
        {
            get => borderWidth;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                if (borderWidth != value) { borderWidth = value; Invalidate(); }
            }
        }

        /// <summary>쓰지 않는다(글자를 그리지 않는다). 글자가 필요하면 옆에 DvLabel 을 둔다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [AllowNull]
        public override string Text { get => base.Text; set => base.Text = value; }

        /// <summary>Tab 키로 포커스를 받을지.</summary>
        [DefaultValue(true)]
        public new bool TabStop { get => base.TabStop; set => base.TabStop = value; }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(36, 20);
        #endregion

        #region Event
        /// <summary><see cref="Checked"/> 가 바뀌면 발생한다(코드로 바꿔도).</summary>
        public event EventHandler? CheckedChanged;
        #endregion

        #region Member Variables
        private bool isChecked;
        private string? onColor = "primary", offColor = "border", knobColor = "white", borderColor = "border";
        private float borderWidth;

        // 손잡이 위치 0(왼쪽)~1(오른쪽). 움직이는 동안은 시작 시각과 출발 위치로 계산한다
        private float knob, slideFrom;
        private long slideStart;
        private System.Windows.Forms.Timer? slideTimer;
        private bool leftDown;   // 왼쪽 버튼으로 누름(오른쪽 클릭으로는 안 바뀌게)
        #endregion

        #region Constructor
        /// <summary>DvToggle 을 만든다.</summary>
        public DvToggle()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);   // 빠르게 두 번 눌러도 두 번 바뀌게
            TabStop = true;
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            leftDown = e.Button == MouseButtons.Left;
            base.OnMouseDown(e);
        }

        /// <inheritdoc/>
        protected override void OnClick(EventArgs e)
        {
            if (leftDown) { leftDown = false; Checked = !Checked; }
            base.OnClick(e);
        }

        /// <inheritdoc/>
        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space) Checked = !Checked;
            base.OnKeyUp(e);
        }

        /// <inheritdoc/>
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }

        /// <inheritdoc/>
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            var track = SKRect.Create(Width, Height);
            DrawSwitch(canvas, theme, track, knob, Util.ToColor(offColor), Util.ToColor(onColor), Util.ToColor(borderColor), borderWidth * DpiScale, Util.ToColor(knobColor), true);

            if (Focused && ShowFocusCues)   // 키보드로 옮겼을 때만. 켜짐 색(primary)과 겹치지 않게 글자색으로
            {
                float fw = 2 * DpiScale;
                var rr = track; rr.Inflate(-fw / 2F, -fw / 2F);
                using var p = new SKPaint { Color = theme.Text, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = fw };
                canvas.DrawRoundRect(rr, rr.Height / 2F, rr.Height / 2F, p);
            }
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing) slideTimer?.Dispose();
            base.Dispose(disposing);
        }
        #endregion

        #region Method
        /// <summary>트랙·테두리·손잡이를 그린다(그리드 켜짐/꺼짐 칸과 같이 쓴다). knob 0(꺼짐)~1(켜짐), 트랙 색은 그 비율로 섞는다.</summary>
        internal static void DrawSwitch(SKCanvas canvas, DvTheme theme, SKRect track, float knob, SKColor cOff, SKColor cOn, SKColor cBorder, float borderPx, SKColor cKnob, bool shadow)
        {
            float r = track.Height / 2F;
            using (var p = new SKPaint { Color = Lerp(cOff, cOn, knob), IsAntialias = true })
                canvas.DrawRoundRect(track, r, r, p);

            if (borderPx > 0 && cBorder.Alpha > 0)
            {
                var rb = track; rb.Inflate(-borderPx / 2F, -borderPx / 2F);   // 선이 트랙 안쪽에 오도록
                using var p = new SKPaint { Color = cBorder, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = borderPx };
                canvas.DrawRoundRect(rb, rb.Height / 2F, rb.Height / 2F, p);
            }

            // 손잡이: 안쪽 영역 폭의 절반인 둥근 막대(Going GoOnOff 방식). 여백은 높이에 비례해 어떤 크기에서도 비율 유지
            var inner = track; inner.Inflate(-track.Height * 0.1F, -track.Height * 0.1F);
            float kw = inner.Width / 2F, kr = inner.Height / 2F;
            var rtKnob = SKRect.Create(inner.Left + kw * knob, inner.Top, kw, inner.Height);
            float h = track.Height;
            if (shadow)   // 옮겨 흐리게 칠한 그림자(MaskFilter: ImageFilter 그림자와 같은 그림인데 훨씬 빠르다). 진하기는 손잡이 불투명도를 따른다
            {
                float dy = h * 0.04F, dx = theme.ShadowOffsetY > 0 ? dy * theme.ShadowOffsetX / theme.ShadowOffsetY : 0;   // 테마 그림자와 같은 방향(오른쪽 아래)
                using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, h * 0.06F);
                using var ps = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(90 * cKnob.Alpha / 255)), MaskFilter = blur };
                var rs = rtKnob; rs.Offset(dx, dy);
                canvas.DrawRoundRect(rs, kr, kr, ps);
            }
            using (var p = new SKPaint { IsAntialias = true })
            {
                p.Shader = SKShader.CreateLinearGradient(new SKPoint(0, rtKnob.Top), new SKPoint(0, rtKnob.Bottom),
                                                         [cKnob, Oklab.ShiftLightness(cKnob, -0.03F)], SKShaderTileMode.Clamp);   // 아래로 아주 옅게 어두워짐
                canvas.DrawRoundRect(rtKnob, kr, kr, p);
            }
            if (!shadow)   // 그림자 대신 옅은 테두리: 흰 손잡이가 옅은 꺼짐 트랙에 묻히지 않게(흐림 필터보다 싸다)
            {
                var rk = rtKnob; rk.Inflate(-0.5F, -0.5F);
                using var p = new SKPaint { Color = SKColors.Black.WithAlpha(40), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
                canvas.DrawRoundRect(rk, rk.Height / 2F, rk.Height / 2F, p);
            }
        }

        private void StartSlide()
        {
            float target = isChecked ? 1 : 0;
            if (DesignMode || !IsHandleCreated || !Visible) { slideTimer?.Stop(); knob = target; Invalidate(); return; }

            if (slideTimer is null)
            {
                slideTimer = new System.Windows.Forms.Timer { Interval = 10 };   // 시스템 틱(~15.6ms)보다 작게: 15 면 틱 경계에 걸려 가끔 한 틱(30ms)을 건너뛴다
                slideTimer.Tick += (_, _) =>
                {
                    float t = Math.Min(1F, (float)Stopwatch.GetElapsedTime(slideStart).TotalMilliseconds / 200F);   // 200ms
                    float e = 1 - (1 - t) * (1 - t) * (1 - t);   // 끝에서 감속(ease-out cubic): 타이머가 고르지 않아도 덜 끊겨 보인다
                    float to = isChecked ? 1 : 0;
                    knob = slideFrom + (to - slideFrom) * e;
                    if (t >= 1) slideTimer.Stop();
                    Invalidate(); Update();   // 바로 그린다(WM_PAINT 는 우선순위가 낮아 밀리면 프레임이 빠진다)
                };
            }
            slideFrom = knob;
            slideStart = Stopwatch.GetTimestamp();   // TickCount64 는 해상도가 ~15.6ms 라 위치가 들쭉날쭉해진다
            slideTimer.Start();
        }

        private static SKColor Lerp(SKColor a, SKColor b, float t) => new(
            (byte)(a.Red + (b.Red - a.Red) * t), (byte)(a.Green + (b.Green - a.Green) * t),
            (byte)(a.Blue + (b.Blue - a.Blue) * t), (byte)(a.Alpha + (b.Alpha - a.Alpha) * t));
        #endregion
    }
}
