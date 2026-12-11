using System.ComponentModel;
using System.Numerics;
using System.Reflection;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Dialogs;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Datas
{
    /// <summary>
    /// 표(<see cref="DvDataGrid"/>)의 열 기반 클래스. 열마다 <see cref="CellType"/> 의 셀이 행마다 하나씩 만들어진다.
    /// </summary>
    /// <remarks>
    /// 값은 <see cref="Name"/> 의 원본 속성에서 읽는다. 실행 중에 바꾼 값은 다시 그릴 때 보이고,
    /// 정렬·필터 결과는 <see cref="DvDataGrid.RefreshRows"/> 때 반영된다.
    /// </remarks>
    public abstract class DvDataGridColumn
    {
        #region Properties
        /// <summary>원본 속성 이름(대소문자 일치). 비우면 원본과 이어지지 않는다(단추 열·묶음 머리글).</summary>
        [Category("Data"), Description("원본 속성 이름"), DefaultValue(null)]
        public string? Name { get; set; }

        /// <summary>속한 묶음 머리글의 <see cref="Name"/>. 묶음 안에 묶음을 둘 수 있다(이름 사슬).</summary>
        [Category("Appearance"), Description("속한 묶음 이름"), DefaultValue(null)]
        public string? GroupName { get; set => Set(ref field, Util.Normalize(value)); }

        /// <summary>머리글 글자.</summary>
        [Category("Appearance"), Description("머리글 글자"), DefaultValue(null)]
        public string? HeaderText { get; set => Set(ref field, value); }

        /// <summary>폭. px, %, * 문법(<see cref="Util.Columns"/>, px 는 96 DPI 기준). 기본 <c>*</c>.</summary>
        /// <exception cref="ArgumentException">해석할 수 없는 폭 문자열일 때.</exception>
        [Category("Appearance"), Description("폭(px, %, *)"), DefaultValue("*")]
        public string Size
        {
            get;
            set
            {
                var v = Util.Normalize(value) ?? "*";
                if (!Util.ValidSizes([v])) throw new ArgumentException($"폭 문자열이 아닙니다: \"{v}\" (예: 100px, 30%, *)", nameof(value));   // 그릴 때 예외가 나지 않도록
                Set(ref field, v);
            }
        } = "*";

        /// <summary>머리글 아래 필터 칸을 쓸지.</summary>
        [Category("Behavior"), Description("필터 칸 사용"), DefaultValue(false)]
        public bool UseFilter { get; set => Set(ref field, value); }

        /// <summary>필터 글자. 보이는 글자에 대소문자 무시로 포함된 행만 남는다(공백뿐이면 조건 아님). <see cref="DvDataGrid.RefreshRows"/> 때 반영.</summary>
        [Category("Behavior"), Description("필터 글자"), DefaultValue(null)]
        public string? FilterText { get; set => Set(ref field, value); }

        /// <summary>머리글을 눌러 정렬할 수 있는지.</summary>
        [Category("Behavior"), Description("정렬 사용"), DefaultValue(false)]
        public bool UseSort { get; set => Set(ref field, value); }

        /// <summary>
        /// 정렬 상태. 켜면 <see cref="SortOrder"/> 가 켠 열 중 맨 끝이 되고, 끄면 0 이 되며 나머지는 켠 순서를 지킨 채 1부터 다시 매긴다.
        /// 정렬 결과는 <see cref="DvDataGrid.RefreshRows"/> 때 반영된다.
        /// </summary>
        [Category("Behavior"), Description("정렬 상태"), DefaultValue(DvDataGridColumnSortState.None)]
        public DvDataGridColumnSortState SortState
        {
            get;
            set
            {
                if (field == value) return;
                var old = field;
                field = value;
                // 켜져 있는 동안은 우선순위 유지: 꺼짐→켜짐(맨 뒤)·켜짐→꺼짐(나머지 재번호)일 때만 다시 매긴다
                if (Grid is { } g && (old == DvDataGridColumnSortState.None || value == DvDataGridColumnSortState.None)) { SortOrder = 0; g.NormalizeSortOrders(); }
                Grid?.Invalidate();
            }
        }

        /// <summary>정렬 우선순위(켠 순서, 1부터). 꺼져 있으면 0.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SortOrder { get; internal set; }

        /// <summary>머리글 글자색. 비우면 그리드의 <see cref="DvDataGrid.ColumnTextColor"/>.</summary>
        [Category("Appearance"), Description("머리글 글자색"), DefaultValue(null)]
        public string? TextColor { get; set => Set(ref field, Util.Normalize(value)); }

        /// <summary>왼쪽에 고정할지(가로 스크롤에도 안 움직임).</summary>
        [Category("Behavior"), Description("왼쪽 고정"), DefaultValue(false)]
        public bool Fixed { get; set => Set(ref field, value); }

        /// <summary>셀 형식(<c>(DvDataGrid, DvDataGridRow, DvDataGridColumn)</c> 생성자가 있는 <see cref="DvDataGridCell"/> 파생). 내장 열은 생성자에서 맞는 형식을 넣는다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Type? CellType { get; set; }

        /// <summary>속한 그리드. 그리드에 넣고 데이터를 연결(또는 RefreshRows)하면 채워진다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DvDataGrid? Grid { get; internal set; }

        /// <summary>머리글 사각형(그리드 클라이언트 좌표).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public SKRect Bounds { get; internal set; }

        /// <summary>필터 칸 사각형(그리드 클라이언트 좌표).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public SKRect FilterBounds { get; internal set; }

        /// <summary>연결된 원본 속성(데이터를 연결할 때 채운다).</summary>
        internal PropertyInfo? Info { get; set; }
        #endregion

        #region Method
        /// <inheritdoc/>
        public override string ToString() => $"{GetType().Name}({Name ?? HeaderText})";

        private protected void Redraw() => Grid?.Invalidate();

        private protected void Set<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return;
            field = value;
            Grid?.Invalidate();
        }
        #endregion
    }

    /// <summary>숫자 열(합계·평균 요약을 만들 때 서식을 가져가는 용도).</summary>
    internal interface IDvDataGridNumberColumn
    {
        string? Format { get; }
    }

    /// <summary>글자 열. 값을 <see cref="Format"/> 또는 <see cref="TextConverter"/> 로 글자로 바꿔 보인다. 값 형식은 아무것이나.</summary>
    public class DvDataGridLabelColumn : DvDataGridColumn
    {
        /// <summary>서식(값이 <see cref="IFormattable"/> 일 때). 비우면 ToString.</summary>
        /// <remarks>값 형식을 몰라 넣을 때 검증하지 않는다. 서식이 잘못되었으면 서식 없이 ToString() 으로 보인다.</remarks>
        [Category("Appearance"), Description("서식"), DefaultValue(null)]
        public string? Format { get; set => Set(ref field, Util.Normalize(value)); }

        /// <summary>값을 글자로 바꾸는 함수. 있으면 <see cref="Format"/> 보다 우선(null 을 돌려주면 서식으로).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<object?, string?>? TextConverter { get; set => Set(ref field, value); }

        /// <summary>글자 열을 만든다.</summary>
        public DvDataGridLabelColumn() => CellType = typeof(DvDataGridLabelCell);
    }

    /// <summary>숫자 열. 값을 <see cref="Format"/> 으로 보인다(<typeparamref name="T"/> 는 숫자 11종).</summary>
    /// <typeparam name="T">숫자 형식</typeparam>
    public class DvDataGridNumberColumn<T> : DvDataGridColumn, IDvDataGridNumberColumn where T : struct, INumber<T>, IMinMaxValue<T>
    {
        /// <summary>값 서식(.NET 숫자 서식, 예: 0, 0.0, N1). 비우면 기본 서식.</summary>
        /// <exception cref="ArgumentException">서식이 잘못되었을 때.</exception>
        [Category("Appearance"), Description("값 서식"), DefaultValue(null)]
        public string? Format { get; set => Set(ref field, DvDataGridFormat.Number<T>(value)); }

        /// <summary>숫자 열을 만든다.</summary>
        public DvDataGridNumberColumn() => CellType = typeof(DvDataGridNumberCell<T>);
    }

    /// <summary>단추 열. 원본 속성이 필요 없다(<see cref="DvDataGridColumn.Name"/> 비움).</summary>
    public class DvDataGridButtonColumn : DvDataGridColumn
    {
        /// <summary>글자.</summary>
        [Category("Appearance"), Description("글자"), DefaultValue(null)]
        public string? Text { get; set => Set(ref field, value); }

        /// <summary>아이콘(예: <c>"fa-gear"</c>).</summary>
        [Category("Appearance"), Description("아이콘(예: fa-gear)"), DefaultValue(null)]
        public string? IconString { get; set => Set(ref field, value); }

        /// <summary>아이콘 크기(px, 96 DPI 기준). 비우면 글자 크기.</summary>
        [Category("Appearance"), Description("아이콘 크기(비우면 글자 크기)"), DefaultValue(null)]
        public float? IconSize { get; set => Set(ref field, value); }

        /// <summary>아이콘과 글자 사이(px, 96 DPI 기준). 비우면 기본 간격.</summary>
        [Category("Appearance"), Description("아이콘과 글자 사이(비우면 기본)"), DefaultValue(null)]
        public float? IconGap { get; set => Set(ref field, value); }

        /// <summary>아이콘 위치.</summary>
        [Category("Appearance"), Description("아이콘 위치"), DefaultValue(DvIconPosition.Left)]
        public DvIconPosition IconPosition { get; set => Set(ref field, value); }

        /// <summary>단추 색(색 문자열).</summary>
        [Category("Appearance"), Description("단추 색"), DefaultValue("surface.br9")]
        public string? ButtonColor { get; set => Set(ref field, Util.Normalize(value)); } = "surface.br9";

        /// <summary>누른 단추 색(색 문자열). 비우면 <see cref="ButtonColor"/> 에서 계산한다.</summary>
        [Category("Appearance"), Description("누른 단추 색(비우면 계산)"), DefaultValue(null)]
        public string? SelectButtonColor { get; set => Set(ref field, Util.Normalize(value)); }

        /// <summary>단추 열을 만든다(셀 형식은 항상 <see cref="DvDataGridButtonCell"/>).</summary>
        public DvDataGridButtonColumn() => CellType = typeof(DvDataGridButtonCell);
    }

    /// <summary>램프 열. 값(bool)이 켜지면 <see cref="OnColor"/>, 꺼지면 <see cref="OffColor"/>.</summary>
    public class DvDataGridLampColumn : DvDataGridColumn
    {
        /// <summary>켜짐 색(색 문자열).</summary>
        [Category("Appearance"), Description("켜짐 색"), DefaultValue("success")]
        public string? OnColor { get; set => Set(ref field, Util.Normalize(value)); } = "success";

        /// <summary>꺼짐 색(색 문자열). 비우면 <c>subtext.op4</c>.</summary>
        [Category("Appearance"), Description("꺼짐 색(비우면 subtext.op4)"), DefaultValue(null)]
        public string? OffColor { get; set => Set(ref field, Util.Normalize(value)); }

        /// <summary>램프 크기(px, 96 DPI 기준). 비우면 칸 높이에 맞춘다.</summary>
        [Category("Appearance"), Description("램프 크기(비우면 칸에 맞춤)"), DefaultValue(null)]
        public float? LampSize { get; set => Set(ref field, value); }

        /// <summary>램프 열을 만든다.</summary>
        public DvDataGridLampColumn() => CellType = typeof(DvDataGridLampCell);
    }

    /// <summary>그림 열. 값은 <see cref="System.Drawing.Image"/>.</summary>
    public class DvDataGridImageColumn : DvDataGridColumn
    {
        /// <summary>그림을 칸에 맞추는 방식.</summary>
        [Category("Appearance"), Description("그림 맞춤"), DefaultValue(DvPictureScaleMode.Stretch)]
        public DvPictureScaleMode ScaleMode { get; set => Set(ref field, value); } = DvPictureScaleMode.Stretch;

        /// <summary>그림 열을 만든다.</summary>
        public DvDataGridImageColumn() => CellType = typeof(DvDataGridImageCell);
    }

    /// <summary>체크 상자 열. 값은 bool 또는 bool?. 눌러서 바꾼다.</summary>
    public class DvDataGridCheckBoxColumn : DvDataGridColumn
    {
        /// <summary>상자 색(색 문자열).</summary>
        [Category("Appearance"), Description("상자 색"), DefaultValue("subtext")]
        public string? BoxColor { get; set => Set(ref field, Util.Normalize(value)); } = "subtext";

        /// <summary>켜짐 색(색 문자열).</summary>
        [Category("Appearance"), Description("켜짐 색"), DefaultValue("primary")]
        public string? CheckColor { get; set => Set(ref field, Util.Normalize(value)); } = "primary";

        /// <summary>체크 상자 열을 만든다.</summary>
        public DvDataGridCheckBoxColumn() => CellType = typeof(DvDataGridCheckBoxCell);
    }

    /// <summary>글자 입력 열. 값은 string.</summary>
    public class DvDataGridInputTextColumn : DvDataGridColumn
    {
        /// <summary>터치 모드에서 열리는 화면 키보드의 처음 자판.</summary>
        [Category("Behavior"), Description("화면 키보드의 처음 자판"), DefaultValue(KeyboardMode.Korea)]
        public KeyboardMode KeyboardMode { get; set => Set(ref field, value); } = KeyboardMode.Korea;

        /// <summary>글자 입력 열을 만든다.</summary>
        public DvDataGridInputTextColumn() => CellType = typeof(DvDataGridInputTextCell);
    }

    /// <summary>숫자 입력 열(<typeparamref name="T"/> 는 숫자 11종). 범위 밖이거나 숫자가 아니면 받지 않는다.</summary>
    /// <typeparam name="T">숫자 형식</typeparam>
    public class DvDataGridInputNumberColumn<T> : DvDataGridColumn, IDvDataGridNumberColumn where T : struct, INumber<T>, IMinMaxValue<T>
    {
        /// <summary>최솟값. 비우면 형식의 최솟값.</summary>
        [Category("Behavior"), Description("최솟값(비우면 형식의 최솟값)"), DefaultValue(null)]
        public T? Minimum { get; set => Set(ref field, value); }

        /// <summary>최댓값. 비우면 형식의 최댓값.</summary>
        [Category("Behavior"), Description("최댓값(비우면 형식의 최댓값)"), DefaultValue(null)]
        public T? Maximum { get; set => Set(ref field, value); }

        /// <summary>값 서식(.NET 숫자 서식, 예: 0, 0.0, N1). 비우면 기본 서식.</summary>
        /// <exception cref="ArgumentException">서식이 잘못되었을 때.</exception>
        [Category("Appearance"), Description("값 서식"), DefaultValue(null)]
        public string? Format { get; set => Set(ref field, DvDataGridFormat.Number<T>(value)); }

        /// <summary>숫자 입력 열을 만든다.</summary>
        public DvDataGridInputNumberColumn() => CellType = typeof(DvDataGridInputNumberCell<T>);
    }

    /// <summary>켜짐/꺼짐 입력 열. 값은 bool. 누를 때마다 바뀐다.</summary>
    public class DvDataGridInputBoolColumn : DvDataGridColumn
    {
        /// <summary>켜짐 글자. 칸에는 스위치만 그리고, 필터가 이 글자로 찾는다.</summary>
        [Category("Appearance"), Description("켜짐 글자"), DefaultValue("ON")]
        public string OnText { get; set => Set(ref field, value ?? "ON"); } = "ON";

        /// <summary>꺼짐 글자. 칸에는 스위치만 그리고, 필터가 이 글자로 찾는다.</summary>
        [Category("Appearance"), Description("꺼짐 글자"), DefaultValue("OFF")]
        public string OffText { get; set => Set(ref field, value ?? "OFF"); } = "OFF";

        /// <summary>스위치 손잡이 그림자. 기본은 끔(셀마다 흐림 필터가 들어가 그리기가 무거워진다).</summary>
        [Category("Appearance"), Description("손잡이 그림자"), DefaultValue(false)]
        public bool EnableShadow { get; set => Set(ref field, value); }

        /// <summary>켜짐/꺼짐 입력 열을 만든다.</summary>
        public DvDataGridInputBoolColumn() => CellType = typeof(DvDataGridInputBoolCell);
    }

    /// <summary>날짜·시간 입력 열. 값은 DateTime.</summary>
    public class DvDataGridInputTimeColumn : DvDataGridColumn
    {
        /// <summary>다루는 부분.</summary>
        [Category("Behavior"), Description("다루는 부분"), DefaultValue(DvDateTimeMode.DateTime)]
        public DvDateTimeMode Mode { get; set => Set(ref field, value); }

        /// <summary>날짜 서식.</summary>
        [Category("Appearance"), Description("날짜 서식"), DefaultValue("yyyy-MM-dd")]
        public string DateFormat { get; set => Set(ref field, DvDataGridFormat.Time(value) ?? "yyyy-MM-dd"); } = "yyyy-MM-dd";

        /// <summary>시각 서식.</summary>
        [Category("Appearance"), Description("시각 서식"), DefaultValue("HH:mm:ss")]
        public string TimeFormat { get; set => Set(ref field, DvDataGridFormat.Time(value) ?? "HH:mm:ss"); } = "HH:mm:ss";

        /// <summary>서식 한 줄. 있으면 <see cref="Mode"/>·<see cref="DateFormat"/>·<see cref="TimeFormat"/> 조합보다 우선.</summary>
        [Category("Appearance"), Description("서식 한 줄(있으면 우선)"), DefaultValue(null)]
        public string? Format { get; set => Set(ref field, DvDataGridFormat.Time(value)); }

        /// <summary>날짜·시간 입력 열을 만든다.</summary>
        public DvDataGridInputTimeColumn() => CellType = typeof(DvDataGridInputTimeCell);
    }

    /// <summary>색 입력 열. 값은 <see cref="System.Drawing.Color"/>.</summary>
    public class DvDataGridInputColorColumn : DvDataGridColumn
    {
        /// <summary>색을 글자로 보일 때의 표기(알려진 색 이름이 있으면 이름이 우선).</summary>
        [Category("Appearance"), Description("색 글자 표기"), DefaultValue(DvColorCodeType.CodeRGB)]
        public DvColorCodeType CodeType { get; set => Set(ref field, value); } = DvColorCodeType.CodeRGB;

        /// <summary>색 입력 열을 만든다.</summary>
        public DvDataGridInputColorColumn() => CellType = typeof(DvDataGridInputColorCell);
    }

    /// <summary>콤보 항목. <see cref="Value"/> 가 셀 값과 Equals 이면 그 항목이 골라진 것이다.</summary>
    public class DvDataGridInputComboItem : DvListItem
    {
        /// <summary>이 항목이 나타내는 값(원본에 쓰이는 값).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object? Value { get; set; }
    }

    /// <summary>콤보 입력 열. 값은 아무것이나(항목 <see cref="DvDataGridInputComboItem.Value"/> 와 Equals 로 맞춘다).</summary>
    public class DvDataGridInputComboColumn : DvDataGridColumn
    {
        /// <summary>항목.</summary>
        [Category("Behavior"), Description("항목"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvDataGridInputComboItem> Items { get; set { field = value ?? []; Redraw(); } } = [];

        /// <summary>펼칠 때 보일 항목을 거르는 함수. 비우면 전부.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<DvDataGridInputComboItem, bool>? Filter { get; set; }

        /// <summary>펼침 창에 한 번에 보일 항목 수. -1 = 전체.</summary>
        [Category("Behavior"), Description("한 번에 보일 항목 수(-1 = 전체)"), DefaultValue(8)]
        public int MaximumViewCount { get; set; } = 8;

        /// <summary>펼침 창 항목 높이(px, 96 DPI 기준).</summary>
        [Category("Appearance"), Description("항목 높이"), DefaultValue(30F)]
        public float ItemHeight { get; set; } = 30;

        /// <summary>셀 오른쪽 펼침 단추 폭(px, 96 DPI 기준).</summary>
        [Category("Appearance"), Description("펼침 단추 폭"), DefaultValue(40F)]
        public float ButtonWidth { get; set => Set(ref field, value); } = 40;

        /// <summary>글자 좌우 안쪽 여백(px, 96 DPI 기준).</summary>
        [Category("Appearance"), Description("글자 좌우 안쪽 여백"), DefaultValue(0F)]
        public float ItemPadding { get; set => Set(ref field, value); }

        /// <summary>글자 정렬.</summary>
        [Category("Appearance"), Description("글자 정렬"), DefaultValue(ContentAlignment.MiddleLeft)]
        public ContentAlignment ContentAlignment { get; set => Set(ref field, value); } = ContentAlignment.MiddleLeft;

        /// <summary>콤보 입력 열을 만든다.</summary>
        public DvDataGridInputComboColumn() => CellType = typeof(DvDataGridInputComboCell);
    }
}
