using System.ComponentModel;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 색 선택: [제목 | ■ #RRGGBB]. 값 칸을 누르면 <see cref="Dialogs.DvColorPickerBox"/> 가 떠서 고른다.
    /// 색은 불투명으로 다룬다(투명도를 넣으면 버린다).
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
    public class DvColorPicker : DvValueControl
    {
        #region Properties
        /// <summary>값(불투명). 투명도는 버린다. 바뀌면 <see cref="ValueChanged"/>.</summary>
        [Category("Behavior"), Description("색")]
        public Color Value
        {
            get => value;
            set
            {
                value = Color.FromArgb(value.R, value.G, value.B);
                if (this.value.ToArgb() == value.ToArgb()) return;
                this.value = value;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        #endregion

        #region Event
        /// <summary><see cref="Value"/> 가 바뀌었을 때.</summary>
        public event EventHandler? ValueChanged;
        #endregion

        #region Member Variables
        private const float SwatchPad = 6;   // 96 DPI 기준 px
        private Color value = Color.White;
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            base.OnDraw(canvas, theme);
            var box = Areas().Box;
            float k = SwatchPad * DpiScale, h = box.Height - k * 2;
            if (h <= 0 || box.Width < h + k * 2) return;
            var sw = SKRect.Create(box.Left + k, box.Top + k, h * 1.6F, h);
            if (sw.Right > box.Right - k) sw.Right = box.Right - k;
            InputBox.Draw(canvas, sw, ValueText, "border", 1, theme.CornerSmall, DpiScale);
        }
        #endregion

        #region Method
        private bool ShouldSerializeValue() => value.ToArgb() != Color.White.ToArgb();
        private void ResetValue() => Value = Color.White;

        private protected override string ValueText => $"#{value.R:X2}{value.G:X2}{value.B:X2}";

        private protected override void OnBoxClick()
        {
            if (!Enabled || DesignMode) return;
            if (InputDialogs.ColorBox.ShowColorPicker(Title ?? "색 선택", value) is { } c) Value = c;
        }
        #endregion
    }
}
