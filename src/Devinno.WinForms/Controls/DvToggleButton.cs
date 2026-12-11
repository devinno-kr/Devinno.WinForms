using System.ComponentModel;
using System.Drawing.Design;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 켜짐/꺼짐이 있는 <see cref="DvButton"/>. 누르면(왼쪽 클릭·Space·Enter) <see cref="Checked"/> 가 바뀐다(<see cref="AutoCheck"/> 를 끄면 Click 만).
    /// 켜지면 몸체를 <see cref="CheckedColor1"/>(→ <see cref="CheckedColor2"/> 왼쪽에서 오른쪽 그라데이션), 테두리를 <see cref="CheckedColor1"/>, 글자를 <see cref="CheckedTextColor"/> 로 칠하고 <see cref="CheckedText"/> 가 있으면 그 글자를 쓴다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(CheckedChanged)), DefaultProperty(nameof(Checked))]
    public class DvToggleButton : DvButton
    {
        #region Properties
        /// <summary>켜짐 여부. 바뀌면 <see cref="CheckedChanged"/> 가 발생한다(코드로 바꿔도).</summary>
        [Category("Appearance"), Description("켜짐"), DefaultValue(false)]
        public bool Checked
        {
            get => isChecked;
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                Invalidate();
                OnCheckedChanged(EventArgs.Empty);
            }
        }

        /// <summary>누르면 <see cref="Checked"/> 를 바꿀지. 끄면 Click 만 발생하고 켜짐은 코드로 정한다(예: 장비가 돌려준 상태로 표시).</summary>
        [Category("Behavior"), Description("누르면 켜짐 바꾸기"), DefaultValue(true)]
        public bool AutoCheck { get; set; } = true;

        /// <summary>켜졌을 때 몸체·테두리 색(색 문자열).</summary>
        [Category("Appearance"), Description("켜짐 색"), DefaultValue("primary")]
        public string? CheckedColor1
        {
            get => checkedColor1;
            set { value = Util.Normalize(value); if (checkedColor1 != value) { checkedColor1 = value; Invalidate(); } }
        }

        /// <summary>켜졌을 때 몸체 그라데이션 끝 색(색 문자열). 비우면 <see cref="CheckedColor1"/> 단색.</summary>
        [Category("Appearance"), Description("켜짐 그라데이션 끝 색"), DefaultValue(null)]
        public string? CheckedColor2
        {
            get => checkedColor2;
            set { value = Util.Normalize(value); if (checkedColor2 != value) { checkedColor2 = value; Invalidate(); } }
        }

        /// <summary>켜졌을 때 글자색(색 문자열).</summary>
        [Category("Appearance"), Description("켜짐 글자색"), DefaultValue("white")]
        public string? CheckedTextColor
        {
            get => checkedTextColor;
            set { value = Util.Normalize(value); if (checkedTextColor != value) { checkedTextColor = value; Invalidate(); } }
        }

        /// <summary>켜졌을 때 글자. 비우면 <see cref="DvButton.Text"/> 그대로.</summary>
        [Category("Appearance"), Description("켜짐 글자(비우면 Text)"), DefaultValue(null)]
        [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", typeof(UITypeEditor))]
        public string? CheckedText
        {
            get => checkedText;
            set { value = string.IsNullOrEmpty(value) ? null : value; if (checkedText != value) { checkedText = value; Invalidate(); } }
        }
        #endregion

        #region Event
        /// <summary><see cref="Checked"/> 가 바뀌면 발생한다.</summary>
        public event EventHandler? CheckedChanged;
        #endregion

        #region Member Variables
        private bool isChecked;
        private string? checkedColor1 = "primary", checkedColor2, checkedTextColor = "white", checkedText;
        #endregion

        #region Override
        /// <summary><see cref="CheckedChanged"/> 를 일으킨다.</summary>
        protected virtual void OnCheckedChanged(EventArgs e) => CheckedChanged?.Invoke(this, e);

        private protected override void OnClicked(EventArgs e)
        {
            if (AutoCheck && (e is not MouseEventArgs m || m.Button == MouseButtons.Left)) Toggle();   // 마우스면 왼쪽만(Space·Enter 는 EventArgs.Empty)
        }

        private protected override (string? fill1, string? fill2, string? border, string? text) Palette()
            => isChecked ? (checkedColor1, checkedColor2, checkedColor1, checkedTextColor) : base.Palette();

        private protected override void DrawContent(SKCanvas canvas, SKRect rt, SKColor color)
            => DrawText(canvas, rt, color, isChecked && checkedText is not null ? checkedText : Text);
        #endregion

        #region Method
        /// <summary>눌렀을 때 켜짐을 어떻게 바꿀지(토글은 뒤집기, 라디오는 켜기).</summary>
        private protected virtual void Toggle() => Checked = !Checked;
        #endregion
    }
}
