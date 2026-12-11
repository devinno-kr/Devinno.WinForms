namespace Devinno.WinForms.Utils
{
    /// <summary>막대 그래프(<see cref="Controls.DvBarGraphV"/>·<see cref="Controls.DvBarGraphH"/>)에서 시리즈를 놓는 방식.</summary>
    public enum DvBarGraphMode
    {
        /// <summary>시리즈마다 막대를 나란히(기본)</summary>
        List,
        /// <summary>시리즈를 한 막대에 쌓아서(음수 값은 0 으로 본다)</summary>
        Stack,
    }
}
