namespace Devinno.WinForms.Utils
{
    /// <summary>
    /// 표(<see cref="Controls.DvDataGrid"/>)에서 행을 고르는 방식.
    /// </summary>
    public enum DvDataGridSelectionMode
    {
        /// <summary>고르지 않음(누르면 클릭 이벤트만)</summary>
        None,
        /// <summary>맨 왼쪽 체크 상자로만 고름(머리글 체크 = 보이는 행 전체)</summary>
        Selector,
        /// <summary>하나만(누른 행으로 바뀜, 기본)</summary>
        Single,
        /// <summary>여러 개(누를 때마다 고름/풀림)</summary>
        Multi,
        /// <summary>PC 방식 여러 개(누름 = 그 행만, Ctrl = 토글, Shift = 기준점부터 범위)</summary>
        MultiPC,
    }
}
