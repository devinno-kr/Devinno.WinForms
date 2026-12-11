using System.ComponentModel;
using Devinno.WinForms.Controls;

namespace Devinno.WinForms.Datas
{
    /// <summary>그래프(<see cref="DvBarGraphV"/>·<see cref="DvBarGraphH"/>)의 시리즈 하나. <see cref="Name"/> 은 데이터 객체의 숫자 속성 이름이다.</summary>
    /// <remarks>실행 중에 값을 바꿨으면 그 그래프의 Invalidate 를 부른다.</remarks>
    [TypeConverter(typeof(DesignerItemConverter))]
    public class DvGraphSeries
    {
        /// <summary>데이터 객체의 숫자 속성 이름.</summary>
        [Description("데이터 객체의 속성 이름"), DefaultValue("")]
        public string Name { get; set; } = "";

        /// <summary>표시 이름(범례·값 상자). 비우면 <see cref="Name"/>.</summary>
        [Description("표시 이름(비우면 Name)"), DefaultValue(null)]
        public string? Alias { get; set; }

        /// <summary>막대 색(색 문자열).</summary>
        [Description("색"), DefaultValue("primary")]
        public string? Color { get; set; } = "primary";

        /// <summary>그릴지.</summary>
        [Description("표시"), DefaultValue(true)]
        public bool Visible { get; set; } = true;

        /// <summary>표시 이름(<see cref="Alias"/>, 비우면 <see cref="Name"/>).</summary>
        [Browsable(false)]
        public string DisplayName => string.IsNullOrEmpty(Alias) ? Name : Alias;

        /// <inheritdoc/>
        public override string ToString() => string.IsNullOrEmpty(Name) ? "(이름 없음)" : DisplayName;
    }
}
