using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>표 편집기 키: 확정한 뒤 옮겨 갈 방향. Done = 옮기지 않고 닫기(필터 칸 Enter).</summary>
    internal enum GridKey { Next, Prev, Up, Down, Done }

    /// <summary>
    /// 표(<see cref="DvDataGrid"/>)의 글자 칸. 테두리 없는 TextBox 하나를 셀·필터 칸 위에 옮겨 가며 띄운다(<see cref="InputEditor"/> 관례: 불투명 배경, 글꼴 캐시, 그릴 때 맞춤).
    /// 확정(<see cref="Commit()"/>)은 글자가 바뀌었을 때만 commit 을 부르고, 취소(<see cref="Cancel"/>)는 쓰지 않고 닫는다.
    /// </summary>
    internal sealed class GridEditor
    {
        #region Member Variables
        private readonly Control owner;
        private readonly TextBox txt = new() { BorderStyle = BorderStyle.None, Visible = false };
        private Func<string, bool>? commit;
        private Func<char, bool>? allow;
        private Action<string>? changed;
        private bool live;          // 글자가 바뀔 때마다 commit(필터 칸). 아니면 확정할 때 한 번
        private string origin = "";
        private Font? font;
        #endregion

        #region Properties
        /// <summary>편집 대상(셀 또는 필터 칸의 열). 닫혀 있으면 null.</summary>
        public object? Target { get; private set; }
        #endregion

        #region Event
        /// <summary>이동 키(Enter·↑↓·Tab·Ctrl+←→). Esc 는 여기로 오지 않고 바로 취소한다.</summary>
        public event Action<GridKey>? Key;
        #endregion

        #region Constructor
        public GridEditor(Control owner)
        {
            this.owner = owner;
            owner.Controls.Add(txt);
            owner.Disposed += (_, _) => font?.Dispose();

            txt.TextChanged += (_, _) =>
            {
                if (Target == null) return;
                changed?.Invoke(txt.Text);
                if (live) commit?.Invoke(txt.Text);
            };
            txt.KeyPress += (_, e) =>
            {
                if (e.KeyChar is '\r' or '\u001b' or '\t') e.Handled = true;   // 단일 줄 TextBox 의 경고음
                else if (allow != null && !char.IsControl(e.KeyChar) && !allow(e.KeyChar)) e.Handled = true;
            };
            // 폼이 Tab·Enter·Esc 를 대화상자 키(포커스 이동·AcceptButton·CancelButton)로 먼저 가져가지 않게
            txt.PreviewKeyDown += (_, e) => { if (e.KeyData is Keys.Tab or (Keys.Shift | Keys.Tab) or Keys.Enter or Keys.Escape) e.IsInputKey = true; };
            txt.KeyDown += (_, e) => { if (Press(e.KeyData)) e.SuppressKeyPress = e.Handled = true; };
            txt.Leave += (_, _) => Commit();
        }
        #endregion

        #region Method
        /// <summary>
        /// target 편집을 시작한다: 글자를 넣고 bounds(그리드 클라이언트 좌표, 세로 가운데)에 띄워 포커스·전체 선택.
        /// commit 은 확정할 때(live 면 글자마다) 부르며 기록했으면 true. allow 는 칠 수 있는 글자, changed 는 글자가 바뀔 때마다.
        /// </summary>
        public void Begin(object target, SKRect bounds, string text, HorizontalAlignment align, Func<string, bool> commit, Func<char, bool>? allow, Action<string>? changed, bool live)
        {
            // Target 을 넣기 전에: TextChanged 가 commit·changed 를 부르지 않고, TextAlign 이 핸들을 다시 만들며 내는 Leave 가 새 편집을 확정하지 않게
            txt.Text = text;
            if (txt.TextAlign != align) txt.TextAlign = align;
            origin = text;
            this.commit = commit; this.allow = allow; this.changed = changed; this.live = live;
            Target = target;
            SetBounds(bounds);
            txt.Visible = true;
            txt.Focus();
            txt.SelectAll();
            owner.Invalidate();
        }

        /// <summary>확정하고 닫는다. 글자가 바뀌었으면 commit(false 면 쓰지 않음). 반환 = 기록했는지.</summary>
        public bool Commit() => Commit(hide: true);

        /// <summary>
        /// 확정한다. hide 가 false 면 글자 칸을 보인 채(포커스도 그대로) 둔다: 다음 셀로 옮길 때 숨겼다 다시 띄우면 포커스가 폼의 다음 컨트롤로 넘어가기 때문.
        /// 그 뒤 옮겨 가지 못했으면 <see cref="Hide"/> 를 부른다.
        /// </summary>
        public bool Commit(bool hide)
        {
            if (Target == null) return false;
            var (text, f, same) = (txt.Text, commit, live || txt.Text == origin);   // live 는 이미 글자마다 반영했다
            Detach();   // commit 안에서(ValueChanged 처리기 등) 다시 들어와도 닫힌 상태가 되게 먼저 떼어 낸다
            try { return !same && f!(text); }
            finally { if (hide) Hide(); }   // 처리기 예외는 그대로 나가되 대상 없는 글자 칸이 남지 않게
        }

        /// <summary>쓰지 않고 닫는다.</summary>
        public void Cancel()
        {
            if (Target == null) return;
            Detach();
            Hide();
        }

        /// <summary>
        /// 편집 대상이 없으면 글자 칸을 숨긴다. 포커스가 있으면 먼저 폼의 활성 컨트롤을 비운다:
        /// 포커스 있는 컨트롤을 그냥 숨기면 WinForms 가 폼의 다음 탭 컨트롤(다른 입력 칸·버튼)로 포커스를 옮기는데, 그리드는 포커스를 받지 않아 되찾을 수 없다.
        /// </summary>
        public void Hide()
        {
            if (Target != null || !txt.Visible) return;
            if (txt.ContainsFocus && owner.FindForm() is { } form) form.ActiveControl = null;
            txt.Visible = false;
        }

        /// <summary>그릴 때 부른다: bounds(그리드 클라이언트 좌표) 세로 가운데에 놓고 색·글꼴을 맞춘다.</summary>
        public void Place(SKRect bounds, SKColor back, SKColor fore, string family, float px, DvFontStyle style)
        {
            if (Target == null) return;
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
            SetBounds(bounds);
        }

        /// <summary>키 처리(KeyDown 이 부른다). Enter·↓ = Down(필터 칸 Enter = Done), ↑ = Up, Tab·Ctrl+→ = Next, Shift+Tab·Ctrl+← = Prev, Esc = 취소. 처리했으면 true.</summary>
        internal bool Press(Keys keyData)
        {
            if (Target == null) return false;
            if (keyData == Keys.Escape) { Cancel(); return true; }
            GridKey? k = keyData switch
            {
                Keys.Enter => live ? GridKey.Done : GridKey.Down,
                Keys.Down => GridKey.Down,
                Keys.Up => GridKey.Up,
                Keys.Tab or (Keys.Control | Keys.Right) => GridKey.Next,
                (Keys.Shift | Keys.Tab) or (Keys.Control | Keys.Left) => GridKey.Prev,
                _ => null,
            };
            if (k is not { } key) return false;
            Key?.Invoke(key);
            return true;
        }

        private void Detach()
        {
            Target = null;
            commit = null; allow = null; changed = null;
            owner.Invalidate();
        }

        private void SetBounds(SKRect bounds)
        {
            int h = txt.PreferredHeight;
            var rt = new Rectangle((int)Math.Round(bounds.Left), (int)Math.Round(bounds.MidY - h / 2F), (int)Math.Round(bounds.Width), h);
            if (txt.Bounds != rt) txt.Bounds = rt;
        }
        #endregion
    }
}
