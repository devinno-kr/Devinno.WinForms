using System.Collections.Concurrent;
using System.Drawing;
using System.Globalization;
using System.Text;
using Devinno.WinForms.Icons;
using Devinno.WinForms.Themes;
using SkiaSharp;

namespace Devinno.WinForms.Utils
{
    public static partial class Util
    {
        #region DrawText
        /// <summary>
        /// 영역 안에 글자를 그린다(영역 밖은 잘린다).
        /// <list type="bullet">
        /// <item>글꼴에 없는 글자(한글 등)는 시스템 대체 글꼴(예: 맑은 고딕)로 그린다.</item>
        /// <item>줄바꿈 문자로 줄을 나누고, <paramref name="wordWrap"/> 이면 공백 기준으로 접는다. 한 단어가 영역보다 길면 글자 단위로 자른다.</item>
        /// <item>세로 위치는 줄 높이 기준이다.</item>
        /// </list>
        /// </summary>
        /// <param name="canvas">캔버스</param>
        /// <param name="text">글자</param>
        /// <param name="fontFamily">글꼴 이름. null·빈 문자열이면 테마 글꼴</param>
        /// <param name="fontSize">글자 크기(px)</param>
        /// <param name="style">글자 모양(굵게·기울임)</param>
        /// <param name="bounds">그릴 영역</param>
        /// <param name="color">색</param>
        /// <param name="align">정렬</param>
        /// <param name="wordWrap">영역 너비에 맞춰 줄을 접을지</param>
        public static void DrawText(SKCanvas canvas, string? text, string? fontFamily, float fontSize, DvFontStyle style, SKRect bounds, SKColor color,
                                    ContentAlignment align = ContentAlignment.MiddleCenter, bool wordWrap = true)
        {
            if (string.IsNullOrEmpty(text) || !(fontSize > 0)) return;

            using var fs = new FontSet(fontFamily, fontSize, style);
            var block = fs.Layout(text, wordWrap ? bounds.Width : 0);

            var sp = canvas.Save();
            canvas.ClipRect(bounds);
            DrawBlock(canvas, fs, block, Place(bounds, block.Width, block.Height, align), color, align);
            canvas.RestoreToCount(sp);
        }

        /// <summary>보통 모양(<see cref="DvFontStyle.Normal"/>)으로 글자를 그린다.</summary>
        /// <inheritdoc cref="DrawText(SKCanvas, string?, string?, float, DvFontStyle, SKRect, SKColor, ContentAlignment, bool)"/>
        public static void DrawText(SKCanvas canvas, string? text, string? fontFamily, float fontSize, SKRect bounds, SKColor color,
                                    ContentAlignment align = ContentAlignment.MiddleCenter, bool wordWrap = true)
            => DrawText(canvas, text, fontFamily, fontSize, DvFontStyle.Normal, bounds, color, align, wordWrap);
        #endregion

        #region DrawIcon
        /// <summary>
        /// 영역 안에 Font Awesome 아이콘을 그린다. 찾을 수 없는 아이콘이면 아무것도 그리지 않는다.
        /// </summary>
        /// <param name="canvas">캔버스</param>
        /// <param name="iconString">아이콘 문자열(예: <c>"fa-house"</c>, <c>"far fa-heart"</c>)</param>
        /// <param name="iconSize">아이콘 크기(px)</param>
        /// <param name="bounds">그릴 영역</param>
        /// <param name="color">색</param>
        /// <param name="align">정렬</param>
        public static void DrawIcon(SKCanvas canvas, string? iconString, float iconSize, SKRect bounds, SKColor color,
                                    ContentAlignment align = ContentAlignment.MiddleCenter)
        {
            if (!(iconSize > 0) || !FontAwesome.TryGetIcon(iconString, out var icon)) return;

            using var font = new SKFont(icon.Typeface, iconSize);
            var size = IconSize(font, icon);
            DrawIconAt(canvas, font, icon, Place(bounds, size.Width, size.Height, align), color);
        }
        #endregion

