using System.ComponentModel;
using System.Drawing.Imaging;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 애니메이션: <see cref="OnOff"/> 가 켜져 있는 동안 <see cref="OnImages"/> 의 프레임을 차례로 보여 준다.
    /// 항목마다 프레임을 이어 붙인다(정지 이미지 = 1프레임, GIF = 모든 프레임). GIF 프레임은 GIF 의 지연, 정지 이미지는 <see cref="Interval"/> 만큼 보인다.
    /// 꺼져 있으면 <see cref="OffImage"/>(없으면 첫 프레임). 그림은 비율을 유지해 가운데에 맞춘다.
    /// </summary>
    [ToolboxItem(true), DefaultEvent(nameof(OnOffChanged)), DefaultProperty(nameof(OnImages))]
    public class DvAnimate : DvControl
    {
        #region Properties
        /// <summary>켜져 있을 때 돌릴 이미지 목록. 코드로 바꿨으면 <see cref="Control.Invalidate()"/> 를 부른다.</summary>
        [Category("Appearance"), Description("켜져 있을 때 돌릴 이미지(정지 이미지·GIF)"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<DvAnimateImage> OnImages
        {
            get => onImages;
            set { onImages = value ?? []; Invalidate(); }
        }

        /// <summary>꺼져 있을 때 보일 이미지. 비면 <see cref="OnImages"/> 의 첫 프레임.</summary>
        [Category("Appearance"), Description("꺼져 있을 때 보일 이미지(비면 첫 프레임)"), DefaultValue(null)]
        public Image? OffImage
        {
            get => offImage;
            set { if (offImage != value) { offImage = value; Invalidate(); } }
        }

        /// <summary>켜면 첫 프레임부터 돌린다. 바뀌면 <see cref="OnOffChanged"/> 가 발생한다.</summary>
        [Category("Behavior"), Description("켜기/끄기"), DefaultValue(false)]
        public bool OnOff
        {
            get => onOff;
            set
            {
                if (onOff == value) return;
                onOff = value;
                if (onOff)
                {
                    index = 0;
                    var fs = OnFrames();
                    timer.Interval = Math.Max(1, fs.Count > 0 ? fs[0].Delay : interval);
                    timer.Start();
                }
                else timer.Stop();
                Invalidate();
                OnOffChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>정지 이미지 한 장이 보이는 시간(ms). GIF 프레임은 GIF 의 지연을 쓴다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">1 보다 작을 때.</exception>
        [Category("Behavior"), Description("정지 이미지 한 장이 보이는 시간(ms)"), DefaultValue(100)]
        public int Interval
        {
            get => interval;
            set { ArgumentOutOfRangeException.ThrowIfLessThan(value, 1); interval = value; }
        }

        /// <inheritdoc/>
        protected override Size DefaultSize => new(100, 100);
        #endregion

        #region Event
        /// <summary><see cref="OnOff"/> 가 바뀌었을 때.</summary>
        public event EventHandler? OnOffChanged;
        #endregion

        #region Member Variables
        private const int GifDefaultDelay = 100;   // 지연 10ms 이하인 GIF 프레임(브라우저 관례)
        private readonly System.Windows.Forms.Timer timer;
        private List<DvAnimateImage> onImages = [];
        private Image? offImage;
        private bool onOff;
        private int interval = 100, index;
        // 프레임 캐시: 뽑을 때의 이미지 참조·interval 과 다르면 다시 뽑는다
        private readonly List<(SKImage Image, int Delay)> onFrames = [];
        private Image?[] onKey = [];
        private int onKeyInterval;
        private SKImage? offFrame;
        private Image? offKey;
        #endregion

        #region Constructor
        /// <summary>DvAnimate 를 만든다.</summary>
        public DvAnimate()
        {
            SetStyle(ControlStyles.Selectable, false);
            timer = OwnerTimer.Create(this, static a => a.Advance());
        }
        #endregion

        #region Override
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            var fs = OnFrames();
            var img = onOff ? (fs.Count > 0 ? fs[index].Image : null) : OffFrame() ?? (fs.Count > 0 ? fs[0].Image : null);
            if (img != null)
            {
                float k = Math.Min(Width / (float)img.Width, Height / (float)img.Height);
                float w = img.Width * k, h = img.Height * k;
                canvas.DrawImage(img, SKRect.Create((Width - w) / 2, (Height - h) / 2, w, h), new SKSamplingOptions(SKFilterMode.Linear));
            }
            else if (DesignMode)   // 디자이너에서 찾을 수 있게
            {
                using var p = new SKPaint { Color = Util.ToColor("border"), Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
                canvas.DrawRect(0.5F, 0.5F, Width - 1, Height - 1, p);
            }
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Stop();
                timer.Dispose();
                foreach (var f in onFrames) f.Image.Dispose();
                onFrames.Clear();
                offFrame?.Dispose(); offFrame = null;
            }
            base.Dispose(disposing);
        }
        #endregion

        #region Method
        // 켜졌을 때 프레임. 목록의 이미지가 바뀌었으면 다시 뽑는다.
        private List<(SKImage Image, int Delay)> OnFrames()
        {
            var key = onImages.Select(it => it?.Image).ToArray();
            if (onKeyInterval != interval || !key.SequenceEqual(onKey))
            {
                foreach (var f in onFrames) f.Image.Dispose();
                onFrames.Clear();
                foreach (var img in key) if (img != null) Extract(img, interval, onFrames);
                onKey = key; onKeyInterval = interval;
                if (index >= onFrames.Count) index = 0;
                if (onFrames.Count > 0) timer.Interval = Math.Max(1, onFrames[index].Delay);   // 바뀐 지연을 바로 쓴다
            }
            return onFrames;
        }

        private SKImage? OffFrame()
        {
            if (offKey != offImage)
            {
                offFrame?.Dispose();
                try { offFrame = offImage is null ? null : ToSKImage(offImage); }
                catch (Exception e) when (IsBadImage(e)) { offFrame = null; }
                offKey = offImage;
            }
            return offFrame;
        }

        // 다음 프레임. 간격은 새 프레임의 지연.
        private void Advance()
        {
            var fs = OnFrames();
            if (fs.Count <= 1) return;
            index = (index + 1) % fs.Count;
            timer.Interval = Math.Max(1, fs[index].Delay);
            Invalidate();
        }

        // 정지 이미지는 1프레임(interval), GIF 는 모든 프레임(GIF 지연, 단위 10ms). 읽을 수 없는 이미지(해제됨·스트림 닫힘·크기 0)는 건너뛴다.
        private static void Extract(Image img, int interval, List<(SKImage, int)> into)
        {
            var got = new List<(SKImage, int)>();
            try
            {
                if (!ImageAnimator.CanAnimate(img)) got.Add((ToSKImage(img), interval));
                else
                {
                    var dim = FrameDimension.Time;
                    int n = img.GetFrameCount(dim);
                    byte[]? delays = Array.Exists(img.PropertyIdList, id => id == 0x5100) ? img.GetPropertyItem(0x5100)?.Value : null;
                    for (int i = 0; i < n; i++)
                    {
                        img.SelectActiveFrame(dim, i);
                        int d = delays != null && delays.Length >= (i + 1) * 4 ? BitConverter.ToInt32(delays, i * 4) * 10 : 0;
                        got.Add((ToSKImage(img), d <= 10 ? GifDefaultDelay : d));
                    }
                    img.SelectActiveFrame(dim, 0);
                }
                into.AddRange(got);
            }
            catch (Exception e) when (IsBadImage(e)) { foreach (var f in got) f.Item1.Dispose(); }
        }

        // GDI+ 가 못 읽는 이미지에서 내는 예외(잘못된 이미지는 OutOfMemoryException 으로 온다)
        internal static bool IsBadImage(Exception e) => e is ArgumentException or System.Runtime.InteropServices.ExternalException or OutOfMemoryException;

        // 지금 프레임을 그대로 복사(premultiplied BGRA)
        internal static SKImage ToSKImage(Image img)
        {
            int w = img.Width, h = img.Height;
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp)) g.DrawImage(img, 0, 0, w, h);
            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try { return SKImage.FromPixelCopy(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul), data.Scan0, data.Stride); }
            finally { bmp.UnlockBits(data); }
        }
        #endregion
    }
}
