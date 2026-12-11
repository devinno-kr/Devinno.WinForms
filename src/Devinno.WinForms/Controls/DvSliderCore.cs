using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 슬라이더(<see cref="DvSliderBase"/>)·범위 슬라이더(<see cref="DvRangeSliderBase"/>) 의 공통 부분: 막대, 손잡이(1개 또는 2개), 마우스·키 입력.
    /// 막대(<see cref="BarWidth"/>) 위에 채움(<see cref="BarColor"/>)을 긋고, 손잡이는 <see cref="KnobColor"/> 원에 <see cref="BarColor"/> 테두리.
    /// </summary>
    /// <remarks>
    /// 마우스: 막대 아무 데나 누르면 가까운 손잡이가 그 자리로 오고(손잡이 위를 누르면 그대로 잡는다), 끄는 동안 따라온다(쥔 손잡이는 조금 커진다)(<see cref="DragStarted"/>·<see cref="DragCompleted"/>).
    /// 키: 화살표 = <see cref="Tick"/>(없으면 범위의 1%)만큼, Home/End = 양 끝. 휠은 받지 않는다(HMI 에서 화면을 굴리다 값이 바뀌지 않게).
    /// 가로는 왼쪽이 최솟값, 세로는 아래가 최솟값이고 <see cref="Reverse"/> 로 뒤집는다.
    /// </remarks>
    [ToolboxItem(false)]
    public abstract class DvSliderCore : DvControl
    {
        #region Properties
        /// <summary>최솟값. 바꾸면 손잡이 값을 범위 안으로 옮긴다.</summary>
        [Category("Behavior"), Description("최솟값"), DefaultValue(0D)]
        public double Minimum
        {
            get => minimum;
            set { if (minimum != value) { minimum = value; ClampKnobs(); Invalidate(); } }
        }

        /// <summary>최댓값. 바꾸면 손잡이 값을 범위 안으로 옮긴다. <see cref="Minimum"/> 보다 작으면(설정 도중) 옮기지 않는다.</summary>
        [Category("Behavior"), Description("최댓값"), DefaultValue(100D)]
        public double Maximum
        {
            get => maximum;
            set { if (maximum != value) { maximum = value; ClampKnobs(); Invalidate(); } }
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

        /// <summary>단위(예: %). 값 바로 뒤에 같은 크기로 쓴다.</summary>
        [Category("Appearance"), Description("단위"), DefaultValue(null)]
        public string? Unit
        {
            get => unit;
            set { value = Util.Normalize(value); if (unit != value) { unit = value; Invalidate(); } }
        }

        /// <summary>손잡이 옆에 값을 쓸지(가로: 손잡이 위, 세로: 손잡이 오른쪽). 그만큼 자리를 쓰므로 가로는 높이를 60 정도로 늘린다.</summary>
        [Category("Appearance"), Description("값 글자 쓰기"), DefaultValue(false)]
        public bool ValueDraw
        {
            get => valueDraw;
            set { if (valueDraw != value) { valueDraw = value; Invalidate(); } }
        }

        /// <summary>최솟값 쪽을 뒤집을지(가로: 오른쪽, 세로: 위가 최솟값).</summary>
        [Category("Behavior"), Description("방향 뒤집기"), DefaultValue(false)]
        public bool Reverse
        {
            get => reverse;
            set { if (reverse != value) { reverse = value; Invalidate(); } }
        }

        /// <summary>채움과 손잡이 테두리 색(색 문자열).</summary>
        [Category("Appearance"), Description("채움 색"), DefaultValue("primary")]
        public string? BarColor
        {
            get => barColor;
            set { value = Util.Normalize(value); if (barColor != value) { barColor = value; Invalidate(); } }
        }

        /// <summary>빈 막대 색(색 문자열).</summary>
        [Category("Appearance"), Description("막대 색"), DefaultValue("border")]
        public string? TrackColor
        {
            get => trackColor;
            set { value = Util.Normalize(value); if (trackColor != value) { trackColor = value; Invalidate(); } }
        }

        /// <summary>손잡이 안쪽 색(색 문자열). 마우스를 올리면 한 단계 밝게, 끄는 동안 한 단계 어둡게(테마 BrStep).</summary>
        [Category("Appearance"), Description("손잡이 색"), DefaultValue("surface")]
        public string? KnobColor
        {
            get => knobColor;
            set { value = Util.Normalize(value); if (knobColor != value) { knobColor = value; Invalidate(); } }
        }

        /// <summary>막대 두께(px, 96 DPI 기준). 0 이면 막대를 그리지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("막대 두께"), DefaultValue(6F)]
        public float BarWidth
        {
            get => barWidth;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                if (barWidth != value) { barWidth = value; Invalidate(); }
            }
        }

        /// <summary>손잡이 지름(px, 96 DPI 기준). 터치 패널이면 키운다(컨트롤 두께도 같이).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Appearance"), Description("손잡이 지름"), DefaultValue(24)]
        public int KnobSize
        {
            get => knobSize;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
                if (knobSize != value) { knobSize = value; Invalidate(); }
            }
        }

        /// <summary>쓰지 않는다(값 글자는 <see cref="ValueDraw"/>).</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [AllowNull]
        public override string Text { get => base.Text; set => base.Text = value; }

        /// <summary>Tab 키로 포커스를 받을지.</summary>
        [DefaultValue(true)]
        public new bool TabStop { get => base.TabStop; set => base.TabStop = value; }
        #endregion

        #region Event
        /// <summary>마우스로 누르기 시작하면 발생한다.</summary>
        public event EventHandler? DragStarted;

        /// <summary>마우스를 떼면(또는 다른 창이 마우스를 가져가면) 발생한다. 장비에 값을 뗄 때만 쓰려면 이 이벤트에서 쓴다(키로 바꾼 값은 값 이벤트만 발생).</summary>
        public event EventHandler? DragCompleted;
        #endregion

        #region Member Variables
        private double minimum, maximum = 100;
        private double? tick;
        private string? format = "0", unit, barColor = "primary", trackColor = "border", knobColor = "surface";
        private bool valueDraw, reverse;
        private float barWidth = 6;
        private int knobSize = 24;

        private bool dragging;
        private int grab;   // 손잡이를 잡은 자리 → 손잡이 중심(막대 방향, px). 손잡이를 눌러도 튀지 않게
        private int dragKnob = -1, hoverKnob = -1, activeKnob;   // dragKnob -1 = 겹친 손잡이를 아직 못 고름(끄는 방향으로 정한다)
        #endregion

        #region Constructor
        /// <summary>DvSliderCore 를 만든다.</summary>
        private protected DvSliderCore()
        {
            SetStyle(ControlStyles.Selectable, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);
            TabStop = true;
        }
        #endregion

        #region Abstract
        /// <summary>세로 슬라이더인지.</summary>
        private protected abstract bool Vertical { get; }
        /// <summary>손잡이 개수(1 또는 2, 2 면 0 = 시작·1 = 끝).</summary>
        private protected abstract int KnobCount { get; }
        /// <summary>손잡이 값.</summary>
        private protected abstract double GetKnob(int index);
        /// <summary>마우스·키로 손잡이 값을 바꾼다(범위·다른 손잡이를 넘지 않게 맞추는 건 파생이).</summary>
        private protected abstract void SetKnob(int index, double value);
        /// <summary>채울 구간(값).</summary>
        private protected abstract (double from, double to) FillRange { get; }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override bool IsInputKey(Keys keyData) =>
            (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End || base.IsInputKey(keyData);

        /// <inheritdoc/>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            int i = Math.Min(activeKnob, KnobCount - 1);
            double step = tick ?? (maximum - minimum) / 100D;
            // 화살표는 화면 방향대로: 막대 방향의 두 키는 그쪽 끝으로, 나머지 두 키는 위·오른쪽 = 증가
            int d = e.KeyCode switch
            {
                Keys.Right => Vertical ? 1 : reverse ? -1 : 1,
                Keys.Left => Vertical ? -1 : reverse ? 1 : -1,
                Keys.Up => !Vertical ? 1 : reverse ? -1 : 1,
                Keys.Down => !Vertical ? -1 : reverse ? 1 : -1,
                _ => 0,
            };
            if (d != 0 && step > 0) { SetKnob(i, Snap(GetKnob(i) + d * step)); e.Handled = true; }
            else if (e.KeyCode == Keys.Home) { SetKnob(i, minimum); e.Handled = true; }
            else if (e.KeyCode == Keys.End) { SetKnob(i, maximum); e.Handled = true; }
            else if (e.KeyCode == Keys.Space && KnobCount > 1) { activeKnob = 1 - i; Invalidate(); e.Handled = true; }   // 범위: 키로 움직일 손잡이 바꾸기
            base.OnKeyDown(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                double pv = ValueAt(e.Location);
                int hit = HitKnob(e.Location);
                dragKnob = hit >= 0 && (KnobCount == 1 || GetKnob(0) != GetKnob(1)) ? hit : Pick(pv, e.Location);
                grab = 0;
                if (hit >= 0)   // 손잡이 위: 그 자리를 잡는다(값 그대로)
                {
                    var c = PointAt(GetKnob(hit));
                    grab = (int)Math.Round(Vertical ? c.Y - e.Y : c.X - e.X);
                    if (dragKnob >= 0) activeKnob = dragKnob;
                }
                else if (dragKnob >= 0) { activeKnob = dragKnob; SetKnob(dragKnob, Snap(pv)); }
                dragging = true;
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
                double pv = ValueAt(Vertical ? new Point(e.X, e.Y + grab) : new Point(e.X + grab, e.Y));
                if (dragKnob < 0)   // 겹친 손잡이: 처음 움직이는 쪽으로 고른다
                {
                    double v = GetKnob(0);
                    if (pv == v) { base.OnMouseMove(e); return; }
                    dragKnob = activeKnob = pv > v ? KnobCount - 1 : 0;
                }
                SetKnob(dragKnob, Snap(pv));
            }
            else SetHover(HitKnob(e.Location));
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
        protected override void OnMouseLeave(EventArgs e) { SetHover(-1); base.OnMouseLeave(e); }

        /// <inheritdoc/>
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }

        /// <inheritdoc/>
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        /// <inheritdoc/>
        protected override void OnEnabledChanged(EventArgs e) { if (dragging) EndDrag(); SetHover(-1); base.OnEnabledChanged(e); }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            float s = DpiScale, kr = knobSize * s / 2F, bw = barWidth * s;
            var (a, b) = Track();
            var cBar = Util.ToColor(barColor);

            using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = bw };
            if (bw > 0)
            {
                p.Color = Util.ToColor(trackColor);
                if (p.Color.Alpha > 0) canvas.DrawLine(a, b, p);
                var (f0, f1) = FillRange;
                var p0 = PointAt(f0); var p1 = PointAt(f1);
                p.Color = cBar;
                if (cBar.Alpha > 0 && p0 != p1) canvas.DrawLine(p0, p1, p);
            }

            // 손잡이: 움직일 손잡이(activeKnob)를 나중에 그려 겹치면 위에 오게
            float ring = knobSize * s * 0.125F;
            var cKnob = Util.ToColor(knobColor);
            for (int n = 0; n < KnobCount; n++)
            {
                int i = KnobCount > 1 && n == KnobCount - 1 ? activeKnob : KnobCount > 1 ? 1 - activeKnob : 0;
                var c = PointAt(GetKnob(i));
                bool held = dragging && dragKnob == i;
                float shift = theme.Hot(held, hoverKnob == i);
                float g = held ? 1.15F : 1F;   // 쥐는 동안 키움(손가락에 가려도 테두리가 보이게)
                p.Style = SKPaintStyle.Fill;
                p.Color = shift != 0 && cKnob.Alpha > 0 ? Oklab.ShiftLightness(cKnob, shift) : cKnob;
                float d = 2 * kr * g, dy = d * 0.1F, dx = theme.ShadowOffsetY > 0 ? dy * theme.ShadowOffsetX / theme.ShadowOffsetY : 0;   // 그림자: 테마 방향, 손잡이 크기 비례. 어두운 배경에서도 보이게 DvToggle 보다 멀고 넓게(막대 끝 여백이 이만큼 잡혀 있다)
                byte sa = (byte)Math.Clamp(theme.Shadow.Alpha * 1.5F, 90, 255);   // 테마 그림자 농도 비례: 다크(#99)는 진하게, 라이트·HMI 는 최소 90
                using (var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, d * 0.1F))   // 옮겨 흐리게 칠한 그림자(MaskFilter: ImageFilter 그림자와 같은 그림인데 훨씬 빠르다). 진하기는 손잡이 불투명도를 따른다
                using (var ps = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(sa * p.Color.Alpha / 255)), MaskFilter = blur })
                    canvas.DrawCircle(c.X + dx, c.Y + dy, kr * g, ps);
                canvas.DrawCircle(c, kr * g, p);
                p.Style = SKPaintStyle.Stroke;
                p.StrokeWidth = ring * g;
                p.Color = cBar;
                canvas.DrawCircle(c, (kr - ring / 2F) * g, p);

                if (Focused && ShowFocusCues && i == Math.Min(activeKnob, KnobCount - 1))   // 키보드로 옮겼을 때만, 키로 움직일 손잡이 둘레
                {
                    p.StrokeWidth = 2 * s;
                    p.Color = Util.ToColor(TextColor);
                    canvas.DrawCircle(c, kr * g + 2 * s, p);
                }
            }

            if (valueDraw) DrawValues(canvas);
        }
        #endregion

        #region Method
        /// <summary>범위 안으로(최댓값이 최솟값보다 작으면 그대로).</summary>
        private protected double ClampToRange(double v) => maximum < minimum ? v : Math.Clamp(v, minimum, maximum);

        // 범위가 바뀌면 손잡이를 다시 맞춘다(시작부터: 끝이 시작 아래로 내려가지 않게)
        private void ClampKnobs()
        {
            for (int i = 0; i < KnobCount; i++) SetKnob(i, GetKnob(i));
        }

        private double Snap(double v)
        {
            if (tick is double t) v = Math.Round(minimum + Math.Round((v - minimum) / t) * t, 12);   // 0.1 간격의 0.30000000000000004 같은 오차를 지운다
            return ClampToRange(v);
        }

        // 손잡이 중심이 다니는 선의 양 끝: 최솟값 쪽(a)·최댓값 쪽(b). 끝 손잡이의 그림자(반지름 0.6배: 거리 + 흐림 2σ)·포커스 링까지 컨트롤 안에 들어오게 띄운다
        private (SKPoint a, SKPoint b) Track()
        {
            float s = DpiScale, inset = knobSize * s / 2F * 1.6F;
            var pad = Padding;
            var area = new SKRect(pad.Left, pad.Top, Width - pad.Right, Height - pad.Bottom);
            if (Vertical)
            {
                float cx = valueDraw ? area.Left + Math.Max(inset, (area.Width - LabelWidth()) / 2F) : area.MidX;
                SKPoint top = new(cx, area.Top + inset), bottom = new(cx, Math.Max(area.Top + inset, area.Bottom - inset));
                return reverse ? (top, bottom) : (bottom, top);
            }
            float band = valueDraw ? LabelHeight() : 0;
            float cy = area.Top + band + (area.Height - band) / 2F;
            SKPoint left = new(area.Left + inset, cy), right = new(Math.Max(area.Left + inset, area.Right - inset), cy);
            return reverse ? (right, left) : (left, right);
        }

        private SKPoint PointAt(double v)
        {
            var (a, b) = Track();
            double f = maximum > minimum ? (v - minimum) / (maximum - minimum) : 0;
            float t = double.IsNaN(f) ? 0 : (float)Math.Clamp(f, 0, 1);
            return new SKPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }

        // 마우스 위치를 막대에 내려 값으로(간격 맞추기 전)
        private double ValueAt(Point pt)
        {
            var (a, b) = Track();
            float len = Vertical ? b.Y - a.Y : b.X - a.X;
            double t = len == 0 ? 0 : Math.Clamp((Vertical ? pt.Y - a.Y : pt.X - a.X) / len, 0, 1);
            return maximum > minimum ? minimum + t * (maximum - minimum) : minimum;
        }

        // 누른 자리로 올 손잡이: 가까운 쪽. 두 손잡이가 겹쳐 있으면 누른 쪽으로, 겹친 손잡이 위를 눌렀으면 -1(끄는 방향으로 정한다)
        private int Pick(double pv, Point pt)
        {
            if (KnobCount == 1) return 0;
            double v0 = GetKnob(0), v1 = GetKnob(1);
            if (v0 == v1)
            {
                var c = PointAt(v0);
                float dx = pt.X - c.X, dy = pt.Y - c.Y, kr = knobSize * DpiScale / 2F;
                if (dx * dx + dy * dy <= kr * kr) return -1;
                return pv > v1 ? 1 : 0;
            }
            return Math.Abs(pv - v0) <= Math.Abs(pv - v1) ? 0 : 1;
        }

        // 마우스 아래 손잡이(겹치면 위에 그린 activeKnob), 없으면 -1
        private int HitKnob(Point pt)
        {
            float kr = knobSize * DpiScale / 2F;
            int hit = -1;
            for (int i = 0; i < KnobCount; i++)
            {
                var c = PointAt(GetKnob(i));
                float dx = pt.X - c.X, dy = pt.Y - c.Y;
                if (dx * dx + dy * dy <= kr * kr && (hit < 0 || i == activeKnob)) hit = i;
            }
            return hit;
        }

        private void SetHover(int i) { if (hoverKnob != i) { hoverKnob = i; Invalidate(); } }

        private void EndDrag()
        {
            dragging = false;
            dragKnob = -1;
            Invalidate();
            DragCompleted?.Invoke(this, EventArgs.Empty);
        }

        private string ValueText(double v) => v.ToString(format) + unit;

        private float LabelHeight() => Util.MeasureText("A", Util.ToFontFamily(FontName), FontPx, FontStyle).Height + 4 * DpiScale;

        private float LabelWidth()
        {
            string family = Util.ToFontFamily(FontName);
            float w = Math.Max(Util.MeasureText(ValueText(minimum), family, FontPx, FontStyle).Width, Util.MeasureText(ValueText(maximum), family, FontPx, FontStyle).Width);
            return w + 6 * DpiScale;
        }

        // 가로: 손잡이 위 가운데(컨트롤 밖으로 안 나가게 밀어 넣음), 세로: 손잡이 오른쪽
        private void DrawValues(SKCanvas canvas)
        {
            float s = DpiScale, kr = knobSize * s / 2F;
            string family = Util.ToFontFamily(FontName);
            float px = FontPx;
            var color = Util.ToColor(TextColor);
            var pad = Padding;
            for (int i = 0; i < KnobCount; i++)
            {
                var c = PointAt(GetKnob(i));
                string text = ValueText(GetKnob(i));
                var sz = Util.MeasureText(text, family, px, FontStyle);
                SKRect rt;
                if (Vertical) rt = SKRect.Create(c.X + kr + 6 * s, c.Y - sz.Height / 2F, sz.Width, sz.Height);
                else
                {
                    float x = Math.Clamp(c.X - sz.Width / 2F, pad.Left, Math.Max(pad.Left, Width - pad.Right - sz.Width));
                    rt = SKRect.Create(x, c.Y - kr - 4 * s - sz.Height, sz.Width, sz.Height);
                }
                Util.DrawText(canvas, text, family, px, FontStyle, rt, color, ContentAlignment.TopLeft, false);
            }
        }
        #endregion
    }
}
