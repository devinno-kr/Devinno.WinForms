using System.Diagnostics;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 행 목록의 스크롤 공통부: 스크롤 위치, 스크롤 칸(트랙·썸), 끌어 스크롤, 휠, 놓으면 관성.
    /// 기본은 세로(스크롤 칸 오른쪽). horizontal 이면 가로(스크롤 칸 아래, "높이"는 가로 길이로 읽는다).
    /// 행 배치·클릭 판정·그리기는 컨트롤 몫이다. 컨트롤은 마우스 이벤트를 Down/Move/Up 으로 넘긴다.
    /// </summary>
    internal sealed class RowScroll : IDisposable
    {
        private const float Slop = 4, Gutter = 10, BarThin = 4, BarThick = 6, BarMin = 20;   // 96 DPI 기준 px
        private const int WheelRows = 3;
        private const double FlingWindowMs = 100, FlingMinSpanMs = 8, FlingMinSpeed = 0.3, FlingStopSpeed = 0.02, FlingDecayMs = 325;   // 속도: px/ms

        private readonly Control owner;
        private readonly Func<SKRect> viewport;      // 테두리 안쪽
        private readonly Func<float> contentHeight;  // 모든 행 높이 합(px)
        private readonly Func<float> rowHeight;      // 휠 한 칸 = 3 행
        private readonly bool horizontal;

        private enum Press { None, Content, Thumb }
        private Press press;
        private bool moved, thumbHover;
        private Point downAt;
        private float scroll, downScroll, thumbGrab;
        private readonly List<(long Ticks, int Y)> samples = [];

        private readonly System.Windows.Forms.Timer flingTimer = new() { Interval = 15 };
        private double flingSpeed;   // 스크롤 위치 변화(px/ms)
        private long flingLast;

        /// <summary>관성 이동이 멈췄을 때(컨트롤이 올림 상태를 다시 구한다).</summary>
        public event Action? Settled;

        public RowScroll(Control owner, Func<SKRect> viewport, Func<float> contentHeight, Func<float> rowHeight, bool horizontal = false)
        {
            this.owner = owner; this.viewport = viewport; this.contentHeight = contentHeight; this.rowHeight = rowHeight; this.horizontal = horizontal;
            flingTimer.Tick += (_, _) => FlingStep();
        }

        private float Dpi => owner.DeviceDpi / 96F;
        private int Ax(Point p) => horizontal ? p.X : p.Y;   // 스크롤 방향 좌표

        #region 상태
        /// <summary>스크롤 위치(px). 0 ~ <see cref="Max"/>. 넣으면 관성은 멈춘다.</summary>
        public float Position
        {
            get => Math.Clamp(scroll, 0, Max);
            set { StopFling(); Set(value); }
        }

        public float Max => Math.Max(0, contentHeight() - (horizontal ? Area(false).Width : Area(false).Height));

        /// <summary>누르고 있는 중(내용이든 썸이든).</summary>
        public bool Pressing => press != Press.None;

        /// <summary>내용을 누른 뒤 아직 움직이지 않음(= 행을 누른 상태로 보일 때).</summary>
        public bool ContentDown => press == Press.Content && !moved;

        /// <summary>썸을 끄는 중이거나 내용을 끄는 중이거나 관성 중(행 올림 표시를 끈다).</summary>
        public bool Busy => press == Press.Thumb || (press == Press.Content && moved) || flingTimer.Enabled;

        public bool Flinging => flingTimer.Enabled;

        public Point DownAt => downAt;
        #endregion

        #region 영역
        /// <summary>행이 놓이는 영역(정수 픽셀). gutter 면 스크롤 칸(세로 = 오른쪽, 가로 = 아래)만큼 좁다.</summary>
        public SKRect Area(bool gutter)
        {
            var v = viewport();
            var r = new SKRect(MathF.Ceiling(v.Left), MathF.Ceiling(v.Top), MathF.Floor(v.Right), MathF.Floor(v.Bottom));
            if (gutter) { if (horizontal) r.Bottom -= MathF.Round(Gutter * Dpi); else r.Right -= MathF.Round(Gutter * Dpi); }
            return r;
        }

        /// <summary>행이 놓이는 영역. 넘칠 때만 스크롤 칸만큼 좁다.</summary>
        public SKRect Area() => Area(Max > 0);

        /// <summary>스크롤 칸(경계선 포함).</summary>
        public SKRect Track() { var c = Area(true); var f = Area(false); return horizontal ? new SKRect(f.Left, c.Bottom, f.Right, f.Bottom) : new SKRect(c.Right, f.Top, f.Right, f.Bottom); }

        public SKRect Thumb()
        {
            var t = Track();
            float max = Max, h = horizontal ? t.Width : t.Height;
            if (max <= 0 || h <= 0) return SKRect.Empty;
            float th = Math.Min(h, Math.Max(BarMin * Dpi, h * h / (h + max)));
            float y = (horizontal ? t.Left : t.Top) + (h - th) * (Position / max);
            return horizontal ? new SKRect(y, t.Top, y + th, t.Bottom) : new SKRect(t.Left, y, t.Right, y + th);
        }
        #endregion

        #region 입력
        /// <summary>왼쪽 누름. 스크롤 칸을 눌렀으면 true(행 처리를 하지 않는다).</summary>
        public bool Down(Point p)
        {
            StopFling();
            Reset();
            if (Max > 0 && Track().Contains(p.X, p.Y))
            {
                press = Press.Thumb;
                var th = Thumb();
                thumbGrab = th.Contains(p.X, p.Y) ? Ax(p) - (horizontal ? th.Left : th.Top) : (horizontal ? th.Width : th.Height) / 2;
                ThumbTo(Ax(p));
                owner.Invalidate();
                return true;
            }
            press = Press.Content;
            downAt = p; downScroll = Position;
            samples.Add((Stopwatch.GetTimestamp(), Ax(p)));
            return false;
        }

        /// <summary>움직임. 누른 상태를 처리했으면 true, 누르지 않았으면 썸 올림만 갱신하고 false.</summary>
        public bool Move(Point p)
        {
            // 누름 상태로만 판단한다(떼기 전에 캡처를 잃으면 Cancel 이 누름을 버린다)
            if (press == Press.Thumb) { ThumbTo(Ax(p)); return true; }
            if (press == Press.Content)
            {
                Sample(Ax(p));
                int dy = Ax(p) - Ax(downAt);
                if (!moved && Math.Abs(dy) >= Slop * Dpi) { moved = true; owner.Invalidate(); }
                if (moved && Max > 0) Set(downScroll - dy);
                return true;
            }
            bool th = Max > 0 && Track().Contains(p.X, p.Y);
            if (th != thumbHover) { thumbHover = th; owner.Invalidate(); }
            return false;
        }

        /// <summary>왼쪽 뗌. 내용을 누른 뒤 움직이지 않고 뗐으면 true(클릭 후보). 끌다 빠르게 놓았으면 관성을 시작한다.</summary>
        public bool Up(Point p)
        {
            if (press == Press.None) return false;
            var kind = press;
            bool wasMoved = moved;
            if (kind == Press.Content) Sample(Ax(p));
            double speed = kind == Press.Content && wasMoved ? ReleaseSpeed() : 0;
            Reset();
            owner.Invalidate();
            if (Math.Abs(speed) >= FlingMinSpeed && Max > 0) StartFling(speed);
            return kind == Press.Content && !wasMoved;
        }

        /// <summary>누름을 버린다(캡처를 잃었을 때·끌어 놓기를 시작할 때).</summary>
        public void Cancel() { if (press != Press.None) { Reset(); owner.Invalidate(); } }

        public void Leave() { if (thumbHover) { thumbHover = false; owner.Invalidate(); } }

        /// <summary>휠. 스크롤했으면 true(부모 패널까지 스크롤되지 않게 Handled 처리도 한다).</summary>
        public bool Wheel(MouseEventArgs e)
        {
            if (Max <= 0) return false;
            StopFling();
            Set(scroll - e.Delta / 120F * WheelRows * rowHeight());
            if (e is HandledMouseEventArgs he) he.Handled = true;
            return true;
        }

        /// <summary>위치를 delta 만큼 옮긴다. 관성·끌기는 그대로 이어진다(내용이 앞에서 줄거나 늘 때 보던 자리를 지키기).</summary>
        public void Shift(float delta)
        {
            float before = Position;
            Set(before + delta);
            downScroll += Position - before;
        }

        /// <summary>내용 높이가 줄었을 때 등 범위 밖 위치를 다시 맞춘다.</summary>
        public void Clamp() => Set(scroll);
        #endregion

        /// <summary>스크롤 칸(경계선 + 썸). 넘치지 않으면 아무것도 그리지 않는다.</summary>
        public void Draw(SKCanvas canvas, SKPaint p, SKColor line, SKColor sub, float lineWidth)
        {
            if (Max <= 0) return;
            var track = Track();
            p.Color = line;
            if (horizontal) canvas.DrawRect(track.Left, track.Top, track.Width, lineWidth, p);
            else canvas.DrawRect(track.Left, track.Top, lineWidth, track.Height, p);
            var th = Thumb();
            bool active = press == Press.Thumb || thumbHover;
            float w = (active ? BarThick : BarThin) * Dpi;
            p.Color = sub.WithAlpha(active ? (byte)200 : (byte)110);
            if (horizontal)
            {
                float cy = (track.Top + lineWidth + track.Bottom) / 2;
                canvas.DrawRoundRect(new SKRect(th.Left, cy - w / 2, th.Right, cy + w / 2), w / 2, w / 2, p);
            }
            else
            {
                float cx = (track.Left + lineWidth + track.Right) / 2;
                canvas.DrawRoundRect(new SKRect(cx - w / 2, th.Top, cx + w / 2, th.Bottom), w / 2, w / 2, p);
            }
        }

        public void Dispose() { flingTimer.Stop(); flingTimer.Dispose(); }

        private void Set(float value)
        {
            value = Math.Clamp(float.IsNaN(value) ? 0 : value, 0, Max);
            if (scroll != value) { scroll = value; owner.Invalidate(); }
        }

        private void ThumbTo(int y)
        {
            var t = Track(); var th = Thumb();
            float range = horizontal ? t.Width - th.Width : t.Height - th.Height;
            if (range > 0) Set((y - thumbGrab - (horizontal ? t.Left : t.Top)) / range * Max);
        }

        private void Reset()
        {
            press = Press.None;
            moved = false;
            samples.Clear();
        }

        #region Fling
        private void Sample(int y)
        {
            long now = Stopwatch.GetTimestamp();
            samples.Add((now, y));
            long keep = now - (long)(FlingWindowMs * Stopwatch.Frequency / 1000);
            while (samples.Count > 2 && samples[0].Ticks < keep) samples.RemoveAt(0);
        }

        // 놓기 직전 100ms 의 이동 속도 → 스크롤 위치 변화 속도(px/ms). 너무 짧은 구간이면 0
        private double ReleaseSpeed()
        {
            if (samples.Count < 2) return 0;
            long keep = samples[^1].Ticks - (long)(FlingWindowMs * Stopwatch.Frequency / 1000);
            var first = samples.FirstOrDefault(s => s.Ticks >= keep);
            double ms = (samples[^1].Ticks - first.Ticks) * 1000.0 / Stopwatch.Frequency;
            return ms < FlingMinSpanMs ? 0 : -(samples[^1].Y - first.Y) / ms;
        }

        private void StartFling(double speed)
        {
            flingSpeed = speed;
            flingLast = Stopwatch.GetTimestamp();
            flingTimer.Start();
        }

        public void StopFling()
        {
            if (!flingTimer.Enabled) return;
            flingTimer.Stop();
            owner.Invalidate();
        }

        private void FlingStep()
        {
            long now = Stopwatch.GetTimestamp();
            double dt = (now - flingLast) * 1000.0 / Stopwatch.Frequency;
            flingLast = now;
            FlingAdvance(dt);
        }

        // dt(ms) 만큼 관성 이동 후 감속. 끝에 닿거나 충분히 느려지면 멈춘다
        internal void FlingAdvance(double dt)
        {
            float before = scroll, target = (float)(scroll + flingSpeed * dt);
            Set(target);
            flingSpeed *= Math.Exp(-dt / FlingDecayMs);
            if (Math.Abs(flingSpeed) < FlingStopSpeed || scroll != target || scroll == before && dt > 0)
            {
                flingTimer.Stop();
                Settled?.Invoke();
                owner.Invalidate();
            }
        }
        #endregion
    }
}
