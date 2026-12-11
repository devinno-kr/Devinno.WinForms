namespace Devinno.WinForms.Themes
{
    /// <summary>내장 라이트 테마. 상속해서 일부 값만 바꿔 쓸 수 있다.</summary>
    public class DvLightTheme : DvTheme
    {
        /// <summary>DvLightTheme 을 만든다.</summary>
        public DvLightTheme()
        {
            Name = "Light";
            IsDark = false;
            // shadcn 기본(neutral) 라이트 기준: 페이지·입력·버튼은 흰색, 표시·선택·세그먼트 바탕은 옅은 회색, 구분은 테두리·그림자
            Surface = C("#FFFFFF");
            ElevStep = -0.015F;         // 뒤집기: 입력 ev3 = 흰색, 카드 ev6 ≈ #FAFAFA, 표시·선택 ev7 ≈ #F5F5F5 (shadcn muted)
            BrStep = 0.015F;            // 버튼 br9 = 흰색, 세그먼트 바탕 br3 ≈ #F5F5F5, 호버는 어둡게(DvTheme.Hot)
            Text = C("#1B1F24");
            Subtext = C("#5B636E");
            Border = C("#1A000000");     // 검정 10% (흰색 위 ≈ #E5E5E5, shadcn border·input·꺼진 토글)
            Divider = C("#1A000000");    // 검정 10%
            Primary = C("#2563EB");
            Success = C("#1E9E5A");
            Info = C("#0284C7");
            Warning = C("#D98800");
            Danger = C("#D92D3A");
            AlarmCritical = C("#DC2626");
            AlarmMajor = C("#F59E0B");
            AlarmMinor = C("#2563EB");
            Shadow = C("#33000000");
        }
    }
}
