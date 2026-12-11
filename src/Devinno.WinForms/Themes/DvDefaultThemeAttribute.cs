namespace Devinno.WinForms.Themes
{
    /// <summary>내장 테마 종류.</summary>
    public enum DvThemeKind
    {
        /// <summary><see cref="DvTheme.Dark"/></summary>
        Dark,
        /// <summary><see cref="DvTheme.Light"/></summary>
        Light,
        /// <summary><see cref="DvTheme.Hmi"/></summary>
        Hmi,
    }

    /// <summary>
    /// 앱의 시작 테마(<see cref="DvTheme.Current"/> 의 처음 값). 앱 프로젝트에 한 줄: <c>[assembly: DvDefaultTheme(DvThemeKind.Light)]</c>.
    /// </summary>
    /// <remarks>
    /// 코드로 <see cref="DvTheme.Current"/> 를 바꾸면 VS 디자이너는 그 코드를 실행하지 않아 늘 기본(Dark)으로 보인다.
    /// 이 속성은 디자이너도 읽으므로(앱 어셈블리를 같이 올린다) 디자인 화면과 실행 화면이 같은 테마가 된다. 없으면 Dark.
    /// </remarks>
    /// <param name="theme">시작 테마</param>
    [AttributeUsage(AttributeTargets.Assembly)]
    public sealed class DvDefaultThemeAttribute(DvThemeKind theme) : Attribute
    {
        /// <summary>시작 테마.</summary>
        public DvThemeKind Theme { get; } = theme;
    }
}
