using System.ComponentModel;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 켜짐/꺼짐을 아이콘(과 글자) 색으로 보이는 <see cref="DvIconButton"/>. 왼쪽 클릭·Space 로 바뀌고, 바뀌면 <see cref="CheckedChanged"/> 가 발생한다.
    /// 켜지면 <see cref="OnColor"/>, 꺼지면 <see cref="OffColor"/> 로 아이콘과 글자를 함께 칠한다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(CheckedChanged)), DefaultProperty(nameof(Checked))]
    public class DvIconToggle : DvIconButton
    {
        #region Properties
        /// <summary>켜짐 여부.</summary>
        [Category("Appearance"), Description("켜짐"), DefaultValue(false)]
        public bool Checked
        {
            get => isChecked;
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                Invalidate();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>켜졌을 때 아이콘·글자 색(색 문자열).</summary>
        [Category("Appearance"), Description("켜짐 색"), DefaultValue("primary")]
        public string? OnColor
        {
            get => onColor;
            set { value = Util.Normalize(value); if (onColor != value) { onColor = value; Invalidate(); } }
        }

        /// <summary>꺼졌을 때 아이콘·글자 색(색 문자열).</summary>
        [Category("Appearance"), Description("꺼짐 색"), DefaultValue("subtext")]
        public string? OffColor
        {
            get => offColor;
            set { value = Util.Normalize(value); if (offColor != value) { offColor = value; Invalidate(); } }
        }

        /// <summary>쓰지 않는다. 색은 <see cref="OnColor"/>·<see cref="OffColor"/> 로 정한다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new string? TextColor { get => base.TextColor; set => base.TextColor = value; }
        #endregion

        #region Event
        /// <summary><see cref="Checked"/> 가 바뀌면 발생한다(코드로 바꿔도).</summary>
        public event EventHandler? CheckedChanged;
        #endregion

        #region Member Variables
        private bool isChecked;
        private string? onColor = "primary", offColor = "subtext";
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnClick(EventArgs e)
        {
            if (e is not MouseEventArgs m || m.Button == MouseButtons.Left) Checked = !Checked;   // 마우스면 왼쪽만(Space 는 EventArgs.Empty)
            base.OnClick(e);
        }

        /// <inheritdoc/>
        protected override SKColor ContentColor() => Util.ToColor(isChecked ? onColor : offColor);
        #endregion
    }
}
