using System.Globalization;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    // 배치: 열·머리글·요약은 그릴 때·누를 때마다 계산한다(열 수는 작다). 행 위치만 누적표로 두고 RefreshRows·행 높이 변경 때 다시 만든다
    public partial class DvDataGrid
    {
        #region Layout
        /// <summary>배치 결과(그리드 클라이언트 좌표, 스크롤 전). Rows 는 세로 스크롤 칸을 뺀 행 영역, 열 폭의 합 = Rows 폭(Selector 포함). ScrollWidth = 스크롤되는(고정 아닌) 열 폭의 합.</summary>
        internal readonly record struct GridLayout(SKRect Box, SKRect Header, SKRect Rows, SKRect Summary, SKRect VTrack, SKRect HTrack, float FixedRight, float SelectorWidth, int Levels, bool FilterRow, float ScrollWidth);

        // 그릴 대상: 실제 열·행, 또는 디자이너 견본
        private sealed record Model(List<DvDataGridColumn> Columns, List<DvDataGridColumn> Groups, IReadOnlyList<DvDataGridRow> View, List<DvDataGridSummaryRow> Summary);

        private const float SelectorBox = 20, SelectorPad = 8, Gutter = 10, CellPad = 8, BoxInset = 3;   // 96 DPI 기준 px. Selector 여백 = 셀 여백

        private float[]? tops;   // 보이는 행 위쪽 누적(96 DPI 기준 px, 길이 = 행 수 + 1). null = 다시 만든다

        internal float PxScale => DpiScale;
        internal float TextPx => FontPx;
        internal string Family => Util.ToFontFamily(FontName);

        /// <summary>행 높이가 바뀌었다: 행 위치표를 다시 만든다.</summary>
        internal void RowsChanged() { tops = null; Invalidate(); }

        /// <summary>지금 크기·열·행으로 배치하고 열·묶음의 <see cref="DvDataGridColumn.Bounds"/>·<see cref="DvDataGridColumn.FilterBounds"/> 를 채운다.</summary>
        internal GridLayout Arrange() => Arrange(CurrentModel());

        /// <summary>보이는 순서 viewIndex 행의 위쪽(행 영역 맨 위 기준 px, 스크롤 전). viewIndex = 행 수 이면 전체 높이.</summary>
        internal float RowTop(int viewIndex) => RowTop(Tops(view), viewIndex);

        /// <summary>행 영역 높이와 세로 스크롤 위치로 보이는 행 범위(보이는 순서, 양 끝 포함). 없으면 Last &lt; First.</summary>
        internal (int First, int Last) VisibleRows(SKRect rowsArea, float scroll) => VisibleRows(Tops(view), rowsArea, scroll);

        private Model CurrentModel() => DesignMode && Columns.Count == 0 ? Sample() : new(Columns, ColumnGroups, view, SummaryRows);

        private GridLayout Arrange(Model m)
        {
            float s = DpiScale, bw = MathF.Ceiling(borderWidth * s);
            var box = SKRect.Create(Width, Height);
            var inner = new SKRect(bw, bw, Math.Max(bw, Width - bw), Math.Max(bw, Height - bw));

            int levels = 1 + m.Columns.Select(c => Depth(m, c)).DefaultIfEmpty(0).Max();
            bool filter = m.Columns.Any(c => c.UseFilter);
            float ch = Px(columnHeight), headH = ch * (levels + (filter ? 1 : 0)), sumH = m.Summary.Count * Px(rowHeight);
            float sel = selectionMode == DvDataGridSelectionMode.Selector ? Px(SelectorBox + SelectorPad * 2) : 0, gut = Px(Gutter);
            var cols = Ordered(m);
            var sizes = cols.Select(c => PxSize(c.Size, s)).ToArray();
            float content = RowTop(Tops(m.View), m.View.Count);
            bool canV = scrollMode != DvScrollMode.Horizontal, canH = scrollMode != DvScrollMode.Vertical;
            int nFixed = cols.Count(c => c.Fixed);
            float rowsTop = Math.Min(inner.Bottom, inner.Top + headH);

            // 세로 칸이 생기면 열이 좁아지고 가로 칸이 생기면 행 영역이 낮아진다. 둘 다 켜지기만 하므로 세 번 안에 정해진다.
            // 넘침 판단은 RowScroll.Max > 0 과 같은 식(내용 크기 > floor(아래) − ceil(위))을 쓴다: 칸이 보이는 것 ⇔ 그 막대가 스크롤된다
            float x0 = inner.Left + sel, fixedRight = x0, scrollW = 0;
            bool v = false, h = false;
            SKRect[] rts = [];
            for (int pass = 0; pass < 3; pass++)
            {
                float avail = Math.Max(0, inner.Right - (v ? gut : 0) - x0);
                rts = Util.Columns(new SKRect(x0, 0, x0 + avail, 0), sizes);
                fixedRight = nFixed > 0 && rts.Length >= nFixed ? rts[nFixed - 1].Right : x0;
                scrollW = rts.Length > nFixed ? rts[^1].Right - fixedRight : 0;
                bool nh = canH && scrollW > MathF.Floor(Math.Max(inner.Left, inner.Right - (v ? gut : 0))) - MathF.Ceiling(fixedRight);
                float bottom = Math.Max(rowsTop, inner.Bottom - (nh ? gut : 0) - sumH);
                bool nv = canV && content > MathF.Floor(bottom) - MathF.Ceiling(rowsTop);
                if (nv == v && nh == h) break;
                v = nv; h = nh;
            }

            float top = inner.Top;
            float sumTop = Math.Max(rowsTop, inner.Bottom - (h ? gut : 0) - sumH);
            var header = new SKRect(inner.Left, top, inner.Right, rowsTop);
            var rows = new SKRect(inner.Left, rowsTop, Math.Max(inner.Left, inner.Right - (v ? gut : 0)), sumTop);
            var summary = new SKRect(inner.Left, sumTop, inner.Right, sumTop + sumH);

            for (int i = 0; i < cols.Count; i++)
            {
                var c = cols[i]; var r = rts[i];
                c.Bounds = new SKRect(r.Left, top + Depth(m, c) * ch, r.Right, top + levels * ch);   // 묶음 없는 열은 아래로 늘어나 빈 단을 채운다
                c.FilterBounds = c.UseFilter ? new SKRect(r.Left, top + levels * ch, r.Right, top + headH) : SKRect.Empty;
            }
            foreach (var g in m.Groups)
            {
                var kids = cols.Where(c => Ancestors(m, c).Contains(g)).ToList();
                if (kids.Count == 0) { g.Bounds = SKRect.Empty; continue; }   // 자식 없는 묶음은 그리지 않는다
                float gt = top + Depth(m, g) * ch;
                g.Bounds = new SKRect(kids.Min(k => k.Bounds.Left), gt, kids.Max(k => k.Bounds.Right), gt + ch);
            }

            var vTrack = v ? new SKRect(rows.Right, rows.Top, inner.Right, rows.Bottom) : SKRect.Empty;
            var hTrack = h ? new SKRect(fixedRight, inner.Bottom - gut, rows.Right, inner.Bottom) : SKRect.Empty;   // 스크롤되는 열 아래만
            return new GridLayout(box, header, rows, summary, vTrack, hTrack, fixedRight, sel, levels, filter, scrollW);
        }

        // 표시 순서: 고정 열을 (목록 순서대로) 왼쪽에 모은 뒤 나머지
        private static List<DvDataGridColumn> Ordered(Model m) => [.. m.Columns.Where(c => c.Fixed), .. m.Columns.Where(c => !c.Fixed)];

        // 묶음 사슬(가까운 묶음부터). 이름이 돌고 돌아도 묶음 수 이상은 따라가지 않는다
        private static List<DvDataGridColumn> Ancestors(Model m, DvDataGridColumn c)
        {
            var list = new List<DvDataGridColumn>();
            for (var name = c.GroupName; name != null && list.Count < m.Groups.Count;)
            {
                var g = m.Groups.FirstOrDefault(x => x != c && x.Name == name);
                if (g == null || list.Contains(g)) break;
                list.Add(g);
                name = g.GroupName;
            }
            return list;
        }

        private static int Depth(Model m, DvDataGridColumn c) => Ancestors(m, c).Count;

        private float Px(float v) => Math.Max(1, MathF.Round(v * DpiScale));

        // 폭 문자열의 px 를 DPI 배율만큼(%·* 는 그대로)
        private static string PxSize(string size, float s)
        {
            var t = size.Trim();
            return s != 1 && t.EndsWith("px", StringComparison.OrdinalIgnoreCase) && float.TryParse(t[..^2].Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v)
                ? (v * s).ToString(CultureInfo.InvariantCulture) + "px" : size;
        }
        #endregion

        #region Row position
        private float[] Tops(IReadOnlyList<DvDataGridRow> v)
        {
            if (ReferenceEquals(v, view) && tops != null) return tops;
            var a = new float[v.Count + 1];
            for (int i = 0; i < v.Count; i++) a[i + 1] = a[i] + v[i].RowHeight;
            if (ReferenceEquals(v, view)) tops = a;
            return a;
        }

        // 정수 픽셀(이웃 행이 같은 누적값에서 반올림하므로 틈·겹침이 없다)
        private float RowTop(float[] t, int i) => MathF.Round(t[i] * DpiScale);

        private (int First, int Last) VisibleRows(float[] t, SKRect area, float scroll)
        {
            int n = t.Length - 1, lo = 0, hi = n;
            while (lo < hi) { int mid = (lo + hi) / 2; if (RowTop(t, mid + 1) > scroll) hi = mid; else lo = mid + 1; }   // 아래끝이 스크롤 위치보다 아래인 첫 행
            int first = lo;
            lo = first; hi = n;
            while (lo < hi) { int mid = (lo + hi) / 2; if (RowTop(t, mid) >= scroll + area.Height) hi = mid; else lo = mid + 1; }   // 위끝이 영역 아래 이상인 첫 행
            return (first, lo - 1);
        }
        #endregion

        #region Designer sample
        // 디자이너 견본(열 3개·행 3개·요약 1행): 색·높이·선택 방식이 보이게. 실제 Columns 는 건드리지 않는다.
        // 매번 새로 만든다(속성 변화가 바로 보이고, 그리는 중에 Invalidate 를 부르는 setter 는 쓰지 않는다)
        private Model Sample()
        {
            var cols = new List<DvDataGridColumn>
            {
                new DvDataGridLabelColumn { Name = nameof(SampleItem.Name), HeaderText = "Name" },
                new DvDataGridInputNumberColumn<int> { Name = nameof(SampleItem.Value), HeaderText = "Value" },
                new DvDataGridLampColumn { Name = nameof(SampleItem.State), HeaderText = "State", Size = "0.6*" },
            };
            foreach (var c in cols) c.Info = typeof(SampleItem).GetProperty(c.Name!);
            var rows = new List<DvDataGridRow>();
            for (int i = 0; i < 3; i++)
            {
                var r = new DvDataGridRow(this, new SampleItem { Name = $"Item {i + 1}", Value = (i + 1) * 10, State = i != 1 }) { RowIndex = i };
                foreach (var c in cols) r.AddCell((DvDataGridCell)Activator.CreateInstance(c.CellType!, this, r, c)!);
                rows.Add(r);
            }
            var sum = new DvDataGridSummaryRow();
            var total = new DvDataGridSumSummaryCell { ColumnIndex = 1 };
            sum.Cells.AddRange([new DvDataGridLabelSummaryCell { ColumnIndex = 0, Text = "Total" }, total]);
            total.Calculate(rows);
            return new(cols, [], rows, [sum]);
        }

        private sealed class SampleItem
        {
            public string Name { get; set; } = "";
            public int Value { get; set; }
            public bool State { get; set; }
        }
        #endregion
    }
}
