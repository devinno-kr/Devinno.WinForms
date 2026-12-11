using System.Runtime.CompilerServices;
using System.Text;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Menus
{
    /// <summary>
    /// v2 모양으로 메뉴를 그린다: 테마 색·글꼴, 안쪽 둥근 캡슐 강조(DvListBox 와 같은 규칙), 아이콘 문자열, fa 체크·화살표.
    /// </summary>
    internal sealed class MenuRenderer : ToolStripRenderer
    {
        private const float Inset = 4, CapsuleInset = 2;   // 96 DPI px: 펼침 항목 캡슐의 좌우·위아래 여백

        private readonly Func<ToolStripItem, string?> icon;
        private readonly IMenuColors colors;
        // 펼침 창의 이미지 여백(OnRenderImageMargin 이 항목보다 먼저 불린다) → 아이콘 문자열 자리
        private readonly ConditionalWeakTable<ToolStrip, StrongBox<Rectangle>> margins = new();

        internal MenuRenderer(Func<ToolStripItem, string?> icon, IMenuColors colors) { this.icon = icon; this.colors = colors; }

        private SKColor Back(ToolStrip? s) => MenuCommon.Base(s, colors);
        private SKColor Fore(ToolStrip? s) => MenuCommon.Text(s, colors);

        /// <summary>단축 글자 표시(&amp;)를 뺀 글자. &amp;&amp; 는 &amp; 하나.</summary>
        internal static string MenuText(string? text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != '&') { sb.Append(text[i]); continue; }
                if (i + 1 < text.Length && text[i + 1] == '&') { sb.Append('&'); i++; }
            }
            return sb.ToString();
        }

        private static float Scale(ToolStrip? s) => (s?.DeviceDpi ?? 96) / 96F;
        private static float FontPx(ToolStripItem item) => item.Font.SizeInPoints * (item.Owner?.DeviceDpi ?? 96) / 72F;
        private static SKColor Fade(SKColor c, ToolStripItem item) => item.Enabled ? c : c.WithAlpha((byte)Math.Round(c.Alpha * DvTheme.Current.DisabledOpacity));

        private static void Paint(Graphics g, Rectangle r, Action<SKCanvas> draw)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            SkiaPaint.Paint(new PaintEventArgs(g, r), r, draw);
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            var bg = Back(e.ToolStrip);
            Paint(e.Graphics, e.AffectedBounds, c => c.Clear(bg));
            if (e.ToolStrip is ToolStripDropDown dd) MenuCommon.Frame(dd, bg);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is not ToolStripDropDown || MenuCommon.SystemCorners) return;   // Windows 11 은 DWM 이 테두리를 그린다
            var r = new Rectangle(Point.Empty, e.ToolStrip.Size);
            var color = MenuCommon.Border(Back(e.ToolStrip));
            Paint(e.Graphics, r, c =>
            {
                using var p = new SKPaint { Color = color, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
                c.DrawRect(new SKRect(0.5F, 0.5F, r.Width - 0.5F, r.Height - 0.5F), p);
            });
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) => margins.AddOrUpdate(e.ToolStrip, new(e.AffectedBounds));

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var item = e.Item;
            if (!item.Enabled || !(item.Selected || item.Pressed)) return;
            float s = Scale(e.ToolStrip);
            bool drop = e.ToolStrip is ToolStripDropDown;
            var fill = Oklab.ShiftLightness(Back(e.ToolStrip), DvTheme.Current.HotList(item.Pressed));
            float cr = DvTheme.Current.CornerSmall * s, ix = drop ? Inset * s : 0, iy = CapsuleInset * s;
            var r = new Rectangle(Point.Empty, item.Size);
            Paint(e.Graphics, r, c =>
            {
                using var p = new SKPaint { IsAntialias = true, Color = fill };
                c.DrawRoundRect(new SKRect(ix, iy, r.Width - ix, r.Height - iy), cr, cr, p);
            });
        }

        // 펼침 창의 그림 칸(체크·그림·아이콘)을 캡슐 안쪽으로 옮기는 양. 가운데에 두면 캡슐 끝에 붙어 보인다
        private static int Shift(ToolStrip? ts) => ts is ToolStripDropDown ? (int)(Inset * Scale(ts)) : 0;

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var item = e.Item;
            // 체크 칸이 따로 있으면 늘 fa-check, 없으면(그림 칸 공용) 그림이 있을 때 그림 뒤에 눌린 면 상자
            bool picture = (item.Image != null || icon(item) != null) && e.ToolStrip is not ToolStripDropDownMenu { ShowCheckMargin: true };
            float s = Scale(e.ToolStrip);
            var r = Rectangle.Inflate(e.ImageRectangle, (int)(2 * s), (int)(2 * s));
            r.X += Shift(e.ToolStrip);
            if (picture)
            {
                // 그림이 있는 체크 항목: 그림 뒤에 눌린 면 상자
                var fill = Oklab.ShiftLightness(Back(e.ToolStrip), DvTheme.Current.HotList(true));
                float cr = DvTheme.Current.CornerSmall * s;
                Paint(e.Graphics, r, c => { using var p = new SKPaint { IsAntialias = true, Color = fill }; c.DrawRoundRect(SKRect.Create(r.X, r.Y, r.Width, r.Height), cr, cr, p); });
            }
            else
            {
                var color = Fade(Fore(e.ToolStrip), item);
                float px = FontPx(item);
                Paint(e.Graphics, r, c => Util.DrawIcon(c, "fa-check", px, SKRect.Create(r.X, r.Y, r.Width, r.Height), color));
            }
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            if (icon(e.Item) != null) return;   // 아이콘 문자열이 우선(글자 그릴 때 이미지 여백에 그린다)
            if (Shift(e.ToolStrip) is var dx and > 0 && e.Image != null)
            {
                var r = e.ImageRectangle; r.X += dx;
                base.OnRenderItemImage(new ToolStripItemImageRenderEventArgs(e.Graphics, e.Item, e.Image, r));
            }
            else base.OnRenderItemImage(e);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            var item = e.Item;
            bool drop = e.ToolStrip is ToolStripDropDown;
            bool shortcut = item is ToolStripMenuItem mi && e.Text != mi.Text;   // 메뉴 항목은 단축키 글자를 따로 한 번 더 그리게 한다
            var color = Fade(shortcut ? Util.ToColor("subtext") : Fore(e.ToolStrip), item);
            float px = FontPx(item);
            string family = Util.ToFontFamily(null), text = shortcut ? e.Text ?? "" : MenuText(e.Text);
            var align = !drop ? ContentAlignment.MiddleCenter : shortcut ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft;
            var tr = new Rectangle(e.TextRectangle.X, 0, e.TextRectangle.Width, item.Height);   // 세로는 항목 가운데(글자 칸은 GDI 기준이라 Skia 글자가 위로 뜬다)
            Paint(e.Graphics, tr, c => Util.DrawText(c, text, family, px, SKRect.Create(tr.X, tr.Y, tr.Width, tr.Height), color, align, false));

            if (!shortcut && icon(item) is { } ic && e.ToolStrip is ToolStripDropDownMenu { ShowImageMargin: true } dm && margins.TryGetValue(dm, out var m))
            {
                // 체크 칸·그림 칸이 둘 다 있으면 여백의 오른쪽 절반이 그림 칸
                var mr = m.Value;
                if (dm.ShowCheckMargin) mr = Rectangle.FromLTRB(mr.Left + mr.Width / 2, mr.Top, mr.Right, mr.Bottom);
                var r = new Rectangle(mr.Left - item.Bounds.Left + Shift(dm), 0, mr.Width, item.Height);
                Paint(e.Graphics, r, c => Util.DrawIcon(c, ic, px, SKRect.Create(r.X, r.Y, r.Width, r.Height), color));
            }
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            string name = e.Direction switch
            {
                ArrowDirection.Left => "fa-chevron-left",
                ArrowDirection.Up => "fa-chevron-up",
                ArrowDirection.Down => "fa-chevron-down",
                _ => "fa-chevron-right",
            };
            var color = Util.ToColor("subtext");
            if (e.Item is { Enabled: false } it) color = Fade(color, it);
            float px = (e.Item is { } i ? FontPx(i) : 12) * 0.8F;
            var r = e.ArrowRectangle;
            Paint(e.Graphics, r, c => Util.DrawIcon(c, name, px, SKRect.Create(r.X, r.Y, r.Width, r.Height), color));
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            var item = e.Item;
            float s = Scale(e.ToolStrip), w = Math.Max(1, MathF.Round(s));
            var r = new Rectangle(Point.Empty, item.Size);
            var color = Util.ToColor("divider");
            Paint(e.Graphics, r, c =>
            {
                using var p = new SKPaint { Color = color };
                if (e.Vertical) c.DrawRect(SKRect.Create(MathF.Floor(r.Width / 2F), Inset * s, w, r.Height - 2 * Inset * s), p);
                else c.DrawRect(SKRect.Create(Inset * s, MathF.Floor(r.Height / 2F), r.Width - 2 * Inset * s, w), p);
            });
        }
    }
}
