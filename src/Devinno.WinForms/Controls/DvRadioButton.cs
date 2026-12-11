using System.ComponentModel;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 묶음에서 하나만 켜지는 <see cref="DvToggleButton"/>. 누르면 켜지기만 하고, 켜지면 같은 부모 안의 다른 DvRadioButton 을 끈다.
    /// </summary>
    /// <remarks>묶음을 나누려면 DvContainer 같은 컨테이너에 따로 담는다(DvRadioBox 와 같은 규칙).</remarks>
    [ToolboxItem(true)]
    public class DvRadioButton : DvToggleButton
    {
        /// <inheritdoc/>
        protected override void OnCheckedChanged(EventArgs e)
        {
            if (Checked && Parent is not null)
                foreach (Control c in Parent.Controls)
                    if (c != this && c is DvRadioButton r) r.Checked = false;
            base.OnCheckedChanged(e);
        }

        private protected override void Toggle() => Checked = true;
    }
}
