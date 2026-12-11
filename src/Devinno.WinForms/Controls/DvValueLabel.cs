using System.ComponentModel;
using System.Globalization;
using System.Numerics;
using Devinno.WinForms.Utils;

namespace Devinno.WinForms.Controls
{
    /// <summary>값 라벨(글자): [제목 | 값 | 단위 | 버튼]. 값은 보여 주기만 한다.</summary>
    [ToolboxItem(true), DefaultProperty(nameof(Value))]
    public class DvValueLabelText : DvValueControl
    {
        /// <summary>상자 색(색 문자열). 값 라벨은 보여 주기만 하므로 카드(ev6) 위 낮은 판(ev7). 버튼은 ev9.</summary>
        [Category("Appearance"), Description("상자 색"), DefaultValue("surface.ev7")]
        public new string? BoxColor { get => base.BoxColor; set => base.BoxColor = value; }

        /// <summary>테두리 두께(px, 96 DPI). 테두리는 장식이라 기본은 없음.</summary>
        [Category("Appearance"), Description("테두리 두께(0 이면 없음)"), DefaultValue(0F)]
        public new float BorderWidth { get => base.BorderWidth; set => base.BorderWidth = value; }

        /// <summary>테두리 없는 값 라벨을 만든다.</summary>
        public DvValueLabelText() { base.BorderWidth = 0; base.BoxColor = "surface.ev7"; }

        /// <summary>값.</summary>
        [Category("Behavior"), Description("값"), DefaultValue(null)]
        public string? Value
        {
            get => value;
            set { if (this.value != value) { this.value = value; Invalidate(); } }
        }

        private string? value;

        private protected override string ValueText => value ?? "";
    }

    /// <summary>값 라벨(숫자)의 바탕. 디자이너에서는 <see cref="DvValueLabelInt"/>, <see cref="DvValueLabelDouble"/> 을 쓴다.</summary>
    /// <typeparam name="T">숫자 형식</typeparam>
    [ToolboxItem(false), DefaultProperty(nameof(Value))]
    public abstract class DvValueLabelNumber<T> : DvValueControl where T : struct, INumber<T>
    {
        /// <summary>상자 색(색 문자열). 값 라벨은 보여 주기만 하므로 카드(ev6) 위 낮은 판(ev7). 버튼은 ev9.</summary>
        [Category("Appearance"), Description("상자 색"), DefaultValue("surface.ev7")]
        public new string? BoxColor { get => base.BoxColor; set => base.BoxColor = value; }

        /// <summary>테두리 두께(px, 96 DPI). 테두리는 장식이라 기본은 없음.</summary>
        [Category("Appearance"), Description("테두리 두께(0 이면 없음)"), DefaultValue(0F)]
        public new float BorderWidth { get => base.BorderWidth; set => base.BorderWidth = value; }

        /// <summary>테두리 없는 값 라벨을 만든다.</summary>
        private protected DvValueLabelNumber() { base.BorderWidth = 0; base.BoxColor = "surface.ev7"; }

        /// <summary>값.</summary>
        [Category("Behavior"), Description("값")]
        public T Value
        {
            get => value;
            set { if (this.value != value) { this.value = value; Invalidate(); } }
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

        private T value;
        private string? format;

        private protected override string ValueText => value.ToString(format, CultureInfo.CurrentCulture);

        private bool ShouldSerializeValue() => value != T.Zero;
        private void ResetValue() => Value = T.Zero;
    }

    /// <summary>값 라벨(정수): [제목 | 값 | 단위 | 버튼].</summary>
    [ToolboxItem(true)]
    public class DvValueLabelInt : DvValueLabelNumber<int> { }

    /// <summary>값 라벨(실수): [제목 | 값 | 단위 | 버튼].</summary>
    [ToolboxItem(true)]
    public class DvValueLabelDouble : DvValueLabelNumber<double> { }
}
