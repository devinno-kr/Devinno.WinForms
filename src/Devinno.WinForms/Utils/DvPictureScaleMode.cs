namespace Devinno.WinForms.Utils
{
    /// <summary>
    /// 그림을 칸에 맞추는 방식.
    /// </summary>
    public enum DvPictureScaleMode
    {
        /// <summary>원래 크기로(왼쪽 위 기준)</summary>
        Real,
        /// <summary>원래 크기로 가운데에</summary>
        CenterImage,
        /// <summary>칸에 꽉 채움(비율 무시)</summary>
        Stretch,
        /// <summary>비율을 지키며 칸 안에 가장 크게</summary>
        Zoom,
    }
}
