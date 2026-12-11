using System.ComponentModel;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;

namespace Devinno.WinForms.Containers
{
    /// <summary>
    /// 자식을 행·열 칸에 배치하는 컨테이너. 배치는 WinForms <see cref="TableLayoutPanel"/> 그대로이고, 바탕만 테마에 맞춘다(비우면 부모가 보인다).
    /// </summary>
    /// <remarks>
    /// 행·열 크기(절대·백분율·자동), 칸 병합(ColumnSpan·RowSpan), 디자이너의 행·열 편집은 TableLayoutPanel 동작이다.
    /// 칸 경계선(CellBorderStyle)은 쓰지 않는다. 디자이너에서는 칸이 점선으로 보인다.
    /// 칸이 넘쳐 스크롤이 필요하면 <see cref="DvScrollablePanel"/> 로 감싼다.
    /// </remarks>
    [ToolboxItem(true)]
    public class DvTableLayoutPanel : TableLayoutPanel
    {
        #region Properties
        /// <summary>바탕 색(색 문자열). 비우면 칠하지 않는다(부모가 보인다).</summary>
        [Category("Appearance"), Description("바탕 색"), DefaultValue(null)]
        public string? BackgroundColor
        {
            get => backgroundColor;
            set { value = Util.Normalize(value); if (backgroundColor != value) { backgroundColor = value; OnBackColorChanged(EventArgs.Empty); Invalidate(true); } }
        }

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

        /// <summary>쓰지 않는다(Windows 선은 테마와 맞지 않는다).</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new TableLayoutPanelCellBorderStyle CellBorderStyle { get => base.CellBorderStyle; set => base.CellBorderStyle = value; }
        #endregion

        #region Member Variables
        private string? backgroundColor;
        #endregion

        #region Constructor
        /// <summary>DvTableLayoutPanel 을 만든다.</summary>
        public DvTableLayoutPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            HandleCreated += (_, _) => DvTheme.CurrentChanged += OnThemeChanged;
            HandleDestroyed += (_, _) => DvTheme.CurrentChanged -= OnThemeChanged;
        }
        #endregion

        #region Override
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
        #endregion

        #region Method
        private void OnThemeChanged(object? sender, EventArgs e)
        {
            OnBackColorChanged(EventArgs.Empty);
            Invalidate(true);
        }
        #endregion
    }
}
