using System.ComponentModel;
using Devinno.WinForms.Controls;

namespace Devinno.WinForms.Datas
{
    /// <summary>선 그래프(<see cref="DvLineGraph"/>)의 시리즈 하나. <see cref="Minimum"/>·<see cref="Maximum"/> 은 축 방식이 시리즈별일 때 그 시리즈 축의 끝이다.</summary>
    [TypeConverter(typeof(DesignerItemConverter))]
    public class DvLineGraphSeries : DvGraphSeries
    {
        /// <summary>시리즈별 축 최솟값(비우면 자동). 축 방식이 시리즈별일 때만 쓴다.</summary>
        [Description("시리즈별 축 최솟값(비우면 자동)"), DefaultValue(null)]
        public double? Minimum { get; set; }

        /// <summary>시리즈별 축 최댓값(비우면 자동). 축 방식이 시리즈별일 때만 쓴다.</summary>
        [Description("시리즈별 축 최댓값(비우면 자동)"), DefaultValue(null)]
        public double? Maximum { get; set; }
    }
}