        #region DrawTextIcon
        /// <summary>
        /// 영역 안에 아이콘과 글자를 함께 그린다.
        /// 아이콘을 찾을 수 없으면 글자만, 글자가 비었으면 아이콘만 그린다.
        /// </summary>
        /// <param name="canvas">캔버스</param>
        /// <param name="text">글자</param>
        /// <param name="fontFamily">글꼴 이름. null·빈 문자열이면 테마 글꼴</param>
        /// <param name="fontSize">글자 크기(px)</param>
        /// <param name="style">글자 모양(굵게·기울임)</param>
        /// <param name="iconString">아이콘 문자열</param>
        /// <param name="iconSize">아이콘 크기(px)</param>
        /// <param name="iconPosition">아이콘 위치(왼쪽 아이콘·오른쪽 글자, 또는 위 아이콘·아래 글자)</param>
        /// <param name="gap">아이콘과 글자 사이 간격(px)</param>
        /// <param name="bounds">그릴 영역</param>
        /// <param name="color">색</param>
        /// <param name="align">아이콘과 글자 묶음의 정렬</param>
        /// <param name="wordWrap">남는 너비에 맞춰 줄을 접을지</param>
        public static void DrawTextIcon(SKCanvas canvas, string? text, string? fontFamily, float fontSize, DvFontStyle style, string? iconString, float iconSize,
                                        DvIconPosition iconPosition, float gap, SKRect bounds, SKColor color,
                                        ContentAlignment align = ContentAlignment.MiddleCenter, bool wordWrap = true)
        {
            bool hasIcon = iconSize > 0 && FontAwesome.TryGetIcon(iconString, out _);
            bool hasText = !string.IsNullOrEmpty(text) && fontSize > 0;

            if (!hasIcon || !hasText)
            {
                DrawIcon(canvas, iconString, iconSize, bounds, color, align);
                DrawText(canvas, text, fontFamily, fontSize, style, bounds, color, align, wordWrap);
                return;
            }

            FontAwesome.TryGetIcon(iconString, out var icon);
            using var iconFont = new SKFont(icon.Typeface, iconSize);
            using var fs = new FontSet(fontFamily, fontSize, style);

            var (rtIcon, rtText, block) = TextIconLayout(fs, text!, iconFont, icon, iconPosition, gap, bounds, wordWrap ? bounds.Width : 0, align);

            DrawIconAt(canvas, iconFont, icon, rtIcon, color);

            var sp = canvas.Save();
            canvas.ClipRect(bounds);
            DrawBlock(canvas, fs, block, rtText, color, align);
            canvas.RestoreToCount(sp);
        }

        /// <summary>보통 모양(<see cref="DvFontStyle.Normal"/>)으로 아이콘과 글자를 함께 그린다.</summary>
        /// <inheritdoc cref="DrawTextIcon(SKCanvas, string?, string?, float, DvFontStyle, string?, float, DvIconPosition, float, SKRect, SKColor, ContentAlignment, bool)"/>
        public static void DrawTextIcon(SKCanvas canvas, string? text, string? fontFamily, float fontSize, string? iconString, float iconSize,
                                        DvIconPosition iconPosition, float gap, SKRect bounds, SKColor color,
                                        ContentAlignment align = ContentAlignment.MiddleCenter, bool wordWrap = true)
            => DrawTextIcon(canvas, text, fontFamily, fontSize, DvFontStyle.Normal, iconString, iconSize, iconPosition, gap, bounds, color, align, wordWrap);

        /// <summary>
        /// 보통 모양으로 왼쪽 아이콘·오른쪽 글자를 그린다. 간격은 글자 크기의 절반.
        /// </summary>
        /// <inheritdoc cref="DrawTextIcon(SKCanvas, string?, string?, float, DvFontStyle, string?, float, DvIconPosition, float, SKRect, SKColor, ContentAlignment, bool)"/>
        public static void DrawTextIcon(SKCanvas canvas, string? text, string? fontFamily, float fontSize, string? iconString, float iconSize,
                                        SKRect bounds, SKColor color, ContentAlignment align = ContentAlignment.MiddleCenter, bool wordWrap = true)
            => DrawTextIcon(canvas, text, fontFamily, fontSize, DvFontStyle.Normal, iconString, iconSize, DvIconPosition.Left, DefaultIconGap(fontSize), bounds, color, align, wordWrap);
        #endregion

