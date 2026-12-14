using System.Globalization;
using Devinno.WinForms.Themes;
using SkiaSharp;

namespace Devinno.WinForms.Utils
{
    /// <summary>
    /// 공용 도우미.
    /// </summary>
    public static partial class Util
    {
        #region Color
        #region ToColor
        /// <summary>해석할 수 없는 색 문자열의 결과. 화면에서 바로 눈에 띄도록 마젠타.</summary>
        public static readonly SKColor InvalidColor = SKColors.Magenta;

        /// <summary>
        /// 색 문자열을 SKColor 로 바꾼다.
        /// <para>형식: <c>색</c> 또는 <c>색.변형</c></para>
        /// <list type="bullet">
        /// <item>색: 테마 토큰(<c>surface</c>, <c>text</c>, <c>primary</c> …), HEX(<c>#RGB</c>, <c>#RGBA</c>, <c>#RRGGBB</c>, <c>#RRGGBBAA</c>),
        /// <c>R,G,B</c> / <c>A,R,G,B</c>, .NET 색 이름(<c>red</c> …). 토큰 이름이 .NET 색 이름보다 우선한다.</item>
        /// <item>변형: <c>ev1~9</c>(높이, 테마 ElevStep 폭, 5 = 원래. 다크는 높을수록 밝고 라이트는 높을수록 어둡다), <c>br1~9</c>(밝기, 테마와 관계없이 높을수록 밝게, 5 = 원래), <c>op1~9</c>(투명도 10~90%).</item>
        /// </list>
        /// 대소문자는 구분하지 않는다. null·빈 문자열은 투명, 해석할 수 없으면 <see cref="InvalidColor"/>.
        /// </summary>
        /// <param name="value">색 문자열(토큰은 <see cref="DvTheme.Current"/> 에서 찾는다)</param>
        public static SKColor ToColor(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return SKColors.Transparent;
            var theme = DvTheme.Current;

            var text = value.Trim();
            var colorPart = text;
            char kind = '\0';
            int step = 0;

            // '.' 이 있으면 마지막 조각은 반드시 변형이어야 한다(색 자체에는 '.' 이 없다).
            int dot = text.LastIndexOf('.');
            if (dot >= 0)
            {
                if (!TryParseModifier(text[(dot + 1)..], out kind, out step)) return InvalidColor;
                colorPart = text[..dot];
            }

            if (!TryParseBase(colorPart, theme, out var color)) return InvalidColor;

            return kind switch
            {
                'e' => Oklab.ShiftLightness(color, (step - 5) * theme.ElevStep),
                'b' => Oklab.ShiftLightness(color, (step - 5) * theme.BrStep),
                'o' => color.WithAlpha((byte)Math.Round(color.Alpha * step / 10.0)),
                _ => color,
            };
        }
        #endregion

        #region ToGdiColor
        /// <summary>SKColor 를 System.Drawing.Color 로 바꾼다(투명도 포함).</summary>
        public static Color ToGdiColor(SKColor color) => Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue);
        #endregion

        #region Parse
        // "ev6" / "br4" / "op2" → 종류 + 단계(1~9)
        private static bool TryParseModifier(string s, out char kind, out int step)
        {
            kind = '\0';
            step = 0;
            if (s.Length != 3 || s[2] < '1' || s[2] > '9') return false;

            switch (s[..2].ToLowerInvariant())
            {
                case "ev": kind = 'e'; break;
                case "br": kind = 'b'; break;
                case "op": kind = 'o'; break;
                default: return false;
            }
            step = s[2] - '0';
            return true;
        }

        private static bool TryParseBase(string s, DvTheme theme, out SKColor color)
        {
            if (s.Length == 0) { color = default; return false; }
            if (theme.TryGetToken(s, out color)) return true;
            if (s[0] == '#') return TryParseHex(s.AsSpan(1), out color);
            if (s.Contains(',')) return TryParseComponents(s, out color);

            var named = Color.FromName(s);
            if (named.IsKnownColor)
            {
                color = new SKColor(named.R, named.G, named.B, named.A);
                return true;
            }

            color = default;
            return false;
        }

