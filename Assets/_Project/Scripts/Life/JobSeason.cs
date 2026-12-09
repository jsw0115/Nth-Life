using System;
using System.Collections.Generic;

namespace NthLife.Life
{
    /// <summary>회사 카드의 상태예요 (SCR-36).</summary>
    public enum OfferState
    {
        /// <summary>지원할 수 있어요.</summary>
        Open,
        /// <summary>고졸 첫 취업이라 S·A는 잠겨요 (설계 6-1, 결정 156).</summary>
        LockedHighSchool,
        /// <summary>이번 시즌에 이미 지원했어요. 다음 해부터 다시 지원해요 (결정 93, R12).</summary>
        AppliedThisSeason,
        /// <summary>지금 다니는 회사예요. 이직 시즌에만 있고 지원할 수 없어요 (구현계획_이직휴직 C7).</summary>
        CurrentCompany,
    }

    /// <summary>회사 고르기 화면의 회사 한 곳이에요. 표시 합격률은 코딩 테스트 점수 없이 계산해요.</summary>
    public sealed class CompanyOffer
    {
        public Company Company { get; internal set; }
        public int ShownRate { get; internal set; }
        public OfferState State { get; internal set; }
    }

    /// <summary>지금 진행 중인 지원 한 건이에요. 개발자는 코딩 테스트 뒤 면접, 회사원은 곧바로 면접이에요.</summary>
    public sealed class JobApplication
    {
        public Company Company { get; internal set; }

        /// <summary>개발자의 코딩 테스트. 회사원은 null이에요.</summary>
        public InterviewSession CodingTest { get; internal set; }

        /// <summary>코딩 테스트 점수(연습 효과 포함). 끝내기 전이나 회사원은 null이에요.</summary>
        public int? CodingScore { get; internal set; }

        /// <summary>지금 표시 합격률. 코딩 테스트를 마치면 점수 보정이 더해져요.</summary>
        public int ShownRate { get; internal set; }

        /// <summary>면접. 개발자는 StartInterview 전까지 null이에요.</summary>
        public InterviewSession Interview { get; internal set; }
    }

    /// <summary>면접 결과예요.</summary>
    public sealed class HireResult
    {
        public bool Hired { get; internal set; }
        public string CompanyGrade { get; internal set; }
        public int ShownRate { get; internal set; }
        public int FinalRate { get; internal set; }
        public AnswerTally Tally { get; internal set; }
    }

    /// <summary>입사 확정 상태예요. 직장 설계가 이어받아요 (설계 4-5).</summary>
    public sealed class HireRecord
    {
        public string CompanyGrade { get; internal set; }
        public string CompanyName { get; internal set; }
        public string Rank { get; internal set; }
        public int MonthlyPay { get; internal set; }
        public int AgeAtHire { get; internal set; }
        public Education Education { get; internal set; }
        public Career Career { get; internal set; }
        public int FirstPromotionYears { get; internal set; }
        public int LoanBalance { get; internal set; }
    }

    /// <summary>
    /// 지원 시즌(회사 고르기, 코딩 테스트, 면접, 결과)과 입사 확정이에요 (취업 설계 4-4·4-5, 구현 계획 Task 6).
    /// 시즌은 날짜가 흐르지 않는 사건이에요 (R1).
    /// </summary>
    public sealed partial class JobSearchSession
    {
        /// <summary>첫 직급 (인생전체 3-1).</summary>
        public const string FirstRank = "사원";

        private readonly HashSet<string> _appliedThisSeason = new HashSet<string>();
        private string _currentGrade;

        /// <summary>
        /// 이직 시즌인지 (구현계획_이직휴직 C7). 재직 중에 알아보는 시즌이라 시간이 흐르지 않고, 입사하거나 끝내면 false예요.
        /// </summary>
        public bool IsTransfer { get; private set; }

        /// <summary>진로가 정해져 있는지. 사직 뒤 재취업은 그 진로만 골라요 (Q2 A, 결정 374).</summary>
        public bool CareerFixed { get; private set; }

        /// <summary>전체 근속 연수. 합격률 경력 보정과 고졸 S·A 잠금에 써요 (첫 취업은 0, 결정 156).</summary>
        public int CareerYears { get; private set; }

        /// <summary>진행 중인 지원. 없으면 null이에요.</summary>
        public JobApplication Current { get; private set; }

        /// <summary>합격한 회사. 병역을 다녀와도 그대로예요 (Review Focus 1).</summary>
        public Company HiredCompany { get; private set; }

