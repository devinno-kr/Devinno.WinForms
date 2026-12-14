using System.ComponentModel;
using System.Runtime.CompilerServices;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;

namespace Devinno.WinForms.Menus
{
    /// <summary>
    /// 테마로 그리는 오른쪽 클릭 메뉴. 표준 <see cref="ContextMenuStrip"/> 이라 VS 메뉴 편집기·컨트롤의 ContextMenuStrip 속성을 그대로 쓴다.
    /// 항목에는 <see cref="SetIcon"/> 으로 아이콘 문자열(예: fa-copy)을 붙인다(글자색으로 칠함, <see cref="ToolStripItem.Image"/> 보다 우선).
    /// </summary>
    [ToolboxItem(true), ProvideProperty("Icon", typeof(ToolStripItem))]
    public class DvContextMenuStrip : ContextMenuStrip, IExtenderProvider, IMenuColors
    {
        #region Member Variables
        private readonly ConditionalWeakTable<ToolStripItem, string> icons = new();
        private string? backgroundColor, textColor = "text";
        private Font? font;   // 테마로 만든 글꼴(테마가 바뀌면 새로 만들고 이전 것을 지운다)
        #endregion

        #region Constructor
        /// <summary>DvContextMenuStrip 을 만든다.</summary>
        public DvContextMenuStrip() => Init();

        /// <summary>DvContextMenuStrip 을 만들어 <paramref name="container"/> 에 넣는다(디자이너가 쓰는 생성자).</summary>
        public DvContextMenuStrip(IContainer container) : base(container) => Init();

        private void Init()
        {
            base.Renderer = new MenuRenderer(GetIcon, this);
            MenuCommon.ApplyTheme(this, this, ref font);
            DvTheme.Watch(this, OnThemeChanged);
        }
        #endregion

        #region Properties
        /// <summary>바탕색(색 문자열, 예: primary). 하위 펼침 창에도 쓴다. 비우면 테마 바탕(surface.ev3).</summary>
        [Category("Appearance"), Description("바탕색"), DefaultValue(null)]
        public string? BackgroundColor
        {
            get => backgroundColor;
            set { value = Util.Normalize(value); if (backgroundColor != value) { backgroundColor = value; MenuCommon.ApplyColors(this, this); } }
        }

        /// <summary>글자색(색 문자열). 하위 펼침 창에도 쓴다. 단축키 글자·화살표는 subtext.</summary>
        [Category("Appearance"), Description("글자색"), DefaultValue("text")]
        public string? TextColor
        {
            get => textColor;
            set { value = Util.Normalize(value); if (textColor != value) { textColor = value; MenuCommon.ApplyColors(this, this); } }
        }

        string? IMenuColors.BackFor(ToolStrip? strip) => backgroundColor;
        string? IMenuColors.TextFor(ToolStrip? strip) => textColor;
        #endregion

        #region Hidden
        /// <summary>쓰지 않는다. 테마 색으로 그린다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new Color BackColor { get => base.BackColor; set => base.BackColor = value; }
        /// <summary>쓰지 않는다. 테마 색으로 그린다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new Color ForeColor { get => base.ForeColor; set => base.ForeColor = value; }
        /// <summary>쓰지 않는다. 테마 글꼴로 그린다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [System.Diagnostics.CodeAnalysis.AllowNull] public override Font Font { get => base.Font; set => base.Font = value; }
        /// <summary>쓰지 않는다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new ToolStripRenderMode RenderMode { get => base.RenderMode; set => base.RenderMode = value; }
        /// <summary>쓰지 않는다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new ToolStripRenderer Renderer { get => base.Renderer; set => base.Renderer = value; }
        #endregion

        #region Icon (확장 속성)
        /// <inheritdoc/>
        bool IExtenderProvider.CanExtend(object extendee) => extendee is ToolStripMenuItem mi && MenuCommon.Under(mi, this);

        /// <summary>항목의 아이콘(아이콘 문자열, 예: fa-copy). 글자 크기·글자색으로 그린다.</summary>
        /// <param name="item">이 메뉴의 항목</param>
        [Category("Appearance"), Description("메뉴 항목 아이콘"), DefaultValue(null)]
        public string? GetIcon(ToolStripItem item) => MenuCommon.GetIcon(icons, item);

        /// <summary>항목의 아이콘을 정한다. 비우면 <see cref="ToolStripItem.Image"/>(없으면 글자만).</summary>
        /// <param name="item">이 메뉴의 항목</param>
        /// <param name="icon">아이콘 문자열(예: fa-copy)</param>
        public void SetIcon(ToolStripItem item, string? icon) => MenuCommon.SetIcon(icons, item, icon);

        #endregion

        #region Override
        // 띄우기 직전: 핸들이 없던 동안 바뀐 테마를 반영하고, 처리기가 항목을 채운 뒤 높이를 맞춘다
        /// <inheritdoc/>
        protected override void OnOpening(CancelEventArgs e)
        {
            MenuCommon.ApplyTheme(this, this, ref font);
            base.OnOpening(e);
            MenuCommon.Prepare(this);
        }

        // 폼이 최소화되면 Windows 가 메뉴를 숨겼다가 복원할 때 다시 보인다(그 사이 Close() 는 듣지 않는다). 다시 보이면 닫는다.
        // 숨길 때 닫으면 WinForms 메뉴 상태가 어긋나 다음에 여는 메뉴가 바로 닫힌다
        /// <inheritdoc/>
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x18 && m.WParam != 0 && m.LParam == 3) BeginInvoke(() => Close(ToolStripDropDownCloseReason.AppFocusChange));   // WM_SHOWWINDOW, SW_PARENTOPENING
        }

        private void OnThemeChanged() => MenuCommon.ApplyTheme(this, this, ref font);

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing) { font?.Dispose(); font = null; }
            base.Dispose(disposing);
        }
        #endregion
    }
}