        #region Measure
        /// <summary>
        /// 글자를 그렸을 때의 크기(가장 긴 줄의 너비 × 줄 수 × 줄 높이).
        /// </summary>
        /// <param name="text">글자</param>
        /// <param name="fontFamily">글꼴 이름. null·빈 문자열이면 테마 글꼴</param>
        /// <param name="fontSize">글자 크기(px)</param>
        /// <param name="style">글자 모양(굵게·기울임)</param>
        /// <param name="maxWidth">0 보다 크면 이 너비로 줄을 접어서 잰다(DrawText 의 wordWrap 과 같은 규칙)</param>
        public static SKSize MeasureText(string? text, string? fontFamily, float fontSize, DvFontStyle style, float maxWidth = 0)
        {
            if (string.IsNullOrEmpty(text) || !(fontSize > 0)) return SKSize.Empty;

            using var fs = new FontSet(fontFamily, fontSize, style);
            var block = fs.Layout(text, maxWidth);
            return new SKSize(block.Width, block.Height);
        }

        /// <summary>보통 모양(<see cref="DvFontStyle.Normal"/>)으로 글자를 그렸을 때의 크기.</summary>
        /// <param name="text">글자</param>
        /// <param name="fontFamily">글꼴 이름. null·빈 문자열이면 테마 글꼴</param>
        /// <param name="fontSize">글자 크기(px)</param>
        /// <param name="maxWidth">0 보다 크면 이 너비로 줄을 접어서 잰다(DrawText 의 wordWrap 과 같은 규칙)</param>
        public static SKSize MeasureText(string? text, string? fontFamily, float fontSize, float maxWidth = 0)
            => MeasureText(text, fontFamily, fontSize, DvFontStyle.Normal, maxWidth);

        /// <summary>
        /// 아이콘과 글자를 함께 그렸을 때의 크기.
        /// </summary>
        /// <param name="text">글자</param>
        /// <param name="fontFamily">글꼴 이름. null·빈 문자열이면 테마 글꼴</param>
        /// <param name="fontSize">글자 크기(px)</param>
        /// <param name="style">글자 모양(굵게·기울임)</param>
        /// <param name="iconString">아이콘 문자열</param>
        /// <param name="iconSize">아이콘 크기(px)</param>
        /// <param name="iconPosition">아이콘 위치(왼쪽 아이콘·오른쪽 글자, 또는 위 아이콘·아래 글자)</param>
        /// <param name="gap">아이콘과 글자 사이 간격(px)</param>
        /// <param name="maxWidth">0 보다 크면 이 너비로 줄을 접어서 잰다(DrawTextIcon 의 wordWrap 과 같은 규칙)</param>
        public static SKSize MeasureTextIcon(string? text, string? fontFamily, float fontSize, DvFontStyle style, string? iconString, float iconSize,
                                             DvIconPosition iconPosition, float gap, float maxWidth = 0)
        {
            var textSize = MeasureText(text, fontFamily, fontSize, style, maxWidth);
            if (!(iconSize > 0) || !FontAwesome.TryGetIcon(iconString, out var icon)) return textSize;

            using var iconFont = new SKFont(icon.Typeface, iconSize);
            var iconSz = IconSize(iconFont, icon);
            if (textSize.IsEmpty) return iconSz;

            using var fs = new FontSet(fontFamily, fontSize, style);
            var (rtIcon, rtText, _) = TextIconLayout(fs, text!, iconFont, icon, iconPosition, gap, SKRect.Empty, maxWidth, ContentAlignment.TopLeft);
            var all = Merge(rtIcon, rtText);
            return all.Size;
        }

