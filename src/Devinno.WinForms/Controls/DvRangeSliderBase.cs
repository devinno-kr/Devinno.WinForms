using System.ComponentModel;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// <see cref="DvRangeSliderH"/>·<see cref="DvRangeSliderV"/> 의 공통 부분: 손잡이 둘로 구간(<see cref="RangeStart"/>~<see cref="RangeEnd"/>)을 고른다. 두 손잡이 사이를 채운다.
    /// 마우스로는 손잡이가 서로를 넘지 못한다. Space 로 키로 움직일 손잡이를 바꾼다.
    /// </summary>
    [ToolboxItem(false), DefaultEvent(nameof(RangeChanged)), DefaultProperty(nameof(RangeStart))]
    public abstract class DvRangeSliderBase : DvSliderCore
    {
        /// <summary>구간 시작. 범위 밖이면 범위 끝으로 맞추고, <see cref="RangeEnd"/> 보다 크게 넣으면 끝도 같이 옮긴다(넣는 순서와 상관없이 맞게).</summary>
        /// <exception cref="ArgumentOutOfRangeException">NaN 일 때.</exception>
        [Category("Behavior"), Description("구간 시작"), DefaultValue(20D)]
        public double RangeStart
        {
            get => start;
            set
            {
                if (double.IsNaN(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "NaN 은 넣을 수 없습니다.");
                value = ClampToRange(value);
                Set(value, Math.Max(end, value));
            }
        }

        /// <summary>구간 끝. 범위 밖이면 범위 끝으로 맞추고, <see cref="RangeStart"/> 보다 작게 넣으면 시작도 같이 옮긴다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">NaN 일 때.</exception>
        [Category("Behavior"), Description("구간 끝"), DefaultValue(80D)]
        public double RangeEnd
        {
            get => end;
            set
            {
                if (double.IsNaN(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "NaN 은 넣을 수 없습니다.");
                value = ClampToRange(value);
                Set(Math.Min(start, value), value);
            }
        }

        /// <summary><see cref="RangeStart"/>·<see cref="RangeEnd"/> 중 하나라도 바뀌면 발생한다(코드로 바꿔도, 끄는 동안 계속).</summary>
        public event EventHandler? RangeChanged;

        private double start = 20, end = 80;

        private void Set(double s, double e)
        {
            if (start == s && end == e) return;
            start = s; end = e;
            Invalidate();
            RangeChanged?.Invoke(this, EventArgs.Empty);
        }

        private protected override int KnobCount => 2;
        private protected override double GetKnob(int index) => index == 0 ? start : end;
        // 마우스·키: 다른 손잡이에서 멈춘다(밀지 않는다)
        private protected override void SetKnob(int index, double value)
        {
            value = ClampToRange(value);
            if (index == 0) Set(Math.Min(value, end), end); else Set(start, Math.Max(value, start));
        }
        private protected override (double from, double to) FillRange => (start, end);
    }
}
