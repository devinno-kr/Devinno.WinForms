using System.ComponentModel;
using System.Runtime.CompilerServices;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;

namespace Devinno.WinForms.Menus
{
    /// <summary>
    /// 테마로 그리는 메뉴 막대. 표준 <see cref="MenuStrip"/> 이라 VS 메뉴 편집기를 그대로 쓴다.
    /// 펼침 항목에는 <see cref="SetIcon"/> 으로 아이콘 문자열(예: fa-floppy-disk)을 붙인다(글자색으로 칠함, <see cref="ToolStripItem.Image"/> 보다 우선).
    /// </summary>
    [ToolboxItem(true), ProvideProperty("Icon", typeof(ToolStripItem))]
    public class DvMenuStrip : MenuStrip, IExtenderProvider, IMenuColors
    {
        #region Member Variables
        private readonly ConditionalWeakTable<ToolStripItem, string> icons = new();
        private string? backgroundColor, textColor = "text";
        private Font? font;   // 테마로 만든 글꼴(테마가 바뀌면 새로 만들고 이전 것을 지운다)
        #endregion

        #region Constructor
        /// <summary>DvMenuStrip 을 만든다.</summary>
        public DvMenuStrip()
        {
            base.Renderer = new MenuRenderer(GetIcon, this);
            MenuCommon.ApplyTheme(this, this, ref font);
            HandleCreated += (_, _) => DvTheme.CurrentChanged += OnThemeChanged;
            HandleDestroyed += (_, _) => DvTheme.CurrentChanged -= OnThemeChanged;
        }
        #endregion

        #region Properties
        /// <summary>막대 바탕색(색 문자열, 예: primary). 비우면 테마 바탕(surface). 펼침 창은 늘 테마 색.</summary>
        [Category("Appearance"), Description("막대 바탕색"), DefaultValue(null)]
        public string? BackgroundColor
        {
            get => backgroundColor;
            set { value = Util.Normalize(value); if (backgroundColor != value) { backgroundColor = value; MenuCommon.ApplyColors(this, this); } }
        }

        /// <summary>막대 글자색(색 문자열). 펼침 창은 늘 테마 색.</summary>
        [Category("Appearance"), Description("막대 글자색"), DefaultValue("text")]
        public string? TextColor
        {
            get => textColor;
            set { value = Util.Normalize(value); if (textColor != value) { textColor = value; MenuCommon.ApplyColors(this, this); } }
        }

        string? IMenuColors.BackFor(ToolStrip? strip) => strip == this ? backgroundColor : null;
        string? IMenuColors.TextFor(ToolStrip? strip) => strip == this ? textColor : null;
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
        bool IExtenderProvider.CanExtend(object extendee) => extendee is ToolStripMenuItem mi && mi.Owner is ToolStripDropDown && MenuCommon.Under(mi, this);

        /// <summary>펼침 항목의 아이콘(아이콘 문자열, 예: fa-floppy-disk). 글자 크기·글자색으로 그린다.</summary>
        /// <param name="item">이 메뉴의 펼침 항목</param>
        [Category("Appearance"), Description("메뉴 항목 아이콘"), DefaultValue(null)]
        public string? GetIcon(ToolStripItem item) => MenuCommon.GetIcon(icons, item);

        /// <summary>펼침 항목의 아이콘을 정한다. 비우면 <see cref="ToolStripItem.Image"/>(없으면 글자만).</summary>
        /// <param name="item">이 메뉴의 펼침 항목</param>
        /// <param name="icon">아이콘 문자열(예: fa-floppy-disk)</param>
        public void SetIcon(ToolStripItem item, string? icon) => MenuCommon.SetIcon(icons, item, icon);

        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnItemAdded(ToolStripItemEventArgs e)
        {
            base.OnItemAdded(e);
            if (e.Item is ToolStripDropDownItem d) MenuCommon.Hook(d.DropDown);
        }

        /// <inheritdoc/>
        protected override void OnItemRemoved(ToolStripItemEventArgs e)
        {
            base.OnItemRemoved(e);
            if (e.Item is ToolStripDropDownItem d) MenuCommon.Unhook(d.DropDown);
        }

        private void OnThemeChanged(object? sender, EventArgs e) => MenuCommon.ApplyTheme(this, this, ref font);

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DvTheme.CurrentChanged -= OnThemeChanged;
                font?.Dispose(); font = null;
            }
            base.Dispose(disposing);
        }
        #endregion
    }
}
