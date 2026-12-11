using System.ComponentModel;

namespace Devinno.WinForms.Containers
{
    /// <summary>
    /// 탭 머리 없는 TabControl. 페이지를 여러 장 담고 고른 한 장만 컨트롤 전체에 보인다(화면 전환용).
    /// 디자이너에서도 탭이 없다. 페이지는 속성 창의 <see cref="SelectedTab"/> 으로 바꿔 보고, 추가·삭제는 TabControl 의 "탭 추가/제거"·TabPages 로 한다.
    /// 전환은 TabControl 그대로 <see cref="SelectedTab"/>·<see cref="TabControl.SelectedIndex"/>·<see cref="TabControl.SelectTab(string)"/>.
    /// </summary>
    /// <remarks>
    /// 페이지가 컨트롤 전체를 덮으므로 디자이너에서 이 컨트롤 자체는 페이지를 고른 뒤 Esc, 또는 속성 창 위 목록으로 고른다.
    /// 페이지 바탕은 부모(폼·카드) 색을 물려받는다. 그래서 페이지의 UseVisualStyleBackColor 는 끈다.
    /// 키보드(Ctrl+Tab, Ctrl+PageUp/PageDown, 방향키)로는 페이지가 넘어가지 않는다.
    /// </remarks>
    [ToolboxItem(true)]
    public class DvTablessControl : TabControl
    {
        #region Properties
        /// <summary>보이는 페이지. 속성 창에서는 이 컨트롤의 페이지만 고를 수 있다.</summary>
        [Category("Behavior"), Description("보이는 페이지"), Browsable(true), EditorBrowsable(EditorBrowsableState.Always),
         DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden), TypeConverter(typeof(OwnPageConverter))]   // 저장은 TabControl 의 SelectedIndex 가 한다
        public new TabPage? SelectedTab
        {
            get => base.SelectedTab;
            set => base.SelectedTab = value;
        }

        /// <summary>페이지가 물려받는 바탕색 = 부모 바탕색. 직접 정하지 않는다(TabControl 은 시스템 색으로 고정해 둔다).</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color BackColor
        {
            get => Parent?.BackColor ?? SystemColors.Control;
            set { }
        }

        /// <inheritdoc/>
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.Style |= 0x0200;   // TCS_MULTILINE: 탭이 넘쳐도 좌우 화살표(up-down) 창이 페이지 위에 생기지 않게
                return cp;
            }
        }
        #endregion

        #region Constructor
        /// <summary>DvTablessControl 을 만든다.</summary>
        public DvTablessControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);   // 탭을 그리지 않으니 바탕(부모 색)만. 페이지가 없을 때 Windows 흰 바탕이 보이지 않게
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnControlAdded(ControlEventArgs e)
        {
            if (e.Control is TabPage p)
            {
                p.UseVisualStyleBackColor = false;
                p.HandleCreated += OnPageHandleCreated;   // 디자이너가 만든 코드는 Controls.Add 뒤에 UseVisualStyleBackColor = true 를 넣는다
            }
            base.OnControlAdded(e);
        }

        /// <inheritdoc/>
        protected override void OnControlRemoved(ControlEventArgs e)
        {
            if (e.Control is TabPage p) p.HandleCreated -= OnPageHandleCreated;
            base.OnControlRemoved(e);
        }

        /// <inheritdoc/>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            // TabControl 은 페이지 안 컨트롤에서 온 Ctrl+Tab·Ctrl+PageUp/PageDown 으로도 페이지를 넘긴다 → 넘기지 않고 그 컨트롤에 그대로 둔다
            if (e.Control && e.KeyCode is Keys.Tab or Keys.PageUp or Keys.PageDown) return;
            // 이 컨트롤 자체에 포커스가 있을 때 방향키·Home·End 는 보이지 않는 탭을 옮긴다
            if (Focused && e.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End) e.Handled = true;
            base.OnKeyDown(e);
        }

        /// <inheritdoc/>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x1328) return;   // TCM_ADJUSTRECT: 사각형을 그대로 두면 페이지 영역 = 컨트롤 전체
            base.WndProc(ref m);
        }
        #endregion

        #region Method
        private void OnPageHandleCreated(object? sender, EventArgs e) => ((TabPage)sender!).UseVisualStyleBackColor = false;
        #endregion

        // 속성 창 목록에 폼의 모든 TabPage 대신 이 컨트롤의 페이지만
        private sealed class OwnPageConverter() : ReferenceConverter(typeof(TabPage))
        {
            protected override bool IsValueAllowed(ITypeDescriptorContext context, object value)
                => context.Instance is DvTablessControl t && value is TabPage p && p.Parent == t;
        }
    }
}
