using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Datas
{
    /// <summary>
    /// 알람 한 건(<see cref="Controls.DvAlarmBanner"/>·<see cref="Controls.DvAlarmList"/> 의 Items).
    /// 알람을 만들고 저장하고 확인 처리하는 것은 앱 몫이다. 컨트롤은 이 값을 보여 주기만 하고 바꾸지 않는다.
    /// </summary>
    /// <remarks>실행 중에 값을 바꿨으면 그 컨트롤의 Invalidate 를 부른다.</remarks>
    public class DvAlarmItem
    {
        /// <summary>알람 번호(앱이 정한다). 확인 요청 때 알람을 찾는 데 쓴다.</summary>
        public long Id { get; set; }
        /// <summary>발생 시각. 같은 확인 상태·등급 안에서는 최신이 먼저 놓인다.</summary>
        public DateTime Time { get; set; }
        /// <summary>등급. 색과 정렬을 정한다.</summary>
        public DvAlarmPriority Priority { get; set; }
        /// <summary>알람 글(한 줄로 보인다).</summary>
        public string Message { get; set; } = "";
        /// <summary>발생 장비·태그 등. 없으면 null.</summary>
        public string? Source { get; set; }
        /// <summary>확인(ACK)됐는지. 확인된 알람은 미확인 알람 뒤로 가고 깜빡이지 않는다.</summary>
        public bool Acked { get; set; }
        /// <summary>확인한 시각. 목록의 확인 칸에 "확인 HH:mm" 로 보인다. 확인 전에는 null.</summary>
        public DateTime? AckTime { get; set; }
    }

    /// <summary>알람 확인 요청 이벤트의 인자.</summary>
    public class DvAlarmEventArgs(DvAlarmItem item) : EventArgs
    {
        /// <summary>확인하려는 알람.</summary>
        public DvAlarmItem Item { get; } = item;
    }

    // 배너·목록이 같이 쓰는 정렬·색·글자·깜빡임
    internal static class AlarmView
    {
        public const int BlinkMs = 500;

        // 미확인 → 긴급·경고·주의 → 최신. null 항목은 뺀다
        public static List<DvAlarmItem> Ordered(IEnumerable<DvAlarmItem?>? items)
            => items == null ? [] : [.. items.OfType<DvAlarmItem>().OrderBy(a => a.Acked).ThenBy(a => a.Priority).ThenByDescending(a => a.Time)];

        public static SKColor Color(DvTheme t, DvAlarmPriority p) => p switch
        {
            DvAlarmPriority.Critical => t.AlarmCritical,
            DvAlarmPriority.Major => t.AlarmMajor,
            _ => t.AlarmMinor,
        };

        public static string Label(DvAlarmPriority p) => p switch
        {
            DvAlarmPriority.Critical => "긴급",
            DvAlarmPriority.Major => "경고",
            _ => "주의",
        };

        // 시계로 정하므로 배너·목록이 각자 타이머를 돌려도 같이 깜빡인다
        public static bool BlinkOn => Environment.TickCount64 / BlinkMs % 2 == 0;

        public static SKColor Mix(SKColor a, SKColor b, float t)
            => new((byte)(a.Red + (b.Red - a.Red) * t), (byte)(a.Green + (b.Green - a.Green) * t), (byte)(a.Blue + (b.Blue - a.Blue) * t), a.Alpha);
    }
}
