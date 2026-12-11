using System.ComponentModel;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 단계 진행 표시: (✓)──(✓)──( 3 )──( 4 ) 와 아래 단계 이름. 표시만 한다(누르기·포커스 없음).
    /// 끝난 단계는 채운 원 + ✓, 진행 중은 테두리 + 번호 + 굵은 이름, 대기는 흐린 테두리 + 번호.
    /// </summary>
    [ToolboxItem(true), DefaultProperty(nameof(Steps))]
    public class DvStepBar : DvControl
    {
        #region Properties
        /// <summary>단계 이름. 칸 폭보다 긴 이름은 말줄임(…)으로 줄인다.</summary>
        [Category("Behavior"), Description("단계 이름"), DefaultValue(null)]
        public string[]? Steps
        {
            get => steps;
            set { steps = value; Invalidate(); }
        }

        /// <summary>진행 중인 단계(1부터). 0 = 시작 전, 단계 수보다 크면 모두 끝. 바뀌면 <see cref="StepChanged"/> 가 발생한다.</summary>
        /// <remarks>위쪽은 막지 않는다: 디자이너가 Step 을 Steps 보다 먼저 넣는다.</remarks>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Behavior"), Description("진행 중인 단계(1부터, 0 = 시작 전)"), DefaultValue(0)]
        public int Step
        {
            get => step;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                if (step == value) return;
                step = value;
                Invalidate();
                StepChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>끝난·진행 중 단계 색(색 문자열).</summary>
        [Category("Appearance"), Description("끝난·진행 중 단계 색"), DefaultValue("primary")]
        public string? ActiveColor
        {
            get => activeColor;
            set { value = Util.Normalize(value); if (activeColor != value) { activeColor = value; Invalidate(); } }
        }

        /// <summary>끝난 단계의 ✓ 색(색 문자열).</summary>
        [Category("Appearance"), Description("✓ 색"), DefaultValue("white")]
        public string? MarkColor
        {
            get => markColor;
            set { value = Util.Normalize(value); if (markColor != value) { markColor = value; Invalidate(); } }
        }

        /// <summary>원 지름(px, 96 DPI 기준).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [Category("Appearance"), Description("원 지름"), DefaultValue(28F)]
        public float DotSize
        {
            get => dotSize;
            set { if (!(value > 0)) throw new ArgumentOutOfRangeException(nameof(value), value, "0 보다 커야 합니다."); if (dotSize != value) { dotSize = value; Invalidate(); } }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(400, 64);
        #endregion

        #region Event
        /// <summary><see cref="Step"/> 이 바뀌었을 때.</summary>
        public event EventHandler? StepChanged;
        #endregion

        #region Member Variables
        private const float NameGap = 6, NamePad = 3, LineWidth = 2, RingWidth = 2;   // 96 DPI 기준 px
        private string[]? steps;
        private int step;
        private string? activeColor = "primary", markColor = "white";
        private float dotSize = 28;
        #endregion

        #region Constructor
        /// <summary>DvStepBar 를 만든다.</summary>
        public DvStepBar() => SetStyle(ControlStyles.Selectable, false);
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);
            if (steps is not { Length: > 0 } names) return;
            int n = names.Length;
            string family = Util.ToFontFamily(FontName);
            var active = Util.ToColor(activeColor);
            var border = Util.ToColor("border");
            var text = Util.ToColor(TextColor);
            var sub = Util.ToColor("subtext");
            float cw = Width / (float)n, nameH = NameHeight(family);
            using var p = new SKPaint { IsAntialias = true, StrokeWidth = LineWidth * DpiScale };

            for (int i = 0; i + 1 < n; i++)
            {
                SKRect a = DotRect(i), b = DotRect(i + 1);
                if (b.Left <= a.Right) continue;
                p.Color = step >= i + 2 ? active : border;
                canvas.DrawLine(a.Right, a.MidY, b.Left, a.MidY, p);
            }

            for (int i = 0; i < n; i++)
            {
                var d = DotRect(i);
                bool done = i + 1 < step, current = i + 1 == step;
                if (done)
                {
                    p.Style = SKPaintStyle.Fill; p.Color = active;
                    canvas.DrawOval(d, p);
                    Util.DrawIcon(canvas, "fa-check", d.Height * 0.5F, d, Util.ToColor(markColor));
                }
                else
                {
                    float rw = RingWidth * DpiScale;
                    p.Style = SKPaintStyle.Stroke; p.StrokeWidth = rw; p.Color = current ? active : border;
                    canvas.DrawCircle(d.MidX, d.MidY, d.Width / 2 - rw / 2, p);
                    Util.DrawText(canvas, (i + 1).ToString(), family, FontPx, FontStyle, d, current ? text : sub, ContentAlignment.MiddleCenter, false);
                }

                var nameRt = new SKRect(cw * i + NamePad * DpiScale, d.Bottom + NameGap * DpiScale, cw * (i + 1) - NamePad * DpiScale, d.Bottom + NameGap * DpiScale + nameH);
                var style = current ? DvFontStyle.Bold : FontStyle;
                Util.DrawText(canvas, Fit(names[i], family, FontPx, style, nameRt.Width), family, FontPx, style, nameRt, i + 1 > step ? sub : text, ContentAlignment.MiddleCenter, false);
            }
        }
        #endregion

        #region Method
        // 원 하나의 외접 사각형(정수 픽셀). [원 + 간격 + 이름 한 줄] 묶음을 세로 가운데에 둔다.
        private SKRect DotRect(int index)
        {
            int n = Math.Max(1, steps?.Length ?? 1);
            float d = MathF.Round(dotSize * DpiScale), cw = Width / (float)n;
            float block = d + NameGap * DpiScale + NameHeight(Util.ToFontFamily(FontName));
            float x = MathF.Round(cw * index + cw / 2 - d / 2), y = MathF.Round(Math.Max(0, (Height - block) / 2));
            return new SKRect(x, y, x + d, y + d);
        }

        private float NameHeight(string family) => Util.MeasureText("가", family, FontPx, FontStyle).Height;

        // 너비를 넘으면 끝 글자를 줄이고 "…" 를 붙인다.
        private static string? Fit(string? text, string family, float size, DvFontStyle style, float max)
        {
            if (string.IsNullOrEmpty(text) || Util.MeasureText(text, family, size, style).Width <= max) return text;
            for (int len = text.Length - 1; len > 0; len--)
            {
                var s = text[..len].TrimEnd() + "…";
                if (Util.MeasureText(s, family, size, style).Width <= max) return s;
            }
            return "…";
        }
        #endregion
    }
}
