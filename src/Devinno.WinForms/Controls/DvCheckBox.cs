using System.ComponentModel;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 둥근 네모 상자 옆에 글자를 둔 체크박스. 누를 때마다(왼쪽 클릭·Space) 켜짐/꺼짐이 바뀐다.
    /// 꺼지면 <see cref="DvCheckBase.BoxColor"/> 테두리만, 켜지면 <see cref="DvCheckBase.CheckColor"/> 로 채우고 <see cref="MarkColor"/> 로 체크를 긋는다.
    /// </summary>
    [ToolboxItem(true)]
    public class DvCheckBox : DvCheckBase
    {
        #region Properties
        /// <summary>켜졌을 때 체크 표시 색(색 문자열).</summary>
        [Category("Appearance"), Description("체크 표시 색"), DefaultValue("white")]
        public string? MarkColor
        {
            get => markColor;
            set { value = Util.Normalize(value); if (markColor != value) { markColor = value; Invalidate(); } }
        }
        #endregion

        #region Member Variables
        private string? markColor = "white";
        #endregion

        #region Override
        private protected override void Toggle() => Checked = !Checked;

        private protected override void DrawMark(SKCanvas canvas, DvTheme theme, SKRect box, bool isChecked, SKColor boxColor, SKColor checkColor)
            => DrawCheck(canvas, theme, box, isChecked, boxColor, checkColor, Util.ToColor(markColor), DpiScale);

        // 체크 상자 하나(꺼짐 = 테두리만, 켜짐 = 채움 + 꺾은선). 표(DvDataGrid)의 체크 셀·Selector 도 쓴다
        internal static void DrawCheck(SKCanvas canvas, DvTheme theme, SKRect box, bool isChecked, SKColor boxColor, SKColor checkColor, SKColor markColor, float scale)
        {
            float corner = Math.Min(theme.CornerSmall * scale, box.Width / 2F), w = box.Width;
            using var p = new SKPaint { IsAntialias = true };
            if (!isChecked)
            {
                float bw = 2 * scale;
                var r = box; r.Inflate(-bw / 2F, -bw / 2F);   // 선이 상자 안쪽에 오도록
                p.Style = SKPaintStyle.Stroke; p.StrokeWidth = bw; p.Color = boxColor;
                canvas.DrawRoundRect(r, Math.Max(0, corner - bw / 2F), Math.Max(0, corner - bw / 2F), p);
                return;
            }

            p.Color = checkColor;
            canvas.DrawRoundRect(box, corner, corner, p);

            // 체크: 상자에 비례하는 꺾은선(아이콘 글꼴보다 작은 크기에서 또렷하다)
            using var pb = new SKPathBuilder();
            pb.MoveTo(box.Left + w * 0.26F, box.Top + w * 0.52F);
            pb.LineTo(box.Left + w * 0.43F, box.Top + w * 0.68F);
            pb.LineTo(box.Left + w * 0.75F, box.Top + w * 0.35F);
            using var path = pb.Detach();
            p.Style = SKPaintStyle.Stroke; p.StrokeWidth = w * 0.12F; p.StrokeCap = SKStrokeCap.Round; p.StrokeJoin = SKStrokeJoin.Round;
            p.Color = markColor;
            canvas.DrawPath(path, p);
        }
        #endregion
    }
}
