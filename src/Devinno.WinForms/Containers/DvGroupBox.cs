using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Margin = System.Windows.Forms.Padding;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Containers
{
    /// <summary>
    /// 테두리 선과 제목으로 자식을 묶는 컨테이너. 제목은 윗선에 걸친다(선이 제목 자리에서 끊긴다).
    /// 몸체·그림자가 없어 카드(<see cref="DvPanel"/>) 안에서 라디오 버튼 묶음 등을 가볍게 나눌 때 쓴다.
    /// </summary>
    /// <remarks>
    /// 자식 배치 영역(Dock 기준) = 컨트롤 − 제목 줄(위) − <see cref="Control.Padding"/>. 제목 줄 높이는 글자 크기로 정한다.
    /// 제목은 <see cref="Control.Text"/>·<see cref="Icon"/> 중 하나라도 있을 때만 생기고, 없으면 윗선이 이어진다.
    /// 그룹 박스 자체는 포커스를 받지 않는다(안의 컨트롤은 Tab 으로 옮겨 다닌다).
    /// </remarks>
    [ToolboxItem(true)]
    public class DvGroupBox : DvContainer
    {
        #region Properties
        /// <summary>제목 아이콘(아이콘 문자열, 예: fa-plug). 글자 크기로 제목 글자 왼쪽에 그린다.</summary>
        [Category("Appearance"), Description("제목 아이콘"), DefaultValue(null)]
        public string? Icon
        {
            get => icon;
            set { value = Util.Normalize(value); if (icon != value) { icon = value; PerformLayout(); Invalidate(); } }
        }

        /// <summary>테두리 색(색 문자열). <see cref="BorderWidth"/> 가 0 이면 그리지 않는다.</summary>
        [Category("Appearance"), Description("테두리 색"), DefaultValue("border.op5")]
        public string? BorderColor
        {
            get => borderColor;
            set { value = Util.Normalize(value); if (borderColor != value) { borderColor = value; Invalidate(); } }
        }

        /// <summary>테두리 두께(px, 96 DPI 기준). 0 이면 테두리 없음.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("테두리 두께(0 이면 없음)"), DefaultValue(1F)]
        public float BorderWidth
        {
            get => borderWidth;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                if (borderWidth != value) { borderWidth = value; Invalidate(); }
            }
        }

        /// <inheritdoc cref="DvControl.FontSize"/>
        /// <remarks>제목 줄 높이가 글자 크기를 따르므로 바꾸면 자식 배치도 다시 한다.</remarks>
        [Category("Appearance"), Description("글자 크기")]
        [TypeConverter(typeof(FontSizeConverter)), DefaultValue("md"), AllowNull]
        public new string FontSize
        {
            get => base.FontSize;
            set { base.FontSize = value; PerformLayout(); }
        }

        /// <summary>자식 배치 영역 = 컨트롤 − 제목 줄 − Padding.</summary>
        public override Rectangle DisplayRectangle
        {
            get
            {
                var r = base.DisplayRectangle;   // 컨트롤 − Padding
                int top = TitlePx();
                return new Rectangle(r.X, r.Y + top, r.Width, Math.Max(0, r.Height - top));
            }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(200, 120);

        /// <inheritdoc/>
        protected override Margin DefaultPadding => new(10);
        #endregion

        #region Member Variables
        private string? icon, borderColor = "border.op5";
        private float borderWidth = 1;
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnTextChanged(EventArgs e)
        {
            PerformLayout();   // 제목 줄이 생기거나 없어지면 자식 영역이 바뀐다
            Invalidate();
            base.OnTextChanged(e);
        }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            float s = DpiScale, bw = borderWidth * s, corner = theme.Corner * s, title = TitlePx();
            var cBorder = Util.ToColor(borderColor);
            var cBack = Util.ToColor(BackgroundColor);
            bool line = bw > 0 && cBorder.Alpha > 0;
            if (!line && cBack.Alpha == 0) { base.OnDraw(canvas, theme); return; }   // 아무것도 안 그리면 디자이너 점선

            // 선이 제목 줄 가운데를 지나고, 컨트롤 안쪽에 온다
            var box = new SKRect(bw / 2F, (title > 0 ? MathF.Floor(title / 2F) : 0) + bw / 2F, Width - bw / 2F, Height - bw / 2F);   // 윗선도 픽셀 경계에 맞춰 흐려지지 않게
            float r = Math.Max(0, corner - bw / 2F);

            if (cBack.Alpha > 0)
            {
                using var p = new SKPaint { Color = cBack, IsAntialias = true };
                canvas.DrawRoundRect(box, r, r, p);
            }

            SKRect rtTitle = SKRect.Empty;
            if (title > 0)
            {
                float px = FontPx, gap = 4 * s;
                string? family = Util.ToFontFamily(FontName);
                var sz = Util.MeasureTextIcon(Text, family, px, FontStyle, icon, px, DvIconPosition.Left, Util.DefaultIconGap(px));
                float x = Math.Max(Padding.Left, corner + gap);   // 글자는 내용과 줄을 맞추되 둥근 모서리 위에는 놓지 않는다
                rtTitle = new SKRect(x, 0, Math.Min(x + sz.Width, Width - Math.Max(Padding.Right, corner + gap)), title);
                Util.DrawTextIcon(canvas, Text, family, px, FontStyle, icon, px, DvIconPosition.Left, Util.DefaultIconGap(px),
                                  rtTitle, Util.ToColor(TextColor), ContentAlignment.MiddleLeft, false);
                rtTitle.Inflate(gap, 0);
            }

            if (line)
            {
                canvas.Save();
                if (!rtTitle.IsEmpty) canvas.ClipRect(rtTitle, SKClipOperation.Difference);   // 제목 자리에서 선을 끊는다
                using var p = new SKPaint { Color = cBorder, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = bw };
                canvas.DrawRoundRect(box, r, r, p);
                canvas.Restore();
            }
        }
        #endregion

        #region Method
        // 제목 줄 높이(px): 글자 크기의 1.5배. 글자·아이콘이 없으면 0
        private int TitlePx() => !string.IsNullOrEmpty(Text) || icon is not null ? (int)Math.Ceiling(FontPx * 1.5F) : 0;
        #endregion
    }
}
