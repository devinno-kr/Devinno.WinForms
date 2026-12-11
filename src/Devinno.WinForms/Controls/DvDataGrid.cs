using System.ComponentModel;
using System.Reflection;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Utils;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 표: 원본 목록(<see cref="SetDataSource{T}"/>)의 항목을 행, <see cref="Columns"/> 를 열로 보이는 표.
    /// 값은 원본 속성에서 읽고(<see cref="DvDataGridColumn.Name"/>), 정렬·필터·요약은 <see cref="RefreshRows"/> 때 계산한다.
    /// </summary>
    /// <remarks>
    /// 이벤트(<see cref="ValueChanged"/> 등)는 UI 스레드에서만 내며, <see cref="SetDataSource{T}"/>·<see cref="ResetDataSource"/>·<see cref="Clear"/> 진행 중에는 내지 않는다.
    /// </remarks>
    [ToolboxItem(true), DefaultEvent(nameof(SelectedChanged))]
    public partial class DvDataGrid : DvControl
    {
        #region Properties
        /// <summary>표 바탕 색(색 문자열). 행이 없는 곳도 칠한다.</summary>
        [Category("Appearance"), Description("표 바탕 색"), DefaultValue("surface")]
        public string? BoxColor { get => boxColor; set => SetColor(ref boxColor, value); }

        /// <summary>행 바탕 색(색 문자열). 비우면 칠하지 않는다(<see cref="BoxColor"/> 그대로).</summary>
        [Category("Appearance"), Description("행 바탕 색(비우면 칠하지 않음)"), DefaultValue(null)]
        public string? RowColor { get => rowColor; set => SetColor(ref rowColor, value); }

        /// <summary>짝수 번째 행(보이는 순서로 2·4·6…) 바탕 색(색 문자열). 비우면 <see cref="RowColor"/> 를 쓴다. 정렬·필터 뒤에도 번갈아 칠한다.</summary>
        [Category("Appearance"), Description("짝수 번째 행 바탕 색(비우면 RowColor)"), DefaultValue(null)]
        public string? AlternateRowColor { get => alternateRowColor; set => SetColor(ref alternateRowColor, value); }

        /// <summary>고른 행 색(색 문자열).</summary>
        [Category("Appearance"), Description("고른 행 색"), DefaultValue("surface.ev7")]
        public string? SelectedRowColor { get => selectedRowColor; set => SetColor(ref selectedRowColor, value); }

        /// <summary>머리글 바탕 색(색 문자열). 비우면 칠하지 않는다.</summary>
        [Category("Appearance"), Description("머리글 바탕 색(비우면 칠하지 않음)"), DefaultValue(null)]
        public string? ColumnColor { get => columnColor; set => SetColor(ref columnColor, value); }

        /// <summary>머리글 글자 색(색 문자열). 열의 <see cref="DvDataGridColumn.TextColor"/> 가 우선.</summary>
        [Category("Appearance"), Description("머리글 글자 색"), DefaultValue("text")]
        public string? ColumnTextColor { get => columnTextColor; set => SetColor(ref columnTextColor, value); }

        /// <summary>요약 행 바탕 색(색 문자열).</summary>
        [Category("Appearance"), Description("요약 행 바탕 색"), DefaultValue("surface.ev6")]
        public string? SummaryRowColor { get => summaryRowColor; set => SetColor(ref summaryRowColor, value); }

        /// <summary>바깥 테두리 색(색 문자열).</summary>
        [Category("Appearance"), Description("바깥 테두리 색"), DefaultValue("border.op5")]
        public string? BorderColor { get => borderColor; set => SetColor(ref borderColor, value); }

        /// <summary>바깥 테두리 두께(px, 96 DPI 기준). 0 이면 테두리 없음.</summary>
        /// <exception cref="ArgumentOutOfRangeException">음수이거나 유한하지 않을 때.</exception>
        [Category("Appearance"), Description("바깥 테두리 두께"), DefaultValue(1F)]
        public float BorderWidth
        {
            get => borderWidth;
            set { if (!(value >= 0) || !float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "0 이상의 유한한 값이어야 합니다."); if (borderWidth != value) { borderWidth = value; Invalidate(); } }
        }

        /// <summary>선 색(색 문자열): 행 사이·고정 열 경계·요약 위.</summary>
        [Category("Appearance"), Description("선 색(행 사이·고정 열 경계·요약 위)"), DefaultValue("divider")]
        public string? LineColor { get => lineColor; set => SetColor(ref lineColor, value); }

        /// <summary>머리글 아래·묶음 선 색(색 문자열). 비우면 <see cref="LineColor"/>.</summary>
        [Category("Appearance"), Description("머리글 아래 선 색(비우면 선 색)"), DefaultValue(null)]
        public string? ColumnLineColor { get => columnLineColor; set => SetColor(ref columnLineColor, value); }

        /// <summary>스크롤 막대 썸 색(색 문자열). 비우면 기본.</summary>
        [Category("Appearance"), Description("스크롤 막대 색(비우면 기본)"), DefaultValue(null)]
        public string? ScrollBarColor { get => scrollBarColor; set => SetColor(ref scrollBarColor, value); }

        /// <summary>새 행의 기본 높이이자 요약 행 높이(px, 96 DPI 기준).</summary>
        /// <remarks>이미 있는 행은 제 <see cref="DvDataGridRow.RowHeight"/> 를 유지한다. 바꾼 값은 그 뒤 <see cref="SetDataSource{T}"/>·<see cref="ResetDataSource"/> 로 만드는 행부터 쓴다.</remarks>
        /// <exception cref="ArgumentOutOfRangeException">0 이하이거나 유한하지 않을 때.</exception>
        [Category("Appearance"), Description("행 높이"), DefaultValue(36F)]
        public float RowHeight
        {
            get => rowHeight;
            set { CheckPositive(value); if (rowHeight != value) { rowHeight = value; Invalidate(); } }
        }

        /// <summary>머리글 한 단 높이(px, 96 DPI 기준).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하이거나 유한하지 않을 때.</exception>
        [Category("Appearance"), Description("머리글 높이"), DefaultValue(34F)]
        public float ColumnHeight
        {
            get => columnHeight;
            set { CheckPositive(value); if (columnHeight != value) { columnHeight = value; Invalidate(); } }
        }

        /// <summary>스크롤 방향.</summary>
        [Category("Behavior"), Description("스크롤 방향"), DefaultValue(DvScrollMode.Vertical)]
        public DvScrollMode ScrollMode
        {
            get => scrollMode;
            set { if (scrollMode != value) { scrollMode = value; Invalidate(); } }
        }

        /// <summary>행을 고르는 방식.</summary>
        [Category("Behavior"), Description("행을 고르는 방식"), DefaultValue(DvDataGridSelectionMode.Single)]
        public DvDataGridSelectionMode SelectionMode
        {
            get => selectionMode;
            set { if (selectionMode != value) { selectionMode = value; Invalidate(); } }
        }

        /// <summary>길게 누르기 시간(ms). 0 이면 쓰지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Behavior"), Description("길게 누르기 시간(ms, 0 이면 안 씀)"), DefaultValue(0)]
        public int LongClickTime
        {
            get => longClickTime;
            set { ArgumentOutOfRangeException.ThrowIfNegative(value); longClickTime = value; }
        }

        /// <summary>세로 스크롤 위치(px, 맨 위 = 0). 0 ~ 넘친 길이로 맞춰지고, 세로로 스크롤하지 않는 <see cref="ScrollMode"/> 면 0. 넣으면 관성은 멈춘다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float VScrollPosition { get => vs.Position; set => vs.Position = value; }

        /// <summary>가로 스크롤 위치(px, 맨 왼쪽 = 0). 0 ~ 넘친 길이로 맞춰지고, 가로로 스크롤하지 않는 <see cref="ScrollMode"/> 면 0. 넣으면 관성은 멈춘다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float HScrollPosition { get => hs.Position; set => hs.Position = value; }

        /// <summary>열. 코드에서 넣는다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public List<DvDataGridColumn> Columns { get; } = [];

        /// <summary>열 묶음 머리글(보통 <see cref="DvDataGridLabelColumn"/>). 열의 <see cref="DvDataGridColumn.GroupName"/> 이 묶음의 <see cref="DvDataGridColumn.Name"/> 을 가리킨다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public List<DvDataGridColumn> ColumnGroups { get; } = [];

        /// <summary>요약 행(표 아래에 이 순서로).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public List<DvDataGridSummaryRow> SummaryRows { get; } = [];

        /// <summary>모든 행(원본 순서).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<DvDataGridRow> Rows => rows;

        /// <summary>보이는 행(정렬·필터 뒤 순서). <see cref="RefreshRows"/> 때 정해진다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<DvDataGridRow> ViewRows => view;

        /// <summary>지금 편집·펼침 중인 셀 또는 필터 중인 열. 없으면 null.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object? InputObject => editor?.Target ?? dropCell;

        /// <inheritdoc/>
        protected override Size DefaultSize => new(400, 250);
        #endregion

        #region Event
        /// <summary>고른 행이 사용자 조작으로 바뀌었을 때.</summary>
        public event EventHandler? SelectedChanged;

        /// <summary>정렬이 사용자 조작으로 바뀌었을 때.</summary>
        public event EventHandler? SortChanged;

        /// <summary>열 머리글을 눌렀을 때.</summary>
        public event EventHandler<DvDataGridColumnMouseEventArgs>? ColumnMouseClick;

        /// <summary>셀을 눌렀을 때.</summary>
        public event EventHandler<DvDataGridCellMouseEventArgs>? CellMouseDown;

        /// <summary>셀에서 뗐을 때.</summary>
        public event EventHandler<DvDataGridCellMouseEventArgs>? CellMouseUp;

        /// <summary>셀을 눌렀다 같은 셀에서 뗐을 때.</summary>
        public event EventHandler<DvDataGridCellMouseEventArgs>? CellMouseClick;

        /// <summary>셀을 더블클릭했을 때.</summary>
        public event EventHandler<DvDataGridCellMouseEventArgs>? CellMouseDoubleClick;

        /// <summary>셀을 <see cref="LongClickTime"/> 동안 눌렀을 때.</summary>
        public event EventHandler<DvDataGridCellMouseEventArgs>? CellMouseLongClick;

        /// <summary>단추 셀을 눌렀을 때.</summary>
        public event EventHandler<DvDataGridCellEventArgs>? CellButtonClick;

        /// <summary>사용자 조작으로 셀 값이 바뀌었을 때(코드로 <see cref="DvDataGridCell.Value"/> 를 바꾼 것은 제외).</summary>
        public event EventHandler<DvDataGridValueChangedEventArgs>? ValueChanged;

        /// <summary>콤보 펼침 창이 열리기 직전.</summary>
        public event EventHandler<DvDataGridComboDropDownOpeningEventArgs>? ComboDropDownOpening;

        /// <summary>날짜·시간 펼침 창이 열리기 직전.</summary>
        public event EventHandler<DvDataGridDateTimeDropDownOpeningEventArgs>? DateTimeDropDownOpening;

        /// <summary>색 펼침 창이 열리기 직전.</summary>
        public event EventHandler<DvDataGridColorDropDownOpeningEventArgs>? ColorDropDownOpening;
        #endregion

        #region Member Variables
        private string? boxColor = "surface", rowColor, alternateRowColor, selectedRowColor = "surface.ev7", columnColor, columnTextColor = "text", summaryRowColor = "surface.ev6";
        private string? borderColor = "border.op5", lineColor = "divider", columnLineColor, scrollBarColor;
        private float borderWidth = 1, rowHeight = 36, columnHeight = 34;
        private int longClickTime;
        private DvScrollMode scrollMode = DvScrollMode.Vertical;
        private DvDataGridSelectionMode selectionMode = DvDataGridSelectionMode.Single;
        private readonly List<DvDataGridRow> rows = [], view = [];
        private Action? rebind;   // 마지막 원본으로 다시 연결(ResetDataSource)

        /// <summary>SetDataSource·ResetDataSource·Clear 진행 중(이벤트를 내지 않는다).</summary>
        internal bool Quiet { get; private set; }
        #endregion

        #region Method
        /// <summary>
        /// 원본 목록을 연결한다: 이전 행을 버리고 항목마다 행·셀을 새로 만든 뒤 <see cref="RefreshRows"/>. 목록 참조를 저장해 둔다(<see cref="ResetDataSource"/>).
        /// 열의 정렬·필터와 스크롤 위치는 유지하고, 행의 선택·Tag·RowHeight 와 셀별 설정은 잃는다. 이벤트는 내지 않는다.
        /// </summary>
        /// <typeparam name="T">항목 형식. 열의 <see cref="DvDataGridColumn.Name"/> 이 이 형식의 공개 속성이어야 한다(단추 열 제외).</typeparam>
        /// <param name="values">원본. null 이면 행 0개. null 항목은 건너뛴다.</param>
        /// <exception cref="ArgumentException">
        /// T 에 없는 열 이름이 있을 때(빠진 이름을 모두 알린다), 내장 셀을 다른 종류 열의 CellType 으로 넣었을 때,
        /// 입력 열(글자·숫자·ON/OFF·체크·날짜·색)의 값 형식과 속성 형식이 다를 때, 콤보 열 Items 의 Value 를 속성에 넣을 수 없을 때(셀별 Items 는 검사하지 않고 고를 때 쓰지 않는다).
        /// 이때 아무것도 바꾸지 않는다.
        /// </exception>
        public void SetDataSource<T>(IEnumerable<T>? values)
        {
            var infos = new Dictionary<DvDataGridColumn, PropertyInfo?>();
            var missing = new List<string>();
            foreach (var c in Columns)
            {
                if (c is DvDataGridButtonColumn || c.Name == null) { infos[c] = null; continue; }
                PropertyInfo? p = null;   // new 로 가린 같은 이름 속성은 가장 아래(파생) 형식 것
                for (var t = typeof(T); t != null && p == null; t = t.BaseType) p = t.GetProperty(c.Name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                if (p == null) missing.Add(c.Name); else infos[c] = p;
            }
            if (missing.Count > 0) throw new ArgumentException($"데이터 형식 {typeof(T).Name} 에 없는 열 이름: {string.Join(", ", missing.Distinct())}", nameof(values));
            var bad = Columns.Select(c => Mismatch(c, infos[c], typeof(T))).OfType<string>().ToList();
            if (bad.Count > 0) throw new ArgumentException(string.Join(" / ", bad), nameof(values));

            bool quiet = Quiet;
            Quiet = true;
            try
            {
                rebind = () => SetDataSource(values);
                AttachColumns();
                foreach (var (c, p) in infos) c.Info = p;
                rows.Clear();
                if (values != null)
                    foreach (var v in values)
                    {
                        if (v == null) continue;
                        var r = new DvDataGridRow(this, v);
                        foreach (var c in Columns)
                        {
                            var t = c.CellType ?? throw new InvalidOperationException($"열 {c} 의 CellType 이 없습니다.");
                            r.AddCell((DvDataGridCell)Activator.CreateInstance(t, this, r, c)!);
                        }
                        rows.Add(r);
                    }
                DropInput();
                foreach (var s in SummaryRows.OfType<DvDataGridAutoSummaryRow>()) s.Rebuild(this);
                RefreshRows();
            }
            finally { Quiet = quiet; }
        }

        // 내장 셀 → 그 셀이 쓰는 열 종류(셀이 열 속성을 읽으려고 캐스트한다). 라벨 셀은 어느 열에나 쓸 수 있어 뺀다
        private static readonly Dictionary<Type, Type> CellHome = new()
        {
            [typeof(DvDataGridNumberCell<>)] = typeof(DvDataGridNumberColumn<>), [typeof(DvDataGridButtonCell)] = typeof(DvDataGridButtonColumn),
            [typeof(DvDataGridLampCell)] = typeof(DvDataGridLampColumn), [typeof(DvDataGridImageCell)] = typeof(DvDataGridImageColumn),
            [typeof(DvDataGridCheckBoxCell)] = typeof(DvDataGridCheckBoxColumn), [typeof(DvDataGridInputTextCell)] = typeof(DvDataGridInputTextColumn),
            [typeof(DvDataGridInputNumberCell<>)] = typeof(DvDataGridInputNumberColumn<>), [typeof(DvDataGridInputBoolCell)] = typeof(DvDataGridInputBoolColumn),
            [typeof(DvDataGridInputTimeCell)] = typeof(DvDataGridInputTimeColumn), [typeof(DvDataGridInputColorCell)] = typeof(DvDataGridInputColorColumn),
            [typeof(DvDataGridInputComboCell)] = typeof(DvDataGridInputComboColumn),
        };

        // 연결할 수 없는 열이면 그 까닭, 아니면 null
        private static string? Mismatch(DvDataGridColumn c, PropertyInfo? p, Type source)
        {
            for (var t = c.CellType; t != null && t != typeof(DvDataGridCell); t = t.BaseType)
            {
                if (!CellHome.TryGetValue(t.IsGenericType ? t.GetGenericTypeDefinition() : t, out var home)) continue;
                if (home.IsGenericTypeDefinition) home = home.MakeGenericType(t.GetGenericArguments());
                if (!home.IsInstanceOfType(c)) return $"열 {c} 의 셀 {c.CellType!.Name} 은 {home.Name} 열에만 쓸 수 있습니다";
                // 콤보: 열 Items 의 Value 형식을 본다(셀별 Items 는 연결 뒤에 넣으므로 Write 가 막는다)
                if (t == typeof(DvDataGridInputComboCell) && p != null && ((DvDataGridInputComboColumn)c).Items.FirstOrDefault(i => i?.Value != null && !p.PropertyType.IsInstanceOfType(i.Value)) is { } it)
                    return $"콤보 열 {c} 의 항목 값({it.Value!.GetType().Name}) 을 속성 {source.Name}.{p.Name}({p.PropertyType.Name}) 에 넣을 수 없습니다";
                // 입력 셀이 쓰는 값 형식
                Type? want = t.IsGenericType && t.GetGenericTypeDefinition() == typeof(DvDataGridInputNumberCell<>) ? t.GetGenericArguments()[0]
                    : t == typeof(DvDataGridInputTextCell) ? typeof(string)
                    : t == typeof(DvDataGridInputBoolCell) || t == typeof(DvDataGridCheckBoxCell) ? typeof(bool)
                    : t == typeof(DvDataGridInputTimeCell) ? typeof(DateTime)
                    : t == typeof(DvDataGridInputColorCell) ? typeof(Color) : null;
                if (want != null && p != null && !p.PropertyType.IsAssignableFrom(want))   // T? 와 object 같은 더 넓은 형식은 받는다
                    return $"열 {c} 은 {want.Name} 값 열인데 속성 {source.Name}.{p.Name} 의 형식은 {p.PropertyType.Name} 입니다";
                return null;
            }
            return null;
        }

        /// <summary>
        /// 마지막 <see cref="SetDataSource{T}"/> 의 원본 참조로 다시 연결한다(List 면 추가·삭제가 반영된다). 스크롤 위치는 유지한다. 연결한 적이 없으면 아무것도 안 한다.
        /// 누르고 있던 행·셀과 올린 행·셀은 같은 원본(참조)의 새 행으로 이어 간다(그 원본이 사라졌으면 버린다). 편집·펼침 창은 쓰지 않고 닫는다.
        /// </summary>
        public void ResetDataSource()
        {
            if (rebind == null) return;
            var keep = KeepInput();
            rebind();
            Reattach(keep);
        }

        /// <summary>
        /// 정렬(켠 순서, 안정, null 최소, 비교 못 하는 값은 글자 비교) → 필터(UseFilter 열 AND) → 보이는 순서 → 요약 계산을 다시 한다.
        /// 원본 값을 코드로 바꾼 뒤 정렬·필터·요약에 반영하려면 부른다.
        /// </summary>
        public void RefreshRows()
        {
            AttachColumns();
            IEnumerable<DvDataGridRow> q = rows;

            IOrderedEnumerable<DvDataGridRow>? sorted = null;
            foreach (var c in Columns.Where(c => c.SortState != DvDataGridColumnSortState.None).OrderBy(c => c.SortOrder))
            {
                int i = Columns.IndexOf(c);
                if (!HasCell(i)) continue;   // 연결 뒤에 넣은 열은 다시 연결할 때까지 셀이 없다
                Func<DvDataGridRow, object?> key = r => r.Cells[i].Value;
                bool desc = c.SortState == DvDataGridColumnSortState.Desc;
                sorted = sorted == null
                    ? (desc ? rows.OrderByDescending(key, ValueComparer) : rows.OrderBy(key, ValueComparer))
                    : (desc ? sorted.ThenByDescending(key, ValueComparer) : sorted.ThenBy(key, ValueComparer));
            }
            if (sorted != null) q = sorted;

            foreach (var c in Columns.Where(c => c.UseFilter && !string.IsNullOrWhiteSpace(c.FilterText)))
            {
                int i = Columns.IndexOf(c);
                if (!HasCell(i)) continue;
                var f = c.FilterText!;
                q = q.Where(r => (r.Cells[i].DisplayText ?? r.Cells[i].Value?.ToString() ?? "").Contains(f, StringComparison.CurrentCultureIgnoreCase));
            }

            var list = q.ToList();
            foreach (var r in rows) r.RowIndex = -1;
            for (int i = 0; i < list.Count; i++) list[i].RowIndex = i;
            view.Clear();
            view.AddRange(list);
            tops = null;
            vs.Clamp(); hs.Clamp();   // 행이 줄었으면 스크롤 위치를 새 범위 안으로

            for (int i = 0; i < SummaryRows.Count; i++)
            {
                var s = SummaryRows[i];
                s.Grid = this;
                s.RowIndex = i;
                foreach (var c in s.Cells) c.Row = s;
                s.Calculate();
            }
            Invalidate();
        }

        /// <summary>열·열 묶음·요약 행·행을 모두 비운다. 스크롤 위치는 0. <see cref="SelectionMode"/>·<see cref="ScrollMode"/> 같은 설정은 그대로. 이벤트는 내지 않는다.</summary>
        public void Clear()
        {
            bool quiet = Quiet;
            Quiet = true;
            try
            {
                foreach (var c in Columns.Concat(ColumnGroups)) c.Grid = null;
                foreach (var s in SummaryRows) { s.Grid = null; foreach (var c in s.Cells) c.Row = null; }
                Columns.Clear();
                ColumnGroups.Clear();
                SummaryRows.Clear();
                rows.Clear();
                view.Clear();
                tops = null;
                rebind = null;
                anchor = null;
                DropInput();
                vs.Position = 0; hs.Position = 0;
                Invalidate();
            }
            finally { Quiet = quiet; }
        }
        #endregion

        #region Internal
        private bool HasCell(int column) => rows.Count == 0 || column < rows[0].Cells.Count;

        internal static void CheckPositive(float value)
        {
            if (!(value > 0) || !float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "0 보다 큰 유한한 값이어야 합니다.");
        }

        // 열·묶음에 그리드를 알리고 정렬 순서를 정리한다(열을 넣은 뒤 처음 연결·갱신할 때)
        private void AttachColumns()
        {
            foreach (var c in Columns.Concat(ColumnGroups)) c.Grid = this;
            NormalizeSortOrders();
        }

        // 켠 열을 SortOrder 순(0 = 방금 켠 것은 맨 뒤, 같으면 열 순서)으로 1..n 다시 매기고 꺼진 열은 0
        internal void NormalizeSortOrders()
        {
            int n = 0;
            foreach (var c in Columns.Where(c => c.SortState != DvDataGridColumnSortState.None).OrderBy(c => c.SortOrder == 0 ? int.MaxValue : c.SortOrder)) c.SortOrder = ++n;
            foreach (var c in Columns.Where(c => c.SortState == DvDataGridColumnSortState.None)) c.SortOrder = 0;
        }

        internal void RaiseValueChanged(DvDataGridCell cell, object? oldValue, object? newValue)
        {
            if (Quiet || Equals(oldValue, newValue)) return;
            foreach (var s in SummaryRows) s.Calculate();   // 편집으로 값이 바뀐 뒤 요약 다시 계산(스펙 6.3)
            Invalidate();
            ValueChanged?.Invoke(this, new DvDataGridValueChangedEventArgs(cell, oldValue, newValue));
        }

        // 둘 다 null → 0, null 최소, 같은 형식 IComparable → CompareTo, 아니면 글자(서수) 비교
        private static readonly Comparer<object?> ValueComparer = Comparer<object?>.Create((a, b) =>
        {
            if (a == null) return b == null ? 0 : -1;
            if (b == null) return 1;
            if (a.GetType() == b.GetType() && a is IComparable c) return c.CompareTo(b);
            return string.CompareOrdinal(a.ToString(), b.ToString());
        });

        private void SetColor(ref string? field, string? value)
        {
            value = Util.Normalize(value);
            if (field != value) { field = value; Invalidate(); }
        }
        #endregion
    }
}