        /// <summary>보통 모양(<see cref="DvFontStyle.Normal"/>)으로 아이콘과 글자를 함께 그렸을 때의 크기.</summary>
        /// <inheritdoc cref="MeasureTextIcon(string?, string?, float, DvFontStyle, string?, float, DvIconPosition, float, float)"/>
        public static SKSize MeasureTextIcon(string? text, string? fontFamily, float fontSize, string? iconString, float iconSize,
                                             DvIconPosition iconPosition, float gap, float maxWidth = 0)
            => MeasureTextIcon(text, fontFamily, fontSize, DvFontStyle.Normal, iconString, iconSize, iconPosition, gap, maxWidth);

        /// <summary>
        /// 보통 모양으로 왼쪽 아이콘·오른쪽 글자를 그렸을 때의 크기. 간격은 글자 크기의 절반(짧은 DrawTextIcon 과 같은 규칙).
        /// </summary>
        /// <inheritdoc cref="MeasureTextIcon(string?, string?, float, DvFontStyle, string?, float, DvIconPosition, float, float)"/>
        public static SKSize MeasureTextIcon(string? text, string? fontFamily, float fontSize, string? iconString, float iconSize, float maxWidth = 0)
            => MeasureTextIcon(text, fontFamily, fontSize, DvFontStyle.Normal, iconString, iconSize, DvIconPosition.Left, DefaultIconGap(fontSize), maxWidth);

        // 짧은 DrawTextIcon·MeasureTextIcon 의 아이콘·글자 간격: 글자 크기의 절반(DPI 로 글자가 커지면 함께 커진다).
        internal static float DefaultIconGap(float fontSize) => fontSize / 2F;

        // 표시(체크 상자·램프) 하나 + 글자 배치. 묶음 = 표시 + 간격 + 글자(남는 너비로 줄 접음)를 bounds 안에 align 으로 놓고,
        // 표시는 첫 줄 가운데에 맞춘다(정수 픽셀). 글자 영역은 맨 위 줄부터 TopLeft 로 그리면 된다.
        internal static (SKRect mark, SKRect text, SKSize textSize) MarkTextLayout(string? text, string? fontFamily, float fontSize, DvFontStyle style,
                                                                                   float mark, SKRect bounds, ContentAlignment align)
        {
            bool hasText = !string.IsNullOrEmpty(text);
            float gap = hasText ? DefaultIconGap(fontSize) : 0;
            var textSize = hasText ? MeasureText(text, fontFamily, fontSize, style, Math.Max(1, bounds.Width - mark - gap)) : SKSize.Empty;
            float lineH = hasText ? MeasureText("A", fontFamily, fontSize, style).Height : 0;
            float blockW = Math.Min(bounds.Width, mark + gap + textSize.Width);
            float rowH = Math.Max(mark, lineH), blockH = Math.Max(rowH, (rowH - lineH) / 2F + textSize.Height);
            float x = AlignX(bounds, blockW, align), y = AlignY(bounds, blockH, align);
            var rtMark = SKRect.Create(MathF.Round(x), MathF.Round(y + (rowH - mark) / 2F), mark, mark);
            return (rtMark, new SKRect(rtMark.Right + gap, y + (rowH - lineH) / 2F, bounds.Right, bounds.Bottom), textSize);
        }

        // 글꼴의 ascent(기준선 위 높이, 음수). 크기가 다른 글자를 기준선에 맞출 때: 한 줄 상자의 위 = 기준선 + ascent.
        internal static float Ascent(string? fontFamily, float fontSize, DvFontStyle style)
        {
            using var fs = new FontSet(fontFamily, fontSize, style);
            return fs.Ascent;
        }
        #endregion

        #region Text layout
        // 접은 결과: 줄들, 줄마다 너비, 묶음 크기
        private sealed record TextBlock(List<string> Lines, float[] Widths, float Width, float Height);

