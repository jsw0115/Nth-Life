using System;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 직장 화면(연말 결산 카드, 닫힌 버튼 이유, 정년 마무리 줄)에 보여 줄 값을 만들어요. 값을 읽기만 하고 바꾸지 않아요
    /// (직장 뼈대 설계 3-2·3-5·3-7, 구현 계획 Task 5). 문구는 모두 초안이에요.
    /// </summary>
    public sealed class WorkPresenter
    {
        private readonly SchoolLifeSession _session;
        private readonly WorkSession _work;

        /// <summary>세션들을 받아 만들어요.</summary>
        public WorkPresenter(SchoolLifeSession session, WorkSession work, PrototypeRulesData rules)
        {
            _session = session;
            _work = work;
            Rules = rules;
        }

        /// <summary>규칙.</summary>
        public PrototypeRulesData Rules { get; }

        /// <summary>
        /// 연말 결산 카드. 숫자는 Preview로 미리 계산해서 카드를 그려도 돈이 바뀌지 않아요.
        /// 상환 비율을 고르면 컨트롤러가 SetRepayPercent 뒤 카드를 다시 불러요 (구현 계획 W7).
        /// </summary>
        public YearEndScreenData YearEnd(Action<int> pickRepay, Action confirm)
        {
            YearEndReport report = _work.Preview();
            bool hasLoan = _work.Loan.Balance > 0;
            var data = new YearEndScreenData
            {
                Hud = new HudData { Time = "연말 결산", Tier = _session.WealthTier, Money = _session.Money },
                Title = $"{_session.Age}세 결산", RepayPercent = _work.RepayPercent, ShowRepay = hasLoan,
                PickRepay = pickRepay, Confirm = confirm,
            };
            data.Lines.Add(BonusLine(report));
            data.Lines.Add(PromotionLine(report));
            data.Lines.Add($"직장 학습 {UiText.GaugeName(_work.CareerAbility)} +{report.Learning}");
            if (hasLoan)
            {
                data.Lines.Add(LoanLine(report));
            }

            data.Lines.Add(MoneyLine(report));
            return data;
        }

        /// <summary>정년퇴직한 판의 SCR-06 머리글과 제목 ("정년퇴직!", "다솜테크 부장").</summary>
        public (string headline, string title) RetiredTitle() => ("정년퇴직!", $"{_work.CompanyName} {_work.RankName}");

        /// <summary>
        /// 마무리 화면에 넣을 한 줄 ("다솜테크 부장 · 근속 36년 · 모은 돈 1,234원 · 남은 학자금 0원").
        /// 조기 종료한 판의 마무리 화면에도 같은 줄을 써요.
        /// </summary>
        public string FinalLine()
        {
            return $"{_work.CompanyName} {_work.RankName} · 근속 {_work.TotalYears}년 · "
                + $"모은 돈 {UiText.Number(_session.Money)}원 · 남은 학자금 {UiText.Number(_work.Loan.Balance)}원";
        }

        /// <summary>
        /// 닫힌 버튼을 눌렀을 때 보여 줄 이유 (설계 3-2). [부업]은 개발자만, [취미]는 뼈대에서 모두 닫혀요.
        /// 열린 버튼은 null이에요.
        /// </summary>
        public string ClosedReason(Place place)
        {
            if (place == Place.Playground)
            {
                return "워라밸 포인트 3으로 열려요";
            }

            return place == Place.Academy && _work.Career == Career.Office ? "개발자만 할 수 있어요" : null;
        }

        private string BonusLine(YearEndReport report)
        {
            string bonus = report.Bonus > 0 ? $"{UiText.Number(report.Bonus)}원" : "없음";
            return $"성과급 {bonus} (실적 {_work.Performance})";
        }

        private string PromotionLine(YearEndReport report)
        {
            switch (report.Promotion)
            {
                case PromotionOutcome.Promoted: return $"승진! {_work.RankName} → {report.NewRank}";
                case PromotionOutcome.Missed: return "승진 누락 · 다음 해에 다시 심사해요";
                case PromotionOutcome.Top: return "승진 · 가장 높은 직급이에요";
                default: return $"승진 · 아직 심사 전이에요 ({_work.RankName} {_work.YearsInRank + 1}년째)";
            }
        }

        private static string LoanLine(YearEndReport report)
        {
            return $"학자금 이자 +{UiText.Number(report.Interest)}원 · 상환 {UiText.Number(report.Repaid)}원 · "
                + $"남은 빚 {UiText.Number(report.LoanLeft)}원";
        }

        private static string MoneyLine(YearEndReport report)
        {
            string line = $"한 해 월급 {UiText.Number(report.YearPay)}원 · 생활비 {UiText.Number(report.YearLiving)}원";
            return report.Retired ? line + $"\n정년퇴직이에요 · 퇴직금 +{UiText.Number(report.Severance)}원" : line;
        }
    }
}
