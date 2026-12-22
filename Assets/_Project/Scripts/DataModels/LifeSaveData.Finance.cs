using System;
using System.Collections.Generic;

namespace NthLife.DataModels
{
    /// <summary>
    /// 돈 세션 상태예요 (<c>life.finance</c>, <c>FinanceSession</c>, Task 4b). 돈은 모두 <c>long</c>이에요 (결정 355).
    /// 컨트롤러가 들고 있는 당첨 카드·돈 칩 글자도 여기 담아요 (표 "컨트롤러 돈").
    /// </summary>
    [Serializable]
    public sealed class FinanceSaveData
    {
        /// <summary>돈 세션이 있는지 (첫 출근 전에는 없어요, S15).</summary>
        public bool has_finance;
        /// <summary>신문을 보고 있는지.</summary>
        public bool newspaper;
        /// <summary>올해 신문값을 냈는지.</summary>
        public bool newspaper_paid;
        /// <summary>가장 최근 적금 만기 금액.</summary>
        public long last_payout;
        /// <summary>대기 중인 소식 (<c>FinanceNews</c>, 큐 → 앞에서부터 배열, S15).</summary>
        public List<int> news = new List<int>();
        /// <summary>예금.</summary>
        public DepositSaveData deposit = new DepositSaveData();
        /// <summary>청년미래적금.</summary>
        public SavingSaveData saving = new SavingSaveData();
        /// <summary>복권.</summary>
        public LotterySaveData lottery = new LotterySaveData();
        /// <summary>주식 시장.</summary>
        public StockSaveData stock = new StockSaveData();
        /// <summary>생활비 대출 장부 (결정 534, 예전 세이브엔 없어요: 빚(balance)이 0이면 대출 없음).</summary>
        public LivingLoanSaveData living_loan = new LivingLoanSaveData();
        /// <summary>노후 생활비 단계 (게시판 77, 예전 세이브엔 없어요: 0이면 예전과 같은 100%).</summary>
        public int spending_level;
        /// <summary>자녀가 이미 도와줬는지 (게시판 77, 예전 세이브엔 없어요: 아직).</summary>
        public bool child_helped;
        /// <summary>당첨 카드가 보여 줄 상금 (<c>_lotteryPrize</c>).</summary>
        public long lottery_prize;
        /// <summary>다음 날 띄울 돈 칩 글자 (<c>_lotteryFloat</c>, 없으면 빈 글자).</summary>
        public string lottery_float = "";
    }

    /// <summary>예금 통장이에요 (<c>SavingsAccount</c>).</summary>
    [Serializable]
    public sealed class DepositSaveData
    {
        /// <summary>잔액.</summary>
        public long balance;
        /// <summary>쌓인 이자.</summary>
        public long accrued;
    }

    /// <summary>생활비 대출 장부예요 (<c>LivingLoan</c>, 결정 534). 빚(balance)이 0이면 대출이 없는 판이에요.</summary>
    [Serializable]
    public sealed class LivingLoanSaveData
    {
        /// <summary>남은 빚.</summary>
        public long balance;
        /// <summary>연 금리.</summary>
        public double rate;
        /// <summary>마감까지 남은 달 수.</summary>
        public int due_months;
        /// <summary>월 납입액.</summary>
        public long monthly;
        /// <summary>마감 달이 지났는데 빚이 남았는지.</summary>
        public bool defaulted;
    }

    /// <summary>청년미래적금이에요 (<c>YouthSaving</c>).</summary>
    [Serializable]
    public sealed class SavingSaveData
    {
        /// <summary>가입했는지.</summary>
        public bool joined;
        /// <summary>이미 썼는지.</summary>
        public bool used;
        /// <summary>월 납입액.</summary>
        public int monthly;
        /// <summary>납입한 달 수.</summary>
        public int months_paid;
        /// <summary>낸 합계.</summary>
        public long paid;
    }

    /// <summary>행운 복권 기록이에요 (<c>LotteryBox</c>).</summary>
    [Serializable]
    public sealed class LotterySaveData
    {
        /// <summary>이번 달에 산 수.</summary>
        public int bought_this_month;
        /// <summary>산 합계.</summary>
        public int bought_total;
        /// <summary>당첨금 합계.</summary>
        public long total_won;
    }

