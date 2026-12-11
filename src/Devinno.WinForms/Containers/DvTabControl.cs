using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using Margin = System.Windows.Forms.Padding;   // 이 클래스 안의 Padding 은 TabControl.Padding(Point) 속성이다
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;
using Devinno.WinForms.Controls;

namespace Devinno.WinForms.Containers
{
    /// <summary>
    /// 폴더 탭 모양의 TabControl. 고른 탭은 페이지 상자와 한 몸으로, 나머지 탭은 글자만 그린다.
    /// VS 디자이너의 탭 추가·삭제·페이지에 끌어다 놓기는 TabControl 그대로 쓴다.
    /// 탭마다 아이콘은 확장 속성(TabPage 속성 창의 "Icon on ...", 코드로는 <see cref="SetIcon"/>)으로 정한다.
    /// </summary>
    /// <remarks>
    /// 그림자: 컨트롤 둘레에 그림자가 닿는 만큼 비클라이언트 여백을 두고(탭 줄까지 안쪽으로 밀린다) 거기에 고른 탭·페이지 윤곽의 그림자를 그린다.
    /// 여백은 방향마다 다르다: 왼쪽·위 = 흐림 − 오프셋, 오른쪽·아래 = 흐림 + 오프셋(테마 값 × DPI).
    /// 여백(그림자 자리)을 누르면 아래 창으로 넘어간다(디자인 모드 제외). <see cref="EnableShadow"/> 를 끄거나 테마 그림자 흐림이 0 이거나 그림자 색이 투명이면 여백도 0.
    /// 페이지 바탕은 <see cref="TabColor"/> 로 칠한다(페이지가 이 컨트롤의 BackColor 를 물려받는다). 그래서 페이지의 UseVisualStyleBackColor 는 끈다.
    /// </remarks>
    [ToolboxItem(true), ProvideProperty("Icon", typeof(TabPage))]
    public class DvTabControl : TabControl, IExtenderProvider
    {
        #region Properties
        /// <summary>페이지와 고른 탭의 색(색 문자열).</summary>
        [Category("Appearance"), Description("페이지·고른 탭 색"), DefaultValue("surface.ev6")]
        public string? TabColor
        {
            get => tabColor;
            set { value = Util.Normalize(value); if (tabColor != value) { tabColor = value; OnBackColorChanged(EventArgs.Empty); Invalidate(true); } }
        }

        /// <summary>페이지·고른 탭 테두리 색(색 문자열). <see cref="BorderWidth"/> 가 0 이면 그리지 않는다.</summary>
        [Category("Appearance"), Description("테두리 색"), DefaultValue("border.op5")]
        public string? BorderColor
        {
            get => borderColor;
            set { value = Util.Normalize(value); if (borderColor != value) { borderColor = value; Invalidate(); } }
        }

        /// <summary>테두리 두께(px, 96 DPI 기준). 0 이면 테두리 없이 면 색만으로 구분한다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("테두리 두께(0 이면 없음)"), DefaultValue(1F)]
        public float BorderWidth
        {
            get => borderWidth;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                if (borderWidth != value) { borderWidth = value; Invalidate(); }
            }
        }

        /// <summary>
        /// 고른 탭·페이지 윤곽에 그림자를 그릴지. 켜면 둘레에 그림자 여백(비클라이언트)이 생겨 그만큼 탭·페이지가 안쪽으로 들어간다.
        /// 테마 그림자 흐림이 0 이거나 그림자 색이 투명이면 켜도 그리지 않는다.
        /// </summary>
        [Category("Appearance"), Description("그림자"), DefaultValue(true)]
        public bool EnableShadow
        {
            get => enableShadow;
            set { if (enableShadow != value) { enableShadow = value; frame.FrameChanged(); Invalidate(); } }
        }

        /// <summary>고른 탭의 글자색(색 문자열). 나머지 탭은 보조 글자색(subtext).</summary>
        [Category("Appearance"), Description("글자색"), DefaultValue("text")]
        public string? TextColor
        {
            get => textColor;
            set { value = Util.Normalize(value); if (textColor != value) { textColor = value; Invalidate(); } }
        }

        /// <summary>탭 줄 뒤 바탕 색(색 문자열). 비우면 칠하지 않는다(부모가 보인다).</summary>
        [Category("Appearance"), Description("바탕 색"), DefaultValue(null)]
        public string? BackgroundColor
        {
            get => backgroundColor;
            set { value = Util.Normalize(value); if (backgroundColor != value) { backgroundColor = value; Invalidate(); } }
        }

