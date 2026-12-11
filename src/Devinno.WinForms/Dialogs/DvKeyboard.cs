using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Dialogs
{
    /// <summary><see cref="DvKeyboard"/> 의 처음 자판.</summary>
    public enum KeyboardMode
    {
        /// <summary>한글(한/영·기호 키 있음).</summary>
        Korea,
        /// <summary>영문(한/영·기호 키 있음).</summary>
        English,
        /// <summary>기호(한/영·기호 키 있음).</summary>
        Number,
        /// <summary>영문만. 한/영·기호 키 대신 지우기 키.</summary>
        EnglishOnly,
    }

    /// <summary>
    /// 화면 키보드(배치는 v1 DvKeyboard). 위에 표시 칸, 아래에 숫자·자판 네 줄과 기능 줄. 한글은 두벌식으로 조합한다.
    /// Shift 는 한 글자를 치면 풀린다. 아무것도 치지 않고 입력하면 처음 값을 그대로 돌려준다(치기 시작하면 처음 값은 지워진다).
    /// 물리 키보드의 글자·Backspace·Enter·Esc 도 받는다. 크기는 <see cref="DvDialog.DialogSize"/>(기본 480×300).
    /// </summary>
    [DesignerCategory("Code")]
    public class DvKeyboard : DvDialog
    {
        #region Member Variables
        private const float Gap = 4;
        private static readonly Size KeyboardSize = new(480, 300);
        private const string Special = "surface.br3";   // 기능 키 몸체(어느 테마든 글자 키보다 어둡게)

        // 자판(행: 위 10 / 가운데 9 / 아래 7). 숫자 줄과 , . 는 모든 자판에서 같다
        private static readonly string[] Han = ["ㅂㅈㄷㄱㅅㅛㅕㅑㅐㅔ", "ㅁㄴㅇㄹㅎㅗㅓㅏㅣ", "ㅋㅌㅊㅍㅠㅜㅡ"];
        private static readonly string[] HanShift = ["ㅃㅉㄸㄲㅆㅛㅕㅑㅒㅖ", "ㅁㄴㅇㄹㅎㅗㅓㅏㅣ", "ㅋㅌㅊㅍㅠㅜㅡ"];
        private static readonly string[] Eng = ["qwertyuiop", "asdfghjkl", "zxcvbnm"];
        private static readonly string[] EngShift = ["QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM"];
        private static readonly string[] Sym = ["!@#~%^&*()", "+×÷=/_<>♡", "-'\":;,?"];
        private static readonly string[] SymShift = ["•○●□■◇$€₤¥", "'₩\\|☆{}[]", "°※¤《》¡¿"];

        private readonly DialogButton[] nums = new DialogButton[10], upper = new DialogButton[10], middle = new DialogButton[9], lower = new DialogButton[7];
        private readonly DialogButton comma, space, dot, shift, back, num, han, enter, clear;
        private readonly HangulComposer composer = new();

        private KeyboardMode mode;
        private bool korean, symbol, shiftOn;
        private string origin = "";
        private SKRect display;
        #endregion

        #region Constructor
        /// <summary>키보드를 만든다. 한 번 만들어 여러 번 띄워도 된다.</summary>
        public DvKeyboard()
        {
            TitleIcon = "fa-keyboard";
            for (int i = 0; i < 10; i++) { var t = ((i + 1) % 10).ToString(); nums[i] = new(() => Type(t[0])) { Text = t }; }
            DialogButton Key(DialogButton[] row, int i) => row[i] = new(() => Type(row[i].Text![0]));
            for (int i = 0; i < 10; i++) Key(upper, i);
            for (int i = 0; i < 9; i++) Key(middle, i);
            for (int i = 0; i < 7; i++) Key(lower, i);
            comma = new(() => Type(',')) { Text = "," };
            space = new(() => Type(' '));
            dot = new(() => Type('.')) { Text = "." };
            shift = new(() => { shiftOn = !shiftOn; ApplyKeys(); }) { Icon = "fa-chevron-up" };
            back = new(() => { composer.Backspace(); Invalidate(); }) { Icon = "fa-delete-left" };
            num = new(() => { symbol = !symbol; shiftOn = false; ApplyKeys(); });
            han = new(() => { korean = !korean; symbol = false; shiftOn = false; ApplyKeys(); }) { Text = "한/영" };
            enter = new(Commit) { Icon = "fa-arrow-turn-down", IconRotation = 90 };   // ⏎ 모양
            clear = new(() => { composer.Reset(""); Invalidate(); }) { Icon = "fa-eraser" };
            foreach (var b in new[] { shift, back, num, han, enter, clear }) b.Color = Special;
            foreach (var b in nums.Concat(upper).Concat(middle).Concat(lower).Concat([comma, dot])) b.FontScale = 1.2F;
        }
        #endregion

        #region Method
        /// <summary>글자를 받는다(처음 자판 = 영문).</summary>
        /// <param name="title">제목</param>
        /// <param name="value">처음 값. 아무것도 치지 않고 입력하면 이 값</param>
        /// <returns>입력한 글자. 취소하면 null.</returns>
        public string? ShowKeyboard(string title, string? value = null) => ShowKeyboard(title, KeyboardMode.English, value);

        /// <summary>글자를 받는다.</summary>
        /// <param name="title">제목</param>
        /// <param name="mode">처음 자판</param>
        /// <param name="value">처음 값. 아무것도 치지 않고 입력하면 이 값</param>
        /// <returns>입력한 글자. 취소하면 null.</returns>
        public string? ShowKeyboard(string title, KeyboardMode mode, string? value = null)
        {
            Text = title ?? "";
            this.mode = mode;
            korean = mode == KeyboardMode.Korea;
            symbol = mode == KeyboardMode.Number;
            shiftOn = false;
            origin = value ?? "";
            composer.Reset("");

            Buttons.Clear();
            Buttons.AddRange(nums.Concat(upper).Concat(middle).Concat(lower));
            Buttons.AddRange(mode == KeyboardMode.EnglishOnly ? [shift, back, clear, space, enter] : [shift, back, num, han, comma, space, dot, enter]);
            ApplyKeys();
            return ShowCentered(KeyboardSize) == DialogResult.OK ? (composer.Text.Length > 0 ? composer.Text : origin) : null;
        }

        // v1 배치: 행 15/17/17/17/17/17%. 가운데 줄은 양 끝 5% 비움, 아래 줄은 Shift·뒤로가 15%,
        // 기능 줄 = 기호 15·한영 10·, 10·공백 40·. 10·입력 15 (영문만: 지우기 20·공백 60·입력 20)
        private protected override void LayoutContent(SKRect area)
        {
            float g = Gap * DpiScale;
            var rows = Split(area.Top, area.Height, [15, 17, 17, 17, 17, 17], g);
            SKRect[] Row(int r, params float[] w) => [.. Split(area.Left, area.Width, w, g).Select(c => SKRect.Create(c.Start, rows[r].Start, c.Size, rows[r].Size))];

            display = Row(0, 100)[0];
            var r1 = Row(1, [.. Enumerable.Repeat(10F, 10)]);
            var r2 = Row(2, [.. Enumerable.Repeat(10F, 10)]);
            var r3 = Row(3, [5, .. Enumerable.Repeat(10F, 9), 5]);
            var r4 = Row(4, [15, .. Enumerable.Repeat(10F, 7), 15]);
            for (int i = 0; i < 10; i++) { nums[i].Bounds = r1[i]; upper[i].Bounds = r2[i]; }
            for (int i = 0; i < 9; i++) middle[i].Bounds = r3[i + 1];
            for (int i = 0; i < 7; i++) lower[i].Bounds = r4[i + 1];
            shift.Bounds = r4[0]; back.Bounds = r4[8];

            if (mode == KeyboardMode.EnglishOnly)
            {
                var r5 = Row(5, 20, 60, 20);
                (clear.Bounds, space.Bounds, enter.Bounds) = (r5[0], r5[1], r5[2]);
            }
            else
            {
                var r5 = Row(5, 15, 10, 10, 40, 10, 15);
                (num.Bounds, han.Bounds, comma.Bounds, space.Bounds, dot.Bounds, enter.Bounds) = (r5[0], r5[1], r5[2], r5[3], r5[4], r5[5]);
            }
        }

        private protected override void DrawContent(SKCanvas canvas, DvTheme theme)
        {
            float corner = theme.Corner * DpiScale;
            using (var p = new SKPaint { Color = Util.ToColor("surface.ev3"), IsAntialias = true }) canvas.DrawRoundRect(display, corner, corner, p);

            bool typed = composer.Text.Length > 0;
            string text = typed ? composer.Text : origin;   // 처음 값: 치기 시작하면 바뀐다
            var rt = display; rt.Inflate(-10 * DpiScale, 0);
            float px = FontPx * 1.4F;
            string family = Util.ToFontFamily(null);
            bool overflow = Util.MeasureText(text, family, px, DvFontStyle.Normal).Width > rt.Width;   // 넘치면 끝이 보이게
            canvas.Save();
            canvas.ClipRect(rt);
            Util.DrawText(canvas, text, family, px, DvFontStyle.Normal, rt, Util.ToColor(typed ? "text" : "subtext"),
                          overflow ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft, false);
            canvas.Restore();
        }

        /// <inheritdoc/>
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (e.KeyChar == '\b') { composer.Backspace(); Invalidate(); e.Handled = true; }
            else if (!char.IsControl(e.KeyChar)) { composer.Type(e.KeyChar); Invalidate(); e.Handled = true; }
            base.OnKeyPress(e);
        }

        private protected override void OnEnterKey() => Commit();

        private void Commit() => DialogResult = DialogResult.OK;

        // 화면 키 한 글자. Shift 는 한 글자 뒤 풀린다
        private void Type(char c)
        {
            composer.Type(c);
            if (shiftOn) { shiftOn = false; ApplyKeys(); }
            Invalidate();
        }

        // 자판·토글 표시를 지금 상태에 맞춘다
        private void ApplyKeys()
        {
            var keys = symbol ? (shiftOn ? SymShift : Sym) : korean ? (shiftOn ? HanShift : Han) : (shiftOn ? EngShift : Eng);
            for (int i = 0; i < 10; i++) upper[i].Text = keys[0][i].ToString();
            for (int i = 0; i < 9; i++) middle[i].Text = keys[1][i].ToString();
            for (int i = 0; i < 7; i++) lower[i].Text = keys[2][i].ToString();
            num.Text = symbol ? (korean ? "가" : "ABC") : "!#1";
            Toggle(shift, shiftOn);
            Toggle(han, korean);
            Invalidate();
        }

        // 켜진 토글 = DvToggleButton 처럼 primary 몸체·흰 글자
        private static void Toggle(DialogButton b, bool on) => (b.Color, b.TextColor) = on ? ("primary", "white") : (Special, null);

        // 비율대로 나눈 칸(사이 gap)
        private static (float Start, float Size)[] Split(float start, float length, float[] weights, float gap)
        {
            float total = weights.Sum(), w = length - gap * (weights.Length - 1), x = start;
            var r = new (float, float)[weights.Length];
            for (int i = 0; i < weights.Length; i++) { float s = weights[i] / total * w; r[i] = (x, s); x += s + gap; }
            return r;
        }
        #endregion
    }
}
