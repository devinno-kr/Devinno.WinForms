using System.ComponentModel;
using System.Globalization;
using Devinno.WinForms.Utils;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 날짜·시간 선택: [제목 | 값]. 값 칸을 누르면 <see cref="Dialogs.DvDateTimePickerBox"/> 가 떠서 고른다(<see cref="Mode"/> 에 맞는 부분만).
    /// 값 칸 표시: 날짜 yyyy.MM.dd, 시각 HH:mm:ss.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Mode))]
    public class DvDateTimePicker : DvValueControl
    {
        #region Properties
        /// <summary>값(처음 = 만들 때의 시각, 초 단위). 코드로 넣는다. 바뀌면 <see cref="ValueChanged"/>.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DateTime Value
        {
            get => value;
            set
            {
                if (this.value == value) return;
                this.value = value;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>다루는 부분: 날짜+시각, 날짜만, 시각만. 표시와 다이얼로그가 따른다(값 자체는 그대로).</summary>
        [Category("Behavior"), Description("다루는 부분"), DefaultValue(DvDateTimeMode.DateTime)]
        public DvDateTimeMode Mode
        {
            get => mode;
            set { if (mode != value) { mode = value; Invalidate(); } }
        }
        #endregion

        #region Event
        /// <summary><see cref="Value"/> 가 바뀌었을 때.</summary>
        public event EventHandler? ValueChanged;
        #endregion

        #region Member Variables
        private DateTime value;
        private DvDateTimeMode mode = DvDateTimeMode.DateTime;
        #endregion

        #region Constructor
        /// <summary>DvDateTimePicker 를 만든다.</summary>
        public DvDateTimePicker()
        {
            var now = DateTime.Now;
            value = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, now.Kind);
        }
        #endregion

        #region Method
        private protected override string ValueText => mode switch
        {
            DvDateTimeMode.Date => value.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture),
            DvDateTimeMode.Time => value.ToString("HH:mm:ss", CultureInfo.InvariantCulture),   // ':' 는 문화권 구분자라 고정
            _ => value.ToString("yyyy.MM.dd HH:mm:ss", CultureInfo.InvariantCulture),
        };

        private protected override void OnBoxClick()
        {
            if (!Enabled || DesignMode) return;
            string title = Title ?? mode switch { DvDateTimeMode.Date => "날짜 선택", DvDateTimeMode.Time => "시간 선택", _ => "날짜·시간 선택" };
            if (InputDialogs.DateTimeBox.Show(title, value, mode) is { } v) Value = v;
        }
        #endregion
    }
}
