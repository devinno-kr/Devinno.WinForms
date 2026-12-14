using System.ComponentModel;
using System.Drawing.Drawing2D;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 펼침 창(DvComboBox 목록·DvDataGrid 셀 펼침 공용): 테두리 없이 둥글게 잘린 창에 내용 컨트롤 하나를 채운다.
    /// 활성화되지 않는다(포커스는 연 쪽에 남는다). 바깥을 누르거나 owner 가 비활성화·이동·크기 변경되면 닫힌다.
    /// </summary>
    internal sealed class DropDownWindow : Form, IMessageFilter
    {
        private readonly Form owner;
        private readonly Control? exempt;

        /// <summary>바깥 누름으로 닫혔는지.</summary>
        public bool ClosedByOutside { get; private set; }

        /// <summary>닫히게 한 바깥 누름을 받은 컨트롤(WinForms 컨트롤이 아니면 null).</summary>
        public Control? OutsideTarget { get; private set; }

        /// <summary>이 스레드에서 Esc 를 누르면 닫고 그 키를 먹는다. 기본 꺼짐(DvComboBox 는 포커스로 Esc 를 직접 받는다).</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool CloseOnEscape { get; set; }

        /// <summary>이 스레드의 WM_KEYDOWN 을 먼저 본다(true = 그 키를 먹는다). 기본 없음(DvDataGrid 날짜·색 창의 Enter·Esc).</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<Keys, bool>? KeyFilter { get; set; }

        /// <summary>
        /// 켜져 있는 동안 닫히지 않고 키·누름도 보지 않는다(owner 비활성화·이동·크기 변경, 바깥 누름, <see cref="CloseOnEscape"/>, <see cref="KeyFilter"/>).
        /// 내용이 키패드·키보드 다이얼로그(모달)를 띄우는 동안 켠다: 그 다이얼로그가 owner 를 비활성화하고 누름·키를 받는다.
        /// </summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool HoldOpen { get; set; }

        /// <param name="owner">창을 띄운 폼</param>
        /// <param name="bounds">창 자리(화면 좌표)</param>
        /// <param name="content">창을 채울 내용(Dock 은 부르는 쪽이 정한다)</param>
        /// <param name="back">창 바탕 색(둥근 모서리 밖이 비치지 않게 내용 바탕과 같게)</param>
        /// <param name="exempt">눌러도 닫지 않는 컨트롤(스스로 열고 닫는 콤보 자신). 없으면 null</param>
        public DropDownWindow(Form owner, Rectangle bounds, Control content, SKColor back, Control? exempt)
        {
            this.owner = owner; this.exempt = exempt;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Bounds = bounds;
            BackColor = Color.FromArgb(back.Red, back.Green, back.Blue);
            Controls.Add(content);

            owner.Deactivate += OwnerChanged;
            owner.Move += OwnerChanged;
            owner.Resize += OwnerChanged;
            Application.AddMessageFilter(this);
        }

        /// <summary>창 자리: 아래에 들어가면 아래, 아니면 위가 더 넓을 때만 위. 가로는 anchor 왼쪽에 맞춘다.</summary>
        internal static Rectangle Place(Rectangle anchor, Size size, int gap, Rectangle work)
        {
            int below = anchor.Bottom + gap;
            bool up = below + size.Height > work.Bottom && anchor.Top - work.Top > work.Bottom - anchor.Bottom;
            return new Rectangle(anchor.Left, up ? anchor.Top - gap - size.Height : below, size.Width, size.Height);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            float r = DvTheme.Current.Corner * owner.DeviceDpi / 96F;
            if (r > 0)
            {
                using var path = new GraphicsPath();
                float d = r * 2; var rc = new RectangleF(0, 0, Width, Height);
                path.AddArc(rc.Left, rc.Top, d, d, 180, 90); path.AddArc(rc.Right - d, rc.Top, d, d, 270, 90);
                path.AddArc(rc.Right - d, rc.Bottom - d, d, d, 0, 90); path.AddArc(rc.Left, rc.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                using var region = new Region(path);
                Util.SetWindowRegion(this, region);
            }
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x80;   // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = 3; return; }   // WM_MOUSEACTIVATE → MA_NOACTIVATE: 눌러도 owner 가 활성으로 남는다
            base.WndProc(ref m);
        }

        // 이 스레드의 누름 메시지를 먼저 본다: 창 밖(exempt 제외)이면 닫는다. 메시지는 막지 않는다(받는 쪽이 ClosedByOutside·OutsideTarget 으로 판단)
        public bool PreFilterMessage(ref Message m)
        {
            if (HoldOpen) return false;
            if (KeyFilter != null && m.Msg == 0x100 && KeyFilter((Keys)(int)m.WParam)) return true;
            if (CloseOnEscape && m.Msg == 0x100 && (Keys)(int)m.WParam == Keys.Escape) { Close(); return true; }   // WM_KEYDOWN Esc = 고르지 않고 닫기
            if (m.Msg is 0x201 or 0x204 or 0x207 or 0xA1 or 0xA4 or 0xA7)   // L/R/M BUTTONDOWN, NC L/R/M BUTTONDOWN
            {
                var c = Control.FromChildHandle(m.HWnd);
                if (c is null || (c != exempt && c.FindForm() != this))
                {
                    ClosedByOutside = true; OutsideTarget = c;
                    Close();
                }
            }
            return false;
        }

        private void OwnerChanged(object? sender, EventArgs e) { if (!HoldOpen) Close(); }

        // FormClosed 가 아니라 여기서 푼다: 닫히면(모달이 아닌 창) WinForms 가 Dispose 하고, owner 가 Close 없이 Dispose 되면 FormClosed 는 오지 않는다
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Application.RemoveMessageFilter(this);
                owner.Deactivate -= OwnerChanged;
                owner.Move -= OwnerChanged;
                owner.Resize -= OwnerChanged;
            }
            base.Dispose(disposing);
        }
    }
}
