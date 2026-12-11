namespace Devinno.WinForms.Utils
{
    /// <summary>선 그래프(<see cref="Controls.DvLineGraph"/>)의 값 축 방식.</summary>
    public enum DvGraphAxisMode
    {
        /// <summary>모든 시리즈가 값 축 하나를 같이 쓴다(기본)</summary>
        Shared,
        /// <summary>시리즈마다 자기 범위의 값 축(왼쪽에 나란히, 시리즈 색)</summary>
        PerSeries,
    }
}
