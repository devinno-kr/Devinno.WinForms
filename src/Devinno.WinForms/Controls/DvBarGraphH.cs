using System.ComponentModel;

namespace Devinno.WinForms.Controls
{
    /// <summary>가로 막대 그래프. 값 축이 가로(왼쪽 = 작은 값), 항목은 세로로 늘어서고 넘치면 세로로 스크롤한다.</summary>
    [ToolboxItem(true)]
    public class DvBarGraphH : DvBarGraphBase
    {
        private protected override bool Vertical => false;
    }
}
