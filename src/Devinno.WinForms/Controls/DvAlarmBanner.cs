using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 알람 배너: 미확인 알람 중 맨 앞 한 건(등급 칩 + 글)과 미확인 건수를 한 줄로 보여 준다.
    /// 미확인 알람이 있으면 그 등급 색으로 깜빡이고, 누르면 그 알람으로 <see cref="AckRequested"/> 를 낸다(확인 처리는 앱이 한다).
    /// </summary>
    /// <remarks>맨 앞 = 미확인 → 긴급·경고·주의 → 최신 순으로 첫째. 확인 버튼을 따로 그리지 않으므로, 줄마다 확인하려면 <see cref="DvAlarmList"/> 를 같이 쓴다.</remarks>
    [ToolboxItem(true), DefaultEvent(nameof(AckRequested))]
    public class DvAlarmBanner : DvControl
    {
        #region Properties
        /// <summary>알람 목록. 항목 값을 코드로 바꿨으면 <see cref="Control.Invalidate()"/> 를 부른다. null 항목은 무시한다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<DvAlarmItem>? Items
        {
            get => items;
            set { items = value; UpdateTimer(); Invalidate(); }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(480, 40);
        #endregion

        #region Event
        /// <summary>배너를 눌렀다 배너 안에서 뗐을 때, 맨 앞 미확인 알람으로. 미확인 알람이 없거나, 누르고 있는 사이 맨 앞 알람이 바뀌었으면 오지 않는다.</summary>
        public event EventHandler<DvAlarmEventArgs>? AckRequested;
        #endregion

        #region Member Variables
        private IReadOnlyList<DvAlarmItem>? items;
        private readonly System.Windows.Forms.Timer timer;
        private DvAlarmItem? pressed;   // 누를 때 맨 앞이던 알람
        #endregion

        #region Constructor
        /// <summary>DvAlarmBanner 를 만든다.</summary>
        public DvAlarmBanner()
        {
            timer = OwnerTimer.Create(this, static b => { b.UpdateTimer(); b.Invalidate(); });
            timer.Interval = 250;   // 켜짐·꺼짐은 시계로 정하므로 경계를 최대 한 틱 늦게 그린다
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            var rect = SKRect.Create(Width, Height);
            float s = DpiScale, corner = theme.Corner * s;
            string family = Util.ToFontFamily(FontName);
            float meta = theme.FontSizeSm * DeviceDpi / 72F;

            canvas.Save();
            using (var rr = new SKRoundRect(rect, corner)) canvas.ClipRoundRect(rr, antialias: true);
            using var p = new SKPaint { IsAntialias = true };

            var top = FirstUnacked();
            if (top == null)
            {
                // 미확인 없음: 차분한 면 + 점 + 글
                var sub = Util.ToColor("subtext");
                p.Color = Util.ToColor("surface.ev6");
                canvas.DrawRect(rect, p);
                p.Color = sub;
                canvas.DrawCircle(20 * s, rect.MidY, 5 * s, p);
                Util.DrawText(canvas, "활성 알람 없음", family, FontPx, DvFontStyle.Bold, new SKRect(34 * s, 0, rect.Right - 12 * s, rect.Bottom), sub, ContentAlignment.MiddleLeft, false);
            }
            else
            {
                var prio = AlarmView.Color(theme, top.Priority);
                p.Color = AlarmView.BlinkOn ? prio : AlarmView.Mix(prio, SKColors.Black, 0.35F);
                canvas.DrawRect(rect, p);

                // 등급 칩: 등급색 면 위라 등급과 상관없이 흰 칩 + 진한 글자
                string label = AlarmView.Label(top.Priority);
                float chipH = Math.Max(0, Math.Min(22 * s, rect.Height - 8 * s));
                float chipW = Util.MeasureText(label, family, meta, DvFontStyle.Bold).Width + 16 * s;
                var chip = SKRect.Create(12 * s, rect.MidY - chipH / 2, chipW, chipH);
                p.Color = SKColors.White;
                canvas.DrawRoundRect(chip, chipH / 2, chipH / 2, p);
                Util.DrawText(canvas, label, family, meta, DvFontStyle.Bold, chip, new SKColor(0x11, 0x18, 0x27), ContentAlignment.MiddleCenter, false);

                // 오른쪽: 미확인 건수 + 시각
                int unacked = Ordered().Count(a => !a.Acked);
                string right = $"미확인 {unacked}건   {top.Time:HH:mm:ss}";
                float rw = Util.MeasureText(right, family, meta).Width;
                Util.DrawText(canvas, right, family, meta, new SKRect(rect.Right - 14 * s - rw, 0, rect.Right - 14 * s, rect.Bottom), SKColors.White.WithAlpha(0xD0), ContentAlignment.MiddleRight, false);

                float msgLeft = chip.Right + 10 * s, msgRight = rect.Right - 24 * s - rw;
                if (msgRight > msgLeft)
                {
                    string msg = DvDataGrid.Ellipsis(top.Message, family, FontPx, DvFontStyle.Bold, msgRight - msgLeft);
                    Util.DrawText(canvas, msg, family, FontPx, DvFontStyle.Bold, new SKRect(msgLeft, 0, msgRight, rect.Bottom), SKColors.White, ContentAlignment.MiddleLeft, false);
                }
            }
            canvas.Restore();
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            pressed = e.Button == MouseButtons.Left ? FirstUnacked() : null;
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            var was = pressed;
            pressed = null;
            if (was == null || e.Button != MouseButtons.Left || !ClientRectangle.Contains(e.Location)) return;
            // 객체가 아니라 번호·시각으로 비교한다: 앱이 목록을 새 객체로 다시 만들어 넣을 수 있다
            if (FirstUnacked() is { } top && top.Id == was.Id && top.Time == was.Time) AckRequested?.Invoke(this, new DvAlarmEventArgs(top));
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture) pressed = null;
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
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }
        #endregion

        #region Method
        private List<DvAlarmItem> Ordered() => AlarmView.Ordered(items);

        private DvAlarmItem? FirstUnacked() => Ordered().FirstOrDefault(a => !a.Acked);

        // 미확인 알람이 있고 보일 때만 깜빡인다(항목을 바깥에서 확인 처리하면 다음 틱에 멈춘다)
        private void UpdateTimer() => timer.Enabled = Visible && IsHandleCreated && FirstUnacked() != null;
        #endregion
    }
}
