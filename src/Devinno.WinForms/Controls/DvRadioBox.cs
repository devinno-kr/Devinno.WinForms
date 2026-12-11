using System.ComponentModel;
using Devinno.WinForms.Themes;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 동그라미 옆에 글자를 둔 라디오 버튼. 누르면(왼쪽 클릭·Space) 켜지기만 하고, 켜지면 같은 부모 안의 다른 DvRadioBox 를 끈다.
    /// 꺼지면 <see cref="DvCheckBase.BoxColor"/> 테두리, 켜지면 <see cref="DvCheckBase.CheckColor"/> 테두리와 가운데 점.
    /// </summary>
    /// <remarks>묶음을 나누려면 DvContainer 같은 컨테이너에 따로 담는다(WinForms RadioButton 과 같은 규칙).</remarks>
    [ToolboxItem(true)]
    public class DvRadioBox : DvCheckBase
    {
        #region Override
        /// <inheritdoc/>
        protected override void OnCheckedChanged(EventArgs e)
        {
            if (Checked && Parent is not null)
                foreach (Control c in Parent.Controls)
                    if (c != this && c is DvRadioBox r) r.Checked = false;
            base.OnCheckedChanged(e);
        }

        private protected override void Toggle() => Checked = true;

        private protected override void DrawMark(SKCanvas canvas, DvTheme theme, SKRect box, bool isChecked, SKColor boxColor, SKColor checkColor)
        {
            float bw = 2 * DpiScale;
            using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = bw, Color = isChecked ? checkColor : boxColor };
            canvas.DrawCircle(box.MidX, box.MidY, (box.Width - bw) / 2F, p);   // 선이 상자 안쪽에 오도록
            if (!isChecked) return;
            p.Style = SKPaintStyle.Fill;
            canvas.DrawCircle(box.MidX, box.MidY, box.Width * 0.25F, p);
        }
        #endregion
    }
}
