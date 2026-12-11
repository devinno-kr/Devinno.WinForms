namespace Devinno.WinForms.Themes
{
    /// <summary>내장 HMI 테마(회색 바탕, 상태색만 강조). 상속해서 일부 값만 바꿔 쓸 수 있다.</summary>
    public class DvHmiTheme : DvTheme
    {
        /// <summary>DvHmiTheme 을 만든다.</summary>
        public DvHmiTheme()
        {
            Name = "HMI";
            IsDark = false;
            Surface = C("#D3D5D8");
            ElevStep = 0.03F;
            Text = C("#1A1C1F");
            Subtext = C("#4A4F55");
            Border = C("#59000000");     // 검정 35% (HMI 는 경계를 진하게)
            Divider = C("#2B000000");    // 검정 17%
            Primary = C("#4A5A6E");
            Success = C("#1F8F4E");
            Info = C("#2B6CB0");
            Warning = C("#FFB000");
            Danger = C("#E01E1E");
            AlarmCritical = C("#D92D20");
            AlarmMajor = C("#F59E0B");
            AlarmMinor = C("#52708D");
            Shadow = C("#40000000");
            ShadowBlur = 3;      // HMI 는 평면에 가깝게
            ShadowOffsetX = 1;
            ShadowOffsetY = 1;
        }
    }
}
