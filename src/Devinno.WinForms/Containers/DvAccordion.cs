using System.ComponentModel;
using System.Windows.Forms.Layout;

namespace Devinno.WinForms.Containers
{
    /// <summary>
    /// 칸(<see cref="DvAccordionSection"/>)들을 위에서 아래로 쌓는 컨테이너. 칸마다 따로 펼치고 접으며, 넘치면 스크롤된다.
    /// 칸의 순서는 <see cref="Control.Controls"/> 순서(앞이 위)이고, 너비는 아코디언 폭에 맞춘다.
    /// 접힌 칸끼리는 붙어 구분선 하나로 이어지고, 펼친 칸은 위아래로 <see cref="Gap"/> 만큼 떨어져 따로 선다.
    /// </summary>
    /// <remarks>
    /// 디자이너: 처음 놓으면 칸 2개가 생기고, 우클릭 "칸 추가"로 늘린다(칸 삭제는 칸을 고르고 Delete). 아코디언에는 칸만 놓을 수 있고, 컨트롤은 칸 몸통에 놓는다.
    /// </remarks>
    [ToolboxItem(true), Designer("Devinno.WinForms.Containers.DvAccordionDesigner, Devinno.WinForms")]
    public class DvAccordion : DvScrollablePanel
    {
        #region Properties
        /// <summary>펼친 칸 위아래 간격(px, 96 DPI 기준). 접힌 칸끼리는 간격 없이 붙는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Layout"), Description("펼친 칸 위아래 간격(접힌 칸끼리는 붙는다)"), DefaultValue(12)]
        public int Gap
        {
            get => gap;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                if (gap != value) { gap = value; PerformLayout(); }
            }
        }

        /// <inheritdoc/>
        public override LayoutEngine LayoutEngine => StackLayout.Instance;

        /// <inheritdoc/>
        protected override Size DefaultSize => new(220, 300);
        #endregion

        #region Member Variables
        private int gap = 12;
        #endregion

        #region Method
        // 칸을 Controls 순서대로 위에서 아래로(스크롤 위치 반영). 둘 다 접힌 이웃은 붙이고, 그 밖엔 간격. 칸이 아닌 자식은 건드리지 않는다
        private sealed class StackLayout : LayoutEngine
        {
            public static readonly StackLayout Instance = new();

            public override bool Layout(object container, LayoutEventArgs args)
            {
                var a = (DvAccordion)container;
                // 아코디언이 안 보일 땐 칸의 Visible 도 false 라 구분할 수 없다
                var list = a.Controls.OfType<DvAccordionSection>().Where(s => !a.Visible || s.Visible).ToList();
                int g = (int)Math.Round(a.gap * a.DeviceDpi / 96F), w = Math.Max(0, a.ClientSize.Width - a.Padding.Horizontal);
                var d = a.DisplayRectangle;   // 스크롤 위치·Padding 반영
                int y = d.Y;
                bool joinPrev = false;
                for (int i = 0; i < list.Count; i++)
                {
                    var s = list[i];
                    bool joinNext = i + 1 < list.Count && !s.Expanded && !list[i + 1].Expanded;
                    s.SetJoin(joinPrev, joinNext);
                    s.SetBounds(d.X, y, w, 0, BoundsSpecified.Location | BoundsSpecified.Width);
                    y += s.Height + (joinNext ? 0 : g);
                    joinPrev = joinNext;
                }
                return false;
            }
        }
        #endregion
    }
}
