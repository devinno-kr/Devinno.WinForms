using System.ComponentModel;

namespace Devinno.WinForms.Controls
{
    /// <summary>세로 진행 막대. 아래→위로 찬다(<see cref="DvProgressBase.Reverse"/> 면 반대).</summary>
    [ToolboxItem(true)]
    public class DvProgressV : DvProgressBase
    {
        /// <inheritdoc/>
        protected override Size DefaultSize => new(24, 200);

        private protected override bool Vertical => true;
    }
}
