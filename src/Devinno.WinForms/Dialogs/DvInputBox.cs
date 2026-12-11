using System.ComponentModel;
using System.Drawing;
using System.Numerics;
using System.Reflection;
using Devinno.WinForms.Controls;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Dialogs
{
    /// <summary>
    /// 입력 다이얼로그. 값 하나(문자열·숫자·bool)를 받거나, 클래스의 공개 속성마다 한 줄씩 만들어 한 번에 받는다(<see cref="ShowInputBox{T}"/>).
    /// 줄 편집기: 문자열 = <see cref="DvValueInputText"/>, 숫자 11종 = 숫자 입력, bool = <see cref="DvSegment"/>(OFF | ON), enum·목록 = <see cref="DvComboBox"/>.
    /// 열 수(<c>columnCount</c>, 기본 1)와 창 크기(<c>size</c>, 96 DPI 안쪽 크기)는 Show 인자로 받는다. 크기를 안 주면 <see cref="DvDialog.DialogSize"/>, 그것도 없으면 줄 수·열 수로 정한다.
    /// 확인 = 입력값, 취소·Esc·창 닫기 = null. Enter = 확인(편집 중인 숫자도 반영한다).
    /// 모양 속성(정렬·글자 크기·줄 높이·너비·버튼 글자)은 다음 Show 부터 쓴다.
    /// </summary>
    [DesignerCategory("Code")]
    public class DvInputBox : DvDialog
    {
        #region Properties
        /// <summary>줄 제목 가로 정렬.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public HorizontalAlignment TitleAlign { get; set; } = HorizontalAlignment.Left;

        /// <summary>값 가로 정렬(문자·숫자 칸. 콤보·ON/OFF 는 그대로).</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public HorizontalAlignment ValueAlign { get; set; } = HorizontalAlignment.Center;

        /// <summary>줄 글자 크기(제목·편집기, <see cref="DvControl.FontSize"/> 와 같은 형식: md, 12pt, 12px …). 버튼 글자는 그대로.</summary>
        /// <exception cref="ArgumentException">형식이 맞지 않거나 0 이하일 때.</exception>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string FontSize { get => fontSize; set => fontSize = CheckFontSize(value) ?? "md"; }

        /// <summary>줄 제목 글자 크기. 비우면 <see cref="FontSize"/>.</summary>
        /// <exception cref="ArgumentException">형식이 맞지 않거나 0 이하일 때.</exception>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string? TitleFontSize { get => titleFontSize; set => titleFontSize = CheckFontSize(value); }

        /// <summary>줄 높이(px, 96 DPI). 자동 창 크기에도 쓴다. 창이 작으면 줄이 이보다 낮아진다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하일 때.</exception>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float RowHeight { get => rowHeight; set { ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value); rowHeight = value; } }

        /// <summary>줄 제목 칸 너비(px, 96 DPI). 비우면 제목 중 가장 긴 글자 너비 + 20.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float? TitleWidth { get => titleWidth; set { if (value is { } v) ArgumentOutOfRangeException.ThrowIfNegative(v); titleWidth = value; } }

        /// <summary>값 칸 너비(px, 96 DPI). 자동 창 크기를 정할 때만 쓴다(값 칸은 남은 너비를 다 쓴다).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 보다 작을 때.</exception>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float ValueWidth { get => valueWidth; set { ArgumentOutOfRangeException.ThrowIfNegative(value); valueWidth = value; } }

        /// <summary>확인 버튼 글자.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string? OkText { get => ok.Text; set => ok.Text = value; }

        /// <summary>취소 버튼 글자.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string? CancelText { get => cancel.Text; set => cancel.Text = value; }
        #endregion

        #region Member Variables
        private const float ButtonHeight = 40, Gap = 6, SingleWidth = 320, MinWidth = 240;   // 96 DPI 기준 px
        private string fontSize = "md";
        private string? titleFontSize;
        private float rowHeight = 40, valueWidth = 150, titleW;   // titleW = 이번 Show 의 제목 칸 너비(96 DPI)
        private float? titleWidth;
        private static readonly Type[] NumberTypes = [typeof(sbyte), typeof(byte), typeof(short), typeof(ushort), typeof(int), typeof(uint),
                                                      typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal)];
        private readonly DialogButton ok, cancel;
        private readonly List<Row> rows = [];
        private int columns = 1;

        private sealed record Row(DvLabel? Label, Control Editor, Func<object?> Get, PropertyInfo? Prop = null);
        private sealed class NumberEditor<T> : DvValueInputNumber<T> where T : struct, INumber<T>, IMinMaxValue<T> { }
        #endregion

        #region Constructor
        /// <summary>다이얼로그를 만든다. 한 번 만들어 여러 번 띄워도 된다.</summary>
        public DvInputBox()
        {
            TitleIcon = "fa-pen-to-square";
            // 숫자 칸은 Enter·포커스 이탈 때 반영되므로, 확인 전에 포커스를 빼서 편집 중인 값을 반영한다
            ok = new(() => { ActiveControl = null; DialogResult = DialogResult.OK; }) { Text = "확인" };
            cancel = new(() => DialogResult = DialogResult.Cancel) { Text = "취소" };
        }
        #endregion

        #region Method
        /// <summary>문자열을 받는다.</summary>
        /// <param name="title">제목</param>
        /// <param name="value">처음 값</param>
        /// <param name="size">창 안쪽 크기(96 DPI). 비우면 기본.</param>
        /// <returns>입력값. 취소하면 null.</returns>
        public string? ShowString(string title, string? value = null, Size? size = null)
        {
            var e = TextRow(value);
            return ShowSingle(title, e, size) ? (string?)e.Get() : null;
        }

        /// <summary>숫자를 받는다. 범위 밖 입력은 받지 않는다.</summary>
        /// <returns>입력값. 취소하면 null.</returns>
        public T? ShowNumber<T>(string title, T? value = null, T? min = null, T? max = null, Size? size = null) where T : struct, INumber<T>, IMinMaxValue<T>
        {
            var c = new NumberEditor<T> { Minimum = min, Maximum = max };
            if (value is { } v) c.Value = v;
            return ShowSingle(title, new(null, c, () => c.Value), size) ? c.Value : null;
        }

        /// <summary>bool 을 받는다(OFF | ON 둘 중 하나).</summary>
        /// <returns>입력값. 취소하면 null.</returns>
        public bool? ShowBool(string title, bool value = false, string onText = "ON", string offText = "OFF", Size? size = null)
        {
            var e = BoolRow(value, onText, offText);
            return ShowSingle(title, e, size) ? (bool?)e.Get() : null;
        }

        /// <summary>
        /// <typeparamref name="T"/> 의 공개 속성(읽기·공개 쓰기, 숫자 11종·string·bool·enum, 또는 <see cref="InputBoxInfo.Items"/> 가 있는 것)마다 한 줄씩 만들어 받는다.
        /// <see cref="InputBoxIgnoreAttribute"/> 가 붙은 속성은 뺀다. 결과는 새 <typeparamref name="T"/> 에 줄 값을 넣은 것(줄이 없는 속성은 기본값).
        /// </summary>
        /// <param name="title">제목</param>
        /// <param name="value">처음 값. 비우면 각 줄의 기본값.</param>
        /// <param name="infos">속성 이름별 추가 설정</param>
        /// <param name="columnCount">열 수(1 이상)</param>
        /// <param name="size">창 안쪽 크기(96 DPI). 비우면 줄 수·열 수로 정한다.</param>
        /// <returns>입력값을 넣은 새 인스턴스. 취소하면 null.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="columnCount"/> 가 1 보다 작을 때.</exception>
        /// <exception cref="ArgumentException"><see cref="InputBoxInfo.Items"/> 의 Tag 가 속성 형식에 맞지 않을 때(확인 시).</exception>
        public T? ShowInputBox<T>(string title, T? value = null, Dictionary<string, InputBoxInfo>? infos = null, int columnCount = 1, Size? size = null) where T : class, new()
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(columnCount, 1);
            var list = new List<Row>();
            foreach (var p in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                InputBoxInfo? info = null;
                infos?.TryGetValue(p.Name, out info);
                if (!p.CanRead || p.SetMethod?.IsPublic != true || p.GetIndexParameters().Length > 0 || p.IsDefined(typeof(InputBoxIgnoreAttribute))) continue;
                if (Editor(p.PropertyType, value != null ? p.GetValue(value) : null, info) is not { } e) continue;
                list.Add(e with { Label = new DvLabel { Text = info?.Title ?? p.Name }, Prop = p });
            }
            Prepare(title, columnCount, list);
            int r = RowCount();
            var auto = new Size((int)Math.Ceiling(Math.Max(MinWidth, 20 + (titleW + Gap + ValueWidth) * columnCount + Gap * (columnCount - 1))),
                                (int)Math.Ceiling(20 + RowHeight * r + Gap * (r - 1) + Gap * 2 + ButtonHeight));
            if (ShowCentered(auto, size) != DialogResult.OK) return null;

            var ret = new T();
            foreach (var row in rows)
            {
                var v = row.Get();
                if (v == null && row.Prop!.PropertyType.IsValueType) continue;   // 콤보에서 아무것도 안 골랐으면 기본값 그대로
                row.Prop!.SetValue(ret, v);
            }
            return ret;
        }

        private protected override void LayoutContent(SKRect area)
        {
            float s = DpiScale, g = Gap * s, bh = ButtonHeight * s, tw = titleW * s;
            float top = area.Bottom - bh;
            for (int i = 0; i < 2; i++)
            {
                var (x, w) = Cell(area.Left, area.Width, 2, i, 1, g);
                Buttons[i].Bounds = SKRect.Create(x, top, w, bh);   // 확인, 취소
            }
            var content = new SKRect(area.Left, area.Top, area.Right, top - g * 2);
            int n = RowCount();
            float rh = Math.Max(1, Math.Min(RowHeight * s, (content.Height - g * (n - 1)) / n));   // 크기를 키우면 위에서부터, 줄이면 줄 높이를 줄인다
            for (int i = 0; i < rows.Count; i++)
            {
                var (x, w) = Cell(content.Left, content.Width, columns, i % columns, 1, g);
                float y = content.Top + i / columns * (rh + g);
                var row = rows[i];
                if (row.Label == null) { row.Editor.Bounds = Rectangle.Round(new RectangleF(x, y, w, rh)); continue; }
                row.Label.Bounds = Rectangle.Round(new RectangleF(x, y, Math.Min(tw, w), rh));
                row.Editor.Bounds = Rectangle.Round(new RectangleF(x + tw + g, y, Math.Max(1, w - tw - g), rh));
            }
        }

        private protected override void OnEnterKey() => ok.Click();

        private bool ShowSingle(string title, Row row, Size? size)
        {
            Prepare(title, 1, [row]);
            var auto = new Size((int)SingleWidth, (int)Math.Ceiling(20 + RowHeight + Gap * 2 + ButtonHeight));
            return ShowCentered(auto, size) == DialogResult.OK;
        }

        // 이전 줄을 치우고 새 줄을 담는다
        private void Prepare(string title, int columnCount, List<Row> list)
        {
            foreach (var r in rows) { r.Label?.Dispose(); r.Editor.Dispose(); }
            rows.Clear();
            rows.AddRange(list);
            Text = title ?? "";
            columns = columnCount;
            Buttons.Clear();
            Buttons.AddRange([ok, cancel]);
            var align = TitleAlign switch { HorizontalAlignment.Center => ContentAlignment.MiddleCenter, HorizontalAlignment.Right => ContentAlignment.MiddleRight, _ => ContentAlignment.MiddleLeft };
            var titleFont = titleFontSize ?? fontSize;
            titleW = TitleWidth ?? rows.Select(r => r.Label == null ? 0 : Util.MeasureText(r.Label.Text, Util.ToFontFamily(null), Util.ToFontSize(titleFont) * 96F / 72F).Width + 20).DefaultIfEmpty().Max();
            foreach (var r in rows)
            {
                if (r.Label != null) { r.Label.TextAlign = align; r.Label.FontSize = titleFont; Controls.Add(r.Label); }
                if (r.Editor is DvControl dc) dc.FontSize = fontSize;
                if (r.Editor is DvValueControl vc) vc.ValueAlign = ValueAlign;
                Controls.Add(r.Editor);
            }
        }

        private int RowCount() => Math.Max(1, (rows.Count + columns - 1) / columns);

        // 형식에 맞는 편집기. 받을 수 없는 형식이면 null
        private static Row? Editor(Type t, object? value, InputBoxInfo? info)
        {
            if (info?.Items is { Count: > 0 } items) return ComboRow(items, value);
            if (t == typeof(string)) return TextRow(value as string);
            if (t == typeof(bool)) return BoolRow(value is true, info?.OnText ?? "ON", info?.OffText ?? "OFF");
            if (t.IsEnum) return ComboRow([.. Enum.GetValues(t).Cast<object>().Select(x => new DvListItem { Text = x.ToString(), Tag = x })], value);
            if (Array.IndexOf(NumberTypes, t) >= 0)
                return (Row)typeof(DvInputBox).GetMethod(nameof(NumberRow), BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(t)
                                              .Invoke(null, [value, info?.Minimum, info?.Maximum, info?.Format])!;
            return null;
        }

        private static Row TextRow(string? value)
        {
            var c = new DvValueInputText { Value = value };
            return new(null, c, () => c.Value);
        }

        private static Row BoolRow(bool value, string onText, string offText)
        {
            var c = new DvSegment();
            c.Items.AddRange([new DvSegmentItem { Text = offText }, new DvSegmentItem { Text = onText }]);
            c.SelectedIndex = value ? 1 : 0;
            return new(null, c, () => c.SelectedIndex == 1);
        }

        private static Row ComboRow(List<DvListItem> items, object? value)
        {
            var c = new DvComboBox();
            c.Items.AddRange(items);
            c.SelectedIndex = items.FindIndex(x => Equals(x.Tag, value));
            return new(null, c, () => c.SelectedItem?.Tag);
        }

        // 범위는 형식의 끝으로 맞춘다(예: byte 에 -1 → 0)
        private static Row NumberRow<T>(object? value, decimal? min, decimal? max, string? format) where T : struct, INumber<T>, IMinMaxValue<T>
        {
            var c = new NumberEditor<T>
            {
                Minimum = min is { } lo ? T.CreateSaturating(lo) : null,
                Maximum = max is { } hi ? T.CreateSaturating(hi) : null,
                Format = format,
            };
            if (value is T v) c.Value = v;
            return new(null, c, () => c.Value);
        }
        #endregion
    }
}
