using System.ComponentModel;
using System.Globalization;
using Devinno.WinForms.Controls;
using SkiaSharp;

namespace Devinno.WinForms.Datas
{
    /// <summary>표(<see cref="DvDataGrid"/>)의 행 하나. 원본 항목 하나와 그 열마다의 셀을 가진다. 그리드가 만든다.</summary>
    public sealed class DvDataGridRow
    {
        private readonly List<DvDataGridCell> cells = [];
        private float rowHeight;

        /// <summary>열마다의 셀(<see cref="DvDataGrid.Columns"/> 순서).</summary>
        public IReadOnlyList<DvDataGridCell> Cells => cells;

        /// <summary>원본 항목.</summary>
        public object Source { get; }

        /// <summary>사용자 데이터(코드에서 넣는다).</summary>
        public object? Tag { get; set; }

        /// <summary>고른 행인지. 코드로 바꿔도 이벤트는 없다.</summary>
        public bool Selected
        {
            get;
            set { if (field != value) { field = value; Grid.Invalidate(); } }
        }

        /// <summary>이 행의 높이(px, 96 DPI 기준). 처음에는 <see cref="DvDataGrid.RowHeight"/>. 바꾸면 위치를 다시 계산한다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하이거나 유한하지 않을 때.</exception>
        public float RowHeight
        {
            get => rowHeight;
            set { DvDataGrid.CheckPositive(value); if (rowHeight != value) { rowHeight = value; Grid.RowsChanged(); } }
        }

        /// <summary>보이는 순서(정렬·필터 뒤). 필터로 숨었으면 -1.</summary>
        public int RowIndex { get; internal set; } = -1;

        /// <summary>행 사각형(그리드 클라이언트 좌표, 현재 스크롤 반영). 그릴 때 채운다.</summary>
        public SKRect Bounds { get; internal set; }

        /// <summary>속한 그리드.</summary>
        public DvDataGrid Grid { get; }

        internal DvDataGridRow(DvDataGrid grid, object source)
        {
            Grid = grid;
            Source = source;
            rowHeight = grid.RowHeight;
        }

        internal void AddCell(DvDataGridCell cell) => cells.Add(cell);
    }

