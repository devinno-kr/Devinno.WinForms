using System.ComponentModel;

namespace Devinno.WinForms.Controls
{
    /// <summary>가로 범위 슬라이더. 왼쪽이 최솟값(<see cref="DvSliderCore.Reverse"/> 면 오른쪽).</summary>
    [ToolboxItem(true)]
    public class DvRangeSliderH : DvRangeSliderBase
    {
        /// <inheritdoc/>
        protected override Size DefaultSize => new(200, 36);

        private protected override bool Vertical => false;
    }
}
