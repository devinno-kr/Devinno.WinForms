using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Devinno.WinForms.Icons;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// Devinno 폼. 테마 색으로 바탕을 칠하고(표준 자식 컨트롤도 같은 색을 물려받는다), <see cref="OnDraw"/> 로 Skia 그림을 덧그린다.
    /// 테마가 바뀌면 색·제목 표시줄(다크/라이트)·제목 아이콘을 다시 적용한다.
    /// </summary>
    public class DvForm : Form
    {
        #region Properties
        /// <summary>바탕색(색 문자열). 표준 자식 컨트롤이 물려받도록 BackColor 에도 넣는다(투명도는 무시). 비우면 surface.</summary>
        [Category("Appearance"), Description("바탕색"), DefaultValue("surface"), AllowNull]
        public string BackgroundColor
        {
            get => backgroundColor;
            set { value = Util.Normalize(value) ?? "surface"; if (backgroundColor != value) { backgroundColor = value; ApplyColors(); } }
        }

        /// <summary>글자색(색 문자열). 표준 자식 컨트롤이 물려받도록 ForeColor 에도 넣는다. 제목 아이콘 색이기도 하다. 비우면 text.</summary>
        [Category("Appearance"), Description("글자색"), DefaultValue("text"), AllowNull]
        public string TextColor
        {
            get => textColor;
            set { value = Util.Normalize(value) ?? "text"; if (textColor != value) { textColor = value; ApplyColors(); ApplyTitleIcon(); } }
        }

        /// <summary>제목 아이콘(아이콘 문자열, 예: fa-house). 비우거나 찾을 수 없으면 <see cref="Form.Icon"/> 을 건드리지 않는다.</summary>
        /// <remarks>디자이너 화면에서는 적용하지 않는다(만든 아이콘이 resx 에 저장되지 않도록).</remarks>
        [Category("Appearance"), Description("제목 아이콘"), DefaultValue(null)]
        public string? TitleIcon
        {
            get => titleIcon;
            set { value = Util.Normalize(value); if (titleIcon != value) { titleIcon = value; ApplyTitleIcon(); } }
        }

        /// <summary>쓰지 않는다. 색은 <see cref="BackgroundColor"/> 로 정한다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color BackColor { get => base.BackColor; set => base.BackColor = value; }

        /// <summary>쓰지 않는다. 색은 <see cref="TextColor"/> 로 정한다.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color ForeColor { get => base.ForeColor; set => base.ForeColor = value; }
        #endregion

        #region Member Variables
        private string backgroundColor = "surface", textColor = "text";
        private string? titleIcon;
        private Icon? titleIconImage;   // TitleIcon 으로 만든 아이콘(바꿀 때 이전 것을 지운다)
        #endregion

        #region Constructor
        /// <summary>DvForm 을 만든다.</summary>
        public DvForm()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.ResizeRedraw, true);
            ApplyColors();

            // 핸들이 생기기 전에 테마가 바뀌었을 수 있으므로 생길 때 한 번 다시 적용한다.
            HandleCreated += (_, _) => { DvTheme.CurrentChanged += OnThemeChanged; OnThemeChanged(null, EventArgs.Empty); };
            HandleDestroyed += (_, _) => DvTheme.CurrentChanged -= OnThemeChanged;
        }
        #endregion

        #region Override
        /// <summary>바탕(BackColor)은 WinForms 가 칠하고, 그 위에 다시 그릴 영역만 <see cref="OnDraw"/> 를 Skia 로 그린다.</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            SkiaPaint.Paint(e, ClientRectangle, canvas => OnDraw(canvas, DvTheme.Current));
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
        protected override void Dispose(bool disposing)
        {
            if (disposing) titleIconImage?.Dispose();
            base.Dispose(disposing);
        }
        #endregion

        #region Method
        /// <summary>폼에 그린다. 좌표는 클라이언트 좌표 그대로다. 바탕은 이미 칠해져 있다.</summary>
        /// <param name="canvas">캔버스</param>
        /// <param name="theme">현재 테마</param>
        protected virtual void OnDraw(SKCanvas canvas, DvTheme theme) { }

        // Form.BackColor 는 투명을 받지 않으므로 불투명으로.
        private void ApplyColors()
        {
            base.BackColor = Util.ToGdiColor(Util.ToColor(backgroundColor).WithAlpha(255));
            base.ForeColor = Util.ToGdiColor(Util.ToColor(textColor).WithAlpha(255));
        }

        private void ApplyTitleIcon()
        {
            if (DesignMode || !FontAwesome.Contains(titleIcon)) return;
            var old = titleIconImage;
            Icon = titleIconImage = MakeIcon(titleIcon!, Util.ToColor(textColor), (int)Math.Round(32 * DeviceDpi / 96F));
            old?.Dispose();
        }

        // PNG 한 장짜리 ICO 로 만든다. Icon.FromHandle 은 핸들을 해제하지 않아 테마가 바뀔 때마다 새기 때문.
        private static Icon MakeIcon(string iconString, SKColor color, int size)
        {
            using var bmp = new SKBitmap(size, size);
            using (var canvas = new SKCanvas(bmp))
            {
                canvas.Clear(SKColors.Transparent);
                Util.DrawIcon(canvas, iconString, size * 0.9F, SKRect.Create(size, size), color);
            }
            using var png = bmp.Encode(SKEncodedImageFormat.Png, 100);

            using var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)1);                // 예약, 형식(아이콘), 개수
                w.Write((byte)size); w.Write((byte)size); w.Write((byte)0); w.Write((byte)0);   // 너비, 높이, 색 수, 예약
                w.Write((short)1); w.Write((short)32); w.Write((int)png.Size); w.Write(22);    // 평면, 비트, 데이터 크기, 데이터 위치
                w.Write(png.ToArray());
            }
            ms.Position = 0;
            return new Icon(ms);
        }

        // 테마가 바뀌면 이미 열린 창의 제목 표시줄은 WinForms(SetColorMode)가 바꾸지 않으므로 직접 맞춘다.
        private void ApplyDarkTitleBar()
        {
            if (DesignMode) return;
            int dark = DvTheme.Current.IsDark ? 1 : 0;
            DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));   // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE
        }

        private void OnThemeChanged(object? sender, EventArgs e)
        {
            ApplyColors();
            ApplyDarkTitleBar();
            ApplyTitleIcon();
            Invalidate();
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
        #endregion
    }
}
