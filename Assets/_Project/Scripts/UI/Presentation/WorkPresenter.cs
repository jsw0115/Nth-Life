using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
        // 업무함 카드에 한 번에 보이는 일의 수예요. 버튼 여덟 개에 안내 네 줄이면 화면을 넘어서 하나 줄였어요 (InboxCardFits).
        private const int MaxInboxButtons = 6;

        private readonly SchoolLifeSession _session;
        private readonly WorkSession _work;
        private FinanceSession _finance;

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
        /// 돈 세션을 이어요. 있으면 연말 결산 카드에 투자·예금·적금 줄이 더해져요 (구현계획_돈메뉴 M18). null이면 줄이 없어요.
        /// </summary>
        public void SetFinance(FinanceSession finance) => _finance = finance;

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
                // 지난 한 해의 결산이에요. 칸 수로 센 나이는 이미 다음 해라 1을 빼요 (게시판 53).
                Title = $"{_session.Age - 1}세 결산", RepayPercent = _work.RepayPercent, ShowRepay = hasLoan,
                PickRepay = pickRepay, Confirm = confirm, Highlights = Highlights(report), Note = Note(report),
            };
            data.Lines.Add(BonusLine(report));
            data.Lines.AddRange(PromotionLines(report));
            data.Lines.AddRange(DeveloperLines(report));
            data.Lines.Add($"직장 학습 {UiText.GaugeName(_work.CareerAbility)} +{report.Learning}");
            if (hasLoan)
            {
                data.Lines.Add(LoanLine(report));
            }

            data.Lines.AddRange(InvestLines());
            data.Lines.Add(MoneyLine(report));
            AddHouseLine(data.Lines);
            AddHobbyLine(data.Lines);
            return data;
        }

        // [자세히] 아래에 적는 법이에요: 성과급 기준과 기술 부채 줄이는 법 (게시판 53).
        private string Note(YearEndReport report)
        {
            string note = $"성과급은 실적 {WorkRules.BonusFloor} 넘으면 받아요";
            return _work.Career == Career.Developer && report.TechDebt > 0
                ? $"{note}\n기술 부채는 리팩토링 한 칸이면 −{WorkRules.RefactorDebt}" : note;
        }

        // 크게 보여 줄 줄: 승진, 성과급, 번 돈. 회사를 나가는 해는 그 말도 크게 보여요 (게시판 53).
        private List<string> Highlights(YearEndReport report)
        {
            string bonus = report.Bonus > 0
                ? $"성과급 {UiText.Number(report.Bonus)}원" : $"성과급 없음 (실적 {WorkRules.BonusFloor} 넘으면 받아요)";
            var lines = new List<string>
            {
                PromotionLines(report)[0], bonus, $"한 해 월급 {UiText.Number(report.YearPay)}원",
            };
            if (report.Retired || report.Resigned)
            {
                string money = MoneyLine(report);
                lines.Add(money.Substring(money.IndexOf('\n') + 1));
            }

            return lines;
        }

        // 내 집이 있으면 돈 줄 뒤에 "내 집 515,000,000원 · 산 값보다 +3%"예요. 퍼센트는 산 뒤 누적 변화예요(올해 변동은 결산을 확인할 때
        // 무작위로 정해져서 카드에서 미리 알 수 없어요), 집이 없으면 줄이 없어요 (구현계획_주거 H13, 줄 글자는 제안).
        private void AddHouseLine(List<string> lines)
        {
            HousingLedger housing = _finance?.Housing;
            if (housing == null || housing.Stage != HomeStage.Owned || housing.BoughtPrice <= 0)
            {
                return;
            }

            long price = housing.House.Price;
            double change = (price - housing.BoughtPrice) * 100.0 / housing.BoughtPrice;
            int percent = (int)Math.Round(change, MidpointRounding.AwayFromZero);
            lines.Add($"내 집 {UiText.Number(price)}원 · 산 값보다 {UiText.Signed(percent)}%");
        }

        // 비혼이면 맨 끝에 "취미 시간 +1칸 · 멘탈 +8"이에요. 멘탈은 결산을 확인할 때 받아요 (결정 474, 줄 글자는 제안).
        private void AddHobbyLine(List<string> lines)
        {
            if (_finance?.Family.Relation == Relation.Unmarried)
            {
                lines.Add($"취미 시간 +1칸 · 멘탈 {UiText.Signed(FamilyRules.UnmarriedYearlyMental)}");
            }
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
            return place == Place.Academy && _work.Career != Career.Developer ? "개발자만 할 수 있어요" : null;
        }

        /// <summary>
        /// 승진 시험 안내 카드 ("대리 → 과장 승진 시험이에요", 10문항 · 시간 제한 없음, 승진 점수 식). 특급 해면
        /// 특급 조건을 더해요. 결정 263·344·661, 게시판 50·51.
        /// </summary>
        public WorkCardData ExamIntro(Action start)
        {
            string special = _work.IsSpecialYear
                ? $"\n특급승진: 승진 점수 {WorkRules.SpecialScore}점 이상이면 확정" : string.Empty;
            return new WorkCardData
            {
                Title = "승진 시험",
                Message = $"{_work.RankName} → {NextRank()} 승진 시험이에요\n"
                    + $"{WorkRules.ExamQuestions}문항 · 시간 제한 없음\n"
                    + $"실적 40 + 평판 20 + 호감 20 + 시험 20, {WorkRules.PassScore}점이면 승진{special}",
                Buttons = new List<CardButton> { WorkEventPresenter.Button("시험 보기", start) },
            };
        }

        /// <summary>승진 시험 문항 하나 (머리 글자 "승진 시험 2/10"). JobPresenter.Quiz와 같은 모양이에요.</summary>
        public QuizScreenData ExamQuiz(
            InterviewSession run, Action<int> answer, Action help = null, Action next = null)
        {
            const string title = "승진 시험";
            QuizScreenData data = JobPresenter.QuizOf(run, title, _work.CareerAbility);
            data.Hud = Hud(title);
            data.Answer = answer;
            data.Help = help;
            data.Next = next;
            return data;
        }

        /// <summary>시험을 마친 카드. 승진은 연말 결산에서 정해져요.</summary>
        public WorkCardData ExamResult(int score, Action next, int boost = 0)
        {
            string academy = boost > 0 ? $"퇴근길 학원 {UiText.Signed(boost)}점을 더했어요\n" : string.Empty;
            return new WorkCardData
            {
                Title = $"승진 시험 {score}점",
                Message = academy + "승진은 연말 결산에서 정해져요",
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

        /// <summary>
        /// 승진에서 누락한 해의 동기 단톡방 카드. 말은 정해진 제안 문구예요 (무작위 없음). 연속 누락 수로 대화가 달라져요
        /// (게시판 52).
        /// </summary>
        public WorkCardData GroupChat(Action close)
        {
            return new WorkCardData
            {
                Title = "동기 단톡방",
                Message = $"{GroupTalk()}\n독기가 생겼어요 · 다음 심사까지 실적 +{WorkRules.GritPercent}%",
                Buttons = new List<CardButton> { WorkEventPresenter.Button("확인", close) },
            };
        }

        // 카드는 결산 뒤에 떠서 첫 누락이면 연속 수가 이미 1이에요. 세 번째부터는 같은 대화예요.
        private string GroupTalk()
        {
            switch (_work.MissStreak)
            {
                case 0:
                case 1: return $"김동기: 나 {NextRank()} 됐다!!\n이동기: 와 축하해~ 다음은 너야";
                case 2: return $"김동기: {NextRank()} 1년 해 보니 별거 없더라\n이동기: 너도 올해는 될 줄 알았는데";
                default: return $"김동기: 이번엔 후배가 {NextRank()} 됐대\n이동기: 힘내, 오늘 밥은 내가 살게";
            }
        }

        /// <summary>
        /// 회사 카드 (HUD 시간 칩을 누르면 열려요, 결정 412). 제목은 "다솜테크 C급", 줄은 직급·근속, 실적·평판·상사 호감,
        /// 번아웃이에요. [이직 알아보기]는 이직을 알아볼 수 없으면 꺼지고, 사직서를 냈으면 [사직서]가 [사직 취소]예요.
        /// [주말 출근]은 늘 켜져 있고, 토·일이면 "주말 출근!"이에요 (평일에 눌러도 주말 카드가 이유를 보여줘요, 결정 419).
        /// [팀]은 팀 카드를 열어요 (결정 566, 구현계획_팀부서장비 T8). [업무함 N]은 놓친 일이 없으면 꺼져요 (결정 580).
        /// [연차]는 daysOff가 null이면 꺼져요 (휴직 중이거나 다 썼을 때, 결정 750).
        /// 문구는 모두 제안이에요.
        /// </summary>
        public WorkCardData Company(
            Action seek, Action resign, DateTime today, Action weekend, Action team, Action inbox,
            Action daysOff, Action close)
        {
            var card = new WorkCardData
            {
                Title = HasEmployer ? _work.CompanyName : UiText.CompanyTitle(_work.CompanyName, _work.CompanyGrade),
                Message = string.Join("\n", CompanyLines()),
                Buttons = new List<CardButton>
                {
                    WorkEventPresenter.Button(_work.ResignPending ? "사직 취소" : "사직서", resign),
                    WorkEventPresenter.Button(WorkRules.IsWeekend(today) ? "주말 출근!" : "주말 출근", weekend),
                    WorkEventPresenter.Button("팀", team),
                    WorkEventPresenter.Button($"업무함 {_work.Inbox.Count}", inbox, _work.Inbox.Count > 0),
                    WorkEventPresenter.Button(
                        $"연차 (남은 {_work.DaysOffLeft}번)", daysOff ?? (() => { }), daysOff != null),
                    WorkEventPresenter.Button("닫기", close),
                },
            };
            if (!HasEmployer)
            {
                card.Buttons.Insert(0, WorkEventPresenter.Button("이직 알아보기", seek, _work.CanSeekTransfer));
            }

            return card; // 공무원은 이직이 없어서 버튼도 없어요 (93차 결정 684)
        }

        /// <summary>연차를 쓰기 전에 묻는 글이에요 (결정 750, 문구는 제안).</summary>
        public string DaysOffMessage() =>
            $"{WorkRules.DaysPerUse}일 쉬고 와요. 번아웃은 처음부터 다시 세요\n"
            + $"멘탈 {UiText.Signed(Outings.WorkMental)} · 실적 {UiText.Signed(WorkRules.TripPerformance)}\n"
            + $"올해 남은 연차 {_work.DaysOffLeft * WorkRules.DaysPerUse}일";

        /// <summary>
        /// 업무함 카드 (게시판 48·72, 결정 580): 놓친 일을 날짜 순서로 보여 주고, 누르면 그 일의 카드가 열려요. 해가 끝났으면 "올해
        /// 남은 일"이고 맨 아래가 [모두 정리], 해 중간이면 [닫기]예요. 자리가 모자라면 나머지는 "그 밖에 N건"이에요. 문구는 제안이에요.
        /// </summary>
        public WorkCardData InboxCard(Action<InboxItem> open, Action clear, Action close)
        {
            bool yearEnd = _work.YearEndPending;
            List<CardButton> buttons = _work.Inbox.Items.Take(MaxInboxButtons)
                .Select(item => WorkEventPresenter.Button(UiText.InboxItemLabel(item), () => open(item))).ToList();
            buttons.Add(yearEnd
                ? WorkEventPresenter.Button("모두 정리", clear) : WorkEventPresenter.Button("닫기", close));
            return new WorkCardData
            {
                Title = yearEnd ? "올해 남은 일" : "업무함",
                Message = string.Join("\n", InboxLines(yearEnd, _work.Inbox.Count - (buttons.Count - 1))),
                Buttons = buttons,
            };
        }

        private IEnumerable<string> InboxLines(bool yearEnd, int hidden)
        {
            bool Has(WorkEventKind kind) => _work.Inbox.Items.Any(item => item.Kind == kind);
            string[] lines =
            {
                "늦게 해도 돼요. 보상만 절반이고 벌점은 없어요",
                yearEnd && Has(WorkEventKind.ForcedOvertime)
                    ? $"정리하면 야근마다 워라밸 {UiText.Signed(WorkRules.ClearedOvertimePoints)}" : null,
                !Has(WorkEventKind.TeamResignation) ? null
                    : yearEnd ? "정리하면 사직서를 낸 팀원이 떠나요" : "사직서는 연말까지 답이 없으면 그 팀원이 떠나요",
                yearEnd && _work.Inbox.OwesFavor ? "동료의 부탁은 정리해도 남아요" : null,
                hidden > 0 ? $"그 밖에 {hidden}건 더 있어요" : null,
            };
            return lines.Where(line => line != null);
        }

        /// <summary>
        /// 주말 카드 (결정 133·376·419, 인생 초안 3-5). 첫 줄은 요일과 모은 수당, 막혔으면 까닭 줄이 더해져요.
        /// 버튼은 [출근하기], 수당 교환 셋(수당이 모자라면 꺼짐), [닫기]예요. 문구는 모두 제안이에요.
        /// </summary>
        public WorkCardData Weekend(
            DateTime today, bool onLeave, Action work, Action<WeekendItem> exchange, Action close)
        {
            WeekendBlock block = _work.WeekendBlockOn(today, onLeave);
            string perf = UiText.Signed(WorkRules.WeekendPerformance);
            string gain = $"실적 {perf} · 수당 {UiText.Signed(WorkRules.WeekendTokens)}";
            var buttons = new List<CardButton>
            {
                WorkEventPresenter.Button($"출근하기 ({gain})", work, block == WeekendBlock.None),
            };
            foreach (WeekendItem item in new[] { WeekendItem.Coffee, WeekendItem.Vitamin, WeekendItem.RestTicket })
            {
                WeekendItem picked = item;
                buttons.Add(WorkEventPresenter.Button(
                    UiText.WeekendItemLabel(item), () => exchange(picked), _work.CanExchange(item)));
            }

            buttons.Add(WorkEventPresenter.Button("닫기", close));
            return new WorkCardData { Title = "주말 출근", Message = WeekendMessage(today, block), Buttons = buttons };
        }

        private string WeekendMessage(DateTime today, WeekendBlock block)
        {
            string first = $"오늘은 {UiText.DayName(today.DayOfWeek)}이에요 · 주말 수당 {_work.WeekendTokenCount}개";
            string reason = UiText.WeekendBlockText(block);
            return reason.Length == 0 ? first : first + "\n" + reason;
        }

        private IEnumerable<string> CompanyLines()
        {
            yield return $"{_work.RankName} · 이 회사 {_work.CompanyYears}년 · 전체 {_work.TotalYears}년";
            string favor = $"{BossPresenter.FavorName(_work)} {_work.BossFavor}";
            yield return $"실적 {_work.Performance} · 평판 {_work.Reputation} · {favor}";
            yield return $"번아웃 {UiText.BurnoutName(_work.Burnout)} ({_work.BurnoutStreak}/{WorkRules.BurnoutSlots})";
        }

        /// <summary>
        /// 사직서 확인 카드. 퇴직금은 올해 결산까지 센 그 회사 근속 × 지금 월급이고, 정년 인정 조건을 경고로 알려요
        /// (결정 345, 인생 초안 3-3). 문구는 제안이에요.
        /// </summary>
        public WorkCardData ResignConfirm(Action quit, Action stay)
        {
            int years = _work.CompanyYears + 1;
            int severance = WorkRules.Severance(_work.MonthlyPay, years);
            return new WorkCardData
            {
                Title = "사직서를 낼까요?",
                Message = $"퇴직금 {UiText.Number(severance)}원 (이 회사 {years}년)\n{ResignNote()}",
                Buttons = new List<CardButton>
                {
                    WorkEventPresenter.Button("그만두기", quit), WorkEventPresenter.Button("남기", stay),
                },
            };
        }

        // 은퇴를 예약했으면 사직이 아니라 은퇴로 처리되고, 대표는 정년이 없어요 (결정 161·439).
        private string ResignNote()
        {
            if (_work.RetirePending)
            {
                return "은퇴를 예약해서 올해 결산 때 은퇴해요";
            }

            string rule = _work.IsCeo ? "대표는 정년이 없어요"
                : $"정년퇴직은 {WorkRules.RetireAge}세 때 다니는 회사에 {WorkRules.TenureYears}년 이상이어야 해요";
            return "올해 결산 뒤에 그만둬요\n" + rule;
        }

        // 공무원처럼 등급이 없는 일터예요 (게시판 13). 그런 직업은 이직이 없어서 옮긴 카드는 다시 들어간 것뿐이에요.
        private bool HasEmployer => CareerTable.Of(_work.Career).Employer != null;

        private string MovedTitle() => HasEmployer ? $"{_work.CompanyName}에 다시 들어갔어요"
            : $"{UiText.CompanyTitle(_work.CompanyName, _work.CompanyGrade)}으로 옮겼어요";

        /// <summary>이직 제안 카드 (승진에서 두 번 연속 누락한 결산 뒤). [남기]는 다음 누락 때 다시 떠요 (인생 초안 3-2).</summary>
        public WorkCardData TransferOffer(string grade, int newPay, Action interview, Action stay)
        {
            string workplace = Companies.Of(grade).Name + CareerTable.Of(_work.Career).Workplace; // … 연구소
            string company = UiText.CompanyTitle(workplace, grade);
            return new WorkCardData
            {
                Title = "이직 제안",
                // 어느 회사에서 얼마를 주는지 보여 줘요 (게시판 49). 연봉은 월급 12달치예요.
                Message = $"{company}에서 같이 일하자는 제안이 왔어요\n지금 연봉 {UiText.Number(_work.MonthlyPay * 12L)}원\n"
                    + $"새 연봉 {UiText.Number(newPay * 12L)}원\n면접을 볼까요?",
                Buttons = new List<CardButton>
                {
                    WorkEventPresenter.Button("면접 보기", interview), WorkEventPresenter.Button("남기", stay),
                },
            };
        }

        /// <summary>
        /// 새 회사로 옮긴(이직·재입사) 카드. 회사는 이미 바뀐 뒤에 불러서, 옛 월급은 부른 쪽이 바꾸기 전에 읽어 넘겨요
        /// (oldPay가 0 이하면 월급 변화 대신 새 월급만 보여요). 퇴직금이 0이면(재입사) 퇴직금 줄이 없어요.
        /// </summary>
        public WorkCardData Moved(int severance, Action ok, int oldPay = 0)
        {
            string pay = $"{UiText.Number(_work.MonthlyPay)}원";
            var lines = new List<string> { oldPay > 0 ? $"월급 {UiText.Number(oldPay)}원 → {pay}" : $"월급 {pay}" };
            if (severance > 0)
            {
                lines.Add($"퇴직금 +{UiText.Number(severance)}원");
            }

            return new WorkCardData
            {
                Title = MovedTitle(),
                Message = string.Join("\n", lines),
                Buttons = new List<CardButton> { WorkEventPresenter.Button("확인", ok) },
            };
        }

        /// <summary>
        /// 휴직 안내 팝업 글자: 쓰러짐은 한 번 더 쓰러지면 끝난다는 경고가 붙고, 번아웃은 경고가 없어요 (결정 7·238·346).
        /// 월급은 그대로 나와요 (사직한 뒤 취준 해의 입원 칸은 월급이 없어 그 문구를 빼요). recovery는 칸 회복량 글자("체력 +30")예요.
        /// </summary>
        public LeaveNoticeData Leave(LeaveCause cause, List<string> recovery)
        {
            if (cause == LeaveCause.None)
            {
                throw new ArgumentException("휴직이 아니에요.", nameof(cause));
            }

            bool collapse = cause == LeaveCause.Collapse;
            return new LeaveNoticeData
            {
                Title = collapse ? "쓰러져서 휴직해요" : "번아웃으로 휴직해요",
                Subtitle = _work.Resigned ? "이번 칸은 쉬어요" : "이번 칸은 쉬어요 · 월급은 그대로 나와요",
                Recovery = recovery,
                Warning = collapse ? "한 번 더 쓰러지면 인생 1막이 끝나요" : string.Empty,
            };
        }

        // 직장 단계의 칩 줄이에요. 형편 칩 자리에는 이동 수단이 보여요 (마을 화면과 같아요, 결정 407).
        private HudData Hud(string time)
        {
            return new HudData
            {
                Time = time, Tier = _session.WealthTier, TierText = UiText.CommuteChip(_work.Commute),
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
            // 심사한 해인데 NotYet이면 특급에서 떨어진 해예요. 줄에 점수가 이미 있어서 또 붙이지 않아요 (게시판 50).
            bool specialMissed = report.Promotion == PromotionOutcome.NotYet && report.Score > 0;
            var lines = new List<string>
            {
                specialMissed ? SpecialMissLine(report) : WithScore(PromotionLine(report), report.Score),
            };
            Commute next = WorkRules.CommuteOf(_work.Level + 1);
            if (report.Promotion == PromotionOutcome.Promoted && next != _work.Commute)
            {
                lines.Add($"이제 {UiText.CommuteName(next)}로 출근해요");
            }

            return lines;
        }

        // 정년 해는 내년 심사가 없어서 약속하지 않아요.
        private static string SpecialMissLine(YearEndReport report) =>
            $"특급승진은 놓쳤어요 · 점수 {ScoreText(report.Score)}{(report.Retired ? string.Empty : " · 정규 심사는 내년")}";

        private static string ScoreText(double score) => score.ToString("F1", CultureInfo.InvariantCulture);

        // 점수가 있으면 줄 끝에 " (승진 점수 72.0)"을 붙여요.
        private static string WithScore(string line, double score)
        {
            return score <= 0 ? line : $"{line} (승진 점수 {ScoreText(score)})";
        }

        private string PromotionLine(YearEndReport report)
        {
            if (report.Resigned)
            {
                return "승진 · 사직하는 해라 심사가 없어요"; // 결정 418
            }

            if (_work.YearParentingSlots >= GameCalendar.SlotsPerYear)
            {
                return "승진 · 육아휴직 해라 심사가 없어요"; // 결정 481: 네 칸 모두 육아 칸
            }

            switch (report.Promotion)
            {
                case PromotionOutcome.Promoted:
                    return $"{(report.Special ? "특급승진!" : "승진!")} {_work.RankName} → {report.NewRank}";
                case PromotionOutcome.Missed:
                    // 정년 해는 다음 심사가 없어서 독기를 약속하지 않아요.
                    return report.Retired ? "승진 누락" : $"승진 누락 · 독기! 다음 심사까지 실적 +{WorkRules.GritPercent}%";
                case PromotionOutcome.Top: return TopLine();
                default: return $"승진 · 아직 심사 전이에요 ({_work.RankName} {_work.YearsInRank + 1}년째)";
            }
        }

        // 같은 말을 해마다 되풀이하지 않게, 다음 해부터는 햇수를 알려요 (게시판 75).
        private string TopLine() => _work.YearsInRank == 0
            ? "승진 · 가장 높은 직급이에요" : $"승진 · {_work.RankName} {_work.YearsInRank + 1}년째";

        /// <summary>
        /// 결산 카드의 돈 줄이에요 (M18): "투자 주식 +5% · 예금 이자 +36,000원"(가진 것만, 없으면 줄 없음)과
        /// "적금 24/36달 · 넣은 돈 12,000,000원"(가입 중일 때만). 올해 결산을 미리 계산해서 돈은 바뀌지 않아요.
        /// </summary>
        private List<string> InvestLines()
        {
            var lines = new List<string>();
            if (_finance == null)
            {
                return lines;
            }

            FinanceYearEnd end = _finance.Preview(_work.CompanyName, _work.Performance);
            string holdings = string.Join(" · ", HoldingParts(end));
            if (holdings.Length > 0)
            {
                lines.Add(holdings);
            }

            if (end.SavingJoined)
            {
                string paid = UiText.Number(end.SavingPaid);
                lines.Add($"적금 {end.SavingMonths}/{FinanceRules.SavingMonths}달 · 넣은 돈 {paid}원");
            }

            return lines;
        }

        private static IEnumerable<string> HoldingParts(FinanceYearEnd end)
        {
            if (end.HasStocks)
            {
                int percent = (int)Math.Round(end.StockChange * 100, MidpointRounding.AwayFromZero);
                yield return $"투자 주식 {UiText.Signed(percent)}%";
            }

            if (end.DepositBalance > 0)
            {
                yield return $"예금 이자 +{UiText.Number(end.Interest)}원";
            }
        }

        private static string LoanLine(YearEndReport report)
        {
            return $"학자금 이자 +{UiText.Number(report.Interest)}원 · 상환 {UiText.Number(report.Repaid)}원 · "
                + $"남은 빚 {UiText.Number(report.LoanLeft)}원";
        }

        // 예약한 은퇴와 대표의 은퇴(100세)는 "은퇴", 정년 결산은 이번 결산까지 센 그 회사 근속이 10년 이상이면 "정년퇴직", 아니면 "퇴직"이에요
        // (C6, 결정 345·439·507).
        private string MoneyLine(YearEndReport report)
        {
            string line = $"한 해 월급 {UiText.Number(report.YearPay)}원 · 생활비 {UiText.Number(report.YearLiving)}원";
            if (report.Resigned)
            {
                return line + $"\n사직 · 퇴직금 +{UiText.Number(report.Severance)}원";
            }

            string word = _work.RetirePending || _work.IsCeo ? "은퇴예요"
                : WorkRules.FullTenure(_work.CompanyYears + 1) ? "정년퇴직이에요" : "퇴직이에요";
            return report.Retired ? line + $"\n{word} · 퇴직금 +{UiText.Number(report.Severance)}원" : line;
        }
    }
}
