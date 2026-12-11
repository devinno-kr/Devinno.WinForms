using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Reflection;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;
using Devinno.WinForms.Datas;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 작은 실시간 추세 그래프. <see cref="Start"/> 로 데이터 객체를 넘기면 <see cref="Interval"/> 마다 <see cref="Series"/> 이름의 속성을 읽어 쌓고,
    /// 최근 <see cref="XScale"/> 만큼을 그린다(가로 = 시간, 세로 = <see cref="Minimum"/>~<see cref="Maximum"/> 고정, 모든 선 공통).
    /// <list type="bullet">
    /// <item>축·범례 없이 선(+선 아래 칠하기), 기준선(점선), 축값(왼쪽 위 최댓값·왼쪽 아래 최솟값·오른쪽 아래 XScale, <see cref="AxisTextDraw"/>)만 그린다.</item>
    /// <item>수집은 UI 스레드 타이머로 한다. 데이터 객체의 속성은 다른 스레드(통신 등)에서 바꿔도 된다.</item>
    /// <item>디자이너에서는 선마다 예시 곡선을 그린다.</item>
    /// </list>
    /// </summary>
    [ToolboxItem(true), DefaultProperty(nameof(Series))]
    public class DvSparkline : DvControl
    {
        #region Properties
        /// <summary>선 목록. 이름이 데이터 객체의 속성 이름이다. 실행 중에 항목 값을 바꿨으면 Invalidate 를 부른다.</summary>
        [Category("Behavior"), Description("선 목록"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvSparklineSeries> Series
        {
            get => series;
            set { series = value ?? []; Invalidate(); }
        }

        /// <summary>기준선 목록(점선).</summary>
        [Category("Behavior"), Description("기준선 목록"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvSparklineBaseline> Baselines
        {
            get => baselines;
            set { baselines = value ?? []; Invalidate(); }
        }

        /// <summary>세로 최솟값(모든 선 공통).</summary>
        [Category("Behavior"), Description("최솟값"), DefaultValue(0D)]
        public double Minimum
        {
            get => minimum;
            set { if (minimum != value) { minimum = value; Invalidate(); } }
        }

        /// <summary>세로 최댓값(모든 선 공통). <see cref="Minimum"/> 이하이면 선·기준선을 그리지 않는다.</summary>
        [Category("Behavior"), Description("최댓값"), DefaultValue(100D)]
        public double Maximum
        {
            get => maximum;
            set { if (maximum != value) { maximum = value; Invalidate(); } }
        }

        /// <summary>보여 줄 시간 폭(가장 최근 값이 오른쪽 끝).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Behavior"), Description("보여 줄 시간 폭"), DefaultValue(typeof(TimeSpan), "00:01:00")]
        public TimeSpan XScale
        {
            get => xScale;
            set
            {
                ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero);
                if (xScale != value) { xScale = value; Invalidate(); }
            }
        }

        /// <summary>값을 보관할 시간 폭. 이보다 오래된 값은 버린다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Behavior"), Description("보관할 시간 폭"), DefaultValue(typeof(TimeSpan), "00:10:00")]
        public TimeSpan MaximumXScale
        {
            get => maximumXScale;
            set { ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero); maximumXScale = value; }
        }

        /// <summary>수집 간격(ms).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Behavior"), Description("수집 간격(ms)"), DefaultValue(1000)]
        public int Interval
        {
            get => interval;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
                interval = value;
                if (timer is not null) timer.Interval = value;
            }
        }

        /// <summary>최댓값·최솟값·기준선 값 서식(.NET 숫자 서식, 예: 0, 0.0, N1). 비우면 기본 서식.</summary>
        /// <exception cref="ArgumentException">서식이 잘못되었을 때.</exception>
        [Category("Appearance"), Description("값 서식"), DefaultValue(null)]
        public string? Format
        {
            get => format;
            set
            {
                value = Util.Normalize(value);
                try { _ = 0D.ToString(value); }
                catch (FormatException) { throw new ArgumentException($"숫자 서식이 아닙니다: \"{value}\" (예: 0, 0.0, N1)", nameof(value)); }
                if (format != value) { format = value; Invalidate(); }
            }
        }

        /// <summary>선 아래를 선 색으로 칠할지(위 55% → 아래 투명).</summary>
        [Category("Appearance"), Description("선 아래 칠하기"), DefaultValue(false)]
        public bool AreaDraw
        {
            get => areaDraw;
            set { if (areaDraw != value) { areaDraw = value; Invalidate(); } }
        }

        /// <summary>축값(왼쪽 위 최댓값·왼쪽 아래 최솟값·오른쪽 아래 XScale)을 쓸지. 끄면 그 글자 줄만큼 그래프가 넓어진다.</summary>
        [Category("Appearance"), Description("축값 표시"), DefaultValue(true)]
        public bool AxisTextDraw
        {
            get => axisTextDraw;
            set { if (axisTextDraw != value) { axisTextDraw = value; Invalidate(); } }
        }

        /// <summary>선 두께(px, 96 DPI 기준). 0 이면 선을 그리지 않는다(칠하기는 그린다).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("선 두께"), DefaultValue(1.5F)]
        public float LineWidth
        {
            get => lineWidth;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                if (lineWidth != value) { lineWidth = value; Invalidate(); }
            }
        }

        /// <summary>수집 중인지(<see cref="Start"/> ~ <see cref="Stop"/>).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsStart => timer?.Enabled == true;

        /// <summary>화면을 멈춘다. 멈춘 동안에도 수집은 계속하고, 풀면 최근 값으로 돌아온다.</summary>
        /// <remarks>멈춘 시간이 <see cref="MaximumXScale"/> − <see cref="XScale"/> 보다 길면 멈춘 화면의 오래된 쪽부터 지워진다.</remarks>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Pause
        {
            get => paused;
            set
            {
                if (paused == value) return;
                paused = value;
                if (!paused && samples.Count > 0) viewEnd = samples[^1].Time;
                Invalidate();
            }
        }

        /// <summary>쓰지 않는다(글자를 그리지 않는다).</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [AllowNull]
        public override string Text { get => base.Text; set => base.Text = value; }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(200, 80);
        #endregion

        #region Member Variables
        private List<DvSparklineSeries> series = [];
        private List<DvSparklineBaseline> baselines = [];
        private double minimum, maximum = 100;
        private TimeSpan xScale = TimeSpan.FromMinutes(1), maximumXScale = TimeSpan.FromMinutes(10);
        private int interval = 1000;
        private string? format;
        private bool areaDraw, axisTextDraw = true;
        private float lineWidth = 1.5F;

        // 수집: Start 때 정한 이름·속성 순서로 값을 쌓는다. 시각은 Stopwatch 타임스탬프(시계 변경에 흔들리지 않음)
        private readonly record struct Sample(long Time, double[] Values);
        private readonly List<Sample> samples = [];
        private object? data;
        private string[] names = [];
        private PropertyInfo[] props = [];
        private long viewEnd;   // 화면 오른쪽 끝 시각(멈춤 중에는 그대로)
        private bool paused;
        private System.Windows.Forms.Timer? timer;

        private static readonly HashSet<Type> numericTypes =
            [typeof(double), typeof(float), typeof(decimal), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong)];
        #endregion

        #region Method
        /// <summary>수집을 시작한다. 쌓아 둔 값은 지운다.</summary>
        /// <param name="data">값을 읽을 객체. <see cref="Series"/> 의 이름마다 같은 이름의 public 숫자 속성이 있어야 한다.</param>
        /// <exception cref="ArgumentNullException"><paramref name="data"/> 가 null.</exception>
        /// <exception cref="InvalidOperationException">이미 수집 중이거나 <see cref="Series"/> 가 비었을 때.</exception>
        /// <exception cref="ArgumentException">속성이 없는 선 이름이 있을 때.</exception>
        public void Start(object data)
        {
            ArgumentNullException.ThrowIfNull(data);
            if (IsStart) throw new InvalidOperationException("이미 수집 중입니다.");
            if (series.Count == 0) throw new InvalidOperationException("Series 가 없습니다.");

            var all = data.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                          .Where(p => p.CanRead && p.GetIndexParameters().Length == 0 && numericTypes.Contains(p.PropertyType))
                          .ToDictionary(p => p.Name);
            var missing = series.Select(s => s.Name).Where(n => !all.ContainsKey(n)).Distinct().ToList();
            if (missing.Count > 0) throw new ArgumentException($"데이터에 이 이름의 숫자 속성이 없습니다: {string.Join(", ", missing)}", nameof(data));

            names = series.Select(s => s.Name).Distinct().ToArray();
            props = names.Select(n => all[n]).ToArray();
            this.data = data;
            samples.Clear();
            paused = false;

            if (timer is null)
            {
                timer = new System.Windows.Forms.Timer();
                timer.Tick += (_, _) => { AddSample(); Invalidate(); };
            }
            timer.Interval = interval;
            AddSample();
            timer.Start();
            Invalidate();
        }

        /// <summary>수집을 멈춘다. 쌓인 값은 그대로 보인다.</summary>
        public void Stop() => timer?.Stop();

        /// <summary>수집 중에 값을 읽을 객체를 바꾼다(같은 형식이어야 한다).</summary>
        /// <exception cref="ArgumentNullException"><paramref name="data"/> 가 null.</exception>
        /// <exception cref="InvalidOperationException">수집 중이 아닐 때.</exception>
        /// <exception cref="ArgumentException"><see cref="Start"/> 때와 형식이 다를 때.</exception>
        public void SetData(object data)
        {
            ArgumentNullException.ThrowIfNull(data);
            if (!IsStart) throw new InvalidOperationException("수집 중이 아닙니다.");
            if (data.GetType() != this.data!.GetType()) throw new ArgumentException($"Start 때와 형식이 다릅니다: {this.data.GetType().Name}", nameof(data));
            this.data = data;
        }

        private void AddSample()
        {
            if (data is null) return;
            var v = new double[props.Length];
            for (int i = 0; i < props.Length; i++) v[i] = Convert.ToDouble(props[i].GetValue(data));

            long now = Stopwatch.GetTimestamp();
            samples.Add(new Sample(now, v));
            if (!paused) viewEnd = now;

            long keep = (long)(maximumXScale.TotalSeconds * Stopwatch.Frequency);
            int old = 0;
            while (old < samples.Count && now - samples[old].Time > keep) old++;
            if (old > 0) samples.RemoveRange(0, old);
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            var pad = Padding;
            var content = new SKRect(pad.Left, pad.Top, Width - pad.Right, Height - pad.Bottom);
            string family = Util.ToFontFamily(FontName);
            float px = FontPx;
            float lh = Util.MeasureText("0", family, px, FontStyle).Height;
            float tb = axisTextDraw ? lh + 2 : 2;   // 축값을 쓰면 위아래 글자 줄은 비운다
            var graph = new SKRect(content.Left + 2, content.Top + tb, content.Right - 2, content.Bottom - tb);

            if (graph.Width > 0 && graph.Height > 0 && maximum > minimum)
            {
                var sp = canvas.Save();
                var clip = graph;
                clip.Inflate(lineWidth * DpiScale / 2F + 0.5F, lineWidth * DpiScale / 2F + 0.5F);   // 최솟값·최댓값에 있는 선이 반만 잘리지 않게(범위 밖 값은 잘린다)
                canvas.ClipRect(clip);
                if (DesignMode) DrawDesignSample(canvas, graph);
                else DrawSamples(canvas, graph);
                canvas.RestoreToCount(sp);

                DrawBaselines(canvas, graph, family, px, lh);
            }

            if (!axisTextDraw) return;
            var cText = Util.ToColor(TextColor);
            string sMax = maximum.ToString(format), sMin = minimum.ToString(format), sX = FormatXScale(xScale);
            Util.DrawText(canvas, sMax, family, px, FontStyle, SKRect.Create(content.Left + 4, content.Top + 1, content.Width - 8, lh), cText, ContentAlignment.MiddleLeft, false);
            Util.DrawText(canvas, sMin, family, px, FontStyle, SKRect.Create(content.Left + 4, content.Bottom - lh - 1, content.Width - 8, lh), cText, ContentAlignment.MiddleLeft, false);
            Util.DrawText(canvas, sX, family, px, FontStyle, SKRect.Create(content.Left + 4, content.Bottom - lh - 1, content.Width - 8, lh), cText, ContentAlignment.MiddleRight, false);
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing) timer?.Dispose();
            base.Dispose(disposing);
        }
        #endregion

        #region Draw
        private float MapY(double v, SKRect graph) => graph.Bottom - (float)((v - minimum) / (maximum - minimum)) * graph.Height;

        // 최근 XScale 만큼. 왼쪽 끝 바로 앞 값 하나를 더 넣어 선이 왼쪽 끝까지 이어지게(밖은 잘린다)
        private void DrawSamples(SKCanvas canvas, SKRect graph)
        {
            if (samples.Count == 0) return;
            double freq = Stopwatch.Frequency, spanTicks = xScale.TotalSeconds * freq;
            long start = viewEnd - (long)spanTicks;

            int first = samples.FindIndex(s => s.Time >= start);
            if (first < 0) return;
            if (first > 0) first--;
            int last = samples.FindLastIndex(s => s.Time <= viewEnd);
            if (last < first) return;

            foreach (var ser in series)
            {
                int k = Array.IndexOf(names, ser.Name);
                if (!ser.Visible || k < 0) continue;
                var pts = new List<SKPoint>(last - first + 1);
                for (int i = first; i <= last; i++)
                {
                    double v = samples[i].Values[k];
                    if (!double.IsFinite(v)) continue;
                    pts.Add(new SKPoint(graph.Left + (float)((samples[i].Time - start) / spanTicks) * graph.Width, MapY(v, graph)));
                }
                DrawSeries(canvas, graph, pts, Util.ToColor(ser.Color));
            }
        }

        // 디자이너: 선마다 정해진 예시 곡선(Going 과 같은 식, 범위의 15~85%)
        private void DrawDesignSample(SKCanvas canvas, SKRect graph)
        {
            const int n = 60;
            for (int s = 0; s < series.Count; s++)
            {
                if (!series[s].Visible) continue;
                var pts = new List<SKPoint>(n);
                for (int i = 0; i < n; i++)
                {
                    double w = (Math.Sin(i * 0.3 + s * 1.1) + 1) / 2;
                    pts.Add(new SKPoint(graph.Left + graph.Width * i / (n - 1), MapY(minimum + (maximum - minimum) * (0.15 + 0.7 * w), graph)));
                }
                DrawSeries(canvas, graph, pts, Util.ToColor(series[s].Color));
            }
        }

        private void DrawSeries(SKCanvas canvas, SKRect graph, List<SKPoint> pts, SKColor c)
        {
            if (pts.Count == 0 || c.Alpha == 0) return;
            float lw = lineWidth * DpiScale;
            if (pts.Count == 1)
            {
                using var dot = new SKPaint { Color = c, IsAntialias = true };
                canvas.DrawCircle(pts[0], lw + 0.5F, dot);
                return;
            }

            using var pb = new SKPathBuilder();
            pb.MoveTo(pts[0]);
            var m = Slopes(pts);
            for (int i = 0; i < pts.Count - 1; i++)
            {
                float h = (pts[i + 1].X - pts[i].X) / 3F;
                pb.CubicTo(pts[i].X + h, pts[i].Y + m[i] * h, pts[i + 1].X - h, pts[i + 1].Y - m[i + 1] * h, pts[i + 1].X, pts[i + 1].Y);
            }
            using var line = pb.Snapshot();

            if (areaDraw)
            {
                pb.LineTo(pts[^1].X, graph.Bottom);
                pb.LineTo(pts[0].X, graph.Bottom);
                pb.Close();
                using var area = pb.Detach();
                using var p = new SKPaint { IsAntialias = true };
                p.Shader = SKShader.CreateLinearGradient(new SKPoint(0, graph.Top), new SKPoint(0, graph.Bottom),
                                                         [c.WithAlpha((byte)(c.Alpha * 140 / 255)), c.WithAlpha(0)], SKShaderTileMode.Clamp);
                canvas.DrawPath(area, p);
            }

            if (lw > 0)
            {
                using var p = new SKPaint { Color = c, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = lw, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };
                canvas.DrawPath(line, p);
            }
        }

        // 점선 + 선 위 왼쪽 이름·오른쪽 값(기준선 색)
        private void DrawBaselines(SKCanvas canvas, SKRect graph, string family, float px, float lh)
        {
            if (baselines.Count == 0) return;
            using var dash = SKPathEffect.CreateDash([3 * DpiScale, 3 * DpiScale], 0);
            foreach (var bl in baselines)
            {
                if (bl.Value < minimum || bl.Value > maximum) continue;
                var c = Util.ToColor(bl.Color);
                float y = MathF.Floor(MapY(bl.Value, graph)) + 0.5F;   // 1px 선이 두 줄로 번지지 않게
                using (var p = new SKPaint { Color = c, Style = SKPaintStyle.Stroke, StrokeWidth = 1, PathEffect = dash })
                    canvas.DrawLine(graph.Left, y, graph.Right, y, p);

                var rt = SKRect.Create(graph.Left + 4, y - lh - 1, graph.Width - 8, lh);
                Util.DrawText(canvas, bl.Name, family, px, FontStyle, rt, c, ContentAlignment.MiddleLeft, false);
                Util.DrawText(canvas, bl.Value.ToString(format), family, px, FontStyle, rt, c, ContentAlignment.MiddleRight, false);
            }
        }

        // 점마다 접선 기울기(Steffen 단조 3차 보간): 곡선이 모든 점을 지나고, 점과 점 사이에서 두 점의 값 범위를 넘지 않는다
        internal static float[] Slopes(List<SKPoint> p)
        {
            int n = p.Count;
            var s = new float[n - 1];
            for (int i = 0; i < n - 1; i++)
            {
                float dx = p[i + 1].X - p[i].X;
                s[i] = dx > 0 ? (p[i + 1].Y - p[i].Y) / dx : 0;   // 같은 시각(가로 위치)이 겹치면 기울기 0
            }

            var m = new float[n];
            m[0] = s[0]; m[n - 1] = s[n - 2];
            for (int i = 1; i < n - 1; i++)
            {
                float h0 = p[i].X - p[i - 1].X, h1 = p[i + 1].X - p[i].X;
                float q = h0 + h1 > 0 ? (s[i - 1] * h1 + s[i] * h0) / (h0 + h1) : 0;
                m[i] = (MathF.Sign(s[i - 1]) + MathF.Sign(s[i])) * Math.Min(Math.Min(Math.Abs(s[i - 1]), Math.Abs(s[i])), 0.5F * Math.Abs(q));
            }
            return m;
        }

        // 1h / 5m / 30s / 500ms (Going 과 같은 규칙)
        private static string FormatXScale(TimeSpan ts)
        {
            if (ts.TotalHours >= 1 && ts.TotalHours == Math.Floor(ts.TotalHours)) return $"{(int)ts.TotalHours}h";
            if (ts.TotalMinutes >= 1 && ts.TotalMinutes == Math.Floor(ts.TotalMinutes)) return $"{(int)ts.TotalMinutes}m";
            if (ts.TotalSeconds >= 1) return $"{(int)ts.TotalSeconds}s";
            return $"{(int)ts.TotalMilliseconds}ms";
        }
        #endregion
    }
}
