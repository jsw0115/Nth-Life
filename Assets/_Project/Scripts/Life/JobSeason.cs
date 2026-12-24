using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.DataModels;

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
        private readonly HashSet<string> _appliedThisSeason = new HashSet<string>();
        private string _currentGrade;

        /// <summary>
        /// 이직 시즌인지 (구현계획_이직휴직 C7). 재직 중에 알아보는 시즌이라 시간이 흐르지 않아요. 합격(Hired)한 뒤에도
        /// true이고, 입사를 확정하거나(ConfirmHire) 시즌을 끝내면(EndSeason) false예요.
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
            Company only = CareerTable.Of(Career).Employer; // 공채는 지원할 곳이 하나예요 (게시판 13)
            foreach (Company company in only != null ? new[] { only } : Companies.All)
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

            Company company = Companies.For(Career, grade);
            int shown = HiringRules.ShownRate(Profile(), grade, null);
            var app = new JobApplication { Company = company, ShownRate = shown };
            if (CareerTable.Of(Career).CodingTest)
            {
                app.CodingTest = NewCodingTest(grade);
            }
            else
            {
                app.Interview = NewInterview(company);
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

        /// <summary>필기를 마쳤고 합격선을 넘었는지예요. 합격선이 없는 진로는 마치면 면접을 봐요.</summary>
        public bool PassedTest => Current?.CodingScore >= CareerTable.Of(Career).PassLine;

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
            if (Current == null || !PassedTest || Current.Interview != null)
            {
                throw new InvalidOperationException("지금은 면접을 시작할 수 없어요.");
            }

            Current.Interview = NewInterview(Current.Company);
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

        // 되살릴 시즌 값이에요. 검증을 다 마치고 한꺼번에 넣으려고 객체를 먼저 만들어 둬요 (S9).
        private sealed class SeasonState
        {
            public HashSet<string> Applied;
            public JobApplication Current;
            public Company Hired;
            public HireRecord Hire;
            public HireRecord FirstHire;
            public string CurrentGrade;
        }

        private bool IsSeasonFresh => _appliedThisSeason.Count == 0 && _currentGrade == null && !IsTransfer
            && !CareerFixed && CareerYears == 0 && Current == null && HiredCompany == null && Hire == null
            && FirstHire == null;

        // 지원 시즌 상태를 담아요. 이직 시즌이 한창이면 지원(Current)은 비워 담아요: 켤 때 시즌을 닫고 하던 회사를 그대로
        // 다니니 고르던 회사·코딩 테스트·면접은 이어 가지 않아요 (S12, 결정 428).
        private JobSeasonSaveData SeasonToSave()
        {
            var data = new JobSeasonSaveData
            {
                has_hired_company = HiredCompany != null,
                hired_company_grade = HiredCompany?.Grade ?? string.Empty,
                has_hire = Hire != null,
                has_first_hire = FirstHire != null,
                is_transfer = IsTransfer,
                career_fixed = CareerFixed,
                career_years = CareerYears,
                current_grade = _currentGrade ?? string.Empty,
            };
            data.applied_this_season.AddRange(_appliedThisSeason.OrderBy(grade => grade, StringComparer.Ordinal));
            data.has_current = Current != null && !(IsTransfer && Phase == JobPhase.Season);
            data.current = data.has_current ? ApplicationToSave(Current) : new JobApplicationSaveData();
            data.hire = Hire != null ? RecordToSave(Hire) : new HireRecordSaveData();
            data.first_hire = FirstHire != null ? RecordToSave(FirstHire) : new HireRecordSaveData();
            return data;
        }

        private static JobApplicationSaveData ApplicationToSave(JobApplication app)
        {
            return new JobApplicationSaveData
            {
                company_grade = app.Company.Grade,
                shown_rate = app.ShownRate,
                coding_score = app.CodingScore ?? -1,
                has_coding_test = app.CodingTest != null,
                coding_test = app.CodingTest != null ? app.CodingTest.ToSave() : new QuizSaveData(),
                has_interview = app.Interview != null,
                interview = app.Interview != null ? app.Interview.ToSave() : new QuizSaveData(),
            };
        }

        private static HireRecordSaveData RecordToSave(HireRecord record)
        {
            return new HireRecordSaveData
            {
                company_grade = record.CompanyGrade,
                company_name = record.CompanyName,
                rank = record.Rank,
                monthly_pay = record.MonthlyPay,
                age_at_hire = record.AgeAtHire,
                education = (int)record.Education,
                career = (int)record.Career,
                first_promotion_years = record.FirstPromotionYears,
                loan_balance = record.LoanBalance,
            };
        }

        // 저장한 시즌 값을 검증해 객체로 만들어요 (아무것도 바꾸지 않아요). 맞지 않으면 ArgumentException이에요.
        private static SeasonState ReadSeason(JobSaveData job)
        {
            JobSeasonSaveData data = job.season;
            CheckSeasonShape(job.phase, data);
            var state = new SeasonState
            {
                Applied = ReadApplied(data.applied_this_season),
                CurrentGrade = ReadGrade(data.current_grade, true),
                Hired = data.has_hired_company
                    ? Companies.For((Career)job.career, data.hired_company_grade) : null,
                Hire = data.has_hire ? ReadRecord(data.hire) : null,
                FirstHire = data.has_first_hire ? ReadRecord(data.first_hire) : null,
            };
            state.Current = data.has_current ? ReadApplication(data.current, (Career)job.career) : null;
            return state;
        }

        // 단계에 맞는 칸만 있어야 해요. 지원은 시즌부터(입사한 뒤에도 마지막 지원이 남아요), 이직은 시즌이나 합격 대기 중에만,
        // 합격 회사는 합격 대기부터, 입사 기록은 입사한 뒤에 있어요.
        private static void CheckSeasonShape(int phase, JobSeasonSaveData data)
        {
            bool valid = data.applied_this_season != null && data.current_grade != null && data.career_years >= 0;
            bool transferable = phase == (int)JobPhase.Season || phase == (int)JobPhase.Hired;
            bool applied = transferable || phase == (int)JobPhase.Joined;
            valid = valid && (!data.has_current || applied) && (!data.is_transfer || transferable)
                && (!applied || phase == (int)JobPhase.Season || data.has_hired_company)
                && (phase != (int)JobPhase.Joined || (data.has_first_hire && data.has_hire))
                && (phase != (int)JobPhase.NotStarted || IsUnstarted(data));
            if (!valid)
            {
                throw new ArgumentException("지원 시즌 세이브의 칸이 단계와 맞지 않아요.", nameof(data));
            }
        }

        // 시작하지 않은 판에는 시즌 값이 아무것도 없어요.
        private static bool IsUnstarted(JobSeasonSaveData data) => !data.has_current && !data.has_hired_company
            && !data.has_hire && !data.has_first_hire && !data.is_transfer && !data.career_fixed
            && data.career_years == 0 && data.applied_this_season.Count == 0;

        private static HashSet<string> ReadApplied(List<string> grades)
        {
            var applied = new HashSet<string>();
            foreach (string grade in grades)
            {
                if (!applied.Add(ReadGrade(grade, false)))
                {
                    throw new ArgumentException("이번 시즌 지원 기록에 같은 회사가 두 번 있어요: " + grade);
                }
            }

            return applied;
        }

        // 회사 등급 글자를 확인해요. 빈 글자를 허용하면 null(없음)이에요.
        private static string ReadGrade(string grade, bool allowEmpty)
        {
            if (allowEmpty && grade != null && grade.Length == 0)
            {
                return null;
            }

            return Companies.Of(grade).Grade;
        }

        private static HireRecord ReadRecord(HireRecordSaveData data)
        {
            bool valid = data != null && data.company_name != null && data.rank != null && data.monthly_pay >= 0
                && data.age_at_hire >= 0 && data.first_promotion_years >= 0 && data.loan_balance >= 0
                && Enum.IsDefined(typeof(Education), data.education) && Enum.IsDefined(typeof(Career), data.career);
            if (!valid)
            {
                throw new ArgumentException("입사 기록 세이브의 값이 맞지 않아요.", nameof(data));
            }

            return new HireRecord
            {
                CompanyGrade = ReadGrade(data.company_grade, false), CompanyName = data.company_name, Rank = data.rank,
                MonthlyPay = data.monthly_pay, AgeAtHire = data.age_at_hire, Education = (Education)data.education,
                Career = (Career)data.career, FirstPromotionYears = data.first_promotion_years,
                LoanBalance = data.loan_balance,
            };
        }

        // 필기가 있는 직업은 코딩 테스트(점수가 나온 뒤에만 면접)를, 없는 직업은 면접만 가져요. 점수는 다 푼 뒤에만 있어요.
        private static JobApplication ReadApplication(JobApplicationSaveData data, Career career)
        {
            if (!IsApplicationShaped(data, CareerTable.Of(career).CodingTest))
            {
                throw new ArgumentException("지원 세이브의 시험이 진로와 맞지 않아요.", nameof(data));
            }

            bool scored = data.coding_score >= 0;
            var app = new JobApplication
            {
                Company = Companies.For(career, data.company_grade), ShownRate = data.shown_rate,
                CodingTest = data.has_coding_test ? InterviewSession.Restore(data.coding_test) : null,
                CodingScore = scored ? data.coding_score : (int?)null,
                Interview = data.has_interview ? InterviewSession.Restore(data.interview) : null,
            };
            if (scored && !app.CodingTest.Done)
            {
                throw new ArgumentException("코딩 테스트를 다 풀지 않았는데 점수가 있어요.", nameof(data));
            }

            return app;
        }

        private static bool IsApplicationShaped(JobApplicationSaveData data, bool tested)
        {
            bool scored = data != null && data.coding_score >= 0;
            return data != null && data.shown_rate >= 0 && data.coding_score >= -1
                && data.has_coding_test == tested && (data.has_interview || tested)
                && (!scored || tested) && (!tested || scored || !data.has_interview);
        }

        private void ApplySeason(SeasonState state, JobSeasonSaveData data)
        {
            _appliedThisSeason.Clear();
            _appliedThisSeason.UnionWith(state.Applied);
            _currentGrade = state.CurrentGrade;
            IsTransfer = data.is_transfer;
            CareerFixed = data.career_fixed;
            CareerYears = data.career_years;
            Current = state.Current;
            HiredCompany = state.Hired;
            Hire = state.Hire;
            FirstHire = state.FirstHire;
        }

        /// <summary>그 진로의 일터 이름이에요 (연구원은 "큰별그룹 연구소").</summary>
        public string WorkplaceName(Company company) => company.Name + CareerTable.Of(Career).Workplace;

        private HireRecord BuildRecord(Company company)
        {
            return new HireRecord
            {
                CompanyGrade = company.Grade, CompanyName = WorkplaceName(company),
                Rank = CareerTable.Of(Career).FirstRank,
                MonthlyPay = HiringRules.StartingPay(Career, company.Grade, Education, UniversityGrade),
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
