using System.ComponentModel;
using System.Reflection;
using Devinno.WinForms.Utils;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 실시간 추세 그래프: <see cref="Start"/> 한 객체의 시리즈 속성을 <see cref="Interval"/> 마다 읽어 현재 시각으로 쌓는다(<see cref="MaximumXScale"/> 지난 점은 지운다).
    /// 오른쪽 끝이 가장 새 점이다. 오른쪽 끝에 있으면 새 점을 따라가고, 과거로 스크롤하면 그 시각에 머문다(오른쪽 끝으로 돌아가면 다시 따라간다).
    /// 값을 못 읽으면 그 시리즈는 NaN(선이 끊김)으로 넣고 수집은 계속한다. 값 보기 버튼 아래 일시정지 버튼(<see cref="Pause"/>).
    /// </summary>
    [ToolboxItem(true), DefaultProperty(nameof(Series))]
    public class DvTrendGraph : DvTimeGraphBase
    {
        #region Properties
        /// <summary>읽는 간격(ms).</summary>
        /// <exception cref="ArgumentOutOfRangeException">50 보다 작을 때.</exception>
        [Category("Behavior"), Description("읽는 간격(ms)"), DefaultValue(1000)]
        public int Interval
        {
            get => interval;
            set { ArgumentOutOfRangeException.ThrowIfLessThan(value, 50); interval = value; timer.Interval = value; }
        }

        /// <summary>보관 기간. 이보다 오래된 점은 지운다(<see cref="DvTimeGraphBase.XScale"/> 보다 짧으면 XScale 만큼 보관).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Behavior"), Description("보관 기간"), DefaultValue(typeof(TimeSpan), "1.00:00:00")]
        public TimeSpan MaximumXScale
        {
            get => retention;
            set { ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero); retention = value; }
        }

        /// <summary>일시정지. 켜면 화면의 데이터가 멈추고(수집은 계속), 끄면 그동안 쌓인 점까지 다시 그린다. 스크롤·값 보기는 그대로 된다.</summary>
        [Category("Behavior"), Description("일시정지"), DefaultValue(false)]
        public bool Pause
        {
            get => frozen != null;
            set { if (Pause != value) Keep(() => frozen = value ? [.. points] : null); }
        }

        /// <summary>수집 중인지.</summary>
        [Browsable(false)]
        public bool IsStart { get; private set; }
        #endregion

        #region Member Variables
        private int interval = 1000;
        private TimeSpan retention = TimeSpan.FromDays(1);
        private readonly System.Windows.Forms.Timer timer;
        private object? source;
        private Type? sourceType;
        private List<PropertyInfo> props = [];
        private List<TimePoint>? frozen;   // 일시정지 중 그릴 점
        #endregion

        #region Constructor
        /// <summary>추세 그래프를 만든다.</summary>
        public DvTrendGraph()
        {
            timer = OwnerTimer.Create(this, static g => g.Collect(DateTime.Now));
            timer.Interval = interval;
        }
        #endregion

        /// <inheritdoc/>
        private protected override bool AnchorRight => true;

        /// <inheritdoc/>
        private protected override IReadOnlyList<TimePoint> Points => frozen ?? base.Points;

        /// <inheritdoc/>
        private protected override string? Fab2Icon => "fa-pause";

        /// <inheritdoc/>
        private protected override bool Fab2On => Pause;

        /// <inheritdoc/>
        private protected override void Fab2Click() => Pause = !Pause;

        #region Method
        /// <summary>
        /// 수집을 시작한다. 쌓인 점을 지우고 일시정지를 풀고, 바로 한 번 읽은 뒤 <see cref="Interval"/> 마다 읽는다. 수집 중에 다시 불러도 된다(처음부터 다시).
        /// </summary>
        /// <param name="source">읽을 객체. 시리즈 이름의 숫자 속성을 가진다.</param>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> 가 null.</exception>
        /// <exception cref="InvalidOperationException"><see cref="DvTimeGraphBase.Series"/> 가 비었을 때.</exception>
        /// <exception cref="ArgumentException">시리즈 이름의 숫자 속성이 없을 때.</exception>
        public void Start<T>(T source)
        {
            ArgumentNullException.ThrowIfNull(source);
            if (Series.Count == 0) throw new InvalidOperationException("Series 가 없습니다.");
            props = NumericProps(typeof(T), nameof(source));
            this.source = source; sourceType = typeof(T);
            timer.Stop();
            points.Clear(); frozen = null;
            ClearView();
            OnPointsChanged();
            Collect(DateTime.Now);
            if (!DesignMode) timer.Start();
            IsStart = true;
        }

        /// <summary>수집을 멈춘다. 쌓인 점은 그대로 둔다.</summary>
        public void Stop()
        {
            timer.Stop();
            IsStart = false;
        }

        /// <summary>수집 중 읽을 객체를 바꾼다.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> 가 null.</exception>
        /// <exception cref="InvalidOperationException">수집 중이 아닐 때.</exception>
        /// <exception cref="ArgumentException">타입이 <see cref="Start"/> 때와 다를 때.</exception>
        public void SetData<T>(T source)
        {
            ArgumentNullException.ThrowIfNull(source);
            if (!IsStart) throw new InvalidOperationException("수집 중이 아닙니다(Start 먼저).");
            if (typeof(T) != sourceType) throw new ArgumentException($"Start 때와 타입이 다릅니다: {sourceType?.Name}", nameof(source));
            this.source = source;
        }
        #endregion

        #region Collect
        // 한 번 읽어 now 로 덧붙이고 보관 기간 지난 점을 지운다. 못 읽은 값은 NaN(Tick 에서 예외가 나가면 앱이 죽는다)
        private void Collect(DateTime now)
        {
            if (source == null) return;
            var vals = new Dictionary<string, double>(props.Count);
            foreach (var p in props)
            {
                double v;
                try { v = Convert.ToDouble(p.GetValue(source)); } catch { v = double.NaN; }
                vals[p.Name] = v;
            }
            if (points.Count > 0 && now < points[^1].Time)
            {
                // PC 시계가 뒤로 갔다: 쌓인 점을 그만큼 앞으로 옮겨 순서·간격을 지키고, 새 점은 지금 시각으로 이어 간다
                var back = points[^1].Time - now + TimeSpan.FromMilliseconds(interval);
                for (int i = 0; i < points.Count; i++) points[i] = points[i] with { Time = points[i].Time - back };
            }
            Keep(() =>
            {
                points.Add(new TimePoint(now, vals));
                int old = 0, n = points.Count;
                var limit = now - (retention > XScale ? retention : XScale);
                while (old < n && points[old].Time < limit) old++;
                if (old > 0) points.RemoveRange(0, old);
            });
        }

        // 점을 바꾸면서 보는 자리를 지킨다: 끝이면 끝을 따라가고, 아니면 보던 시각에 머문다(지워졌으면 남은 처음으로). 관성은 끊지 않는다
        private void Keep(Action change)
        {
            var vs = ViewStart(Arrange());
            bool atEnd = AtEnd();
            change();
            OnPointsChanged();
            Hold(atEnd, vs);
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing) { timer.Stop(); timer.Dispose(); }
            base.Dispose(disposing);
        }
        #endregion
    }
}
