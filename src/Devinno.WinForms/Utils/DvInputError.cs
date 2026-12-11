namespace Devinno.WinForms.Utils
{
    /// <summary>
    /// 표(<see cref="Controls.DvDataGrid"/>)의 숫자 입력 칸이 편집 중인 글자에 대해 가진 상태.
    /// </summary>
    public enum DvInputError
    {
        /// <summary>문제 없음</summary>
        None,
        /// <summary>비어 있음</summary>
        Empty,
        /// <summary>최솟값·최댓값 밖</summary>
        RangeOver,
        /// <summary>숫자가 아님</summary>
        Unknown,
    }
}
