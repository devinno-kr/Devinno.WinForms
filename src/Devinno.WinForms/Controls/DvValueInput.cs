using System.ComponentModel;
using System.Globalization;
using System.Numerics;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 값 입력(글자): [제목 | 값 | 단위 | 버튼]. 값 칸은 상자 색 배경의 TextBox(치는 대로 반영).
    /// <see cref="DvTheme.TouchMode"/> 면 값 칸을 눌러 화면 키보드로 받는다(다이얼로그 제목 = <see cref="DvValueControl.Title"/>).
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
    public class DvValueInputText : DvValueControl
    {
        /// <summary>값. 바뀌면 <see cref="ValueChanged"/> 가 발생한다(치는 동안 계속).</summary>
        [Category("Behavior"), Description("값"), DefaultValue("")]
        [System.Diagnostics.CodeAnalysis.AllowNull]
        public string Value
        {
            get => value;
            set
            {
                value ??= "";
                if (this.value == value) return;
                this.value = value;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary><see cref="Value"/> 가 바뀌었을 때.</summary>
        public event EventHandler? ValueChanged;

        private string value = "";

        /// <summary>DvValueInputText 를 만든다.</summary>
        public DvValueInputText()
        {
            Editor = new InputEditor(this, () => value, s => Value = s, () =>
            {
                if (InputDialogs.Keyboard.ShowKeyboard(DialogTitle, value) is { } s) Value = s;
            }, live: true);
        }

        private protected override string ValueText => value;
    }

    /// <summary>
    /// 값 입력(숫자)의 바탕. 디자이너에서는 <see cref="DvValueInputInt"/>, <see cref="DvValueInputDouble"/> 을 쓴다.
    /// 값 칸은 상자 색 배경의 TextBox(Enter·포커스 이탈 때 반영, 숫자가 아니거나 범위 밖이면 되돌림).
    /// <see cref="DvTheme.TouchMode"/> 면 값 칸을 눌러 키패드로 받는다(범위 밖이면 키패드가 다시 받는다).
    /// </summary>
    /// <typeparam name="T">숫자 형식</typeparam>
    [ToolboxItem(false), DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
    public abstract class DvValueInputNumber<T> : DvValueControl where T : struct, INumber<T>, IMinMaxValue<T>
    {
        #region Properties
        /// <summary>값. 범위 밖이면 범위 끝으로 맞춘다. 바뀌면 <see cref="ValueChanged"/> 가 발생한다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">NaN 일 때.</exception>
        [Category("Behavior"), Description("값")]
        public T Value
        {
            get => value;
            set
            {
                if (T.IsNaN(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "NaN 은 넣을 수 없습니다.");
                value = T.Clamp(value, Lo, T.Max(Lo, Hi));
                if (this.value == value) return;
                this.value = value;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>최솟값. 비우면 형식의 최솟값. 바꾸면 값을 범위 안으로 옮긴다. 0 이상이면 키패드에 부호 키가 없다.</summary>
        [Category("Behavior"), Description("최솟값(비우면 형식의 최솟값)"), DefaultValue(null)]
        public T? Minimum
        {
            get => minimum;
            set { if (!Nullable.Equals(minimum, value)) { minimum = value; Value = this.value; } }
        }

        /// <summary>최댓값. 비우면 형식의 최댓값. 바꾸면 값을 범위 안으로 옮긴다.</summary>
        [Category("Behavior"), Description("최댓값(비우면 형식의 최댓값)"), DefaultValue(null)]
        public T? Maximum
        {
            get => maximum;
            set { if (!Nullable.Equals(maximum, value)) { maximum = value; Value = this.value; } }
        }

        /// <summary>값 서식(.NET 숫자 서식, 예: 0, 0.0, N1). 비우면 기본 서식.</summary>
        /// <exception cref="ArgumentException">서식이 잘못되었을 때.</exception>
        [Category("Behavior"), Description("값 서식"), DefaultValue(null)]
        public string? Format
        {
            get => format;
            set
            {
                value = Util.Normalize(value);
                try { _ = T.Zero.ToString(value, CultureInfo.CurrentCulture); }
                catch (FormatException) { throw new ArgumentException($"숫자 서식이 아닙니다: \"{value}\" (예: 0, 0.0, N1)", nameof(value)); }
                if (format != value) { format = value; Invalidate(); }
            }
        }
        #endregion

        #region Event
        /// <summary><see cref="Value"/> 가 바뀌었을 때.</summary>
        public event EventHandler? ValueChanged;
        #endregion

        #region Member Variables
        private T value;
        private T? minimum, maximum;
        private string? format;
        private T Lo => minimum ?? T.MinValue;
        private T Hi => maximum ?? T.MaxValue;
        #endregion

        #region Constructor
        /// <summary>파생 클래스에서 부른다.</summary>
        protected DvValueInputNumber()
        {
            var nf = CultureInfo.CurrentCulture.NumberFormat;
            Editor = new InputEditor(this, () => ValueText, Accept, () =>
            {
                if (InputDialogs.Keypad.ShowKeypad<T>(DialogTitle, value, minimum, maximum) is { } v) Value = v;
            }, live: false)
            {
                Allow = c => NumberText<T>.Allow(c, T.IsNegative(Lo), nf),
            };
        }
        #endregion

        #region Method
        private protected override string ValueText => value.ToString(format, CultureInfo.CurrentCulture);

        // 숫자가 아니거나 범위 밖이면 받지 않는다(편집기가 지금 값으로 되돌린다)
        private void Accept(string s)
        {
            if (NumberText<T>.TryParse(s, out var v) && v >= Lo && v <= Hi) Value = v;
        }

        private bool ShouldSerializeValue() => value != T.Zero;
        private void ResetValue() => Value = T.Zero;
        #endregion
    }

    /// <summary>숫자 입력 칸의 글자 규칙(<see cref="DvValueInputNumber{T}"/>·표 숫자 입력 셀 공용).</summary>
    internal static class NumberText<T> where T : struct, INumber<T>, IMinMaxValue<T>
    {
        private static readonly bool IsFloat = !T.IsInteger(T.One / (T.One + T.One));   // 1/2 가 0 이면 정수형

        /// <summary>칠 수 있는 글자: 숫자, 음수를 받으면 부호, 실수형이면 소수점.</summary>
        public static bool Allow(char c, bool negative, NumberFormatInfo nf) =>
            char.IsAsciiDigit(c) || (negative && nf.NegativeSign.Contains(c)) || (IsFloat && nf.NumberDecimalSeparator.Contains(c));

        /// <summary>현재 culture 로 읽는다(실수형 Float·정수형 Integer, 천 단위 구분 허용).</summary>
        public static bool TryParse(string s, out T value) =>
            T.TryParse(s, (IsFloat ? NumberStyles.Float : NumberStyles.Integer) | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out value);
    }

    /// <summary>값 입력(정수): [제목 | 값 | 단위 | 버튼].</summary>
    [ToolboxItem(true)]
    public class DvValueInputInt : DvValueInputNumber<int> { }

    /// <summary>값 입력(실수): [제목 | 값 | 단위 | 버튼].</summary>
    [ToolboxItem(true)]
    public class DvValueInputDouble : DvValueInputNumber<double> { }
}
