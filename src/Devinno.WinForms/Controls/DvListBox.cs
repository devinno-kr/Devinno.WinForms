using System.ComponentModel;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 목록 상자: 항목(글자·아이콘)을 행으로 늘어놓고, 누르면 <see cref="SelectionMode"/> 대로 고른다.
    /// 내용이 넘치면 오른쪽 스크롤 칸이 생기고, 휠·끌기(놓으면 관성)·스크롤 막대로 움직인다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(SelectedChanged)), DefaultProperty(nameof(Items))]
    public class DvListBox : DvControl
    {
        #region Properties
        /// <summary>항목. 코드로 바꿨으면 <see cref="Control.Invalidate()"/> 를 부른다.</summary>
        [Category("Behavior"), Description("항목"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvListItem> Items
        {
            get => items;
            set { items = value ?? []; Invalidate(); }
        }

        /// <summary>고르는 방식. 바꾸면 맞지 않는 선택은 푼다(Single 이면 첫 항목만 남긴다).</summary>
        [Category("Behavior"), Description("고르는 방식"), DefaultValue(DvSelectionMode.Single)]
        public DvSelectionMode SelectionMode
        {
            get => selectionMode;
            set
            {
                if (selectionMode == value) return;
                selectionMode = value;
                var keep = value switch { DvSelectionMode.None => [], DvSelectionMode.Single => SelectedItems.Take(1).ToList(), _ => SelectedItems.ToList() };
                SetSelection(keep);
            }
        }

        /// <summary>고른 항목(Items 순서). 코드로 고를 때는 <see cref="SelectedIndex"/>·<see cref="SetSelected"/>.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<DvListItem> SelectedItems => [.. items.Where(i => i != null && selected.Contains(i)).Distinct()];

        /// <summary>고른 첫 항목의 위치. 없으면 -1. 넣으면 그 항목 하나만 고른다(-1 = 모두 풂).</summary>
        /// <exception cref="ArgumentOutOfRangeException">-1 ~ Items.Count-1 밖이거나 null 항목일 때.</exception>
        /// <exception cref="InvalidOperationException">SelectionMode 가 None 인데 고르려 할 때.</exception>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectedIndex
        {
            get { for (int i = 0; i < items.Count; i++) if (items[i] != null && selected.Contains(items[i])) return i; return -1; }
            set
            {
                if (value == -1) { SetSelection([]); return; }
                SetSelection([CheckSelectable(value)]);
            }
        }

        /// <summary>행 높이(px, 96 DPI 기준).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하이거나 유한하지 않을 때.</exception>
        [Category("Appearance"), Description("행 높이"), DefaultValue(30F)]
        public float ItemHeight
        {
            get => itemHeight;
            set { if (!(value > 0) || !float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "0 보다 큰 유한한 값이어야 합니다."); if (itemHeight != value) { itemHeight = value; scroller.Clamp(); Invalidate(); } }
        }

        /// <summary>항목 글자 가로 정렬.</summary>
        [Category("Appearance"), Description("항목 글자 가로 정렬"), DefaultValue(HorizontalAlignment.Left)]
        public HorizontalAlignment ItemAlignment
        {
            get => itemAlignment;
            set { if (itemAlignment != value) { itemAlignment = value; Invalidate(); } }
        }

        /// <summary>상자 색(색 문자열).</summary>
        [Category("Appearance"), Description("상자 색"), DefaultValue("surface.ev3")]
        public string? BoxColor
        {
            get => boxColor;
            set { value = Util.Normalize(value); if (boxColor != value) { boxColor = value; Invalidate(); } }
        }

        /// <summary>고른 항목 색(색 문자열).</summary>
        [Category("Appearance"), Description("고른 항목 색"), DefaultValue("surface.ev7")]
        public string? SelectedColor
        {
            get => selectedColor;
            set { value = Util.Normalize(value); if (selectedColor != value) { selectedColor = value; Invalidate(); } }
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

        /// <summary>스크롤 위치(px, 맨 위 = 0). 0 ~ 넘친 높이로 맞춘다. 바꾸면 관성 이동은 멈춘다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float ScrollPosition
        {
            get => scroller.Position;
            set => scroller.Position = value;
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(200, 240);
        #endregion

        #region Event
        /// <summary>고른 항목이 바뀌었을 때(누름·코드 모두).</summary>
        public event EventHandler? SelectedChanged;

        /// <summary>항목을 눌렀다 같은 항목에서 뗐을 때(끌어 스크롤한 경우·더블클릭의 두 번째는 제외). 선택을 바꾼 뒤에 온다.</summary>
        public event EventHandler<DvListItemEventArgs>? ItemClicked;

        /// <summary>항목을 더블클릭했을 때.</summary>
        public event EventHandler<DvListItemEventArgs>? ItemDoubleClicked;
        #endregion

        #region Member Variables
        private const float Pad = 10, CapsuleInset = 2;   // 96 DPI 기준 px

        private List<DvListItem> items = [];
        private readonly HashSet<DvListItem> selected = [];
        private DvSelectionMode selectionMode = DvSelectionMode.Single;
        private HorizontalAlignment itemAlignment = HorizontalAlignment.Left;
        private float itemHeight = 30, borderWidth = 1;
        private string? boxColor = "surface.ev3", selectedColor = "surface.ev7", borderColor = "border";

        private readonly RowScroll scroller;
        private Row? pressRow, hover;
        private int downClicks;   // 2 = 더블클릭의 두 번째 누름
        #endregion

        #region Constructor
        /// <summary>DvListBox 를 만든다.</summary>
        public DvListBox()
        {
            scroller = new RowScroll(this, Viewport, () => items.Count(i => i != null) * RowHeight, () => RowHeight);
            scroller.Settled += () => { if (IsHandleCreated) UpdateHover(PointToClient(Cursor.Position)); };
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            var boxFill = InputBox.Draw(canvas, SKRect.Create(Width, Height), boxColor, borderColor, borderWidth, theme.Corner, DpiScale);
            var view = Viewport();
            if (view.Width <= 0 || view.Height <= 0) return;

            var content = scroller.Area();
            Row? hot = scroller.Busy ? null : scroller.ContentDown && pressRow is { } pr ? pr : hover;
            bool down = scroller.ContentDown && pressRow != null;
            float corner = theme.Corner * DpiScale, bw = borderWidth * DpiScale, pad = Pad * DpiScale;
            float ci = CapsuleInset * DpiScale, cr = theme.CornerSmall * DpiScale;
            string family = Util.ToFontFamily(FontName);
            var text = Util.ToColor(TextColor);
            var sel = Util.ToColor(selectedColor);

            canvas.Save();
            using (var rr = new SKRoundRect(view, Math.Max(0, corner - bw))) canvas.ClipRoundRect(rr, antialias: true);
            using var p = new SKPaint { IsAntialias = true };
            foreach (var r in Rows())
            {
                var b = r.Bounds;
                if (!b.IntersectsWith(content)) continue;
                bool isSel = selected.Contains(r.Item);
                var fill = isSel ? sel : boxFill;
                if (Same(hot, r) && fill.Alpha > 0) fill = Oklab.ShiftLightness(fill, theme.HotList(down));
                if (isSel || Same(hot, r))
                {
                    p.Color = fill;
                    canvas.DrawRoundRect(new SKRect(b.Left + pad / 2, b.Top + ci, b.Right - pad / 2, b.Bottom - ci), cr, cr, p);
                }
                Util.DrawTextIcon(canvas, r.Item.Text, family, FontPx, FontStyle, r.Item.IconString, FontPx, DvIconPosition.Left, FontPx / 2,
                                  new SKRect(b.Left + pad, b.Top, b.Right - pad, b.Bottom), text, InputBox.ToContent(itemAlignment), false);
            }
            scroller.Draw(canvas, p, InputBox.Over(Util.ToColor(borderColor), boxFill), Util.ToColor("subtext"), Math.Max(1, MathF.Round(borderWidth * DpiScale)));
            canvas.Restore();
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            pressRow = null;
            if (scroller.Down(e.Location)) return;
            downClicks = e.Clicks;
            pressRow = HitTest(e.Location);
            Invalidate();
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!scroller.Move(e.Location)) UpdateHover(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !scroller.Pressing) return;
            var row = pressRow;
            bool click = scroller.Up(e.Location);
            pressRow = null;
            if (click && downClicks == 1 && row is { } r && Same(HitTest(e.Location), r))   // 더블클릭의 두 번째 누름은 고르기·클릭이 아니다
            {
                Pick(r.Item);
                ItemClicked?.Invoke(this, new DvListItemEventArgs(r.Index, r.Item));
            }
            UpdateHover(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && HitTest(e.Location) is { } r)
                ItemDoubleClicked?.Invoke(this, new DvListItemEventArgs(r.Index, r.Item));
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (scroller.Pressing) { scroller.Cancel(); pressRow = null; }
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
        /// <summary>index 의 항목을 고르거나 푼다. Single 이면 고를 때 다른 항목은 풀린다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 ~ Items.Count-1 밖이거나 null 항목일 때.</exception>
        /// <exception cref="InvalidOperationException">SelectionMode 가 None 인데 고르려 할 때.</exception>
        public void SetSelected(int index, bool value)
        {
            var it = CheckSelectable(index);
            var next = SelectedItems.ToList();
            if (!value) next.Remove(it);
            else if (selectionMode == DvSelectionMode.Single) next = [it];
            else if (!next.Contains(it)) next.Add(it);
            SetSelection(next);
        }

        /// <summary>항목이 보이게 스크롤한다(이미 다 보이면 그대로).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 ~ Items.Count-1 밖일 때.</exception>
        public void ScrollToItem(int index)
        {
            if (index < 0 || index >= items.Count) throw new ArgumentOutOfRangeException(nameof(index), index, "Items 범위 밖입니다.");
            if (Rows().FirstOrDefault(r => r.Index == index) is not { Item: not null } row) return;
            var area = scroller.Area();
            float top = row.Bounds.Top - area.Top + ScrollPosition;
            if (top < ScrollPosition) ScrollPosition = top;
            else if (top + RowHeight > ScrollPosition + area.Height) ScrollPosition = top + RowHeight - area.Height;
        }

        internal readonly record struct Row(SKRect Bounds, int Index, DvListItem Item);

        private static bool Same(Row? a, Row b) => a is { } x && x.Index == b.Index && x.Item == b.Item;

        private float RowHeight => Math.Max(1, MathF.Round(itemHeight * DpiScale));

        // 테두리 안쪽
        private SKRect Viewport()
        {
            var r = SKRect.Create(Width, Height);
            float bw = borderWidth * DpiScale;
            r.Inflate(-bw, -bw);
            return r;
        }

        // null 이 아닌 항목의 행(컨트롤 좌표, 스크롤 반영, 정수 픽셀)
        internal List<Row> Rows()
        {
            var area = scroller.Area();
            float rh = RowHeight, y = area.Top - MathF.Round(ScrollPosition);
            var list = new List<Row>();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] is not { } it) continue;
                list.Add(new Row(new SKRect(area.Left, y, area.Right, y + rh), i, it));
                y += rh;
            }
            return list;
        }

        internal Row? HitTest(Point pt)
        {
            if (!scroller.Area().Contains(pt.X, pt.Y)) return null;
            foreach (var r in Rows()) if (r.Bounds.Contains(pt.X, pt.Y)) return r;
            return null;
        }

        // 눌러서 고르기: Single = 그 항목만, Multi = 고름/풀림
        private void Pick(DvListItem it)
        {
            switch (selectionMode)
            {
                case DvSelectionMode.Single: SetSelection([it]); break;
                case DvSelectionMode.Multi:
                    var next = SelectedItems.ToList();
                    if (!next.Remove(it)) next.Add(it);
                    SetSelection(next);
                    break;
            }
        }

        private DvListItem CheckSelectable(int index)
        {
            if (index < 0 || index >= items.Count || items[index] is null) throw new ArgumentOutOfRangeException(nameof(index), index, "Items 범위 밖이거나 빈(null) 항목입니다.");
            if (selectionMode == DvSelectionMode.None) throw new InvalidOperationException("SelectionMode 가 None 이면 고를 수 없습니다.");
            return items[index];
        }

        // 고른 항목을 바꾸고, 달라졌으면 SelectedChanged. Items 에서 빠진 항목은 이때 같이 정리된다
        private void SetSelection(List<DvListItem> next)
        {
            var before = SelectedItems;
            selected.Clear();
            foreach (var i in next) selected.Add(i);
            Invalidate();
            if (!before.SequenceEqual(SelectedItems)) SelectedChanged?.Invoke(this, EventArgs.Empty);
        }

        private void UpdateHover(Point pt)
        {
            var h = !scroller.Pressing && !scroller.Flinging ? HitTest(pt) : null;
            if (!Equals(h, hover)) { hover = h; Invalidate(); }
        }
        #endregion
    }
}
