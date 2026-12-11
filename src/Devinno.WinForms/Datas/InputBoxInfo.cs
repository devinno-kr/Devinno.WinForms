namespace Devinno.WinForms.Datas
{
    /// <summary><see cref="Dialogs.DvInputBox.ShowInputBox{T}"/> 에서 이 속성(또는 필드)을 줄로 만들지 않는다.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class InputBoxIgnoreAttribute : Attribute { }

    /// <summary><see cref="Dialogs.DvInputBox.ShowInputBox{T}"/> 의 속성별 추가 설정. 속성 이름을 키로 넘긴다.</summary>
    public class InputBoxInfo
    {
        /// <summary>최솟값(숫자 속성). 속성 형식의 범위를 넘으면 그 끝으로 맞춘다.</summary>
        public decimal? Minimum { get; set; }
        /// <summary>최댓값(숫자 속성). 속성 형식의 범위를 넘으면 그 끝으로 맞춘다.</summary>
        public decimal? Maximum { get; set; }
        /// <summary>줄 제목. 비우면 속성 이름.</summary>
        public string? Title { get; set; }
        /// <summary>숫자 표시 서식(예: 0.0, N1).</summary>
        public string? Format { get; set; }
        /// <summary>bool 이 true 일 때 글자. 비우면 ON.</summary>
        public string? OnText { get; set; }
        /// <summary>bool 이 false 일 때 글자. 비우면 OFF.</summary>
        public string? OffText { get; set; }
        /// <summary>목록. 있으면 속성 형식과 관계없이 콤보로 고르고, 고른 항목의 Tag 를 값으로 넣는다.</summary>
        public List<DvListItem>? Items { get; set; }
    }
}
