using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Dialogs
{
    /// <summary>
    /// 메시지 상자. 위에 본문, 아래에 버튼 한 줄(6칸 격자). 버튼 글자는 <see cref="OkText"/> 등으로 바꾼다.
    /// 크기는 <see cref="DvDialog.DialogSize"/>, 비우면 글자에 맞춘다(한 줄 최대 600px 에서 줄을 접는다).
    /// Enter = 확인(또는 예), Esc·창 닫기 = <see cref="DialogResult.Cancel"/>.
    /// </summary>
    [DesignerCategory("Code")]
    public class DvMessageBox : DvDialog
    {
        #region Properties
        /// <summary>확인 버튼 글자.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string OkText { get; set; } = "확인";
        /// <summary>취소 버튼 글자.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string CancelText { get; set; } = "취소";
        /// <summary>예 버튼 글자.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string YesText { get; set; } = "예";
        /// <summary>아니요 버튼 글자.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string NoText { get; set; } = "아니요";
        #endregion

        #region Member Variables
        private const float MaxTextWidth = 600, ButtonHeight = 40, Gap = 6;
        private readonly DialogButton ok, cancel, yes, no;
        private string message = "";
        private SKRect textArea;
        #endregion

        #region Constructor
        /// <summary>메시지 상자를 만든다. 한 번 만들어 여러 번 띄워도 된다.</summary>
        public DvMessageBox()
        {
            TitleIcon = "fa-comment-dots";
            ok = new(() => DialogResult = DialogResult.OK);
            cancel = new(() => DialogResult = DialogResult.Cancel);
            yes = new(() => DialogResult = DialogResult.Yes);
            no = new(() => DialogResult = DialogResult.No);
        }
        #endregion

        #region Method
        /// <summary>[확인] 상자. 확인 = OK.</summary>
        public DialogResult ShowMessageBoxOk(string title, string message) => Show(title, message, ok);

        /// <summary>[확인][취소] 상자. 확인 = OK, 취소 = Cancel.</summary>
        public DialogResult ShowMessageBoxOkCancel(string title, string message) => Show(title, message, ok, cancel);

        /// <summary>[예][아니요] 상자. 예 = Yes, 아니요 = No.</summary>
        public DialogResult ShowMessageBoxYesNo(string title, string message) => Show(title, message, yes, no);

        /// <summary>[예][아니요][취소] 상자. 예 = Yes, 아니요 = No, 취소 = Cancel.</summary>
        public DialogResult ShowMessageBoxYesNoCancel(string title, string message) => Show(title, message, yes, no, cancel);

        private DialogResult Show(string title, string message, params DialogButton[] buttons)
        {
            Text = title ?? "";
            this.message = message ?? "";
            ok.Text = OkText; cancel.Text = CancelText; yes.Text = YesText; no.Text = NoText;
            Buttons.Clear();
            Buttons.AddRange(buttons);

            // 기본 크기(96 DPI): 글자 + 여백, 최소 280×140
            var sz = Util.MeasureText(this.message, Util.ToFontFamily(null), Util.ToFontSize(null) * 96F / 72F, DvFontStyle.Normal, MaxTextWidth);
            var size = new Size((int)Math.Ceiling(Math.Max(280, sz.Width + 40)), (int)Math.Ceiling(Math.Max(140, sz.Height + 30 + Gap + ButtonHeight + 20)));
            return ShowCentered(size);
        }

        private protected override void LayoutContent(SKRect area)
        {
            float s = DpiScale, gap = Gap * s, bh = ButtonHeight * s;
            float top = area.Bottom - bh;
            textArea = new SKRect(area.Left, area.Top, area.Right, top - gap);

            // Going 배치: 1개 = 가운데 4칸, 2개 = 3칸씩, 3개 = 2칸씩
            int span = Buttons.Count switch { 1 => 4, 2 => 3, _ => 2 };
            int first = Buttons.Count == 1 ? 1 : 0;
            for (int i = 0; i < Buttons.Count; i++)
            {
                var (x, w) = Cell(area.Left, area.Width, 6, first + i * span, span, gap);
                Buttons[i].Bounds = SKRect.Create(x, top, w, bh);
            }
        }

        private protected override void DrawContent(SKCanvas canvas, DvTheme theme)
            => Util.DrawText(canvas, message, Util.ToFontFamily(null), FontPx, DvFontStyle.Normal, textArea, Util.ToColor("text"), ContentAlignment.MiddleCenter, true);

        private protected override void OnEnterKey() => Buttons.FirstOrDefault()?.Click();
        #endregion
    }
}