        /// <summary>글꼴 이름. "ThemeFont"(대소문자 무시)면 테마 글꼴. 비우면 "ThemeFont".</summary>
        [Category("Appearance"), Description("글꼴 이름"), DefaultValue("ThemeFont"), AllowNull]
        public string FontName
        {
            get => fontName;
            set { value = Util.Normalize(value) ?? "ThemeFont"; if (fontName != value) { fontName = value; Invalidate(); } }
        }

        /// <summary>글자 크기(<see cref="DvControl.FontSize"/> 와 같은 규칙). 비우면 md.</summary>
        /// <exception cref="ArgumentException">형식이 맞지 않거나 0 이하일 때.</exception>
        [Category("Appearance"), Description("글자 크기"), TypeConverter(typeof(FontSizeConverter)), DefaultValue("md"), AllowNull]
        public string FontSize
        {
            get => fontSize;
            set
            {
                value = Util.Normalize(value) ?? "md";
                if (!Util.TryParseFontSize(value, out _))
                    throw new ArgumentException($"글자 크기 형식이 아닙니다: \"{value}\" (예: md, 12pt, 12px)", nameof(value));
                if (fontSize != value) { fontSize = value; Invalidate(); }
            }
        }

        /// <summary>굵게·기울임.</summary>
        [Category("Appearance"), Description("글자 모양"), DefaultValue(DvFontStyle.Normal)]
        public DvFontStyle FontStyle
        {
            get => fontStyle;
            set { if (fontStyle != value) { fontStyle = value; Invalidate(); } }
        }

        /// <summary>아이콘 위치(왼쪽 아이콘·오른쪽 글자, 또는 위 아이콘·아래 글자). 모든 탭 공통.</summary>
        [Category("Appearance"), Description("아이콘 위치"), DefaultValue(DvIconPosition.Left)]
        public DvIconPosition IconPosition
        {
            get => iconPosition;
            set { if (iconPosition != value) { iconPosition = value; Invalidate(); } }
        }

        /// <summary>탭 하나의 크기(보이는 그대로의 너비·높이, px). 탭을 좌우에 두어도 너비는 가로 길이다.</summary>
        [Category("Behavior"), Description("탭 크기"), DefaultValue(typeof(Size), "120, 40")]
        public new Size ItemSize
        {
            get => itemSize;
            set { itemSize = value; ApplyItemSize(); frame.Redraw(); }
        }

        /// <summary>탭 위치. 좌우에 두어도 글자는 가로로 쓴다. 탭이 한 줄(칸)에 다 들어가지 않으면 TabControl 처럼 여러 줄이 된다.</summary>
        [Category("Behavior"), Description("탭 위치"), DefaultValue(TabAlignment.Top)]
        public new TabAlignment Alignment
        {
            get => base.Alignment;
            set { base.Alignment = value; ApplyItemSize(); }
        }

        /// <summary>쓰지 않는다. 글꼴은 <see cref="FontName"/>·<see cref="FontSize"/>·<see cref="FontStyle"/> 로 정한다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden), AllowNull]
        public override Font Font { get => base.Font; set => base.Font = value; }

        /// <summary>페이지가 물려받는 바탕색 = <see cref="TabColor"/>. 직접 정하지 않는다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color BackColor
        {
            get { var c = Util.ToColor(tabColor); return Color.FromArgb(255, c.Red, c.Green, c.Blue); }   // 자식 컨트롤 바탕은 불투명이어야 한다
            set { }
        }

        /// <summary>페이지 영역. TabControl 은 클라이언트가 아니라 창 크기(Width·Height)로 계산하므로 그림자 여백만큼 줄인다.</summary>
        public override Rectangle DisplayRectangle
        {
            get
            {
                var r = base.DisplayRectangle;
                return new Rectangle(r.X, r.Y, Math.Max(0, r.Width - frame.Margin.Horizontal), Math.Max(0, r.Height - frame.Margin.Vertical));
            }
        }

        /// <summary>쓰지 않는다. 탭 크기는 늘 <see cref="ItemSize"/> 로 고정이다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new TabSizeMode SizeMode { get => base.SizeMode; set { } }

        /// <summary>쓰지 않는다(늘 Normal). 모양은 이 컨트롤이 그린다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new TabAppearance Appearance { get => base.Appearance; set { } }

        /// <summary>쓰지 않는다. 이 컨트롤이 모두 그린다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new TabDrawMode DrawMode { get => base.DrawMode; set { } }

        private float DpiScale => DeviceDpi / 96F;
        private float FontPx => Util.ToFontSize(fontSize) * DeviceDpi / 72F;
        #endregion

