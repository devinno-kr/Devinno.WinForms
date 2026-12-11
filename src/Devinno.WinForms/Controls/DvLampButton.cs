using System.ComponentModel;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 글자 왼쪽에 램프가 있는 <see cref="DvButton"/>. 램프 모양은 <see cref="DvLamp"/> 와 같다.
    /// 눌러도 램프는 바뀌지 않고 Click 만 발생한다. 램프(<see cref="OnOff"/>)는 코드로 정한다(예: 장비 상태).
    /// </summary>
    [ToolboxItem(true)]
    public class DvLampButton : DvButton
    {
        #region Properties
        /// <summary>램프 켜짐 여부. 바뀌면 <see cref="OnOffChanged"/> 가 발생한다.</summary>
        [Category("Appearance"), Description("램프 켜짐"), DefaultValue(false)]
        public bool OnOff
        {
            get => onOff;
            set
            {
                if (onOff == value) return;
                onOff = value;
                Invalidate();
                OnOffChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <inheritdoc cref="DvLamp.OnColor"/>
        [Category("Appearance"), Description("램프 켜짐 색"), DefaultValue("success")]
        public string? OnColor
        {
            get => onColor;
            set { value = Util.Normalize(value); if (onColor != value) { onColor = value; Invalidate(); } }
        }

        /// <inheritdoc cref="DvLamp.OffColor"/>
        [Category("Appearance"), Description("램프 꺼짐 색"), DefaultValue(DvLamp.OffDefault)]
        public string? OffColor
        {
            get => offColor;
            set { value = Util.Normalize(value); if (offColor != value) { offColor = value; Invalidate(); } }
        }

        /// <inheritdoc cref="DvLamp.LampSize"/>
        [Category("Appearance"), Description("램프 크기"), DefaultValue(16)]
        public int LampSize
        {
            get => lampSize;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
                if (lampSize != value) { lampSize = value; Invalidate(); }
            }
        }

        /// <summary>쓰지 않는다. 아이콘 자리에 램프를 그린다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new string? Icon { get => base.Icon; set => base.Icon = value; }

        /// <summary>쓰지 않는다. 램프는 글자 왼쪽에 둔다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new DvIconPosition IconPosition { get => base.IconPosition; set => base.IconPosition = value; }
        #endregion

        #region Event
        /// <summary><see cref="OnOff"/> 가 바뀌면 발생한다(코드로 바꿔도).</summary>
        public event EventHandler? OnOffChanged;
        #endregion

        #region Member Variables
        private bool onOff;
        private string? onColor = "success", offColor = DvLamp.OffDefault;
        private int lampSize = 16;
        #endregion

        #region Override
        private protected override void DrawContent(SKCanvas canvas, SKRect rt, SKColor color)
        {
            float px = FontPx;
            string family = Util.ToFontFamily(FontName);
            var (rtLamp, rtText, _) = Util.MarkTextLayout(Text, family, px, FontStyle, lampSize * DpiScale, rt, TextAlign);
            DvLamp.DrawLamp(canvas, rtLamp, Util.ToColor(onOff ? onColor : offColor), onOff);
            if (!string.IsNullOrEmpty(Text)) Util.DrawText(canvas, Text, family, px, FontStyle, rtText, color, ContentAlignment.TopLeft, true);
        }
        #endregion
    }
}