        /// <summary>입사 확정 상태. 입사 전에는 null이에요. 이직·재입사하면 새 회사 기록으로 바뀌어요.</summary>
        public HireRecord Hire { get; private set; }

        /// <summary>
        /// 첫 입사 기록이에요. 한 번 정하면 이직·재입사(사직 뒤 비는 동안 포함)에도 그대로라 마무리 화면의 입사 줄에 써요.
        /// 입사 전에는 null이에요.
        /// </summary>
        public HireRecord FirstHire { get; private set; }

        /// <summary>그 해 칸이 끝났을 때 지원 시즌을 열어요.</summary>
        public void OpenSeason()
        {
            if (!SeasonReady)
            {
                throw new InvalidOperationException("아직 지원 시즌이 아니에요.");
            }

            Phase = JobPhase.Season;
        }

        /// <summary>
        /// 재직 중에 이직 시즌을 열어요 (구현계획_이직휴직 C7, 결정 93). 입사한 뒤에만 되고 날짜는 흐르지 않아요 (R1).
        /// 보기 거르기와 칸 알림은 직장 세션이 쥐고 있어서 붙이지 않아요. 지금 회사 등급 카드는 닫혀요.
        /// </summary>
        public void OpenTransfer(int careerYears, string currentGrade)
        {
            RequirePhase(JobPhase.Joined);
            if (careerYears < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(careerYears));
            }

            CareerYears = careerYears;
            _currentGrade = currentGrade;
            IsTransfer = true;
            InterviewStudyPending = false; // 지난 취준 해의 면접 스터디 보정은 한 시즌만이에요 (설계 4-2)
            _appliedThisSeason.Clear();
            Current = null;
            Phase = JobPhase.Season;
        }

        /// <summary>
        /// 지원 시즌을 끝내고 다음 해의 진로 고르기로 가요. 이직 시즌이면 그냥 입사한 상태로 돌아가요. 면접 스터디 보정은 한 시즌만이라 지우고(설계 4-2),
        /// 이번 시즌 지원 기록도 비워요 (떨어진 회사는 다음 해부터 다시 지원, 결정 93).
        /// </summary>
        public void EndSeason()
        {
            RequirePhase(JobPhase.Season);
            InterviewStudyPending = false;
            _appliedThisSeason.Clear();
            Current = null;
            Phase = IsTransfer ? JobPhase.Joined : JobPhase.PickCareer;
            IsTransfer = false;
        }

        /// <summary>회사 6곳의 표시 합격률(코딩 점수 없이)과 상태예요. 지원 시즌에만 돼요.</summary>
        public IReadOnlyList<CompanyOffer> Offers()
        {
            RequirePhase(JobPhase.Season);
            HireProfile profile = Profile();
            var offers = new List<CompanyOffer>();
            foreach (Company company in Companies.All)
            {
                offers.Add(new CompanyOffer
                {
                    Company = company, ShownRate = HiringRules.ShownRate(profile, company.Grade, null),
                    State = StateOf(company.Grade),
                });
            }

            return offers;
        }

        /// <summary>
        /// 지원 가능한(Open) 회사에 지원해요. 개발자는 코딩 테스트를, 회사원은 곧바로 면접을 만들어요.
        /// 진행 중인 지원이 있으면 예외예요.
        /// </summary>
        public JobApplication Apply(string grade)
        {
            RequirePhase(JobPhase.Season);
            if (Current != null || StateOf(grade) != OfferState.Open)
            {
                throw new InvalidOperationException("지금은 이 회사에 지원할 수 없어요.");
            }

            Company company = Companies.Of(grade);
            int shown = HiringRules.ShownRate(Profile(), grade, null);
            var app = new JobApplication { Company = company, ShownRate = shown };
            if (Career == Career.Developer)
            {
                app.CodingTest = InterviewSession.CodingTest(_bank, grade, _random);
            }
            else
            {
                app.Interview = InterviewSession.Interview(_bank, Career, company, _random);
            }

            Current = app;
            return app;
        }

        /// <summary>코딩 테스트를 다 풀었을 때 점수(연습 효과 포함)를 매기고 표시 합격률을 갱신해 점수를 돌려줘요.</summary>
        public int FinishCodingTest()
        {
            RequirePhase(JobPhase.Season);
            JobApplication app = Current;
            if (app?.CodingTest == null || !app.CodingTest.Done || app.CodingScore.HasValue)
            {
                throw new InvalidOperationException("코딩 테스트를 끝낼 수 없어요.");
            }

            int score = HiringRules.CodingScore(app.CodingTest.Score, PracticeLevel);
            app.CodingScore = score;
            app.ShownRate = HiringRules.ShownRate(Profile(), app.Company.Grade, score);
            return score;
        }

