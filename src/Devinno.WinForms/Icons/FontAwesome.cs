using System.Collections.Concurrent;
using SkiaSharp;

namespace Devinno.WinForms.Icons
{
    /// <summary>
    /// 아이콘 하나: 그릴 글꼴과 글자(유니코드 문자).
    /// </summary>
    /// <param name="Typeface">아이콘 글꼴</param>
    /// <param name="Text">아이콘 글자</param>
    public readonly record struct DvIcon(SKTypeface Typeface, string Text);

    /// <summary>
    /// Font Awesome Free 7 아이콘(폰트는 DLL 에 포함).
    /// <para>아이콘 문자열: <c>"fa-house"</c>, <c>"fas fa-house"</c>, <c>"far fa-heart"</c>, <c>"fab fa-github"</c>.
    /// 스타일은 <c>fas</c>/<c>far</c>/<c>fab</c> 또는 <c>fa-solid</c>/<c>fa-regular</c>/<c>fa-brands</c>.</para>
    /// <list type="bullet">
    /// <item>스타일을 생략하면 solid 로, solid 가 없는 아이콘(브랜드)은 brands 로 찾는다.</item>
    /// <item>별칭도 찾는다(<c>fa-home</c> → <c>fa-house</c>, <c>fa-times</c> → <c>fa-xmark</c>).</item>
    /// <item>대소문자·여러 칸 공백·탭은 무시한다.</item>
    /// <item>지정한 스타일에 그 아이콘이 없으면 찾지 못한 것으로 본다(다른 스타일로 바꾸지 않는다).</item>
    /// </list>
    /// </summary>
    public static class FontAwesome
    {
        #region Data
        [Flags]
        private enum Styles : byte { None = 0, Solid = 1, Regular = 2, Brands = 4 }

        private readonly record struct Entry(string Text, Styles Styles);

        private sealed class Data
        {
            public required Dictionary<string, Entry> Icons { get; init; }     // 이름·별칭 → 항목
            public required SKTypeface Solid { get; init; }
            public required SKTypeface Regular { get; init; }
            public required SKTypeface Brands { get; init; }
        }

        // 처음 쓸 때 한 번 읽는다(스레드 안전).
        private static readonly Lazy<Data> data = new(Load);

        // 같은 문자열을 매 그리기마다 다시 해석하지 않도록 결과를 보관(찾지 못한 결과도 보관).
        private static readonly ConcurrentDictionary<string, DvIcon?> cache = new();
        #endregion

        #region Public
        /// <summary>아이콘 문자열에 해당하는 아이콘을 찾는다.</summary>
        /// <param name="iconString">아이콘 문자열(예: <c>"fas fa-house"</c>)</param>
        /// <param name="icon">찾은 아이콘</param>
        /// <returns>찾았으면 true</returns>
        public static bool TryGetIcon(string? iconString, out DvIcon icon)
        {
            icon = default;
            if (string.IsNullOrWhiteSpace(iconString)) return false;

            var found = cache.GetOrAdd(iconString, Resolve);
            if (found is null) return false;
            icon = found.Value;
            return true;
        }

        /// <summary>아이콘 문자열이 유효한지 확인한다.</summary>
        /// <param name="iconString">아이콘 문자열</param>
        public static bool Contains(string? iconString) => TryGetIcon(iconString, out _);
        #endregion

        #region Resolve
        private static DvIcon? Resolve(string iconString)
        {
            var d = data.Value;
            var parts = iconString.ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

            Styles style;
            string name;
            switch (parts.Length)
            {
                case 1:
                    style = Styles.None;
                    name = parts[0];
                    break;
                case 2:
                    style = parts[0] switch
                    {
                        "fas" or "fa-solid" => Styles.Solid,
                        "far" or "fa-regular" => Styles.Regular,
                        "fab" or "fa-brands" => Styles.Brands,
                        _ => (Styles)255,
                    };
                    if (style == (Styles)255) return null;
                    name = parts[1];
                    break;
                default:
                    return null;
            }

            if (!name.StartsWith("fa-", StringComparison.Ordinal)) return null;
            if (!d.Icons.TryGetValue(name[3..], out var entry)) return null;

            // 스타일 생략: solid 우선, 없으면 brands
            if (style == Styles.None)
                style = entry.Styles.HasFlag(Styles.Solid) ? Styles.Solid : Styles.Brands;

            if (!entry.Styles.HasFlag(style)) return null;

            var typeface = style switch
            {
                Styles.Solid => d.Solid,
                Styles.Regular => d.Regular,
                _ => d.Brands,
            };
            return new DvIcon(typeface, entry.Text);
        }
        #endregion

        #region Load
        private static Data Load()
        {
            var asm = typeof(FontAwesome).Assembly;

            Stream Open(string name) =>
                asm.GetManifestResourceStream("Devinno.FontAwesome." + name)
                ?? throw new InvalidOperationException($"포함 리소스 Devinno.FontAwesome.{name} 을(를) 찾을 수 없습니다.");

            SKTypeface Font(string name)
            {
                using var s = Open(name);
                return SKTypeface.FromStream(s)
                    ?? throw new InvalidOperationException($"글꼴 Devinno.FontAwesome.{name} 을(를) 읽을 수 없습니다.");
            }

            // fa-icons.txt: 이름 \t 유니코드(16진) \t 스타일(s/r/b) \t 별칭(쉼표)
            var icons = new Dictionary<string, Entry>(StringComparer.Ordinal);
            using (var reader = new StreamReader(Open("icons.txt")))
            {
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Length == 0 || line[0] == '#') continue;
                    var f = line.Split('\t');

                    var styles = Styles.None;
                    foreach (var c in f[2])
                        styles |= c switch { 's' => Styles.Solid, 'r' => Styles.Regular, 'b' => Styles.Brands, _ => Styles.None };

                    var entry = new Entry(char.ConvertFromUtf32(Convert.ToInt32(f[1], 16)), styles);
                    icons[f[0]] = entry;
                    if (f.Length > 3 && f[3].Length > 0)
                        foreach (var alias in f[3].Split(','))
                            icons.TryAdd(alias, entry);   // 실제 이름이 별칭보다 우선
                }
            }

            return new Data
            {
                Icons = icons,
                Solid = Font("solid.otf"),
                Regular = Font("regular.otf"),
                Brands = Font("brands.otf"),
            };
        }
        #endregion
    }
}