        #region Member Variables
        private string? tabColor = "surface.ev6", borderColor = "border.op5", textColor = "text", backgroundColor;
        private string fontName = "ThemeFont", fontSize = "md";
        private DvFontStyle fontStyle;
        private DvIconPosition iconPosition;
        private float borderWidth = 1;
        private bool enableShadow = true;
        private readonly ShadowFrame frame;
        private Size itemSize = new(120, 40);
        private readonly Dictionary<TabPage, string> icons = [];
        #endregion

        #region Constructor
        /// <summary>DvTabControl 을 만든다.</summary>
        public DvTabControl()
        {
            frame = new ShadowFrame(this, () => enableShadow, PaintParent, DrawWithState);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            base.SizeMode = TabSizeMode.Fixed;
            ApplyItemSize();

            HandleCreated += (_, _) => DvTheme.CurrentChanged += OnThemeChanged;
            HandleDestroyed += (_, _) => DvTheme.CurrentChanged -= OnThemeChanged;
        }
        #endregion

        #region Icon (확장 속성)
        /// <inheritdoc/>
        bool IExtenderProvider.CanExtend(object extendee) => extendee is TabPage p && p.Parent == this;

        /// <summary>탭의 아이콘(아이콘 문자열, 예: fa-gear). 글자 크기로 그린다.</summary>
        /// <param name="page">이 컨트롤의 탭 페이지</param>
        [Category("Appearance"), Description("탭 아이콘"), DefaultValue(null)]
        public string? GetIcon(TabPage page) => icons.GetValueOrDefault(page);

        /// <summary>탭의 아이콘을 정한다. 비우면 글자만.</summary>
        /// <param name="page">이 컨트롤의 탭 페이지</param>
        /// <param name="icon">아이콘 문자열(예: fa-gear)</param>
        public void SetIcon(TabPage page, string? icon)
        {
            ArgumentNullException.ThrowIfNull(page);
            icon = Util.Normalize(icon);
            if (icon is null) icons.Remove(page); else icons[page] = icon;
            Invalidate();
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
            frame.Redraw();
        }

        /// <inheritdoc/>
        protected override void OnControlRemoved(ControlEventArgs e)
        {
            if (e.Control is TabPage p) { p.HandleCreated -= OnPageHandleCreated; icons.Remove(p); }
            base.OnControlRemoved(e);
            frame.Redraw();
        }

