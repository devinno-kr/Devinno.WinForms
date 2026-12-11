using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Dialogs
{
    /// <summary>
    /// Devinno 다이얼로그의 바탕. 자식 컨트롤 없이 버튼·본문을 Skia 로 직접 그리고, 버튼은 마우스 좌표로 판정한다.
    /// 부른 폼(활성 폼) 가운데에 모달로 띄운다. Enter = 확인 동작, Esc = 취소(<see cref="DialogResult.Cancel"/>).
    /// </summary>
    [ToolboxItem(false), DesignerCategory("Code")]
    public abstract class DvDialog : DvForm
    {
        #region Properties
        /// <summary>창 안쪽 크기(px, 96 DPI 기준). 비우면 다이얼로그마다 정한 기본 크기. 화면 작업 영역의 90% 를 넘지 않는다.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Size? DialogSize { get; set; }

        /// <summary>DPI 배율(<see cref="Control.DeviceDpi"/>/96).</summary>
        private protected float DpiScale => DeviceDpi / 96F;

        /// <summary>글자 크기(px, 테마 md).</summary>
        // 글자 크기 문자열 검사(DvControl.FontSize 형식). 빈 값은 null
        private protected static string? CheckFontSize(string? value)
        {
            value = Util.Normalize(value);
            if (value != null && !Util.TryParseFontSize(value, out _))
                throw new ArgumentException($"글자 크기 형식이 아닙니다: \"{value}\" (예: md, 12pt, 12px)", nameof(value));
            return value;
        }

        private protected float FontPx => Util.ToFontSize(null) * DeviceDpi / 72F;

        /// <summary>그릴 버튼. <see cref="LayoutContent"/> 에서 영역을 정한다.</summary>
        private protected List<DialogButton> Buttons => buttons.Items;
        #endregion

        #region Member Variables
        private readonly DialogButtons buttons = new();
        #endregion

        #region Constructor
        private protected DvDialog()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            DrawContent(canvas, theme);
            buttons.Draw(canvas, theme, DpiScale, FontPx);
        }

        /// <inheritdoc/>
        protected override void OnSizeChanged(EventArgs e)
        {
            Relayout();
            base.OnSizeChanged(e);
        }

        /// <inheritdoc/>
        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            Relayout();
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && buttons.Down(e.Location)) Invalidate();
            base.OnMouseDown(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (buttons.Move(e.Location)) Invalidate();
            base.OnMouseMove(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && buttons.Up(e.Location, out var clicked))
            {
                Invalidate();
                clicked?.Click();
            }
            base.OnMouseUp(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e)
        {
            if (buttons.Leave()) Invalidate();
            base.OnMouseLeave(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture && buttons.CaptureLost()) Invalidate();   // 다른 창이 마우스를 가져감
            base.OnMouseCaptureChanged(e);
        }

        /// <inheritdoc/>
        protected override bool ProcessDialogKey(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Enter: OnEnterKey(); return true;
                case Keys.Escape: DialogResult = DialogResult.Cancel; return true;
            }
            return base.ProcessDialogKey(keyData);
        }
        #endregion

        #region Method
        /// <summary>본문(버튼 밖)을 그린다. 바탕은 이미 칠해져 있다.</summary>
        private protected virtual void DrawContent(SKCanvas canvas, DvTheme theme) { }

        /// <summary>버튼·본문 영역을 정한다. <paramref name="area"/> = 창 안쪽에서 여백 10 을 뺀 영역.</summary>
        private protected abstract void LayoutContent(SKRect area);

        /// <summary>Enter 키를 눌렀을 때.</summary>
        private protected virtual void OnEnterKey() { }

        /// <summary>
        /// 크기를 정하고 부른 폼 가운데에 모달로 띄운다. 크기는 <paramref name="size"/> ?? <see cref="DialogSize"/> ?? <paramref name="defaultSize"/>(96 DPI 기준)를 화면 DPI 로 키운 것.
        /// </summary>
        private protected DialogResult ShowCentered(Size defaultSize, Size? size = null)
        {
            buttons.Reset();
            var owner = ActiveForm is { } f && f != this && f.Visible ? f : null;
            var screen = owner != null ? Screen.FromControl(owner) : Screen.FromPoint(Cursor.Position);
            float k = (owner?.DeviceDpi ?? DeviceDpi) / 96F;
            var s = size ?? DialogSize ?? defaultSize;
            var max = screen.WorkingArea.Size;
            ClientSize = new Size(Math.Min((int)Math.Round(s.Width * k), max.Width * 9 / 10), Math.Min((int)Math.Round(s.Height * k), max.Height * 9 / 10));
            StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
            // 제목 표시줄을 바탕과 같은 색으로(띄울 때의 테마 기준). 글자색도 맞춰야 어두운 바탕에서 제목이 보인다.
            FormCaptionBackColor = Util.ToGdiColor(Util.ToColor(BackgroundColor).WithAlpha(255));
            FormCaptionTextColor = Util.ToGdiColor(Util.ToColor(TextColor).WithAlpha(255));
            Relayout();
            return ShowDialog(owner);
        }

        /// <summary>% 격자 한 칸: <paramref name="count"/> 등분(사이 <paramref name="gap"/>)에서 <paramref name="index"/> 부터 <paramref name="span"/> 칸.</summary>
        internal static (float Start, float Size) Cell(float start, float length, int count, int index, int span, float gap)
        {
            float cw = (length - gap * (count - 1)) / count;
            return (start + index * (cw + gap), cw * span + gap * (span - 1));
        }

        private void Relayout()
        {
            float pad = 10 * DpiScale;
            var area = new SKRect(pad, pad, ClientSize.Width - pad, ClientSize.Height - pad);
            if (area.Width > 0 && area.Height > 0) LayoutContent(area);
            Invalidate();
        }
        #endregion
    }

    /// <summary>다이얼로그·펼침 창(<see cref="PickerDropDown"/>)에 그리는 버튼 하나.</summary>
    internal sealed class DialogButton(Action click)
    {
        public string? Text { get; set; }
        public string? Icon { get; set; }
        public string? Color { get; set; }        // 몸체 색, 비우면 surface.ev9
        public string? TextColor { get; set; }
        public float FontScale { get; set; } = 1;   // 글자·아이콘 크기 배율
        public float IconRotation { get; set; }     // 도, 시계 방향(가운데 기준)
        public SKRect Bounds { get; set; }
        public Action Click { get; } = click;
    }

    /// <summary>버튼 묶음의 올림·누름 상태와 그리기(다이얼로그·펼침 창 공용). 마우스 메서드는 다시 그려야 하면 true.</summary>
    internal sealed class DialogButtons
    {
        private DialogButton? hover, down;
        private bool downInside;

        public List<DialogButton> Items { get; } = [];

        public void Reset() { hover = down = null; downInside = false; }

        /// <summary>왼쪽 누름. 버튼 위면 그 버튼을 누른 상태로.</summary>
        public bool Down(Point p)
        {
            if (Hit(p) is not { } b) return false;
            down = b; downInside = true;
            return true;
        }

        public bool Move(Point p)
        {
            if (down != null)
            {
                bool inside = down.Bounds.Contains(p.X, p.Y);
                if (inside == downInside) return false;
                downInside = inside;
                return true;
            }
            var h = Hit(p);
            if (h == hover) return false;
            hover = h;
            return true;
        }

        /// <summary>왼쪽 뗌. 누른 버튼이 있었으면 true, 그 버튼 위에서 뗐으면 <paramref name="clicked"/> = 그 버튼(누른 채 밖으로 나갔다 떼면 null).</summary>
        public bool Up(Point p, out DialogButton? clicked)
        {
            clicked = null;
            var b = down;
            if (b == null) return false;
            down = null; downInside = false;
            hover = Hit(p);
            if (b.Bounds.Contains(p.X, p.Y)) clicked = b;   // 누른 버튼 위에서 뗐을 때만
            return true;
        }

        public bool Leave()
        {
            if (hover == null) return false;
            hover = null;
            return true;
        }

        /// <summary>다른 창이 마우스를 가져갔다: 누름을 푼다.</summary>
        public bool CaptureLost()
        {
            if (down == null) return false;
            down = null; downInside = false;
            return true;
        }

        // DvButton 기본 모양: surface.br9(또는 Color) 몸체, 테마 모서리, 마우스 반응은 DvTheme.Hot, 누르면 몸체째 1px 아래
        public void Draw(SKCanvas canvas, DvTheme theme, float scale, float fontPx)
        {
            foreach (var b in Items)
            {
                bool pressed = b == down && downInside;
                float shift = theme.Hot(pressed, b == hover && down == null);
                var fill = Util.ToColor(b.Color ?? "surface.br9");
                if (shift != 0) fill = Oklab.ShiftLightness(fill, shift);
                float corner = theme.Corner * scale;
                var rt = b.Bounds;
                if (pressed) rt.Offset(0, scale);
                using (var p = new SKPaint { Color = fill, IsAntialias = true }) canvas.DrawRoundRect(rt, corner, corner, p);

                float px = fontPx * b.FontScale;
                canvas.Save();
                if (b.IconRotation != 0) canvas.RotateDegrees(b.IconRotation, rt.MidX, rt.MidY);
                Util.DrawTextIcon(canvas, b.Text, Util.ToFontFamily(null), px, DvFontStyle.Normal, b.Icon, px, DvIconPosition.Left, Util.DefaultIconGap(px), rt,
                                  Util.ToColor(b.TextColor ?? "text"), ContentAlignment.MiddleCenter, false);
                canvas.Restore();
            }
        }

        private DialogButton? Hit(Point p) => Items.FirstOrDefault(b => b.Bounds.Contains(p.X, p.Y));
    }
}
