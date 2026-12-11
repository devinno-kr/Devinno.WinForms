using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// <see cref="DvProgressH"/>·<see cref="DvProgressV"/> 의 공통 부분. 알약 모양 트랙에 값만큼 채운다(채움은 트랙 모양으로 잘린다).
    /// 가로는 왼쪽→오른쪽, 세로는 아래→위로 차고 <see cref="Reverse"/> 로 뒤집는다.
    /// </summary>
    [ToolboxItem(false), DefaultProperty(nameof(Value))]
    public abstract class DvProgressBase : DvControl
    {
        #region Properties
        /// <summary>값. 범위를 벗어나도 글자는 그대로 쓰고, 채움은 범위 끝까지만.</summary>
        [Category("Behavior"), Description("값"), DefaultValue(0D)]
        public double Value
        {
            get => value;
            set { if (this.value != value) { this.value = value; Invalidate(); } }
        }

        /// <summary>비어 있는 값.</summary>
        [Category("Behavior"), Description("최솟값"), DefaultValue(0D)]
        public double Minimum
        {
            get => minimum;
            set { if (minimum != value) { minimum = value; Invalidate(); } }
        }

        /// <summary>다 차는 값. <see cref="Minimum"/> 이하이면 채우지 않는다.</summary>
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

        /// <summary>단위(예: %). 값 바로 뒤에 같은 크기로 쓴다. 띄우려면 앞에 공백을 넣는다.</summary>
        [Category("Appearance"), Description("단위"), DefaultValue(null)]
        public string? Unit
        {
            get => unit;
            set { value = Util.Normalize(value); if (unit != value) { unit = value; Invalidate(); } }
        }

        /// <summary>값 글자를 가운데에 쓸지. 채움 위 글자는 채움 색에 따라 흰색·검은색 중 읽히는 쪽으로 쓴다.</summary>
        [Category("Appearance"), Description("값 글자 쓰기"), DefaultValue(false)]
        public bool ValueDraw
        {
            get => valueDraw;
            set { if (valueDraw != value) { valueDraw = value; Invalidate(); } }
        }

        /// <summary>채움 색(색 문자열). <see cref="BarColor2"/> 가 있으면 비어 있는 쪽 → 다 찬 쪽 그라데이션의 시작 색.</summary>
        [Category("Appearance"), Description("채움 색"), DefaultValue("primary")]
        public string? BarColor1
        {
            get => barColor1;
            set { value = Util.Normalize(value); if (barColor1 != value) { barColor1 = value; Invalidate(); } }
        }

        /// <summary>그라데이션 끝 색(색 문자열, 트랙 전체 길이 기준). 비우면 <see cref="BarColor1"/> 한 색.</summary>
        [Category("Appearance"), Description("채움 그라데이션 끝 색"), DefaultValue(null)]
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

        /// <summary>채우는 방향을 뒤집을지(가로: 오른쪽→왼쪽, 세로: 위→아래).</summary>
        [Category("Behavior"), Description("방향 뒤집기"), DefaultValue(false)]
        public bool Reverse
        {
            get => reverse;
            set { if (reverse != value) { reverse = value; Invalidate(); } }
        }

        /// <summary>쓰지 않는다. 글자는 <see cref="Value"/>·<see cref="Unit"/> 로 정한다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [AllowNull]
        public override string Text { get => base.Text; set => base.Text = value; }
        #endregion

        #region Member Variables
        private double value, minimum, maximum = 100;
        private string? format = "0", unit, barColor1 = "primary", barColor2, trackColor = "border";
        private bool valueDraw, reverse;
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            var pad = Padding;
            var track = new SKRect(pad.Left, pad.Top, Width - pad.Right, Height - pad.Bottom);
            if (track.Width <= 0 || track.Height <= 0) return;
            float r = Math.Min(track.Width, track.Height) / 2F;
            using var rr = new SKRoundRect(track, r, r);

            var cTrack = Util.ToColor(trackColor);
            if (cTrack.Alpha > 0)
                using (var p = new SKPaint { Color = cTrack, IsAntialias = true }) canvas.DrawRoundRect(rr, p);

            bool vertical = Vertical;
            double frac = maximum > minimum ? (value - minimum) / (maximum - minimum) : 0;
            float t = double.IsNaN(frac) ? 0 : (float)Math.Clamp(frac, 0, 1);
            // 비어 있는 쪽 끝(start)과 다 찬 쪽 끝(end), 그리고 채움 사각형
            SKPoint start, end;
            if (vertical) { start = new(track.MidX, reverse ? track.Top : track.Bottom); end = new(track.MidX, reverse ? track.Bottom : track.Top); }
            else { start = new(reverse ? track.Right : track.Left, track.MidY); end = new(reverse ? track.Left : track.Right, track.MidY); }
            float len = vertical ? track.Height : track.Width;
            var fill = vertical
                ? (reverse ? new SKRect(track.Left, track.Top, track.Right, track.Top + len * t) : new SKRect(track.Left, track.Bottom - len * t, track.Right, track.Bottom))
                : (reverse ? new SKRect(track.Right - len * t, track.Top, track.Right, track.Bottom) : new SKRect(track.Left, track.Top, track.Left + len * t, track.Bottom));

            var c1 = Util.ToColor(barColor1);
            if (t > 0)
            {
                using var p = new SKPaint { Color = c1, IsAntialias = true };
                if (barColor2 != null) p.Shader = SKShader.CreateLinearGradient(start, end, [c1, Util.ToColor(barColor2)], SKShaderTileMode.Clamp);
                int sp = canvas.Save();
                canvas.ClipRoundRect(rr, SKClipOperation.Intersect, true);
                canvas.DrawRect(fill, p);
                canvas.RestoreToCount(sp);
            }

            if (!valueDraw) return;
            string text = value.ToString(format) + unit;
            string family = Util.ToFontFamily(FontName);
            float px = FontPx;
            // 트랙 위는 글자색, 채움 위는 채움 색에 맞춘 흰색·검은색(가운데 색 기준, 그라데이션이면 두 색 평균 명도)
            int s1 = canvas.Save();
            canvas.ClipRect(fill, SKClipOperation.Difference);
            Util.DrawText(canvas, text, family, px, FontStyle, track, Util.ToColor(TextColor), ContentAlignment.MiddleCenter, false);
            canvas.RestoreToCount(s1);
            if (t > 0)
            {
                int s2 = canvas.Save();
                canvas.ClipRect(fill);
                Oklab.ToOklab(c1, out float l1, out _, out _);
                float l = l1;
                if (barColor2 != null) { Oklab.ToOklab(Util.ToColor(barColor2), out float l2, out _, out _); l = (l1 + l2) / 2F; }
                Util.DrawText(canvas, text, family, px, FontStyle, track, l < 0.72F ? SKColors.White : new SKColor(0x1A, 0x1A, 0x1A), ContentAlignment.MiddleCenter, false);
                canvas.RestoreToCount(s2);
            }
        }
        #endregion

        #region Method
        /// <summary>세로 막대인지(파생이 정한다).</summary>
        private protected abstract bool Vertical { get; }
        #endregion
    }
}
