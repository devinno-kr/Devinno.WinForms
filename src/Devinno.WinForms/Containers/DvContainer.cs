using System.ComponentModel;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;
using Devinno.WinForms.Controls;

namespace Devinno.WinForms.Containers
{
    /// <summary>
    /// 자식 컨트롤을 담는 Devinno 컨테이너. VS 디자이너에서 컨트롤을 끌어다 놓을 수 있다.
    /// <see cref="DvControl.BackgroundColor"/> 가 있으면 그 색으로 칠하고, 없으면 부모가 보인다.
    /// </summary>
    [Designer("System.Windows.Forms.Design.ParentControlDesigner, System.Design")]
    [ToolboxItem(true)]
    public class DvContainer : DvControl
    {
        /// <summary>자식 배치 영역 = 몸체 − <see cref="Control.Padding"/>(Dock 이 이 안에 붙는다). Control 은 Padding 을 빼지 않는다(빼는 건 ScrollableControl).</summary>
        public override Rectangle DisplayRectangle
        {
            get
            {
                var p = Padding;
                return new Rectangle(p.Left, p.Top, Math.Max(0, ClientSize.Width - p.Horizontal), Math.Max(0, ClientSize.Height - p.Vertical));
            }
        }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);
            else if (DesignMode)
            {
                // 바탕이 없으면 디자이너에서 영역이 안 보이므로 점선 테두리(표준 Panel 과 같은 방식)
                using var p = new SKPaint { Color = theme.Border, Style = SKPaintStyle.Stroke, PathEffect = SKPathEffect.CreateDash([4, 2], 0) };
                canvas.DrawRect(0.5F, 0.5F, ClientSize.Width - 1, ClientSize.Height - 1, p);   // 파생(DvPanel)은 창보다 클라이언트가 작다
            }
        }
    }
}
