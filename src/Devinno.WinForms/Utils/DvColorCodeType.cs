namespace Devinno.WinForms.Utils
{
    /// <summary>
    /// 색을 글자로 보일 때의 표기.
    /// </summary>
    public enum DvColorCodeType
    {
        /// <summary>A,R,G,B 십진수(예: 255,255,0,0)</summary>
        ARGB,
        /// <summary>R,G,B 십진수(예: 255,0,0)</summary>
        RGB,
        /// <summary>#RRGGBB(기본)</summary>
        CodeRGB,
        /// <summary>#AARRGGBB</summary>
        CodeARGB,
    }
}
