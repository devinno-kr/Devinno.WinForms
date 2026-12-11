using Devinno.WinForms.Dialogs;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 입력 컨트롤의 글자 칸. 테두리 없는 TextBox 를 컨트롤 위에 얹고 배경을 상자 색과 같게 맞춘다.
    /// 편집할 수 없을 때(터치 모드·비활성·디자인 모드)는 숨기고, 컨트롤이 글자를 직접 그린다.
    /// </summary>
    internal sealed class InputEditor
    {
        #region Member Variables
        private readonly Control owner;
        private readonly TextBox txt = new() { BorderStyle = BorderStyle.None, Visible = false };
        private readonly Func<string> text;            // 지금 값을 글자로
        private readonly Action<string> commit;        // 글자를 값으로(받을 수 없는 글자면 값을 그대로 둔다)
        private readonly Action dialog;                // 터치 모드 입력
        private readonly bool live;                    // 글자가 바뀔 때마다 반영(문자열). 아니면 Enter·포커스 이탈 때(숫자)
        private Font? font;
        #endregion

        #region Properties
        /// <summary>TextBox 가 보이는지(아니면 컨트롤이 글자를 그린다).</summary>
        public bool Visible => txt.Visible;

        /// <summary>글자 칸에 포커스가 있는지(편집 중).</summary>
        public bool Focused => txt.Focused;

        /// <summary>입력 글자 거르기(물리 키). null 이면 모두.</summary>
        public Func<char, bool>? Allow { get; init; }

        /// <summary>최대 글자 수(0 = 제한 없음).</summary>
        public int MaxLength { get => txt.MaxLength == 32767 ? 0 : txt.MaxLength; set => txt.MaxLength = value > 0 ? value : 32767; }
        #endregion

        #region Constructor
        public InputEditor(Control owner, Func<string> text, Action<string> commit, Action dialog, bool live)
        {
            this.owner = owner; this.text = text; this.commit = commit; this.dialog = dialog; this.live = live;
            owner.Controls.Add(txt);
            owner.Disposed += (_, _) => font?.Dispose();

            txt.TextChanged += (_, _) => { if (live && txt.Visible) commit(txt.Text); };
            txt.KeyPress += (_, e) =>
            {
                if (e.KeyChar is '\r' or '\u001b') e.Handled = true;   // 단일 줄 TextBox 의 경고음
                else if (Allow != null && !char.IsControl(e.KeyChar) && !Allow(e.KeyChar)) e.Handled = true;
            };
            txt.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter && !live) { Commit(); txt.SelectAll(); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Escape && !live) { txt.Text = text(); txt.SelectAll(); e.SuppressKeyPress = true; }
            };
            txt.Enter += (_, _) => owner.Invalidate();   // 포커스 표시
            txt.Leave += (_, _) => { if (!live) Commit(); owner.Invalidate(); };
        }
        #endregion

        #region Method
        /// <summary>
        /// 그릴 때 부른다. 편집할 수 있으면 TextBox 를 <paramref name="bounds"/> 세로 가운데에 놓고 색·글꼴을 맞춘다.
        /// </summary>
        public void Sync(SKRect bounds, bool editable, HorizontalAlignment align, SKColor back, SKColor fore, string family, float px, DvFontStyle style)
        {
            if (!editable || bounds.Width < 1 || bounds.Height < 1)
            {
                if (txt.Visible) { if (!live) Commit(); txt.Visible = false; }
                return;
            }

            var fs = (FontStyle)(int)style;   // DvFontStyle 은 FontStyle 의 Regular·Bold·Italic 과 같은 값
            if (font == null || font.Name != family || font.Size != px || font.Style != fs)
            {
                var old = font;
                font = new Font(family, px, fs, GraphicsUnit.Pixel);
                txt.Font = font;
                old?.Dispose();
            }
            // shortcut: TextBox 는 투명 배경이 안 되어 상자 색을 불투명으로 쓴다. 반투명 상자 색이 필요하면 부모 색과 섞어서
            var bc = Util.ToGdiColor(back.WithAlpha(255));
            var fc = Util.ToGdiColor(fore.WithAlpha(255));
            if (txt.BackColor != bc) txt.BackColor = bc;
            if (txt.ForeColor != fc) txt.ForeColor = fc;
            if (txt.TextAlign != align) txt.TextAlign = align;
            if (!txt.Focused && txt.Text != text()) txt.Text = text();   // 코드로 바뀐 값

            int h = txt.PreferredHeight;
            var rt = new Rectangle((int)Math.Round(bounds.Left), (int)Math.Round(bounds.MidY - h / 2F), (int)Math.Round(bounds.Width), h);
            if (txt.Bounds != rt) txt.Bounds = rt;
            if (!txt.Visible) txt.Visible = true;
        }

        /// <summary>값 칸을 눌렀을 때: TextBox 가 보이면 포커스, 터치 모드면 다이얼로그.</summary>
        public void Activate()
        {
            if (txt.Visible) { txt.Focus(); txt.SelectAll(); }
            else if (Themes.DvTheme.Current.TouchMode && owner.Enabled) dialog();
        }

        // 숫자 칸: 반영한 뒤 값의 서식으로 다시 쓴다(받지 않은 글자는 원래 값으로 돌아간다)
        private void Commit()
        {
            if (txt.Text == text()) return;
            commit(txt.Text);
            txt.Text = text();
        }
        #endregion
    }

    /// <summary>입력 컨트롤이 함께 쓰는 터치 모드 다이얼로그.</summary>
    internal static class InputDialogs
    {
        private static DvKeyboard? keyboard;
        private static DvKeypad? keypad;

        public static DvKeyboard Keyboard => keyboard ??= new DvKeyboard();
        public static DvKeypad Keypad => keypad ??= new DvKeypad();

        private static DvDateTimePickerBox? dateTimeBox;
        private static DvColorPickerBox? colorBox;

        public static DvDateTimePickerBox DateTimeBox => dateTimeBox ??= new DvDateTimePickerBox();
        public static DvColorPickerBox ColorBox => colorBox ??= new DvColorPickerBox();
    }
}