        // 줄들을 box 안에 그린다. box 는 묶음 크기로 이미 정렬된 영역, 줄마다 가로 정렬만 한다.
        private static void DrawBlock(SKCanvas canvas, FontSet fs, TextBlock block, SKRect box, SKColor color, ContentAlignment align)
        {
            using var paint = new SKPaint { IsAntialias = true, Color = color };
            for (int i = 0; i < block.Lines.Count; i++)
            {
                if (block.Lines[i].Length == 0) continue;
                float x = AlignX(box, block.Widths[i], align);
                float baseline = box.Top + i * fs.LineHeight - fs.Ascent;
                fs.DrawLine(canvas, block.Lines[i], Snap(x), Snap(baseline), paint);
            }
        }

        // 아이콘·글자 배치(묶음을 bounds 안에 align 으로 놓고, 아이콘과 글자는 묶음 안에서 가운데 맞춤)
        private static (SKRect rtIcon, SKRect rtText, TextBlock block) TextIconLayout(FontSet fs, string text, SKFont iconFont, DvIcon icon,
            DvIconPosition iconPosition, float gap, SKRect bounds, float maxWidth, ContentAlignment align)
        {
            var ic = IconSize(iconFont, icon);
            bool horizontal = iconPosition != DvIconPosition.Top;   // 정의되지 않은 값은 기본(Left)으로

            // 가로 배치면 아이콘과 간격을 뺀 너비로 접는다(남는 너비가 없으면 접지 않는다).
            float wrap = maxWidth > 0 && horizontal ? Math.Max(0, maxWidth - ic.Width - gap) : maxWidth;
            var block = fs.Layout(text, wrap);

            if (horizontal)
            {
                var all = Place(bounds, ic.Width + gap + block.Width, Math.Max(ic.Height, block.Height), align);
                float iy = all.MidY - ic.Height / 2F, ty = all.MidY - block.Height / 2F;
                return (SKRect.Create(all.Left, iy, ic.Width, ic.Height), SKRect.Create(all.Right - block.Width, ty, block.Width, block.Height), block);
            }
            else
            {
                var all = Place(bounds, Math.Max(ic.Width, block.Width), ic.Height + gap + block.Height, align);
                float ix = all.MidX - ic.Width / 2F, tx = all.MidX - block.Width / 2F;
                return (SKRect.Create(ix, all.Top, ic.Width, ic.Height), SKRect.Create(tx, all.Bottom - block.Height, block.Width, block.Height), block);
            }
        }
        #endregion

        #region Icon
        // 아이콘 크기: 너비 = 글자 진행폭, 높이 = ascent~descent(Font Awesome 은 이 상자 안에서 아이콘이 가운데 오도록 설계됨)
        private static SKSize IconSize(SKFont font, DvIcon icon)
        {
            var m = font.Metrics;
            return new SKSize(font.MeasureText(icon.Text), m.Descent - m.Ascent);
        }

        private static void DrawIconAt(SKCanvas canvas, SKFont font, DvIcon icon, SKRect rect, SKColor color)
        {
            using var paint = new SKPaint { IsAntialias = true, Color = color };
            canvas.DrawText(icon.Text, Snap(rect.Left), Snap(rect.Top - font.Metrics.Ascent), SKTextAlign.Left, font, paint);
        }
        #endregion

        #region Align
        private const ContentAlignment AlignCenter = ContentAlignment.TopCenter | ContentAlignment.MiddleCenter | ContentAlignment.BottomCenter;
        private const ContentAlignment AlignRight = ContentAlignment.TopRight | ContentAlignment.MiddleRight | ContentAlignment.BottomRight;
        private const ContentAlignment AlignMiddle = ContentAlignment.MiddleLeft | ContentAlignment.MiddleCenter | ContentAlignment.MiddleRight;
        private const ContentAlignment AlignBottom = ContentAlignment.BottomLeft | ContentAlignment.BottomCenter | ContentAlignment.BottomRight;

        private static float AlignX(SKRect bounds, float width, ContentAlignment align) =>
            (align & AlignCenter) != 0 ? bounds.MidX - width / 2F
            : (align & AlignRight) != 0 ? bounds.Right - width
            : bounds.Left;

