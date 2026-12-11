using System.ComponentModel;

namespace Devinno.WinForms.Controls
{
    /// <summary>세로 범위 슬라이더. 아래가 최솟값(<see cref="DvSliderCore.Reverse"/> 면 위).</summary>
    [ToolboxItem(true)]
    public class DvRangeSliderV : DvRangeSliderBase
    {
        /// <inheritdoc/>
        protected override Size DefaultSize => new(36, 200);

        private protected override bool Vertical => true;
    }
}
