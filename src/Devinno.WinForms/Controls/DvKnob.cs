using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 돌려서 값을 고르는 노브. 바깥 호(270°, 왼쪽 아래가 최솟값)에 최솟값부터 값까지 채우고, 노브 면의 지시선이 값 위치를 가리킨다. 가운데에 값과 단위를 쓴다.
    /// 모양은 Devinno.UI 노브와 같다(호 두께·면·글자가 크기에 비례, 면의 홈 무늬가 값과 함께 돈다).
    /// </summary>
    /// <remarks>
    /// 마우스: 원 안 아무 데나 눌러 중심을 축으로 돌린다. 누른 순간 값이 튀지 않고 돌린 각도만큼 바뀌며, 양 끝에서 멈춘다(최댓값에서 최솟값으로 넘어가지 않는다).
    /// 키: 화살표 = <see cref="Tick"/>(없으면 범위의 1%)만큼(위·오른쪽 = 증가), Home/End = 양 끝. 휠은 받지 않는다(HMI 에서 화면을 굴리다 값이 바뀌지 않게).
    /// 원은 <see cref="Control.Padding"/> 을 뺀 영역의 짧은 변에 맞춘다. 값 글자는 <see cref="DvControl.FontSize"/>, 단위 글자는 <see cref="UnitFontSize"/> 크기 그대로다(노브 크기를 따라 바뀌지 않는다).
    /// </remarks>
    [ToolboxItem(true), DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
    public class DvKnob : DvControl
    {
        #region Const
        private const float StartAngle = 135F, SweepAngle = 270F;   // 왼쪽 아래 → 시계 방향 → 오른쪽 아래
        #endregion

        #region Properties
        /// <summary>값. 범위 밖이면 범위 끝으로 맞춘다. 바뀌면 <see cref="ValueChanged"/> 가 발생한다(코드로 바꿔도, 돌리는 동안 계속).</summary>
        /// <exception cref="ArgumentOutOfRangeException">NaN 일 때.</exception>
        [Category("Behavior"), Description("값"), DefaultValue(0D)]
        public double Value
        {
            get => value;
            set
            {
                if (double.IsNaN(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "NaN 은 넣을 수 없습니다.");
                value = ClampToRange(value);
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

        /// <summary>최댓값. 바꾸면 값을 범위 안으로 옮긴다. <see cref="Minimum"/> 보다 작으면(설정 도중) 옮기지 않는다.</summary>
        [Category("Behavior"), Description("최댓값"), DefaultValue(100D)]
        public double Maximum
        {
            get => maximum;
            set { if (maximum != value) { maximum = value; Value = this.value; Invalidate(); } }
        }

        /// <summary>마우스·키로 바꿀 때의 간격(<see cref="Minimum"/> 기준). 비우면 연속. 코드로 넣는 값은 맞추지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Behavior"), Description("간격(비우면 연속)"), DefaultValue(null)]
        public double? Tick
        {
            get => tick;
            set
            {
                if (value is double v && !(v > 0)) throw new ArgumentOutOfRangeException(nameof(value), value, "간격은 0 보다 커야 합니다.");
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

        /// <summary>단위(예: %, rpm). 값 오른쪽에 <see cref="UnitFontSize"/>(비우면 값 글자의 절반) 크기, 보조 글자색(subtext)으로 쓴다. 띄우려면 앞에 공백을 넣는다.</summary>
        [Category("Appearance"), Description("단위"), DefaultValue(null)]
        public string? Unit
        {
            get => unit;
            set { value = Util.Normalize(value); if (unit != value) { unit = value; Invalidate(); } }
        }

        /// <summary>단위 글자 크기(<see cref="DvControl.FontSize"/> 와 같은 형식: md, 12pt, 12px …). 비우면 값 글자(<see cref="DvControl.FontSize"/>)의 절반.</summary>
        /// <exception cref="ArgumentException">형식이 맞지 않거나 0 이하일 때.</exception>
        [Category("Appearance"), Description("단위 글자 크기(비우면 글자 크기의 절반)")]
        [TypeConverter(typeof(FontSizeConverter)), DefaultValue(null)]
        public string? UnitFontSize
        {
            get => unitFontSize;
            set
            {
                value = Util.Normalize(value);
                if (value != null && !Util.TryParseFontSize(value, out _))
                    throw new ArgumentException($"글자 크기 형식이 아닙니다: \"{value}\" (예: md, 12pt, 12px)", nameof(value));
                if (unitFontSize != value) { unitFontSize = value; Invalidate(); }
            }
        }

        /// <summary>가운데에 값을 쓸지.</summary>
        [Category("Appearance"), Description("값 글자 쓰기"), DefaultValue(true)]
        public bool ValueDraw
        {
            get => valueDraw;
            set { if (valueDraw != value) { valueDraw = value; Invalidate(); } }
        }

        /// <summary>바깥 호의 채움과 노브 지시선 색(색 문자열).</summary>
        [Category("Appearance"), Description("채움 색"), DefaultValue("primary")]
        public string? BarColor
        {
            get => barColor;
            set { value = Util.Normalize(value); if (barColor != value) { barColor = value; Invalidate(); } }
        }

        /// <summary>바깥 호의 빈 부분 색(색 문자열).</summary>
        [Category("Appearance"), Description("트랙 색"), DefaultValue("border")]
        public string? TrackColor
        {
            get => trackColor;
            set { value = Util.Normalize(value); if (trackColor != value) { trackColor = value; Invalidate(); } }
        }

        /// <summary>노브 면 색(색 문자열). 기본은 바탕(surface)보다 두 단계 떠 보이는 색. 마우스를 올리면 한 단계 밝게, 돌리는 동안 한 단계 어둡게(테마 BrStep).</summary>
        [Category("Appearance"), Description("노브 색"), DefaultValue("surface.br7")]
        public string? KnobColor
        {
            get => knobColor;
            set { value = Util.Normalize(value); if (knobColor != value) { knobColor = value; Invalidate(); } }
        }

        /// <summary>바깥 호 두께(px, 96 DPI 기준). 비우면 노브 크기에 비례(지름 96 에 8). 0 이면 호를 그리지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("호 두께(비우면 크기에 비례)"), DefaultValue(null)]
        public float? BarWidth
        {
            get => barWidth;
            set
            {
                if (value is float v) ArgumentOutOfRangeException.ThrowIfNegative(v);
                if (barWidth != value) { barWidth = value; Invalidate(); }
            }
        }

        /// <summary>쓰지 않는다(값 글자는 <see cref="Value"/>·<see cref="Unit"/>).</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [AllowNull]
        public override string Text { get => base.Text; set => base.Text = value; }

        /// <summary>Tab 키로 포커스를 받을지.</summary>
        [DefaultValue(true)]
        public new bool TabStop { get => base.TabStop; set => base.TabStop = value; }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(120, 120);
        #endregion

        #region Event
        /// <summary><see cref="Value"/> 가 바뀌면 발생한다.</summary>
        public event EventHandler? ValueChanged;

        /// <summary>마우스로 누르기 시작하면 발생한다.</summary>
        public event EventHandler? DragStarted;

        /// <summary>마우스를 떼면(또는 다른 창이 마우스를 가져가면) 발생한다. 장비에 값을 뗄 때만 쓰려면 이 이벤트에서 쓴다(키로 바꾼 값은 값 이벤트만 발생).</summary>
        public event EventHandler? DragCompleted;
        #endregion

        #region Member Variables
        private double value, minimum, maximum = 100;
        private double? tick;
        private string? format = "0", unit, barColor = "primary", trackColor = "border", knobColor = "surface.br7";
        private string? unitFontSize;
        private bool valueDraw = true;
        private float? barWidth;

        private bool dragging, hover;
        private double dragRaw;      // 돌리는 동안의 값(간격 맞추기 전). 간격보다 작게 돌린 것도 쌓이게
        private float? prevAngle;    // 직전 마우스 각도. 중심 가까이에서는 비운다(각도가 튄다)
        #endregion

        #region Constructor
        /// <summary>DvKnob 을 만든다.</summary>
        public DvKnob()
        {
            SetStyle(ControlStyles.Selectable, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);
            TabStop = true;
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override bool IsInputKey(Keys keyData) =>
            (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End || base.IsInputKey(keyData);

        /// <inheritdoc/>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            double step = tick ?? (maximum - minimum) / 100D;
            int d = e.KeyCode switch { Keys.Up or Keys.Right => 1, Keys.Down or Keys.Left => -1, _ => 0 };
            if (d != 0 && step > 0) { Value = Snap(value + d * step); e.Handled = true; }
            else if (e.KeyCode == Keys.Home) { Value = minimum; e.Handled = true; }
            else if (e.KeyCode == Keys.End) { Value = maximum; e.Handled = true; }
            base.OnKeyDown(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && InCircle(e.Location))
            {
                dragging = true;
                dragRaw = value;
                prevAngle = AngleAt(e.Location);
                Invalidate();
                DragStarted?.Invoke(this, EventArgs.Empty);
            }
            base.OnMouseDown(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging)
            {
                var a = AngleAt(e.Location);
                if (a is float now && prevAngle is float before && maximum > minimum)
                {
                    float delta = now - before;
                    if (delta > 180) delta -= 360; else if (delta < -180) delta += 360;   // 9시 방향을 지날 때 -180↔180
                    dragRaw = ClampToRange(dragRaw + delta / SweepAngle * (maximum - minimum));   // 끝에서 멈추고, 되돌리면 바로 따라온다
                    Value = Snap(dragRaw);
                }
                prevAngle = a;
            }
            else SetHover(InCircle(e.Location));
            base.OnMouseMove(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && dragging) EndDrag();
            base.OnMouseUp(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (dragging && !Capture) EndDrag();   // 다른 창이 마우스를 가져감
            base.OnMouseCaptureChanged(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e) { SetHover(false); base.OnMouseLeave(e); }

        /// <inheritdoc/>
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }

        /// <inheritdoc/>
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        /// <inheritdoc/>
        protected override void OnEnabledChanged(EventArgs e) { if (dragging) EndDrag(); SetHover(false); base.OnEnabledChanged(e); }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            // 치수는 지름 96 기준 비율(Devinno.UI WidgetMetrics.Knob)
            var (cp, half) = Circle();
            float k = half * 2F / 96F, stroke = barWidth is float bw ? bw * DpiScale : 8 * k, r = half - stroke;   // r = 호 중심선 반지름(바깥에 획 절반만큼 여유)
            if (r <= 0) return;
            var oval = new SKRect(cp.X - r, cp.Y - r, cp.X + r, cp.Y + r);
            float t = Fraction(value), valueAngle = StartAngle + SweepAngle * t;
            var cFill = Util.ToColor(barColor);

            if (stroke > 0)   // 0 이면 Skia 가 1px 선으로 그리므로 건너뛴다
            using (var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = stroke, Color = Util.ToColor(trackColor) })
            {
                if (p.Color.Alpha > 0) canvas.DrawArc(oval, StartAngle, SweepAngle, false, p);   // 트랙: 끝 각짐
                p.StrokeCap = SKStrokeCap.Round;
                p.Color = cFill;
                if (t > 0 && cFill.Alpha > 0) canvas.DrawArc(oval, StartAngle, SweepAngle * t, false, p);   // 값 호: 끝 둥긂
            }

            float faceR = r - 12 * k;
            if (faceR > 4 * k)
            {
                float depth = theme.IsDark ? 1F : 0.85F;   // 밝은 테마는 그늘을 조금 얕게
                var face = Util.ToColor(knobColor);
                float shift = theme.Hot(dragging, hover);   // 돌리는 동안이 누름
                if (shift != 0 && face.Alpha > 0) face = Oklab.ShiftLightness(face, shift);

                // 면: 그림자(돌릴 수 있다는 단서) + 값과 함께 도는 홈 무늬 + 테두리
                using (var sh = new SKPaint { IsAntialias = true, Color = new SKColor(0, 0, 0, (byte)(0x48 * depth)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4 * k) })
                    canvas.DrawCircle(cp.X, cp.Y + 2 * k, faceR, sh);
                SKColor light = Mix(face, SKColors.White, 0.07F * depth), dark = Mix(face, SKColors.Black, 0.10F * depth);
                using (var sweep = SKShader.CreateSweepGradient(cp, [light, dark, light, dark, light, dark, light, dark, light, dark, light], null, SKShaderTileMode.Repeat, valueAngle, valueAngle + 360F))
                using (var p = new SKPaint { IsAntialias = true, Shader = sweep })
                    canvas.DrawCircle(cp, faceR, p);
                bool darkFace = face.Red * 0.299F + face.Green * 0.587F + face.Blue * 0.114F < 128F;
                using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5F * k, Color = (darkFace ? Mix(face, SKColors.White, 0.18F) : Mix(face, SKColors.Black, 0.14F)).WithAlpha((byte)(face.Alpha / 2)) })   // 테두리는 반투명(면 가장자리만 살짝)
                    canvas.DrawCircle(cp, faceR, rim);

                // 지시선: 면 바깥쪽 캡슐(값 글자와 안 겹침) + 작은 그림자
                float a = valueAngle * MathF.PI / 180F, cos = MathF.Cos(a), sin = MathF.Sin(a);
                using (var ip = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = MathF.Max(3 * k, faceR * 0.16F), StrokeCap = SKStrokeCap.Round, Color = cFill })
                {
                    float x0 = cp.X + cos * faceR * 0.68F, y0 = cp.Y + sin * faceR * 0.68F, x1 = cp.X + cos * faceR * 0.92F, y1 = cp.Y + sin * faceR * 0.92F, o = 0.8F * k;
                    using (var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.2F * k))   // 옮겨 흐리게 칠한 그림자(MaskFilter: ImageFilter 그림자와 같은 그림인데 훨씬 빠르다). 진하기는 지시선 불투명도를 따른다
                    using (var ps = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = ip.StrokeWidth, StrokeCap = SKStrokeCap.Round, Color = new SKColor(0, 0, 0, (byte)(0x90 * depth * cFill.Alpha / 255)), MaskFilter = blur })
                        canvas.DrawLine(x0 + o, y0 + o, x1 + o, y1 + o, ps);
                    canvas.DrawLine(x0, y0, x1, y1, ip);
                }

                if (Focused && ShowFocusCues)   // 키보드로 옮겼을 때만
                {
                    using var fp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2 * DpiScale, Color = Util.ToColor(TextColor) };
                    canvas.DrawCircle(cp, faceR + 3 * k, fp);
                }
            }

            if (valueDraw) DrawValue(canvas, cp, FontPx);
        }
        #endregion

        #region Method

        // 단위 글자(px): 정했으면 그 크기, 비우면 값 글자의 절반
        private float UnitPx => unitFontSize != null ? Util.ToFontSize(unitFontSize) * DeviceDpi / 72F : FontPx / 2F;
        private double ClampToRange(double v) => maximum < minimum ? v : Math.Clamp(v, minimum, maximum);

        private double Snap(double v)
        {
            if (tick is double t) v = Math.Round(minimum + Math.Round((v - minimum) / t) * t, 12);   // 0.1 간격의 0.30000000000000004 같은 오차를 지운다
            return ClampToRange(v);
        }

        private float Fraction(double v)
        {
            double f = maximum > minimum ? (v - minimum) / (maximum - minimum) : 0;
            return double.IsNaN(f) ? 0 : (float)Math.Clamp(f, 0, 1);
        }

        // 중심과 반지름: Padding 을 뺀 영역의 짧은 변
        private (SKPoint Center, float Radius) Circle()
        {
            var pad = Padding;
            var area = new SKRect(pad.Left, pad.Top, Width - pad.Right, Height - pad.Bottom);
            return (new SKPoint(area.MidX, area.MidY), Math.Min(area.Width, area.Height) / 2F);
        }

        private bool InCircle(Point pt)
        {
            var (c, r) = Circle();
            float dx = pt.X - c.X, dy = pt.Y - c.Y;
            return dx * dx + dy * dy <= r * r;
        }

        // 중심에서 본 마우스 각도(도, 3시 = 0, 시계 방향). 중심 가까이면 null
        private float? AngleAt(Point pt)
        {
            var (c, _) = Circle();
            float dx = pt.X - c.X, dy = pt.Y - c.Y;
            float dead = 6 * DpiScale;
            return dx * dx + dy * dy < dead * dead ? null : MathF.Atan2(dy, dx) * 180F / MathF.PI;
        }

        private static SKColor Mix(SKColor a, SKColor b, float t) =>
            new((byte)(a.Red + (b.Red - a.Red) * t), (byte)(a.Green + (b.Green - a.Green) * t), (byte)(a.Blue + (b.Blue - a.Blue) * t), a.Alpha);

        private void SetHover(bool h) { if (hover != h) { hover = h; Invalidate(); } }

        private void EndDrag()
        {
            dragging = false;
            prevAngle = null;
            Invalidate();
            DragCompleted?.Invoke(this, EventArgs.Empty);
        }

        // 값(FontSize)과 단위(UnitFontSize)를 한 기준선에 맞춰 묶음을 가운데에(DvGauge 와 같다)
        private void DrawValue(SKCanvas canvas, SKPoint cp, float px)
        {
            string text = value.ToString(format);
            string family = Util.ToFontFamily(FontName);
            float upx = UnitPx;

            var sv = Util.MeasureText(text, family, px, FontStyle);
            var su = Util.MeasureText(unit, family, upx, FontStyle);
            float x = cp.X - (sv.Width + su.Width) / 2F;
            float top = cp.Y - sv.Height / 2F;

            Util.DrawText(canvas, text, family, px, FontStyle, SKRect.Create(x, top, sv.Width, sv.Height), Util.ToColor(TextColor), ContentAlignment.TopLeft, false);
            if (su.Width > 0)
            {
                float baseline = top - Util.Ascent(family, px, FontStyle);
                Util.DrawText(canvas, unit, family, upx, FontStyle, SKRect.Create(x + sv.Width, baseline + Util.Ascent(family, upx, FontStyle), su.Width, su.Height),
                              Util.ToColor("subtext"), ContentAlignment.TopLeft, false);
            }
        }
        #endregion
    }
}
