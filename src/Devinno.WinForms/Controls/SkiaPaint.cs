using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// PaintEventArgs 에 Skia 로 그린다. DvControl·DvForm 이 같이 쓴다.
    /// 더블 버퍼링 중이면 WinForms 의 버퍼(32bpp DIB)에 바로 그리고, 아니면(더블 버퍼 끔·인쇄 등) 그때만 임시 비트맵에 그려 옮긴다.
    /// </summary>
    internal static class SkiaPaint
    {
        /// <summary>
        /// 0 보다 크면 WM_PRINTCLIENT 처리 중(DrawToBitmap, VS 디자이너의 끌기 그림 등). DvControl·DvForm 이 올리고 내린다.
        /// 이때 받는 HDC 는 줄 순서를 알 수 없고(GetObject 는 biHeight 를 늘 양수로 준다) 뷰포트 원점도 옮겨져 있어 바로 그리지 않는다.
        /// 자식이 인쇄되는 동안 부모 바탕도 같은 HDC 로 그리므로 컨트롤마다가 아니라 스레드 하나에 한 값이다.
        /// </summary>
        [ThreadStatic] internal static int Printing;

        /// <summary>다시 그릴 영역(e.ClipRectangle ∩ client)만 그린다. draw 가 받는 캔버스 좌표는 클라이언트 좌표 그대로다.</summary>
        public static void Paint(PaintEventArgs e, Rectangle client, Action<SKCanvas> draw)
        {
            var clip = Rectangle.Intersect(e.ClipRectangle, client);
            if (clip.Width <= 0 || clip.Height <= 0) return;
            if (Printing > 0 || !TryPaintDirect(e.Graphics, clip, draw)) PaintCopy(e.Graphics, clip, draw);
        }

        // Graphics 가 그리고 있는 DIB 의 픽셀 메모리에 SKSurface 를 씌워 그린다(복사 없음).
        private static bool TryPaintDirect(Graphics g, Rectangle clip, Action<SKCanvas> draw)
        {
            // 평행 이동만 있는 Graphics 여야 HDC 좌표로 옮길 수 있다(부모 바탕 그리기는 TranslateTransform 을 쓴다).
            if (g.PageScale != 1 || g.PageUnit is not (GraphicsUnit.Pixel or GraphicsUnit.Display)) return false;
            var m = g.TransformElements;
            if (m.M11 != 1 || m.M12 != 0 || m.M21 != 0 || m.M22 != 1) return false;

            var hdc = g.GetHdc();
            try
            {
                int size = Marshal.SizeOf<DIBSECTION>();
                if (GetObject(GetCurrentObject(hdc, OBJ_BITMAP), size, out var ds) != size) return false;   // DIB 가 아님
                var bm = ds.dsBm;
                var bi = ds.dsBmih;
                bool bgrx = bi.biCompression == BI_RGB
                         || (bi.biCompression == BI_BITFIELDS && ds.dsBitfields0 == 0xFF0000 && ds.dsBitfields1 == 0xFF00 && ds.dsBitfields2 == 0xFF);
                if (bm.bmBitsPixel != 32 || bm.bmBits == 0 || !bgrx) return false;

                GdiFlush();   // DIB 메모리를 직접 만지기 전에 GDI 가 미뤄 둔 그리기를 끝낸다
                var info = new SKImageInfo(bm.bmWidth, bm.bmHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
                using var surface = SKSurface.Create(info, bm.bmBits, bm.bmWidthBytes);
                if (surface is null) return false;

                var canvas = surface.Canvas;
                // WinForms 더블 버퍼는 아래에서 위로 쌓인 DIB 다. GetObject 의 biHeight 는 순서와 상관없이 늘 양수라 이 조건은 사실상 늘 참이다:
                // 위에서 아래로 쌓인 HDC(GDI+ Bitmap 의 GetHdc 등)를 받는 경우로 확인한 것은 WM_PRINTCLIENT(DrawToBitmap, 디자이너 끌기 그림)뿐이고, 그때는 Printing 으로 이 경로를 건너뛴다.
                if (bi.biHeight > 0) { canvas.Translate(0, bm.bmHeight); canvas.Scale(1, -1); }
                canvas.Translate(m.M31, m.M32);
                canvas.ClipRect(SKRect.Create(clip.X, clip.Y, clip.Width, clip.Height));
                draw(canvas);
                canvas.RestoreToCount(1);   // 남은 SaveLayer(비활성 흐리게 등)를 합성한다. 안 하면 레이어가 버려진다
                return true;
            }
            finally
            {
                g.ReleaseHdc(hdc);
            }
        }

        // DIB 에 바로 그릴 수 없을 때: 그 영역 크기 임시 비트맵에 그려 알파 합성한다.
        private static void PaintCopy(Graphics g, Rectangle clip, Action<SKCanvas> draw)
        {
            using var bitmap = new SKBitmap(new SKImageInfo(clip.Width, clip.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
            using (var canvas = new SKCanvas(bitmap))
            {
                canvas.Clear(SKColors.Transparent);
                canvas.Translate(-clip.X, -clip.Y);
                draw(canvas);
                canvas.RestoreToCount(1);
            }
            using var image = new Bitmap(clip.Width, clip.Height, bitmap.RowBytes, PixelFormat.Format32bppPArgb, bitmap.GetPixels());
            g.CompositingMode = CompositingMode.SourceOver;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(image, clip, new Rectangle(0, 0, clip.Width, clip.Height), GraphicsUnit.Pixel);
        }

        #region Win32
        private const int OBJ_BITMAP = 7, BI_RGB = 0, BI_BITFIELDS = 3;

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAP
        {
            public int bmType, bmWidth, bmHeight, bmWidthBytes;
            public ushort bmPlanes, bmBitsPixel;
            public nint bmBits;
        }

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

        [StructLayout(LayoutKind.Sequential)]
        private struct DIBSECTION
        {
            public BITMAP dsBm;
            public BITMAPINFOHEADER dsBmih;
            public uint dsBitfields0, dsBitfields1, dsBitfields2;
            public nint dshSection;
            public uint dsOffset;
        }

        [DllImport("gdi32.dll")] private static extern nint GetCurrentObject(nint hdc, int type);
        [DllImport("gdi32.dll", EntryPoint = "GetObjectW")] private static extern int GetObject(nint h, int size, out DIBSECTION ds);
        [DllImport("gdi32.dll")] private static extern bool GdiFlush();
        #endregion
    }
}
