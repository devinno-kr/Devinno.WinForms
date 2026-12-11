using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Design;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 글자(와 아이콘)를 보여 주는 라벨. 크기는 고정이고 글자는 그 안에서 정렬된다(넘치면 줄을 접고 잘린다).
    /// <list type="bullet">
    /// <item><see cref="DvControl.BackgroundColor"/>: 컨트롤 영역 전체를 칠한다.</item>
    /// <item><see cref="BoxDraw"/> 가 켜져 있으면 테마 모서리로 둥글린 라벨 상자를 <see cref="LabelColor"/> 로 칠하고 <see cref="BorderColor"/> 로 테두리를 그린다.</item>
    /// </list>
    /// </summary>
    [ToolboxItem(true)]
    public class DvLabel : DvControl
    {
        #region Properties
        /// <summary>글자. 줄바꿈 문자로 여러 줄을 쓸 수 있다.</summary>
        [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", typeof(UITypeEditor))]
        [AllowNull]
        public override string Text { get => base.Text; set => base.Text = value; }

        /// <summary>글자(와 아이콘 묶음)의 정렬.</summary>
        [Category("Appearance"), Description("글자 정렬"), DefaultValue(ContentAlignment.MiddleLeft)]
        public ContentAlignment TextAlign
        {
            get => textAlign;
            set { if (textAlign != value) { textAlign = value; Invalidate(); } }
        }

        /// <summary>아이콘(아이콘 문자열, 예: fa-bell). 글자 크기로 그린다. 비우거나 찾을 수 없으면 글자만.</summary>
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

        /// <summary>라벨 상자를 그릴지. 기본 false.</summary>
        [Category("Appearance"), Description("라벨 상자 그리기"), DefaultValue(false)]
        public bool BoxDraw
        {
            get => boxDraw;
            set { if (boxDraw != value) { boxDraw = value; Invalidate(); } }
        }

        /// <summary>라벨 상자 색(색 문자열). <see cref="BoxDraw"/> 가 켜져 있을 때 쓴다. 비우면 칠하지 않는다.</summary>
        [Category("Appearance"), Description("라벨 상자 색"), DefaultValue("surface.ev7")]
        public string? LabelColor
        {
            get => labelColor;
            set { value = Util.Normalize(value); if (labelColor != value) { labelColor = value; Invalidate(); } }
        }

        /// <summary>라벨 상자 테두리 색(색 문자열). <see cref="BoxDraw"/> 가 켜져 있고 <see cref="BorderWidth"/> 가 0 보다 클 때 쓴다.</summary>
        [Category("Appearance"), Description("라벨 상자 테두리 색"), DefaultValue("border")]
        public string? BorderColor
        {
            get => borderColor;
            set { value = Util.Normalize(value); if (borderColor != value) { borderColor = value; Invalidate(); } }
        }

        /// <summary>라벨 상자 테두리 두께(px, 96 DPI 기준). 0 이면 테두리 없음.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("라벨 상자 테두리 두께(0 이면 없음)"), DefaultValue(0F)]
        public float BorderWidth
        {
            get => borderWidth;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                if (borderWidth != value) { borderWidth = value; Invalidate(); }
            }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(100, 23);
        #endregion

        #region Member Variables
        private ContentAlignment textAlign = ContentAlignment.MiddleLeft;
        private DvIconPosition iconPosition;
        private bool boxDraw;
        private string? icon, labelColor = "surface.ev7", borderColor = "border";
        private float borderWidth;
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnTextChanged(EventArgs e)
        {
            Invalidate();
            base.OnTextChanged(e);
        }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            if (boxDraw) DrawBox(canvas, theme);

            var pad = Padding;
            var rt = new SKRect(pad.Left, pad.Top, Width - pad.Right, Height - pad.Bottom);
            float px = FontPx;
            Util.DrawTextIcon(canvas, Text, Util.ToFontFamily(FontName), px, FontStyle, icon, px, iconPosition, Util.DefaultIconGap(px),
                              rt, Util.ToColor(TextColor), textAlign);
        }
        #endregion

        #region Method
        private void DrawBox(SKCanvas canvas, DvTheme theme)
        {
            var box = SKRect.Create(Width, Height);
            float corner = theme.Corner * DpiScale;

            var fill = Util.ToColor(labelColor);
            if (fill.Alpha > 0)
            {
                using var p = new SKPaint { Color = fill, IsAntialias = true };
                canvas.DrawRoundRect(box, corner, corner, p);
            }

            var border = Util.ToColor(borderColor);
            if (borderWidth > 0 && border.Alpha > 0)
            {
                float bw = borderWidth * DpiScale;
                var r = box; r.Inflate(-bw / 2F, -bw / 2F);   // 선이 상자 안쪽에 오도록
                using var p = new SKPaint { Color = border, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = bw };
                canvas.DrawRoundRect(r, Math.Max(0, corner - bw / 2F), Math.Max(0, corner - bw / 2F), p);
            }
        }
        #endregion
    }
}