        /// <summary>바탕: 부모를 대신 그려 채운다(DvControl 과 같은 방식).</summary>
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Parent is null) { base.OnPaintBackground(e); return; }
            PaintParent(e, new Point(frame.Margin.Left, frame.Margin.Top));
        }

        /// <inheritdoc/>
        protected override void OnPaint(PaintEventArgs e)
        {
            SkiaPaint.Paint(e, ClientRectangle, DrawWithState);
            base.OnPaint(e);
        }

        /// <inheritdoc/>
        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            frame.Redraw();   // 고른 탭의 그림자가 여백에 걸친다
            base.OnSelectedIndexChanged(e);
        }

        /// <inheritdoc/>
        protected override void WndProc(ref Message m)
        {
            if (frame.WndProc(ref m, base.WndProc)) return;
            if (m.Msg != 0x0318) { base.WndProc(ref m); return; }   // WM_PRINTCLIENT: DvControl 과 같은 이유(SkiaPaint.Printing)
            SkiaPaint.Printing++;
            try { base.WndProc(ref m); }
            finally { SkiaPaint.Printing--; }
        }

        /// <inheritdoc/>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            Invalidate();
            frame.FrameChanged();
            base.OnDpiChangedAfterParent(e);
        }
        #endregion

        #region Method
        private void DrawWithState(SKCanvas canvas)
        {
            var theme = DvTheme.Current;
            if (!Enabled)
            {
                using var fade = new SKPaint { Color = SKColors.Black.WithAlpha((byte)Math.Round(255 * theme.DisabledOpacity)) };
                canvas.SaveLayer(fade);
            }
            Draw(canvas, theme);
        }

        // 클라이언트 좌표로 그린다(비클라이언트 여백은 PaintFrame 이 캔버스를 옮겨 같은 함수로 그린다)
        private void Draw(SKCanvas canvas, DvTheme theme)
        {
            int cw = ClientSize.Width, ch = ClientSize.Height;
            var back = Util.ToColor(backgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            int n = TabCount;
            var al = base.Alignment;
            // 탭 줄과 페이지가 맞닿는 선(여러 줄이면 페이지 쪽 줄). 탭이 없으면 상자만.
            float edge = al switch { TabAlignment.Bottom => ch, TabAlignment.Right => cw, _ => 0 };
            for (int i = 0; i < n; i++)
            {
                var r = GetTabRect(i);
                edge = al switch
                {
                    TabAlignment.Top => Math.Max(edge, r.Bottom),
                    TabAlignment.Bottom => Math.Min(edge, r.Top),
                    TabAlignment.Left => Math.Max(edge, r.Right),
                    _ => Math.Min(edge, r.Left),
                };
            }

            // 페이지 상자: 탭 줄 쪽은 맞닿는 선, 나머지는 2px 안쪽(TabControl 이 페이지를 4px 안에 둔다).
            var box = al switch
            {
                TabAlignment.Top => new SKRect(2, edge, cw - 2, ch - 2),
                TabAlignment.Bottom => new SKRect(2, 2, cw - 2, edge),
                TabAlignment.Left => new SKRect(edge, 2, cw - 2, ch - 2),
                _ => new SKRect(2, 2, edge, ch - 2),
            };
            var cBorder = Util.ToColor(borderColor);
            float bw = cBorder.Alpha > 0 ? borderWidth * DpiScale : 0;
            box.Inflate(-bw / 2F, -bw / 2F);   // 선이 상자 안쪽에 오도록
            float corner = theme.Corner * DpiScale;

            int sel = SelectedIndex;
            bool hasSel = sel >= 0 && sel < n;
            var t = hasSel ? ToSK(GetTabRect(sel)) : SKRect.Empty;
            t.Inflate(-bw / 2F, -bw / 2F);

            // 상자 모서리 반경(왼위, 오른위, 오른아래, 왼아래). 고른 탭이 상자 끝에 붙은 쪽 모서리는 직각으로:
            // 둥근 모서리와 탭의 곧은 변을 합치면 이음매에 홈이 생긴다
            var rad = new[] { corner, corner, corner, corner };
            bool horz = al is TabAlignment.Top or TabAlignment.Bottom;
            bool startTouch = hasSel && (horz ? t.Left <= box.Left + corner : t.Top <= box.Top + corner);
            bool endTouch = hasSel && (horz ? t.Right >= box.Right - corner : t.Bottom >= box.Bottom - corner);
            if (hasSel)
            {
                var (a, b) = al switch { TabAlignment.Top => (0, 1), TabAlignment.Bottom => (3, 2), TabAlignment.Left => (0, 3), _ => (1, 2) };
                if (startTouch) rad[a] = 0;
                if (endTouch) rad[b] = 0;
            }
            var rr = new SKRoundRect();
            rr.SetRectRadii(box, [.. rad.Select(r => new SKPoint(r, r))]);
            using var shape = new SKPathBuilder();
            shape.AddRoundRect(rr, SKPathDirection.Clockwise);
            using var boxPath = shape.Detach();
            SKPath outline = boxPath;
            if (hasSel)
            {
                // 고른 탭: 페이지 쪽으로 반경만큼 늘려 합친다 → 안쪽 모서리는 상자 속에 묻히고 바깥 모서리만 둥글다
                switch (al)
                {
                    case TabAlignment.Top: t.Bottom = box.Top + corner; break;
                    case TabAlignment.Bottom: t.Top = box.Bottom - corner; break;
                    case TabAlignment.Left: t.Right = box.Left + corner; break;
                    default: t.Left = box.Right - corner; break;
                }
                using var tb = new SKPathBuilder();
                tb.AddRoundRect(t, corner, corner, SKPathDirection.Clockwise);
                using var tabPath = tb.Detach();
                outline = boxPath.Op(tabPath, SKPathOp.Union) ?? boxPath;

                // 안쪽 모서리(탭 옆면과 상자가 만나는 오목한 곳)를 반경만큼 둥글게: 모서리 바깥 정사각형 − 원을 더한다.
                // 탭이 상자 끝에 붙은 쪽은 오목한 곳이 없다.
                if (corner > 0)
                {
                    float r = corner;
                    // 정사각형 왼위 꼭짓점과 원 중심: 이음선(상자 변) 바깥쪽, 탭 옆면 바깥쪽
                    foreach (bool start in new[] { true, false })
                    {
                        if (start ? startTouch : endTouch) continue;
                        float side = horz ? (start ? t.Left - r : t.Right) : (start ? t.Top - r : t.Bottom);   // 정사각형의 탭 줄 방향 시작
                        float cs = start ? side : side + r;                                                     // 원 중심(탭 줄 방향)
                        SKRect sq; SKPoint c;
                        switch (al)
                        {
                            case TabAlignment.Top: sq = SKRect.Create(side, box.Top - r, r, r); c = new(cs, box.Top - r); break;
                            case TabAlignment.Bottom: sq = SKRect.Create(side, box.Bottom, r, r); c = new(cs, box.Bottom + r); break;
                            case TabAlignment.Left: sq = SKRect.Create(box.Left - r, side, r, r); c = new(box.Left - r, cs); break;
                            default: sq = SKRect.Create(box.Right, side, r, r); c = new(box.Right + r, cs); break;
                        }
                        using var fb = new SKPathBuilder();
                        fb.AddRect(sq, SKPathDirection.Clockwise);
                        using var sqPath = fb.Detach();
                        using var cb = new SKPathBuilder();
                        cb.AddCircle(c.X, c.Y, r, SKPathDirection.Clockwise);
                        using var circle = cb.Detach();
                        using var fillet = sqPath.Op(circle, SKPathOp.Difference);
                        if (fillet is null) continue;
                        var merged = outline.Op(fillet, SKPathOp.Union);
                        if (merged is null) continue;
                        if (!ReferenceEquals(outline, boxPath)) outline.Dispose();
                        outline = merged;
                    }
                }
            }

            if (frame.Margin != Margin.Empty)
            {
                frame.DrawShadow(canvas, outline);
            }
            using (var p = new SKPaint { Color = Util.ToColor(tabColor), IsAntialias = true })
                canvas.DrawPath(outline, p);
            if (bw > 0)
            {
                using var p = new SKPaint { Color = cBorder, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = bw };
                canvas.DrawPath(outline, p);
            }
            if (!ReferenceEquals(outline, boxPath)) outline.Dispose();

            string family = Util.ToFontFamily(fontName);
            float px = FontPx;
            var cText = Util.ToColor(textColor); var cSub = Util.ToColor("subtext");
            for (int i = 0; i < n; i++)
            {
                var rt = ToSK(GetTabRect(i));
                var page = TabPages[i];
                Util.DrawTextIcon(canvas, page.Text, family, px, fontStyle, icons.GetValueOrDefault(page), px, iconPosition, Util.DefaultIconGap(px),
                                  rt, i == sel ? cText : cSub, ContentAlignment.MiddleCenter, false);

                if (i == sel && Focused && ShowFocusCues)   // 키보드로 옮겼을 때만
                {
                    float fw = 2 * DpiScale;
                    var rf = rt; rf.Inflate(-3 * DpiScale, -3 * DpiScale);
                    using var pf = new SKPaint { Color = Util.ToColor("primary"), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = fw };
                    canvas.DrawRoundRect(rf, theme.CornerSmall * DpiScale, theme.CornerSmall * DpiScale, pf);
                }
            }
        }

        // TabControl 은 좌우 탭에서 ItemSize 의 너비를 탭 줄 방향(세로) 길이로 쓴다 → 보이는 크기로 맞춰 넘긴다
        private void ApplyItemSize()
            => base.ItemSize = base.Alignment is TabAlignment.Left or TabAlignment.Right ? new Size(itemSize.Height, itemSize.Width) : itemSize;

        private static SKRect ToSK(Rectangle r) => new(r.Left, r.Top, r.Right, r.Bottom);

        private void OnPageHandleCreated(object? sender, EventArgs e) => ((TabPage)sender!).UseVisualStyleBackColor = false;

        // 색은 그릴 때 해석한다. 페이지·자식이 물려받는 BackColor 도 바뀌었음을 알린다. 그림자 폭이 바뀌었을 수 있어 여백도 다시 잡는다.
        private void OnThemeChanged(object? sender, EventArgs e) { OnBackColorChanged(EventArgs.Empty); frame.FrameChanged(); Invalidate(true); }

        // origin: 그리는 Graphics 의 원점이 창 왼위에서 떨어진 거리(클라이언트면 여백 왼쪽·위, 창 전체면 0)
        private void PaintParent(PaintEventArgs e, Point origin)
        {
            var g = e.Graphics;
            var chain = ParentPaint.Chain(this, origin);
            for (int i = 0; i < chain.Count; i++)
            {
                var (target, off) = chain[i];
                var state = g.Save();
                try
                {
                    g.TranslateTransform(-off.X, -off.Y);
                    var clip = e.ClipRectangle;
                    clip.Offset(off);
                    var pe = new PaintEventArgs(g, clip);   // g 는 빌려 쓴 것이라 Dispose 하지 않는다
                    if (i == 0) InvokePaintBackground(target, pe);   // 건너뛴 투명 조상은 바탕 없이 그림만
                    InvokePaint(target, pe);
                }
                finally
                {
                    g.Restore(state);
                }
            }
        }
        #endregion
    }
}
