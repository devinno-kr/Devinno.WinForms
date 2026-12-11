namespace Devinno.WinForms.Utils
{
    /// <summary>
    /// 토스트 알림(<see cref="Dialogs.DvToast"/>)의 종류. 왼쪽 색 띠와 아이콘을 정한다.
    /// </summary>
    public enum DvToastKind
    {
        /// <summary>정보(테마 info 색, 동그라미 i).</summary>
        Info,
        /// <summary>성공(테마 success 색, 동그라미 체크).</summary>
        Success,
        /// <summary>경고(테마 warning 색, 삼각 느낌표).</summary>
        Warning,
        /// <summary>오류(테마 danger 색, 동그라미 X).</summary>
        Error,
    }
}
