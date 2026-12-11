using System.ComponentModel;
using Devinno.WinForms.Controls;

namespace Devinno.WinForms.Datas
{
    /// <summary><see cref="DvMeter"/> 의 구간(예: 경고·위험). 눈금 안쪽 띠로 그리고, 값이 구간 안이면 바늘 끝과 값 글자를 이 색으로 쓴다.</summary>
    /// <remarks>실행 중에 값을 바꿨으면 그 DvMeter 의 Invalidate 를 부른다.</remarks>
    [TypeConverter(typeof(DesignerItemConverter))]
    public class DvMeterRange
    {
        /// <summary>구간 시작 값.</summary>
        [Description("시작 값"), DefaultValue(0D)]
        public double From { get; set; }

        /// <summary>구간 끝 값.</summary>
        [Description("끝 값"), DefaultValue(0D)]
        public double To { get; set; }

        /// <summary>구간 색(색 문자열).</summary>
        [Description("색"), DefaultValue("warning")]
        public string? Color { get; set; } = "warning";

        /// <inheritdoc/>
        public override string ToString() => $"{From} ~ {To}";
    }
}
