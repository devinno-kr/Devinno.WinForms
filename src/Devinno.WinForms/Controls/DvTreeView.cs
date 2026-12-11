using System.ComponentModel;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 트리뷰: 노드를 깊이만큼 들여 늘어놓는다. 아래 노드가 있는 행은 왼쪽 단추(›/⌄)를 누르면 펼치고 접고,
    /// 행의 나머지를 누르면 <see cref="SelectionMode"/> 대로 고른다.
    /// 내용이 넘치면 오른쪽 스크롤 칸이 생기고, 휠·끌기(놓으면 관성)·스크롤 막대로 움직인다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(SelectedChanged)), DefaultProperty(nameof(Nodes))]
    public class DvTreeView : DvControl
    {
        #region Properties
        /// <summary>맨 위 노드. 코드로 바꿨으면 <see cref="Control.Invalidate()"/> 를 부른다.</summary>
        [Category("Behavior"), Description("노드"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvTreeNode> Nodes
        {
            get => nodes;
            set { nodes = value ?? []; Invalidate(); }
        }

        /// <summary>고르는 방식. 바꾸면 맞지 않는 선택은 푼다(Single 이면 첫 노드만 남긴다).</summary>
        [Category("Behavior"), Description("고르는 방식"), DefaultValue(DvSelectionMode.Single)]
        public DvSelectionMode SelectionMode
        {
            get => selectionMode;
            set
            {
                if (selectionMode == value) return;
                selectionMode = value;
                var keep = value switch { DvSelectionMode.None => [], DvSelectionMode.Single => SelectedNodes.Take(1).ToList(), _ => SelectedNodes.ToList() };
                SetSelection(keep);
            }
        }

        /// <summary>고른 노드(트리 순서, 접힌 가지 안의 노드 포함).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<DvTreeNode> SelectedNodes => selected.Count == 0 ? [] : [.. All().Select(x => x.Node).Where(selected.Contains).Distinct()];

        /// <summary>고른 첫 노드. 없으면 null. 넣으면 그 노드 하나만 고른다(null = 모두 풂).</summary>
        /// <exception cref="ArgumentException">트리에 없는 노드일 때.</exception>
        /// <exception cref="InvalidOperationException">SelectionMode 가 None 인데 고르려 할 때.</exception>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DvTreeNode? SelectedNode
        {
            get => SelectedNodes.FirstOrDefault();
            set
            {
                if (value is null) { SetSelection([]); return; }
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

        /// <summary>상자 색(색 문자열).</summary>
        [Category("Appearance"), Description("상자 색"), DefaultValue("surface.ev3")]
        public string? BoxColor
        {
            get => boxColor;
            set { value = Util.Normalize(value); if (boxColor != value) { boxColor = value; Invalidate(); } }
        }

        /// <summary>고른 노드 색(색 문자열).</summary>
        [Category("Appearance"), Description("고른 노드 색"), DefaultValue("surface.ev7")]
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
        protected override Size DefaultSize => new(220, 300);
        #endregion

        #region Event
        /// <summary>고른 노드가 바뀌었을 때(누름·코드 모두).</summary>
        public event EventHandler? SelectedChanged;

        /// <summary>노드 행(펼침 단추 밖)을 눌렀다 같은 행에서 뗐을 때(끌어 스크롤한 경우·더블클릭의 두 번째는 제외). 선택을 바꾼 뒤에 온다.</summary>
        public event EventHandler<DvTreeNodeEventArgs>? NodeClicked;

        /// <summary>노드 행(펼침 단추 밖)을 더블클릭했을 때.</summary>
        public event EventHandler<DvTreeNodeEventArgs>? NodeDoubleClicked;

        /// <summary>펼침 단추로 노드를 펼치거나 접었을 때.</summary>
        public event EventHandler<DvTreeNodeEventArgs>? NodeExpandedChanged;
        #endregion

        #region Member Variables
        private const float Pad = 10, CapsuleInset = 2;   // 96 DPI 기준 px

        private List<DvTreeNode> nodes = [];
        private readonly HashSet<DvTreeNode> selected = [];
        private DvSelectionMode selectionMode = DvSelectionMode.Single;
        private float itemHeight = 30, borderWidth = 1;
        private string? boxColor = "surface.ev3", selectedColor = "surface.ev7", borderColor = "border";

        private readonly RowScroll scroller;
        private Row? pressRow, hover;
        private bool pressToggle;   // 펼침 단추를 눌렀음
        private int downClicks;     // 2 = 더블클릭의 두 번째 누름
        #endregion

        #region Constructor
        /// <summary>DvTreeView 를 만든다.</summary>
        public DvTreeView()
        {
            scroller = new RowScroll(this, Viewport, () => VisibleNodes().Count * RowHeight, () => RowHeight);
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
            var sub = Util.ToColor("subtext");
            var sel = Util.ToColor(selectedColor);

            canvas.Save();
            using (var rr = new SKRoundRect(view, Math.Max(0, corner - bw))) canvas.ClipRoundRect(rr, antialias: true);
            using var p = new SKPaint { IsAntialias = true };
            foreach (var r in Rows())
            {
                var b = r.Bounds;
                if (!b.IntersectsWith(content)) continue;
                bool isSel = selected.Contains(r.Node);
                bool isHot = Same(hot, r) && !(pressToggle && down);   // 단추를 누른 동안은 행을 누른 것처럼 보이지 않게
                var fill = isSel ? sel : boxFill;
                if (isHot && fill.Alpha > 0) fill = Oklab.ShiftLightness(fill, theme.HotList(down));
                if (isSel || isHot)
                {
                    p.Color = fill;
                    canvas.DrawRoundRect(new SKRect(b.Left + pad / 2, b.Top + ci, b.Right - pad / 2, b.Bottom - ci), cr, cr, p);
                }
                var tg = Toggle(r);
                if (HasKids(r.Node)) Util.DrawIcon(canvas, r.Node.Expanded ? "fa-chevron-down" : "fa-chevron-right", FontPx * 0.7F, tg, sub);
                Util.DrawTextIcon(canvas, r.Node.Text, family, FontPx, FontStyle, r.Node.IconString, FontPx, DvIconPosition.Left, FontPx / 2,
                                  new SKRect(tg.Right, b.Top, b.Right - pad, b.Bottom), text, ContentAlignment.MiddleLeft, false);
            }
            scroller.Draw(canvas, p, InputBox.Over(Util.ToColor(borderColor), boxFill), sub, Math.Max(1, MathF.Round(borderWidth * DpiScale)));
            canvas.Restore();
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            pressRow = null; pressToggle = false;
            if (scroller.Down(e.Location)) return;
            downClicks = e.Clicks;
            pressRow = HitTest(e.Location);
            pressToggle = pressRow is { } r && HasKids(r.Node) && Toggle(r).Contains(e.X, e.Y);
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
            var row = pressRow; bool toggle = pressToggle;
            bool click = scroller.Up(e.Location);
            pressRow = null; pressToggle = false;
            if (click && downClicks == 1 && row is { } r && Same(HitTest(e.Location), r))   // 더블클릭의 두 번째 누름은 펼침·고르기·클릭이 아니다
            {
                if (toggle)
                {
                    r.Node.Expanded = !r.Node.Expanded;
                    scroller.Clamp();
                    NodeExpandedChanged?.Invoke(this, new DvTreeNodeEventArgs(r.Node));
                }
                else
                {
                    Pick(r.Node);
                    NodeClicked?.Invoke(this, new DvTreeNodeEventArgs(r.Node));
                }
            }
            UpdateHover(e.Location);
            Invalidate();
        }

        /// <inheritdoc/>
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && HitTest(e.Location) is { } r && !(HasKids(r.Node) && Toggle(r).Contains(e.X, e.Y)))
                NodeDoubleClicked?.Invoke(this, new DvTreeNodeEventArgs(r.Node));
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (scroller.Pressing) { scroller.Cancel(); pressRow = null; pressToggle = false; }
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
        /// <summary>노드를 고르거나 푼다. Single 이면 고를 때 다른 노드는 풀린다.</summary>
        /// <exception cref="ArgumentException">트리에 없는 노드일 때.</exception>
        /// <exception cref="InvalidOperationException">SelectionMode 가 None 인데 고르려 할 때.</exception>
        public void SetSelected(DvTreeNode node, bool value)
        {
            CheckSelectable(node);
            var next = SelectedNodes.ToList();
            if (!value) next.Remove(node);
            else if (selectionMode == DvSelectionMode.Single) next = [node];
            else if (!next.Contains(node)) next.Add(node);
            SetSelection(next);
        }

        internal readonly record struct Row(SKRect Bounds, DvTreeNode Node, int Depth);

        private static bool Same(Row? a, Row b) => a is { } x && x.Node == b.Node && x.Bounds.Top == b.Bounds.Top;

        private static bool HasKids(DvTreeNode n) => n.Nodes.Any(c => c != null);

        private float RowHeight => Math.Max(1, MathF.Round(itemHeight * DpiScale));

        // 한 단계 들여쓰기 = 펼침 단추 폭
        private float Step => MathF.Round(FontPx * 1.5F);

        // 펼침 단추 칸(아래 노드가 없어도 자리는 잡아 글자 줄을 맞춘다)
        internal SKRect Toggle(Row r)
        {
            float x = r.Bounds.Left + Pad * DpiScale / 2 + r.Depth * Step;
            return new SKRect(x, r.Bounds.Top, x + Step, r.Bounds.Bottom);
        }

        private SKRect Viewport()
        {
            var r = SKRect.Create(Width, Height);
            float bw = borderWidth * DpiScale;
            r.Inflate(-bw, -bw);
            return r;
        }

        // 모든 노드(깊이 우선, 접힌 가지 포함). 자기 자신을 품은 순환은 건너뛴다
        private List<(DvTreeNode Node, int Depth)> All(bool visibleOnly = false)
        {
            var list = new List<(DvTreeNode, int)>();
            var path = new HashSet<DvTreeNode>();
            void Walk(List<DvTreeNode> ns, int depth)
            {
                foreach (var n in ns)
                {
                    if (n is null || !path.Add(n)) continue;
                    list.Add((n, depth));
                    if (!visibleOnly || n.Expanded) Walk(n.Nodes, depth + 1);
                    path.Remove(n);
                }
            }
            Walk(nodes, 0);
            return list;
        }

        private List<(DvTreeNode Node, int Depth)> VisibleNodes() => All(true);

        // 보이는 행(컨트롤 좌표, 스크롤 반영, 정수 픽셀)
        internal List<Row> Rows()
        {
            var area = scroller.Area();
            float rh = RowHeight, y = area.Top - MathF.Round(ScrollPosition);
            var list = new List<Row>();
            foreach (var (n, d) in VisibleNodes()) { list.Add(new Row(new SKRect(area.Left, y, area.Right, y + rh), n, d)); y += rh; }
            return list;
        }

        internal Row? HitTest(Point pt)
        {
            if (!scroller.Area().Contains(pt.X, pt.Y)) return null;
            foreach (var r in Rows()) if (r.Bounds.Contains(pt.X, pt.Y)) return r;
            return null;
        }

        private void Pick(DvTreeNode n)
        {
            switch (selectionMode)
            {
                case DvSelectionMode.Single: SetSelection([n]); break;
                case DvSelectionMode.Multi:
                    var next = SelectedNodes.ToList();
                    if (!next.Remove(n)) next.Add(n);
                    SetSelection(next);
                    break;
            }
        }

        private DvTreeNode CheckSelectable(DvTreeNode node)
        {
            ArgumentNullException.ThrowIfNull(node);
            if (!All().Any(x => x.Node == node)) throw new ArgumentException("트리에 없는 노드입니다.", nameof(node));
            if (selectionMode == DvSelectionMode.None) throw new InvalidOperationException("SelectionMode 가 None 이면 고를 수 없습니다.");
            return node;
        }

        // 고른 노드를 바꾸고, 달라졌으면 SelectedChanged. 트리에서 빠진 노드는 이때 같이 정리된다
        private void SetSelection(List<DvTreeNode> next)
        {
            var before = SelectedNodes;
            selected.Clear();
            foreach (var n in next) selected.Add(n);
            Invalidate();
            if (!before.SequenceEqual(SelectedNodes)) SelectedChanged?.Invoke(this, EventArgs.Empty);
        }

        private void UpdateHover(Point pt)
        {
            var h = !scroller.Pressing && !scroller.Flinging ? HitTest(pt) : null;
            if (!Equals(h, hover)) { hover = h; Invalidate(); }
        }
        #endregion
    }
}
