using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;
using Devinno.WinForms.Datas;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 하나만 고르는 버튼 묶음(예: 1시간 / 8시간 / 24시간). 오목한 트랙 위에 항목을 같은 폭으로 나누고, 고른 항목만 떠 있는 모양으로 그린다. 항목마다 글자·아이콘을 둘 수 있다.
    /// 클릭하거나 포커스가 있을 때 ←/→ 로 고르고, 바뀌면 <see cref="SelectedIndexChanged"/> 가 발생한다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(SelectedIndexChanged)), DefaultProperty(nameof(Items))]
    public class DvSegment : DvControl
    {
        #region Properties
        /// <summary>항목 목록(왼쪽부터). 실행 중에 목록이나 항목 값을 바꿨으면 Invalidate 를 부른다.</summary>
        [Category("Behavior"), Description("항목 목록"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvSegmentItem> Items
        {
            get => items;
            set { items = value ?? []; Invalidate(); }
        }

        /// <summary>고른 항목 번호(0부터). -1 이거나 항목 수 이상이면 아무것도 고르지 않은 것으로 그린다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">-1 보다 작을 때.</exception>
        [Category("Behavior"), Description("고른 항목 번호"), DefaultValue(0)]
        public int SelectedIndex
        {
            get => selectedIndex;
            set
            {
                ArgumentOutOfRangeException.ThrowIfLessThan(value, -1);
                if (selectedIndex == value) return;
                selectedIndex = value;
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>아이콘 위치(왼쪽 아이콘·오른쪽 글자, 또는 위 아이콘·아래 글자). 모든 항목 공통.</summary>
        [Category("Appearance"), Description("아이콘 위치"), DefaultValue(DvIconPosition.Left)]
        public DvIconPosition IconPosition
        {
            get => iconPosition;
            set { if (iconPosition != value) { iconPosition = value; Invalidate(); } }
        }

        /// <summary>true 면 트랙과 고른 항목의 좌우 끝을 반원으로(알약 모양) 그린다. false 면 테마 모서리 반경.</summary>
        [Category("Appearance"), Description("좌우 끝을 반원으로"), DefaultValue(false)]
        public bool Round
        {
            get => round;
            set { if (round != value) { round = value; Invalidate(); } }
        }

        /// <summary>트랙(바탕) 색(색 문자열). null 이면 테마 기본(라이트 border, 다크 surface.br3): 라이트의 옅은 바탕은 흰 고른 항목과 한눈에 갈리지 않는다.</summary>
        [Category("Appearance"), Description("트랙 색(null = 테마 기본)"), DefaultValue(null)]
        public string? TrackColor
        {
            get => trackColor;
            set { value = Util.Normalize(value); if (trackColor != value) { trackColor = value; Invalidate(); } }
        }

        /// <summary>고른 항목 색(색 문자열). 고른 항목 글자는 <see cref="DvControl.TextColor"/>, 나머지는 보조 글자색(subtext).</summary>
        [Category("Appearance"), Description("고른 항목 색"), DefaultValue("surface.br7")]
        public string? SelectedColor
        {
            get => selectedColor;
            set { value = Util.Normalize(value); if (selectedColor != value) { selectedColor = value; Invalidate(); } }
        }

        /// <summary>고른 항목 아래 그림자.</summary>
        [Category("Appearance"), Description("고른 항목 그림자"), DefaultValue(false)]
        public bool EnableShadow
        {
            get => enableShadow;
            set { if (enableShadow != value) { enableShadow = value; Invalidate(); } }
        }

        /// <summary>쓰지 않는다. 글자·아이콘은 <see cref="Items"/> 로 정한다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [AllowNull]
        public override string Text { get => base.Text; set => base.Text = value; }

        /// <summary>Tab 키로 포커스를 받을지.</summary>
        [DefaultValue(true)]
        public new bool TabStop { get => base.TabStop; set => base.TabStop = value; }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(180, 30);
        #endregion

        #region Event
        /// <summary><see cref="SelectedIndex"/> 가 바뀌면 발생한다(코드로 바꿔도).</summary>
        public event EventHandler? SelectedIndexChanged;
        #endregion

        #region Member Variables
        private List<DvSegmentItem> items = [];
        private int selectedIndex;
        private DvIconPosition iconPosition;
        private bool round, enableShadow;
        private string? trackColor, selectedColor = "surface.br7";
        #endregion

        #region Constructor
        /// <summary>DvSegment 를 만든다.</summary>
        public DvSegment()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);   // 빠르게 두 번 눌러도 두 번 고르게
            TabStop = true;
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                int i = HitTest(e.Location);
                if (i >= 0) SelectedIndex = i;
            }
            base.OnMouseClick(e);
        }

        /// <inheritdoc/>
        protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);

        /// <inheritdoc/>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            int n = items.Count;
            if (n > 0 && e.KeyCode is Keys.Left or Keys.Right)
            {
                int cur = selectedIndex >= 0 && selectedIndex < n ? selectedIndex : (e.KeyCode == Keys.Right ? -1 : n);
                SelectedIndex = Math.Clamp(cur + (e.KeyCode == Keys.Right ? 1 : -1), 0, n - 1);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        /// <inheritdoc/>
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }

        /// <inheritdoc/>
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            DrawSegments(canvas, theme, SKRect.Create(Width, Height), items, selectedIndex, Util.ToColor(trackColor ?? DefaultTrack(theme)), Util.ToColor(selectedColor), Util.ToColor(TextColor),
                         round, Focused && ShowFocusCues, Util.ToFontFamily(FontName), FontPx, FontStyle, iconPosition, DpiScale, enableShadow);
        }
        #endregion

        #region Method
        // 트랙(바탕) → 고른 칸(그림자, 라이트 테두리, 포커스 링) → 항목 글자·아이콘. 표(DvDataGrid)의 켜짐/꺼짐 셀도 쓴다
        internal static void DrawSegments(SKCanvas canvas, DvTheme theme, SKRect track, List<DvSegmentItem> items, int selectedIndex, SKColor trackColor, SKColor selectedColor, SKColor textColor,
                                          bool round, bool focus, string family, float px, DvFontStyle style, DvIconPosition iconPosition, float s, bool shadow)
        {
            float inset = 3 * s;
            float corner = round ? Math.Max(0, (track.Height - inset * 2) / 2F) : theme.Corner * s;   // 항목 반경. 트랙은 여기에 여백을 더해 동심으로
            if (trackColor.Alpha > 0)
            {
                using var p = new SKPaint { Color = trackColor, IsAntialias = true };
                canvas.DrawRoundRect(track, corner + inset, corner + inset, p);   // 바깥 반경 = 안쪽 항목 반경 + 여백(동심)
            }

            int n = items.Count;
            var cSub = Util.ToColor("subtext");
            for (int i = 0; i < n; i++)
            {
                var rt = ItemRect(track, i, n, s);
                bool sel = i == selectedIndex;
                if (sel)
                {
                    if (shadow)   // 옮겨 흐리게 칠한 그림자(MaskFilter: ImageFilter 그림자와 같은 그림인데 훨씬 빠르다). 진하기는 면의 불투명도를 따른다
                    {
                        float dy = 1 * s, dx = theme.ShadowOffsetY > 0 ? dy * theme.ShadowOffsetX / theme.ShadowOffsetY : 0;   // 테마 그림자와 같은 방향(오른쪽 아래)
                        using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.5F * s);
                        using var ps = new SKPaint { Color = SKColors.Black.WithAlpha((byte)(38 * selectedColor.Alpha / 255)), IsAntialias = true, MaskFilter = blur };
                        var rs = rt; rs.Offset(dx, dy);
                        canvas.DrawRoundRect(rs, corner, corner, ps);
                    }
                    using var p = new SKPaint { Color = selectedColor, IsAntialias = true };
                    canvas.DrawRoundRect(rt, corner, corner, p);

                    if (!theme.IsDark)   // 라이트의 흰 면은 테두리로 마감(입력·버튼과 같은 규칙)
                    {
                        var rb = rt; rb.Inflate(-s / 2F, -s / 2F);
                        using var pb = new SKPaint { Color = Util.ToColor("border"), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = s };
                        canvas.DrawRoundRect(rb, corner - s / 2F, corner - s / 2F, pb);
                    }

                    if (focus)   // 키보드로 옮겼을 때만
                    {
                        float fw = 2 * s;
                        var rf = rt; rf.Inflate(-fw / 2F, -fw / 2F);
                        using var pf = new SKPaint { Color = Util.ToColor("primary"), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = fw };
                        canvas.DrawRoundRect(rf, corner - fw / 2F, corner - fw / 2F, pf);
                    }
                }
                var it = items[i];
                Util.DrawTextIcon(canvas, it.Text, family, px, style, it.Icon, px, iconPosition, Util.DefaultIconGap(px), rt, sel ? textColor : cSub, ContentAlignment.MiddleCenter, false);
            }
        }

        // 트랙 기본 색. 표(DvDataGrid)의 켜짐/꺼짐 셀도 쓴다
        internal static string DefaultTrack(DvTheme theme) => theme.IsDark ? "surface.br3" : "border";

        // 항목 i 의 영역: 트랙 안쪽 여백 3, 항목 사이 2, 같은 폭
        private static SKRect ItemRect(SKRect track, int i, int n, float s)
        {
            float inset = 3 * s, gap = 2 * s;
            float w = (track.Width - inset * 2 - gap * (n - 1)) / n;
            return SKRect.Create(track.Left + inset + i * (w + gap), track.Top + inset, w, track.Height - inset * 2);
        }

        private int HitTest(Point pt)
        {
            int n = items.Count;
            for (int i = 0; i < n; i++)
            {
                var rt = ItemRect(SKRect.Create(Width, Height), i, n, DpiScale);
                rt.Inflate(DpiScale, 0);   // 항목 사이 틈을 눌러도 가까운 쪽으로
                if (rt.Contains(pt.X, pt.Y)) return i;
            }
            return -1;
        }
        #endregion
    }
}