    /// <summary>
    /// 주식 시장 상태예요 (<c>StockMarket</c>). 기업 수와 달말 가격 칸 길이는 <see cref="LifeSaveSizes"/>예요.
    /// 달말 가격(<c>_closed</c>)은 이미 1차원이라 그대로 담아요 (S15).
    /// </summary>
    [Serializable]
    public sealed class StockSaveData
    {
        /// <summary>해 처음 가격 (<c>_start</c>).</summary>
        public long[] start = new long[LifeSaveSizes.Stocks];
        /// <summary>해 목표 가격 (<c>_target</c>).</summary>
        public long[] target = new long[LifeSaveSizes.Stocks];
        /// <summary>산 가격 합계 (<c>_cost</c>).</summary>
        public long[] cost = new long[LifeSaveSizes.Stocks];
        /// <summary>이번 달 움직임 (<c>_move</c>).</summary>
        public double[] move = new double[LifeSaveSizes.Stocks];
        /// <summary>가진 주 수 (<c>_shares</c>).</summary>
        public int[] shares = new int[LifeSaveSizes.Stocks];
        /// <summary>달말 가격 (<c>_closed</c>, 기업 × 13).</summary>
        public long[] closed = new long[LifeSaveSizes.StockClosed];
        /// <summary>폭락 뒤 회복이 남은 달 수.</summary>
        public int recovery_left;
        /// <summary>이번 해 몇 달째인지.</summary>
        public int month;
        /// <summary>폭락 해인지.</summary>
        public bool crash_year;
        /// <summary>소문 난 기업 번호.</summary>
        public int rumor_stock;
        /// <summary>소문이 오름인지.</summary>
        public bool rumor_up;
        /// <summary>소문이 도는 날.</summary>
        public int rumor_day;
        /// <summary>힌트가 있는지 (<c>Hint</c>).</summary>
        public bool has_hint;
        /// <summary>힌트의 업종 (<c>StockSector</c>).</summary>
        public int hint_sector;
        /// <summary>힌트가 오름인지.</summary>
        public bool hint_up;
        /// <summary>실현 이익.</summary>
        public long realized_gain;
    }

    /// <summary>
    /// 컨트롤러 하루 흐름 상태예요 (<c>life.day_flow</c>, Task 5a·5b). <c>_afterPopup</c>·<c>_afterTransfer</c>·
    /// 돈 메뉴 탭·걷는 그림은 저장하지 않아요 (S4·S12·S18).
    /// </summary>
    [Serializable]
    public sealed class DayFlowSaveData
    {
        /// <summary>배속 (<c>_speed</c>, S18).</summary>
        public int speed = 1;
        /// <summary>기간 종류 (<c>_spanKind</c>, <c>LeaveKind</c>).</summary>
        public int span_kind;
        /// <summary>기간이 끝난 뒤 동작 (<c>SpanEnd</c>: 0 없음, 1 휴학 안내, 2 졸업, 3 진로 고르기, 4 입사, S6).</summary>
        public int span_end;
        /// <summary>칸 쉬는 시간 (<c>_delay</c>, 초).</summary>
        public float delay;
        /// <summary>돌고 있는 칸 이름 (<c>_runningTitle</c>, 장소 칸은 빈 글자).</summary>
        public string running_title = "";
        /// <summary>결과 화면의 계열 (<c>_resultCategory</c>, 장소 칸은 빈 글자).</summary>
        public string result_category = "";
        /// <summary>칸 시작 때 게이지 값 (<c>PrototypePresenter._before</c>, S18).</summary>
        public int[] before = new int[LifeSaveSizes.Gauges];
        /// <summary>칸 시작 때 돈 (<c>_moneyBefore</c>).</summary>
        public long money_before;
        /// <summary>칸 시작 때까지 낸 돈 (<c>_paidBefore</c>).</summary>
        public long paid_before;
        /// <summary>
        /// 대출 카드로 멈춘 노후 묶음의 끝 나이 (<c>_bundleEnd</c>, 결정 544·C9). 0이면 새 묶음이고, 예전 세이브는 0이에요.
        /// </summary>
        public int bundle_end;
    }
}
