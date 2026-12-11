using System.ComponentModel;
using System.Reflection;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 시간 축 선 그래프: 시각이 붙은 기록(<see cref="SetDataSource"/>)의 시리즈 값을 시간 순서로 잇는다.
    /// 표시 범위(시작~끝)를 왼쪽부터 그리고, <see cref="DvTimeGraphBase.XScale"/> 보다 길면 가로로 스크롤한다.
    /// </summary>
    [ToolboxItem(true), DefaultProperty(nameof(Series))]
    public class DvTimeGraph : DvTimeGraphBase
    {
        #region Member Variables
        private DateTime? start, end;
        #endregion

        /// <inheritdoc/>
        private protected override bool AnchorRight => false;

        #region Method
        /// <summary>
        /// 기록을 넣는다. 기록마다 시각(<paramref name="timeProperty"/>)과 숫자 속성 값을 복사해 시간 순서로 둔다(같은 시각은 넣은 순서).
        /// 표시 범위는 <paramref name="start"/>(비우면 첫 기록) ~ <paramref name="end"/>(비우면 마지막 기록). 넣으면 시작으로 스크롤한다.
        /// </summary>
        /// <param name="timeProperty">시각으로 쓸 DateTime 속성 이름</param>
        /// <param name="values">기록 목록</param>
        /// <param name="start">표시 범위 시작(비우면 첫 기록)</param>
        /// <param name="end">표시 범위 끝(비우면 마지막 기록)</param>
        /// <exception cref="ArgumentNullException"><paramref name="values"/> 가 null.</exception>
        /// <exception cref="InvalidOperationException"><see cref="DvTimeGraphBase.Series"/> 가 비었을 때.</exception>
        /// <exception cref="ArgumentException">시각 속성이 없거나 DateTime 이 아닐 때, 시리즈 이름의 숫자 속성이 없을 때, 시작이 끝보다 늦을 때.</exception>
        public void SetDataSource<T>(string timeProperty, IEnumerable<T> values, DateTime? start = null, DateTime? end = null)
        {
            ArgumentNullException.ThrowIfNull(values);
            if (Series.Count == 0) throw new InvalidOperationException("Series 가 없습니다.");
            if (start > end) throw new ArgumentException("시작이 끝보다 늦습니다.", nameof(start));
            var timeProp = typeof(T).GetProperty(timeProperty, BindingFlags.Public | BindingFlags.Instance);
            if (timeProp == null || !timeProp.CanRead || timeProp.PropertyType != typeof(DateTime))
                throw new ArgumentException($"시각으로 쓸 DateTime 속성이 없습니다: {timeProperty}", nameof(timeProperty));
            var nums = NumericProps(typeof(T), nameof(values));

            var ls = new List<TimePoint>();
            foreach (var v in values)
            {
                if (v is null) continue;
                ls.Add(new TimePoint((DateTime)timeProp.GetValue(v)!, nums.ToDictionary(p => p.Name, p => Convert.ToDouble(p.GetValue(v)))));
            }
            points.Clear();
            points.AddRange(ls.OrderBy(x => x.Time));   // 안정 정렬
            this.start = start; this.end = end;
            OnPointsChanged();
            ScrollPosition = 0;
            ClearView();
        }
        #endregion

        /// <inheritdoc/>
        private protected override (DateTime Start, DateTime End)? Span()
        {
            if (DesignMode) return base.Span();
            if (points.Count == 0 && (start == null || end == null)) return null;
            var s = start ?? points[0].Time;
            var e = end ?? points[^1].Time;
            return (s, e < s ? s : e);
        }
    }
}
