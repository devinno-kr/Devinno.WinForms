using System.ComponentModel;
using Devinno.WinForms.Controls;

namespace Devinno.WinForms.Datas
{
    /// <summary><see cref="DvSegment"/> 의 항목 하나. 글자·아이콘 중 하나만 있어도 된다.</summary>
    /// <remarks>실행 중에 값을 바꿨으면 그 DvSegment 의 Invalidate 를 부른다.</remarks>
    [TypeConverter(typeof(DesignerItemConverter))]
    public class DvSegmentItem
    {
        /// <summary>코드에서 항목을 찾을 때 쓰는 이름. 그리지 않는다.</summary>
        [Description("이름"), DefaultValue("")]
        public string Name { get; set; } = "";

        /// <summary>글자.</summary>
        [Description("글자"), DefaultValue(null)]
        public string? Text { get; set; }

        /// <summary>아이콘(아이콘 문자열, 예: fa-list). 글자 크기로 그린다. 비우거나 찾을 수 없으면 글자만.</summary>
        [Description("아이콘"), DefaultValue(null)]
        public string? Icon { get; set; }

        /// <inheritdoc/>
        public override string ToString() => !string.IsNullOrEmpty(Name) ? Name : Text ?? Icon ?? "(빈 항목)";
    }
}
