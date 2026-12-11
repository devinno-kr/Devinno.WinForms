using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using Devinno.WinForms.Controls;

namespace Devinno.WinForms.Datas
{
    /// <summary><see cref="DvSparkline"/> 의 선 하나. <see cref="Name"/> 은 수집할 데이터 객체의 속성 이름이다.</summary>
    /// <remarks>실행 중에 값을 바꿨으면 그 DvSparkline 의 Invalidate 를 부른다.</remarks>
    [TypeConverter(typeof(DesignerItemConverter))]
    public class DvSparklineSeries
    {
        /// <summary>데이터 객체의 숫자 속성 이름.</summary>
        [Description("데이터 객체의 속성 이름"), DefaultValue("")]
        public string Name { get; set; } = "";

        /// <summary>선 색(색 문자열).</summary>
        [Description("선 색"), DefaultValue("primary")]
        public string? Color { get; set; } = "primary";

        /// <summary>그릴지.</summary>
        [Description("표시"), DefaultValue(true)]
        public bool Visible { get; set; } = true;

        /// <inheritdoc/>
        public override string ToString() => string.IsNullOrEmpty(Name) ? "(이름 없음)" : Name;
    }

    /// <summary><see cref="DvSparkline"/> 의 기준선(점선). 왼쪽에 이름, 오른쪽에 값을 쓴다.</summary>
    /// <remarks>실행 중에 값을 바꿨으면 그 DvSparkline 의 Invalidate 를 부른다.</remarks>
    [TypeConverter(typeof(DesignerItemConverter))]
    public class DvSparklineBaseline
    {
        /// <summary>선 위 왼쪽에 쓸 이름. 비우면 쓰지 않는다.</summary>
        [Description("이름"), DefaultValue("")]
        public string Name { get; set; } = "";

        /// <summary>값(세로 위치). <see cref="DvSparkline.Minimum"/>~<see cref="DvSparkline.Maximum"/> 밖이면 그리지 않는다.</summary>
        [Description("값"), DefaultValue(0D)]
        public double Value { get; set; }

        /// <summary>선·글자 색(색 문자열).</summary>
        [Description("색"), DefaultValue("subtext")]
        public string? Color { get; set; } = "subtext";

        /// <inheritdoc/>
        public override string ToString() => $"{Name}: {Value}";
    }

    // 디자이너가 목록 항목을 코드로 저장하게 한다: "new T()" 로 만들고 기본값과 다른 속성만 대입(InstanceDescriptor 를 미완성으로)
    internal sealed class DesignerItemConverter : TypeConverter
    {
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
            => destinationType == typeof(InstanceDescriptor) || base.CanConvertTo(context, destinationType);

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            if (destinationType == typeof(InstanceDescriptor) && value is not null)
                return new InstanceDescriptor(value.GetType().GetConstructor(Type.EmptyTypes), null, false);
            return base.ConvertTo(context, culture, value, destinationType);
        }
    }
}
