using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 글자 입력 상자. 상자(<see cref="BoxColor"/>) 안에 같은 색 배경의 TextBox 를 얹는다.
    /// <see cref="DvTheme.TouchMode"/> 면 TextBox 대신 상자를 눌러 화면 키보드(<see cref="Dialogs.DvKeyboard"/>)로 받는다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(TextChanged)), DefaultProperty(nameof(Text))]
    public class DvTextBox : DvControl
    {
        #region Properties
        /// <summary>글자. 바뀌면 TextChanged 가 발생한다(치는 동안 계속).</summary>
        [AllowNull]
        public override string Text { get => base.Text; set => base.Text = value; }

        /// <summary>글자 가로 정렬.</summary>
        [Category("Appearance"), Description("글자 정렬"), DefaultValue(HorizontalAlignment.Left)]
        public HorizontalAlignment TextAlign
        {
            get => textAlign;
            set { if (textAlign != value) { textAlign = value; Invalidate(); } }
        }

        /// <summary>최대 글자 수. 0 이면 제한 없음.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Behavior"), Description("최대 글자 수(0 = 제한 없음)"), DefaultValue(0)]
        public int MaxLength
        {
            get => editor.MaxLength;
            set { ArgumentOutOfRangeException.ThrowIfNegative(value); editor.MaxLength = value; }
        }

        /// <summary>상자 색(색 문자열). 글자 칸 배경도 이 색이다.</summary>
        [Category("Appearance"), Description("상자 색"), DefaultValue("surface.ev3")]
        public string? BoxColor
        {
            get => boxColor;
            set { value = Util.Normalize(value); if (boxColor != value) { boxColor = value; Invalidate(); } }
        }

        /// <summary>테두리 색(색 문자열).</summary>
        [Category("Appearance"), Description("테두리 색"), DefaultValue("border.op8")]
        public string? BorderColor
        {
            get => borderColor;
            set { value = Util.Normalize(value); if (borderColor != value) { borderColor = value; Invalidate(); } }
        }

        /// <summary>테두리 두께(px, 96 DPI 기준). 0 이면 없음.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [Category("Appearance"), Description("테두리 두께(0 이면 없음)"), DefaultValue(1F)]
        public float BorderWidth
        {
            get => borderWidth;
            set { ArgumentOutOfRangeException.ThrowIfNegative(value); if (borderWidth != value) { borderWidth = value; Invalidate(); } }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(150, 32);
        #endregion

        #region Member Variables
        private const float TextPad = 8;
        private readonly InputEditor editor;
        private HorizontalAlignment textAlign = HorizontalAlignment.Left;
        private string? boxColor = "surface.ev3", borderColor = "border.op8";
        private float borderWidth = 1;
        #endregion

        #region Constructor
        /// <summary>DvTextBox 를 만든다.</summary>
        public DvTextBox()
        {
            editor = new InputEditor(this, () => Text, s => Text = s, ShowDialog, live: true);
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnTextChanged(EventArgs e)
        {
            Invalidate();
            base.OnTextChanged(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location)) editor.Activate();
            base.OnMouseUp(e);
        }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var box = SKRect.Create(Width, Height);
            var back = InputBox.Draw(canvas, box, boxColor, borderColor, borderWidth, theme.Corner, DpiScale);

            var rt = box; rt.Inflate(-TextPad * DpiScale, 0);
            string family = Util.ToFontFamily(FontName);
            var fore = Util.ToColor(TextColor);
            editor.Sync(rt, Enabled && !theme.TouchMode && !DesignMode, textAlign, back, fore, family, FontPx, FontStyle);
            if (!editor.Visible)
                Util.DrawText(canvas, Text, family, FontPx, FontStyle, rt, fore, InputBox.ToContent(textAlign), false);
        }
        #endregion

        #region Method
        private void ShowDialog()
        {
            if (InputDialogs.Keyboard.ShowKeyboard("입력", Text) is { } s)
                Text = MaxLength > 0 && s.Length > MaxLength ? s[..MaxLength] : s;
        }
        #endregion
    }

    /// <summary>입력 컨트롤 상자 그리기.</summary>
    internal static class InputBox
    {
        /// <summary>
        /// 상자를 칠하고 테두리를 그린다. 칠한 색을 돌려준다(글자 칸 배경). <paramref name="parts"/>(버튼 등)는 테두리 안쪽에 그 색으로 칠한다.
        /// <para>
        /// 같은 가장자리를 여러 번 안티앨리어싱으로 칠하면 아래 색이 새어 나온다(모서리에 어두운 점, 반투명 테두리가 칸마다 다른 밝기).
        /// 그래서 테두리 색(상자 색 위에 섞은 불투명 색)으로 바깥 모양을 한 번 칠하고, 그 안쪽 모양에 상자·칸을 겹치지 않게 칠한다.
        /// </para>
        /// </summary>
        /// <param name="canvas">캔버스</param>
        /// <param name="box">상자 영역(px)</param>
        /// <param name="boxColor">상자 색(색 문자열)</param>
        /// <param name="borderColor">테두리 색(색 문자열)</param>
        /// <param name="borderWidth">테두리 두께(96 DPI 기준 px)</param>
        /// <param name="corner">모서리 반지름(96 DPI 기준 px)</param>
        /// <param name="scale">DPI 배율</param>
        /// <param name="parts">테두리 안쪽에 따로 칠할 칸(정수 픽셀 경계, 서로 겹치지 않게)</param>
        public static SKColor Draw(SKCanvas canvas, SKRect box, string? boxColor, string? borderColor, float borderWidth, float corner, float scale,
                                   params (SKRect Rect, SKColor Color)[] parts)
        {
            corner *= scale;
            var fill = Util.ToColor(boxColor);
            var border = Util.ToColor(borderColor);
            using var p = new SKPaint { IsAntialias = true };

            var inner = box; float ic = corner;
            if (borderWidth > 0 && border.Alpha > 0)
            {
                float bw = borderWidth * scale;
                inner.Inflate(-bw, -bw);
                ic = Math.Max(0, corner - bw);
                p.Color = Over(border, fill);   // 상자 위에 테두리를 그린 것과 같은 색
                canvas.Save();
                // 반투명 상자 색(트랙 = border 등)은 안쪽에 다시 칠하면 두 겹이 되므로 테두리 띠만. 불투명이면 이음새가 안 생기게 통째로
                if (fill.Alpha < 255 && inner.Width > 0 && inner.Height > 0) using (var ir = new SKRoundRect(inner, ic)) canvas.ClipRoundRect(ir, SKClipOperation.Difference, antialias: true);
                canvas.DrawRoundRect(box, corner, corner, p);
                canvas.Restore();
            }
            if (inner.Width <= 0 || inner.Height <= 0) return fill;

            canvas.Save();
            using (var rr = new SKRoundRect(inner, ic)) canvas.ClipRoundRect(rr, antialias: true);
            canvas.Save();
            foreach (var part in parts) canvas.ClipRect(part.Rect, SKClipOperation.Difference);   // 상자 색은 칸 밖에만
            p.Color = fill; p.IsAntialias = false;
            canvas.DrawRect(inner, p);
            canvas.Restore();
            foreach (var part in parts) { p.Color = part.Color; canvas.DrawRect(part.Rect, p); }
            canvas.Restore();
            return fill;
        }

        // src 를 dst 위에 그린 색(source-over)
        internal static SKColor Over(SKColor src, SKColor dst)
        {
            float sa = src.Alpha / 255F, da = dst.Alpha / 255F * (1 - sa), a = sa + da;
            if (a <= 0) return SKColors.Transparent;
            byte M(byte s, byte d) => (byte)Math.Round((s * sa + d * da) / a);
            return new SKColor(M(src.Red, dst.Red), M(src.Green, dst.Green), M(src.Blue, dst.Blue), (byte)Math.Round(a * 255));
        }

        public static ContentAlignment ToContent(HorizontalAlignment a) => a switch
        {
            HorizontalAlignment.Center => ContentAlignment.MiddleCenter,
            HorizontalAlignment.Right => ContentAlignment.MiddleRight,
            _ => ContentAlignment.MiddleLeft,
        };
    }
}
