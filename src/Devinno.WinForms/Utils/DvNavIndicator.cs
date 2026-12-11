namespace Devinno.WinForms.Utils
{
    /// <summary>
    /// <see cref="Controls.DvNavItem"/> 가 선택됐을 때 막대를 그을 가장자리.
    /// </summary>
    public enum DvNavIndicator
    {
        /// <summary>막대 없음(바탕만)</summary>
        None,
        /// <summary>왼쪽 세로 막대(세로 메뉴에 맞다)</summary>
        Left,
        /// <summary>위쪽 가로 막대</summary>
        Top,
        /// <summary>오른쪽 세로 막대</summary>
        Right,
        /// <summary>아래쪽 가로 막대(밑줄, 기본)</summary>
        Bottom,
    }
}
