using System.ComponentModel;

namespace Devinno.WinForms.Datas
{
    /// <summary><see cref="Controls.DvListBox"/>·<see cref="Controls.DvComboBox"/> 의 항목 하나.</summary>
    /// <remarks>실행 중에 값을 바꿨으면 그 컨트롤의 Invalidate 를 부른다.</remarks>
    [TypeConverter(typeof(DesignerItemConverter))]
    public class DvListItem
    {
        /// <summary>글자.</summary>
        [Description("글자"), DefaultValue(null)] public string? Text { get; set; }

        /// <summary>아이콘(예: <c>"fa-gear"</c>).</summary>
        [Description("아이콘(예: fa-gear)"), DefaultValue(null)] public string? IconString { get; set; }

        /// <summary>사용자 데이터(코드에서 넣는다).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public object? Tag { get; set; }

        /// <inheritdoc/>
        public override string ToString() => string.IsNullOrEmpty(Text) ? "(빈 항목)" : Text;
    }

    /// <summary>목록 항목 이벤트의 인자.</summary>
    public class DvListItemEventArgs(int index, DvListItem item) : EventArgs
    {
        /// <summary>항목의 Items 안 위치.</summary>
        public int Index { get; } = index;

        /// <summary>항목.</summary>
        public DvListItem Item { get; } = item;
    }

    /// <summary><see cref="Controls.DvTreeView"/> 의 노드 하나. 아래 노드가 있으면 펼침 단추가 붙는다.</summary>
    /// <remarks>실행 중에 값을 바꿨으면 트리뷰의 Invalidate 를 부른다.</remarks>
    [TypeConverter(typeof(DesignerItemConverter))]
    public class DvTreeNode
    {
        /// <summary>글자.</summary>
        [Description("글자"), DefaultValue(null)] public string? Text { get; set; }

        /// <summary>아이콘(예: <c>"fa-folder"</c>).</summary>
        [Description("아이콘(예: fa-folder)"), DefaultValue(null)] public string? IconString { get; set; }

        /// <summary>아래 노드를 펼쳐 보일지.</summary>
        [Description("아래 노드를 펼쳐 보일지"), DefaultValue(false)] public bool Expanded { get; set; }

        /// <summary>아래 노드.</summary>
        [Description("아래 노드"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvTreeNode> Nodes { get => nodes; set => nodes = value ?? []; }

        /// <summary>사용자 데이터(코드에서 넣는다).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public object? Tag { get; set; }

        private List<DvTreeNode> nodes = [];

        /// <inheritdoc/>
        public override string ToString() => string.IsNullOrEmpty(Text) ? "(빈 노드)" : Text;
    }

    /// <summary>트리 노드 이벤트의 인자.</summary>
    public class DvTreeNodeEventArgs(DvTreeNode node) : EventArgs
    {
        /// <summary>노드.</summary>
        public DvTreeNode Node { get; } = node;
    }
}