        // RGB / RGBA / RRGGBB / RRGGBBAA (알파는 뒤)
        private static bool TryParseHex(ReadOnlySpan<char> h, out SKColor color)
        {
            color = default;
            byte r, g, b, a = 255;
            switch (h.Length)
            {
                case 3:
                case 4:
                    if (!Nibble(h[0], out r) || !Nibble(h[1], out g) || !Nibble(h[2], out b)) return false;
                    if (h.Length == 4 && !Nibble(h[3], out a)) return false;
                    break;
                case 6:
                case 8:
                    if (!Hex2(h[0..2], out r) || !Hex2(h[2..4], out g) || !Hex2(h[4..6], out b)) return false;
                    if (h.Length == 8 && !Hex2(h[6..8], out a)) return false;
                    break;
                default:
                    return false;
            }
            color = new SKColor(r, g, b, a);
            return true;
        }

        private static bool Nibble(char c, out byte v)
        {
            bool ok = byte.TryParse(c.ToString(), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out v);
            v = (byte)(v * 17);   // F → FF
            return ok;
        }

        private static bool Hex2(ReadOnlySpan<char> s, out byte v) =>
            byte.TryParse(s, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out v);

        // R,G,B 또는 A,R,G,B
        private static bool TryParseComponents(string s, out SKColor color)
        {
            color = default;
            var parts = s.Split(',');
            if (parts.Length != 3 && parts.Length != 4) return false;

            var v = new byte[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                if (!byte.TryParse(parts[i].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out v[i])) return false;

            color = parts.Length == 3 ? new SKColor(v[0], v[1], v[2]) : new SKColor(v[1], v[2], v[3], v[0]);
            return true;
        }
        #endregion
        #endregion

        #region String
        /// <summary>빈 값·공백을 null 로. 속성 창에서 값을 지우면 "" 가 들어오므로 문자열 속성의 setter 에서 쓴다(불필요한 저장 방지).</summary>
        public static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
        #endregion

        #region Font
        /// <summary>
        /// 글꼴 이름을 그릴 글꼴 이름으로 바꾼다. "ThemeFont"(대소문자 무시)·null·빈 문자열이면
        /// <see cref="DvTheme.Current"/> 의 <see cref="DvTheme.FontFamily"/>.
        /// </summary>
        public static string ToFontFamily(string? value)
        {
            var s = value?.Trim();
            return string.IsNullOrEmpty(s) || s.Equals("ThemeFont", StringComparison.OrdinalIgnoreCase) ? DvTheme.Current.FontFamily : s;
        }

        /// <summary>
        /// 글자 크기 문자열(<see cref="TryParseFontSize"/> 형식)을 pt 로 바꾼다. null·빈 문자열·해석할 수 없으면 테마 md 크기.
        /// </summary>
        public static float ToFontSize(string? value) => TryParseFontSize(value, out var pt) ? pt : DvTheme.Current.FontSizeMd;

        /// <summary>
        /// 글자 크기 문자열을 pt 로 바꾼다.
        /// <list type="bullet">
        /// <item>테마 단계(<see cref="DvTheme.FontSizeNames"/>, <see cref="DvTheme.Current"/> 에서 찾는다)</item>
        /// <item><c>12pt</c>, <c>12</c>(= pt), <c>12px</c>(96 DPI 기준 px, = 9pt)</item>
        /// </list>
        /// 대소문자·공백은 무시한다. null·빈 문자열·형식이 틀리거나 0 이하면 false.
        /// </summary>
        public static bool TryParseFontSize(string? value, out float pt)
        {
            pt = 0;
            var s = value?.Trim();
            if (string.IsNullOrEmpty(s)) return false;
            if (DvTheme.Current.TryGetFontSize(s, out pt)) return true;
            float scale = 1;
            if (s.EndsWith("px", StringComparison.OrdinalIgnoreCase)) { scale = 72F / 96F; s = s[..^2]; }
            else if (s.EndsWith("pt", StringComparison.OrdinalIgnoreCase)) s = s[..^2];
            pt = float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v * scale : 0;
            return float.IsFinite(pt) && pt > 0;
        }

        /// <summary>
        /// WinForms 컨트롤(글자 칸·메뉴)의 글꼴을 맞춘다. 지금 글꼴과 같으면 아무것도 안 하고, 바뀌면 새로 만들어 넣은 뒤 이전 것을 지운다.
        /// </summary>
        internal static void SetFont(Control target, ref Font? font, string family, float size, FontStyle style, GraphicsUnit unit)
        {
            // Name 은 현지어 이름이나 대체 글꼴 이름이라 요청한 이름과 다를 수 있다
            if (font != null && font.OriginalFontName == family && font.Size == size && font.Style == style) return;
            var old = font;
            font = new Font(family, size, style, unit);
            target.Font = null;   // 요청한 이름만 다르고 같은 글꼴이면 WinForms 가 새 값을 무시해, 바로 아래에서 지운 글꼴을 계속 쓴다
            target.Font = font;
            old?.Dispose();
        }

        /// <summary>창을 <paramref name="region"/> 모양으로 자른다(null = 자르지 않음). <see cref="Control.Region"/> 은 적용할 때마다 GDI+ Graphics 를 하나씩 흘려(.NET 10) 쓰지 않는다.</summary>
        internal static void SetWindowRegion(Control control, Region? region)
        {
            using var g = region is null ? null : Graphics.FromHwnd(control.Handle);
            SetWindowRgn(control.Handle, region?.GetHrgn(g!) ?? 0, true);   // 성공하면 HRGN 은 창이 갖는다
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern int SetWindowRgn(nint hWnd, nint hRgn, bool redraw);

        /// <summary>
        /// 포커스를 받지 않는 컨트롤이 그린 단추를 눌렀을 때, 클릭 이벤트 전에 부른다: 입력 칸에서 포커스를 빼 치던 값이 반영되게 한다(버튼을 누른 것과 같다).
        /// </summary>
        internal static void LeaveInput(Control clicked)
        {
            for (Control? c = clicked; c != null; c = c.Parent)   // 폼 안에 넣은 폼이면 바깥 폼의 입력 칸까지
                if (c is Form form) form.ActiveControl = null;
        }
        #endregion

        #region Layout
        /// <summary>
        /// 영역을 열로 나눈다.
        /// <para>크기 문자열(대소문자·앞뒤 공백 무시):</para>
        /// <list type="bullet">
        /// <item><c>100px</c> — 고정 크기</item>
        /// <item><c>50%</c> — 고정 크기를 뺀 나머지 공간의 50%. 합이 100% 를 넘으면 100% 로 줄인다</item>
        /// <item><c>*</c>, <c>2*</c> — 나머지 비율(100% − % 합)을 가중치대로 나눈다 (<c>*</c> = <c>1*</c>)</item>
        /// </list>
        /// 칸 경계는 정수 픽셀에 맞추며, 칸들은 틈 없이 이어진다.
        /// </summary>
        /// <param name="bounds">나눌 영역</param>
        /// <param name="cols">열 크기 문자열</param>
        /// <param name="minCols">열 최소 크기(px). null 이면 최소 없음. 주면 cols 와 길이가 같아야 한다</param>
        /// <exception cref="ArgumentException">해석할 수 없는 크기 문자열, 또는 길이가 다른 최소 크기 배열</exception>
        public static SKRect[] Columns(SKRect bounds, string[] cols, float[]? minCols = null)
        {
            var edges = Edges(bounds.Left, bounds.Width, cols, minCols, nameof(cols));
            var ret = new SKRect[cols.Length];
            for (int i = 0; i < ret.Length; i++) ret[i] = new SKRect(edges[i], bounds.Top, edges[i + 1], bounds.Bottom);
            return ret;
        }

        /// <summary>
        /// 영역을 행으로 나눈다. 크기 문자열 규칙은 <see cref="Columns"/> 와 같다.
        /// </summary>
        /// <param name="bounds">나눌 영역</param>
        /// <param name="rows">행 크기 문자열</param>
        /// <param name="minRows">행 최소 크기(px). null 이면 최소 없음. 주면 rows 와 길이가 같아야 한다</param>
        /// <exception cref="ArgumentException">해석할 수 없는 크기 문자열, 또는 길이가 다른 최소 크기 배열</exception>
        public static SKRect[] Rows(SKRect bounds, string[] rows, float[]? minRows = null)
        {
            var edges = Edges(bounds.Top, bounds.Height, rows, minRows, nameof(rows));
            var ret = new SKRect[rows.Length];
            for (int i = 0; i < ret.Length; i++) ret[i] = new SKRect(bounds.Left, edges[i], bounds.Right, edges[i + 1]);
            return ret;
        }

        /// <summary>
        /// 영역을 행·열 격자로 나눈다. 결과는 <c>[행, 열]</c>. 크기 문자열 규칙은 <see cref="Columns"/> 와 같다.
        /// </summary>
        /// <param name="bounds">나눌 영역</param>
        /// <param name="cols">열 크기 문자열</param>
        /// <param name="rows">행 크기 문자열</param>
        /// <param name="minCols">열 최소 크기(px). null 이면 최소 없음</param>
        /// <param name="minRows">행 최소 크기(px). null 이면 최소 없음</param>
        /// <exception cref="ArgumentException">해석할 수 없는 크기 문자열, 또는 길이가 다른 최소 크기 배열</exception>
        public static SKRect[,] Grid(SKRect bounds, string[] cols, string[] rows, float[]? minCols = null, float[]? minRows = null)
        {
            var xs = Edges(bounds.Left, bounds.Width, cols, minCols, nameof(cols));
            var ys = Edges(bounds.Top, bounds.Height, rows, minRows, nameof(rows));
            var ret = new SKRect[rows.Length, cols.Length];
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < cols.Length; c++)
                    ret[r, c] = new SKRect(xs[c], ys[r], xs[c + 1], ys[r + 1]);
            return ret;
        }

        /// <summary>
        /// 크기 문자열 배열이 모두 유효한지 확인한다(<see cref="Columns"/> 의 규칙). 속성 값을 미리 검사할 때 쓴다.
        /// </summary>
        /// <param name="sizes">검사할 크기 문자열</param>
        /// <returns>배열이 null 이 아니고 모든 항목이 유효하면 true</returns>
        public static bool ValidSizes(string[]? sizes)
        {
            if (sizes == null) return false;
            foreach (var s in sizes)
                if (!TryParseSize(s, out _, out _)) return false;
            return true;
        }

        /// <summary>
        /// 격자(<see cref="Grid"/> 결과)에서 지정한 범위의 칸들을 합친 영역.
        /// </summary>
        /// <param name="rts">격자 영역 <c>[행, 열]</c></param>
        /// <param name="col">시작 열</param>
        /// <param name="row">시작 행</param>
        /// <param name="colspan">합칠 열 수(1 이상)</param>
        /// <param name="rowspan">합칠 행 수(1 이상)</param>
        /// <exception cref="ArgumentOutOfRangeException">범위가 격자를 벗어나거나 span 이 1 미만</exception>
        public static SKRect Merge(SKRect[,] rts, int col, int row, int colspan, int rowspan)
        {
            ArgumentNullException.ThrowIfNull(rts);
            CheckSpan(col, colspan, rts.GetLength(1), nameof(col), nameof(colspan));
            CheckSpan(row, rowspan, rts.GetLength(0), nameof(row), nameof(rowspan));

            var lt = rts[row, col];
            var rb = rts[row + rowspan - 1, col + colspan - 1];
            return new SKRect(lt.Left, lt.Top, rb.Right, rb.Bottom);
        }

        /// <summary>
        /// 열 배열(<see cref="Columns"/> 결과)에서 지정한 범위를 가로로 합친 영역.
        /// </summary>
        /// <param name="rts">열 영역</param>
        /// <param name="col">시작 열</param>
        /// <param name="colspan">합칠 열 수(1 이상)</param>
        /// <exception cref="ArgumentOutOfRangeException">범위가 배열을 벗어나거나 span 이 1 미만</exception>
        public static SKRect MergeH(SKRect[] rts, int col, int colspan)
        {
            ArgumentNullException.ThrowIfNull(rts);
            CheckSpan(col, colspan, rts.Length, nameof(col), nameof(colspan));

            var l = rts[col];
            return new SKRect(l.Left, l.Top, rts[col + colspan - 1].Right, l.Bottom);
        }

        /// <summary>
        /// 행 배열(<see cref="Rows"/> 결과)에서 지정한 범위를 세로로 합친 영역.
        /// </summary>
        /// <param name="rts">행 영역</param>
        /// <param name="row">시작 행</param>
        /// <param name="rowspan">합칠 행 수(1 이상)</param>
        /// <exception cref="ArgumentOutOfRangeException">범위가 배열을 벗어나거나 span 이 1 미만</exception>
        public static SKRect MergeV(SKRect[] rts, int row, int rowspan)
        {
            ArgumentNullException.ThrowIfNull(rts);
            CheckSpan(row, rowspan, rts.Length, nameof(row), nameof(rowspan));

            var t = rts[row];
            return new SKRect(t.Left, t.Top, t.Right, rts[row + rowspan - 1].Bottom);
        }

        /// <summary>
        /// 두 사각형을 모두 포함하는 가장 작은 사각형.
        /// </summary>
        /// <param name="rt1">첫 사각형</param>
        /// <param name="rt2">둘째 사각형</param>
        public static SKRect Merge(SKRect rt1, SKRect rt2) =>
            new(Math.Min(rt1.Left, rt2.Left), Math.Min(rt1.Top, rt2.Top), Math.Max(rt1.Right, rt2.Right), Math.Max(rt1.Bottom, rt2.Bottom));

        private static void CheckSpan(int start, int span, int length, string startName, string spanName)
        {
            if (span < 1)
                throw new ArgumentOutOfRangeException(spanName, span, "1 이상이어야 합니다.");
            if (start < 0 || start + span > length)
                throw new ArgumentOutOfRangeException(startName, start,
                    length == 0 ? "영역 배열이 비어 있습니다." : $"{start}부터 {span}칸은 범위(0~{length - 1})를 벗어납니다.");
        }

        private enum SizeKind { Px, Percent, Star }

        // 시작 위치 + 크기들 → 정수 픽셀로 맞춘 경계 좌표(칸 수 + 1 개)
        private static float[] Edges(float start, float total, string[] sizes, float[]? mins, string paramName)
        {
            ArgumentNullException.ThrowIfNull(sizes, paramName);
            if (mins != null && mins.Length != sizes.Length)
                throw new ArgumentException($"최소 크기 배열의 길이({mins.Length})가 크기 배열의 길이({sizes.Length})와 다릅니다.", paramName);

            int n = sizes.Length;
            var kinds = new SizeKind[n];
            var values = new float[n];
            for (int i = 0; i < n; i++)
                if (!TryParseSize(sizes[i], out kinds[i], out values[i]))
                    throw new ArgumentException($"크기 문자열 {(sizes[i] == null ? "null" : $"\"{sizes[i]}\"")} 을(를) 해석할 수 없습니다. 예: \"100px\", \"50%\", \"*\", \"2*\"", paramName);

