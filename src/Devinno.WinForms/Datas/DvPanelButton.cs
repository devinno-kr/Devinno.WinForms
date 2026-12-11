using System.ComponentModel;
using Devinno.WinForms.Containers;

namespace Devinno.WinForms.Datas
{
    /// <summary><see cref="DvPanel"/> 제목 줄 오른쪽의 아이콘 버튼 하나.</summary>
    /// <remarks>실행 중에 값을 바꿨으면 그 DvPanel 의 Invalidate 를 부른다.</remarks>
    [TypeConverter(typeof(DesignerItemConverter))]
    public class DvPanelButton
    {
        /// <summary>코드에서 버튼을 가려낼 때 쓰는 이름(<see cref="DvPanel.ButtonClicked"/> 에서). 그리지 않는다.</summary>
        [Description("이름"), DefaultValue("")]
        public string Name { get; set; } = "";

        /// <summary>아이콘(아이콘 문자열, 예: fa-rotate-right).</summary>
        [Description("아이콘"), DefaultValue(null)]
        public string? Icon { get; set; }

        /// <inheritdoc/>
        public override string ToString() => !string.IsNullOrEmpty(Name) ? Name : Icon ?? "(빈 버튼)";
    }

    /// <summary><see cref="DvPanel.ButtonClicked"/> 이벤트 인자.</summary>
    /// <param name="button">누른 버튼</param>
    public class DvPanelButtonEventArgs(DvPanelButton button) : EventArgs
    {
        /// <summary>누른 버튼.</summary>
        public DvPanelButton Button { get; } = button;
    }
}
