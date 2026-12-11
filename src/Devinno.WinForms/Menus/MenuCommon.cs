using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Menus
{
    /// <summary>메뉴가 정한 색(색 문자열). null 이면 테마 색.</summary>
    internal interface IMenuColors
    {
        /// <summary>strip(이 메뉴의 막대·펼침 창) 바탕색.</summary>
        string? BackFor(ToolStrip? strip);
        /// <summary>strip 글자색.</summary>
        string? TextFor(ToolStrip? strip);
    }

    /// <summary>DvMenuStrip·DvContextMenuStrip 이 같이 쓰는 테마 적용·아이콘 맵·펼침 창 테두리.</summary>
    internal static class MenuCommon
    {
        /// <summary>펼침 항목 높이(96 DPI px). DvListBox 행과 같다.</summary>
        internal const float ItemHeight = 30;

        // Windows 11 부터 DWM 이 창 모서리를 둥글게 하고 테두리 색을 정할 수 있다
        internal static readonly bool SystemCorners = Environment.OSVersion.Version.Build >= 22000;

        /// <summary>바탕색: 메뉴가 정한 색, 없으면 펼침 창은 surface.ev3(DvComboBox 펼친 목록과 같음), 막대는 surface.</summary>
        internal static SKColor Base(ToolStrip? strip, IMenuColors colors) => Util.ToColor(colors.BackFor(strip) ?? (strip is ToolStripDropDown ? "surface.ev3" : "surface"));

        /// <summary>글자색: 메뉴가 정한 색, 없으면 text.</summary>
        internal static SKColor Text(ToolStrip? strip, IMenuColors colors) => Util.ToColor(colors.TextFor(strip) ?? "text");

        /// <summary>펼침 창 테두리 색(border.op8 을 바탕 위에 섞은 불투명 색).</summary>
        internal static SKColor Border(SKColor back) => InputBox.Over(Util.ToColor("border.op8"), back);

        internal static Color Gdi(SKColor c) => Color.FromArgb(c.Red, c.Green, c.Blue);

        /// <summary>테마 색·글꼴을 넣는다. 만든 글꼴은 <paramref name="font"/> 에 두고 이전 것은 지운다.</summary>
        internal static void ApplyTheme(ToolStrip strip, IMenuColors colors, ref Font? font)
        {
            var t = DvTheme.Current;
            var old = font;
            font = new Font(t.FontFamily, t.FontSizeMd);
            strip.Font = font;
            old?.Dispose();
            FitItems(strip);
            ApplyColors(strip, colors);
        }

        /// <summary>색을 넣고 열린 펼침 창까지 다시 그린다.</summary>
        internal static void ApplyColors(ToolStrip strip, IMenuColors colors)
        {
            strip.BackColor = Gdi(Base(strip, colors));
            strip.ForeColor = Gdi(Text(strip, colors));
            Invalidate(strip);
        }

        /// <summary>펼침 항목 높이를 <see cref="ItemHeight"/> 에 맞춘다(위아래 Padding). 디자이너의 항목은 건드리지 않는다(Padding 이 저장되므로).</summary>
        internal static void FitItems(ToolStrip strip)
        {
            foreach (ToolStripItem item in strip.Items)
            {
                if (item is ToolStripMenuItem mi && strip is ToolStripDropDown && mi.Site?.DesignMode != true)
                {
                    int target = (int)MathF.Round(ItemHeight * strip.DeviceDpi / 96F);
                    var p = mi.Padding;
                    int diff = target - mi.GetPreferredSize(Size.Empty).Height;
                    if (diff != 0)
                    {
                        int top = Math.Max(0, p.Top + diff / 2), bottom = Math.Max(0, p.Bottom + diff - diff / 2);
                        mi.Padding = new Padding(p.Left, top, p.Right, bottom);
                    }
                }
                if (item is ToolStripDropDownItem dd && dd.HasDropDownItems) FitItems(dd.DropDown);
            }
        }

        /// <summary>
        /// 펼침 창이 열리기 직전(소유 항목의 DropDownOpening 처리기가 항목을 채운 뒤)에 항목 높이를 맞추고, 그 아래 하위 펼침 창에도 같은 처리를 붙인다.
        /// </summary>
        internal static void Hook(ToolStripDropDown dd) { dd.Opening -= OnDropDownOpening; dd.Opening += OnDropDownOpening; }

        internal static void Unhook(ToolStripDropDown dd) => dd.Opening -= OnDropDownOpening;

        private static void OnDropDownOpening(object? sender, CancelEventArgs e) { if (sender is ToolStripDropDown dd) Prepare(dd); }

        /// <summary>항목 높이를 맞추고, 항목이 있는 하위 펼침 창에 <see cref="Hook"/> 을 붙인다.</summary>
        internal static void Prepare(ToolStrip strip)
        {
            FitItems(strip);
            foreach (ToolStripItem item in strip.Items)
                if (item is ToolStripDropDownItem d && d.HasDropDownItems) Hook(d.DropDown);
        }

        /// <summary>핸들이 있는 펼침 창(열려 있을 수 있음)까지 다시 그린다.</summary>
        internal static void Invalidate(ToolStrip strip)
        {
            strip.Invalidate();
            foreach (ToolStripItem item in strip.Items)
                if (item is ToolStripDropDownItem dd && dd.HasDropDownItems && dd.DropDown.IsHandleCreated) Invalidate(dd.DropDown);
        }

        /// <summary>아이콘 맵에 넣거나(비우면) 뺀다. 맵은 항목을 붙잡지 않는다(Items.Clear 로 버린 항목도 수거된다).</summary>
        internal static void SetIcon(ConditionalWeakTable<ToolStripItem, string> icons, ToolStripItem item, string? icon)
        {
            ArgumentNullException.ThrowIfNull(item);
            icon = Util.Normalize(icon);
            if (icon is null) icons.Remove(item); else icons.AddOrUpdate(item, icon);
            item.Invalidate();
        }

        internal static string? GetIcon(ConditionalWeakTable<ToolStripItem, string> icons, ToolStripItem item) => icons.TryGetValue(item, out var v) ? v : null;

        /// <summary>
        /// item 이 root 아래(하위 펼침 창 포함)에 있는지. 맨 위만 비교하지 않는다:
        /// VS 디자이너는 컨텍스트 메뉴를 자기 막대의 가짜 항목(OwnerItem) 아래에 붙여 펼친다.
        /// </summary>
        internal static bool Under(ToolStripItem item, ToolStrip root)
        {
            for (var o = item.Owner; o != null; o = (o as ToolStripDropDown)?.OwnerItem?.Owner)
                if (o == root) return true;
            return false;
        }

        /// <summary>Windows 11: 펼침 창 모서리를 둥글게, 테두리를 테마 색으로(시스템 그림자 유지).</summary>
        internal static void Frame(ToolStripDropDown dd, SKColor back)
        {
            if (!SystemCorners || !dd.IsHandleCreated) return;
            float c = DvTheme.Current.Corner;
            int pref = c >= 6 ? 2 : c > 0 ? 3 : 1;   // DWMWCP_ROUND(8px) / ROUNDSMALL(4px) / DONOTROUND
            DwmSetWindowAttribute(dd.Handle, 33, ref pref, 4);
            var b = Border(back);
            int color = b.Red | b.Green << 8 | b.Blue << 16;
            DwmSetWindowAttribute(dd.Handle, 34, ref color, 4);
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    }
}
