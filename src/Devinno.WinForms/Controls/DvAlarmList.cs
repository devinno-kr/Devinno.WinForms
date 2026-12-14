using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 알람 목록: 머리행(시간·등급·메시지·확인) 아래로 알람을 미확인 → 긴급·경고·주의 → 최신 순으로 늘어놓는다.
    /// 미확인 줄은 등급 칩이 깜빡이고 글이 굵으며 확인 버튼이 붙는다. 확인 버튼을 누르면 <see cref="AckRequested"/> 를 낸다(확인 처리는 앱이 한다).
    /// 넘치면 휠·끌기·스크롤 막대로 움직인다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(AckRequested))]
    public class DvAlarmList : DvControl
    {
        #region Properties
        /// <summary>알람 목록. 항목 값을 코드로 바꿨으면 <see cref="Control.Invalidate()"/> 를 부른다. null 항목은 무시한다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<DvAlarmItem>? Items
        {
            get => items;
            set { items = value; scroller.Clamp(); UpdateTimer(); Invalidate(); }
        }

        /// <summary>행 높이(px, 96 DPI 기준). 머리행은 이것과 30 중 작은 값.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하이거나 유한하지 않을 때.</exception>
        [Category("Appearance"), Description("행 높이"), DefaultValue(40F)]
        public float RowHeight
        {
            get => rowHeight;
            set { if (!(value > 0) || !float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "0 보다 큰 유한한 값이어야 합니다."); if (rowHeight != value) { rowHeight = value; scroller.Clamp(); Invalidate(); } }
        }

        /// <summary>확인 버튼(과 확인 칸)을 보일지. 끄면 누를 곳이 없다(권한이 없을 때 등).</summary>
        [Category("Behavior"), Description("확인 버튼 보이기"), DefaultValue(true)]
        public bool ShowAck
        {
            get => showAck;
            set { if (showAck != value) { showAck = value; Invalidate(); } }
        }

        /// <summary>상자 색(색 문자열).</summary>
        [Category("Appearance"), Description("상자 색"), DefaultValue("surface.ev3")]
        public string? BoxColor
        {
            get => boxColor;
            set { value = Util.Normalize(value); if (boxColor != value) { boxColor = value; Invalidate(); } }
        }

        /// <summary>테두리 색(색 문자열).</summary>
        [Category("Appearance"), Description("테두리 색"), DefaultValue("border")]
        public string? BorderColor
        {
            get => borderColor;
            set { value = Util.Normalize(value); if (borderColor != value) { borderColor = value; Invalidate(); } }
        }

        /// <summary>테두리 두께(px, 96 DPI 기준). 0 이면 테두리 없음.</summary>
        /// <exception cref="ArgumentOutOfRangeException">음수이거나 유한하지 않을 때.</exception>
        [Category("Appearance"), Description("테두리 두께"), DefaultValue(1F)]
        public float BorderWidth
        {
            get => borderWidth;
            set { if (!(value >= 0) || !float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "0 이상의 유한한 값이어야 합니다."); if (borderWidth != value) { borderWidth = value; Invalidate(); } }
        }

        /// <summary>스크롤 위치(px, 맨 위 = 0).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float ScrollPosition
        {
            get => scroller.Position;
            set => scroller.Position = value;
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(560, 230);
        #endregion

        #region Event
        /// <summary>확인 버튼을 눌렀다 같은 버튼 위에서 뗐을 때(끌어 스크롤한 경우는 제외), 그 줄의 알람으로.</summary>
        public event EventHandler<DvAlarmEventArgs>? AckRequested;
        #endregion

        #region Member Variables
        private const float AckW = 56, AckRight = 12, AckPad = 6;   // 96 DPI 기준 px

        private IReadOnlyList<DvAlarmItem>? items;
        private float rowHeight = 40, borderWidth = 1;
        private bool showAck = true;
        private string? boxColor = "surface.ev3", borderColor = "border";

        private readonly RowScroll scroller;
        private readonly System.Windows.Forms.Timer timer;
        private DvAlarmItem? pressAck;
        #endregion

        #region Constructor
        /// <summary>DvAlarmList 를 만든다.</summary>
        public DvAlarmList()
        {
            scroller = new RowScroll(this, Viewport, () => AlarmView.Ordered(items).Count * RowPx, () => RowPx);
            timer = OwnerTimer.Create(this, static l => { l.UpdateTimer(); l.Invalidate(); });
            timer.Interval = 250;   // 켜짐·꺼짐은 시계로 정한다(배너와 같은 박자)
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            var boxFill = InputBox.Draw(canvas, SKRect.Create(Width, Height), boxColor, borderColor, borderWidth, theme.Corner, DpiScale);
            var inner = Inner();
            if (inner.Width <= 0 || inner.Height <= 0) return;

            float s = DpiScale, bw = borderWidth * s, corner = theme.Corner * s;
            string family = Util.ToFontFamily(FontName);
            float meta = theme.FontSizeSm * DeviceDpi / 72F;
            var text = Util.ToColor(TextColor);
            var sub = Util.ToColor("subtext");
            var line = Util.ToColor("divider");
            var area = scroller.Area();
            bool on = AlarmView.BlinkOn;

            // 열: 시간 · 등급(가장 넓은 칩) · 메시지 · 확인
            float colTime = inner.Left + 16 * s, colPrio = colTime + 78 * s;
            float chipMax = Math.Max(46 * s, new[] { DvAlarmPriority.Critical, DvAlarmPriority.Major, DvAlarmPriority.Minor }.Max(p => ChipWidth(p, family, meta)));
            float colMsg = colPrio + chipMax + 16 * s, ackMid = area.Right - (AckRight + AckW / 2) * s;

            canvas.Save();
            using (var rr = new SKRoundRect(inner, Math.Max(0, corner - bw))) canvas.ClipRoundRect(rr, antialias: true);
            using var p = new SKPaint { IsAntialias = true };

            // 머리행
            var h = Header();
            void Head(string t, float x, ContentAlignment a, float w = 200) =>
                Util.DrawText(canvas, t, family, meta, DvFontStyle.Bold, a == ContentAlignment.MiddleCenter ? new SKRect(x - w / 2, h.Top, x + w / 2, h.Bottom) : new SKRect(x, h.Top, x + w * s, h.Bottom), sub, a, false);
            Head("시간", colTime, ContentAlignment.MiddleLeft, 70);
            Head("등급", colPrio, ContentAlignment.MiddleLeft, 70);
            Head("메시지", colMsg, ContentAlignment.MiddleLeft);
            if (showAck) Head("확인", ackMid, ContentAlignment.MiddleCenter, AckW * s);
            p.Color = line;
            canvas.DrawRect(inner.Left, h.Bottom - s, inner.Width, s, p);

            var rows = Rows();
            if (rows.Count == 0)
                Util.DrawText(canvas, "표시할 알람이 없습니다", family, FontPx, DvFontStyle.Normal, new SKRect(inner.Left, h.Bottom + 8 * s, inner.Right, h.Bottom + 48 * s), sub, ContentAlignment.MiddleCenter, false);

            canvas.Save();
            canvas.ClipRect(area);
            for (int i = 0; i < rows.Count; i++)
            {
                var (r, a, ack) = rows[i];
                if (!r.IntersectsWith(area)) continue;
                if (i % 2 == 1) { p.Color = text.WithAlpha(0x08); canvas.DrawRect(r, p); }

                Util.DrawText(canvas, a.Time.ToString("HH:mm:ss"), family, meta, new SKRect(colTime, r.Top, colPrio, r.Bottom), sub, ContentAlignment.MiddleLeft, false);

                // 등급 칩: 줄의 색 표시는 이것 하나. 미확인만 깜빡인다
                var prio = AlarmView.Color(theme, a.Priority);
                if (!a.Acked && !on) prio = AlarmView.Mix(prio, boxFill, 0.6F);
                float chipH = Math.Min(20 * s, r.Height - 4 * s);
                var chip = SKRect.Create(colPrio, r.MidY - chipH / 2, ChipWidth(a.Priority, family, meta), chipH);
                p.Color = prio;
                canvas.DrawRoundRect(chip, chipH / 2, chipH / 2, p);
                Util.DrawText(canvas, AlarmView.Label(a.Priority), family, meta, DvFontStyle.Bold, chip, SKColors.White, ContentAlignment.MiddleCenter, false);

                float msgRight = showAck ? area.Right - (AckRight + AckW + 12) * s : area.Right - 12 * s;
                if (msgRight > colMsg)
                {
                    var style = a.Acked ? DvFontStyle.Normal : DvFontStyle.Bold;
                    string msg = DvDataGrid.Ellipsis(a.Message, family, FontPx, style, msgRight - colMsg);
                    Util.DrawText(canvas, msg, family, FontPx, style, new SKRect(colMsg, r.Top, msgRight, r.Bottom), a.Acked ? sub : text, ContentAlignment.MiddleLeft, false);
                }

                if (ack is { } b)
                {
                    // 확인 버튼: DvButton 기본 면. 누르면 윗변을 1px 내린다(다른 버튼과 같은 누름)
                    bool down = pressAck == a && scroller.ContentDown;
                    var rb = b; if (down) rb.Top += s;
                    var face = InputBox.Draw(canvas, rb, "surface.br9", "border", 1, theme.CornerSmall, s);
                    if (down)
                    {
                        p.Color = Oklab.ShiftLightness(face, theme.Hot(true, false));
                        var fr = rb; fr.Inflate(-s, -s);
                        canvas.DrawRoundRect(fr, Math.Max(0, (theme.CornerSmall - 1) * s), Math.Max(0, (theme.CornerSmall - 1) * s), p);
                    }
                    Util.DrawText(canvas, "확인", family, meta, DvFontStyle.Bold, rb, text, ContentAlignment.MiddleCenter, false);
                }
                else if (showAck && a.Acked && a.AckTime is { } at)
                    Util.DrawText(canvas, $"확인 {at:HH:mm}", family, meta, new SKRect(ackMid - AckW * s, r.Top, ackMid + AckW * s, r.Bottom), sub, ContentAlignment.MiddleCenter, false);

                p.Color = line;
                canvas.DrawRect(r.Left, r.Bottom - s, r.Width, s, p);
            }
            canvas.Restore();

            scroller.Draw(canvas, p, InputBox.Over(Util.ToColor(borderColor), boxFill), sub, Math.Max(1, MathF.Round(bw)));
            canvas.Restore();
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            pressAck = null;
            if (scroller.Down(e.Location)) return;
            pressAck = AckAt(e.Location);
            Invalidate();
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            scroller.Move(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !scroller.Pressing) return;
            var a = pressAck;
            bool click = scroller.Up(e.Location);
            pressAck = null;
            Invalidate();
            if (click && a != null && AckAt(e.Location) == a) AckRequested?.Invoke(this, new DvAlarmEventArgs(a));
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (scroller.Pressing) { scroller.Cancel(); pressAck = null; }
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            scroller.Leave();
        }

        /// <inheritdoc/>
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            scroller.Wheel(e);
        }

        /// <inheritdoc/>
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); UpdateTimer(); }

        /// <inheritdoc/>
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UpdateTimer(); }

        /// <inheritdoc/>
        protected override void OnHandleDestroyed(EventArgs e) { timer.Stop(); base.OnHandleDestroyed(e); }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing) { timer.Dispose(); scroller.Dispose(); }
            base.Dispose(disposing);
        }
        #endregion

        #region Method
        private float RowPx => Math.Max(1, MathF.Round(rowHeight * DpiScale));

        // 테두리 안쪽
        private SKRect Inner()
        {
            var r = SKRect.Create(Width, Height);
            float bw = borderWidth * DpiScale;
            r.Inflate(-bw, -bw);
            return r;
        }

        private SKRect Header()
        {
            var r = Inner();
            return new SKRect(r.Left, r.Top, r.Right, r.Top + Math.Min(r.Height, MathF.Round(Math.Min(30, rowHeight) * DpiScale)));
        }

        // 머리행 아래(스크롤 영역)
        private SKRect Viewport()
        {
            var r = Inner();
            return new SKRect(r.Left, Header().Bottom, r.Right, Math.Max(Header().Bottom, r.Bottom));
        }

        // 보이는 순서의 줄(컨트롤 좌표, 스크롤 반영)과 확인 버튼 자리
        internal List<(SKRect Bounds, DvAlarmItem Item, SKRect? Ack)> Rows()
        {
            var area = scroller.Area();
            float rh = RowPx, y = area.Top - MathF.Round(ScrollPosition), s = DpiScale;
            var list = new List<(SKRect, DvAlarmItem, SKRect?)>();
            foreach (var a in AlarmView.Ordered(items))
            {
                var r = new SKRect(area.Left, y, area.Right, y + rh);
                SKRect? ack = a.Acked || !showAck ? null : new SKRect(r.Right - (AckRight + AckW) * s, r.Top + AckPad * s, r.Right - AckRight * s, r.Bottom - AckPad * s);
                list.Add((r, a, ack));
                y += rh;
            }
            return list;
        }

        private DvAlarmItem? AckAt(Point pt)
        {
            if (!scroller.Area().Contains(pt.X, pt.Y)) return null;
            foreach (var (_, a, ack) in Rows()) if (ack is { } b && b.Contains(pt.X, pt.Y)) return a;
            return null;
        }

        private float ChipWidth(DvAlarmPriority p, string family, float px) => Util.MeasureText(AlarmView.Label(p), family, px, DvFontStyle.Bold).Width + 16 * DpiScale;

        private void UpdateTimer() => timer.Enabled = Visible && IsHandleCreated && AlarmView.Ordered(items).Any(a => !a.Acked);
        #endregion
    }
}
