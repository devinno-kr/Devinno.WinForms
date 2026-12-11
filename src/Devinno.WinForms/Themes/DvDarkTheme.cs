namespace Devinno.WinForms.Themes
{
    /// <summary>내장 다크 테마. 상속해서 일부 값만 바꿔 쓸 수 있다.</summary>
    public class DvDarkTheme : DvTheme
    {
        /// <summary>DvDarkTheme 을 만든다.</summary>
        public DvDarkTheme()
        {
            Name = "Dark";
            IsDark = true;
            Surface = C("#1C1E22");
            ElevStep = 0.04F;
            Text = C("#E6E8EB");
            Subtext = C("#9AA1AB");
            Border = C("#33FFFFFF");     // 흰색 20%
            Divider = C("#17FFFFFF");    // 흰색 9%
            Primary = C("#4C8DFF");
            Success = C("#34C27A");
            Info = C("#38BDF8");
            Warning = C("#F2A93B");
            Danger = C("#F0535E");
            AlarmCritical = C("#DC2626");
            AlarmMajor = C("#F59E0B");
            AlarmMinor = C("#2563EB");
            Shadow = C("#99000000");
        }
    }
}
