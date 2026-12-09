using System;
using System.Collections.Generic;
using System.Globalization;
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
                Hud = Hud("연말 결산"),
                Title = $"{_session.Age}세 결산", RepayPercent = _work.RepayPercent, ShowRepay = hasLoan,
                PickRepay = pickRepay, Confirm = confirm,
            };
            data.Lines.Add(BonusLine(report));
            data.Lines.AddRange(PromotionLines(report));
            data.Lines.AddRange(DeveloperLines(report));
            data.Lines.Add($"직장 학습 {UiText.GaugeName(_work.CareerAbility)} +{report.Learning}");
            if (hasLoan)
            {
                data.Lines.Add(LoanLine(report));
            }

            data.Lines.Add(MoneyLine(report));
            return data;
        }

        /// <summary>
        /// 결산 카드의 개발자 줄 ("기술 부채 30 (실적 −6) · 리팩토링 보너스 +2", "스택 카드 언어 2 · 프레임워크 1 ·
        /// 클라우드 0", 앱 수입이 있으면 "앱 수입 +1,800,000원"). 회사원은 빈 목록이에요. 문구는 제안이에요.
        /// </summary>
        public List<string> DeveloperLines(YearEndReport report)
        {
            var lines = new List<string>();
            if (_work.Career != Career.Developer)
            {
                return lines;
            }

            lines.Add($"기술 부채 {report.TechDebt} (실적 {UiText.Signed(report.DebtPenalty)}) · "
                + $"리팩토링 보너스 {UiText.Signed(_work.RefactorBonus)}");
            lines.Add("스택 카드 " + string.Join(" · ", StackParts()));
            if (report.AppIncome > 0)
            {
                lines.Add($"앱 수입 +{UiText.Number(report.AppIncome)}원");
            }

            return lines;
        }

        private IEnumerable<string> StackParts()
        {
            foreach (StackKind kind in Enum.GetValues(typeof(StackKind)))
            {
                yield return $"{UiText.StackName(kind)} {_work.StackCount(kind)}";
            }
        }

        /// <summary>
        /// 서버 증설 카드 (4단계 개발자, 결산 직후 한 번). 증설하면 서버 장애가 해마다 2번에서 1번으로 줄고,
        /// 되돌릴 수 없어요 (Q2 A, 인생 초안 3-7, 결정 138). 문구는 제안이에요.
        /// </summary>
        public WorkCardData ServerOffer(Action expand, Action keep)
        {
            return new WorkCardData
            {
                Title = "서버 증설",
                Message = $"서버 장애 해마다 {WorkRules.OutagePerYear}번 → {WorkRules.OutageExpanded}번\n"
                    + "한 번 고르면 되돌릴 수 없어요",
                Buttons = new List<CardButton>
                {
                    WorkEventPresenter.Button("증설하기", expand),
                    WorkEventPresenter.Button("그대로 두기", keep),
                },
            };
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
        /// 닫힌 버튼을 눌렀을 때 보여 줄 이유 (설계 3-2). [부업]은 개발자만 해요. [취미]는 늘 워라밸 카드를 열어서
        /// 닫히지 않아요 (구현계획_직장말풍선 E4). 열린 버튼은 null이에요.
        /// </summary>
        public string ClosedReason(Place place)
        {
            return place == Place.Academy && _work.Career == Career.Office ? "개발자만 할 수 있어요" : null;
        }

        /// <summary>승진 시험 안내 카드 ("대리 → 과장 승진 시험이에요", 10문항 · 시간 제한 없음). 결정 263·344.</summary>
        public WorkCardData ExamIntro(Action start)
        {
            return new WorkCardData
            {
                Title = "승진 시험",
                Message = $"{_work.RankName} → {NextRank()} 승진 시험이에요\n"
                    + $"{WorkRules.ExamQuestions}문항 · 시간 제한 없음",
                Buttons = new List<CardButton> { WorkEventPresenter.Button("시험 보기", start) },
            };
        }

        /// <summary>승진 시험 문항 하나 (머리 글자 "승진 시험 2/10"). JobPresenter.Quiz와 같은 모양이에요.</summary>
        public QuizScreenData ExamQuiz(InterviewSession run, Action<int> answer)
        {
            const string title = "승진 시험";
            QuizItem item = run.Current;
            JobPresenter.SplitCode(item.Text, out string question, out string code);
            return new QuizScreenData
            {
                Hud = Hud(title),
                Header = $"{title} {run.Index + 1}/{run.Items.Count}", Question = question, Code = code,
                Options = new List<string>(item.Options), Notice = AdmissionPresenter.FairPlayNotice, Answer = answer,
            };
        }

        /// <summary>시험을 마친 카드. 승진은 연말 결산에서 정해져요.</summary>
        public WorkCardData ExamResult(int score, Action next)
        {
            return new WorkCardData
            {
                Title = $"승진 시험 {score}점",
                Message = "승진은 연말 결산에서 정해져요",
                Buttons = new List<CardButton> { WorkEventPresenter.Button("결산 보기", next) },
            };
        }

        /// <summary>개발자 트랙 고르기 카드 (인생 초안 3-1, 결정 23·31·125).</summary>
        public WorkCardData TrackChoice(Action<WorkTrack> pick)
        {
            return new WorkCardData
            {
                Title = "트랙 선택",
                Message = "앞으로 갈 길을 골라요",
                Buttons = new List<CardButton>
                {
                    WorkEventPresenter.Button("기술 트랙 (테크리드 → CTO)", () => pick(WorkTrack.Tech)),
                    WorkEventPresenter.Button("관리 트랙 (팀장 → 본부장 → 대표)", () => pick(WorkTrack.Management)),
                },
            };
        }

        /// <summary>승진에서 누락한 해의 동기 단톡방 카드. 말은 정해진 제안 문구예요 (무작위 없음).</summary>
        public WorkCardData GroupChat(Action close)
        {
            return new WorkCardData
            {
                Title = "동기 단톡방",
                Message = $"김동기: 나 {NextRank()} 됐다!!\n이동기: 와 축하해~ 다음은 너야\n"
                    + $"독기가 생겼어요 · 다음 심사까지 실적 +{WorkRules.GritPercent}%",
                Buttons = new List<CardButton> { WorkEventPresenter.Button("확인", close) },
            };
        }

        // 직장 단계의 칩 줄이에요. 형편 칩 자리에는 이동 수단이 보여요 (마을 화면과 같아요, 결정 407).
        private HudData Hud(string time)
        {
            return new HudData
            {
                Time = time, Tier = _session.WealthTier, TierText = UiText.CommuteName(_work.Commute),
                Money = _session.Money,
            };
        }

        // 지금 트랙에서 한 단계 위 직급 이름이에요 (가장 높으면 그 직급 그대로).
        private string NextRank() => WorkRules.RankName(_work.Career, _work.Track, _work.Level + 1);

        private string BonusLine(YearEndReport report)
        {
            string bonus = report.Bonus > 0 ? $"{UiText.Number(report.Bonus)}원" : "없음";
            // 독기가 켜진 해는 점수와 성과급에 올려 쓴 실적이 들어가서, 그 값을 같이 보여요 (결정 361).
            string grit = report.Grit ? $" → {WorkRules.WithGrit(_work.Performance)} · 독기" : string.Empty;
            return $"성과급 {bonus} (실적 {_work.Performance}{grit})";
        }

        /// <summary>
        /// 결산 카드의 승진 줄이에요. 심사한 해(점수가 있는 해)는 끝에 " (승진 점수 72.0)"이 붙고, 이동 수단이 바뀌는
        /// 승진이면 "이제 지하철로 출근해요" 줄이 이어져요 (결정 362).
        /// </summary>
        public List<string> PromotionLines(YearEndReport report)
        {
            var lines = new List<string> { WithScore(PromotionLine(report), report.Score) };
            Commute next = WorkRules.CommuteOf(_work.Level + 1);
            if (report.Promotion == PromotionOutcome.Promoted && next != _work.Commute)
            {
                lines.Add($"이제 {UiText.CommuteName(next)}로 출근해요");
            }

            return lines;
        }

        // 점수가 있으면 줄 끝에 " (승진 점수 72.0)"을 붙여요. 줄이 이미 ")"로 끝나면 그 괄호 안에 " · 승진 점수 72.0"을 넣어요.
        private static string WithScore(string line, double score)
        {
            if (score <= 0)
            {
                return line;
            }

            string text = $"승진 점수 {score.ToString("F1", CultureInfo.InvariantCulture)}";
            return line.EndsWith(")", StringComparison.Ordinal)
                ? $"{line.Substring(0, line.Length - 1)} · {text})"
                : $"{line} ({text})";
        }

        private string PromotionLine(YearEndReport report)
        {
            switch (report.Promotion)
            {
                case PromotionOutcome.Promoted:
                    return $"{(report.Special ? "특급승진!" : "승진!")} {_work.RankName} → {report.NewRank}";
                case PromotionOutcome.Missed:
                    // 정년 해는 다음 심사가 없어서 독기를 약속하지 않아요.
                    return report.Retired ? "승진 누락" : $"승진 누락 · 독기! 다음 심사까지 실적 +{WorkRules.GritPercent}%";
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