        /// <summary>코딩 테스트 뒤 [다른 회사 고르기]. 그 회사는 이번 시즌에 지원한 것으로 쳐요 (R12).</summary>
        public void Withdraw()
        {
            RequirePhase(JobPhase.Season);
            if (Current == null || !Current.CodingScore.HasValue || Current.Interview != null)
            {
                throw new InvalidOperationException("지금은 다른 회사를 고를 수 없어요.");
            }

            CloseCurrent();
        }

        /// <summary>개발자가 코딩 테스트를 마친 뒤 면접을 시작해요. 회사원은 지원할 때 이미 면접이 있어요.</summary>
        public void StartInterview()
        {
            RequirePhase(JobPhase.Season);
            if (Current == null || !Current.CodingScore.HasValue || Current.Interview != null)
            {
                throw new InvalidOperationException("지금은 면접을 시작할 수 없어요.");
            }

            Current.Interview = InterviewSession.Interview(_bank, Career, Current.Company, _random);
        }

        /// <summary>
        /// 면접이 끝났을 때 최종 합격률로 한 번 굴려요(입학과 같은 굴림). 합격이면 그 회사를 기억하고 Hired,
        /// 불합격이면 그 회사는 이번 시즌에 지원한 것이 돼요.
        /// </summary>
        public HireResult Decide()
        {
            RequirePhase(JobPhase.Season);
            JobApplication app = Current;
            if (app?.Interview == null || !app.Interview.Done)
            {
                throw new InvalidOperationException("면접이 끝나지 않았어요.");
            }

            int finalRate = HiringRules.FinalRate(app.ShownRate, app.Interview.Tally);
            bool hired = UniversitySystem.Admit(finalRate, _random);
            var result = new HireResult
            {
                Hired = hired, CompanyGrade = app.Company.Grade, ShownRate = app.ShownRate, FinalRate = finalRate,
                Tally = app.Interview.Tally,
            };
            Settle(hired);
            return result;
        }

        /// <summary>
        /// 입사를 확정해요. 합격했고 병역이 남지 않았을 때만 돼요 (아니면 예외, 화면은 POP-20). 굴림은 다시 하지 않아요.
        /// </summary>
        public HireRecord ConfirmHire()
        {
            RequirePhase(JobPhase.Hired);
            if (NeedsMilitary || _school.IsSpanRunning)
            {
                throw new InvalidOperationException("병역을 먼저 다녀와야 해요.");
            }

            Hire = BuildRecord(HiredCompany);
            FirstHire = FirstHire ?? Hire;
            IsTransfer = false;
            Phase = JobPhase.Joined;
            return Hire;
        }

        private HireRecord BuildRecord(Company company)
        {
            return new HireRecord
            {
                CompanyGrade = company.Grade, CompanyName = company.Name, Rank = FirstRank,
                MonthlyPay = HiringRules.StartingPay(company.Grade, Education, UniversityGrade),
                AgeAtHire = _school.Age, Education = Education, Career = Career,
                FirstPromotionYears = HiringRules.FirstPromotionYears(Education),
                LoanBalance = UniversityStarted ? _university.Loan.Balance : 0,
            };
        }

        private void Settle(bool hired)
        {
            if (!hired)
            {
                CloseCurrent();
                return;
            }

            HiredCompany = Current.Company;
            Phase = JobPhase.Hired;
        }

        private void CloseCurrent()
        {
            _appliedThisSeason.Add(Current.Company.Grade);
            Current = null;
        }

        private OfferState StateOf(string grade)
        {
            if (IsTransfer && grade == _currentGrade)
            {
                return OfferState.CurrentCompany;
            }

            if (HiringRules.LockedForFirstJob(Education, grade, CareerYears))
            {
                return OfferState.LockedHighSchool;
            }

            return _appliedThisSeason.Contains(grade) ? OfferState.AppliedThisSeason : OfferState.Open;
        }

        private void RequirePhase(JobPhase expected)
        {
            if (Phase != expected)
            {
                throw new InvalidOperationException("지금 단계에서는 할 수 없는 일이에요.");
            }
        }
    }
}
