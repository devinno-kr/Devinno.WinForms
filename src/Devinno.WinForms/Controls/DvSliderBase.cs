using System.ComponentModel;

namespace Devinno.WinForms.Controls
{
    /// <summary><see cref="DvSliderH"/>·<see cref="DvSliderV"/> 의 공통 부분: 손잡이 하나로 <see cref="Value"/> 를 고른다. 최솟값부터 손잡이까지 채운다.</summary>
    [ToolboxItem(false), DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
    public abstract class DvSliderBase : DvSliderCore
    {
        /// <summary>값. 범위 밖이면 범위 끝으로 맞춘다. 바뀌면 <see cref="ValueChanged"/> 가 발생한다(코드로 바꿔도, 끄는 동안 계속).</summary>
        /// <exception cref="ArgumentOutOfRangeException">NaN 일 때.</exception>
        [Category("Behavior"), Description("값"), DefaultValue(0D)]
        public double Value
        {
            get => value;
            set
            {
                if (double.IsNaN(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "NaN 은 넣을 수 없습니다.");
                value = ClampToRange(value);
                if (this.value == value) return;
                this.value = value;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary><see cref="Value"/> 가 바뀌면 발생한다.</summary>
        public event EventHandler? ValueChanged;

        private double value;

        private protected override int KnobCount => 1;
        private protected override double GetKnob(int index) => value;
        private protected override void SetKnob(int index, double value) => Value = value;
        private protected override (double from, double to) FillRange => (Minimum, value);
    }
}
