// 시작 테마. 코드(DvTheme.Current = …)와 달리 VS 디자이너 화면에도 적용된다
using Devinno.WinForms.Themes;

[assembly: DvDefaultTheme(DvThemeKind.Dark)]

namespace Sample
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            // 고DPI 에서 네 방향 Anchor 컨트롤이 쪼그라드는 WinForms 기본(V1) 앵커 대신 .NET 8+ 의 V2.
            // csproj(runtimeconfig)로 켜면 VS 디자이너도 V2 로 돌아 탭 페이지 안 Anchor 컨트롤이 부풀므로 실행 때만 코드로 켠다
            AppContext.SetSwitch("System.Windows.Forms.AnchorLayoutV2", true);
            ApplicationConfiguration.Initialize();
            Application.Run(new FormMain());
        }
    }
}