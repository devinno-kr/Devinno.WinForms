using System.ComponentModel;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 메뉴 한 칸. 누르면(왼쪽 클릭·Space) <see cref="Page"/> 를 그 TabControl(DvTablessControl 등)의 선택 페이지로 바꾼다.
    /// 그 페이지가 선택돼 있으면 <see cref="SelectedColor"/> 로 옅은 바탕과 <see cref="Indicator"/> 막대를 그리고 아이콘·글자도 그 색으로 칠한다.
    /// </summary>
    /// <remarks>선택 표시는 페이지의 표시 여부가 바뀔 때 다시 그린다. 코드로 SelectedTab 을 바꿔도 따라간다. <see cref="Page"/> 가 없으면 보통 버튼처럼 Click 만.</remarks>
    [ToolboxItem(true), DefaultProperty(nameof(Page)), Designer("Devinno.WinForms.Controls.DvNavItemDesigner, Devinno.WinForms")]
    public class DvNavItem : DvIconButton
    {
        #region Properties
        /// <summary>누르면 선택할 페이지. 이 페이지가 선택돼 있으면 이 항목이 선택된 것으로 그린다.</summary>
        [Category("Behavior"), Description("연결 페이지"), DefaultValue(null)]
        public TabPage? Page
        {
            get => page;
            set
            {
                if (page == value) return;
                if (page is not null) page.VisibleChanged -= PageVisibleChanged;
                page = value;
                if (page is not null) page.VisibleChanged += PageVisibleChanged;
                Invalidate();
            }
        }

        /// <summary><see cref="Page"/> 가 지금 선택돼 있는지.</summary>
        [Browsable(false)]
        public bool Selected => page?.Parent is TabControl tc && tc.SelectedTab == page;

        /// <summary>선택됐을 때 바탕·막대·아이콘·글자 색(색 문자열).</summary>
        [Category("Appearance"), Description("선택 색"), DefaultValue("primary")]
        public string? SelectedColor
        {
            get => selectedColor;
            set { value = Util.Normalize(value); if (selectedColor != value) { selectedColor = value; Invalidate(); } }
        }

        /// <summary>선택됐을 때 막대를 그을 가장자리.</summary>
        [Category("Appearance"), Description("선택 막대 위치"), DefaultValue(DvNavIndicator.Bottom)]
        public DvNavIndicator Indicator
        {
            get => indicator;
            set { if (indicator != value) { indicator = value; Invalidate(); } }
        }

        /// <summary>선택되지 않았을 때 아이콘·글자 색(색 문자열).</summary>
        [DefaultValue("subtext")]
        public new string? TextColor { get => base.TextColor; set => base.TextColor = value; }

        /// <inheritdoc cref="DvIconButton.IconSize"/>
        [DefaultValue(24)]
        public new int? IconSize { get => base.IconSize; set => base.IconSize = value; }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(60, 60);
        #endregion

        #region Member Variables
        private TabPage? page;
        private string? selectedColor = "primary";
        private DvNavIndicator indicator = DvNavIndicator.Bottom;
        #endregion

        #region Constructor
        /// <summary>DvNavItem 을 만든다.</summary>
        public DvNavItem()
        {
            base.TextColor = "subtext";
            base.IconSize = 24;
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnClick(EventArgs e)
        {
            if ((e is not MouseEventArgs m || m.Button == MouseButtons.Left) && page?.Parent is TabControl tc) tc.SelectedTab = page;   // 마우스면 왼쪽만(Space 는 EventArgs.Empty)
            base.OnClick(e);
        }

        /// <inheritdoc/>
        protected override SKColor ContentColor() => Util.ToColor(Selected ? selectedColor : TextColor);

        private protected override void DrawBehind(SKCanvas canvas, DvTheme theme, bool hover)
        {
            bool selected = Selected;
            if (!selected && !hover) return;
            var c = Util.ToColor(selected ? selectedColor : TextColor);
            if (c.Alpha == 0) return;
            float s = DpiScale, corner = theme.Corner * s;
            var rt = SKRect.Create(Width, Height);
            using var p = new SKPaint { IsAntialias = true, Color = c.WithAlpha((byte)(c.Alpha * (selected ? 0.14F : 0.06F))) };
            canvas.DrawRoundRect(rt, corner, corner, p);
            if (!selected || indicator == DvNavIndicator.None) return;

            // 가장자리 가운데 짧은 막대(변 길이의 40%), 끝은 둥글게
            float t = 3 * s, w = Width * 0.4F, h = Height * 0.4F;
            var bar = indicator switch
            {
                DvNavIndicator.Left => SKRect.Create(0, (Height - h) / 2, t, h),
                DvNavIndicator.Right => SKRect.Create(Width - t, (Height - h) / 2, t, h),
                DvNavIndicator.Top => SKRect.Create((Width - w) / 2, 0, w, t),
                _ => SKRect.Create((Width - w) / 2, Height - t, w, t),
            };
            p.Color = c;
            canvas.DrawRoundRect(bar, t / 2, t / 2, p);
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing && page is not null) page.VisibleChanged -= PageVisibleChanged;
            base.Dispose(disposing);
        }
        #endregion

        #region Method
        private void PageVisibleChanged(object? sender, EventArgs e) => Invalidate();
        #endregion
    }
}
