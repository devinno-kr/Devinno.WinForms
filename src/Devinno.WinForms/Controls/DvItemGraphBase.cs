using System.ComponentModel;
using System.Reflection;
using Devinno.WinForms.Datas;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 이름 붙은 항목(<see cref="SetDataSource"/>)의 시리즈 값을 그리는 그래프(<see cref="DvGraphBase"/>·<see cref="DvCircleGraph"/>)의 공통 부분.
    /// 항목 데이터 복사·검사.
    /// </summary>
    [ToolboxItem(false)]
    public abstract class DvItemGraphBase : DvSeriesGraphBase
    {
        #region Properties
        /// <summary>항목 이름(<see cref="SetDataSource"/> 순서).</summary>
        [Browsable(false)]
        public IReadOnlyList<string> Names => [.. datas.Select(x => x.Name)];
        #endregion

        #region Member Variables
        private protected sealed record Item(string Name, Dictionary<string, double> Values);

        private protected readonly List<Item> datas = [];
        #endregion

        #region Constructor
        private protected DvItemGraphBase() { }
        #endregion

        #region Method
        /// <summary>
        /// 항목을 넣는다. 항목마다 이름(<paramref name="nameProperty"/>)과 숫자 속성 값을 복사해 둔다(나중에 원본을 바꿔도 그래프는 그대로).
        /// </summary>
        /// <param name="nameProperty">항목 이름으로 쓸 string 속성 이름</param>
        /// <param name="values">항목 목록</param>
        /// <exception cref="ArgumentNullException"><paramref name="values"/> 가 null.</exception>
        /// <exception cref="InvalidOperationException"><c>Series</c> 가 비었을 때.</exception>
        /// <exception cref="ArgumentException">이름 속성이 없거나 string 이 아닐 때, 시리즈 이름의 숫자 속성이 없을 때.</exception>
        public void SetDataSource<T>(string nameProperty, IEnumerable<T> values)
        {
            ArgumentNullException.ThrowIfNull(values);
            if (GraphSeries.Count == 0) throw new InvalidOperationException("Series 가 없습니다.");
            var props = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanRead && p.GetIndexParameters().Length == 0).ToList();
            var nameProp = props.FirstOrDefault(p => p.Name == nameProperty);
            if (nameProp == null || nameProp.PropertyType != typeof(string))
                throw new ArgumentException($"이름으로 쓸 string 속성이 없습니다: {nameProperty}", nameof(nameProperty));
            var nums = props.Where(p => numericTypes.Contains(p.PropertyType)).ToList();
            var missing = GraphSeries.Select(s => s.Name).Where(n => !nums.Any(p => p.Name == n)).Distinct().ToList();
            if (missing.Count > 0) throw new ArgumentException($"데이터에 이 이름의 숫자 속성이 없습니다: {string.Join(", ", missing)}", nameof(values));

            datas.Clear();
            foreach (var v in values)
            {
                if (v is null) continue;
                datas.Add(new Item((string?)nameProp.GetValue(v) ?? "", nums.ToDictionary(p => p.Name, p => Convert.ToDouble(p.GetValue(v)))));
            }
            OnDataChanged();
        }
        #endregion

        #region Value
        private protected static double Value(Item it, DvGraphSeries ser) => it.Values.TryGetValue(ser.Name, out var v) && double.IsFinite(v) ? v : 0;

        // 없거나 유한하지 않으면 NaN(선 끊김·값 상자 "-")
        private protected static double Raw(Item it, DvGraphSeries ser) => it.Values.TryGetValue(ser.Name, out var v) && double.IsFinite(v) ? v : double.NaN;
        #endregion
    }
}
