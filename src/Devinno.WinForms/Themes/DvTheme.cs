using System.Runtime.CompilerServices;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Themes
{
    /// <summary>
    /// 테마. 컨트롤이 색 문자열("primary", "surface.ev7" …)로 참조하는 토큰 값을 담는다.
    /// </summary>
    public class DvTheme
    {
        #region Static
        /// <summary>내장 라이트 테마.</summary>
        public static DvTheme Light { get; } = new DvLightTheme();
        /// <summary>내장 다크 테마.</summary>
        public static DvTheme Dark { get; } = new DvDarkTheme();
        /// <summary>내장 HMI 테마(회색 바탕, 상태색만 강조).</summary>
        public static DvTheme Hmi { get; } = new DvHmiTheme();

        private static DvTheme current = FromDefaultThemeAttribute() ?? Dark;
        /// <summary>현재 테마. 색 문자열을 해석할 때 테마를 지정하지 않으면 이 테마를 쓴다. 바꾸면 <see cref="CurrentChanged"/> 가 발생한다.</summary>
        public static DvTheme Current
        {
            get => current;
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                if (ReferenceEquals(current, value)) return;
                current = value;
                NotifyChanged();
            }
        }

        /// <summary>
        /// <see cref="Current"/> 가 바뀌었을 때. 같은 테마 객체의 값을 고친 뒤 화면에 반영하려면 <see cref="NotifyChanged"/> 를 부른다.
        /// UI 스레드에서 바꾼다고 가정한다.
        /// </summary>
        public static event EventHandler? CurrentChanged;

        /// <summary>현재 테마의 값을 고친 뒤 컨트롤들에 다시 적용하게 한다.</summary>
        public static void NotifyChanged()
        {
            foreach (var (owner, changed) in watchers.ToArray())
                if (owner.IsHandleCreated) changed();   // 앞선 처리기가 해제했을 수 있다
            CurrentChanged?.Invoke(null, EventArgs.Empty);
        }

        // 핸들이 있는 라이브러리 컨트롤. 약한 참조: CurrentChanged 에 붙이면 Dispose 하지 않고 떼어내기만 한(Controls.Clear) 컨트롤을 영원히 붙잡는다
        private static readonly ConditionalWeakTable<Control, Action> watchers = new();

        /// <summary>핸들이 있는 동안 테마가 바뀌면 <paramref name="changed"/> 를 부른다. <paramref name="owner"/> 를 붙잡지 않는다.</summary>
        internal static void Watch(Control owner, Action changed)
        {
            owner.HandleCreated += (_, _) => watchers.AddOrUpdate(owner, changed);
            owner.HandleDestroyed += (_, _) => watchers.Remove(owner);
        }

        // 올라와 있는 어셈블리에서 [assembly: DvDefaultTheme] 를 찾는다. 디자이너(DesignToolsServer)는 진입 어셈블리가 디자이너 자신이라 진입 어셈블리만 보면 못 찾는다
        // shortcut: 이 시점에 아직 안 올라온 어셈블리는 못 본다(VS 디자이너는 앱 dll 을 먼저 올림을 확인), 늦게 올라오는 경우가 생기면 AssemblyLoad 이벤트로
        private static DvTheme? FromDefaultThemeAttribute()
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (asm.IsDynamic) continue;
                try
                {
                    if (System.Reflection.CustomAttributeExtensions.GetCustomAttribute<DvDefaultThemeAttribute>(asm) is { } a)
                        return a.Theme switch { DvThemeKind.Light => Light, DvThemeKind.Hmi => Hmi, _ => Dark };
                }
                catch { }   // 읽을 수 없는 어셈블리는 건너뛴다(정적 초기화에서 예외가 나면 테마 전체를 못 쓴다)
            }
            return null;
        }
        #endregion

        #region Properties
        /// <summary>테마 이름.</summary>
        public string Name { get; set; } = "";
        /// <summary>어두운 테마 여부.</summary>
        public bool IsDark { get; set; }

        /// <summary>surface (= surface.ev5) — 페이지 바탕. 다른 높이는 <see cref="ElevStep"/> 로 계산한다.</summary>
        public SKColor Surface { get; set; }

        /// <summary>text — 기본 글자, 아이콘.</summary>
        public SKColor Text { get; set; }
        /// <summary>subtext — 보조 글자(설명, 단위, 범례).</summary>
        public SKColor Subtext { get; set; }
        /// <summary>border — 테두리.</summary>
        public SKColor Border { get; set; }
        /// <summary>divider — 구분선, 격자.</summary>
        public SKColor Divider { get; set; }
        /// <summary>primary — 강조, 선택, 포커스, 현재 페이지.</summary>
        public SKColor Primary { get; set; }
        /// <summary>success — 정상, 운전, 켜짐.</summary>
        public SKColor Success { get; set; }
        /// <summary>info — 정보, 대기, 통신 중.</summary>
        public SKColor Info { get; set; }
        /// <summary>warning — 경고, 주의.</summary>
        public SKColor Warning { get; set; }
        /// <summary>danger — 이상, 알람, 오류, 위험 동작.</summary>
        public SKColor Danger { get; set; }
        /// <summary>alarm-critical — 긴급 알람(<see cref="Controls.DvAlarmBanner"/>·<see cref="Controls.DvAlarmList"/>). 그 위 글자는 흰색.</summary>
        public SKColor AlarmCritical { get; set; }
        /// <summary>alarm-major — 경고 알람. 그 위 글자는 흰색.</summary>
        public SKColor AlarmMajor { get; set; }
        /// <summary>alarm-minor — 주의 알람. 그 위 글자는 흰색.</summary>
        public SKColor AlarmMinor { get; set; }
        /// <summary>shadow — 팝업, 드롭다운 그림자(알파 포함).</summary>
        public SKColor Shadow { get; set; }

        /// <summary>기본 모서리 반경(px).</summary>
        public float Corner { get; set; } = 6;
        /// <summary>작은 요소(체크박스, 칩) 모서리 반경(px).</summary>
        public float CornerSmall { get; set; } = 4;
        /// <summary>테두리 두께(px).</summary>
        public float BorderWidth { get; set; } = 1;
        /// <summary>그림자 흐림 폭(px). 0 이면 그림자 없음.</summary>
        public float ShadowBlur { get; set; } = 8;
        /// <summary>그림자 오른쪽 오프셋(px). 오프셋 X·Y 로 빛이 왼쪽 위에서 오는 것처럼 오른쪽 아래에 그림자가 진다.</summary>
        public float ShadowOffsetX { get; set; } = 2;
        /// <summary>그림자 아래쪽 오프셋(px).</summary>
        public float ShadowOffsetY { get; set; } = 3;
        /// <summary>br 한 단계의 폭(OKLCH 명도, 0~1).</summary>
        public float BrStep { get; set; } = 0.04F;
        /// <summary>
        /// ev(높이) 한 단계의 폭(OKLCH 명도, -1~1): evN = 명도 + (N − 5) × ElevStep. 다크는 양수(높을수록 밝게), 라이트는 음수(높을수록 어둡게: 입력 칸이 밝고 카드·표시가 어두워진다). 테마와 관계없이 밝게·어둡게는 br 을 쓴다.
        /// </summary>
        public float ElevStep { get; set; } = 0.04F;
        /// <summary>비활성 컨트롤 투명도(0~1).</summary>
        public float DisabledOpacity { get; set; } = 0.38F;
        /// <summary>터치 화면 모드. 켜면 입력 컨트롤(DvTextBox 등)이 글자 칸 대신 화면 키보드·키패드로 값을 받는다. 바꾼 뒤 <see cref="NotifyChanged"/> 로 다시 그리게 한다.</summary>
        public bool TouchMode { get; set; }
        /// <summary>기본 글꼴.</summary>
        public string FontFamily { get; set; } = "나눔고딕";
        /// <summary>글자 크기 xs(pt).</summary>
        public float FontSizeXs { get; set; } = 7;
        /// <summary>글자 크기 sm(pt).</summary>
        public float FontSizeSm { get; set; } = 8;
        /// <summary>글자 크기 md(pt) — 기본 글자 크기.</summary>
        public float FontSizeMd { get; set; } = 9;
        /// <summary>글자 크기 lg(pt).</summary>
        public float FontSizeLg { get; set; } = 11;
        /// <summary>글자 크기 xl(pt).</summary>
        public float FontSizeXl { get; set; } = 14;
        /// <summary>글자 크기 2xl(pt).</summary>
        public float FontSize2Xl { get; set; } = 18;
        /// <summary>글자 크기 3xl(pt).</summary>
        public float FontSize3Xl { get; set; } = 24;
        /// <summary>글자 크기 4xl(pt).</summary>
        public float FontSize4Xl { get; set; } = 32;
        #endregion

        #region Hot
        // 마우스 반응 명도 이동. 다크는 올리면 밝게·누르면 어둡게, 라이트는 흰색 위라 더 밝아질 수 없어서 올리면 어둡게·누르면 두 배로(shadcn·Fluent 와 같은 방향)
        internal float Hot(bool pressed, bool hover) => pressed ? (IsDark ? -BrStep : -2 * BrStep) : hover ? (IsDark ? BrStep : -BrStep) : 0;
        // 목록 칸(올림·누름 둘 다 같은 방향, 누르면 두 배)
        internal float HotList(bool down) => (down ? 2 : 1) * (IsDark ? BrStep : -BrStep);
        #endregion

        #region Token
        /// <summary>
        /// 토큰 이름(대소문자 무시)으로 색을 찾는다.
        /// </summary>
        public bool TryGetToken(string name, out SKColor color)
        {
            switch (name.ToLowerInvariant())
            {
                case "surface": color = Surface; return true;
                case "text": color = Text; return true;
                case "subtext": color = Subtext; return true;
                case "border": color = Border; return true;
                case "divider": color = Divider; return true;
                case "primary": color = Primary; return true;
                case "success": color = Success; return true;
                case "info": color = Info; return true;
                case "warning": color = Warning; return true;
                case "danger": color = Danger; return true;
                case "alarm-critical": color = AlarmCritical; return true;
                case "alarm-major": color = AlarmMajor; return true;
                case "alarm-minor": color = AlarmMinor; return true;
                case "shadow": color = Shadow; return true;
                default: color = default; return false;
            }
        }

        /// <summary>글자 크기 단계 이름(작은 것부터).</summary>
        public static IReadOnlyList<string> FontSizeNames { get; } = ["xs", "sm", "md", "lg", "xl", "2xl", "3xl", "4xl"];

        /// <summary>
        /// 글자 크기 단계 이름(대소문자 무시, <see cref="FontSizeNames"/>)으로 크기(pt)를 찾는다.
        /// </summary>
        public bool TryGetFontSize(string name, out float size)
        {
            switch (name.ToLowerInvariant())
            {
                case "xs": size = FontSizeXs; return true;
                case "sm": size = FontSizeSm; return true;
                case "md": size = FontSizeMd; return true;
                case "lg": size = FontSizeLg; return true;
                case "xl": size = FontSizeXl; return true;
                case "2xl": size = FontSize2Xl; return true;
                case "3xl": size = FontSize3Xl; return true;
                case "4xl": size = FontSize4Xl; return true;
                default: size = default; return false;
            }
        }
        #endregion

        #region Built-in
        /// <summary>내장 테마 정의용 HEX 해석. 8자리는 #AARRGGBB(색 문자열 규칙 #RRGGBBAA 와 다름).</summary>
        private protected static SKColor C(string hex) => SKColor.Parse(hex);
        #endregion
    }
}
