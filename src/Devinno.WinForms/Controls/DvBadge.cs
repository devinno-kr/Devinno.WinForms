using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 상태 배지(운전·경보·정지·주의 등). <see cref="Control.Padding"/> 을 뺀 영역에 맞춘 알약 모양을 <see cref="BadgeColor"/> 를 옅게 깔아 칠하고,
    /// 그 위에 같은 색으로 점과 글자를 가운데에 그린다.
    /// </summary>
    [ToolboxItem(true)]
    public class DvBadge : DvControl
    {
        #region Properties
        /// <summary>배지 색(색 문자열). 점·글자는 이 색, 바탕은 이 색을 옅게(14%) 칠한다.</summary>
        [Category("Appearance"), Description("배지 색"), DefaultValue("success")]
        public string? BadgeColor
        {
            get => badgeColor;
            set { value = Util.Normalize(value); if (badgeColor != value) { badgeColor = value; Invalidate(); } }
        }

        /// <summary>쓰지 않는다. 글자는 <see cref="BadgeColor"/> 로 그린다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new string? TextColor { get => base.TextColor; set => base.TextColor = value; }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(64, 24);
        #endregion

        #region Member Variables
        private string? badgeColor = "success";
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

            var c = Util.ToColor(badgeColor);
            var pad = Padding;
            var rt = new SKRect(pad.Left, pad.Top, Width - pad.Right, Height - pad.Bottom);
            if (rt.Width <= 0 || rt.Height <= 0) return;
            float r = rt.Height / 2F;
            using (var p = new SKPaint { Color = c.WithAlpha((byte)(c.Alpha * 0.14F)), IsAntialias = true })
                canvas.DrawRoundRect(rt, r, r, p);

            // 점은 원 아이콘을 글자 크기의 절반으로(아이콘·글자 묶음 배치를 그대로 쓴다)
            float px = FontPx;
            Util.DrawTextIcon(canvas, Text, Util.ToFontFamily(FontName), px, FontStyle, "fa-circle", px * 0.5F, DvIconPosition.Left, Util.DefaultIconGap(px),
                              rt, c, ContentAlignment.MiddleCenter, false);
        }
        #endregion
    }
}