        private static float AlignY(SKRect bounds, float height, ContentAlignment align) =>
            (align & AlignMiddle) != 0 ? bounds.MidY - height / 2F
            : (align & AlignBottom) != 0 ? bounds.Bottom - height
            : bounds.Top;

        // 크기 w×h 인 상자를 bounds 안에 정렬해 놓는다(넘치면 정렬 기준대로 밖으로 나간다).
        private static SKRect Place(SKRect bounds, float w, float h, ContentAlignment align) =>
            SKRect.Create(AlignX(bounds, w, align), AlignY(bounds, h, align), w, h);

        // 글자를 정수 픽셀에 맞춰 흐려지지 않게(반올림, Layout 과 같은 규칙)
        private static float Snap(float v) => MathF.Floor(v + 0.5F);
        #endregion

        #region FontSet
        // 기본 글꼴(이름·굵기·기울임 → 글꼴)
        private static readonly ConcurrentDictionary<(string family, bool bold, bool italic), SKTypeface> typefaces = new();
        // 대체 글꼴(기본 글꼴·굵기·기울임·글자 → 대체 글꼴, 못 찾으면 null)
        private static readonly ConcurrentDictionary<(string family, bool bold, bool italic, int codepoint), SKTypeface?> fallbacks = new();
        // 같은 글꼴은 한 객체로(대체 글꼴이 글자마다 다른 객체로 와도 한 덩어리로 그리도록)
        private static readonly ConcurrentDictionary<(string family, int weight, int width, SKFontStyleSlant slant), SKTypeface> canonical = new();

        /// <summary>
        /// 한 번의 그리기·재기에 쓰는 글꼴 묶음: 기본 글꼴 + 필요할 때 만드는 대체 글꼴.
        /// 한 줄을 "같은 글꼴로 그릴 수 있는 조각"으로 나눠 재고 그린다(글자 모양 다듬기(shaping)는 하지 않는다).
        /// </summary>
        private sealed class FontSet : IDisposable
        {
            private readonly string family;
            private readonly bool bold, italic;
            private readonly float size;
            private readonly SKTypeface primaryFace;
            private readonly SKFont primary;
            private Dictionary<SKTypeface, SKFont>? others;

            public FontSet(string? fontFamily, float fontSize, DvFontStyle style)
            {
                family = string.IsNullOrWhiteSpace(fontFamily) ? DvTheme.Current.FontFamily : fontFamily.Trim();
                bold = style is DvFontStyle.Bold or DvFontStyle.BoldItalic;
                italic = style is DvFontStyle.Italic or DvFontStyle.BoldItalic;
                size = fontSize;
                primaryFace = typefaces.GetOrAdd((family.ToLowerInvariant(), bold, italic), k =>
                    Canonical(SKFontManager.Default.MatchFamily(family, Style(k.bold, k.italic)) ?? SKTypeface.Default));
                primary = Make(primaryFace);
            }

            public float LineHeight => primary.Spacing;
            public float Ascent => primary.Metrics.Ascent;

            // 줄을 나누고(줄바꿈 문자), maxWidth > 0 이면 접는다.
            public TextBlock Layout(string text, float maxWidth)
            {
                var lines = new List<string>();
                foreach (var para in text.ReplaceLineEndings("\n").Split('\n'))
                {
                    if (maxWidth > 0 && Measure(para) > maxWidth) Wrap(para, maxWidth, lines);
                    else lines.Add(para);
                }

                var widths = new float[lines.Count];
                float w = 0;
                for (int i = 0; i < lines.Count; i++) w = Math.Max(w, widths[i] = Measure(lines[i]));
                return new TextBlock(lines, widths, w, lines.Count * LineHeight);
            }

            public float Measure(string line)
            {
                float w = 0;
                foreach (var (face, run) in Runs(line)) w += Font(face).MeasureText(run);
                return w;
            }

            public void DrawLine(SKCanvas canvas, string line, float x, float baseline, SKPaint paint)
            {
                foreach (var (face, run) in Runs(line))
                {
                    var font = Font(face);
                    canvas.DrawText(run, x, baseline, SKTextAlign.Left, font, paint);
                    x += font.MeasureText(run);
                }
            }

