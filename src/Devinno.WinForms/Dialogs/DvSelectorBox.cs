using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Dialogs
{
    /// <summary>
    /// 선택 다이얼로그. 체크박스 격자(여러 개), 라디오 격자(하나), 콤보(하나)로 항목을 고른다. 항목은 <see cref="DvListItem"/>, enum 판도 있다.
    /// 열 수(<c>columnCount</c>, 기본 1)와 창 크기(<c>size</c>, 96 DPI 안쪽 크기)는 Show 인자로 받는다. 크기를 안 주면 <see cref="DvDialog.DialogSize"/>, 그것도 없으면 항목 수·열 수·글자 너비로 정한다.
    /// 확인 = 고른 것, 취소·Esc·창 닫기 = null. Enter = 확인.
    /// 모양 속성(글자 크기·줄 높이·칸 너비·정렬·상자 크기·버튼 글자)은 다음 Show 부터 쓴다.
    /// </summary>
    [DesignerCategory("Code")]
    public class DvSelectorBox : DvDialog
    {
        #region Properties
        /// <summary>항목 글자 크기(체크·라디오·콤보, <see cref="DvControl.FontSize"/> 와 같은 형식: md, 12pt, 12px …). 버튼 글자는 그대로.</summary>
        /// <exception cref="ArgumentException">형식이 맞지 않거나 0 이하일 때.</exception>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string FontSize { get => fontSize; set => fontSize = CheckFontSize(value) ?? "md"; }

        /// <summary>항목 줄 높이·콤보 상자 높이(px, 96 DPI). 자동 창 크기에도 쓴다. 창이 작으면 줄이 이보다 낮아진다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float RowHeight { get => rowHeight; set { ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value); rowHeight = value; } }

        /// <summary>체크·라디오 칸 너비(px, 96 DPI). 자동 창 크기를 정할 때 쓴다. 비우면 가장 긴 항목 글자 + 상자 + 여백.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float? ItemWidth { get => itemWidth; set { if (value is { } v) ArgumentOutOfRangeException.ThrowIfNegative(v); itemWidth = value; } }

        /// <summary>체크·라디오 칸 안에서 상자+글자 가로 정렬.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public HorizontalAlignment ItemAlign { get; set; } = HorizontalAlignment.Left;

        /// <summary>체크·라디오 상자 크기(px, 96 DPI). 자동 칸 너비에도 쓴다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int BoxSize { get => boxSize; set { ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value); boxSize = value; } }

        /// <summary>확인 버튼 글자.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string? OkText { get => ok.Text; set => ok.Text = value; }

        /// <summary>취소 버튼 글자.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string? CancelText { get => cancel.Text; set => cancel.Text = value; }
        #endregion

        #region Member Variables
        private const float ButtonHeight = 40, Gap = 6, MinWidth = 240;   // 96 DPI 기준 px
        private string fontSize = "md";
        private float rowHeight = 36;
        private float? itemWidth;
        private int boxSize = 20;
        private readonly DialogButton ok, cancel;
        private readonly List<Control> kids = [];
        private int columns = 1;
        private bool combo;
        #endregion

        #region Constructor
        /// <summary>다이얼로그를 만든다. 한 번 만들어 여러 번 띄워도 된다.</summary>
        public DvSelectorBox()
        {
            TitleIcon = "fa-check";
            ok = new(() => DialogResult = DialogResult.OK) { Text = "확인" };
            cancel = new(() => DialogResult = DialogResult.Cancel) { Text = "취소" };
        }
        #endregion

        #region Method
        /// <summary>체크박스로 여러 개를 고른다.</summary>
        /// <param name="title">제목</param>
        /// <param name="items">항목</param>
        /// <param name="selected">처음에 켤 항목</param>
        /// <param name="columnCount">열 수(1 이상)</param>
        /// <param name="size">창 안쪽 크기(96 DPI). 비우면 내용에 맞춘다.</param>
        /// <returns>켠 항목(항목 순서). 취소하면 null.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="columnCount"/> 가 1 보다 작을 때.</exception>
        public List<DvListItem>? ShowCheck(string title, List<DvListItem> items, IEnumerable<DvListItem>? selected = null, int columnCount = 1, Size? size = null)
        {
            var on = selected?.ToHashSet() ?? [];
            Prepare(title, columnCount, false, items.Select(x => (Control)new DvCheckBox { Text = x.Text ?? "", Tag = x, Checked = on.Contains(x) }));
            if (ShowCentered(GridSize(items), size) != DialogResult.OK) return null;
            return [.. kids.OfType<DvCheckBox>().Where(x => x.Checked).Select(x => (DvListItem)x.Tag!)];
        }

        /// <summary>enum 값을 체크박스로 여러 개 고른다. <paramref name="text"/> 가 있으면 글자를 그것으로 만든다.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="columnCount"/> 가 1 보다 작을 때.</exception>
        public List<T>? ShowCheck<T>(string title, IEnumerable<T>? selected = null, Func<T, string>? text = null, int columnCount = 1, Size? size = null) where T : struct, Enum
        {
            var items = EnumItems(text);
            var on = selected?.ToHashSet() ?? [];
            return ShowCheck(title, items, items.Where(x => on.Contains((T)x.Tag!)), columnCount, size)?.Select(x => (T)x.Tag!).ToList();
        }

        /// <summary>라디오로 하나를 고른다.</summary>
        /// <returns>고른 항목. 아무것도 안 골랐거나 취소하면 null.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="columnCount"/> 가 1 보다 작을 때.</exception>
        public DvListItem? ShowRadio(string title, List<DvListItem> items, DvListItem? selected = null, int columnCount = 1, Size? size = null)
        {
            Prepare(title, columnCount, false, items.Select(x => (Control)new DvRadioBox { Text = x.Text ?? "", Tag = x, Checked = selected != null && x == selected }));
            if (ShowCentered(GridSize(items), size) != DialogResult.OK) return null;
            return kids.OfType<DvRadioBox>().FirstOrDefault(x => x.Checked)?.Tag as DvListItem;
        }

        /// <summary>enum 값을 라디오로 하나 고른다.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="columnCount"/> 가 1 보다 작을 때.</exception>
        public T? ShowRadio<T>(string title, T? selected = null, Func<T, string>? text = null, int columnCount = 1, Size? size = null) where T : struct, Enum
        {
            var items = EnumItems(text);
            return ShowRadio(title, items, Find(items, selected), columnCount, size)?.Tag as T?;
        }

        /// <summary>콤보로 하나를 고른다.</summary>
        /// <returns>고른 항목. 아무것도 안 골랐거나 취소하면 null.</returns>
        public DvListItem? ShowCombo(string title, List<DvListItem> items, DvListItem? selected = null, Size? size = null)
        {
            var cb = new DvComboBox();
            cb.Items.AddRange(items);
            cb.SelectedIndex = selected != null ? items.IndexOf(selected) : -1;
            Prepare(title, 1, true, [cb]);
            float textW = items.Count > 0 ? items.Max(x => TextWidth(x.Text)) : 0;
            var auto = new Size((int)Math.Ceiling(Math.Max(MinWidth, textW + 80)), (int)Math.Ceiling(20 + RowHeight + Gap * 2 + ButtonHeight));
            if (ShowCentered(auto, size) != DialogResult.OK) return null;
            return cb.SelectedItem;
        }

        /// <summary>enum 값을 콤보로 하나 고른다.</summary>
        public T? ShowCombo<T>(string title, T? selected = null, Func<T, string>? text = null, Size? size = null) where T : struct, Enum
        {
            var items = EnumItems(text);
            return ShowCombo(title, items, Find(items, selected), size)?.Tag as T?;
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
            var content = new SKRect(area.Left, area.Top, area.Right, top - g * 2);
            int rows = Math.Max(1, (kids.Count + columns - 1) / columns);
            float rh = Math.Max(1, Math.Min(RowHeight * s, (content.Height - g * (rows - 1)) / rows));   // 크기를 키우면 위에서부터, 줄이면 줄 높이를 줄인다
            for (int i = 0; i < kids.Count; i++)
            {
                var (x, w) = combo ? (content.Left, content.Width) : Cell(content.Left, content.Width, columns, i % columns, 1, g);
                kids[i].Bounds = Rectangle.Round(new RectangleF(x, content.Top + i / columns * (rh + g), w, rh));
            }
        }

        private protected override void OnEnterKey() => ok.Click();

        // 이전 자식을 치우고 새 자식을 담는다
        private void Prepare(string title, int columnCount, bool isCombo, IEnumerable<Control> controls)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(columnCount, 1);
            foreach (var c in kids) { Controls.Remove(c); c.Dispose(); }
            kids.Clear();
            kids.AddRange(controls);
            Text = title ?? "";
            columns = columnCount;
            combo = isCombo;
            Buttons.Clear();
            Buttons.AddRange([ok, cancel]);
            var align = ItemAlign switch { HorizontalAlignment.Center => ContentAlignment.MiddleCenter, HorizontalAlignment.Right => ContentAlignment.MiddleRight, _ => ContentAlignment.MiddleLeft };
            foreach (var c in kids)
            {
                if (c is DvControl dc) dc.FontSize = fontSize;
                if (c is DvCheckBase cb) { cb.TextAlign = align; cb.BoxSize = boxSize; }
            }
            Controls.AddRange([.. kids]);
        }

        // 내용 크기(96 DPI): 칸 너비 = ItemWidth 또는 가장 긴 글자 + 상자·여백, 줄 = RowHeight
        private Size GridSize(List<DvListItem> items)
        {
            int rows = Math.Max(1, (items.Count + columns - 1) / columns);
            float cell = ItemWidth ?? (items.Count > 0 ? items.Max(x => TextWidth(x.Text)) : 0) + boxSize + 8 + 16;   // 상자-글자 8, 여유 16
            float w = 20 + cell * columns + Gap * (columns - 1);
            float h = 20 + RowHeight * rows + Gap * (rows - 1) + Gap * 2 + ButtonHeight;
            return new Size((int)Math.Ceiling(Math.Max(MinWidth, w)), (int)Math.Ceiling(h));
        }

        private float TextWidth(string? text) => Util.MeasureText(text, Util.ToFontFamily(null), Util.ToFontSize(fontSize) * 96F / 72F, DvFontStyle.Normal).Width;

        private static List<DvListItem> EnumItems<T>(Func<T, string>? text) where T : struct, Enum
            => [.. Enum.GetValues<T>().Select(x => new DvListItem { Text = text != null ? text(x) : x.ToString(), Tag = x })];

        private static DvListItem? Find<T>(List<DvListItem> items, T? value) where T : struct, Enum
            => value is { } v ? items.FirstOrDefault(x => x.Tag is T t && t.Equals(v)) : null;
        #endregion
    }
}
