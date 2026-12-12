using System;

namespace NthLife.DataModels
{
    /// <summary>
    /// 가족 장부 상태예요 (<c>life.family</c>, <c>FamilyLedger</c>, 구현계획_가족 Task 4). 장부는 돈 세션 안에 있어서
    /// <c>has_family</c>가 거짓이면 예전 세이브예요: 대학의 연애 중 여부와 이별 횟수로 이어받아요 (결정 436).
    /// 한 칸 굴림의 쪽지는 장부가 쌓아 두지 않고 돌려주기만 해서 저장할 대기열이 없어요.
    /// </summary>
    [Serializable]
    public sealed class FamilySaveData
    {
        /// <summary>가족 장부가 저장되어 있는지 (예전 세이브는 거짓).</summary>
        public bool has_family;
        /// <summary>지금 관계 (<c>Relation</c> 값, 0 미혼).</summary>
        public int relation;
        /// <summary>지금 연애가 사내 연애인지.</summary>
        public bool office;
        /// <summary>지금까지 헤어진 횟수.</summary>
        public int breakups;
        /// <summary>배우자 직업 (<c>SpouseJob</c> 값, 0 없음).</summary>
        public int spouse;
        /// <summary>청혼 카드가 떠 있는지.</summary>
        public bool proposal_due;
        /// <summary>결혼 카드(신혼집 고르기)가 남았는지. 결혼했을 때만 참이에요 (예전 세이브는 거짓, 결정 476).</summary>
        public bool honeymoon_due;
    }
}
