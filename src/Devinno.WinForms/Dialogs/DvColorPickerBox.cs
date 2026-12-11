using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Dialogs
{
    /// <summary>
    /// 색 선택 다이얼로그. 왼쪽 사각형(가로 = 채도, 세로 = 명도)과 색상 막대를 끌어서 고르고,
    /// 오른쪽에 이전·선택 색과 R·G·B·16진수 값을 보인다(R·G·B 를 누르면 키패드, 16진수를 누르면 키보드).
    /// 투명도는 다루지 않는다(돌려주는 색은 불투명). Enter = 확인, Esc·창 닫기 = 취소. 크기는 <see cref="DvDialog.DialogSize"/>(기본 500×360).
    /// </summary>
    [DesignerCategory("Code")]
    public class DvColorPickerBox : DvDialog
    {
        #region Member Variables
        private const float Gap = 6, ButtonHeight = 40;   // 96 DPI 기준 px

        private readonly DialogButton ok, cancel;
        private readonly ColorContent content = new();
        #endregion

        #region Constructor
        /// <summary>다이얼로그를 만든다. 한 번 만들어 여러 번 띄워도 된다.</summary>
        public DvColorPickerBox()
        {
            TitleIcon = "fa-palette";
            ok = new(() => DialogResult = DialogResult.OK) { Text = "확인" };
            cancel = new(() => DialogResult = DialogResult.Cancel) { Text = "취소" };
            content.Invalidated += Invalidate;
        }
        #endregion

        #region Method
        /// <summary>색을 고른다.</summary>
        /// <param name="title">제목</param>
        /// <param name="value">처음 색(투명도는 버린다). 비우면 흰색</param>
        /// <returns>고른 색. 취소하면 null.</returns>
        public Color? ShowColorPicker(string title, Color? value = null)
        {
            var c = value ?? Color.White;
            Text = title ?? "";
            content.Value = new SKColor(c.R, c.G, c.B);
            Buttons.Clear();
            Buttons.AddRange([ok, cancel]);
            if (ShowCentered(new Size(500, 360)) != DialogResult.OK) return null;
            var r = content.Value;
            return Color.FromArgb(r.Red, r.Green, r.Blue);
        }

        private protected override void LayoutContent(SKRect area)
        {
            float s = DpiScale, g = Gap * s, bh = ButtonHeight * s;
            float top = area.Bottom - bh;
            for (int i = 0; i < 2; i++)
            {
                var (x, w) = Cell(area.Left, area.Width, 2, i, 1, g);
                Buttons[i].Bounds = SKRect.Create(x, top, w, bh);   // 확인, 취소
            }
            content.Layout(new SKRect(area.Left, area.Top, area.Right, top - g * 2), s);
        }

        private protected override void DrawContent(SKCanvas canvas, DvTheme theme) => content.Draw(canvas, theme, FontPx, Util.ToColor(BackgroundColor));

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || Buttons.Any(b => b.Bounds.Contains(e.X, e.Y))) return;
            content.Down(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            content.Move(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left) content.Up(e.Location);
        }

        /// <inheritdoc/>
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) content.CaptureLost(); }

        private protected override void OnEnterKey() => ok.Click();
        #endregion
    }
}