    /// <summary>
    /// 표 아래에 붙는 요약 행. <see cref="Cells"/> 에 요약 셀을 넣어 쓴다(덮이는 자리에 자리표시 셀은 필요 없다).
    /// 계산은 <see cref="DvDataGrid.RefreshRows"/> 끝에 한다(보이는 행 기준).
    /// </summary>
    public class DvDataGridSummaryRow
    {
        /// <summary>요약 셀.</summary>
        [Category("Behavior"), Description("요약 셀"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvDataGridSummaryCell> Cells { get; } = [];

        /// <summary>사용자 데이터(코드에서 넣는다).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object? Tag { get; set; }

        /// <summary>요약 행 가운데 몇 번째인지(<see cref="DvDataGrid.SummaryRows"/> 순서). 그리드에 넣기 전에는 -1.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int RowIndex { get; internal set; } = -1;

        /// <summary>속한 그리드. 데이터를 연결(또는 RefreshRows)하면 채워진다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DvDataGrid? Grid { get; internal set; }

        /// <summary>행 사각형(그리드 클라이언트 좌표). 그릴 때 채운다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public SKRect Bounds { get; internal set; }

        /// <summary>셀마다 보이는 행(<see cref="DvDataGrid.ViewRows"/>)으로 다시 계산한다.</summary>
        public virtual void Calculate()
        {
            IReadOnlyList<DvDataGridRow> rows = Grid?.ViewRows ?? [];
            foreach (var c in Cells) c.Calculate(rows);
        }
    }

    /// <summary>
    /// 열마다 요약 셀을 스스로 만드는 요약 행. 데이터를 연결할 때 <see cref="DvDataGridSummaryRow.Cells"/> 를 지우고 다시 만든다
    /// (숫자 열 = 합계·평균 셀, 그 밖 = 글자 셀, <see cref="TitleColumnIndex"/> 칸을 <see cref="TitleColSpan"/> 만큼 합쳐 <see cref="Title"/>).
    /// </summary>
    public abstract class DvDataGridAutoSummaryRow : DvDataGridSummaryRow
    {
        /// <summary>제목 글자.</summary>
        [Category("Appearance"), Description("제목 글자"), DefaultValue(null)]
        public string? Title { get; set; }

        /// <summary>제목을 넣을 열 위치.</summary>
        [Category("Appearance"), Description("제목을 넣을 열 위치"), DefaultValue(0)]
        public int TitleColumnIndex { get; set; }

        /// <summary>제목 칸이 합칠 열 수.</summary>
        [Category("Appearance"), Description("제목 칸이 합칠 열 수"), DefaultValue(1)]
        public int TitleColSpan { get; set; } = 1;

        internal DvDataGridAutoSummaryRow() { }

        // 열 서식이 정수 열에만 유효한 것(D3, X2 등)이면 복사하지 않고 기본 decimal 표시로 둔다
        private static string? DecimalFormatOrNull(string? format)
        {
            try { return DvDataGridFormat.Number<decimal>(format); }
            catch (ArgumentException) { return null; }
        }

        internal abstract DvDataGridSummaryCell CreateNumberCell(string? format);

        internal void Rebuild(DvDataGrid grid)
        {
            Cells.Clear();
            for (int i = 0; i < grid.Columns.Count; i++)
            {
                var c = grid.Columns[i] is IDvDataGridNumberColumn n ? CreateNumberCell(DecimalFormatOrNull(n.Format)) : new DvDataGridLabelSummaryCell();
                c.ColumnIndex = i;
                Cells.Add(c);
            }
            if (TitleColumnIndex < 0 || TitleColumnIndex >= Cells.Count) return;
            var title = Cells[TitleColumnIndex];
            title.ColSpan = TitleColSpan;
            for (int i = TitleColumnIndex + 1; i < Cells.Count && i - TitleColumnIndex < TitleColSpan; i++) Cells[i].Visible = false;
            if (title is DvDataGridLabelSummaryCell l) l.Text = Title;
        }
    }

    /// <summary>열마다 합계를 보이는 요약 행.</summary>
    public class DvDataGridSumSummaryRow : DvDataGridAutoSummaryRow
    {
        internal override DvDataGridSummaryCell CreateNumberCell(string? format) => new DvDataGridSumSummaryCell { Format = format };
    }

    /// <summary>열마다 평균을 보이는 요약 행.</summary>
    public class DvDataGridAverageSummaryRow : DvDataGridAutoSummaryRow
    {
        internal override DvDataGridSummaryCell CreateNumberCell(string? format) => new DvDataGridAverageSummaryCell { Format = format };
    }

    /// <summary>요약 셀 기반 클래스. 매개변수 없는 생성자로 만들어 <see cref="DvDataGridSummaryRow.Cells"/> 에 넣는다.</summary>
    public abstract class DvDataGridSummaryCell
    {
        /// <summary>어느 열 아래에 놓일지(<see cref="DvDataGrid.Columns"/> 안 위치).</summary>
        public int ColumnIndex { get; set; }

        /// <summary>가로로 합칠 열 수. 덮이는 셀은 <see cref="Visible"/> 을 끈다.</summary>
        public int ColSpan { get; set; } = 1;

        /// <summary>세로로 합칠 요약 행 수. 덮이는 셀은 <see cref="Visible"/> 을 끈다.</summary>
        public int RowSpan { get; set; } = 1;

        /// <summary>그릴지.</summary>
        public bool Visible { get; set; } = true;

        /// <summary>사용자 데이터(코드에서 넣는다).</summary>
        public object? Tag { get; set; }

        /// <summary>셀 바탕 색(색 문자열). 비우면 그리드.</summary>
        public string? CellBackColor { get; set; }

        /// <summary>셀 글자 색(색 문자열). 비우면 그리드.</summary>
        public string? CellTextColor { get; set; }

        /// <summary>속한 요약 행. 데이터를 연결(또는 RefreshRows)하면 채워진다.</summary>
        public DvDataGridSummaryRow? Row { get; internal set; }

        /// <summary>보이는 글자.</summary>
        protected internal abstract string? DisplayText { get; }

        internal DvDataGridSummaryCell() { }

        /// <summary>보이는 행으로 다시 계산한다.</summary>
        public virtual void Calculate(IReadOnlyList<DvDataGridRow> rows) { }

        // 이 열의 값을 decimal 로: null→0, bool→1/0, 숫자·숫자 문자열→값, 그 밖·실패→건너뜀. (합, 건너뛰지 않은 수)
        internal (decimal Sum, int Count) Collect(IReadOnlyList<DvDataGridRow> rows)
        {
            decimal sum = 0; int n = 0;
            foreach (var r in rows)
            {
                if (ColumnIndex < 0 || ColumnIndex >= r.Cells.Count) continue;
                if (!TryDecimal(r.Cells[ColumnIndex].Value, out var d)) continue;
                sum += d; n++;
            }
            return (sum, n);
        }

        private static bool TryDecimal(object? v, out decimal d)
        {
            d = 0;
            switch (v)
            {
                case null: return true;
                case bool b: d = b ? 1 : 0; return true;
                case string s: return decimal.TryParse(s, NumberStyles.Number, CultureInfo.CurrentCulture, out d);
                case sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal:
                    try { d = Convert.ToDecimal(v, CultureInfo.InvariantCulture); return true; }
                    catch (OverflowException) { return false; }   // NaN·무한대·범위 밖
                default: return false;
            }
        }
    }

    /// <summary>글자 요약 셀. <see cref="Text"/> 를 그대로 보인다.</summary>
    public class DvDataGridLabelSummaryCell : DvDataGridSummaryCell
    {
        /// <summary>보일 글자.</summary>
        public string? Text { get; set; }

        /// <inheritdoc/>
        protected internal override string? DisplayText => Text;
    }

    /// <summary>합계 요약 셀. 그 열의 보이는 행 값의 합.</summary>
    public class DvDataGridSumSummaryCell : DvDataGridSummaryCell
    {
        /// <summary>값 서식(.NET 숫자 서식). 비우면 기본.</summary>
        /// <exception cref="ArgumentException">서식이 잘못되었을 때.</exception>
        public string? Format { get; set => field = DvDataGridFormat.Number<decimal>(value); }

        /// <summary>합계(<see cref="Calculate"/> 한 뒤).</summary>
        public decimal Value { get; private set; }

        /// <inheritdoc/>
        public override void Calculate(IReadOnlyList<DvDataGridRow> rows) => Value = Collect(rows).Sum;

        /// <inheritdoc/>
        protected internal override string? DisplayText => Value.ToString(Format, CultureInfo.CurrentCulture);
    }

    /// <summary>평균 요약 셀. 그 열의 보이는 행 값의 평균(값이 없으면 0).</summary>
    public class DvDataGridAverageSummaryCell : DvDataGridSummaryCell
    {
        /// <summary>값 서식(.NET 숫자 서식). 비우면 기본.</summary>
        /// <exception cref="ArgumentException">서식이 잘못되었을 때.</exception>
        public string? Format { get; set => field = DvDataGridFormat.Number<decimal>(value); }

        /// <summary>평균(<see cref="Calculate"/> 한 뒤).</summary>
        public decimal Value { get; private set; }

        /// <inheritdoc/>
        public override void Calculate(IReadOnlyList<DvDataGridRow> rows) { var (s, n) = Collect(rows); Value = n == 0 ? 0 : s / n; }

        /// <inheritdoc/>
        protected internal override string? DisplayText => Value.ToString(Format, CultureInfo.CurrentCulture);
    }
}
