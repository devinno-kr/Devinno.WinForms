using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Globalization;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 바늘 계기. 7시~5시(270°) 가는 호 안쪽에 구간 띠·눈금·눈금 숫자를 두고, 바늘이 값을 가리킨다. 아래 빈 곳에 값과 단위를 쓴다.
    /// 값이 <see cref="Ranges"/> 의 구간 안이면 바늘 끝과 값 글자를 그 구간 색으로 쓴다. 표시 전용(입력 없음).
    /// </summary>
    [ToolboxItem(true), DefaultProperty(nameof(Value))]
    public class DvMeter : DvControl
    {
        private const float StartAngle = 135F, SweepAngle = 270F;

        #region Properties
        /// <summary>값. 범위를 벗어나도 글자는 그대로 쓰고, 바늘은 범위 끝에서 멈춘다.</summary>
        [Category("Behavior"), Description("값"), DefaultValue(0D)]
        public double Value
        {
            get => value;
            set { if (this.value != value) { this.value = value; Invalidate(); } }
        }

        /// <summary>눈금 시작 값.</summary>
        [Category("Behavior"), Description("최솟값"), DefaultValue(0D)]
        public double Minimum
        {
            get => minimum;
            set { if (minimum != value) { minimum = value; Invalidate(); } }
        }

        /// <summary>눈금 끝 값. <see cref="Minimum"/> 이하이면 눈금·구간을 그리지 않고 바늘은 시작에 둔다.</summary>
        [Category("Behavior"), Description("최댓값"), DefaultValue(100D)]
        public double Maximum
        {
            get => maximum;
            set { if (maximum != value) { maximum = value; Invalidate(); } }
        }

        /// <summary>큰 눈금 간격(숫자를 함께 쓴다). 0 이면 큰 눈금과 숫자를 그리지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작거나 NaN 일 때.</exception>
        [Category("Behavior"), Description("큰 눈금 간격(숫자 포함), 0 = 없음"), DefaultValue(10D)]
        public double GraduationLarge
        {
            get => gradLarge;
            set { CheckStep(value); if (gradLarge != value) { gradLarge = value; Invalidate(); } }
        }

        /// <summary>작은 눈금 간격. 0 이면 그리지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작거나 NaN 일 때.</exception>
        [Category("Behavior"), Description("작은 눈금 간격, 0 = 없음"), DefaultValue(2D)]
        public double GraduationSmall
        {
            get => gradSmall;
            set { CheckStep(value); if (gradSmall != value) { gradSmall = value; Invalidate(); } }
        }

        /// <summary>구간 목록. 실행 중에 항목 값을 바꿨으면 Invalidate 를 부른다.</summary>
        [Category("Behavior"), Description("구간 목록"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvMeterRange> Ranges
        {
            get => ranges;
            set { ranges = value ?? []; Invalidate(); }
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

        /// <summary>단위(예: bar, %). 값 오른쪽에 <see cref="UnitFontSize"/>(비우면 값 글자의 절반) 크기, 보조 글자색(subtext)으로 쓴다. 띄우려면 앞에 공백을 넣는다.</summary>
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

        /// <summary>바늘·가운데 축 색(색 문자열).</summary>
        [Category("Appearance"), Description("바늘 색"), DefaultValue("text")]
        public string? NeedleColor
        {
            get => needleColor;
            set { value = Util.Normalize(value); if (needleColor != value) { needleColor = value; Invalidate(); } }
        }

        /// <summary>바늘 끝(앞 40%) 색(색 문자열). 값이 구간 안이면 구간 색을 쓴다.</summary>
        [Category("Appearance"), Description("바늘 끝 색"), DefaultValue("danger")]
        public string? NeedleTipColor
        {
            get => needleTipColor;
            set { value = Util.Normalize(value); if (needleTipColor != value) { needleTipColor = value; Invalidate(); } }
        }

        /// <summary>바깥 호 색(색 문자열).</summary>
        [Category("Appearance"), Description("호 색"), DefaultValue("border")]
        public string? TrackColor
        {
            get => trackColor;
            set { value = Util.Normalize(value); if (trackColor != value) { trackColor = value; Invalidate(); } }
        }

        /// <summary>쓰지 않는다. 글자는 <see cref="Value"/>·<see cref="Unit"/> 로 정한다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [AllowNull]
        public override string Text { get => base.Text; set => base.Text = value; }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(150, 150);
        #endregion

        #region Member Variables
        private double value, minimum, maximum = 100, gradLarge = 10, gradSmall = 2;
        private List<DvMeterRange> ranges = [];
        private string? format = "0", unit, needleColor = "text", needleTipColor = "danger", trackColor = "border";
        private string? unitFontSize;
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            // 치수는 Devinno.UI 게이지(기준 크기 120)를 짧은 변에 비례
            var pad = Padding;
            var area = new SKRect(pad.Left, pad.Top, Width - pad.Right, Height - pad.Bottom);
            float size = Math.Min(area.Width, area.Height);
            if (size <= 0) return;
            float s = size / 120F, cx = area.MidX, cy = area.MidY;
            float radius = size / 2F - 8 * s;
            double range = maximum - minimum;
            bool scale = range > 0;
            bool labels = scale && gradLarge > 0;
            float Angle(double v) => StartAngle + (float)((v - minimum) / range) * SweepAngle;

            // 바깥 호(가는 중립선)
            float trackW = 1.5F * s;
            using (var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = trackW, Color = Util.ToColor(trackColor) })
                canvas.DrawArc(Oval(cx, cy, radius), StartAngle, SweepAngle, false, p);

            // 구간 띠: 호와 틈을 둔 안쪽
            if (scale)
            {
                float zoneW = 4.5F * s, zr = radius - trackW / 2F - 2 * s - zoneW / 2F;
                foreach (var z in ranges)
                {
                    float a0 = (float)Math.Clamp((z.From - minimum) / range, 0, 1), a1 = (float)Math.Clamp((z.To - minimum) / range, 0, 1);
                    if (!(a1 > a0)) continue;
                    using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = zoneW, Color = Util.ToColor(z.Color) };
                    canvas.DrawArc(Oval(cx, cy, zr), StartAngle + a0 * SweepAngle, (a1 - a0) * SweepAngle, false, p);
                }
            }

            // 눈금선·눈금 숫자 → 바늘(실제 계기처럼 바늘이 맨 위)
            var tickColor = Util.ToColor("subtext");
            if (scale)
            {
                using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, Color = tickColor };
                p.StrokeWidth = Math.Max(1, s);
                foreach (var v in Ticks(gradSmall)) Tick(canvas, p, cx, cy, Angle(v), radius - 8 * s, radius - 12 * s);
                p.StrokeWidth = Math.Max(1, 2 * s);
                foreach (var v in Ticks(gradLarge)) Tick(canvas, p, cx, cy, Angle(v), radius - 8 * s, radius - 16 * s);
            }

            string family = Util.ToFontFamily(FontName);
            if (labels)
            {
                float lpx = Math.Max(9 * DpiScale, radius * 0.15F);
                float lr = radius - 16 * s - lpx * 0.95F;
                string fmt = "F" + Decimals(gradLarge);
                foreach (var v in Ticks(gradLarge))
                {
                    float a = Angle(v) * MathF.PI / 180F;
                    string t = v.ToString(fmt, CultureInfo.InvariantCulture);
                    var sz = Util.MeasureText(t, family, lpx, FontStyle);
                    Util.DrawText(canvas, t, family, lpx, FontStyle,
                                  SKRect.Create(cx + MathF.Cos(a) * lr - sz.Width / 2F, cy + MathF.Sin(a) * lr - sz.Height / 2F, sz.Width, sz.Height),
                                  tickColor, ContentAlignment.MiddleCenter, false);
                }
            }

            var zone = ZoneColor();
            double f = scale ? (value - minimum) / range : 0;
            DrawNeedle(canvas, cx, cy, radius - 8 * s, StartAngle + (float)(double.IsNaN(f) ? 0 : Math.Clamp(f, 0, 1)) * SweepAngle,
                       Util.ToColor(needleColor), zone ?? Util.ToColor(needleTipColor), s);

            // 값: 호 아래 빈 곳, 눈금 숫자가 있으면 더 아래·조금 작게
            float px = FontPx;
            DrawValue(canvas, family, px, cx, cy + radius * (labels ? 0.82F : 0.55F), zone ?? Util.ToColor(TextColor));
        }
        #endregion

        #region Method

        // 단위 글자(px): 정했으면 그 크기, 비우면 값 글자의 절반
        private float UnitPx => unitFontSize != null ? Util.ToFontSize(unitFontSize) * DeviceDpi / 72F : FontPx / 2F;
        private static void CheckStep(double v)
        {
            if (!(v >= 0)) throw new ArgumentOutOfRangeException(nameof(v), v, "0 이상이어야 합니다(0 = 없음).");
        }

        private static SKRect Oval(float cx, float cy, float r) => new(cx - r, cy - r, cx + r, cy + r);

        private static void Tick(SKCanvas canvas, SKPaint p, float cx, float cy, float deg, float r0, float r1)
        {
            float a = deg * MathF.PI / 180F, c = MathF.Cos(a), sn = MathF.Sin(a);
            canvas.DrawLine(cx + c * r0, cy + sn * r0, cx + c * r1, cy + sn * r1, p);
        }

        // 눈금 값: min + k·step (부동소수 누적 오차 없이, 끝 눈금 포함). 최대 1001 개
        private IEnumerable<double> Ticks(double step)
        {
            if (!(step > 0) || !(maximum > minimum)) yield break;
            double n = Math.Min(Math.Floor((maximum - minimum) / step + 1e-9), 1000);
            for (int k = 0; k <= n; k++) yield return Math.Round(minimum + k * step, 9);
        }

        // 눈금 숫자 소수 자릿수 = 간격의 소수 자릿수(최대 6)
        private static int Decimals(double step)
        {
            string t = ((decimal)step).ToString(CultureInfo.InvariantCulture);
            int dot = t.IndexOf('.');
            return dot < 0 ? 0 : Math.Min(6, t.Length - dot - 1);
        }

        // 값이 든 첫 구간의 색(경계 포함)
        private SKColor? ZoneColor()
        {
            foreach (var z in ranges)
                if (value >= z.From && value <= z.To) return Util.ToColor(z.Color);
            return null;
        }

        // 끝으로 가늘어지는 바늘(앞 40% 강조색) + 축(바늘색 원). 축 가운데는 뚫어 뒤가 보이게
        private static void DrawNeedle(SKCanvas canvas, float cx, float cy, float length, float deg, SKColor needle, SKColor tip, float s)
        {
            canvas.Save();
            using (var hb = new SKPathBuilder())
            {
                hb.AddCircle(cx, cy, 2.5F * s, SKPathDirection.Clockwise);
                using var hole = hb.Detach();
                canvas.ClipPath(hole, SKClipOperation.Difference, true);
            }

            float a = deg * MathF.PI / 180F;
            var dir = new SKPoint(MathF.Cos(a), MathF.Sin(a));
            var nrm = new SKPoint(-dir.Y, dir.X);
            float half = 3.5F * s, tail = 10 * s, tailHalf = 1.5F * s;

            using (var pb = new SKPathBuilder())
            {
                pb.MoveTo(cx + dir.X * length, cy + dir.Y * length);
                pb.LineTo(cx + nrm.X * half, cy + nrm.Y * half);
                pb.LineTo(cx - dir.X * tail + nrm.X * tailHalf, cy - dir.Y * tail + nrm.Y * tailHalf);
                pb.LineTo(cx - dir.X * tail - nrm.X * tailHalf, cy - dir.Y * tail - nrm.Y * tailHalf);
                pb.LineTo(cx - nrm.X * half, cy - nrm.Y * half);
                pb.Close();
                using var path = pb.Detach();
                using var p = new SKPaint { IsAntialias = true };
                if (length > 0)
                    p.Shader = SKShader.CreateRadialGradient(new SKPoint(cx, cy), length, [needle, needle, tip, tip], [0F, 0.6F, 0.61F, 1F], SKShaderTileMode.Clamp);
                else p.Color = needle;
                canvas.DrawPath(path, p);
            }

            using (var p = new SKPaint { IsAntialias = true, Color = needle }) canvas.DrawCircle(cx, cy, 6 * s, p);
            canvas.Restore();
        }

        // 값(FontSize)과 단위(UnitFontSize, subtext)를 baseline 에 맞춰 cx 가운데에
        private void DrawValue(SKCanvas canvas, string family, float px, float cx, float baseline, SKColor color)
        {
            string text = value.ToString(format);
            float upx = UnitPx;
            var sv = Util.MeasureText(text, family, px, FontStyle);
            var su = Util.MeasureText(unit, family, upx, FontStyle);
            float x = cx - (sv.Width + su.Width) / 2F;

            Util.DrawText(canvas, text, family, px, FontStyle, SKRect.Create(x, baseline + Util.Ascent(family, px, FontStyle), sv.Width, sv.Height), color, ContentAlignment.TopLeft, false);
            if (su.Width > 0)
                Util.DrawText(canvas, unit, family, upx, FontStyle, SKRect.Create(x + sv.Width, baseline + Util.Ascent(family, upx, FontStyle), su.Width, su.Height),
                              Util.ToColor("subtext"), ContentAlignment.TopLeft, false);
        }
        #endregion
    }
}
