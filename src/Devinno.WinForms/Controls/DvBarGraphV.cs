using System.ComponentModel;

namespace Devinno.WinForms.Controls
{
    /// <summary>세로 막대 그래프. 값 축이 세로(아래 = 작은 값), 항목은 가로로 늘어서고 넘치면 가로로 스크롤한다.</summary>
    [ToolboxItem(true)]
    public class DvBarGraphV : DvBarGraphBase
    {
        private protected override bool Vertical => true;
    }
}
