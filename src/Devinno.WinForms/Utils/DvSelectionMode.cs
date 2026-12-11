namespace Devinno.WinForms.Utils
{
    /// <summary>
    /// 목록(<see cref="Controls.DvListBox"/>·<see cref="Controls.DvTreeView"/>)에서 항목을 고르는 방식.
    /// </summary>
    public enum DvSelectionMode
    {
        /// <summary>고르지 않음(누르면 클릭 이벤트만)</summary>
        None,
        /// <summary>하나만(누른 항목으로 바뀜, 기본)</summary>
        Single,
        /// <summary>여러 개(누를 때마다 고름/풀림)</summary>
        Multi,
    }
}
