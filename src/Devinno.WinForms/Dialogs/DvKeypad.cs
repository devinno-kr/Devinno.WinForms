using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Numerics;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Dialogs
{
    /// <summary>
    /// 숫자 키패드. 위에 표시 칸, 아래에 PC 숫자패드처럼 7-8-9 가 위인 4열 키(배치는 v1 DvKeypad).
    /// 아무것도 치지 않고 입력하면 처음 값을 그대로 돌려준다. 범위 밖이면 표시 칸에 1초 동안 범위를 보여 주고 다시 받는다.
    /// 물리 키: 숫자·<c>.</c>·<c>-</c>·Backspace·Enter·Esc. 크기는 <see cref="DvDialog.DialogSize"/>(기본 300×400).
    /// </summary>
    [DesignerCategory("Code")]
    public class DvKeypad : DvDialog
    {
        #region Member Variables
        private const float Gap = 6;
        private static readonly Size KeypadSize = new(300, 400);

        private readonly DialogButton[] nums = new DialogButton[10];
        private readonly DialogButton back, clear, sign, dot, enter;
        private readonly System.Windows.Forms.Timer messageTimer = new() { Interval = 1000 };

        private bool hasSign, hasDot, password;
        private string sval = "", origin = "";
        private string? message;
        private Func<string, bool> accept = _ => false;   // 받으면 결과를 담고 true
        private Func<string, bool> outOfRange = _ => false;
        private SKRect display;
        #endregion

        #region Constructor
        /// <summary>키패드를 만든다. 한 번 만들어 여러 번 띄워도 된다.</summary>
        public DvKeypad()
        {
            for (int i = 0; i < 10; i++) { char c = (char)('0' + i); nums[i] = new(() => Type(c)) { Text = c.ToString() }; }
            back = new(() => Type('\b')) { Icon = "fa-delete-left" };
            clear = new(() => { Input(); sval = ""; }) { Icon = "fa-eraser" };
            sign = new(() => Type('-')) { Icon = "fa-plus-minus" };
            dot = new(() => Type('.')) { Text = "." };
            enter = new(Commit) { Icon = "fa-arrow-turn-down", IconRotation = 90 };   // ⏎ 모양
            foreach (var b in nums.Concat([back, clear, sign, dot, enter])) b.FontScale = 1.4F;
            messageTimer.Tick += (_, _) => { messageTimer.Stop(); message = null; Invalidate(); };
        }
        #endregion

        #region Method
        /// <summary>
        /// 숫자를 받는다. 정수형은 소수점 버튼이 없고, <paramref name="min"/>(비우면 형식의 최솟값)이 0 이상이면 부호 버튼이 없다.
        /// </summary>
        /// <typeparam name="T">숫자 형식(int, byte, double, decimal …)</typeparam>
        /// <param name="title">제목</param>
        /// <param name="value">처음 값. 아무것도 치지 않고 입력하면 이 값</param>
        /// <param name="min">최솟값. 비우면 형식의 최솟값</param>
        /// <param name="max">최댓값. 비우면 형식의 최댓값</param>
        /// <returns>입력한 값. 취소하면 null.</returns>
        public T? ShowKeypad<T>(string title, T? value = null, T? min = null, T? max = null) where T : struct, INumber<T>, IMinMaxValue<T>
        {
            T lo = min ?? T.MinValue, hi = max ?? T.MaxValue;
            bool isFloat = !T.IsInteger(T.One / (T.One + T.One));   // 1/2 가 0 이면 정수형
            hasDot = isFloat; hasSign = T.IsNegative(lo);
            var style = isFloat ? NumberStyles.Float : NumberStyles.AllowLeadingSign;
            var inv = CultureInfo.InvariantCulture;

            T? result = null;
            outOfRange = s => T.TryParse(s, style, inv, out var v) && (v < lo || v > hi);
            accept = s =>
            {
                if (!T.TryParse(s, style, inv, out var v) || v < lo || v > hi) { ShowMessage($"범위 초과 ( {lo.ToString(null, inv)} ~ {hi.ToString(null, inv)} )"); return false; }
                result = v; return true;
            };
            password = false;
            TitleIcon = "fa-grip-vertical";
            return Show(title, value?.ToString(null, inv) ?? "") == DialogResult.OK ? result : null;
        }

        /// <summary>숫자 비밀번호를 받는다(표시 칸에는 * 로). 아무것도 치지 않고 입력하면 빈 문자열.</summary>
        /// <returns>입력한 문자열. 취소하면 null.</returns>
        public string? ShowPassword(string title)
        {
            string? result = null;
            hasDot = hasSign = false;
            outOfRange = _ => false;
            accept = s => { result = s; return true; };
            password = true;
            TitleIcon = "fa-key";
            return Show(title, "") == DialogResult.OK ? result : null;
        }

        private DialogResult Show(string title, string origin)
        {
            Text = title ?? "";
            this.origin = origin;
            sval = ""; message = null; messageTimer.Stop();
            Buttons.Clear();
            Buttons.AddRange(nums);
            Buttons.AddRange([back, clear, enter]);
            if (hasSign) Buttons.Add(sign);
            if (hasDot) Buttons.Add(dot);
            return ShowCentered(KeypadSize);
        }

        // v1 배치: 4열 × 5행(같은 크기). 0행 = 표시 칸, 3열 = 뒤로·지우기·(부호)·입력, 0 은 아래 줄 왼쪽
        //   7 8 9 ←      7 8 9 ←
        //   4 5 6 C      4 5 6 C
        //   1 2 3 ┐      1 2 3 ±     (부호가 있으면 입력은 맨 아래 한 칸)
        //   0 0 . ⏎      0 0 . ⏎     (소수점이 없으면 0 이 3칸)
        private protected override void LayoutContent(SKRect area)
        {
            float g = Gap * DpiScale;
            SKRect R(int col, int row, int cs = 1, int rs = 1)
            {
                var (x, w) = Cell(area.Left, area.Width, 4, col, cs, g);
                var (y, h) = Cell(area.Top, area.Height, 5, row, rs, g);
                return SKRect.Create(x, y, w, h);
            }

            display = R(0, 0, 4);
            for (int i = 1; i <= 9; i++) nums[i].Bounds = R((i - 1) % 3, 3 - (i - 1) / 3);
            nums[0].Bounds = R(0, 4, hasDot ? 2 : 3);
            dot.Bounds = R(2, 4);
            back.Bounds = R(3, 1);
            clear.Bounds = R(3, 2);
            sign.Bounds = R(3, 3);
            enter.Bounds = hasSign ? R(3, 4) : R(3, 3, 1, 2);
        }

        private protected override void DrawContent(SKCanvas canvas, DvTheme theme)
        {
            float corner = theme.Corner * DpiScale;
            using (var p = new SKPaint { Color = Util.ToColor("surface.ev3"), IsAntialias = true }) canvas.DrawRoundRect(display, corner, corner, p);

            string text; string color;
            if (message != null) { text = message; color = "danger"; }
            else if (sval.Length == 0) { text = origin; color = "subtext"; }   // 처음 값: 치기 시작하면 바뀐다
            else { text = password ? new string('*', sval.Length) : sval; color = outOfRange(sval) ? "danger" : "text"; }

            var rt = display; rt.Inflate(-10 * DpiScale, 0);
            float px = message != null ? FontPx : FontPx * 1.6F;
            Util.DrawText(canvas, text, Util.ToFontFamily(null), px, DvFontStyle.Normal, rt, Util.ToColor(color), message != null ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleRight, false);
        }

        /// <inheritdoc/>
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (char.IsAsciiDigit(e.KeyChar) || e.KeyChar is '\b' or '.' or '-') { Type(e.KeyChar); e.Handled = true; }
            base.OnKeyPress(e);
        }

        private protected override void OnEnterKey() => Commit();

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing) messageTimer.Dispose();
            base.Dispose(disposing);
        }

        // 한 글자 입력(숫자·.·-·\b). 모드에 없는 키는 무시
        private void Type(char c)
        {
            Input();
            switch (c)
            {
                case '\b': if (sval.Length > 0) sval = sval[..^1]; break;
                case '.':
                    if (hasDot && !sval.Contains('.')) sval += sval is "" or "-" ? "0." : ".";
                    break;
                case '-':
                    if (hasSign) sval = sval.StartsWith('-') ? sval[1..] : "-" + sval;
                    break;
                default:
                    if (!password) { if (sval == "0") sval = ""; else if (sval == "-0") sval = "-"; }   // 숫자의 앞자리 0 은 하나만
                    sval += c;
                    break;
            }
        }

        private void Commit()
        {
            Input();
            var s = sval.Length > 0 ? sval : origin;
            if (s.Length == 0 && !password) return;   // 받을 값이 없다
            if (accept(s)) DialogResult = DialogResult.OK;
        }

        // 입력이 오면 범위 메시지를 지운다
        private void Input()
        {
            if (message != null) { message = null; messageTimer.Stop(); }
            Invalidate();
        }

        private void ShowMessage(string text)
        {
            message = text; sval = "";
            messageTimer.Stop(); messageTimer.Start();
            Invalidate();
        }
        #endregion
    }
}
