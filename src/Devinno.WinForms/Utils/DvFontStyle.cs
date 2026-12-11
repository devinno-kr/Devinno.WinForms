namespace Devinno.WinForms.Utils
{
    /// <summary>
    /// 글자 모양(굵게·기울임). 글꼴에 해당 모양이 없으면 흉내 내서 그린다.
    /// </summary>
    public enum DvFontStyle
    {
        /// <summary>보통</summary>
        Normal,
        /// <summary>굵게</summary>
        Bold,
        /// <summary>기울임</summary>
        Italic,
        /// <summary>굵게 + 기울임</summary>
        BoldItalic,
    }
}
