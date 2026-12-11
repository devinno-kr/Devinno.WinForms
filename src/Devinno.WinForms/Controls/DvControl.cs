using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// Devinno 컨트롤의 기반 클래스. 파생 컨트롤은 <see cref="OnDraw"/> 만 구현하면 된다.
    /// <list type="bullet">
    /// <item>Skia 로 그리고, 그리지 않은 곳(모서리 바깥 등)은 부모 배경이 보인다.</item>
    /// <item>WinForms 더블 버퍼에 Skia 로 바로, 다시 그릴 영역만 그린다(컨트롤마다 결과를 보관하지 않는다).</item>
    /// <item>전역 테마가 바뀌면 다시 그린다. 비활성이면 테마 투명도로 흐리게 그린다.</item>
    /// </list>
    /// </summary>
    [ToolboxItem(false)]
    public class DvControl : Control
    {
        #region Properties
        /// <summary>글자색(색 문자열, <see cref="Utils.Util.ToColor"/> 문법). 그릴 때 현재 테마로 해석한다.</summary>
        [Category("Appearance"), Description("글자색"), DefaultValue("text")]
        public string? TextColor
        {
            get => textColor;
            set { value = Util.Normalize(value); if (textColor != value) { textColor = value; Invalidate(); } }
        }

        /// <summary>몸체 색(색 문자열). 비우면 몸체를 칠하지 않는다(부모가 보인다).</summary>
        [Category("Appearance"), Description("몸체 색"), DefaultValue(null)]
        public string? BackgroundColor
        {
            get => backgroundColor;
            set { value = Util.Normalize(value); if (backgroundColor != value) { backgroundColor = value; Invalidate(); } }
        }

        /// <summary>글꼴 이름. "ThemeFont"(대소문자 무시)면 테마 글꼴(<see cref="DvTheme.FontFamily"/>)을 쓴다. 비우면 "ThemeFont".</summary>
        [Category("Appearance"), Description("글꼴 이름")]
        [DefaultValue("ThemeFont"), AllowNull]
        public string FontName
        {
            get => fontName;
            set { value = Util.Normalize(value) ?? "ThemeFont"; if (fontName != value) { fontName = value; Invalidate(); } }
        }

        /// <summary>
        /// 글자 크기. 테마 단계(<see cref="DvTheme.FontSizeNames"/>: xs, sm, md, lg, xl, 2xl, 3xl, 4xl) 또는
        /// 12pt, 12px(96 DPI 기준, = 9pt), 12(= 12pt). 대소문자·공백 무시, 넣은 글자 그대로 저장한다. 비우면 md.
        /// </summary>
        /// <exception cref="ArgumentException">형식이 맞지 않거나 0 이하일 때.</exception>
        [Category("Appearance"), Description("글자 크기")]
        [TypeConverter(typeof(FontSizeConverter)), DefaultValue("md"), AllowNull]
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
        /// <remarks>파생 컨트롤 안에서 System.Drawing 의 FontStyle 은 이 속성에 가려지므로 전체 이름으로 쓴다.</remarks>
        [Category("Appearance"), Description("글자 모양")]
        [DefaultValue(DvFontStyle.Normal)]
        public DvFontStyle FontStyle
        {
            get => fontStyle;
            set { if (fontStyle != value) { fontStyle = value; Invalidate(); } }
        }

        /// <summary>쓰지 않는다. 글꼴은 <see cref="FontName"/>, <see cref="FontSize"/>, <see cref="FontStyle"/> 로 정한다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [AllowNull]
        public override Font Font { get => base.Font; set => base.Font = value; }

        /// <summary>Tab 키로 포커스를 받을지. 기본 false(입력을 받는 파생 컨트롤이 켠다).</summary>
        /// <remarks>Control 의 기본값(true)과 달라 디자이너가 매번 저장하지 않도록 기본값을 다시 선언한다(Label 과 같은 방식).</remarks>
        [DefaultValue(false)]
        public new bool TabStop { get => base.TabStop; set => base.TabStop = value; }

        /// <summary>쓰지 않는다. 색은 <see cref="TextColor"/> 로 정한다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color ForeColor { get => base.ForeColor; set => base.ForeColor = value; }

        /// <summary>쓰지 않는다. 색은 <see cref="BackgroundColor"/> 로 정한다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color BackColor { get => base.BackColor; set => base.BackColor = value; }

        /// <summary>DPI 배율(DeviceDpi / 96). 테마 값(96 DPI 기준 px)에 곱해 쓴다.</summary>
        protected float DpiScale => DeviceDpi / 96F;

        /// <summary><see cref="FontSize"/> 를 이 컨트롤의 DPI 에서의 px 로(Skia 글자 크기).</summary>
        protected float FontPx => Util.ToFontSize(fontSize) * DeviceDpi / 72F;
        #endregion

        #region Event
        /// <summary>컨트롤을 그린 뒤 발생한다. 캔버스에 덧그릴 수 있다.</summary>
        public event EventHandler<DvDrawEventArgs>? Drawn;
        #endregion

        #region Member Variables
        private string? textColor = "text", backgroundColor;

        // 글꼴은 세 값으로 들고 WinForms 의 글꼴 저장소(base.Font)는 쓰지 않는다:
        // PerMonitorV2 에서 DPI 가 바뀌면 WinForms 가 그 pt 크기를 바꿔 다시 넣기 때문(.NET 10 Control.SetScaledFont).
        // 크기는 pt 그대로 두고, 그릴 때 DeviceDpi 로 px 를 구한다.
        private string fontName = "ThemeFont", fontSize = "md";
        private DvFontStyle fontStyle;
        #endregion

        #region Constructor
        /// <summary>DvControl 을 만든다.</summary>
        public DvControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;

            HandleCreated += (_, _) => DvTheme.CurrentChanged += OnThemeChanged;
            HandleDestroyed += (_, _) => DvTheme.CurrentChanged -= OnThemeChanged;
        }
        #endregion

        #region Override
        /// <summary>바탕: 부모를 대신 그려 채운다(그리지 않은 곳에 부모가 보이도록).</summary>
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Parent is null) { base.OnPaintBackground(e); return; }
            PaintParent(e, Point.Empty);
        }

        // origin: 그리는 Graphics 의 원점이 창 왼위에서 떨어진 거리(보통 0, 비클라이언트 여백이 있으면 클라이언트는 여백 왼쪽·위)
        private protected void PaintParent(PaintEventArgs e, Point origin)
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

        /// <summary>본체: 다시 그릴 영역만 Skia 로 그린다(WinForms 더블 버퍼에 바로).</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            SkiaPaint.Paint(e, ClientRectangle, canvas =>
            {
                var theme = DvTheme.Current;
                if (!Enabled)
                {
                    using var fade = new SKPaint { Color = SKColors.Black.WithAlpha((byte)Math.Round(255 * theme.DisabledOpacity)) };
                    canvas.SaveLayer(fade);
                }
                OnDraw(canvas, theme);
                Drawn?.Invoke(this, new DvDrawEventArgs(canvas, theme));
            });
            base.OnPaint(e);   // Paint 이벤트
        }

        /// <inheritdoc/>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg != 0x0318) { base.WndProc(ref m); return; }   // WM_PRINTCLIENT: 그 HDC 에는 바로 그리지 않는다(SkiaPaint.Printing)
            SkiaPaint.Printing++;
            try { base.WndProc(ref m); }
            finally { SkiaPaint.Printing--; }
        }

        /// <inheritdoc/>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            Invalidate();
            base.OnDpiChangedAfterParent(e);
        }
        #endregion

        #region Method
        /// <summary>
        /// 컨트롤을 그린다. 좌표는 컨트롤 좌표 그대로다(다시 그릴 영역으로 옮기고 자르는 일은 기반이 한다).
        /// </summary>
        /// <param name="canvas">캔버스</param>
        /// <param name="theme">현재 테마</param>
        protected virtual void OnDraw(SKCanvas canvas, DvTheme theme) { }

        // 색·글꼴 문자열은 그릴 때 해석하므로 다시 그리기만 하면 된다.
        private void OnThemeChanged(object? sender, EventArgs e) => Invalidate();
        #endregion
    }

    /// <summary><see cref="DvControl.Drawn"/> 이벤트 인자.</summary>
    /// <param name="canvas">캔버스(컨트롤 좌표)</param>
    /// <param name="theme">현재 테마</param>
    public class DvDrawEventArgs(SKCanvas canvas, DvTheme theme) : EventArgs
    {
        /// <summary>캔버스(컨트롤 좌표).</summary>
        public SKCanvas Canvas { get; } = canvas;
        /// <summary>현재 테마.</summary>
        public DvTheme Theme { get; } = theme;
    }
}
