using System.ComponentModel;
using System.Drawing;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;
using Devinno.WinForms.Datas;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 상태 값(<see cref="State"/>)에 맞는 <see cref="States"/> 항목의 색과 글자로 램프를 보여 준다. 누를 수 없고 포커스도 받지 않는다.
    /// 맞는 항목이 없으면 <see cref="OffColor"/> 로 꺼진 램프와 <see cref="Control.Text"/> 를 보여 준다.
    /// </summary>
    /// <remarks>실행 중에 목록이나 항목 값을 바꿨으면 Invalidate 를 부른다.</remarks>
    [ToolboxItem(true), DefaultEvent(nameof(StateChanged)), DefaultProperty(nameof(State))]
    public class DvStateLamp : DvControl
    {
        #region Properties
        /// <summary>지금 상태 값. 바뀌면 <see cref="StateChanged"/> 가 발생한다.</summary>
        [Category("Appearance"), Description("상태 값"), DefaultValue(0)]
        public int State
        {
            get => state;
            set
            {
                if (state == value) return;
                state = value;
                Invalidate();
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>상태별 램프(값·색·글자·켜짐). 같은 값이 여럿이면 앞의 것.</summary>
        [Category("Appearance"), Description("상태 목록"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvLampState> States
        {
            get => states;
            set { states = value ?? []; Invalidate(); }
        }

        /// <summary>맞는 항목이 없을 때 램프 색(색 문자열).</summary>
        [Category("Appearance"), Description("꺼짐 색(맞는 상태 없음)"), DefaultValue(DvLamp.OffDefault)]
        public string? OffColor
        {
            get => offColor;
            set { value = Util.Normalize(value); if (offColor != value) { offColor = value; Invalidate(); } }
        }

        /// <inheritdoc cref="DvLamp.LampSize"/>
        [Category("Appearance"), Description("램프 크기"), DefaultValue(20)]
        public int LampSize
        {
            get => lampSize;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
                if (lampSize != value) { lampSize = value; Invalidate(); }
            }
        }

        /// <inheritdoc cref="DvLamp.TextAlign"/>
        [Category("Appearance"), Description("정렬"), DefaultValue(ContentAlignment.MiddleLeft)]
        public ContentAlignment TextAlign
        {
            get => textAlign;
            set { if (textAlign != value) { textAlign = value; Invalidate(); } }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(100, 24);
        #endregion

        #region Event
        /// <summary><see cref="State"/> 가 바뀌면 발생한다(코드로 바꿔도).</summary>
        public event EventHandler? StateChanged;
        #endregion

        #region Member Variables
        private int state;
        private List<DvLampState> states = [];
        private string? offColor = DvLamp.OffDefault;
        private int lampSize = 20;
        private ContentAlignment textAlign = ContentAlignment.MiddleLeft;
        #endregion

        #region Constructor
        /// <summary>DvStateLamp 를 만든다.</summary>
        public DvStateLamp()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var item = states.Find(x => x.State == state);
            if (item is null) DvLamp.DrawLampText(this, canvas, Text, Util.ToColor(offColor), false, lampSize, textAlign);
            else
            {
                var c = Util.ToColor(item.Color);
                if (!item.On) c = c.WithAlpha((byte)(c.Alpha * 0.35F));   // 꺼진 톤: 바탕에 섞여 흐려진다(어느 테마든 켜진 것보다 약하게)
                DvLamp.DrawLampText(this, canvas, item.Text, c, item.On, lampSize, textAlign);
            }
        }
        #endregion
    }
}
