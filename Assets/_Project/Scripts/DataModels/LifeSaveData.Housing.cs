using System;
using System.Collections.Generic;

namespace NthLife.DataModels
{
    /// <summary>
    /// 주거 장부 상태예요 (<c>life.housing</c>, <c>HousingLedger</c>, 구현계획_주거 Task 5·H11). 돈은 <c>long</c>이에요 (결정 355).
    /// 장부는 돈 세션 안에 있어서 <c>has_housing</c>이 거짓이면 예전 세이브예요: 본가·3등급에 이사 물음을 이미 한 것으로 이어요.
    /// 쪽지 대기열(<c>notes</c>)은 앞에서부터 <c>HousingNote</c> 값을 담아요 (None은 없어요).
    /// </summary>
    [Serializable]
    public sealed class HousingSaveData
    {
        /// <summary>주거 장부가 저장되어 있는지 (예전 세이브는 거짓, H11).</summary>
        public bool has_housing;
        /// <summary>사는 곳 (<c>HomeStage</c> 값, 0 본가).</summary>
        public int stage;
        /// <summary>맡긴 보증금 (원).</summary>
        public long deposit;
        /// <summary>청년월세 지원이 남은 달 (처음은 24).</summary>
        public int subsidy_left = 24;
        /// <summary>본가에서 맞은 월말 수.</summary>
        public int parent_months;
        /// <summary>이사 물음을 이미 했는지.</summary>
        public bool move_asked;
        /// <summary>쌓인 쪽지 (<c>HousingNote</c> 값, 먼저 쌓은 차례).</summary>
        public List<int> notes = new List<int>();
        /// <summary>쪽지마다 쌓을 때의 신용 등급 (<c>notes</c>와 같은 차례, 모자라면 지금 등급으로 이어요).</summary>
        public List<int> note_grades = new List<int>();
        /// <summary>주택·전세 대출이 있는지.</summary>
        public bool has_loan;
        /// <summary>대출 잔액 (원).</summary>
        public long loan_balance;
        /// <summary>대출 연 금리 (0.05는 5%).</summary>
        public double loan_rate;
        /// <summary>대출 남은 상환 달 (0~360, 전세 대출은 0).</summary>
        public int loan_months_left;
        /// <summary>빌릴 때 정한 월 상환액 (원).</summary>
        public long loan_monthly;
        /// <summary>이자만 내는 대출 (전세 대출)인지.</summary>
        public bool loan_interest_only;
        /// <summary>지금 집값 (원). 처음은 5억이에요 (<c>HousingRules.HouseStartPrice</c>).</summary>
        public long house_price = 500_000_000;
        /// <summary>산 값 (원). 집이 없으면 0이에요.</summary>
        public long bought_price;
        /// <summary>배우자가 보탠 보증금 (원, 결정 470). 예전 세이브는 0이에요.</summary>
        public long spouse_deposit;
        /// <summary>산 가구 (<c>Furniture</c> 값, 산 차례, 결정 231). 예전 세이브는 비어 있어요.</summary>
        public List<int> interior = new List<int>();
    }

    /// <summary>신용 등급이에요 (<c>life.credit_grade</c>, <c>CreditGrade</c>). 처음 값은 3등급·연속 0이에요.</summary>
    [Serializable]
    public sealed class CreditSaveData
    {
        /// <summary>등급 (1~5, 1이 가장 좋아요).</summary>
        public int grade = 3;
        /// <summary>연속으로 제때 갚은 달 수 (0~11).</summary>
        public int streak;
    }
}
