using System.ComponentModel;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Datas
{
    /// <summary>
    /// 표(<see cref="DvDataGrid"/>)의 셀 기반 클래스. 행마다 열마다 하나씩 그리드가 만든다.
    /// 사용자 정의 셀은 <c>(DvDataGrid, DvDataGridRow, DvDataGridColumn)</c> 생성자를 두고 열의 <see cref="DvDataGridColumn.CellType"/> 에 지정한다.
    /// </summary>
    public abstract class DvDataGridCell
    {
        #region Properties
        /// <summary>셀 이름(코드에서 찾을 때 쓴다).</summary>
        public string? Name { get; set; }

        /// <summary>가로로 합칠 열 수(보이는 열 범위 안으로 잘린다). 덮이는 셀은 <see cref="Visible"/> 을 끈다.</summary>
        public int ColSpan { get; set => Set(ref field, value); } = 1;

        /// <summary>세로로 합칠 행 수(보이는 행 범위 안으로 잘린다). 덮이는 셀은 <see cref="Visible"/> 을 끈다.</summary>
        public int RowSpan { get; set => Set(ref field, value); } = 1;

        /// <summary>열 위치(<see cref="DvDataGrid.Columns"/> 안). 그리드에 없으면 -1.</summary>
        public int ColumnIndex => Grid.Columns.IndexOf(Column);

        /// <summary>행의 보이는 순서(<see cref="DvDataGridRow.RowIndex"/>). 숨은 행이면 -1.</summary>
        public int RowIndex => Row.RowIndex;

        /// <summary>그릴지. 합쳐서 덮이는 셀은 끈다.</summary>
        public bool Visible { get; set => Set(ref field, value); } = true;

        /// <summary>조작을 받을지. 끄면 마우스 이벤트도 내지 않는다.</summary>
        public bool Enabled { get; set => Set(ref field, value); } = true;

        /// <summary>사용자 데이터(코드에서 넣는다).</summary>
        public object? Tag { get; set; }

        /// <summary>셀 바탕 색(색 문자열). 비우면 그리드.</summary>
        public string? CellBackColor { get; set => Set(ref field, Util.Normalize(value)); }

        /// <summary>고른 행의 셀 바탕 색(색 문자열). 비우면 그리드.</summary>
        public string? SelectedCellBackColor { get; set => Set(ref field, Util.Normalize(value)); }

        /// <summary>셀 글자 색(색 문자열). 비우면 그리드.</summary>
        public string? CellTextColor { get; set => Set(ref field, Util.Normalize(value)); }

        /// <summary>속한 그리드.</summary>
        public DvDataGrid Grid { get; }

        /// <summary>속한 행.</summary>
        public DvDataGridRow Row { get; }

        /// <summary>속한 열.</summary>
        public DvDataGridColumn Column { get; }

        /// <summary>
        /// 값. 읽을 때마다 원본 속성에서 읽는다(연결 안 된 열은 null).
        /// 넣으면 원본 속성이 쓸 수 있을 때만 쓴다(읽기 전용이면 무시). 이벤트는 내지 않는다.
        /// </summary>
        public object? Value
        {
            get => ValueInfo?.GetValue(Row.Source);
            set { if (ValueInfo is { } i && i.GetSetMethod() != null) i.SetValue(Row.Source, value); }
        }

        /// <summary>연결된 원본 속성(연결 안 된 열·단추 열은 null). 사용자 정의 셀이 값 형식을 알 때 쓴다.</summary>
        protected PropertyInfo? ValueInfo => Column.Info;

        /// <summary>셀 사각형(그리드 클라이언트 좌표, 현재 스크롤 반영). 그릴 때 채운다.</summary>
        public SKRect Bounds { get; internal set; }

        /// <summary>보이는 글자(셀이 그리는 글자). 글자가 없는 셀은 null. 필터는 이 글자로 건다(정렬은 값 기준).</summary>
        /// <remarks>단추 셀이 같은 이름의 공개 <c>Text</c>(셀이 따로 가진 글자)를 가져서 이름을 <c>DisplayText</c> 로 했다.</remarks>
        protected internal virtual string? DisplayText => null;
        #endregion

        #region Constructor
        /// <summary>셀을 만든다.</summary>
        protected DvDataGridCell(DvDataGrid grid, DvDataGridRow row, DvDataGridColumn column) { Grid = grid; Row = row; Column = column; }
        #endregion

        #region Method
        /// <summary>셀 안을 그린다.</summary>
        protected internal virtual void OnDraw(SKCanvas canvas, DvTheme theme, SKRect bounds) { }

        /// <summary>셀을 눌렀다. x, y 는 셀 왼쪽 위 기준 px. 이 셀이 <see cref="Visible"/> 이고 <see cref="Enabled"/> 일 때만 부른다.</summary>
        protected internal virtual void OnMouseDown(float x, float y) { }

        /// <summary>누른 셀에서 뗐다(다른 곳에서 떼도 누른 셀을 부른다). x, y 는 셀 왼쪽 위 기준 px.</summary>
        protected internal virtual void OnMouseUp(float x, float y) { }

        /// <summary>누른 셀 안에서 뗐다(끌지 않았고 길게 누르기도 아님). 이 셀의 <see cref="OnMouseUp"/> 다음에 온다. x, y 는 셀 왼쪽 위 기준 px. 기본은 <see cref="BeginEdit"/>.</summary>
        protected internal virtual void OnMouseClick(float x, float y) => BeginEdit();

        /// <summary>키보드 입력 셀인지(글자 칸으로 편집). 편집기의 Enter·↑↓·Tab·Ctrl+←→ 이동은 이 셀들 사이로만 간다.</summary>
        protected internal virtual bool IsKeyboardInput => false;

        /// <summary>편집을 시작한다. 셀을 눌렀을 때(<see cref="OnMouseClick"/>)와 편집기가 이 셀로 옮겨 올 때 부른다. 기본은 아무것도 안 함.</summary>
        protected internal virtual void BeginEdit() { }

        /// <summary>마우스가 셀 위에서 움직였다(누르고 있으면 누른 셀). 스크롤하는 동안엔 부르지 않는다. x, y 는 셀 왼쪽 위 기준 px.</summary>
        protected internal virtual void OnMouseMove(float x, float y) { }

        /// <summary>셀 안 더블클릭(Enabled 일 때만, <see cref="DvDataGrid.CellMouseDoubleClick"/> 앞). x, y 는 셀 기준 좌표. 기본은 아무것도 안 한다.</summary>
        protected internal virtual void OnMouseDoubleClick(float x, float y) { }

        /// <summary>
        /// 셀 위에 글자 입력 칸을 띄운다(셀이 보이게 스크롤한 뒤, <see cref="DvDataGrid.InputObject"/> = 이 셀). 보이는 행이 아니면 띄우지 않는다.
        /// 확정(Enter·Tab·이동·바깥 누름·스크롤·크기 변경·포커스 잃음·<see cref="DvDataGrid.ClearInput"/>) 때 글자가 바뀌었으면 commit 을 부르고, Esc 는 부르지 않고 닫는다.
        /// </summary>
        /// <param name="text">처음 글자</param>
        /// <param name="commit">확정한 글자를 기록한다. 기록했으면 true(받을 수 없는 글자면 쓰지 않고 false)</param>
        /// <param name="allow">칠 수 있는 글자. null 이면 모두</param>
        /// <param name="changed">글자가 바뀔 때마다(입력 중 상태 표시용)</param>
        protected void BeginTextEdit(string text, Func<string, bool> commit, Func<char, bool>? allow = null, Action<string>? changed = null) => Grid.BeginTextEdit(this, text, commit, allow, changed);

        // 값이 null 이고 원본 속성이 T?(Nullable) 인지: 입력 셀이 기본값에서 시작해 첫 값을 넣을 수 있다
        private protected bool NullableEmpty => ValueInfo is { } i && Nullable.GetUnderlyingType(i.PropertyType) != null && Value == null;

        // 사용자 조작으로 값을 쓴다: 원본에 쓰고(쓸 수 없으면 그대로) 바뀌었으면 ValueChanged. 반환 = 바뀌었는지
        private protected bool Write(object? value)
        {
            if (value != null && ValueInfo is { } i && !i.PropertyType.IsInstanceOfType(value)) return false;   // 안전망(콤보·사용자 셀): 형식이 다른 값은 쓰지 않는다. null 은 리플렉션대로(값 형식이면 기본값)
            var old = Value;
            Value = value;
            var now = Value;
            RaiseValueChanged(old, now);
            return !Equals(old, now);
        }

        /// <summary>
        /// 셀 상자 아래에 콤보 펼침 목록을 연다(셀이 보이게 스크롤한 뒤, 열린 동안 <see cref="DvDataGrid.InputObject"/> = 이 셀).
        /// 먼저 그리드의 <see cref="DvDataGrid.ComboDropDownOpening"/> 을 내고, Cancel 이면 열지 않는다(처리기가 <c>Result</c> 로 돌려준 항목은 picked 로 온다).
        /// 바깥을 누르거나 스크롤하면 고르지 않고 닫힌다. 보이는 행이 아니거나 폼에 없으면 아무것도 안 한다.
        /// </summary>
        /// <param name="items">보일 항목</param>
        /// <param name="selected">지금 값의 항목(보이게 스크롤하고 고른 표시). 없으면 null</param>
        /// <param name="itemHeight">항목 높이(px, 96 DPI 기준)</param>
        /// <param name="maximumViewCount">한 번에 보일 항목 수(0 이하 = 전체)</param>
        /// <param name="picked">고른 항목을 기록한다</param>
        protected void OpenComboDropDown(IReadOnlyList<DvDataGridInputComboItem> items, DvDataGridInputComboItem? selected, float itemHeight, int maximumViewCount, Action<DvDataGridInputComboItem> picked)
            => Grid.OpenComboDropDown(this, items, selected, itemHeight, maximumViewCount, picked);

        /// <summary>
        /// 셀 상자 아래에 날짜·시간 펼침 창(달력·시분초 + [선택][취소])을 연다(셀이 보이게 스크롤한 뒤, 열린 동안 <see cref="DvDataGrid.InputObject"/> = 이 셀).
        /// 먼저 그리드의 <see cref="DvDataGrid.DateTimeDropDownOpening"/> 을 내고, Cancel 이면 열지 않는다(처리기가 <c>Result</c> 로 돌려준 값은 picked 로 온다).
        /// [선택]·Enter 때만 picked 를 부르고, [취소]·Esc·바깥 누름·스크롤은 아무것도 안 한다. 보이는 행이 아니거나 폼에 없으면 아무것도 안 한다.
        /// </summary>
        /// <param name="value">처음 값(<paramref name="mode"/> 가 다루지 않는 부분은 그대로 돌려준다)</param>
        /// <param name="mode">다루는 부분</param>
        /// <param name="picked">고른 값을 기록한다</param>
        protected void OpenDateTimeDropDown(DateTime value, DvDateTimeMode mode, Action<DateTime> picked) => Grid.OpenDateTimeDropDown(this, value, mode, picked);

        /// <summary>
        /// 셀 상자 아래에 색 펼침 창(색 사각형·색상 막대·RGB·16진수 + [선택][취소])을 연다. 흐름은 <see cref="OpenDateTimeDropDown"/> 과 같다(<see cref="DvDataGrid.ColorDropDownOpening"/>).
        /// 창은 투명도를 다루지 않으므로 picked 에는 고른 색에 <paramref name="value"/> 의 알파를 붙여 준다. 처리기가 <c>Result</c> 로 돌려준 색은 그대로 온다.
        /// </summary>
        /// <param name="value">처음 색</param>
        /// <param name="picked">고른 색을 기록한다</param>
        protected void OpenColorDropDown(Color value, Action<Color> picked) => Grid.OpenColorDropDown(this, value, picked);

        /// <summary>단추를 눌렀음을 알린다: 그리드의 <see cref="DvDataGrid.CellButtonClick"/> 이 발생한다.</summary>
        protected void RaiseButtonClick() => Grid.RaiseButtonClick(this);

        /// <summary>사용자 조작으로 값이 바뀌었음을 알린다. 값이 다를 때만 그리드의 <see cref="DvDataGrid.ValueChanged"/> 가 발생한다.</summary>
        protected void RaiseValueChanged(object? oldValue, object? newValue) => Grid.RaiseValueChanged(this, oldValue, newValue);

        private protected void Set<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return;
            field = value;
            Grid.Invalidate();
        }

        // 서식이 있고 값이 IFormattable 이면 서식으로, 아니면 ToString
        // 형식을 몰라 미리 검증할 수 없는 서식(글자 열)이 틀렸으면 서식 없이 보인다
        private protected static string? Fmt(object? v, string? format)
        {
            if (v is not IFormattable f || format == null) return v?.ToString();
            try { return f.ToString(format, CultureInfo.CurrentCulture); }
            catch (FormatException) { return v.ToString(); }
        }
        #endregion
    }

    /// <summary>글자 셀. 값을 열의 <see cref="DvDataGridLabelColumn.TextConverter"/> 또는 <see cref="DvDataGridLabelColumn.Format"/> 으로 보인다.</summary>
    public class DvDataGridLabelCell(DvDataGrid grid, DvDataGridRow row, DvDataGridColumn column) : DvDataGridCell(grid, row, column)
    {
        /// <inheritdoc/>
        protected internal override string? DisplayText => Column is DvDataGridLabelColumn c ? c.TextConverter?.Invoke(Value) ?? Fmt(Value, c.Format) : Value?.ToString();

        /// <inheritdoc/>
        protected internal override void OnDraw(SKCanvas canvas, DvTheme theme, SKRect bounds) => Grid.DrawCellText(canvas, DisplayText, Grid.TextRect(bounds), Grid.CellColor(this), ContentAlignment.MiddleLeft);
    }

    /// <summary>숫자 셀. 값을 열의 <see cref="DvDataGridNumberColumn{T}.Format"/> 으로 보인다.</summary>
    /// <typeparam name="T">숫자 형식</typeparam>
    public class DvDataGridNumberCell<T>(DvDataGrid grid, DvDataGridRow row, DvDataGridColumn column) : DvDataGridCell(grid, row, column) where T : struct, INumber<T>, IMinMaxValue<T>
    {
        /// <inheritdoc/>
        protected internal override string? DisplayText => Fmt(Value, ((DvDataGridNumberColumn<T>)Column).Format);

        /// <inheritdoc/>
        protected internal override void OnDraw(SKCanvas canvas, DvTheme theme, SKRect bounds) => Grid.DrawCellText(canvas, DisplayText, Grid.TextRect(bounds), Grid.CellColor(this), ContentAlignment.MiddleRight);
    }

    /// <summary>단추 셀. 따로 가진 값이 없으면 열 값을 쓴다.</summary>
    public class DvDataGridButtonCell(DvDataGrid grid, DvDataGridRow row, DvDataGridColumn column) : DvDataGridCell(grid, row, column)
    {
        /// <summary>글자. null = 열 값.</summary>
        public string? Text { get; set => Set(ref field, value); }
        /// <summary>아이콘. null = 열 값.</summary>
        public string? IconString { get; set => Set(ref field, value); }
        /// <summary>아이콘 크기. null = 열 값.</summary>
        public float? IconSize { get; set => Set(ref field, value); }
        /// <summary>아이콘과 글자 사이. null = 열 값.</summary>
        public float? IconGap { get; set => Set(ref field, value); }
        /// <summary>아이콘 위치. null = 열 값.</summary>
        public DvIconPosition? IconPosition { get; set => Set(ref field, value); }
        /// <summary>단추 색. null = 열 값.</summary>
        public string? ButtonColor { get; set => Set(ref field, Util.Normalize(value)); }
        /// <summary>누른 단추 색. null = 열 값.</summary>
        public string? SelectButtonColor { get; set => Set(ref field, Util.Normalize(value)); }

        private DvDataGridButtonColumn Col => (DvDataGridButtonColumn)Column;
        internal string? EffText => Text ?? Col.Text;
        internal string? EffIconString => IconString ?? Col.IconString;
        internal float? EffIconSize => IconSize ?? Col.IconSize;
        internal float? EffIconGap => IconGap ?? Col.IconGap;
        internal DvIconPosition EffIconPosition => IconPosition ?? Col.IconPosition;
        internal string? EffButtonColor => ButtonColor ?? Col.ButtonColor;
        internal string? EffSelectButtonColor => SelectButtonColor ?? Col.SelectButtonColor;

        private bool armed;   // 면 안에서 눌렀다(밖에서 눌러 면으로 끌고 와도 클릭·눌림이 아니다)

        // 셀 왼쪽 위 기준 면(셀 크기는 마지막 Bounds)
        private SKRect Face => Grid.BoxRect(new SKRect(0, 0, Bounds.Width, Bounds.Height));

        /// <inheritdoc/>
        protected internal override string? DisplayText => EffText;

        /// <inheritdoc/>
        protected internal override void OnMouseDown(float x, float y) => armed = Face.Contains(x, y);

        /// <inheritdoc/>
        protected internal override void OnMouseClick(float x, float y) { if (armed && Face.Contains(x, y)) RaiseButtonClick(); }

        /// <inheritdoc/>
        protected internal override void OnDraw(SKCanvas canvas, DvTheme theme, SKRect bounds)
        {
            float s = Grid.PxScale, px = Grid.TextPx;
            var r = Grid.BoxRect(bounds);
            var (hover, pressed) = Grid.ButtonState(this, armed, r);
            if (pressed) r.Offset(0, s);   // 누르면 면째 1px 아래(DvButton 과 같음. 칸 둘레 여백이 있어 잘리지 않는다)
            var face = Row.Selected ? EffSelectButtonColor ?? EffButtonColor : EffButtonColor ?? "surface.br9";
            DvButton.DrawFace(canvas, r, Util.ToColor(face), null, Util.ToColor("border.op6"), s, theme.CornerSmall * s, theme.Hot(pressed, hover));   // DvButton 기본 면(단색)·테두리
            Util.DrawTextIcon(canvas, EffText, Grid.Family, px, Grid.FontStyle, EffIconString, EffIconSize * s ?? px, EffIconPosition, EffIconGap * s ?? Util.DefaultIconGap(px),
                              r, Grid.CellColor(this), ContentAlignment.MiddleCenter, false);
        }
    }

    /// <summary>램프 셀. 값(bool)이 켜지면 켜짐 색. 따로 가진 값이 없으면 열 값을 쓴다.</summary>
    public class DvDataGridLampCell(DvDataGrid grid, DvDataGridRow row, DvDataGridColumn column) : DvDataGridCell(grid, row, column)
    {
        /// <summary>켜짐 색. null = 열 값.</summary>
        public string? OnColor { get; set => Set(ref field, Util.Normalize(value)); }
        /// <summary>꺼짐 색. null = 열 값.</summary>
        public string? OffColor { get; set => Set(ref field, Util.Normalize(value)); }
        /// <summary>램프 크기. null = 열 값.</summary>
        public float? LampSize { get; set => Set(ref field, value); }

        private DvDataGridLampColumn Col => (DvDataGridLampColumn)Column;
        internal string? EffOnColor => OnColor ?? Col.OnColor;
        internal string? EffOffColor => OffColor ?? Col.OffColor;
        internal float? EffLampSize => LampSize ?? Col.LampSize;

        /// <inheritdoc/>
        protected internal override void OnDraw(SKCanvas canvas, DvTheme theme, SKRect bounds)
        {
            var box = Grid.MarkBox(bounds, 20);   // 크기를 비우면 min(칸 높이 − 8, 20)
            if (EffLampSize is { } sz) { float w = Math.Max(0, sz * Grid.PxScale); box = SKRect.Create(MathF.Round(bounds.MidX - w / 2), MathF.Round(bounds.MidY - w / 2), w, w); }
            bool on = Value is true;
            if (box.Width > 0) DvLamp.DrawLamp(canvas, box, Util.ToColor(on ? EffOnColor : EffOffColor ?? DvLamp.OffDefault), on);
        }
    }

    /// <summary>그림 셀. 값은 <see cref="System.Drawing.Image"/>.</summary>
    public class DvDataGridImageCell(DvDataGrid grid, DvDataGridRow row, DvDataGridColumn column) : DvDataGridCell(grid, row, column)
    {
        /// <summary>그림 맞춤. null = 열 값.</summary>
        public DvPictureScaleMode? ScaleMode { get; set => Set(ref field, value); }

        internal DvPictureScaleMode EffScaleMode => ScaleMode ?? ((DvDataGridImageColumn)Column).ScaleMode;

        // shortcut: 같은 Image 객체의 픽셀을 나중에 고치면 예전 그림이 남는다, 그런 사용이 생기면 원본에서 새 Image 를 넣게 안내하거나 캐시를 비우는 메서드를
        private static readonly ConditionalWeakTable<Image, SKImage> images = new();

        /// <inheritdoc/>
        protected internal override void OnDraw(SKCanvas canvas, DvTheme theme, SKRect bounds)
        {
            if (Value is not Image img) return;
            SKImage sk;
            try { sk = images.GetValue(img, DvAnimate.ToSKImage); }
            catch (Exception e) when (DvAnimate.IsBadImage(e)) { return; }   // 읽을 수 없는 그림은 비워 둔다
            var r = Grid.BoxRect(bounds);
            if (r.Width <= 0 || r.Height <= 0 || sk.Width == 0 || sk.Height == 0) return;
            float iw = sk.Width, ih = sk.Height, k = Math.Min(r.Width / iw, r.Height / ih);
            var dst = EffScaleMode switch
            {
                DvPictureScaleMode.Real => SKRect.Create(r.Left, r.Top, iw, ih),
                DvPictureScaleMode.CenterImage => SKRect.Create(r.MidX - iw / 2, r.MidY - ih / 2, iw, ih),
                DvPictureScaleMode.Zoom => SKRect.Create(r.MidX - iw * k / 2, r.MidY - ih * k / 2, iw * k, ih * k),
                _ => r,
            };
            canvas.Save();
            canvas.ClipRect(r);
            using var p = new SKPaint { IsAntialias = true };
            canvas.DrawImage(sk, dst, new SKSamplingOptions(SKFilterMode.Linear), p);
            canvas.Restore();
        }
    }

    /// <summary>체크 상자 셀. 값은 bool 또는 bool?.</summary>
    public class DvDataGridCheckBoxCell(DvDataGrid grid, DvDataGridRow row, DvDataGridColumn column) : DvDataGridCell(grid, row, column)
    {
        /// <summary>true 면 눌러도 바뀌지 않는다.</summary>
        public bool ReadOnly { get; set => Set(ref field, value); }
        /// <summary>상자 색. null = 열 값.</summary>
        public string? BoxColor { get; set => Set(ref field, Util.Normalize(value)); }
        /// <summary>켜짐 색. null = 열 값.</summary>
        public string? CheckColor { get; set => Set(ref field, Util.Normalize(value)); }

        internal string? EffBoxColor => BoxColor ?? ((DvDataGridCheckBoxColumn)Column).BoxColor;
        internal string? EffCheckColor => CheckColor ?? ((DvDataGridCheckBoxColumn)Column).CheckColor;

        /// <summary>셀 어디를 눌러도 바뀐다: null·꺼짐 → 켜짐, 켜짐 → 꺼짐.</summary>
        protected internal override void OnMouseClick(float x, float y) { if (!ReadOnly) Write(Value is not true); }

        /// <inheritdoc/>
        protected internal override void OnDraw(SKCanvas canvas, DvTheme theme, SKRect bounds)
        {
            var box = Grid.MarkBox(bounds, 20);   // DvCheckBox 기본 크기
            if (box.Width > 0) DvCheckBox.DrawCheck(canvas, theme, box, Value is true, Util.ToColor(EffBoxColor), Util.ToColor(EffCheckColor), Util.ToColor("white"), Grid.PxScale);
        }
    }

    /// <summary>글자 입력 셀. 값은 string.</summary>
    public class DvDataGridInputTextCell(DvDataGrid grid, DvDataGridRow row, DvDataGridColumn column) : DvDataGridCell(grid, row, column)
    {
        /// <summary>true 면 편집할 수 없다.</summary>
        public bool ReadOnly { get; set => Set(ref field, value); }

        /// <inheritdoc/>
        protected internal override string? DisplayText => Value as string ?? Value?.ToString();

        /// <inheritdoc/>
        protected internal override bool IsKeyboardInput => !ReadOnly && Enabled && Visible;

        /// <summary>글자 칸으로 편집한다. 터치 모드면 화면 키보드(열의 <see cref="DvDataGridInputTextColumn.KeyboardMode"/>).</summary>
        protected internal override void BeginEdit()
        {
            if (!IsKeyboardInput) return;
            if (!DvTheme.Current.TouchMode) BeginTextEdit(DisplayText ?? "", Write);
            else if (InputDialogs.Keyboard.ShowKeyboard(Column.HeaderText ?? "", ((DvDataGridInputTextColumn)Column).KeyboardMode, DisplayText) is { } s && Grid.IsLive(this)) Write(s);   // 창이 떠 있는 동안 행을 바꿔 끼웠으면 옛 셀에 쓰지 않는다
        }

        /// <inheritdoc/>
        protected internal override void OnDraw(SKCanvas canvas, DvTheme theme, SKRect bounds)
        {
            Grid.DrawInputBox(canvas, theme, bounds, Grid.InputObject == this, false);
            Grid.DrawCellText(canvas, DisplayText, Grid.TextRect(bounds), Grid.CellColor(this), ContentAlignment.MiddleLeft);
        }
    }

    /// <summary>숫자 입력 셀. 최솟값·최댓값·서식은 셀이 따로 가질 수 있다.</summary>
    /// <typeparam name="T">숫자 형식</typeparam>
    public class DvDataGridInputNumberCell<T>(DvDataGrid grid, DvDataGridRow row, DvDataGridColumn column) : DvDataGridCell(grid, row, column) where T : struct, INumber<T>, IMinMaxValue<T>
    {
        /// <summary>true 면 편집할 수 없다.</summary>
        public bool ReadOnly { get; set => Set(ref field, value); }
        /// <summary>최솟값. null = 열 값.</summary>
        public T? Minimum { get; set => Set(ref field, value); }
        /// <summary>최댓값. null = 열 값.</summary>
        public T? Maximum { get; set => Set(ref field, value); }
        /// <summary>값 서식. null = 열 값.</summary>
        /// <exception cref="ArgumentException">서식이 잘못되었을 때.</exception>
        public string? Format
        {
            get;
            set
            {
                Set(ref field, DvDataGridFormat.Number<T>(value));
            }
        }

        /// <summary>편집 중인 글자의 상태(편집 중이 아니면 None).</summary>
        public DvInputError Error => Grid.InputObject == this ? error : DvInputError.None;

        private DvInputError error;

        private DvDataGridInputNumberColumn<T> Col => (DvDataGridInputNumberColumn<T>)Column;
        internal T? EffMinimum => Minimum ?? Col.Minimum;
        internal T? EffMaximum => Maximum ?? Col.Maximum;
        internal string? EffFormat => Format ?? Col.Format;

        /// <inheritdoc/>
        protected internal override string? DisplayText => Fmt(Value, EffFormat);

        /// <inheritdoc/>
        protected internal override bool IsKeyboardInput => !ReadOnly && Enabled && Visible;

        /// <summary>
        /// 글자 칸으로 편집한다(칠 수 있는 글자·읽기 규칙은 <see cref="DvValueInputNumber{T}"/> 와 같음). 확정 때 숫자가 아니거나 범위 밖이면 쓰지 않는다.
        /// 터치 모드면 키패드(최솟값·최댓값).
        /// </summary>
        protected internal override void BeginEdit()
        {
            if (!IsKeyboardInput) return;
            if (DvTheme.Current.TouchMode)
            {
                if (InputDialogs.Keypad.ShowKeypad<T>(Column.HeaderText ?? "", Value is T v ? v : null, EffMinimum, EffMaximum) is { } k && Grid.IsLive(this)) Write(k);   // 글자 셀과 같음
                return;
            }
            T lo = EffMinimum ?? T.MinValue, hi = EffMaximum ?? T.MaxValue;
            var nf = CultureInfo.CurrentCulture.NumberFormat;
            error = DvInputError.None;
            BeginTextEdit(DisplayText ?? "",
                s => NumberText<T>.TryParse(s, out var n) && n >= lo && n <= hi && Write(n),
                c => NumberText<T>.Allow(c, T.IsNegative(lo), nf),
                s =>
                {
                    error = string.IsNullOrWhiteSpace(s) ? DvInputError.Empty : !NumberText<T>.TryParse(s, out var n) ? DvInputError.Unknown : n < lo || n > hi ? DvInputError.RangeOver : DvInputError.None;
                    Grid.Invalidate();
                });
        }

        /// <inheritdoc/>
        protected internal override void OnDraw(SKCanvas canvas, DvTheme theme, SKRect bounds)
        {
            Grid.DrawInputBox(canvas, theme, bounds, Grid.InputObject == this, Error != DvInputError.None);
            Grid.DrawCellText(canvas, DisplayText, Grid.TextRect(bounds), Grid.CellColor(this), ContentAlignment.MiddleRight);
        }
    }

    /// <summary>켜짐/꺼짐 입력 셀. 값은 bool.</summary>
    public class DvDataGridInputBoolCell(DvDataGrid grid, DvDataGridRow row, DvDataGridColumn column) : DvDataGridCell(grid, row, column)
    {
        /// <summary>true 면 눌러도 바뀌지 않는다.</summary>
        public bool ReadOnly { get; set => Set(ref field, value); }
        /// <summary>켜짐 글자. null = 열 값.</summary>
        public string? OnText { get; set => Set(ref field, value); }
        /// <summary>꺼짐 글자. null = 열 값.</summary>
        public string? OffText { get; set => Set(ref field, value); }

        internal string EffOnText => OnText ?? ((DvDataGridInputBoolColumn)Column).OnText;
        internal string EffOffText => OffText ?? ((DvDataGridInputBoolColumn)Column).OffText;

        /// <inheritdoc/>
        protected internal override string? DisplayText => Value is bool b ? (b ? EffOnText : EffOffText) : null;

        /// <summary>셀 상자 안 어디를 눌러도 뒤집힌다(<see cref="DvToggle"/> 처럼). bool? 속성의 null 은 켜짐이 된다.</summary>
        protected internal override void OnMouseClick(float x, float y)
        {
            var r = Grid.BoxRect(Bounds);
            if (ReadOnly || !(Value is bool || NullableEmpty) || !r.Contains(x + Bounds.Left, y + Bounds.Top)) return;
            Write(Value is not true);
        }

        /// <summary><see cref="DvToggle"/> 모양 스위치를 셀 가운데 그린다(기본 크기 36×20 비율, 칸이 작으면 줄인다). 글자는 그리지 않는다. 값이 없으면 손잡이가 가운데.</summary>
        protected internal override void OnDraw(SKCanvas canvas, DvTheme theme, SKRect bounds)
        {
            var r = Grid.BoxRect(bounds);
            float h = MathF.Min(20 * Grid.PxScale, r.Height), w = MathF.Min(h * 1.8F, r.Width);
            if (w <= 0 || h <= 0) return;
            var track = SKRect.Create(MathF.Round(r.MidX - w / 2F), MathF.Round(r.MidY - h / 2F), w, h);
            DvToggle.DrawSwitch(canvas, theme, track, Value is bool b ? (b ? 1 : 0) : 0.5F, Util.ToColor("border"), Util.ToColor("primary"), SKColors.Transparent, 0, Util.ToColor("white"),   // DvToggle 기본 색
                                ((DvDataGridInputBoolColumn)Column).EnableShadow);
        }
    }

    /// <summary>날짜·시간 입력 셀. 값은 DateTime.</summary>
    public class DvDataGridInputTimeCell(DvDataGrid grid, DvDataGridRow row, DvDataGridColumn column) : DvDataGridCell(grid, row, column)
    {
        /// <summary>true 면 편집할 수 없다.</summary>
        public bool ReadOnly { get; set => Set(ref field, value); }
        /// <summary>다루는 부분. null = 열 값.</summary>
        public DvDateTimeMode? Mode { get; set => Set(ref field, value); }
        /// <summary>날짜 서식. null = 열 값.</summary>
        public string? DateFormat { get; set => Set(ref field, DvDataGridFormat.Time(value)); }
        /// <summary>시각 서식. null = 열 값.</summary>
        public string? TimeFormat { get; set => Set(ref field, DvDataGridFormat.Time(value)); }
        /// <summary>서식 한 줄. null = 열 값.</summary>
        /// <exception cref="ArgumentException">서식이 잘못되었을 때.</exception>
        public string? Format { get; set => Set(ref field, DvDataGridFormat.Time(value)); }

        private DvDataGridInputTimeColumn Col => (DvDataGridInputTimeColumn)Column;
        internal DvDateTimeMode EffMode => Mode ?? Col.Mode;
        internal string EffDateFormat => DateFormat ?? Col.DateFormat;
        internal string EffTimeFormat => TimeFormat ?? Col.TimeFormat;
        internal string EffFormat => Format ?? Col.Format ?? EffMode switch
        {
            DvDateTimeMode.Date => EffDateFormat,
            DvDateTimeMode.Time => EffTimeFormat,
            _ => $"{EffDateFormat} {EffTimeFormat}",
        };

        /// <inheritdoc/>
        protected internal override string? DisplayText => Value is DateTime t ? t.ToString(EffFormat, CultureInfo.CurrentCulture) : null;

        /// <summary>날짜·시간 펼침 창을 연다(값이 DateTime 이거나, DateTime? 속성의 null 이면 지금 시각에서 시작). [선택] 하면 고른 값을 쓰고, 달라졌으면 ValueChanged.</summary>
        protected internal override void BeginEdit()
        {
            if (!ReadOnly && (Value is DateTime t ? t : NullableEmpty ? DateTime.Now : (DateTime?)null) is { } v0) OpenDateTimeDropDown(v0, EffMode, v => Write(v));
        }

        /// <inheritdoc/>
        protected internal override void OnDraw(SKCanvas canvas, DvTheme theme, SKRect bounds)
        {
            var box = Grid.DrawInputBox(canvas, theme, bounds, Grid.InputObject == this, false);
            var icon = new SKRect(Math.Max(box.Left, box.Right - MathF.Round(Math.Min(box.Height, Grid.TextPx * 1.6F))), box.Top, box.Right, box.Bottom);   // 아이콘 칸은 좁게(글자 자리 우선)
            Util.DrawIcon(canvas, EffMode == DvDateTimeMode.Time ? "fa-clock" : "fa-calendar-days", Grid.TextPx * 0.8F, icon, Util.ToColor("subtext"));
            var rt = Grid.TextRect(bounds); rt.Right = icon.Left;
            Grid.DrawCellText(canvas, DisplayText, rt, Grid.CellColor(this), ContentAlignment.MiddleLeft);
        }
    }

    /// <summary>색 입력 셀. 값은 <see cref="Color"/>.</summary>
    public class DvDataGridInputColorCell(DvDataGrid grid, DvDataGridRow row, DvDataGridColumn column) : DvDataGridCell(grid, row, column)
    {
        /// <summary>true 면 편집할 수 없다.</summary>
        public bool ReadOnly { get; set => Set(ref field, value); }
        /// <summary>색 글자 표기. null = 열 값.</summary>
        public DvColorCodeType? CodeType { get; set => Set(ref field, value); }

        internal DvColorCodeType EffCodeType => CodeType ?? ((DvDataGridInputColorColumn)Column).CodeType;

        // 시스템 색을 뺀 알려진 색의 ARGB → 이름(같은 색이 여럿이면 KnownColor 순서의 첫 이름)
        private static readonly Lazy<Dictionary<int, string>> Known = new(() =>
        {
            var d = new Dictionary<int, string>();
            foreach (var k in Enum.GetValues<KnownColor>())
            {
                var c = Color.FromKnownColor(k);
                if (!c.IsSystemColor) d.TryAdd(c.ToArgb(), c.Name);
            }
            return d;
        });

        /// <inheritdoc/>
        protected internal override string? DisplayText => Value is Color c ? Known.Value.TryGetValue(c.ToArgb(), out var n) ? n : EffCodeType switch
        {
            DvColorCodeType.ARGB => $"{c.A},{c.R},{c.G},{c.B}",
            DvColorCodeType.RGB => $"{c.R},{c.G},{c.B}",
            DvColorCodeType.CodeARGB => $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}",
            _ => $"#{c.R:X2}{c.G:X2}{c.B:X2}",
        } : null;

        /// <summary>색 펼침 창을 연다(값이 Color 이거나, Color? 속성의 null 이면 불투명 흰색에서 시작). [선택] 하면 고른 색에 원래 알파(null 이었으면 255)를 붙여 쓰고, 달라졌으면 ValueChanged.</summary>
        protected internal override void BeginEdit()
        {
            if (!ReadOnly && (Value is Color c ? c : NullableEmpty ? Color.White : (Color?)null) is { } c0) OpenColorDropDown(c0, v => Write(v));
        }

        /// <inheritdoc/>
        protected internal override void OnDraw(SKCanvas canvas, DvTheme theme, SKRect bounds)
        {
            var box = Grid.DrawInputBox(canvas, theme, bounds, Grid.InputObject == this, false);
            float s = Grid.PxScale, w = Math.Max(0, box.Height - 8 * s);
            var sw = SKRect.Create(MathF.Round(box.Right - 4 * s - w), MathF.Round(box.MidY - w / 2), w, w);   // 견본 색 사각형(오른쪽)
            if (Value is Color c && w > 0)
            {
                float cr = theme.CornerSmall * s / 2;
                using var p = new SKPaint { IsAntialias = true, Color = new SKColor(c.R, c.G, c.B, c.A) };
                canvas.DrawRoundRect(sw, cr, cr, p);
                p.Style = SKPaintStyle.Stroke; p.StrokeWidth = s; p.Color = Util.ToColor("border");   // 흰색·투명 견본도 보이게
                var so = sw; so.Inflate(-s / 2, -s / 2);
                canvas.DrawRoundRect(so, cr, cr, p);
            }
            var rt = Grid.TextRect(bounds); rt.Right = sw.Left - 2 * s;
            Grid.DrawCellText(canvas, DisplayText, rt, Grid.CellColor(this), ContentAlignment.MiddleLeft);
        }
    }

    /// <summary>콤보 입력 셀. 값은 아무것이나(항목 <see cref="DvDataGridInputComboItem.Value"/> 와 Equals 로 맞춘다).</summary>
    public class DvDataGridInputComboCell(DvDataGrid grid, DvDataGridRow row, DvDataGridColumn column) : DvDataGridCell(grid, row, column)
    {
        /// <summary>true 면 편집할 수 없다.</summary>
        public bool ReadOnly { get; set => Set(ref field, value); }
        /// <summary>항목. null = 열 값.</summary>
        public List<DvDataGridInputComboItem>? Items { get; set => Set(ref field, value); }
        /// <summary>글자 좌우 안쪽 여백. null = 열 값.</summary>
        public float? ItemPadding { get; set => Set(ref field, value); }
        /// <summary>글자 정렬. null = 열 값.</summary>
        public ContentAlignment? ContentAlignment { get; set => Set(ref field, value); }

        private DvDataGridInputComboColumn Col => (DvDataGridInputComboColumn)Column;
        internal List<DvDataGridInputComboItem> EffItems => Items ?? Col.Items;
        internal float EffItemPadding => ItemPadding ?? Col.ItemPadding;
        internal ContentAlignment EffContentAlignment => ContentAlignment ?? Col.ContentAlignment;

        /// <inheritdoc/>
        protected internal override string? DisplayText => EffItems.FirstOrDefault(i => i != null && Equals(i.Value, Value))?.Text;

        /// <summary>펼침 목록을 연다(항목 = 셀 Items ?? 열 Items 에 열의 Filter 적용). 고르면 그 항목의 Value 를 쓰고, 달라졌으면 ValueChanged.</summary>
        protected internal override void BeginEdit()
        {
            if (ReadOnly) return;
            var items = EffItems.Where(i => i != null && (Col.Filter?.Invoke(i) ?? true)).ToList();
            OpenComboDropDown(items, items.FirstOrDefault(i => Equals(i.Value, Value)), Col.ItemHeight, Col.MaximumViewCount, it => Write(it.Value));
        }

        /// <inheritdoc/>
        protected internal override void OnDraw(SKCanvas canvas, DvTheme theme, SKRect bounds)
        {
            var box = Grid.DrawInputBox(canvas, theme, bounds, Grid.InputObject == this, false);
            float s = Grid.PxScale, bw = Math.Min(((DvDataGridInputComboColumn)Column).ButtonWidth * s, box.Width / 2);
            var btn = new SKRect(Math.Max(box.Left, box.Right - bw), box.Top, box.Right, box.Bottom);
            Util.DrawIcon(canvas, Grid.InputObject == this ? "fa-chevron-up" : "fa-chevron-down", Grid.TextPx * 0.7F, btn, Util.ToColor("subtext"));   // DvComboBox 와 같은 펼침 표시
            var rt = Grid.TextRect(bounds); float ip = EffItemPadding * s;
            rt = new SKRect(rt.Left + ip, rt.Top, btn.Left - ip, rt.Bottom);
            var it = EffItems.FirstOrDefault(i => i != null && Equals(i.Value, Value));
            if (string.IsNullOrEmpty(it?.IconString)) Grid.DrawCellText(canvas, it?.Text, rt, Grid.CellColor(this), EffContentAlignment);
            else if (rt.Width > 0)   // 항목 아이콘 + 글자(펼침 목록과 같은 모양)
                Util.DrawTextIcon(canvas, it.Text, Grid.Family, Grid.TextPx, Grid.FontStyle, it.IconString, Grid.TextPx, DvIconPosition.Left, Util.DefaultIconGap(Grid.TextPx), rt, Grid.CellColor(this), EffContentAlignment, false);
        }
    }

    /// <summary>표의 서식 문자열을 넣을 때 확인한다(그릴 때 FormatException 이 나지 않도록). 비우면 null.</summary>
    internal static class DvDataGridFormat
    {
        /// <exception cref="ArgumentException">숫자 서식이 아닐 때.</exception>
        internal static string? Number<T>(string? value) where T : INumber<T> =>
            Check(value, "숫자", "0, 0.0, N1", f => T.Zero.ToString(f, CultureInfo.CurrentCulture));

        /// <exception cref="ArgumentException">날짜·시간 서식이 아닐 때.</exception>
        internal static string? Time(string? value) =>
            Check(value, "날짜·시간", "yyyy-MM-dd, HH:mm:ss", f => DateTime.MinValue.ToString(f, CultureInfo.CurrentCulture));

        private static string? Check(string? value, string kind, string example, Func<string?, string> probe)
        {
            value = Util.Normalize(value);
            try { _ = probe(value); }
            catch (FormatException) { throw new ArgumentException($"{kind} 서식이 아닙니다: \"{value}\" (예: {example})", nameof(value)); }
            return value;
        }
    }
}
