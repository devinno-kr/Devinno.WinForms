using System.ComponentModel;
using Devinno.WinForms.Utils;

namespace Devinno.WinForms.Datas
{
    /// <summary>표 셀 마우스 이벤트의 인자. X, Y 는 셀 왼쪽 위 기준 px.</summary>
    public class DvDataGridCellMouseEventArgs(DvDataGridCell cell, float x, float y) : EventArgs
    {
        /// <summary>셀.</summary>
        public DvDataGridCell Cell { get; } = cell;
        /// <summary>셀 왼쪽 위 기준 X(px).</summary>
        public float X { get; } = x;
        /// <summary>셀 왼쪽 위 기준 Y(px).</summary>
        public float Y { get; } = y;
    }

    /// <summary>표 열 머리글 마우스 이벤트의 인자. X, Y 는 열 머리글 왼쪽 위 기준 px.</summary>
    public class DvDataGridColumnMouseEventArgs(DvDataGridColumn column, float x, float y) : EventArgs
    {
        /// <summary>열.</summary>
        public DvDataGridColumn Column { get; } = column;
        /// <summary>머리글 왼쪽 위 기준 X(px).</summary>
        public float X { get; } = x;
        /// <summary>머리글 왼쪽 위 기준 Y(px).</summary>
        public float Y { get; } = y;
    }

    /// <summary>표 셀 이벤트의 인자.</summary>
    public class DvDataGridCellEventArgs(DvDataGridCell cell) : EventArgs
    {
        /// <summary>셀.</summary>
        public DvDataGridCell Cell { get; } = cell;
    }

    /// <summary>셀 값이 사용자 조작으로 바뀌었을 때의 인자.</summary>
    public class DvDataGridValueChangedEventArgs(DvDataGridCell cell, object? oldValue, object? newValue) : EventArgs
    {
        /// <summary>셀.</summary>
        public DvDataGridCell Cell { get; } = cell;
        /// <summary>바뀌기 전 값.</summary>
        public object? OldValue { get; } = oldValue;
        /// <summary>바뀐 값.</summary>
        public object? NewValue { get; } = newValue;
    }

    /// <summary>날짜·시간 펼침 창이 열리기 직전의 인자. <see cref="CancelEventArgs.Cancel"/> 하면 기본 창을 열지 않고, 대신 고른 값을 <see cref="Result"/> 로 돌려준다.</summary>
    public class DvDataGridDateTimeDropDownOpeningEventArgs(DvDataGridCell cell, Rectangle bounds, DateTime value, DvDateTimeMode mode, Action<DateTime> result) : CancelEventArgs
    {
        /// <summary>셀.</summary>
        public DvDataGridCell Cell { get; } = cell;
        /// <summary>셀 사각형(화면 좌표).</summary>
        public Rectangle Bounds { get; } = bounds;
        /// <summary>지금 값.</summary>
        public DateTime Value { get; } = value;
        /// <summary>다루는 부분.</summary>
        public DvDateTimeMode Mode { get; } = mode;
        /// <summary>Cancel 한 쪽이 고른 값을 돌려주는 곳(그리드가 기록하고 ValueChanged 를 낸다).</summary>
        /// <remarks>UI 스레드에서 불러야 한다: 이벤트 처리 중에, 또는 그 뒤에 부르려면 UI 스레드로 넘겨서(<see cref="Control.BeginInvoke(Delegate)"/> 등).</remarks>
        public Action<DateTime> Result { get; } = result;
    }

    /// <summary>색 펼침 창이 열리기 직전의 인자. <see cref="CancelEventArgs.Cancel"/> 하면 기본 창을 열지 않고, 대신 고른 값을 <see cref="Result"/> 로 돌려준다.</summary>
    public class DvDataGridColorDropDownOpeningEventArgs(DvDataGridCell cell, Rectangle bounds, Color value, Action<Color> result) : CancelEventArgs
    {
        /// <summary>셀.</summary>
        public DvDataGridCell Cell { get; } = cell;
        /// <summary>셀 사각형(화면 좌표).</summary>
        public Rectangle Bounds { get; } = bounds;
        /// <summary>지금 값.</summary>
        public Color Value { get; } = value;
        /// <summary>Cancel 한 쪽이 고른 값을 돌려주는 곳(그리드가 기록하고 ValueChanged 를 낸다).</summary>
        /// <remarks>UI 스레드에서 불러야 한다: 이벤트 처리 중에, 또는 그 뒤에 부르려면 UI 스레드로 넘겨서(<see cref="Control.BeginInvoke(Delegate)"/> 등).</remarks>
        public Action<Color> Result { get; } = result;
    }

    /// <summary>콤보 펼침 창이 열리기 직전의 인자. <see cref="CancelEventArgs.Cancel"/> 하면 기본 창을 열지 않고, 대신 고른 항목을 <see cref="Result"/> 로 돌려준다.</summary>
    public class DvDataGridComboDropDownOpeningEventArgs(DvDataGridCell cell, Rectangle bounds, IReadOnlyList<DvDataGridInputComboItem> items, DvDataGridInputComboItem? selectedItem,
                                                         float itemHeight, int maximumViewCount, Action<DvDataGridInputComboItem> result) : CancelEventArgs
    {
        /// <summary>셀.</summary>
        public DvDataGridCell Cell { get; } = cell;
        /// <summary>셀 사각형(화면 좌표).</summary>
        public Rectangle Bounds { get; } = bounds;
        /// <summary>보일 항목(열의 Filter 를 거친 것).</summary>
        public IReadOnlyList<DvDataGridInputComboItem> Items { get; } = items;
        /// <summary>지금 값과 맞는 항목. 없으면 null.</summary>
        public DvDataGridInputComboItem? SelectedItem { get; } = selectedItem;
        /// <summary>항목 높이(96 DPI 기준 px).</summary>
        public float ItemHeight { get; } = itemHeight;
        /// <summary>한 번에 보일 항목 수(-1 = 전체).</summary>
        public int MaximumViewCount { get; } = maximumViewCount;
        /// <summary>Cancel 한 쪽이 고른 항목을 돌려주는 곳(그리드가 기록하고 ValueChanged 를 낸다).</summary>
        /// <remarks>UI 스레드에서 불러야 한다: 이벤트 처리 중에, 또는 그 뒤에 부르려면 UI 스레드로 넘겨서(<see cref="Control.BeginInvoke(Delegate)"/> 등).</remarks>
        public Action<DvDataGridInputComboItem> Result { get; } = result;
    }
}
