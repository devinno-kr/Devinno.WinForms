using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Dialogs
{
    /// <summary>
    /// 토스트 알림: 폼 오른쪽 아래에 짧은 알림을 잠깐 띄웠다가 흐려지며 닫는다. 누르면 바로 닫힌다. 포커스는 가져가지 않는다.
    /// 여러 개면 위로 쌓고 최대 3개까지 보인다(넘으면 가장 오래된 것을 닫는다). 폼을 옮기면 따라가고, 최소화하면 숨고, 닫히면 함께 닫힌다.
    /// </summary>
    /// <remarks>확인이 필요한 알림은 <see cref="DvMessageBox"/> 를 쓴다.</remarks>
    public static class DvToast
    {
        internal const int MaxVisible = 3;
        private static readonly Dictionary<Form, List<ToastWindow>> open = [];

        /// <summary>
        /// owner 의 오른쪽 아래에 알림을 띄운다. 다른 스레드에서 불러도 된다(owner 의 UI 스레드로 넘긴다).
        /// owner 가 아직 보이지 않거나 닫혔으면 아무것도 하지 않는다.
        /// </summary>
        /// <param name="owner">알림을 띄울 폼</param>
        /// <param name="message">알림 글(토스트 너비 340px 안에서 줄을 접는다)</param>
        /// <param name="kind">종류(색 띠·아이콘)</param>
        /// <param name="durationMs">보이는 시간(ms). 이 뒤에 흐려지며 닫힌다</param>
        /// <exception cref="ArgumentNullException">owner 가 null 일 때.</exception>
        /// <exception cref="ArgumentOutOfRangeException">durationMs 가 0 이하일 때.</exception>
        public static void Show(Form owner, string message, DvToastKind kind = DvToastKind.Info, int durationMs = 3000)
        {
            ArgumentNullException.ThrowIfNull(owner);
            if (durationMs <= 0) throw new ArgumentOutOfRangeException(nameof(durationMs), durationMs, "0 보다 커야 합니다.");
            if (owner.IsDisposed || !owner.IsHandleCreated) return;
            if (owner.InvokeRequired) { owner.BeginInvoke(() => Show(owner, message, kind, durationMs)); return; }
            if (!owner.Visible) return;

            if (!open.TryGetValue(owner, out var list))
            {
                open[owner] = list = [];
                owner.Move += OwnerChanged;
                owner.Resize += OwnerChanged;
                owner.VisibleChanged += OwnerChanged;
                owner.FormClosed += OwnerClosed;
            }
            while (list.Count >= MaxVisible) list[0].CloseNow();
            var w = new ToastWindow(owner, message ?? "", kind, durationMs);
            list.Add(w);
            Layout(owner);
            w.Start(Hidden(owner));
        }

        // 테스트용: owner 에 떠 있는 알림(오래된 것부터)
        internal static IReadOnlyList<ToastWindow> OpenFor(Form owner) => open.TryGetValue(owner, out var l) ? [.. l] : [];

        internal static void Remove(ToastWindow w)
        {
            if (!open.TryGetValue(w.OwnerForm, out var list) || !list.Remove(w)) return;
            if (list.Count > 0) { Layout(w.OwnerForm); return; }
            open.Remove(w.OwnerForm);
            w.OwnerForm.Move -= OwnerChanged;
            w.OwnerForm.Resize -= OwnerChanged;
            w.OwnerForm.VisibleChanged -= OwnerChanged;
            w.OwnerForm.FormClosed -= OwnerClosed;
        }

        private static bool Hidden(Form owner) => !owner.Visible || owner.WindowState == FormWindowState.Minimized;

        private static void OwnerChanged(object? sender, EventArgs e) { if (sender is Form f) Layout(f); }

        private static void OwnerClosed(object? sender, FormClosedEventArgs e)
        {
            if (sender is Form f && open.TryGetValue(f, out var list)) foreach (var w in list.ToList()) w.CloseNow();
        }

        // 클라이언트 오른쪽 아래 16px 안쪽에서 새것부터 위로 8px 간격으로 쌓는다
        private static void Layout(Form owner)
        {
            if (!owner.IsHandleCreated || !open.TryGetValue(owner, out var list)) return;   // owner 가 Dispose 되는 중이면 핸들이 없다
            bool hidden = Hidden(owner);
            float s = owner.DeviceDpi / 96F;
            var client = owner.RectangleToScreen(owner.ClientRectangle);
            int right = client.Right - (int)(16 * s), bottom = client.Bottom - (int)(16 * s);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                list[i].Place(right, bottom, hidden);
                bottom -= list[i].Body.Height + (int)(8 * s);
            }
        }
    }

    // 레이어드 창 한 장: Skia 로 그린 프리멀 BGRA 를 UpdateLayeredWindow 로 넘긴다(부드러운 모서리·그림자). 활성화되지 않는다
    internal sealed class ToastWindow : Form
    {
        private const int FadeMs = 200;

        internal Form OwnerForm { get; }
        internal string Message { get; }
        internal DvToastKind Kind { get; }
        /// <summary>몸체 크기(px). 창은 사방으로 그림자 여백(<see cref="Pad"/>)만큼 크다.</summary>
        internal Size Body { get; }
        internal int Pad { get; }

        private readonly DvTheme theme = DvTheme.Current;
        private readonly float s;
        private readonly int duration;
        private readonly System.Windows.Forms.Timer timer = new() { Interval = 15 };
        private readonly Stopwatch clock = new();
        private long fadeFrom = -1;
        private bool closing;

        public ToastWindow(Form owner, string message, DvToastKind kind, int durationMs)
        {
            OwnerForm = owner; Message = message; Kind = kind; duration = durationMs;
            s = owner.DeviceDpi / 96F;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Owner = owner;   // owner 위에만 뜬다(다른 앱 위로는 아님)

            float width = 340 * s;   // 너비를 하나로: 쌓였을 때 왼쪽 끝이 맞는다
            var ts = Util.MeasureText(message, Util.ToFontFamily(null), FontPx, DvFontStyle.Normal, width - TextLeft - 14 * s);
            Body = new Size((int)MathF.Ceiling(width), (int)MathF.Ceiling(Math.Max(48 * s, ts.Height + 28 * s)));
            Pad = (int)MathF.Ceiling((theme.ShadowBlur + Math.Max(Math.Abs(theme.ShadowOffsetX), Math.Abs(theme.ShadowOffsetY))) * s) + 1;
            Size = new Size(Body.Width + Pad * 2, Body.Height + Pad * 2);
            timer.Tick += (_, _) => Tick();
        }

        private float FontPx => theme.FontSizeMd * OwnerForm.DeviceDpi / 72F;
        private float TextLeft => (4 + 14 + 18 + 10) * s;   // 띠 + 여백 + 아이콘 + 간격

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80000 | 0x08000000 | 0x80;   // WS_EX_LAYERED | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = 3; return; }   // WM_MOUSEACTIVATE → MA_NOACTIVATE
            base.WndProc(ref m);
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); BeginFade(); }

        internal void Start(bool hidden)
        {
            CreateHandle();
            Push(255, true);
            if (!hidden) Show();
            clock.Start();
            timer.Start();
        }

        // 몸체 오른쪽 아래를 (right, bottom) 에. 창은 그림자 여백만큼 바깥으로
        internal void Place(int right, int bottom, bool hidden)
        {
            Location = new Point(right - Body.Width - Pad, bottom - Body.Height - Pad);
            if (!IsHandleCreated || closing) return;
            if (hidden && Visible) Hide();
            else if (!hidden && !Visible) { Show(); Push(Alpha(), true); }
        }

        internal void BeginFade() { if (fadeFrom < 0) fadeFrom = clock.ElapsedMilliseconds; }

        internal void CloseNow()
        {
            if (closing) return;
            closing = true;
            timer.Stop();
            DvToast.Remove(this);
            Close();
        }

        // FormClosed 가 아니라 여기서 푼다: 닫히면(모달이 아닌 창) WinForms 가 Dispose 하고, owner 가 Close 없이 Dispose 되면 FormClosed 는 오지 않는다
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                if (!closing) { closing = true; DvToast.Remove(this); }
            }
            base.Dispose(disposing);
        }

        private void Tick()
        {
            if (fadeFrom < 0 && clock.ElapsedMilliseconds >= duration) BeginFade();
            if (fadeFrom < 0) return;
            byte a = Alpha();
            if (a == 0) CloseNow();
            else if (Visible) Push(a, false);
        }

        private byte Alpha() => fadeFrom < 0 ? (byte)255 : (byte)Math.Clamp(255 * (1 - (clock.ElapsedMilliseconds - fadeFrom) / (float)FadeMs), 0, 255);

        // 창 전체(그림자 여백 포함)를 그린다. (0,0) = 창 왼쪽 위
        internal void Draw(SKCanvas canvas)
        {
            canvas.Clear(SKColors.Transparent);
            var body = SKRect.Create(Pad, Pad, Body.Width, Body.Height);
            float corner = theme.Corner * s;
            var kindColor = Kind switch { DvToastKind.Success => theme.Success, DvToastKind.Warning => theme.Warning, DvToastKind.Error => theme.Danger, _ => theme.Info };
            string icon = Kind switch { DvToastKind.Success => "fa-circle-check", DvToastKind.Warning => "fa-triangle-exclamation", DvToastKind.Error => "fa-circle-xmark", _ => "fa-circle-info" };

            if (theme.ShadowBlur > 0 && theme.Shadow.Alpha > 0)
            {
                using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, theme.ShadowBlur * s / 3F);
                using var sp = new SKPaint { IsAntialias = true, Color = theme.Shadow, MaskFilter = blur };
                var rs = body; rs.Offset(theme.ShadowOffsetX * s, theme.ShadowOffsetY * s);
                canvas.DrawRoundRect(rs, corner, corner, sp);
            }
            InputBox.Draw(canvas, body, "surface.br9", "border", 1, theme.Corner, s);

            canvas.Save();
            using (var rr = new SKRoundRect(body, corner)) canvas.ClipRoundRect(rr, antialias: true);
            using (var p = new SKPaint { Color = kindColor }) canvas.DrawRect(body.Left, body.Top, 4 * s, body.Height, p);
            canvas.Restore();

            float iconLeft = body.Left + (4 + 14) * s;
            Util.DrawIcon(canvas, icon, 18 * s, new SKRect(iconLeft, body.Top, iconLeft + 18 * s, body.Bottom), kindColor);
            var textRect = new SKRect(body.Left + TextLeft, body.Top + 14 * s, body.Right - 14 * s, body.Bottom - 14 * s);
            Util.DrawText(canvas, Message, Util.ToFontFamily(null), FontPx, DvFontStyle.Normal, textRect, theme.Text, ContentAlignment.MiddleLeft, true);
        }

        // withBits = 그림을 새로 넘긴다. 아니면 투명도만 바꾼다
        private void Push(byte alpha, bool withBits)
        {
            if (!IsHandleCreated) return;
            var blend = new BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = alpha, AlphaFormat = 1 };   // AC_SRC_OVER, AC_SRC_ALPHA
            if (!withBits) { UpdateLayeredWindowAlpha(Handle, 0, 0, 0, 0, 0, 0, ref blend, 2); return; }

            int w = Width, h = Height;
            nint screen = GetDC(0), mem = CreateCompatibleDC(screen);
            var bi = new BITMAPINFOHEADER { biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>(), biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32 };   // 위가 먼저(top-down)
            nint hbmp = CreateDIBSection(screen, ref bi, 0, out nint bits, 0, 0);
            try
            {
                if (hbmp == 0 || bits == 0) return;
                using (var bmp = new SKBitmap())
                {
                    bmp.InstallPixels(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul), bits, w * 4);
                    using var canvas = new SKCanvas(bmp);
                    Draw(canvas);
                    canvas.Flush();
                }
                nint old = SelectObject(mem, hbmp);
                var dst = new POINT { X = Left, Y = Top }; var src = new POINT(); var size = new SIZE { cx = w, cy = h };
                UpdateLayeredWindow(Handle, screen, ref dst, ref size, mem, ref src, 0, ref blend, 2);   // ULW_ALPHA
                SelectObject(mem, old);
            }
            finally
            {
                if (hbmp != 0) DeleteObject(hbmp);
                DeleteDC(mem);
                ReleaseDC(0, screen);
            }
        }

        // 레이어드 창은 그림을 UpdateLayeredWindow 로만 받는다(WM_PAINT 로 그리지 않는다)
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { }

        #region Win32
        [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] private struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] private struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth, biHeight;
            public ushort biPlanes, biBitCount;
            public uint biCompression, biSizeImage;
            public int biXPelsPerMeter, biYPelsPerMeter;
            public uint biClrUsed, biClrImportant;
        }

        [DllImport("user32.dll")] private static extern bool UpdateLayeredWindow(nint hwnd, nint hdcDst, ref POINT pptDst, ref SIZE psize, nint hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll", EntryPoint = "UpdateLayeredWindow")] private static extern bool UpdateLayeredWindowAlpha(nint hwnd, nint hdcDst, nint pptDst, nint psize, nint hdcSrc, nint pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll")] private static extern nint GetDC(nint hwnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(nint hwnd, nint hdc);
        [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint hdc);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint hdc);
        [DllImport("gdi32.dll")] private static extern nint CreateDIBSection(nint hdc, ref BITMAPINFOHEADER bmi, uint usage, out nint bits, nint section, uint offset);
        [DllImport("gdi32.dll")] private static extern nint SelectObject(nint hdc, nint obj);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint obj);
        #endregion
    }
}
