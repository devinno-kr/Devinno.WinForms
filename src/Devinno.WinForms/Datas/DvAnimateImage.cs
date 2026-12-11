using System.ComponentModel;
using Devinno.WinForms.Controls;

namespace Devinno.WinForms.Datas
{
    /// <summary><see cref="DvAnimate.OnImages"/> 의 항목 하나. 정지 이미지는 1프레임, GIF 는 모든 프레임이 된다.</summary>
    /// <remarks>실행 중에 바꿨으면 그 DvAnimate 의 Invalidate 를 부른다.</remarks>
    [TypeConverter(typeof(DesignerItemConverter))]
    public class DvAnimateImage
    {
        /// <summary>이미지(정지 이미지 또는 GIF). 비면 건너뛴다.</summary>
        [Description("이미지(정지 이미지 또는 GIF)"), DefaultValue(null)]
        public Image? Image { get; set; }

        /// <inheritdoc/>
        public override string ToString()
        {
            if (Image is null) return "(빈 항목)";
            try { return $"{Image.Width}×{Image.Height}"; }
            catch (ArgumentException) { return "(읽을 수 없음)"; }   // 해제된 이미지
        }
    }
}
