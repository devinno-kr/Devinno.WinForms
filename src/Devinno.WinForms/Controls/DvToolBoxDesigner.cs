using System.ComponentModel;
using System.ComponentModel.Design;
using Microsoft.DotNet.DesignTools.Designers;
using Microsoft.DotNet.DesignTools.Designers.Behaviors;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 디자이너에서 <see cref="DvToolBox"/> 의 머리 행을 누르면 그 카테고리를 펼치거나 접는다.
    /// 변경 알림(ComponentChanging/Changed)을 거치므로 폼이 수정됨으로 표시되고, 저장·실행 취소된다. 누르면 컨트롤도 선택된다.
    /// </summary>
    /// <remarks>
    /// .NET 디자이너(별도 프로세스)용 SDK 형식이다. 컨트롤 쪽은 이 형식을 문자열로만 가리킨다(<see cref="DvNavItemDesigner"/> 참고).
    /// </remarks>
    internal sealed class DvToolBoxDesigner : ControlDesigner
    {
        private Adorner? adorner;
        private IComponentChangeService? changes;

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
            changes = GetService(typeof(IComponentChangeService)) as IComponentChangeService;
            if (changes != null) changes.ComponentChanged += OnComponentChanged;
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (adorner != null) { BehaviorService?.Adorners.Remove(adorner); adorner = null; }
                if (changes != null) { changes.ComponentChanged -= OnComponentChanged; changes = null; }
            }
            base.Dispose(disposing);
        }

        // 카테고리 안의 Items 를 편집기로 바꾸면 컨트롤은 모른다(목록 참조는 그대로) → 변경 알림 때 다시 그린다
        private void OnComponentChanged(object? sender, ComponentChangedEventArgs e)
        {
            if (e.Component == Component) Box.Invalidate();
        }

        private DvToolBox Box => (DvToolBox)Control;

        // 어도너 좌표 → 컨트롤 좌표의 머리 행
        private DvToolBox.Row? HeaderAt(Point adornerPt)
        {
            if (BehaviorService is not { } bs || !Box.Visible) return null;
            var o = bs.ControlToAdornerWindow(Box);
            var row = Box.HitTest(new Point(adornerPt.X - o.X, adornerPt.Y - o.Y));
            return row is { Item: null } ? row : null;
        }

        private void Toggle(DvToolBox.Row row)
        {
            var prop = TypeDescriptor.GetProperties(Box)[nameof(DvToolBox.Categories)];
            changes?.OnComponentChanging(Box, prop);
            row.Category.Expanded = !row.Category.Expanded;
            changes?.OnComponentChanged(Box, prop, null, null);
            Box.Invalidate();
            (GetService(typeof(ISelectionService)) as ISelectionService)?.SetSelectedComponents(new[] { Box });
        }

        private sealed class HeaderGlyph(DvToolBoxDesigner designer) : Glyph(new HeaderBehavior(designer))
        {
            // 컨트롤 전체를 덮되, 머리 행 위에서만 마우스를 가져간다(나머지는 선택·끌기로)
            public override Rectangle Bounds
            {
                get
                {
                    var box = designer.Box;
                    if (!box.Visible || designer.BehaviorService is not { } bs) return Rectangle.Empty;
                    return new Rectangle(bs.ControlToAdornerWindow(box), box.Size);
                }
            }

            public override Cursor? GetHitTest(Point p) => designer.HeaderAt(p) != null ? Cursors.Hand : null;

            public override void Paint(PaintEventArgs pe) { }
        }

        private sealed class HeaderBehavior(DvToolBoxDesigner designer) : Behavior
        {
            public override bool OnMouseDown(Glyph? g, MouseButtons button, Point mouseLoc)
            {
                if (button != MouseButtons.Left || designer.HeaderAt(mouseLoc) is not { } row) return false;
                designer.Toggle(row);   // 토글하면서 컨트롤도 선택한다(false 를 돌려줘도 선택으로 넘어가지 않았다)
                return true;
            }
        }
    }
}
