namespace Devinno.WinForms.Utils
{
    /// <summary>
    /// 알람 등급(<see cref="Datas.DvAlarmItem.Priority"/>). 위에 있을수록 높다: 같은 확인 상태 안에서 긴급 → 경고 → 주의 순으로 놓인다.
    /// </summary>
    public enum DvAlarmPriority
    {
        /// <summary>긴급 — 바로 조치할 알람.</summary>
        Critical,
        /// <summary>경고 — 조치가 필요하지만 긴급보다 낮다.</summary>
        Major,
        /// <summary>주의 — 점검·확인을 권하는 알람.</summary>
        Minor,
    }
}
