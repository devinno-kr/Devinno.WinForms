using System.ComponentModel;
using System.Runtime.InteropServices;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;

namespace Devinno.WinForms.Containers
{
    /// <summary>
    /// 자식이 넘치면 스크롤되는 컨테이너. 스크롤은 WinForms <see cref="Panel"/>(AutoScroll) 그대로이고, 스크롤바는 Windows 막대를 테마 밝기(다크·라이트)에 맞춘다.
    /// </summary>
    /// <remarks>
    /// 디자이너에서도 막대로 스크롤해 자식을 놓을 수 있고, 스크롤된 채 저장해도 자식 위치는 스크롤 전 기준으로 저장된다(Panel 디자이너).
    /// 휠·막대·Tab 으로 화면 밖 컨트롤에 포커스가 가면 보이도록 스크롤하는 것도 Panel 동작이다.
    /// 막대 색을 테마 색으로 정할 수는 없다(Windows 막대를 다시 그리는 공식 방법이 없다). 다크 막대는 문서화되지 않은 테마 이름(DarkMode_Explorer)을 쓴다.
    /// </remarks>
    [ToolboxItem(true)]
    public class DvScrollablePanel : Panel
    {
        #region Properties
        /// <summary>바탕 색(색 문자열). 비우면 칠하지 않는다(부모가 보인다).</summary>
        [Category("Appearance"), Description("바탕 색"), DefaultValue(null)]
        public string? BackgroundColor
        {
            get => backgroundColor;
            set { value = Util.Normalize(value); if (backgroundColor != value) { backgroundColor = value; OnBackColorChanged(EventArgs.Empty); Invalidate(true); } }
        }

        /// <summary>자식이 넘치면 스크롤. 기본 true.</summary>
        [DefaultValue(true)]
        public override bool AutoScroll { get => base.AutoScroll; set => base.AutoScroll = value; }

        /// <summary>자식이 물려받는 바탕색 = 불투명 바탕 색. 바탕이 없으면 부모 바탕색. 직접 정하지 않는다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color BackColor
        {
            get
            {
                var c = Util.ToColor(backgroundColor);
                return c.Alpha > 0 ? Color.FromArgb(255, c.Red, c.Green, c.Blue) : Parent?.BackColor ?? SystemColors.Control;   // 자식 바탕은 불투명이어야 한다
            }
            set { }
        }

        /// <summary>쓰지 않는다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color ForeColor { get => base.ForeColor; set => base.ForeColor = value; }

        /// <summary>쓰지 않는다(Windows 테두리는 테마와 맞지 않는다). 테두리가 필요하면 DvPanel·DvGroupBox 로 감싼다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new BorderStyle BorderStyle { get => base.BorderStyle; set => base.BorderStyle = value; }
        #endregion

        #region Member Variables
        private string? backgroundColor;
        private Point lastScroll;
        #endregion

        #region Constructor
        /// <summary>DvScrollablePanel 을 만든다.</summary>
        public DvScrollablePanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoScroll = true;
            HandleCreated += (_, _) => DvTheme.CurrentChanged += OnThemeChanged;
            HandleDestroyed += (_, _) => DvTheme.CurrentChanged -= OnThemeChanged;
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyScrollBarTheme();
        }

        /// <summary>바탕: 부모를 대신 그려 채운다(바탕 색은 <see cref="OnPaint"/> 가 칠한다. 부모 대신 그리기에서 건너뛰어도 칠해지도록).</summary>
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Parent is null) { base.OnPaintBackground(e); return; }
            ParentPaint.PaintBackground(this, e, InvokePaintBackground, InvokePaint);
        }

        /// <inheritdoc/>
        protected override void OnPaint(PaintEventArgs e)
        {
            var c = Util.ToColor(backgroundColor);
            if (c.Alpha > 0) { using var b = new SolidBrush(Color.FromArgb(c.Alpha, c.Red, c.Green, c.Blue)); e.Graphics.FillRectangle(b, ClientRectangle); }
            base.OnPaint(e);
        }

        /// <inheritdoc/>
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            // 스크롤은 화면을 복사해 옮긴다. 바탕이 비치면 부모 무늬가 같이 밀리므로 위치가 바뀌면 전부 다시 그린다
            if (AutoScrollPosition != lastScroll)
            {
                lastScroll = AutoScrollPosition;
                if (Util.ToColor(backgroundColor).Alpha < 255) Invalidate(true);
            }
        }
        #endregion

        #region Method
        private void ApplyScrollBarTheme()
        {
            SetWindowTheme(Handle, DvTheme.Current.IsDark ? "DarkMode_Explorer" : "Explorer", null);
        }

        private void OnThemeChanged(object? sender, EventArgs e)
        {
            ApplyScrollBarTheme();
            OnBackColorChanged(EventArgs.Empty);
            Invalidate(true);
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string? subAppName, string? subIdList);
        #endregion
    }
}
