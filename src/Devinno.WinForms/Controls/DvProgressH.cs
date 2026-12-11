using System.ComponentModel;

namespace Devinno.WinForms.Controls
{
    /// <summary>가로 진행 막대. 왼쪽→오른쪽으로 찬다(<see cref="DvProgressBase.Reverse"/> 면 반대).</summary>
    [ToolboxItem(true)]
    public class DvProgressH : DvProgressBase
    {
        /// <inheritdoc/>
        protected override Size DefaultSize => new(200, 24);

        private protected override bool Vertical => false;
    }
}
