using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 동그란 램프 옆에 글자를 둔 켜짐/꺼짐 표시. 누를 수 없고 포커스도 받지 않는다.
    /// 왼쪽 위가 밝은 둥근 램프로, 켜지면 <see cref="OnColor"/> 에 흰 광택 점, 꺼지면 <see cref="OffColor"/>(기본 회색)에 같은 음영과 옅은 광택 점을 그린다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(OnOffChanged)), DefaultProperty(nameof(OnOff))]
    public class DvLamp : DvControl
    {
        #region Properties
        /// <summary>켜짐 여부. 바뀌면 <see cref="OnOffChanged"/> 가 발생한다.</summary>
        [Category("Appearance"), Description("켜짐"), DefaultValue(false)]
        public bool OnOff
        {
            get => onOff;
            set
            {
                if (onOff == value) return;
                onOff = value;
                Invalidate();
                OnOffChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>켜졌을 때 램프 색(색 문자열).</summary>
        [Category("Appearance"), Description("켜짐 색"), DefaultValue("success")]
        public string? OnColor
        {
            get => onColor;
            set { value = Util.Normalize(value); if (onColor != value) { onColor = value; Invalidate(); } }
        }

        /// <summary>꺼졌을 때 램프 색(색 문자열). 기본은 글자색 계열 회색(테마를 따라 바탕과 대비가 유지된다).</summary>
        [Category("Appearance"), Description("꺼짐 색"), DefaultValue(OffDefault)]
        public string? OffColor
        {
            get => offColor;
            set { value = Util.Normalize(value); if (offColor != value) { offColor = value; Invalidate(); } }
        }

        /// <summary>램프 지름(px, 96 DPI 기준).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Appearance"), Description("램프 크기"), DefaultValue(20)]
        public int LampSize
        {
            get => lampSize;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
                if (lampSize != value) { lampSize = value; Invalidate(); }
            }
        }

        /// <summary>램프와 글자 묶음의 정렬.</summary>
        [Category("Appearance"), Description("정렬"), DefaultValue(ContentAlignment.MiddleLeft)]
        public ContentAlignment TextAlign
        {
            get => textAlign;
            set { if (textAlign != value) { textAlign = value; Invalidate(); } }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(100, 24);
        #endregion

        #region Event
        /// <summary><see cref="OnOff"/> 가 바뀌면 발생한다(코드로 바꿔도).</summary>
        public event EventHandler? OnOffChanged;
        #endregion

        #region Member Variables
        internal const string OffDefault = "subtext.op4";
        private bool onOff;
        private string? onColor = "success", offColor = OffDefault;
        private int lampSize = 20;
        private ContentAlignment textAlign = ContentAlignment.MiddleLeft;
        #endregion

        #region Constructor
        /// <summary>DvLamp 를 만든다.</summary>
        public DvLamp()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
            => DrawLampText(this, canvas, Text, Util.ToColor(onOff ? onColor : offColor), onOff, lampSize, textAlign);
        #endregion

        #region Method
        // DvLamp·DvStateLamp 공통: 바탕, 램프, 글자
        internal static void DrawLampText(DvControl c, SKCanvas canvas, string? text, SKColor color, bool on, int lampSize, ContentAlignment align)
        {
            var back = Util.ToColor(c.BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            float s = c.DeviceDpi / 96F, px = Util.ToFontSize(c.FontSize) * c.DeviceDpi / 72F;
            var pad = c.Padding;
            var rt = new SKRect(pad.Left, pad.Top, c.Width - pad.Right, c.Height - pad.Bottom);
            string family = Util.ToFontFamily(c.FontName);
            var (rtLamp, rtText, _) = Util.MarkTextLayout(text, family, px, c.FontStyle, lampSize * s, rt, align);
            DrawLamp(canvas, rtLamp, color, on);
            if (!string.IsNullOrEmpty(text)) Util.DrawText(canvas, text, family, px, c.FontStyle, rtText, Util.ToColor(c.TextColor), ContentAlignment.TopLeft, true);
        }

        // 램프 하나: 왼쪽 위(광택 점 자리)에서 밝고 가장자리로 어두워지는 원 + 흰 광택 점(Devinno.UI 의 DvLamp 와 같은 자리·크기, 꺼지면 옅게)
        internal static void DrawLamp(SKCanvas canvas, SKRect box, SKColor color, bool on)
        {
            if (color.Alpha == 0) return;
            float r = box.Width / 2F;
            var hi = Oklab.ShiftLightness(color, 0.12F);
            var lo = Oklab.ShiftLightness(color, -0.08F);
            using var p = new SKPaint { IsAntialias = true };
            p.Shader = SKShader.CreateRadialGradient(new SKPoint(box.MidX - r * 0.3F, box.MidY - r * 0.3F), r * 1.3F, [hi, color, lo], [0F, 0.5F, 1F], SKShaderTileMode.Clamp);
            canvas.DrawCircle(box.MidX, box.MidY, r, p);
            p.Shader = null;
            p.Color = new SKColor(255, 255, 255, (byte)(on ? 0x66 : 0x22));   // 꺼짐은 옅게(유리 느낌만)
            using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, r * 0.08F);   // 가장자리만 살짝 풀리게(램프 크기에 비례)
            p.MaskFilter = blur;
            canvas.DrawCircle(box.MidX - r * 0.3F, box.MidY - r * 0.3F, r * 0.35F, p);
        }
        #endregion
    }
}
