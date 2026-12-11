using System.ComponentModel;
using Devinno.WinForms.Themes;

namespace Devinno.WinForms.Utils
{
    /// <summary>
    /// 글자 크기 속성의 속성 창 드롭다운: 테마 단계 이름을 고르거나 직접 입력(12pt, 12px …)한다.
    /// </summary>
    internal sealed class FontSizeConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext? context) => false;
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context) => new(DvTheme.FontSizeNames.ToArray());
    }
}
