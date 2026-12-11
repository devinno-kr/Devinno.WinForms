using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Runtime.InteropServices;
using Microsoft.DotNet.DesignTools.Designers;

namespace Devinno.WinForms.Containers
{
    /// <summary>
    /// <see cref="DvAccordion"/> 디자이너: 칸만 담는다(컨트롤은 칸 몸통에 놓는다). 처음 놓으면 칸 2개를 만들고, 우클릭 "칸 추가"로 늘린다.
    /// 칸은 IDesignerHost.CreateComponent 로 만들어 폼에 등록되므로(TabPage 와 같은 방식) 칸 안의 컨트롤과 함께 저장되고, 실행 취소된다.
    /// </summary>
    /// <remarks>.NET 디자이너(별도 프로세스)용 SDK 형식이다. 컨트롤 쪽은 이 형식을 문자열로만 가리킨다.</remarks>
    internal sealed class DvAccordionDesigner : ParentControlDesigner
    {
        private DesignerVerbCollection? verbs;

        private DvAccordion Accordion => (DvAccordion)Control;

        /// <inheritdoc/>
        public override DesignerVerbCollection Verbs => verbs ??= new DesignerVerbCollection { new DesignerVerb("칸 추가", (_, _) => AddSection()) };

        /// <inheritdoc/>
        public override void InitializeNewComponent(IDictionary? defaultValues)
        {
            base.InitializeNewComponent(defaultValues);
            AddSection(); AddSection();
        }

        /// <summary>칸만 담는다.</summary>
        public override bool CanParent(Control control) => control is DvAccordionSection;

        /// <inheritdoc/>
        protected override bool DrawGrid => false;

        // 스크롤 막대는 디자이너에서도 누를 수 있게 컨트롤로 넘긴다
        protected override bool GetHitTest(Point point)
        {
            if (!Accordion.IsHandleCreated) return false;
            int ht = (int)SendMessage(Accordion.Handle, 0x84 /* WM_NCHITTEST */, IntPtr.Zero, (IntPtr)((point.Y << 16) | (point.X & 0xFFFF)));
            return ht is 6 or 7;   // HTHSCROLL, HTVSCROLL
        }

        private void AddSection()
        {
            if (GetService(typeof(IDesignerHost)) is not IDesignerHost host) return;
            var changes = GetService(typeof(IComponentChangeService)) as IComponentChangeService;
            using var tx = host.CreateTransaction("칸 추가");
            var controlsProp = TypeDescriptor.GetProperties(Accordion)["Controls"];
            changes?.OnComponentChanging(Accordion, controlsProp);
            var s = (DvAccordionSection)host.CreateComponent(typeof(DvAccordionSection));
            s.Text = s.Site?.Name ?? "";
            Accordion.Controls.Add(s);   // 끝에 붙는다 = 맨 아래 칸
            changes?.OnComponentChanged(Accordion, controlsProp, null, null);
            tx.Commit();
            (GetService(typeof(ISelectionService)) as ISelectionService)?.SetSelectedComponents(new[] { s });
        }

        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    }
}
