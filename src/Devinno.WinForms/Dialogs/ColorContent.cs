using System.Globalization;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Dialogs
{
    /// <summary>
    /// 색 고르기 내용(<see cref="DvColorPickerBox"/>·그리드 펼침 창 공용). 왼쪽 사각형(가로 = 채도, 세로 = 명도)과 색상 막대를 끌어서 고르고,
    /// 오른쪽에 이전·선택 색과 R·G·B·16진수 값을 보인다(R·G·B 를 누르면 키패드, 16진수를 누르면 키보드). 투명도는 다루지 않는다.
    /// </summary>
    internal sealed class ColorContent : PickerContent
    {
        private const float Gap = 6, HueWidth = 28, PanelWidth = 150, RowHeight = 40, LabelHeight = 20, Marker = 7;   // 96 DPI 기준 px
        private static readonly string[] Names = ["R", "G", "B"];

        private float hue, sat, val;      // 0~360, 0~1, 0~1
        private SKColor? rgb;             // 숫자로 넣은 색(처음 색 포함). HSV 로 되돌리면 1 씩 어긋나서 끌기 전까지는 이 값 그대로
        private SKColor origin;
        private float scale = 1;
        private SKRect svBox, hueBox, oldBox, newBox, hexBox, oldLabel, newLabel;
        private readonly SKRect[] rgbBoxes = new SKRect[3], rgbLabels = new SKRect[3];
        private enum Drag { None, Sv, Hue }
        private Drag drag;
        private int pressBox = -1;        // 0~2 = R·G·B, 3 = 16진수

        /// <summary>넣으면 처음 색(투명도는 버린다, 누름·끌기 상태도 처음으로). 읽으면 지금 고른 색(불투명).</summary>
        public SKColor Value
        {
            get => rgb ?? SKColor.FromHsv(hue, sat * 100, val * 100);
            set
            {
                origin = value.WithAlpha(255);
                hue = 0; SetColor(origin);
                drag = Drag.None; pressBox = -1;
            }
        }

        public override SizeF MinimumSize(float scale) => new(400 * scale, 240 * scale);

        public override void Layout(SKRect content, float s)
        {
            scale = s;
            float g = Gap * s;
            float pw = Math.Min(PanelWidth * s, content.Width / 3), hw = HueWidth * s;
            var panel = new SKRect(content.Right - pw, content.Top, content.Right, content.Bottom);
            hueBox = new SKRect(panel.Left - g * 2 - hw, content.Top, panel.Left - g * 2, content.Bottom);
            svBox = new SKRect(content.Left, content.Top, Math.Max(content.Left, hueBox.Left - g * 2), content.Bottom);

            // 오른쪽: [이전|선택] 이름, 색 견본, R·G·B 줄, 16진수 줄
            float lh = LabelHeight * s, rh = Math.Max(1, Math.Min(RowHeight * s, (panel.Height - lh - g * 5) / 5));
            float y = panel.Top, half = (panel.Width - g) / 2;
            oldLabel = SKRect.Create(panel.Left, y, half, lh); newLabel = SKRect.Create(panel.Left + half + g, y, half, lh);
            y += lh;
            oldBox = SKRect.Create(panel.Left, y, half, rh); newBox = SKRect.Create(panel.Left + half + g, y, half, rh);
            y += rh + g * 2;
            float nw = Math.Min(24 * s, panel.Width / 4);
            for (int i = 0; i < 3; i++)
            {
                rgbLabels[i] = SKRect.Create(panel.Left, y, nw, rh);
                rgbBoxes[i] = new SKRect(panel.Left + nw, y, panel.Right, y + rh);
                y += rh + g;
            }
            hexBox = new SKRect(panel.Left + nw, y, panel.Right, y + rh);
        }

        public override void Draw(SKCanvas canvas, DvTheme theme, float fontPx, SKColor back)
        {
            float s = scale, corner = theme.Corner * s;
            string family = Util.ToFontFamily(null);
            var text = Util.ToColor("text");
            var sub = Util.ToColor("subtext");
            var cur = Value;
            using var p = new SKPaint { IsAntialias = true };

            // 채도·명도 사각형: 색상 → 왼쪽 흰색 → 아래 검정
            if (svBox.Width > 0 && svBox.Height > 0)
            {
                canvas.Save();
                using (var rr = new SKRoundRect(svBox, corner)) canvas.ClipRoundRect(rr, antialias: true);
                p.Color = SKColor.FromHsv(hue, 100, 100); canvas.DrawRect(svBox, p);
                using (var sh = SKShader.CreateLinearGradient(new(svBox.Left, 0), new(svBox.Right, 0), [SKColors.White, SKColors.White.WithAlpha(0)], SKShaderTileMode.Clamp))
                { p.Shader = sh; canvas.DrawRect(svBox, p); }
                using (var sh = SKShader.CreateLinearGradient(new(0, svBox.Top), new(0, svBox.Bottom), [SKColors.Black.WithAlpha(0), SKColors.Black], SKShaderTileMode.Clamp))
                { p.Shader = sh; canvas.DrawRect(svBox, p); }
                p.Shader = null;
                canvas.Restore();
                var m = new SKPoint(svBox.Left + sat * svBox.Width, svBox.Top + (1 - val) * svBox.Height);
                DrawRing(canvas, p, m, Marker * s, s);
            }

            // 색상 막대(위 0° → 아래 360°)
            if (hueBox.Height > 0)
            {
                var cols = Enumerable.Range(0, 7).Select(i => SKColor.FromHsv(i * 60 % 360, 100, 100)).ToArray();
                using (var sh = SKShader.CreateLinearGradient(new(0, hueBox.Top), new(0, hueBox.Bottom), cols, SKShaderTileMode.Clamp))
                { p.Shader = sh; canvas.DrawRoundRect(hueBox, corner, corner, p); }
                p.Shader = null;
                float y = hueBox.Top + hue / 360F * hueBox.Height, k = 3 * s;
                var bar = new SKRect(hueBox.Left - k, y - k, hueBox.Right + k, y + k);
                p.Style = SKPaintStyle.Stroke;
                p.StrokeWidth = 3 * s; p.Color = SKColors.Black.WithAlpha(120); canvas.DrawRoundRect(bar, k, k, p);
                p.StrokeWidth = 2 * s; p.Color = SKColors.White; canvas.DrawRoundRect(bar, k, k, p);
                p.Style = SKPaintStyle.Fill;
            }

            // 이전·선택 견본
            Util.DrawText(canvas, "이전", family, fontPx * 0.9F, DvFontStyle.Normal, oldLabel, sub, ContentAlignment.MiddleCenter, false);
            Util.DrawText(canvas, "선택", family, fontPx * 0.9F, DvFontStyle.Normal, newLabel, sub, ContentAlignment.MiddleCenter, false);
            InputBox.Draw(canvas, oldBox, Hex(origin), "border", 1, theme.Corner, s);
            InputBox.Draw(canvas, newBox, Hex(cur), "border", 1, theme.Corner, s);

            // R·G·B·16진수
            byte[] rgb = [cur.Red, cur.Green, cur.Blue];
            var pad = 10 * s;
            for (int i = 0; i < 3; i++)
            {
                Util.DrawText(canvas, Names[i], family, fontPx, DvFontStyle.Bold, rgbLabels[i], sub, ContentAlignment.MiddleLeft, false);
                InputBox.Draw(canvas, rgbBoxes[i], "surface.ev3", pressBox == i ? "primary" : "border", 1, theme.Corner, s);
                var rt = rgbBoxes[i]; rt.Inflate(-pad, 0);
                Util.DrawText(canvas, rgb[i].ToString(), family, fontPx, DvFontStyle.Normal, rt, text, ContentAlignment.MiddleRight, false);
            }
            Util.DrawText(canvas, "#", family, fontPx, DvFontStyle.Bold, SKRect.Create(rgbLabels[0].Left, hexBox.Top, rgbLabels[0].Width, hexBox.Height), sub, ContentAlignment.MiddleLeft, false);
            InputBox.Draw(canvas, hexBox, "surface.ev3", pressBox == 3 ? "primary" : "border", 1, theme.Corner, s);
            var hr = hexBox; hr.Inflate(-pad, 0);
            Util.DrawText(canvas, Hex(cur)[1..], family, fontPx, DvFontStyle.Normal, hr, text, ContentAlignment.MiddleRight, false);
        }

        public override void Down(Point p)
        {
            if (svBox.Contains(p.X, p.Y)) { drag = Drag.Sv; DragTo(p); }
            else if (HueHit().Contains(p.X, p.Y)) { drag = Drag.Hue; DragTo(p); }
            else
            {
                pressBox = Array.FindIndex(rgbBoxes, r => r.Contains(p.X, p.Y));
                if (pressBox < 0 && hexBox.Contains(p.X, p.Y)) pressBox = 3;
                Redraw();
            }
        }

        public override void Move(Point p) { if (drag != Drag.None) DragTo(p); }

        public override void Up(Point p)
        {
            if (drag != Drag.None) { DragTo(p); drag = Drag.None; }
            if (pressBox < 0) return;
            int i = pressBox; pressBox = -1; Redraw();
            if (i < 3 && rgbBoxes[i].Contains(p.X, p.Y))
            {
                var c = Value; byte[] rgb = [c.Red, c.Green, c.Blue];
                if (InputDialogs.Keypad.ShowKeypad<int>(Names[i], rgb[i], 0, 255) is { } v) { rgb[i] = (byte)v; SetColor(new SKColor(rgb[0], rgb[1], rgb[2])); }
            }
            else if (i == 3 && hexBox.Contains(p.X, p.Y) && InputDialogs.Keyboard.ShowKeyboard("16진수 (RRGGBB)", Hex(Value)[1..]) is { } h && TryHex(h, out var hc))
                SetColor(hc);
        }

        public override void CaptureLost() => drag = Drag.None;

        // 막대는 좁아서 좌우로 조금 넓게 잡는다
        private SKRect HueHit() { var r = hueBox; r.Inflate(Gap * scale, 0); return r; }

        private void DragTo(Point pt)
        {
            if (drag == Drag.Sv && svBox.Width > 0 && svBox.Height > 0)
            {
                sat = Math.Clamp((pt.X - svBox.Left) / svBox.Width, 0, 1);
                val = 1 - Math.Clamp((pt.Y - svBox.Top) / svBox.Height, 0, 1);
            }
            else if (drag == Drag.Hue && hueBox.Height > 0)
                hue = Math.Clamp((pt.Y - hueBox.Top) / hueBox.Height, 0, 1) * 360 % 360;   // 끝(360°)은 0° 와 같은 빨강
            rgb = null;
            Redraw();
        }

        // RGB → HSV. 회색(채도 0)·검정(명도 0)이면 색상·채도는 앞 값을 둔다(막대·표시가 튀지 않게)
        private void SetColor(SKColor c)
        {
            c.ToHsv(out float h, out float sv, out float v);
            if (v > 0 && sv > 0) hue = h;
            if (v > 0) sat = sv / 100;
            val = v / 100;
            rgb = c.WithAlpha(255);
            Redraw();
        }

        private static string Hex(SKColor c) => $"#{c.Red:X2}{c.Green:X2}{c.Blue:X2}";

        internal static bool TryHex(string s, out SKColor c)
        {
            s = s.Trim().TrimStart('#');
            c = default;
            if (s.Length != 6 || !uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var u)) return false;
            c = new SKColor((byte)(u >> 16), (byte)(u >> 8), (byte)u);
            return true;
        }

        private static void DrawRing(SKCanvas canvas, SKPaint p, SKPoint m, float r, float s)
        {
            p.Style = SKPaintStyle.Stroke;
            p.StrokeWidth = 3 * s; p.Color = SKColors.Black.WithAlpha(120); canvas.DrawCircle(m, r, p);
            p.StrokeWidth = 2 * s; p.Color = SKColors.White; canvas.DrawCircle(m, r, p);
            p.Style = SKPaintStyle.Fill;
        }
    }
}
