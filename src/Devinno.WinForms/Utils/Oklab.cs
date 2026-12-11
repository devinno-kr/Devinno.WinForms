using SkiaSharp;

namespace Devinno.WinForms.Utils
{
    /// <summary>
    /// sRGB ↔ OKLab 변환(Björn Ottosson, https://bottosson.github.io/posts/oklab/).
    /// 사람 눈 기준으로 균일한 명도(L) 조절에 쓴다.
    /// </summary>
    internal static class Oklab
    {
        /// <summary>색조·채도(a, b)는 두고 OKLab 명도 L 만 delta 만큼 옮긴다. 알파는 유지.</summary>
        public static SKColor ShiftLightness(SKColor c, float delta)
        {
            if (delta == 0) return c;

            ToOklab(c, out var L, out var a, out var b);
            L = Math.Clamp(L + delta, 0F, 1F);
            return FromOklab(L, a, b, c.Alpha);
        }

        public static void ToOklab(SKColor c, out float L, out float a, out float b)
        {
            float r = ToLinear(c.Red / 255F), g = ToLinear(c.Green / 255F), bl = ToLinear(c.Blue / 255F);

            float l = MathF.Cbrt(0.4122214708F * r + 0.5363325363F * g + 0.0514459929F * bl);
            float m = MathF.Cbrt(0.2119034982F * r + 0.6806995451F * g + 0.1073969566F * bl);
            float s = MathF.Cbrt(0.0883024619F * r + 0.2817188376F * g + 0.6299787005F * bl);

            L = 0.2104542553F * l + 0.7936177850F * m - 0.0040720468F * s;
            a = 1.9779984951F * l - 2.4285922050F * m + 0.4505937099F * s;
            b = 0.0259040371F * l + 0.7827717662F * m - 0.8086757660F * s;
        }

        public static SKColor FromOklab(float L, float a, float b, byte alpha)
        {
            float l = L + 0.3963377774F * a + 0.2158037573F * b;
            float m = L - 0.1055613458F * a - 0.0638541728F * b;
            float s = L - 0.0894841775F * a - 1.2914855480F * b;
            l = l * l * l; m = m * m * m; s = s * s * s;

            float r = 4.0767416621F * l - 3.3077115913F * m + 0.2309699292F * s;
            float g = -1.2684380046F * l + 2.6097574011F * m - 0.3413193965F * s;
            float bl = -0.0041960863F * l - 0.7034186147F * m + 1.7076147010F * s;

            return new SKColor(ToByte(r), ToByte(g), ToByte(bl), alpha);
        }

        private static float ToLinear(float c) => c <= 0.04045F ? c / 12.92F : MathF.Pow((c + 0.055F) / 1.055F, 2.4F);

        private static byte ToByte(float linear)
        {
            linear = Math.Clamp(linear, 0F, 1F);   // sRGB 범위를 벗어나면 잘라낸다
            float c = linear <= 0.0031308F ? 12.92F * linear : 1.055F * MathF.Pow(linear, 1F / 2.4F) - 0.055F;
            return (byte)Math.Round(Math.Clamp(c, 0F, 1F) * 255F);
        }
    }
}