            // 공백 기준으로 접고, 한 단어가 maxWidth 보다 길면 글자(문자 요소) 단위로 자른다.
            // 줄이 바뀌는 자리의 공백 하나는 버린다.
            private void Wrap(string para, float maxWidth, List<string> lines)
            {
                var line = new StringBuilder();
                bool empty = true;
                foreach (var word in para.Split(' '))
                {
                    var test = empty ? word : line + " " + word;
                    if (Measure(test) <= maxWidth) { line.Clear().Append(test); empty = false; continue; }

                    if (!empty) { lines.Add(line.ToString()); line.Clear(); empty = true; }
                    if (Measure(word) <= maxWidth) { line.Append(word); empty = false; continue; }

                    var e = StringInfo.GetTextElementEnumerator(word);
                    while (e.MoveNext())
                    {
                        var el = e.GetTextElement();
                        if (!empty && Measure(line + el) > maxWidth) { lines.Add(line.ToString()); line.Clear(); }
                        line.Append(el);
                        empty = false;
                    }
                }
                lines.Add(line.ToString());
            }

            // 줄을 같은 글꼴로 그릴 수 있는 조각으로 나눈다.
            // 공백·결합 문자·서식 문자는 앞 글자의 글꼴을 따른다.
            private List<(SKTypeface face, string run)> Runs(string line)
            {
                var runs = new List<(SKTypeface, string)>();
                var sb = new StringBuilder();
                SKTypeface? cur = null;
                Span<char> buf = stackalloc char[2];

                foreach (var r in line.EnumerateRunes())
                {
                    SKTypeface face;
                    if (cur != null && Follows(r)) face = cur;
                    else if (primary.ContainsGlyph(r.Value)) face = primaryFace;
                    else face = Fallback(r.Value) ?? primaryFace;

                    if (cur != null && face != cur) { runs.Add((cur, sb.ToString())); sb.Clear(); }
                    cur = face;
                    sb.Append(buf[..r.EncodeToUtf16(buf)]);
                }
                if (cur != null) runs.Add((cur, sb.ToString()));
                return runs;
            }

            private static bool Follows(Rune r) =>
                Rune.IsWhiteSpace(r) || Rune.GetUnicodeCategory(r) is UnicodeCategory.NonSpacingMark
                    or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark or UnicodeCategory.Format;

            private SKTypeface? Fallback(int codepoint) =>
                fallbacks.GetOrAdd((family.ToLowerInvariant(), bold, italic, codepoint), k =>
                {
                    var tf = SKFontManager.Default.MatchCharacter(family, Style(k.bold, k.italic), null, k.codepoint);
                    return tf == null ? null : Canonical(tf);
                });

            private SKFont Font(SKTypeface face)
            {
                if (face == primaryFace) return primary;
                others ??= [];
                if (!others.TryGetValue(face, out var f)) others[face] = f = Make(face);
                return f;
            }

            // 굵게·기울임 글꼴이 없어 보통 글꼴이 왔으면 흉내 낸다.
            private SKFont Make(SKTypeface face)
            {
                var f = new SKFont(face, size);
                if (bold && face.FontWeight < (int)SKFontStyleWeight.SemiBold) f.Embolden = true;
                if (italic && face.FontSlant == SKFontStyleSlant.Upright) f.SkewX = -0.2F;
                return f;
            }

            private static SKFontStyle Style(bool bold, bool italic) =>
                bold ? (italic ? SKFontStyle.BoldItalic : SKFontStyle.Bold) : (italic ? SKFontStyle.Italic : SKFontStyle.Normal);

            private static SKTypeface Canonical(SKTypeface tf) =>
                canonical.GetOrAdd((tf.FamilyName, tf.FontWeight, tf.FontWidth, tf.FontSlant), tf);

            public void Dispose()
            {
                primary.Dispose();
                if (others != null) foreach (var f in others.Values) f.Dispose();
            }
        }
        #endregion
    }
}
