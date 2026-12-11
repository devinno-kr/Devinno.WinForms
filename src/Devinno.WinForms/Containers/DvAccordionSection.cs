using System.ComponentModel;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Containers
{
    /// <summary>
    /// <see cref="DvAccordion"/> 의 칸 하나. 위쪽 머리 줄(아이콘·글자·펼침 표시)을 누르면 펼치거나 접고, 머리 줄 아래 몸통에 컨트롤을 담는다.
    /// 머리 줄과 몸통은 같은 표면색이다. 아코디언 안에서 접힌 칸끼리는 붙어서 구분선 하나로 이어지고, 무리의 맨 위·아래만 모서리가 둥글다.
    /// 접으면 높이가 머리 줄만큼 줄어들 뿐 자식은 그대로 있다. 펼쳤을 때 높이는 <see cref="ExpandedHeight"/> 로 기억한다.
    /// </summary>
    /// <remarks>디자이너에서는 아코디언의 "칸 추가"로 만든다. 머리 줄을 누르면 펼침이 바뀌고(저장·실행 취소됨), 아래 손잡이로 높이를 바꾼다.</remarks>
    [ToolboxItem(false), DefaultEvent(nameof(ExpandedChanged)),
     Designer("Devinno.WinForms.Containers.DvAccordionSectionDesigner, Devinno.WinForms")]
    public class DvAccordionSection : DvContainer
    {
        #region Properties
        /// <summary>표면 색(머리 줄·몸통, 색 문자열).</summary>
        [Category("Appearance"), Description("표면 색"), DefaultValue("surface.ev6")]
        public new string? BackgroundColor
        {
            get => base.BackgroundColor;
            set { base.BackgroundColor = value; OnBackColorChanged(EventArgs.Empty); Invalidate(true); }
        }

        /// <summary>테두리·구분선 색(색 문자열).</summary>
        [Category("Appearance"), Description("테두리 색"), DefaultValue("border.op5")]
        public string? BorderColor
        {
            get => borderColor;
            set { value = Util.Normalize(value); if (borderColor != value) { borderColor = value; Invalidate(); } }
        }

        /// <summary>머리 줄 아이콘(아이콘 문자열).</summary>
        [Category("Appearance"), Description("머리 줄 아이콘"), DefaultValue(null)]
        public string? Icon
        {
            get => icon;
            set { value = Util.Normalize(value); if (icon != value) { icon = value; Invalidate(); } }
        }

        /// <summary>머리 줄 높이(px, 96 DPI 기준).</summary>
        /// <exception cref="ArgumentOutOfRangeException">1 보다 작을 때.</exception>
        [Category("Appearance"), Description("머리 줄 높이"), DefaultValue(40)]
        public int HeaderHeight
        {
            get => headerHeight;
            set
            {
                ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
                if (headerHeight == value) return;
                headerHeight = value;
                if (!expanded) Height = HeaderPx;
                PerformLayout(); Invalidate();
            }
        }

        /// <summary>펼침. 접으면 높이가 머리 줄 높이가 된다.</summary>
        [Category("Behavior"), Description("펼침"), DefaultValue(true)]
        public bool Expanded
        {
            get => expanded;
            set
            {
                if (expanded == value) return;
                if (!value) expandedHeight = Height;
                expanded = value;
                Height = value ? expandedHeight : HeaderPx;   // 접힌 동안은 SetBoundsCore 가 높이를 머리 줄로 고정한다
                Invalidate();
                Parent?.PerformLayout();   // 높이가 그대로여도 이웃과 붙는 모양이 바뀐다
                ExpandedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>펼쳤을 때 높이(px). 펼친 동안은 <see cref="Control.Height"/> 와 같다. 접힌 채 저장해도 펼칠 높이가 남도록 따로 저장한다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        public int ExpandedHeight
        {
            get => expanded ? Height : expandedHeight;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                expandedHeight = value;
                if (expanded) Height = value;
            }
        }
        private bool ShouldSerializeExpandedHeight() => !expanded;

        /// <summary>자식이 물려받는 바탕색 = 불투명 표면 색. 직접 정하지 않는다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color BackColor
        {
            get
            {
                var c = Util.ToColor(BackgroundColor);
                return c.Alpha > 0 ? Color.FromArgb(255, c.Red, c.Green, c.Blue) : Parent?.BackColor ?? SystemColors.Control;
            }
            set { }
        }

        /// <summary>자식 배치 영역 = 머리 줄 아래 몸통 − Padding.</summary>
        public override Rectangle DisplayRectangle
        {
            get
            {
                var r = base.DisplayRectangle;
                int h = HeaderPx;
                return new Rectangle(r.X, r.Y + h, r.Width, Math.Max(0, r.Height - h));
            }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(200, 120);

        /// <inheritdoc/>
        protected override Padding DefaultPadding => new(16, 4, 16, 16);

        /// <summary>0. 칸 간격은 <see cref="DvAccordion.Gap"/> 으로 정한다(Margin 이 있으면 스크롤 범위가 그만큼 넓어져 가로 막대가 생긴다).</summary>
        protected override Padding DefaultMargin => Padding.Empty;
        #endregion

        #region Event
        /// <summary><see cref="Expanded"/> 가 바뀌었을 때.</summary>
        public event EventHandler? ExpandedChanged;
        #endregion

        #region Member Variables
        private string? borderColor = "border.op5", icon;
        private int headerHeight = 40, expandedHeight;
        private bool expanded = true;
        private bool joinTop, joinBottom;   // 위·아래 칸과 붙음(아코디언이 정한다)
        private bool hot, pressed;          // 머리 줄 hover·누름
        #endregion

        #region Constructor
        /// <summary>DvAccordionSection 을 만든다.</summary>
        public DvAccordionSection()
        {
            base.BackgroundColor = "surface.ev6";
            SetStyle(ControlStyles.Selectable, false);
            expandedHeight = Height;
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (!expanded) height = HeaderPx;   // 접힌 동안 들어오는 높이(디자이너가 Size 를 Expanded 뒤에 넣어도)는 무시
            base.SetBoundsCore(x, y, width, height, specified);
        }

        /// <inheritdoc/>
        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            // 접힌 칸은 실제 높이가 머리 줄뿐이라 펼칠 높이를 따로 키운다
            if (!expanded && (specified & BoundsSpecified.Height) != 0) expandedHeight = (int)Math.Round(expandedHeight * factor.Height);
            base.ScaleControl(factor, specified);
        }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            int hp = HeaderPx, lw = LineWidth;
            float r = theme.Corner * DpiScale, rt = joinTop ? 0 : r, rb = joinBottom ? 0 : r;
            var fill = Util.ToColor(BackgroundColor);
            using var p = new SKPaint { IsAntialias = true };

            // 바깥 모양을 선 색(표면 위에 섞은 불투명 색)으로 한 번, 안쪽을 표면색으로 → 테두리·구분선이 한 색. 아래로 붙으면 아래 선은 다음 칸의 윗선이 맡는다
            p.Color = InputBox.Over(Util.ToColor(borderColor), fill);
            using (var outer = Rounded(SKRect.Create(Width, Height), rt, rb)) canvas.DrawRoundRect(outer, p);
            var inner = new SKRect(lw, lw, Width - lw, Height - (joinBottom ? 0 : lw));
            if (inner.Width > 0 && inner.Height > 0)
            {
                canvas.Save();
                using (var ir = Rounded(inner, Math.Max(0, rt - lw), Math.Max(0, rb - lw))) canvas.ClipRoundRect(ir, antialias: true);
                p.IsAntialias = false;
                p.Color = fill; canvas.DrawRect(inner, p);
                if (hot && fill.Alpha > 0)
                {
                    p.Color = Oklab.ShiftLightness(fill, theme.Hot(pressed, true));
                    canvas.DrawRect(new SKRect(inner.Left, inner.Top, inner.Right, Math.Min(inner.Bottom, hp)), p);
                }
                canvas.Restore();
            }

            float pad = 16 * DpiScale;
            var chev = new SKRect(Width - lw - hp, 0, Width - lw, hp);
            Util.DrawIcon(canvas, expanded ? "fa-chevron-up" : "fa-chevron-down", FontPx * 0.8F, chev, Util.ToColor("subtext"));
            Util.DrawTextIcon(canvas, Text, Util.ToFontFamily(FontName), FontPx, FontStyle, icon, FontPx, DvIconPosition.Left, FontPx / 2,
                              new SKRect(lw + pad, 0, chev.Left, hp), Util.ToColor(TextColor), ContentAlignment.MiddleLeft, false);
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            SetHot(e.Y < HeaderPx, pressed);
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetHot(false, false);
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y < HeaderPx) SetHot(true, true);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            SetHot(e.Y >= 0 && e.Y < HeaderPx && e.X >= 0 && e.X < Width, false);
        }

        /// <inheritdoc/>
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            // 더블클릭의 두 번째 클릭은 MouseClick 이 오지 않는다(두 번 토글되지 않음). 디자이너에서는 디자이너가 토글한다
            if (e.Button == MouseButtons.Left && e.Y < HeaderPx && !DesignMode) Expanded = !expanded;
        }
        #endregion

        #region Method
        private const float BorderWidth = 1;
        // 아코디언이 배치할 때 이웃과 붙는지 알려 준다
        internal void SetJoin(bool top, bool bottom)
        {
            if (joinTop == top && joinBottom == bottom) return;
            joinTop = top; joinBottom = bottom;
            Invalidate();
        }
        internal bool JoinTop => joinTop;
        internal bool JoinBottom => joinBottom;

        private void SetHot(bool h, bool p)
        {
            if (hot == h && pressed == p) return;
            hot = h; pressed = p;
            Invalidate();
        }

        // 위 두 모서리 rt, 아래 두 모서리 rb
        private static SKRoundRect Rounded(SKRect r, float rt, float rb)
        {
            var rr = new SKRoundRect();
            SKPoint t = new(rt, rt), b = new(rb, rb);
            rr.SetRectRadii(r, [t, t, b, b]);
            return rr;
        }

        internal int HeaderPx => Math.Max(1, (int)Math.Round(headerHeight * DpiScale));
        private int LineWidth => Math.Max(1, (int)Math.Round(BorderWidth * DpiScale));
        #endregion
    }
}
