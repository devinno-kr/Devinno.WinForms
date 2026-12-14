using System.Diagnostics;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    // 입력: 스크롤(RowScroll 두 개: 세로·가로 각자 자기 축만 움직여 Both 에서 끌면 대각선), 휠, hover, 클릭(선택·정렬·셀 이벤트·롱클릭).
    // 클릭 후보 = 누른 축의 RowScroll.Up 이 모두 true(끌어 스크롤이 시작되지 않음). 편집은 셀의 OnMouseClick·필터 칸 클릭에서 시작하고, 누름마다 먼저 확정한다
    public partial class DvDataGrid
    {
        private readonly RowScroll vs, hs;
        private DvDataGridRow? hoverRow, pressRow;
        private DvDataGridCell? hoverCell, pressCell;   // 올린·누른 셀(Visible && Enabled 만)
        private DvDataGridColumn? pressColumn;          // 머리글을 누른 열
        private DvDataGridColumn? pressFilter;          // 필터 칸을 누른 열
        private bool pressV, pressH;                    // 누를 때 스크롤러에 넘긴 축
        private bool pressSel, pressSelHeader;          // Selector 열(행·머리글)을 눌렀다
        private int downClicks;                         // 누른 마우스 메시지의 Clicks(2 = 더블클릭의 두 번째 누름)
        private bool pressDropped;                      // 이번 누름은 펼침 창을 닫는 데만 썼다(더블클릭 이벤트도 내지 않음)
        private Point mousePt;
        private object? anchor;                         // MultiPC 범위 기준점 행의 원본(숨은 행이 돼도 참조로 알아본다)
        private System.Windows.Forms.Timer? longTimer;
        private long longStart;
        private bool longFired;
        private Point downPt;
        private bool slopped;                          // 누른 자리에서 허용 거리(4px)를 벗어났다 = 클릭·롱클릭 아님
        private const float ClickSlop = 4;          // 96 DPI 기준 px. RowScroll 의 Slop 과 같은 값(그쪽은 private 이고 스크롤 축만 재서 그리드가 모든 방향으로 따로 잰다)

        /// <summary>DvDataGrid 를 만든다.</summary>
        public DvDataGrid()
        {
            // 넘침 판단은 Arrange 가 같은 식으로 한다: 세로 viewport = 행 영역(세로 칸 포함), 가로 viewport = 고정 열 오른쪽~행 영역 오른쪽·표 아래
            vs = new RowScroll(this, () => { var L = Arrange(); return new SKRect(L.Rows.Left, L.Rows.Top, L.VTrack.IsEmpty ? L.Rows.Right : L.VTrack.Right, L.Rows.Bottom); },
                               () => scrollMode == DvScrollMode.Horizontal ? 0 : RowTop(view.Count), () => RowHeight * DpiScale);
            hs = new RowScroll(this, () => { var L = Arrange(); return new SKRect(L.FixedRight, L.Rows.Top, L.Rows.Right, L.HTrack.IsEmpty ? L.Summary.Bottom : L.HTrack.Bottom); },
                               () => scrollMode == DvScrollMode.Vertical ? 0 : Arrange().ScrollWidth, () => RowHeight * DpiScale / 3, horizontal: true);   // 휠 한 칸 = 행 높이
            vs.Settled += OnSettled;
            hs.Settled += OnSettled;
        }

        /// <summary>관성 이동을 멈춘다.</summary>
        public void MovingStop() { vs.StopFling(); hs.StopFling(); }

        /// <summary>누르고 끌거나 관성으로 움직이는 중.</summary>
        private bool Busy => vs.Busy || hs.Busy;

        // 스크롤·관성이 시작됐다. 편집을 확정하고 펼침 창을 닫고(ClearInput) hover 를 끄고 롱클릭을 멈춘다
        internal void EndInteraction()
        {
            ClearInput();
            StopLong();
            if (hoverRow != null || hoverCell != null) { hoverRow = null; hoverCell = null; Invalidate(); }
        }

        // 행을 바꿔 끼우거나 비울 때: 편집을 취소하고(원본에 쓰지 않음) 펼침 창을 닫고 올림·누름 상태를 버린다
        private void DropInput()
        {
            dropGen++;   // 떠 있던 모달(터치 필터 키보드)이 닫힌 뒤 쓰지 않게
            editor?.Cancel();
            dropDown?.Close();
            hoverRow = null; pressRow = null; hoverCell = null; pressCell = null; pressColumn = null; pressFilter = null; pressSel = pressSelHeader = false;
            StopLong();
        }

        // ResetDataSource 앞뒤: 누름·올림을 같은 원본(참조)의 새 행·같은 열의 셀로 다시 잇는다(MultiPC anchor 와 같은 방식). 맞는 행이 없으면 DropInput 이 버린 그대로
        private (DvDataGridRow? PressRow, DvDataGridCell? PressCell, DvDataGridRow? HoverRow, DvDataGridCell? HoverCell, bool Sel, bool Long) KeepInput()
            => (pressRow, pressCell, hoverRow, hoverCell, pressSel, longTimer?.Enabled == true);

        private void Reattach((DvDataGridRow? PressRow, DvDataGridCell? PressCell, DvDataGridRow? HoverRow, DvDataGridCell? HoverCell, bool Sel, bool Long) k)
        {
            DvDataGridRow? R(DvDataGridRow? old) => old == null ? null : view.Find(r => ReferenceEquals(r.Source, old.Source));
            DvDataGridCell? C(DvDataGridCell? old)
            {
                int ci = old == null ? -1 : Columns.IndexOf(old.Column);
                return ci >= 0 && R(old!.Row) is { } r && ci < r.Cells.Count && r.Cells[ci] is { Enabled: true, Visible: true } c ? c : null;
            }
            pressRow = R(k.PressRow); pressSel = k.Sel && pressRow != null;
            hoverRow = R(k.HoverRow); hoverCell = hoverRow == null ? null : C(k.HoverCell);
            pressCell = C(k.PressCell);
            if (pressCell != null)
            {
                var (x, y) = Local(pressCell, downPt);
                pressCell.OnMouseDown(x, y);   // 새 셀은 누름을 받은 적이 없다: 셀 안 누름 상태(단추 armed 등)를 다시 만든다. 이벤트는 다시 내지 않는다
                if (k.Long) longTimer!.Start();   // longStart 는 그대로(누른 때부터 잰다)
            }
        }

        /// <summary>클라이언트 좌표의 행(행 영역 안, 스크롤 반영). 없으면 null.</summary>
        internal DvDataGridRow? RowAt(Point p)
        {
            var L = Arrange();
            if (!L.Rows.Contains(p.X, p.Y)) return null;
            float vy = MathF.Round(vs.Position);
            var t = Tops(view);
            var (first, last) = VisibleRows(t, L.Rows, vy);
            for (int i = first; i <= last; i++)
                if (p.Y < L.Rows.Top + RowTop(t, i + 1) - vy) return view[i];
            return null;
        }

        private void UpdateHover(Point p)
        {
            mousePt = p;
            var h = Busy ? null : RowAt(p);
            var hc = h == null ? null : CellAt(p);
            if (hc is { Enabled: false }) hc = null;
            if (h != hoverRow || hc != hoverCell || hc is DvDataGridButtonCell) { hoverRow = h; hoverCell = hc; Invalidate(); }   // 단추는 면 안팎이 바뀔 수 있어 움직일 때마다
        }

        private void OnSettled() { if (IsHandleCreated) UpdateHover(PointToClient(Cursor.Position)); }

        #region Hit test
        /// <summary>셀 사각형(그리드 클라이언트 좌표, 현재 스크롤 반영). 합친 셀은 덮는 칸 전체. 보이는 행이 아니면 빈 사각형.</summary>
        private SKRect CellRect(DvDataGridCell cell)
        {
            var m = CurrentModel(); var L = Arrange(m); var cols = Ordered(m);
            int d = cols.IndexOf(cell.Column), i = cell.Row.RowIndex;
            if (d < 0 || i < 0 || i >= view.Count) return SKRect.Empty;
            int nFixed = cols.Count(c => c.Fixed), cs = Math.Clamp(cell.ColSpan, 1, (d < nFixed ? nFixed : cols.Count) - d), rs = Math.Max(1, cell.RowSpan);
            var t = Tops(view); float vy = MathF.Round(vs.Position), off = d < nFixed ? 0 : MathF.Round(hs.Position);
            return new SKRect(cols[d].Bounds.Left - off, L.Rows.Top + RowTop(t, i) - vy, cols[d + cs - 1].Bounds.Right - off, L.Rows.Top + RowTop(t, i + Math.Min(rs, view.Count - i)) - vy);
        }

        /// <summary>클라이언트 좌표의 셀(행 영역 안, Selector 열 제외). 합쳐서 덮인 칸은 덮은 셀. 없거나 Visible 이 꺼졌으면 null.</summary>
        private DvDataGridCell? CellAt(Point p)
        {
            var m = CurrentModel(); var L = Arrange(m);
            if (!L.Rows.Contains(p.X, p.Y) || p.X < L.Rows.Left + L.SelectorWidth || RowAt(p) is not { } row) return null;
            var cols = Ordered(m); int nFixed = cols.Count(c => c.Fixed); float hx = MathF.Round(hs.Position);
            int d = -1;
            for (int k = 0; k < cols.Count && d < 0; k++)
            {
                var b = cols[k].Bounds;
                if (k < nFixed ? p.X >= b.Left && p.X < b.Right : p.X >= L.FixedRight && p.X >= b.Left - hx && p.X < b.Right - hx) d = k;
            }
            if (d < 0) return null;
            int i0 = row.RowIndex;
            for (int r = i0; r >= Math.Max(0, i0 - SpanLookback); r--)   // 같은 칸에서 시작했거나 위·왼쪽에서 걸쳐 들어온 셀
                for (int dd = d; dd >= (d < nFixed ? 0 : nFixed); dd--)
                {
                    int ci = m.Columns.IndexOf(cols[dd]);
                    if (ci < 0 || ci >= view[r].Cells.Count) continue;
                    var c = view[r].Cells[ci];
                    if (c.Visible && Math.Max(1, c.RowSpan) > i0 - r && dd + Math.Clamp(c.ColSpan, 1, (dd < nFixed ? nFixed : cols.Count) - dd) > d) return c;
                }
            return null;
        }

        // 셀 왼쪽 위 기준 좌표. 셀 훅이 Bounds 로 크기를 알 수 있게 지금 사각형을 넣어 둔다
        private (float X, float Y) Local(DvDataGridCell cell, Point p)
        {
            var r = CellRect(cell);
            cell.Bounds = r;
            return (p.X - r.Left, p.Y - r.Top);
        }

        /// <summary>클라이언트 좌표의 열 머리글 칸(머리글 단, 묶음·필터 칸 제외. filter 면 필터 칸)과 그 사각형(가로 스크롤 반영).</summary>
        private DvDataGridColumn? ColumnAt(Point p, out SKRect bounds, bool filter = false)
        {
            var m = CurrentModel(); var L = Arrange(m); var cols = Ordered(m);
            int nFixed = cols.Count(c => c.Fixed); float hx = MathF.Round(hs.Position);
            for (int d = 0; d < cols.Count; d++)
            {
                var b = filter ? cols[d].FilterBounds : cols[d].Bounds;
                if (d >= nFixed) { if (p.X < L.FixedRight || p.X >= L.Rows.Right) continue; b.Offset(-hx, 0); }
                if (b.Contains(p.X, p.Y)) { bounds = b; return cols[d]; }
            }
            bounds = SKRect.Empty;
            return null;
        }

        // Selector 열 머리글 칸(머리글 체크가 있는 단 전체)
        private SKRect SelectorHeader(GridLayout L) => new(L.Header.Left, L.Header.Top, L.Header.Left + L.SelectorWidth, L.Header.Top + L.Levels * Px(columnHeight));
        #endregion

        #region Select
        /// <summary>
        /// 행을 눌렀을 때의 선택(<see cref="SelectionMode"/> 별). MultiPC 의 수정키는 modifiers(Ctrl = 토글, Shift = 기준점~행 추가).
        /// 바뀌었으면 <see cref="SelectedChanged"/>.
        /// </summary>
        internal void SelectRow(DvDataGridRow row, Keys modifiers)
        {
            bool changed = false;
            void Set(DvDataGridRow r, bool on) { if (r.Selected != on) { r.Selected = on; changed = true; } }
            switch (selectionMode)
            {
                case DvDataGridSelectionMode.None: return;
                case DvDataGridSelectionMode.Single:
                    foreach (var r in rows) Set(r, r == row);   // 필터로 숨은 행도 푼다
                    break;
                case DvDataGridSelectionMode.Selector or DvDataGridSelectionMode.Multi:
                    Set(row, !row.Selected);
                    break;
                case DvDataGridSelectionMode.MultiPC when (modifiers & Keys.Shift) != 0:
                    int a = anchor == null ? -1 : view.FindIndex(r => ReferenceEquals(r.Source, anchor)), b = row.RowIndex;
                    if (a < 0 || b < 0) { Set(row, true); anchor = row.Source; }   // 기준점이 없거나 숨었으면 그 행만
                    else for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++) Set(view[i], true);
                    break;
                case DvDataGridSelectionMode.MultiPC when (modifiers & Keys.Control) != 0:
                    Set(row, !row.Selected); anchor = row.Source;
                    break;
                default:   // MultiPC 수정키 없음
                    foreach (var r in rows) Set(r, r == row);
                    anchor = row.Source;
                    break;
            }
            if (changed) Raise(SelectedChanged, EventArgs.Empty);
        }

        // 머리글 체크: 보이는 행 중 하나라도 골랐으면 전부 해제, 아니면 전부 선택
        private void ToggleAll()
        {
            bool any = view.Any(r => r.Selected), changed = false;
            foreach (var r in view) if (r.Selected == any) { r.Selected = !any; changed = true; }
            if (changed) Raise(SelectedChanged, EventArgs.Empty);
        }

        private void Raise<T>(EventHandler<T>? h, T e) where T : EventArgs { if (!Quiet) h?.Invoke(this, e); }
        private void Raise(EventHandler? h, EventArgs e) { if (!Quiet) h?.Invoke(this, e); }

        internal void RaiseButtonClick(DvDataGridCell cell) { Util.LeaveInput(this); Raise(CellButtonClick, new DvDataGridCellEventArgs(cell)); }

        // 단추 셀의 올림·누름: 누름 = 면 안에서 눌렀고(armed) 아직 끌지 않았고 포인터가 면 위
        internal (bool Hover, bool Pressed) ButtonState(DvDataGridButtonCell cell, bool armed, SKRect face)
        {
            if (!cell.Enabled) return (false, false);
            bool on = face.Contains(mousePt.X, mousePt.Y);
            return (hoverCell == cell && on, armed && pressCell == cell && (vs.ContentDown || hs.ContentDown) && on);
        }
        #endregion

        #region Long click
        private void StartLong()
        {
            if (longTimer is null)
            {
                longTimer = new System.Windows.Forms.Timer { Interval = 10 };   // UI 스레드 타이머(DvButton 과 같은 방식)
                longTimer.Tick += (_, _) =>
                {
                    if (Stopwatch.GetElapsedTime(longStart).TotalMilliseconds < longClickTime) return;
                    longTimer.Stop();
                    if (pressCell is not { } c) return;
                    longFired = true;
                    var (x, y) = Local(c, mousePt);
                    Raise(CellMouseLongClick, new DvDataGridCellMouseEventArgs(c, x, y));
                };
            }
            longStart = Stopwatch.GetTimestamp();
            longTimer.Start();
        }

        private void StopLong() => longTimer?.Stop();
        #endregion

        #region Mouse
        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            // 펼침 창을 닫게 한 누름은 그리드에 전달하지 않는다(스펙 7.3). 필터가 닫았거나(skipPress), 필터가 안 보는 WM_LBUTTONDBLCLK 처럼 창이 아직 열려 있으면 여기서 닫는다
            pressDropped = skipPress || dropDown != null;
            skipPress = false;
            if (pressDropped) { dropDown?.Close(); return; }
            ClearInput();   // 글자 칸 바깥(그리드의 다른 곳)을 눌렀다
            if (e.Button != MouseButtons.Left) return;
            var L = Arrange();
            StopLong();
            pressRow = null; pressCell = null; pressColumn = null; pressFilter = null; pressV = pressH = pressSel = pressSelHeader = longFired = false;
            mousePt = e.Location; downClicks = e.Clicks; downPt = e.Location; slopped = false;
            if (L.Header.Contains(e.X, e.Y))   // 머리글: 스크롤하지 않고 뗄 때 정렬·전체 선택·필터 입력
            {
                if (SelectorHeader(L).Contains(e.X, e.Y)) pressSelHeader = true;
                else if (ColumnAt(e.Location, out _, filter: true) is { } f) pressFilter = f;
                else pressColumn = ColumnAt(e.Location, out _);
                return;
            }
            if (!(L.Rows.Contains(e.X, e.Y) || L.VTrack.Contains(e.X, e.Y) || L.HTrack.Contains(e.X, e.Y))) return;   // 요약은 끌어도 스크롤하지 않는다

            MovingStop();
            bool was = Busy, track = false;
            pressV = scrollMode != DvScrollMode.Horizontal; pressH = scrollMode != DvScrollMode.Vertical;
            if (pressV && vs.Down(e.Location)) { track = true; pressH = false; }
            else if (pressH && hs.Down(e.Location)) { track = true; pressV = false; vs.Cancel(); }   // 스크롤 칸을 눌렀으면 다른 축은 놓는다
            if (!track)
            {
                pressRow = RowAt(e.Location);
                pressSel = pressRow != null && e.X < L.Rows.Left + L.SelectorWidth;
                if (CellAt(e.Location) is { Enabled: true } c)
                {
                    pressCell = c;
                    var (x, y) = Local(c, e.Location);
                    Raise(CellMouseDown, new DvDataGridCellMouseEventArgs(c, x, y));
                    c.OnMouseDown(x, y);
                    if (longClickTime > 0) StartLong();
                }
            }
            if (!was && Busy) EndInteraction();
            Invalidate();
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            mousePt = e.Location;
            bool was = Busy, handled = false;
            if (scrollMode != DvScrollMode.Horizontal) handled |= vs.Move(e.Location);
            if (scrollMode != DvScrollMode.Vertical) handled |= hs.Move(e.Location);
            if (!was && Busy) EndInteraction();
            if (!slopped && (pressV || pressH) && (Math.Abs(e.X - downPt.X) >= ClickSlop * DpiScale || Math.Abs(e.Y - downPt.Y) >= ClickSlop * DpiScale))  { slopped = true; StopLong(); }   // 어느 방향이든
            if (!handled) UpdateHover(e.Location);
            if (Busy) return;
            if ((pressCell ?? hoverCell) is { } c)
            {
                var (x, y) = Local(c, e.Location);
                c.OnMouseMove(x, y);
                if (c is DvDataGridButtonCell) Invalidate();   // 눌린 채 면 밖으로 나가면 눌림이 풀린다
            }
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            mousePt = e.Location;
            if (pressColumn != null || pressSelHeader || pressFilter != null) { HeaderUp(e.Location); return; }
            if (!(pressV || pressH)) return;
            bool was = Busy, click = true;
            if (pressV) click &= vs.Up(e.Location);   // 넘긴 축이 모두 true 여야 클릭(끌었으면 아님)
            if (pressH) click &= hs.Up(e.Location);
            var (row, cell, sel, fired) = (pressRow, pressCell, pressSel, longFired);
            pressV = pressH = pressSel = false; pressRow = null; pressCell = null;
            StopLong();
            if (!was && Busy) EndInteraction();   // 놓았더니 관성이 시작됨
            click &= !fired && !slopped;   // 길게 누른 뒤의 뗌은 클릭·선택이 아니다

            if (click && downClicks == 1 && row != null && RowAt(e.Location) == row && (selectionMode != DvDataGridSelectionMode.Selector || sel))   // 더블클릭의 두 번째 누름은 고르지 않는다
                SelectRow(row, ModifierKeys);
            if (cell != null)
            {
                var (x, y) = Local(cell, e.Location);
                Raise(CellMouseUp, new DvDataGridCellMouseEventArgs(cell, x, y));
                cell.OnMouseUp(x, y);
                if (click && CellAt(e.Location) == cell)
                {
                    cell.OnMouseClick(x, y);
                    Raise(CellMouseClick, new DvDataGridCellMouseEventArgs(cell, x, y));
                }
            }
            UpdateHover(e.Location);
        }

        // 머리글을 눌렀다 뗐다: 같은 칸이면 정렬 순환(UseSort)과 ColumnMouseClick, 머리글 체크면 전체 선택 토글, 필터 칸이면 필터 입력. 더블클릭의 두 번째 누름은 상태를 바꾸지 않는다
        private void HeaderUp(Point p)
        {
            var col = pressColumn; var flt = pressFilter; bool selHeader = pressSelHeader;
            pressColumn = null; pressFilter = null; pressSelHeader = false;
            if (flt != null) { if (downClicks == 1 && ColumnAt(p, out _, filter: true) == flt) BeginFilterEdit(flt); return; }
            if (selHeader) { if (downClicks == 1 && SelectorHeader(Arrange()).Contains(p.X, p.Y)) ToggleAll(); return; }
            if (col == null || ColumnAt(p, out var b) != col) return;
            if (downClicks == 1 && col.UseSort)
            {
                col.SortState = col.SortState switch { DvDataGridColumnSortState.None => DvDataGridColumnSortState.Asc, DvDataGridColumnSortState.Asc => DvDataGridColumnSortState.Desc, _ => DvDataGridColumnSortState.None };
                RefreshRows();
                Raise(SortChanged, EventArgs.Empty);
            }
            Raise(ColumnMouseClick, new DvDataGridColumnMouseEventArgs(col, p.X - b.Left, p.Y - b.Top));
        }

        /// <inheritdoc/>
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (pressDropped || e.Button != MouseButtons.Left || CellAt(e.Location) is not { Enabled: true } c) return;
            var (x, y) = Local(c, e.Location);
            c.OnMouseDoubleClick(x, y);
            Raise(CellMouseDoubleClick, new DvDataGridCellMouseEventArgs(c, x, y));
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!(pressV || pressH || pressColumn != null || pressFilter != null || pressSelHeader)) return;
            vs.Cancel(); hs.Cancel();
            pressV = pressH = pressSel = pressSelHeader = false; pressRow = null; pressCell = null; pressColumn = null; pressFilter = null;
            StopLong();
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            vs.Leave(); hs.Leave();
            if (hoverRow != null || hoverCell != null) { hoverRow = null; hoverCell = null; Invalidate(); }
        }

        /// <inheritdoc/>
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!(vs.Wheel(e) || hs.Wheel(e))) return;   // 세로로 넘칠 게 없으면 가로
            EndInteraction();
            UpdateHover(e.Location);
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing) { ClearInput(); vs.Dispose(); hs.Dispose(); longTimer?.Dispose(); }
            base.Dispose(disposing);
        }
        #endregion
    }
}
