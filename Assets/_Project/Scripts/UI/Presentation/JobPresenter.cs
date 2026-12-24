using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 취업 화면(SCR-35 진로, SCR-36 회사, SCR-15·14 문항, 결과, POP-20, SCR-37 입사)에 보여 줄 값을 만들어요.
    /// 값을 읽기만 하고 바꾸지 않아요 (취업 설계 4-3~4-7, 구현 계획 Task 8). 문구는 모두 초안이에요.
    /// 회사의 성향 이름은 어디에도 넣지 않아요 (결정 134).
    /// </summary>
    public sealed class JobPresenter
    {
        /// <summary>코딩 테스트 문항 머리 글자.</summary>
        public const string CodingTitle = "코딩 테스트";

        /// <summary>합격선이 있는 진로(공무원)의 필기 머리 글자예요 (결정 654).</summary>
        public const string ExamTitle = "필기 시험";

        /// <summary>지금 진로의 필기 머리 글자예요.</summary>
        public string TestTitle => CareerTable.Of(_job.Career).PassLine > 0 ? ExamTitle : CodingTitle;

        private const string Fence = "```";
        private const string LockedNotice = "고졸 첫 취업은 지원할 수 없어요 · 경력 3년 이상이면 이직으로 지원해요";
        private const string AppliedNotice = "다음 해에 다시 지원할 수 있어요";
        private const string CurrentNotice = "지금 다니는 회사예요";

        // 면접관이 질문 앞에 하는 말: 첫 질문, 중간, 마지막 질문 (초안, 게시판 10).
        private static readonly Dictionary<string, string[]> s_interviewerLines = new Dictionary<string, string[]>
        {
            ["cooperation"] = new[] { "와 줘서 고마워요. 우리 편하게 이야기해요.", "이 이야기도 같이 해 볼까요?",
                "마지막으로 하나만 더 들려줘요." },
            ["challenge"] = new[] { "반가워요! 바로 시작할게요!", "다음 질문, 바로 갈게요!", "마지막이에요! 마음껏 말해 봐요!" },
            ["stability"] = new[] { "어서 오세요. 차례대로 여쭤볼게요.", "다음 질문을 드릴게요.",
                "마지막 질문이에요. 천천히 답해 주세요." },
        };

        private readonly SchoolLifeSession _session;
        private readonly JobSearchSession _job;

        /// <summary>세션들을 받아 만들어요. 규칙은 칩 줄 시간 글자를 위해 받아 둬요.</summary>
        public JobPresenter(SchoolLifeSession session, JobSearchSession job, PrototypeRulesData rules)
        {
            _session = session;
            _job = job;
            Rules = rules;
        }

        /// <summary>규칙.</summary>
        public PrototypeRulesData Rules { get; }

        /// <summary>
        /// 합격했는데 병역이 남아 POP-20을 보여 줘야 하는지. 합격 뒤에는 CanServeMilitaryNow가 false라서 단계와
        /// 병역 여부로 판단해요. StartMilitary와 같은 조건이라 병역(기간)이 진행 중이면 false예요.
        /// </summary>
        public bool MilitaryBeforeHire =>
            _job.Phase == JobPhase.Hired && _job.NeedsMilitary && !_session.IsSpanRunning;

        private static readonly string[] s_rateNames =
        {
            "대학", "취업학교", "능력", "경력", "자격증", "코딩", "전공", "스터디", "정장", "연습", "학점",
        };

        /// <summary>면접 문항 머리 글자 ("큰별그룹 면접").</summary>
        public static string InterviewTitle(Company company) => company.Name + " 면접";

        // 아직 만들지 않은 직업이에요 (게시판 13). 하나씩 만들 때마다 여기서 빼요.
        /// <summary>SCR-35 진로 고르기. 병역은 해 시작의 남성 미필만 갈 수 있어요 (R2).</summary>
        public CareerPickScreenData CareerPick(Action<Career> pick, Action serve)
        {
            var data = new CareerPickScreenData
            {
                Hud = Hud("진로"), Title = "어떤 일을 해 볼까요?", CanServe = _job.CanServeMilitaryNow,
                ServeLabel = "병역 가기", Serve = serve,
            };
            foreach (CareerInfo info in CareerTable.All)
            {
                // 사직 뒤에는 사직 전 진로와 자영업만 보여요 (결정 693)
                if (!_job.CareerFixed || info.Career == _job.FixedCareer || info.Career == Career.Shop)
                {
                    AddCareer(data, info, pick);
                }
            }

            return data;
        }

        /// <summary>
        /// SCR-36 회사 고르기. 카드마다 이름·종류, 힌트, 표시 합격률, 못 고르는 이유예요. 재직 중 이직 시즌이면 제목이
        /// "어느 회사로 옮길까요?", 아래 버튼이 "그만 알아보기"이고 지금 다니는 회사 카드에 안내가 붙어요 (결정 93).
        /// </summary>
        public CompanyPickScreenData CompanyPick(Action<string> apply, Action nextYear, WorkSession work = null,
            Action buySuit = null, string onlyGrade = null)
        {
            bool transfer = _job.IsTransfer;
            var data = new CompanyPickScreenData
            {
                Hud = Hud("지원 시즌"), Title = SeasonTitle(transfer),
                NextLabel = transfer ? "그만 알아보기" : "다음 해로", NextYear = nextYear,
                SuitLabel = SuitLine(), CanBuySuit = !_job.HasSuit && _session.Money >= _job.SuitPrice,
                BuySuit = buySuit ?? (() => { }),
            };
            foreach (CompanyOffer offer in _job.Offers().Where(o => onlyGrade == null || o.Company.Grade == onlyGrade))
            {
                data.Cards.Add(CompanyCard(offer, apply, work));
            }

            return data;
        }

        private string SeasonTitle(bool transfer)
        {
            if (CareerTable.Of(_job.Career).Employer != null)
            {
                return "올해 공채 시험이에요";
            }

            return transfer ? "어느 회사로 옮길까요?" : "어느 회사에 지원할까요?";
        }

        // "정장 사기 · 200,000원 · 합격률 +1%p" (게시판 11·39).
        private string SuitLine()
        {
            string gain = $"합격률 +{HiringRules.SuitBonus}%p";
            if (_job.HasSuit)
            {
                return "정장 있음 · " + gain;
            }

            string price = $"정장 사기 · {UiText.Won(_job.SuitPrice)}";
            return $"{price} · {(_session.Money >= _job.SuitPrice ? gain : "돈이 모자라요")}";
        }

        /// <summary>지금 문항이나 정답을 보여 주는 문항 (머리 글자 "{title} 2/10"). 끝난 문항 묶음이면 예외예요.</summary>
        public QuizScreenData Quiz(
            InterviewSession run, string title, Action<int> answer, Action help = null, Action next = null)
        {
            QuizScreenData data = QuizOf(run, title, JobPrepRules.CareerAbility(_job.Career, _job.Education));
            data.Hud = Hud(title);
            data.Answer = answer;
            data.Help = help;
            data.Next = next;
            JobApplication app = _job.Current;
            data.Interviewer = app != null && run == app.Interview ? InterviewerOf(app.Company, run) : null;
            return data;
        }

        // 회사 성향마다 말투가 달라요 (게시판 10). 성향 이름은 말에 넣지 않아요 (결정 134).
        private static InterviewerData InterviewerOf(Company company, InterviewSession run)
        {
            string[] lines = s_interviewerLines[company.Style];
            int last = run.Items.Count - 1;
            int part = run.ShownIndex == 0 ? 0 : run.ShownIndex == last ? 2 : 1;
            return new InterviewerData { Company = company.Name, Line = lines[part] };
        }

        /// <summary>
        /// 코딩 테스트·면접·승진 시험이 같이 쓰는 문항 값이에요. ability는 보기 지우기를 준 진로 능력치라 버튼에 이름을 적어요
        /// (게시판 9). 칩 줄과 누를 때 할 일은 부르는 쪽이 채워요.
        /// </summary>
        public static QuizScreenData QuizOf(InterviewSession run, string title, GaugeType ability)
        {
            QuizItem item = run.Revealed ? run.Items[run.ShownIndex] : run.Current;
            SplitCode(item.Text, out string question, out string code);
            return new QuizScreenData
            {
                Header = $"{title} {run.ShownIndex + 1}/{run.Items.Count}", Question = question, Code = code,
                Options = new List<string>(item.Options), Notice = AdmissionPresenter.FairPlayNotice,
                Removed = item.Removed, Revealed = run.Revealed, Picked = run.Picked,
                CorrectOption = item.AnswerIndex, Explanation = item.Explanation,
                HelpLabel = run.CanRemove ? $"보기 지우기 {run.HelpsLeft} · {UiText.GaugeName(ability)} 실력" : string.Empty,
            };
        }

        /// <summary>코딩 테스트 결과: 점수, 맞힌 수, 코딩 테스트 전후의 표시 합격률, 축하 (게시판 9).</summary>
        public ApplyResultScreenData CodingResult(Action interview, Action other)
        {
            JobApplication app = _job.Current;
            var data = new ApplyResultScreenData
            {
                Hud = Hud("결과"), Headline = _job.WorkplaceName(app.Company),
                Title = $"{TestTitle} {app.CodingScore}점",
                PrimaryLabel = "면접 보기", Primary = interview, SecondaryLabel = "다른 회사 고르기", Secondary = other,
            };
            data.Lines.Add($"{app.CodingTest.Items.Count}문항 가운데 {app.CodingTest.CorrectCount}문항을 맞혔어요");
            int line = CareerTable.Of(_job.Career).PassLine;
            if (line > 0)
            {
                ExamLines(data, line, app.ShownRate, other);
            }
            else
            {
                CodingLines(data, app);
            }

            return data;
        }

        private void CodingLines(ApplyResultScreenData data, JobApplication app)
        {
            int before = HiringRules.ShownRate(_job.Profile(), app.Company.Grade, null);
            data.Lines.Add($"합격률 {before}% → {app.ShownRate}%");
            data.Lines.Add(app.ShownRate > before ? "축하해요! 합격률이 올랐어요" : "면접에서 더 올릴 수 있어요");
        }

        // 공채 필기는 합격·불합격만 정해요 (결정 654). 지원할 곳이 하나라 다른 회사 단추는 없어요.
        private void ExamLines(ApplyResultScreenData data, int line, int rate, Action back)
        {
            data.SecondaryLabel = string.Empty;
            if (_job.PassedTest)
            {
                data.Lines.Add($"필기에 붙었어요! 면접 합격률 {rate}%");
                return;
            }

            data.Lines.Add($"{line}점 이상이어야 면접을 봐요");
            data.PrimaryLabel = "돌아가기";
            data.Primary = back;
        }

        /// <summary>
        /// 면접 결과: 합격 여부와 최종 합격률만 보여 줘요. 면접에는 늘 성향 문항이 있어서, 맞힌 수나 오른 폭을 보여 주면 성향이
        /// 맞았는지 계산할 수 있어요 (결정 134).
        /// </summary>
        public ApplyResultScreenData InterviewResult(HireResult result, Action next)
        {
            var data = new ApplyResultScreenData
            {
                Hud = Hud("결과"), Headline = _job.WorkplaceName(Companies.For(_job.Career, result.CompanyGrade)),
                Title = result.Hired ? "합격했어요!" : "아쉽게 떨어졌어요", PrimaryLabel = "다음", Primary = next,
            };
            data.Lines.Add($"최종 합격률 {result.FinalRate}%");
            if (_job.HasSuit)
            {
                data.Lines.Add($"정장 · 합격률 +{HiringRules.SuitBonus}%p");
            }

            return data;
        }

        /// <summary>POP-20 병역 확인 (설계 4-5).</summary>
        public FamilyPopupData MilitaryRequired()
        {
            return new FamilyPopupData
            {
                Title = "병역 확인", Message = "병역을 먼저 다녀와야 해요", ButtonLabel = "병역 가기",
            };
        }

        /// <summary>SCR-37 입사. 입사 확정(ConfirmHire) 뒤에만 불러요.</summary>
        public HireScreenData Hire(Action start)
        {
            HireRecord hire = _job.Hire;
            var data = new HireScreenData { Hud = Hud("입사"), Title = "입사!", StartLabel = "첫 출근하기", Start = start };
            data.Lines.Add(hire.CompanyName);
            data.Lines.Add($"직급 {hire.Rank}");
            data.Lines.Add($"월급 {UiText.Number(hire.MonthlyPay)}원");
            data.Lines.Add($"입사 나이 {hire.AgeAtHire}세");
            data.Lines.Add($"학자금 대출 잔액 {UiText.Number(hire.LoanBalance)}원");
            data.Lines.Add("출근은 매일 자동이에요"); // 게시판 49
            return data;
        }

        /// <summary>
        /// 최종 요약에 넣을 한 줄 ("다솜테크 입사 · 사원 · 월급 2,951,916원 · 24세"). 이직·재입사를 해도 첫 입사 기록이에요.
        /// </summary>
        public string HireSummary()
        {
            HireRecord hire = _job.FirstHire;
            return $"{hire.CompanyName} 입사 · {hire.Rank} · 월급 {UiText.Number(hire.MonthlyPay)}원 · {hire.AgeAtHire}세";
        }

        /// <summary>입사한 판의 SCR-06 머리글과 제목 (R19). 이직·재입사를 해도 첫 회사예요.</summary>
        public (string headline, string title) FinalTitle() => ("입사!", $"{_job.FirstHire.CompanyName} 입사");

        /// <summary>
        /// 문항 글자에서 첫 코드 블록(```로 감싼 줄)을 떼어 내요. 코드 블록이 없으면 code는 빈 글자예요.
        /// 코드 앞뒤의 빈 줄만 지우고 들여쓰기는 그대로 둬요.
        /// </summary>
        public static void SplitCode(string text, out string question, out string code)
        {
            int open = text.IndexOf(Fence, StringComparison.Ordinal);
            int close = open < 0 ? -1 : text.IndexOf(Fence, open + Fence.Length, StringComparison.Ordinal);
            if (close < 0)
            {
                question = text;
                code = string.Empty;
                return;
            }

            string after = text.Substring(close + Fence.Length).Trim();
            question = text.Substring(0, open).TrimEnd() + (after.Length > 0 ? "\n" + after : string.Empty);
            code = text.Substring(open + Fence.Length, close - open - Fence.Length).Trim('\r', '\n');
        }

        // 고를 수 있으면 버튼, 아니면 여는 조건을 적은 줄이에요 (게시판 13). 문제 묶음이 없으면 준비 중이에요.
        private void AddCareer(CareerPickScreenData data, CareerInfo info, Action<Career> pick)
        {
            if (_job.CanChoose(info.Career))
            {
                string note = info.PassLine > 0 ? "필기 시험을 봐요"
                    : info.CodingTest ? "코딩 테스트를 봐요" : AbilityNote(info.Career);
                data.Options.Add(CareerOption(info.Career, note, pick));
                return;
            }

            string why = info.Career == Career.Shop && _job.OwesShopMoney ? "남은 가게 빚을 갚아야 열려요"
                : info.Career == Career.Shop && _job.ShopUnlocked && _job.NeedsMilitary ? "병역을 마치면 열려요"
                : _job.Qualifies(info.Career) ? "준비 중이에요" : info.Condition;
            data.Locked.Add($"{info.Name} · {why}");
        }

        // 진로 능력치를 학력으로 읽어요: 고졸은 진로와 상관없이 기술이에요 (설계 4-3, 결정 110).
        private string AbilityNote(Career career)
        {
            GaugeType ability = JobPrepRules.CareerAbility(career, _job.Education);
            return $"{UiText.GaugeName(ability)} 실력이 중요해요";
        }

        private static CareerOptionData CareerOption(Career career, string note, Action<Career> pick)
        {
            return new CareerOptionData
            {
                Career = career, Label = $"{UiText.CareerName(career)} · {note}", Pick = () => pick(career),
            };
        }

        private CompanyCardData CompanyCard(CompanyOffer offer, Action<string> apply, WorkSession work)
        {
            Company company = offer.Company;
            string grade = company.Grade;
            return new CompanyCardData
            {
                Grade = grade, Line = $"{_job.WorkplaceName(company)} · {company.Kind}", Hint = company.Hint,
                RateText = $"합격률 {offer.ShownRate}%", Open = offer.State == OfferState.Open,
                PayText = PayLine(offer, work), RateDetail = RateDetail(grade),
                Notice = NoticeOf(offer.State), Apply = () => apply(grade),
            };
        }

        // 월급 줄이에요. work(직장 세션)가 있으면 이직·재입사라 협상과 직급을 넣은 값이에요 (게시판 12·83-6).
        private string PayLine(CompanyOffer offer, WorkSession work)
        {
            if (work != null && offer.State == OfferState.CurrentCompany)
            {
                return $"지금 월급 {UiText.Number(work.MonthlyPay)}원";
            }

            string grade = offer.Company.Grade;
            int starting = HiringRules.StartingPay(_job.Career, grade, _job.Education, _job.UniversityGrade);
            string pay = $"{UiText.Number(work?.PayAt(starting) ?? starting)}원";
            bool moving = work != null && _job.IsTransfer;
            return moving ? $"월급 {UiText.Number(work.MonthlyPay)}원 → {pay}" : $"월급 {pay}";
        }

        // 합격률이 그 숫자인 까닭: "기본 30% · 대학 +5 · 능력 +2". 0인 항목은 빼요. 이름 순서는 RateParts와 같아요.
        private string RateDetail(string grade)
        {
            int[] parts = HiringRules.RateParts(_job.Profile(), grade, null);
            var texts = new List<string> { $"기본 {parts[0]}%" };
            for (var i = 1; i < parts.Length; i++)
            {
                if (parts[i] != 0)
                {
                    texts.Add($"{s_rateNames[i - 1]} {UiText.Signed(parts[i])}");
                }
            }

            return string.Join(" · ", texts);
        }

        private static string NoticeOf(OfferState state)
        {
            switch (state)
            {
                case OfferState.LockedHighSchool: return LockedNotice;
                case OfferState.AppliedThisSeason: return AppliedNotice;
                case OfferState.CurrentCompany: return CurrentNotice;
                default: return string.Empty;
            }
        }

        private HudData Hud(string time)
        {
            return new HudData { Time = time, Tier = _session.WealthTier, Money = _session.Money };
        }
    }
}
