using System.Collections.Generic;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 칸을 시작할 때 화면에 줄 정보예요 (SCR-03, POP-01).
    /// </summary>
    public sealed class SlotStart
    {
        /// <summary>입원 칸이면 true. 보기 없이 ConfirmHospital을 불러요.</summary>
        public bool IsHospital { get; set; }

        /// <summary>육아 칸이면 true. 보기 없이 ConfirmParenting을 불러요 (결정 472).</summary>
        public bool IsParenting { get; set; }

        /// <summary>뽑은 보기 3개 (못 고르는 것도 화면에 흐리게 보여 줌).</summary>
        public List<ChoiceData> Options { get; set; } = new List<ChoiceData>();

        /// <summary>고를 수 있는 보기 (돈이 모자라면 "집에서 쉬기"만).</summary>
        public List<ChoiceData> Affordable { get; set; } = new List<ChoiceData>();

        /// <summary>강제 휴식 보기를 더하는지.</summary>
        public bool ForcedRestAvailable { get; set; }
    }

    /// <summary>
    /// 한 칸의 기록이에요 (SCR-06 선택 기록).
    /// </summary>
    public sealed class SlotRecord
    {
        /// <summary>0부터 센 칸 번호.</summary>
        public int SlotIndex { get; set; }

        /// <summary>고른 보기 이름, "강제 휴식", "입원".</summary>
        public string Label { get; set; } = string.Empty;
    }
}
