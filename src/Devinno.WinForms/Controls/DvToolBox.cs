using System.ComponentModel;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 도구 상자: 카테고리 머리 행(누르면 펼침/접힘) 아래에 항목들. 항목을 누르면 <see cref="ItemDown"/> 이 오고,
    /// 거기서 <see cref="DvToolBoxItemDownEventArgs.Drag"/> 를 true 로 두면 그 항목을 끌어다 놓을 수 있다(놓는 쪽은 <c>e.Data.GetData(typeof(DvToolBoxItem))</c>).
    /// 끌기는 아이콘·글자 둘레를 잡았을 때만 시작하고, 행의 빈 곳을 잡고 끌면 스크롤된다.
    /// 내용이 넘치면 오른쪽 스크롤 칸이 생기고, 휠·끌기(놓으면 관성)·스크롤 막대로 움직인다.
    /// 디자이너에서는 머리 행을 눌러 펼침 상태를 바꿀 수 있다(저장·실행 취소됨).
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(ItemDown)), DefaultProperty(nameof(Categories)),
     Designer("Devinno.WinForms.Controls.DvToolBoxDesigner, Devinno.WinForms")]
    public class DvToolBox : DvControl
    {
        #region Properties
        /// <summary>카테고리 목록. 코드로 바꿨으면 <see cref="Control.Invalidate()"/> 를 부른다.</summary>
        [Category("Behavior"), Description("카테고리(머리 행 + 항목)"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvToolBoxCategory> Categories
        {
            get => categories;
            set { categories = value ?? []; Invalidate(); }
        }

        /// <summary>행 높이(px, 96 DPI 기준). 머리 행과 항목 행이 같다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하이거나 유한하지 않을 때.</exception>
        [Category("Appearance"), Description("행 높이(머리 행·항목 공통)"), DefaultValue(30F)]
        public float ItemHeight
        {
            get => itemHeight;
            set { if (!(value > 0) || !float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "0 보다 큰 유한한 값이어야 합니다."); if (itemHeight != value) { itemHeight = value; Invalidate(); } }
        }

        /// <summary>상자(항목 행) 색(색 문자열).</summary>
        [Category("Appearance"), Description("상자(항목 행) 색"), DefaultValue("surface.ev3")]
        public string? BoxColor
        {
            get => boxColor;
            set { value = Util.Normalize(value); if (boxColor != value) { boxColor = value; Invalidate(); } }
        }

        /// <summary>머리 행 색(색 문자열).</summary>
        [Category("Appearance"), Description("머리 행 색"), DefaultValue("surface.ev5")]
        public string? CategoryColor
        {
            get => categoryColor;
            set { value = Util.Normalize(value); if (categoryColor != value) { categoryColor = value; Invalidate(); } }
        }

        /// <summary>테두리·구분선 색(색 문자열). 반투명이면 상자 색 위에 섞은 한 가지 색으로 모든 선을 그린다.</summary>
        [Category("Appearance"), Description("테두리·구분선 색"), DefaultValue("border")]
        public string? BorderColor
        {
            get => borderColor;
            set { value = Util.Normalize(value); if (borderColor != value) { borderColor = value; Invalidate(); } }
        }

        /// <summary>테두리 두께(px, 96 DPI 기준). 0 이면 테두리 없음(구분선은 1px 로 남는다).</summary>
        /// <exception cref="ArgumentOutOfRangeException">음수이거나 유한하지 않을 때.</exception>
        [Category("Appearance"), Description("테두리 두께"), DefaultValue(1F)]
        public float BorderWidth
        {
            get => borderWidth;
            set { if (!(value >= 0) || !float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "0 이상의 유한한 값이어야 합니다."); if (borderWidth != value) { borderWidth = value; Invalidate(); } }
        }

        /// <summary>스크롤 위치(px, 맨 위 = 0). 0 ~ 넘친 높이로 맞춘다. 바꾸면 관성 이동은 멈춘다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float ScrollPosition
        {
            get => scroller.Position;
            set => scroller.Position = value;
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(200, 300);
        #endregion

        #region Event
        /// <summary>항목 위에서 왼쪽 버튼을 눌렀을 때. 인자의 <see cref="DvToolBoxItemDownEventArgs.Drag"/> 를 true 로 두면 끌기가 된다(아이콘·글자 둘레를 눌렀을 때만, 빈 곳은 스크롤).</summary>
        public event EventHandler<DvToolBoxItemDownEventArgs>? ItemDown;

        /// <summary>항목을 눌렀다 같은 항목에서 뗐을 때(끌거나 스크롤한 경우는 제외).</summary>
        public event EventHandler<DvToolBoxItemEventArgs>? ItemClicked;

        /// <summary>항목을 더블클릭했을 때.</summary>
        public event EventHandler<DvToolBoxItemEventArgs>? ItemDoubleClicked;
        #endregion

        #region Member Variables
        private const float Pad = 10, CapsuleInset = 2, GripGrow = 6;   // 96 DPI 기준 px

        private List<DvToolBoxCategory> categories = [];
        private float itemHeight = 30, borderWidth = 1;
        private string? boxColor = "surface.ev3", categoryColor = "surface.ev5", borderColor = "border";

        private readonly RowScroll scroller;
        private Row? pressRow, hover;
        private bool dragArmed, inDragDrop;
        private int downClicks;   // 2 = 더블클릭의 두 번째 누름

        // 끌어 놓기 시작(기본 DoDragDrop). OLE 루프는 실제 입력을 기다리므로 자동 테스트에서 바꿔 끼운다
        internal Func<object, DragDropEffects, DragDropEffects> DragDropCall;
        #endregion

        #region Constructor
        /// <summary>DvToolBox 를 만든다.</summary>
        public DvToolBox()
        {
            SetStyle(ControlStyles.Selectable, false);
            scroller = new RowScroll(this, Viewport, () => RowCount() * RowHeight, () => RowHeight);
            scroller.Settled += () => { if (IsHandleCreated) UpdateHover(PointToClient(Cursor.Position)); };
            DragDropCall = DoDragDrop;
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            var rows = Rows();
            var content = ContentRect();
            var boxFill = Util.ToColor(boxColor);
            var line = InputBox.Over(Util.ToColor(borderColor), boxFill);   // 테두리와 같은 불투명 색 하나로 모든 선을 그린다
            Row? hot = scroller.Busy ? null : scroller.ContentDown && pressRow is { } pr ? pr : hover;
            bool down = scroller.ContentDown && pressRow != null;

            var parts = new List<(SKRect, SKColor)>();
            foreach (var r in rows)
            {
                if (r.Item != null || !r.Bounds.IntersectsWith(content)) continue;
                var c = Util.ToColor(categoryColor);
                if (Same(hot, r) && c.Alpha > 0) c = Oklab.ShiftLightness(c, theme.Hot(down, true));
                parts.Add((r.Bounds, c));
            }
            InputBox.Draw(canvas, SKRect.Create(Width, Height), boxColor, borderColor, borderWidth, theme.Corner, DpiScale, [.. parts]);

            var view = Viewport();
            if (view.Width <= 0 || view.Height <= 0) return;
            float corner = theme.Corner * DpiScale, bw = borderWidth * DpiScale;
            string family = Util.ToFontFamily(FontName);
            var text = Util.ToColor(TextColor);
            var sub = Util.ToColor("subtext");
            float rh = RowHeight, pad = Pad * DpiScale, lw = LineWidth;

            canvas.Save();
            using (var rr = new SKRoundRect(view, Math.Max(0, corner - bw))) canvas.ClipRoundRect(rr, antialias: true);
            using var p = new SKPaint { IsAntialias = true };

            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                var b = r.Bounds;
                if (!b.IntersectsWith(content)) continue;
                if (r.Item is null)
                {
                    var c = r.Category;
                    var chev = new SKRect(b.Right - rh, b.Top, b.Right, b.Bottom);
                    Util.DrawIcon(canvas, c.Expanded ? "fa-chevron-down" : "fa-chevron-right", FontPx * 0.7F, chev, sub);
                    Util.DrawTextIcon(canvas, c.Text, family, FontPx, DvFontStyle.Bold, c.IconString, FontPx, DvIconPosition.Left, FontPx / 2,
                                      new SKRect(b.Left + pad, b.Top, chev.Left, b.Bottom), text, ContentAlignment.MiddleLeft, false);
                }
                else
                {
                    if (Same(hot, r))
                    {
                        float ci = CapsuleInset * DpiScale, cr = theme.CornerSmall * DpiScale;
                        p.Color = boxFill.Alpha == 0 ? boxFill : Oklab.ShiftLightness(boxFill, theme.HotList(down));
                        canvas.DrawRoundRect(new SKRect(b.Left + pad / 2, b.Top + ci, b.Right - pad / 2, b.Bottom - ci), cr, cr, p);
                    }
                    var it = r.Item;
                    Util.DrawTextIcon(canvas, it.Text, family, FontPx, FontStyle, it.IconString, FontPx, DvIconPosition.Left, FontPx / 2,
                                      ItemTextRect(b), text, ContentAlignment.MiddleLeft, false);
                }

                // 구분선: 묶음 사이마다 1줄(첫 행 제외한 머리 행 위, 펼친 머리 행과 첫 항목 사이)
                p.Color = line;
                if (r.Item is null && i > 0) canvas.DrawRect(b.Left, b.Top, b.Width, lw, p);
                if (r.Item is null && i + 1 < rows.Count && rows[i + 1].Item != null) canvas.DrawRect(b.Left, b.Bottom - lw, b.Width, lw, p);
            }

            scroller.Draw(canvas, p, line, sub, lw);
            canvas.Restore();
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            ResetPress();
            if (scroller.Down(e.Location)) return;
            downClicks = e.Clicks;
            pressRow = HitTest(e.Location);
            if (pressRow is { Item: { } item } r)
            {
                var args = new DvToolBoxItemDownEventArgs(r.Category, item);
                ItemDown?.Invoke(this, args);
                dragArmed = args.Drag && Grip(r).Contains(e.X, e.Y);
            }
            Invalidate();
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragArmed && pressRow is { Item: { } item })
            {
                int dx = e.X - scroller.DownAt.X, dy = e.Y - scroller.DownAt.Y;
                var ds = SystemInformation.DragSize;
                if (Math.Abs(dx) > ds.Width / 2 || Math.Abs(dy) > ds.Height / 2) StartDrag(item);
                return;
            }
            if (!scroller.Move(e.Location)) UpdateHover(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !scroller.Pressing) return;
            var row = pressRow;
            bool click = scroller.Up(e.Location);
            ResetPress();
            if (click && row is { } r && Same(HitTest(e.Location), r))
            {
                if (r.Item is null) { if (downClicks == 1) { r.Category.Expanded = !r.Category.Expanded; scroller.Clamp(); } }   // 더블클릭으로 두 번 토글되지 않게
                else ItemClicked?.Invoke(this, new DvToolBoxItemEventArgs(r.Category, r.Item));
            }
            UpdateHover(e.Location);
            Invalidate();
        }

        /// <inheritdoc/>
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && HitTest(e.Location) is { Item: { } item } r)
                ItemDoubleClicked?.Invoke(this, new DvToolBoxItemEventArgs(r.Category, item));
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            // 떼기 전에 캡처를 잃으면(팝업·Alt+Tab 등) 누름을 버린다. 끌어 놓기 중엔 OLE 가 캡처를 가져가므로 제외
            if (!inDragDrop && scroller.Pressing) { scroller.Cancel(); ResetPress(); Invalidate(); }
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            scroller.Leave();
            if (hover != null) { hover = null; Invalidate(); }
        }

        /// <inheritdoc/>
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (scroller.Wheel(e)) UpdateHover(e.Location);
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing) scroller.Dispose();
            base.Dispose(disposing);
        }
        #endregion

        #region Method
        internal readonly record struct Row(SKRect Bounds, DvToolBoxCategory Category, DvToolBoxItem? Item);

        private static bool Same(Row? a, Row b) => a is { } x && x.Category == b.Category && x.Item == b.Item;

        // 항목 아이콘·글자를 그리는 칸
        private SKRect ItemTextRect(SKRect b) => new(b.Left + Pad * DpiScale + FontPx * 1.5F, b.Top, b.Right - Pad * DpiScale, b.Bottom);

        // 끌기를 시작할 수 있는 곳: 그린 아이콘·글자 폭을 좌우로 조금 넓힌 범위(행 높이 전체). 나머지 빈 곳은 스크롤용
        internal SKRect Grip(Row r)
        {
            var t = ItemTextRect(r.Bounds);
            if (r.Item is not { } it || t.Width <= 0) return SKRect.Empty;
            float w = Util.MeasureTextIcon(it.Text, Util.ToFontFamily(FontName), FontPx, FontStyle, it.IconString, FontPx, DvIconPosition.Left, FontPx / 2).Width;
            float g = GripGrow * DpiScale;
            return new SKRect(t.Left - g, t.Top, Math.Min(t.Right, t.Left + w) + g, t.Bottom);
        }

        private float RowHeight => Math.Max(1, MathF.Round(itemHeight * DpiScale));
        private float LineWidth => Math.Max(1, MathF.Round(borderWidth * DpiScale));

        // 테두리 안쪽
        internal SKRect Viewport()
        {
            var r = SKRect.Create(Width, Height);
            float bw = borderWidth * DpiScale;
            r.Inflate(-bw, -bw);
            return r;
        }

        private SKRect ContentRect() => scroller.Area();

        internal float MaxScroll => scroller.Max;

        private int RowCount()
        {
            int n = 0;
            foreach (var c in categories) if (c != null) n += 1 + (c.Expanded ? c.Items.Count(i => i != null) : 0);
            return n;
        }

        // 모든 행(컨트롤 좌표, 스크롤 반영, 정수 픽셀)
        internal List<Row> Rows()
        {
            var area = ContentRect();
            float rh = RowHeight, y = area.Top - MathF.Round(ScrollPosition);
            var list = new List<Row>();
            void Add(DvToolBoxCategory c, DvToolBoxItem? i) { list.Add(new Row(new SKRect(area.Left, y, area.Right, y + rh), c, i)); y += rh; }
            foreach (var c in categories)
            {
                if (c is null) continue;
                Add(c, null);
                if (c.Expanded) foreach (var i in c.Items) if (i != null) Add(c, i);
            }
            return list;
        }

        // 행 영역 안에서 점이 놓인 행(스크롤 칸은 제외)
        internal Row? HitTest(Point pt)
        {
            if (!ContentRect().Contains(pt.X, pt.Y)) return null;
            foreach (var r in Rows()) if (r.Bounds.Contains(pt.X, pt.Y)) return r;
            return null;
        }

        private void UpdateHover(Point pt)
        {
            var h = !scroller.Pressing && !scroller.Flinging ? HitTest(pt) : null;
            if (!Equals(h, hover)) { hover = h; Invalidate(); }
        }

        private void ResetPress()
        {
            pressRow = null;
            dragArmed = false;
        }

        private void StartDrag(DvToolBoxItem item)
        {
            scroller.Cancel();
            ResetPress();
            Invalidate();
            inDragDrop = true;
            try { DragDropCall(item, DragDropEffects.Copy); }
            finally { inDragDrop = false; }
            UpdateHover(PointToClient(Cursor.Position));
        }

        #endregion
    }
}
