using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 원형 게이지. 12시 방향에서 시계 방향으로 값만큼 둥근 막대를 채우고, 가운데에 값과 단위를 쓴다.
    /// 링은 <see cref="Control.Padding"/> 을 뺀 영역의 짧은 변에 맞춘다(기본 여백 3). 경보 표시는 앱에서 <see cref="BarColor1"/>·<see cref="DvControl.TextColor"/> 를 바꿔서 한다.
    /// </summary>
    [ToolboxItem(true), DefaultProperty(nameof(Value))]
    public class DvGauge : DvControl
    {
        #region Properties
        /// <summary>값. 범위를 벗어나도 글자는 그대로 쓰고, 막대는 범위 끝까지만 채운다.</summary>
        [Category("Behavior"), Description("값"), DefaultValue(0D)]
        public double Value
        {
            get => value;
            set { if (this.value != value) { this.value = value; Invalidate(); } }
        }

        /// <summary>막대가 비는 값.</summary>
        [Category("Behavior"), Description("최솟값"), DefaultValue(0D)]
        public double Minimum
        {
            get => minimum;
            set { if (minimum != value) { minimum = value; Invalidate(); } }
        }

        /// <summary>막대가 다 차는 값. <see cref="Minimum"/> 이하이면 막대를 그리지 않는다.</summary>
        [Category("Behavior"), Description("최댓값"), DefaultValue(100D)]
        public double Maximum
        {
            get => maximum;
            set { if (maximum != value) { maximum = value; Invalidate(); } }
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

        /// <summary>단위(예: °C, %). 값 오른쪽에 <see cref="UnitFontSize"/>(비우면 값 글자의 절반) 크기, 보조 글자색(subtext)으로 쓴다. 띄우려면 앞에 공백을 넣는다.</summary>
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

        /// <summary>막대 색(색 문자열). <see cref="BarColor2"/> 가 있으면 왼쪽→오른쪽 그라데이션의 시작 색.</summary>
        [Category("Appearance"), Description("막대 색"), DefaultValue("primary")]
        public string? BarColor1
        {
            get => barColor1;
            set { value = Util.Normalize(value); if (barColor1 != value) { barColor1 = value; Invalidate(); } }
        }

        /// <summary>그라데이션 끝 색(색 문자열). 비우면 <see cref="BarColor1"/> 한 색.</summary>
        [Category("Appearance"), Description("막대 그라데이션 끝 색"), DefaultValue(null)]
        public string? BarColor2
        {
            get => barColor2;
            set { value = Util.Normalize(value); if (barColor2 != value) { barColor2 = value; Invalidate(); } }
        }

        /// <summary>빈 부분(트랙) 색(색 문자열).</summary>
        [Category("Appearance"), Description("트랙 색"), DefaultValue("border")]
        public string? TrackColor
        {
            get => trackColor;
            set { value = Util.Normalize(value); if (trackColor != value) { trackColor = value; Invalidate(); } }
        }

        /// <summary>막대 두께(px, 96 DPI 기준). 0 이면 링을 그리지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("막대 두께"), DefaultValue(10F)]
        public float BarWidth
        {
            get => barWidth;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                if (barWidth != value) { barWidth = value; Invalidate(); }
            }
        }

        /// <summary>쓰지 않는다. 가운데 글자는 <see cref="Value"/>·<see cref="Unit"/> 로 정한다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [AllowNull]
        public override string Text { get => base.Text; set => base.Text = value; }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(104, 104);

        /// <summary>기본 안쪽 여백 3 — 링이 컨트롤 테두리에 붙지 않게.</summary>
        protected override Padding DefaultPadding => new(3);
        #endregion

        #region Member Variables
        private double value, minimum, maximum = 100;
        private string? format = "0", unit, barColor1 = "primary", barColor2, trackColor = "border";
        private string? unitFontSize;
        private float barWidth = 10;
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            var pad = Padding;
            var area = new SKRect(pad.Left, pad.Top, Width - pad.Right, Height - pad.Bottom);
            float bw = barWidth * DpiScale;
            float d = Math.Min(area.Width, area.Height);
            var ring = SKRect.Create(area.MidX - d / 2F, area.MidY - d / 2F, d, d);
            ring.Inflate(-bw / 2F, -bw / 2F);   // 획이 컨트롤 안에 오도록

            if (bw > 0 && ring.Width > 0)
            {
                var cTrack = Util.ToColor(trackColor);
                if (cTrack.Alpha > 0)
                {
                    using var p = new SKPaint { Color = cTrack, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = bw };
                    canvas.DrawOval(ring, p);
                }

                double frac = maximum > minimum ? (value - minimum) / (maximum - minimum) : 0;
                float sweep = double.IsNaN(frac) ? 0 : (float)(Math.Clamp(frac, 0, 1) * 360);
                if (sweep > 0)
                {
                    using var p = new SKPaint { Color = Util.ToColor(barColor1), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = bw, StrokeCap = SKStrokeCap.Round };
                    if (barColor2 != null)
                        p.Shader = SKShader.CreateLinearGradient(new SKPoint(ring.Left, 0), new SKPoint(ring.Right, 0),
                                                                 [Util.ToColor(barColor1), Util.ToColor(barColor2)], SKShaderTileMode.Clamp);
                    if (sweep >= 360) canvas.DrawOval(ring, p); else canvas.DrawArc(ring, -90, sweep, false, p);
                }
            }

            DrawValue(canvas, area);
        }
        #endregion

        #region Method

        // 단위 글자(px): 정했으면 그 크기, 비우면 값 글자의 절반
        private float UnitPx => unitFontSize != null ? Util.ToFontSize(unitFontSize) * DeviceDpi / 72F : FontPx / 2F;
        // 값(FontSize)과 단위(UnitFontSize)를 한 기준선에 맞춰, 묶음을 area(링과 같은 중심) 가운데에 쓴다
        private void DrawValue(SKCanvas canvas, SKRect area)
        {
            string text = value.ToString(format);
            string family = Util.ToFontFamily(FontName);
            float px = FontPx, upx = UnitPx;

            var sv = Util.MeasureText(text, family, px, FontStyle);
            var su = Util.MeasureText(unit, family, upx, FontStyle);
            float x = area.MidX - (sv.Width + su.Width) / 2F;
            float top = area.MidY - sv.Height / 2F;   // 값 줄 상자를 세로 가운데에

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
