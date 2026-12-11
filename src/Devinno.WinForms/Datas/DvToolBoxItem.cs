using System.ComponentModel;

namespace Devinno.WinForms.Datas
{
    /// <summary><see cref="Controls.DvToolBox"/> 의 카테고리: 머리 행과 그 아래 항목들. 머리 행을 누르면 펼치고 접는다.</summary>
    [TypeConverter(typeof(DesignerItemConverter))]
    public class DvToolBoxCategory
    {
        /// <summary>머리 행 글자.</summary>
        [Description("머리 행 글자"), DefaultValue(null)] public string? Text { get; set; }

        /// <summary>머리 행 아이콘(예: <c>"fa-folder"</c>).</summary>
        [Description("머리 행 아이콘(예: fa-folder)"), DefaultValue(null)] public string? IconString { get; set; }

        /// <summary>항목을 펼쳐 보일지.</summary>
        [Description("항목을 펼쳐 보일지"), DefaultValue(true)] public bool Expanded { get; set; } = true;

        /// <summary>항목. 코드로 바꿨으면 툴박스의 <see cref="Control.Invalidate()"/> 를 부른다.</summary>
        [Description("항목"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvToolBoxItem> Items { get => items; set => items = value ?? []; }

        private List<DvToolBoxItem> items = [];

        /// <inheritdoc/>
        public override string ToString() => string.IsNullOrEmpty(Text) ? "(빈 카테고리)" : Text;
    }

    /// <summary><see cref="Controls.DvToolBox"/> 의 항목 하나. 끌어다 놓으면 이 객체가 그대로 넘어간다.</summary>
    [TypeConverter(typeof(DesignerItemConverter))]
    public class DvToolBoxItem
    {
        /// <summary>글자.</summary>
        [Description("글자"), DefaultValue(null)] public string? Text { get; set; }

        /// <summary>아이콘(예: <c>"fa-gear"</c>).</summary>
        [Description("아이콘(예: fa-gear)"), DefaultValue(null)] public string? IconString { get; set; }

        /// <summary>사용자 데이터(코드에서 넣는다). 놓는 쪽이 항목을 구분할 때 쓴다.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public object? Tag { get; set; }

        /// <inheritdoc/>
        public override string ToString() => string.IsNullOrEmpty(Text) ? "(빈 항목)" : Text;
    }

    /// <summary><see cref="Controls.DvToolBox"/> 항목 이벤트의 인자.</summary>
    public class DvToolBoxItemEventArgs(DvToolBoxCategory category, DvToolBoxItem item) : EventArgs
    {
        /// <summary>항목이 속한 카테고리.</summary>
        public DvToolBoxCategory Category { get; } = category;

        /// <summary>항목.</summary>
        public DvToolBoxItem Item { get; } = item;
    }

    /// <summary><see cref="Controls.DvToolBox.ItemDown"/> 의 인자. <see cref="Drag"/> 를 true 로 두면 그 항목을 끌 수 있다.</summary>
    public class DvToolBoxItemDownEventArgs(DvToolBoxCategory category, DvToolBoxItem item) : DvToolBoxItemEventArgs(category, item)
    {
        /// <summary>true 면 포인터가 끌기 문턱을 넘을 때 <see cref="Control.DoDragDrop(object, DragDropEffects)"/> 를 시작한다(Copy). false 면 그 끌기는 스크롤.</summary>
        public bool Drag { get; set; }
    }
}