            float Min(int i) => mins == null ? 0F : Math.Max(0F, mins[i]);

            // 1) 고정 크기
            var result = new float[n];
            float fixedTotal = 0;
            for (int i = 0; i < n; i++)
                if (kinds[i] == SizeKind.Px) { result[i] = Math.Max(values[i], Min(i)); fixedTotal += result[i]; }

            // 2) 가변 칸의 비율: % 는 합이 100 을 넘으면 줄이고, * 는 남은 비율을 가중치대로 나눈다
            float percentSum = 0, starWeight = 0;
            for (int i = 0; i < n; i++)
            {
                if (kinds[i] == SizeKind.Percent) percentSum += values[i];
                else if (kinds[i] == SizeKind.Star) starWeight += values[i];
            }
            float percentFactor = percentSum > 100F ? 100F / percentSum : 1F;
            float starPercent = Math.Max(0F, 100F - percentSum * percentFactor);

            var fraction = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (kinds[i] == SizeKind.Percent) fraction[i] = values[i] * percentFactor / 100F;
                else if (kinds[i] == SizeKind.Star && starWeight > 0) fraction[i] = starPercent * values[i] / starWeight / 100F;
            }

            // 3) 남은 공간을 비율대로 나눈다. 최소보다 작아지는 칸은 최소로 고정하고, 나머지 칸끼리 다시 나눈다.
            float remaining = Math.Max(0F, Math.Max(0F, total) - fixedTotal);
            var frozen = new bool[n];
            for (int i = 0; i < n; i++) frozen[i] = kinds[i] == SizeKind.Px;

            bool changed = true;
            while (changed)
            {
                changed = false;
                float frozenFlex = 0, openFraction = 0;
                for (int i = 0; i < n; i++)
                {
                    if (kinds[i] == SizeKind.Px) continue;
                    if (frozen[i]) frozenFlex += result[i]; else openFraction += fraction[i];
                }

                // 고정된 가변 칸이 쓴 만큼 줄어든 공간을, 아직 열린 칸들이 원래 비율 관계대로 나눠 쓴다
                float totalFraction = 0;
                for (int i = 0; i < n; i++) if (kinds[i] != SizeKind.Px) totalFraction += fraction[i];
                float openSpace = Math.Max(0F, remaining * totalFraction - frozenFlex);

                for (int i = 0; i < n; i++)
                {
                    if (frozen[i]) continue;
                    float desired = openFraction > 0 ? openSpace * fraction[i] / openFraction : 0F;
                    if (desired < Min(i)) { result[i] = Min(i); frozen[i] = true; changed = true; }
                    else result[i] = desired;
                }
            }

            // 4) 누적 경계를 정수 픽셀로 반올림 → 칸들이 틈 없이 이어지고 경계가 흐려지지 않는다
            //    (.5 는 항상 올림: 기본 반올림(짝수 쪽)은 위치에 따라 올림·내림이 섞인다)
            static float Snap(float v) => MathF.Floor(v + 0.5F);

            var edges = new float[n + 1];
            float acc = start;
            edges[0] = Snap(start);
            for (int i = 0; i < n; i++)
            {
                acc += result[i];
                edges[i + 1] = Snap(acc);
            }
            return edges;
        }

        // "100px" / "50%" / "*" / "2*" (대소문자·공백 무시, 숫자는 InvariantCulture)
        private static bool TryParseSize(string? s, out SizeKind kind, out float value)
        {
            kind = SizeKind.Px;
            value = 0;
            if (s == null) return false;

            var t = s.Trim();
            string num;
            if (t.EndsWith("px", StringComparison.OrdinalIgnoreCase)) { kind = SizeKind.Px; num = t[..^2]; }
            else if (t.EndsWith('%')) { kind = SizeKind.Percent; num = t[..^1]; }
            else if (t.EndsWith('*')) { kind = SizeKind.Star; num = t[..^1]; if (num.Trim().Length == 0) { value = 1; return true; } }
            else return false;

            return float.TryParse(num.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
                && float.IsFinite(value);
        }
        #endregion
    }
}
