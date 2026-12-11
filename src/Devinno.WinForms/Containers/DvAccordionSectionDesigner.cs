using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using Microsoft.DotNet.DesignTools.Designers;
using Microsoft.DotNet.DesignTools.Designers.Behaviors;

namespace Devinno.WinForms.Containers
{
    /// <summary>
    /// <see cref="DvAccordionSection"/> 디자이너: 몸통에 컨트롤을 놓을 수 있고(ParentControlDesigner), 머리 줄을 누르면 펼침이 바뀐다(속성 설정이라 저장·실행 취소됨).
    /// 칸은 아코디언 안에서만 있고, 옮길 수 없으며 펼친 동안 아래 손잡이로 높이만 바꾼다.
    /// </summary>
    /// <remarks>.NET 디자이너(별도 프로세스)용 SDK 형식이다. 컨트롤 쪽은 이 형식을 문자열로만 가리킨다.</remarks>
    internal sealed class DvAccordionSectionDesigner : ParentControlDesigner
    {
        private Adorner? adorner;
        private long lastToggle;

        private DvAccordionSection Section => (DvAccordionSection)Control;

        /// <inheritdoc/>
        public override void Initialize(IComponent component)
        {
            base.Initialize(component);
            if (BehaviorService is { } bs)
            {
                adorner = new Adorner();
                adorner.Glyphs.Add(new HeaderGlyph(this));
                bs.Adorners.Add(adorner);
            }
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing && adorner != null) { BehaviorService?.Adorners.Remove(adorner); adorner = null; }
            base.Dispose(disposing);
        }

        /// <inheritdoc/>
        public override SelectionRules SelectionRules => SelectionRules.Visible | (Section.Expanded ? SelectionRules.BottomSizeable : 0);

        /// <summary>아코디언 안에만 둔다.</summary>
        public override bool CanBeParentedTo(IDesigner parentDesigner) => parentDesigner?.Component is DvAccordion;

        // 머리 줄(어도너 좌표). 부모(아코디언) 보이는 영역 밖은 자른다
        private Rectangle HeaderBounds()
        {
            var s = Section;
            if (!s.Visible || BehaviorService is not { } bs || s.Parent is not { } parent) return Rectangle.Empty;
            var head = new Rectangle(bs.ControlToAdornerWindow(s), new Size(s.Width, s.HeaderPx));
            head.Intersect(new Rectangle(bs.ControlToAdornerWindow(parent), parent.ClientSize));
            return head;
        }

        private void Toggle()
        {
            // 더블클릭의 두 번째 누름으로 다시 접히지 않게
            long now = Environment.TickCount64;
            if (now - lastToggle < SystemInformation.DoubleClickTime) return;
            lastToggle = now;
            TypeDescriptor.GetProperties(Section)[nameof(DvAccordionSection.Expanded)]!.SetValue(Section, !Section.Expanded);   // 변경 알림·실행 취소가 따라온다
            (GetService(typeof(ISelectionService)) as ISelectionService)?.SetSelectedComponents(new[] { Section });
        }

        private sealed class HeaderGlyph(DvAccordionSectionDesigner designer) : Glyph(new HeaderBehavior(designer))
        {
            public override Rectangle Bounds => designer.HeaderBounds();
            public override Cursor? GetHitTest(Point p) => designer.HeaderBounds().Contains(p) ? Cursors.Hand : null;
            public override void Paint(PaintEventArgs pe) { }
        }

        private sealed class HeaderBehavior(DvAccordionSectionDesigner designer) : Behavior
        {
            public override bool OnMouseDown(Glyph? g, MouseButtons button, Point mouseLoc)
            {
                if (button != MouseButtons.Left || !designer.HeaderBounds().Contains(mouseLoc)) return false;
                designer.Toggle();
                return true;
            }
        }
    }
}
