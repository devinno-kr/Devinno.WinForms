# Devinno.WinForms

SkiaSharp 로 그리는 WinForms 컨트롤 라이브러리입니다(.NET 10, Windows). 산업용 HMI(터치 패널)와 일반 앱 화면을 대상으로 합니다.

- 진짜 WinForms 컨트롤이라 Visual Studio 디자이너에서 도구 상자·속성 창·끌어다 놓기·Dock/Anchor 를 그대로 씁니다. 일반 WinForms 컨테이너 안에 넣어도 똑같이 보입니다.
- 라이트·다크·HMI 테마가 색·글꼴·모서리·그림자를 정합니다. 테마를 바꾸면 모든 컨트롤이 바로 다시 그려집니다.
- Font Awesome Free 아이콘이 DLL 에 들어 있어 `Icon = "fa-bell"` 처럼 이름으로 씁니다.

> 최초 버전(0.x)입니다. API 가 바뀔 수 있습니다.

## 설치

```
dotnet add package Devinno.WinForms
```

프로젝트는 `net10.0-windows` 와 `<UseWindowsForms>true</UseWindowsForms>` 이어야 합니다.

## 시작

```csharp
using Devinno.WinForms.Themes;

// 시작 테마. 코드(DvTheme.Current = …)와 달리 VS 디자이너 화면에도 적용된다
[assembly: DvDefaultTheme(DvThemeKind.Dark)]

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new FormMain());   // FormMain : DvForm (테마를 따르는 창)
    }
}
```

실행 중에 테마를 바꾸려면 `DvTheme.Current = DvTheme.Light;` (`Light`, `Dark`, `Hmi`).

알림 예:

```csharp
// 확인이 필요한 알림
new DvMessageBox().ShowMessageBoxOk("저장", "저장했습니다.");
// 확인이 필요 없는 짧은 알림(폼 오른쪽 아래에 잠깐 떴다가 사라진다)
DvToast.Show(this, "저장했습니다", DvToastKind.Success);
```

## 컨트롤

| 분류 | 컨트롤 |
|---|---|
| 창 | DvForm |
| 버튼 | DvButton, DvToggleButton, DvLampButton, DvIconButton, DvIconToggle, DvSegment |
| 입력 | DvTextBox, DvNumberBox, DvComboBox, DvCheckBox, DvRadioButton, DvRadioBox, DvToggle, DvSliderH/V, DvRangeSliderH/V, DvKnob, DvColorPicker, DvDateTimePicker, DvCalendar |
| 값 표시·입력 | DvLabel, DvValueLabelText/Int/Double, DvValueInputText/Int/Double, DvBadge |
| 계기·상태 | DvGauge, DvMeter, DvStepGauge, DvProgressH/V, DvLamp, DvStateLamp, DvStepBar, DvAnimate |
| 그래프 | DvBarGraphH/V, DvLineGraph, DvCircleGraph, DvTrendGraph, DvTimeGraph, DvSparkline |
| 목록·표 | DvListBox, DvTreeView, DvDataGrid, DvToolBox, DvNavItem |
| 알람 | DvAlarmBanner, DvAlarmList |
| 컨테이너 | DvPanel, DvGroupBox, DvContainer, DvScrollablePanel, DvTabControl, DvTablessControl, DvAccordion, DvTableLayoutPanel, DvSplitterTableLayoutPanel |
| 메뉴 | DvMenuStrip, DvContextMenuStrip |
| 대화상자 | DvMessageBox, DvInputBox, DvSelectorBox, DvColorPickerBox, DvDateTimePickerBox, DvKeypad, DvKeyboard, DvToast |

## 라이선스

MIT. 들어 있는 Font Awesome Free 의 라이선스(글꼴 SIL OFL 1.1, 아이콘 CC BY 4.0)는 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) 에 있습니다.
