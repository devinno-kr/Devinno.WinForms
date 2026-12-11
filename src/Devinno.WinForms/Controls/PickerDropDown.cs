using System.ComponentModel;
using Devinno.WinForms.Dialogs;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 다이얼로그 내용(날짜·시간 / 색) 그리기·입력 처리. 다이얼로그(<see cref="DvDateTimePickerBox"/>·<see cref="DvColorPickerBox"/>)와
    /// 펼침 창(<see cref="PickerDropDown"/>)이 같이 쓴다. 좌표는 그리는 쪽 클라이언트 좌표.
    /// </summary>
    internal abstract class PickerContent
    {
        /// <summary>다시 그려야 할 때(값 칸이 키패드를 띄우기 직전처럼 메서드가 끝나기 전에도 온다).</summary>
        public event Action? Invalidated;

        /// <summary>내용이 가진 버튼(▲▼ 등). 그리는 쪽이 자기 버튼과 함께 그리고 누름을 처리한다. 누름이 버튼 위면 <see cref="Down"/> 을 부르지 않는다.</summary>
        public virtual IReadOnlyList<DialogButton> Buttons => [];

        /// <summary>펼침 창에서 쓰는 내용 크기(px, <paramref name="scale"/> 반영).</summary>
        public abstract SizeF MinimumSize(float scale);

        /// <summary>내용 영역을 정한다.</summary>
        public abstract void Layout(SKRect area, float scale);

        /// <summary>그린다. <paramref name="back"/> = 바탕 색(달력 올림 표시를 이 색에서 밝게).</summary>
        public abstract void Draw(SKCanvas canvas, DvTheme theme, float fontPx, SKColor back);

        /// <summary>왼쪽 누름(버튼 밖).</summary>
        public abstract void Down(Point p);

        public abstract void Move(Point p);

        /// <summary>왼쪽 뗌. 값 칸에서 뗐으면 키패드·키보드(모달)를 띄우고 닫힐 때까지 돌아오지 않는다.</summary>
        public abstract void Up(Point p);

        public virtual void Leave() { }

        /// <summary>다른 창이 마우스를 가져갔다.</summary>
        public virtual void CaptureLost() { }

        private protected void Redraw() => Invalidated?.Invoke();
    }

    /// <summary>
    /// 펼침 창 내용: <see cref="PickerContent"/> + 아래 [선택][취소]. 바탕 surface.ev6, 테두리 border.op5. 크기는 <see cref="WindowSize"/>.
    /// 포커스를 받지 않으므로 Enter(선택)·Esc(취소)는 창의 <see cref="DropDownWindow.KeyFilter"/> 로 <see cref="ProcessKey"/> 에 넘긴다.
    /// </summary>
    [ToolboxItem(false), DesignerCategory("Code")]
    internal sealed class PickerDropDown : DvControl
    {
        internal const string Back = "surface.ev6";
        private const float Pad = 10, Gap = 6, ButtonHeight = 40;   // 96 DPI 기준 px(다이얼로그와 같은 값)

        private readonly PickerContent content;
        private readonly DialogButton ok, cancel;
        private readonly DialogButtons buttons = new();

        /// <summary>[선택](true)·[취소](false)를 눌렀을 때.</summary>
        public event Action<bool>? Done;

        public PickerDropDown(PickerContent content)
        {
            this.content = content;
            ok = new(() => Done?.Invoke(true)) { Text = "선택" };
            cancel = new(() => Done?.Invoke(false)) { Text = "취소" };
            foreach (var b in content.Buttons) b.Color = Back;   // ▲▼ 는 바탕과 같은 납작한 버튼(다이얼로그와 같게)
            buttons.Items.AddRange([ok, cancel, .. content.Buttons]);
            content.Invalidated += Invalidate;
        }

        /// <summary>창 크기: 내용 크기 + 여백 + 버튼 줄.</summary>
        public Size WindowSize(float scale)
        {
            var m = content.MinimumSize(scale);
            return new Size((int)MathF.Ceiling(m.Width + Pad * 2 * scale), (int)MathF.Ceiling(m.Height + (Pad * 2 + ButtonHeight + Gap * 2) * scale));
        }

        /// <summary>Enter = 선택, Esc = 취소. 처리했으면 true.</summary>
        public bool ProcessKey(Keys key)
        {
            if (key == Keys.Enter) ok.Click();
            else if (key == Keys.Escape) cancel.Click();
            else return false;
            return true;
        }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            float s = DpiScale;
            InputBox.Draw(canvas, SKRect.Create(Width, Height), Back, "border.op5", 1, theme.Corner, s);
            content.Draw(canvas, theme, FontPx, Util.ToColor(Back));
            buttons.Draw(canvas, theme, s, FontPx);
        }

        /// <inheritdoc/>
        protected override void OnSizeChanged(EventArgs e) { Relayout(); base.OnSizeChanged(e); }

        // 핸들이 생기기 전 DpiScale 은 시스템 DPI 다: 창에 들어가 모니터 DPI 가 정해지면 다시 배치
        /// <inheritdoc/>
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Relayout(); }

        /// <inheritdoc/>
        protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); Relayout(); }

        // 다이얼로그와 같은 배치: 여백 10, 아래 [선택][취소] 두 칸, 그 위 간격 12 를 두고 내용
        private void Relayout()
        {
            float s = DpiScale, pad = Pad * s, g = Gap * s, bh = ButtonHeight * s;
            var area = new SKRect(pad, pad, Width - pad, Height - pad);
            if (area.Width > 0 && area.Height > 0)
            {
                float top = area.Bottom - bh, cw = (area.Width - g) / 2;
                ok.Bounds = SKRect.Create(area.Left, top, cw, bh);
                cancel.Bounds = SKRect.Create(area.Left + cw + g, top, cw, bh);
                content.Layout(new SKRect(area.Left, area.Top, area.Right, top - g * 2), s);
            }
            Invalidate();
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (buttons.Down(e.Location)) Invalidate();
            else content.Down(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (buttons.Move(e.Location)) Invalidate();
            content.Move(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            if (buttons.Up(e.Location, out var clicked)) { Invalidate(); clicked?.Click(); return; }   // [선택]·[취소]면 창이 닫힌다
            // 값 칸이 띄운 키패드·키보드(모달)가 owner 를 비활성화하고 누름·키를 받아도 창은 닫히지 않게
            var win = FindForm() as DropDownWindow;
            if (win != null) win.HoldOpen = true;
            try { content.Up(e.Location); }
            finally { if (win != null) win.HoldOpen = false; }
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (buttons.Leave()) Invalidate();
            content.Leave();
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (Capture) return;
            if (buttons.CaptureLost()) Invalidate();
            content.CaptureLost();
        }
    }
}
