using System.ComponentModel;
using Devinno.WinForms.Controls;

namespace Devinno.WinForms.Datas
{
    /// <summary><see cref="DvStateLamp"/> 의 상태 하나.</summary>
    [TypeConverter(typeof(DesignerItemConverter))]
    public class DvLampState
    {
        /// <summary>이 항목을 보일 상태 값.</summary>
        [Description("상태 값"), DefaultValue(0)]
        public int State { get; set; }

        /// <summary>램프 옆 글자.</summary>
        [Description("글자"), DefaultValue(null)]
        public string? Text { get; set; }

        /// <summary>램프 색(색 문자열).</summary>
        [Description("램프 색"), DefaultValue("success")]
        public string? Color { get; set; } = "success";

        /// <summary>켜진 모양으로 그릴지. 끄면 같은 색을 흐리게(35%), 광택 점도 옅게 그린다(예: 대기 상태를 꺼진 노랑으로).</summary>
        [Description("켜진 모양"), DefaultValue(true)]
        public bool On { get; set; } = true;

        /// <inheritdoc/>
        public override string ToString() => $"{State}: {Text}";
    }
}
