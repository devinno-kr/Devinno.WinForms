using System.ComponentModel;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Dialogs;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    // 편집: 셀·필터 칸 위의 글자 칸(GridEditor 하나를 옮겨 가며 씀). 확정 = 키 이동·바깥 누름·스크롤 시작·크기 변경·포커스 잃음·ClearInput·Dispose,
    // 취소 = Esc·행을 바꿔 끼움(SetDataSource·ResetDataSource·Clear)·코드가 대상을 화면 밖으로 옮김. 터치 모드면 글자 칸 대신 키보드·키패드 창(닫힌 뒤 셀이 그대로일 때만 쓴다).
    // 펼침 창(DropDownWindow, 한 번에 하나 — 콤보 목록 / 날짜·색 PickerDropDown): 고르면 기록, 바깥 누름·Esc·스크롤 시작·크기 변경·ClearInput·행을 바꿔 끼움이면 고르지 않고 닫힘
    public partial class DvDataGrid
    {
        private GridEditor? editor;   // 처음 편집할 때 만든다
        private DropDownWindow? dropDown;   // 열린 펼침 창
        private DvDataGridCell? dropCell;   // 그 창을 연 셀(InputObject)
        private bool skipPress;             // 펼침 창을 닫게 한 바깥 누름이 이 그리드로 온다: 그 누름 하나를 버린다
        private const float ListPad = 10, ListGutter = 10;   // 96 DPI px. DvListBox 글자 좌우 여백·RowScroll 스크롤 칸 폭과 같은 값(둘 다 private)

        /// <summary>편집 중인 글자를 확정하고 닫는다. 펼침 창이 열려 있으면 고르지 않고 닫는다. 둘 다 아니면 아무것도 안 한다.</summary>
        public void ClearInput() { editor?.Commit(); dropDown?.Close(); }

        /// <inheritdoc/>
        protected override void OnResize(EventArgs e)
        {
            ClearInput();
            base.OnResize(e);
        }

        // 숨거나·꺼지거나·부모가 바뀌면 크기 변경처럼 확정하고 닫는다(DvComboBox 와 같음: 안 보이는 그리드의 원본에 펼침 목록이 쓰지 않게)
        /// <inheritdoc/>
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); if (!Visible) ClearInput(); }

        /// <inheritdoc/>
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); if (!Enabled) ClearInput(); }

        /// <inheritdoc/>
        protected override void OnParentChanged(EventArgs e) { base.OnParentChanged(e); ClearInput(); }

        /// <summary>셀 위에 글자 칸을 띄운다(셀이 보이게 스크롤한 뒤). 보이는 행이 아니면 아무것도 안 한다.</summary>
        internal void BeginTextEdit(DvDataGridCell cell, string text, Func<string, bool> commit, Func<char, bool>? allow, Action<string>? changed)
        {
            ClearInput();
            ScrollIntoView(cell);
            var r = EditorRect(cell);
            if (r.IsEmpty) return;
            Editor.Begin(cell, r, text, cell.Column is IDvDataGridNumberColumn ? HorizontalAlignment.Right : HorizontalAlignment.Left, commit, allow, changed, live: false);
        }

        /// <summary>
        /// 콤보 펼침 창을 연다(셀이 보이게 스크롤한 뒤): <see cref="ComboDropDownOpening"/> → Cancel 이 아니면 셀 상자 바로 아래(자리가 모자라면 위)에 목록.
        /// 폭 = max(상자 폭, 가장 긴 항목), 높이 = min(항목 수, maximumViewCount(0 이하 = 전체)) × itemHeight, 지금 항목이 보이게. 고르면 창을 닫고 picked.
        /// 보이는 행이 아니거나 폼에 없으면 아무것도 안 한다.
        /// </summary>
        internal void OpenComboDropDown(DvDataGridCell cell, IReadOnlyList<DvDataGridInputComboItem> items, DvDataGridInputComboItem? selected, float itemHeight, int maximumViewCount, Action<DvDataGridInputComboItem> picked)
        {
            if (BeginDropDown(cell, ComboDropDownOpening, b => new DvDataGridComboDropDownOpeningEventArgs(cell, b, items, selected, itemHeight, maximumViewCount, picked)) is not { } owner) return;
            int count = items.Count(i => i != null), n = maximumViewCount > 0 ? Math.Min(count, maximumViewCount) : count;
            if (n == 0) return;

            float s = DpiScale;
            var list = new DvListBox
            {
                Dock = DockStyle.Fill, Items = [.. items], ItemHeight = itemHeight,
                BoxColor = InputFill, SelectedColor = SelectedRowColor, BorderColor = BorderColor, BorderWidth = BorderWidth,
                TextColor = TextColor, FontName = FontName, FontSize = FontSize, FontStyle = FontStyle,
            };
            int bw = (int)MathF.Ceiling(BorderWidth * s), rh = (int)Math.Max(1, MathF.Round(itemHeight * s));   // DvComboBox 와 같은 높이 계산
            float textW = items.Where(i => i != null).Select(i => Util.MeasureTextIcon(i.Text, Family, FontPx, FontStyle, i.IconString, FontPx, DvIconPosition.Left, FontPx / 2).Width).DefaultIfEmpty().Max();
            int w = (int)MathF.Ceiling(textW + 2 * ListPad * s + 2 * bw + (count > n ? MathF.Round(ListGutter * s) : 0));
            ShowDropDown(cell, owner, list, w, n * rh + bw * 2, Util.ToColor(InputFill), win =>
            {
                win.CloseOnEscape = true;   // 그리드는 포커스를 받지 않아 Esc 를 창이 직접 본다(스펙 7.6)
                int si = selected == null ? -1 : list.Items.IndexOf(selected);
                if (si >= 0) { list.SelectedIndex = si; list.ScrollToItem(si); }   // 창에 넣어 크기가 정해진 뒤
                list.ItemClicked += (_, a) => { win.Close(); picked((DvDataGridInputComboItem)a.Item); };
            });
        }

        /// <summary>
        /// 날짜·시간 펼침 창을 연다(셀이 보이게 스크롤한 뒤): <see cref="DateTimeDropDownOpening"/> → Cancel 이 아니면 셀 상자 바로 아래(자리가 모자라면 위)에
        /// 달력·시분초 + [선택][취소]. [선택]·Enter 때만 picked(고른 값), [취소]·Esc·바깥 누름은 아무것도 안 함. 보이는 행이 아니거나 폼에 없으면 아무것도 안 한다.
        /// </summary>
        internal void OpenDateTimeDropDown(DvDataGridCell cell, DateTime value, DvDateTimeMode mode, Action<DateTime> picked)
        {
            if (BeginDropDown(cell, DateTimeDropDownOpening, b => new DvDataGridDateTimeDropDownOpeningEventArgs(cell, b, value, mode, picked)) is not { } owner) return;
            var content = new DateTimeContent { Mode = mode, Value = value };
            ShowPicker(cell, owner, content, () => picked(content.Value));
        }

        /// <summary>
        /// 색 펼침 창을 연다(<see cref="OpenDateTimeDropDown"/> 와 같은 흐름, <see cref="ColorDropDownOpening"/>).
        /// 창은 투명도를 다루지 않으므로 picked 에는 고른 색에 <paramref name="value"/> 의 알파를 붙여 준다(스펙 7.6). 처리기가 Result 로 돌려준 색은 그대로 간다.
        /// </summary>
        internal void OpenColorDropDown(DvDataGridCell cell, Color value, Action<Color> picked)
        {
            if (BeginDropDown(cell, ColorDropDownOpening, b => new DvDataGridColorDropDownOpeningEventArgs(cell, b, value, picked)) is not { } owner) return;
            var content = new ColorContent { Value = new SKColor(value.R, value.G, value.B) };
            ShowPicker(cell, owner, content, () => { var c = content.Value; picked(Color.FromArgb(value.A, c.Red, c.Green, c.Blue)); });
        }

        // 펼침 창 앞 공통: 편집 닫기 → 셀이 보이게 → (보이는 행·핸들·폼 확인) → Opening 이벤트(Bounds = 셀 사각형 화면 좌표).
        // 열어도 되면 owner 폼, Cancel 이거나 처리기가 행을 바꿔 끼웠으면 null
        private Form? BeginDropDown<T>(DvDataGridCell cell, EventHandler<T>? opening, Func<Rectangle, T> args) where T : CancelEventArgs
        {
            ClearInput();
            ScrollIntoView(cell);
            if (!IsLive(cell) || !IsHandleCreated || FindForm() is not { } owner) return null;
            var e = args(RectangleToScreen(Round(CellRect(cell))));
            Raise(opening, e);
            return e.Cancel || !IsLive(cell) ? null : owner;
        }

        // 날짜·색: PickerDropDown(내용 + [선택][취소]). 폭 = max(상자 폭, 내용 크기)
        private void ShowPicker(DvDataGridCell cell, Form owner, PickerContent content, Action picked)
        {
            var drop = new PickerDropDown(content) { Dock = DockStyle.Fill };
            var size = drop.WindowSize(DpiScale);
            ShowDropDown(cell, owner, drop, size.Width, size.Height, Util.ToColor(PickerDropDown.Back), win =>
            {
                win.KeyFilter = drop.ProcessKey;   // 그리드는 포커스를 받지 않아 Enter·Esc 를 창이 직접 본다
                drop.Done += ok => { win.Close(); if (ok) picked(); };
            });
        }

        // 펼침 창 공통(콤보·날짜·색): 셀 상자 바로 아래(자리가 모자라면 위)에 폭 max(상자 폭, width) × height 로 띄우고 작업 영역 안으로 민다(Fit). setup 은 창을 만든 뒤·띄우기 전에 부른다.
        // 열린 동안 InputObject = cell. 조상이 숨으면 닫고, 닫히면 구독을 풀고 바깥 누름이 이 그리드였으면 그 누름을 버린다
        private void ShowDropDown(DvDataGridCell cell, Form owner, Control content, int width, int height, SKColor back, Action<DropDownWindow> setup)
        {
            float s = DpiScale;
            var anchor = RectangleToScreen(Round(BoxRect(CellRect(cell))));
            var work = Screen.FromRectangle(anchor).WorkingArea;
            var r = DropDownWindow.Place(anchor, new Size(Math.Max(anchor.Width, width), height), (int)MathF.Round(2 * s), work);
            if (work.IntersectsWith(anchor)) r = Fit(r, work);   // 셀이 어느 화면에도 없으면(폼이 화면 밖) 밀지 않고 셀에 붙여 둔다
            var win = new DropDownWindow(owner, r, content, back, null);
            setup(win);
            // 조상(패널·폼)이 숨으면 WinForms 는 자식의 OnVisibleChanged 를 부르지 않는다: 열린 동안만 조상들의 VisibleChanged 를 본다
            var chain = new List<Control>();
            for (var p = Parent; p != null; p = p.Parent) chain.Add(p);
            void Hidden(object? sender, EventArgs a) { if (!Visible) win.Close(); }
            foreach (var p in chain) p.VisibleChanged += Hidden;
            win.FormClosed += (_, _) =>
            {
                foreach (var p in chain) p.VisibleChanged -= Hidden;
                // 바깥 누름이 이 그리드면 곧바로 그 WM_xBUTTONDOWN 이 온다. 안 오는 경우(NC 누름 등)에 다음 누름을 버리지 않게, 그 메시지 다음 차례에 푼다
                if (win.ClosedByOutside && win.OutsideTarget == this) { skipPress = true; BeginInvoke(() => skipPress = false); }
                dropDown = null; dropCell = null;
                if (!IsDisposed) Invalidate();
            };
            dropDown = win; dropCell = cell;
            win.Show(owner);
            Invalidate();
        }

        /// <summary>
        /// 창 자리를 작업 영역 안으로 민다(위아래만 고르는 Place 뒤에): 아래·오른쪽으로 넘치면 위·왼쪽으로, 셀을 덮어도 된다.
        /// 작업 영역보다 크면 왼쪽·위에 맞춘다([선택] 줄·[취소] 가 화면 밖으로 나가 터치로 확정할 수 없게 되지 않도록).
        /// </summary>
        internal static Rectangle Fit(Rectangle r, Rectangle work)
        {
            int x = r.Width > work.Width ? work.Left : Math.Clamp(r.X, work.Left, work.Right - r.Width);
            int y = r.Height > work.Height ? work.Top : Math.Clamp(r.Y, work.Top, work.Bottom - r.Height);
            return new Rectangle(x, y, r.Width, r.Height);
        }

        private static Rectangle Round(SKRect r) => Rectangle.FromLTRB((int)MathF.Round(r.Left), (int)MathF.Round(r.Top), (int)MathF.Round(r.Right), (int)MathF.Round(r.Bottom));

        private GridEditor Editor
        {
            get
            {
                if (editor == null) { editor = new GridEditor(this); editor.Key += OnEditorKey; }
                return editor;
            }
        }

        private int dropGen;   // DropInput 마다 증가

        // 필터 칸을 눌렀다: 글자마다 FilterText 갱신 + RefreshRows + 관성 멈춤. 터치 모드면 키보드 창
        private void BeginFilterEdit(DvDataGridColumn column)
        {
            ClearInput();
            if (DvTheme.Current.TouchMode)
            {
                int gen = dropGen;   // 키보드가 떠 있는 동안 SetDataSource·ResetDataSource·Clear 가 오면 쓰지 않는다(편집 취소와 같은 규칙)
                if (InputDialogs.Keyboard.ShowKeyboard(column.HeaderText ?? "", KeyboardMode.Korea, column.FilterText) is { } s && gen == dropGen) SetFilter(column, s);
                return;
            }
            var r = EditorRect(column);
            if (!r.IsEmpty) Editor.Begin(column, r, column.FilterText ?? "", HorizontalAlignment.Left, s => { SetFilter(column, s); return true; }, null, null, live: true);
        }

        private void SetFilter(DvDataGridColumn column, string text)
        {
            column.FilterText = text;
            RefreshRows();
            MovingStop();
        }

        // 확정한 뒤 옮긴다: ↑↓ = 같은 열 위·아래 행, Tab·Ctrl+←→ = 같은 행 다음·이전 입력 셀(IsKeyboardInput). 대상이 없거나 필터 칸이면 닫기만
        private void OnEditorKey(GridKey key)
        {
            if (editor?.Target is not DvDataGridCell from || key == GridKey.Done) { ClearInput(); return; }
            try
            {
                editor.Commit(hide: false);   // 글자 칸은 보인 채 다음 셀로 옮긴다(숨기면 포커스가 폼의 다음 컨트롤로 간다)
                if (IsLive(from)) MoveFrom(from, key);   // 확정 처리기에서 행을 바꿔 끼웠으면 옮기지 않는다
            }
            finally { editor.Hide(); }   // 옮겨 가지 못했거나 처리기가 예외를 냈으면 숨긴다(새 대상이 있으면 아무것도 안 함)
        }

        private void MoveFrom(DvDataGridCell from, GridKey key)
        {
            int i = from.Row.RowIndex;
            DvDataGridCell? to = null;
            if (key is GridKey.Up or GridKey.Down)
            {
                int ci = from.ColumnIndex, step = key == GridKey.Down ? 1 : -1;
                for (int r = i + step; r >= 0 && r < view.Count && to == null; r += step)
                    if (ci >= 0 && ci < view[r].Cells.Count && view[r].Cells[ci].IsKeyboardInput) to = view[r].Cells[ci];
            }
            else
            {
                var cols = Ordered(CurrentModel());
                int step = key == GridKey.Next ? 1 : -1;
                for (int d = cols.IndexOf(from.Column) + step; d >= 0 && d < cols.Count && to == null; d += step)
                {
                    int ci = Columns.IndexOf(cols[d]);
                    if (ci < from.Row.Cells.Count && from.Row.Cells[ci].IsKeyboardInput) to = from.Row.Cells[ci];
                }
            }
            to?.BeginEdit();
        }

        // 셀 전체가 보이게 세로·가로 스크롤(넓으면 왼쪽·위 우선)
        private void ScrollIntoView(DvDataGridCell cell)
        {
            var L = Arrange(); var r = CellRect(cell);
            if (r.IsEmpty) return;
            if (r.Bottom > L.Rows.Bottom) vs.Position += r.Bottom - L.Rows.Bottom;
            if (r.Top < L.Rows.Top) vs.Position -= L.Rows.Top - r.Top;
            if (cell.Column.Fixed) return;
            r = CellRect(cell);
            if (r.Right > L.Rows.Right) hs.Position += r.Right - L.Rows.Right;
            if (r.Left < L.FixedRight) hs.Position -= L.FixedRight - r.Left;
        }

        /// <summary>
        /// 편집기 자리(그리드 클라이언트 좌표, 현재 스크롤 반영): 셀·필터 칸의 글자 칸 너비 × 입력 상자 높이, 고정 경계·행 영역으로 자름.
        /// 행이 세로로 다 보이지 않거나 가로로 안 보이면 빈 사각형.
        /// </summary>
        private SKRect EditorRect(object target)
        {
            var L = Arrange();
            SKRect cell, area;
            if (target is DvDataGridCell c) { cell = IsLive(c) ? CellRect(c) : SKRect.Empty; area = L.Rows; }
            else if (target is DvDataGridColumn col && Columns.Contains(col) && col.UseFilter)
            {
                cell = col.FilterBounds;
                if (!col.Fixed) cell.Offset(-MathF.Round(hs.Position), 0);
                area = L.Header;
            }
            else return SKRect.Empty;
            bool fix = target is DvDataGridCell fc ? fc.Column.Fixed : ((DvDataGridColumn)target).Fixed;
            area = fix ? new SKRect(L.Rows.Left, area.Top, L.FixedRight, area.Bottom) : new SKRect(L.FixedRight, area.Top, L.Rows.Right, area.Bottom);
            if (cell.IsEmpty || cell.Top < area.Top - 1 || cell.Bottom > area.Bottom + 1) return SKRect.Empty;   // 1px: 소수 DPI 에서 스크롤 위치 반올림 오차
            var box = BoxRect(cell); var t = TextRect(cell);
            var r = new SKRect(Math.Max(t.Left, area.Left), box.Top, Math.Min(t.Right, area.Right), box.Bottom);
            return r.Width >= 1 && r.Height >= 1 ? r : SKRect.Empty;
        }

        // 지금 보이는 행의 셀인지(행을 바꿔 끼우기 전 셀이 아닌지)
        internal bool IsLive(DvDataGridCell cell) { int i = cell.Row.RowIndex; return i >= 0 && i < view.Count && view[i] == cell.Row; }

        // 그릴 때: 편집기를 지금 자리·테마 색으로. 대상이 화면에서 벗어났으면(코드로 스크롤·정렬·필터 등) 쓰지 않고 닫는다.
        // 사용자 스크롤은 시작할 때 EndInteraction 이 이미 확정했다. 여기서 확정하면 확정하지 않은 글자를 쓰고 그리는 중에 ValueChanged 를 낸다
        private void PlaceEditor()
        {
            if (editor?.Target is not { } target) return;
            var r = EditorRect(target);
            if (r.IsEmpty) { editor.Cancel(); return; }
            editor.Place(r, Util.ToColor(InputFill), target is DvDataGridCell c ? CellColor(c) : Util.ToColor(TextColor), Family, FontPx, FontStyle);   // 입력 상자 색(DrawInputBox)
        }
    }
}
