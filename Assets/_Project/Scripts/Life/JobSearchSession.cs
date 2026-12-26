using System;
using System.Collections.Generic;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>취업 흐름의 단계예요 (취업 설계 4-1).</summary>
    public enum JobPhase
    {
        /// <summary>아직 취업을 시작하지 않았어요.</summary>
        NotStarted,
        /// <summary>해 시작: 진로 고르기(SCR-35). 남성 미필이면 병역도 여기서만 골라요 (R2).</summary>
        PickCareer,
        /// <summary>취업 준비 해의 칸 4개(1학기·여름방학·2학기·겨울방학)를 지나는 중.</summary>
        Preparing,
        /// <summary>지원 시즌 (그 해 끝, 날짜가 흐르지 않는 사건, R1).</summary>
        Season,
        /// <summary>합격해 입사 확정을 기다려요 (미필이면 병역 먼저).</summary>
        Hired,
        /// <summary>입사했어요.</summary>
        Joined,

        /// <summary>가게를 하는 중이에요 (게시판 13). 저장은 번호라 새 값은 맨 끝에만 더해요.</summary>
        Shop,
    }

    /// <summary>
    /// 졸업(대학, 또는 고교 뒤 진학 안 함) 뒤 취업 고유 상태(진로, 자격증, 연습 레벨, 스터디·정장·인턴, 병역)를 들어요.
    /// 칸 진행은 SchoolLifeSession의 취준 단계가 맡아요 (취업 설계 5장, 구현 계획 R4). 화면은 값을 읽기만 해요.
    /// </summary>
    public sealed partial class JobSearchSession : IDisposable
    {

        private readonly SchoolLifeSession _school;
        private readonly AdmissionSession _admission;
        private readonly UniversitySession _university;
        private readonly QuizBank _bank;
        private readonly IRandom _random;
        private bool _servedHere;
        private bool _attached;
        private int _practiceCarry;
        private int _certificateCarry;

        /// <summary>
        /// 고교 세션, 입학 상태, 대학 상태(대학에 안 갔으면 시작하지 않은 것이나 null), 문제 은행, 무작위 수를 받아 만들어요.
        /// 문제 은행과 무작위 수는 지원 시즌(Task 6)이 써요.
        /// </summary>
        public JobSearchSession(SchoolLifeSession school, AdmissionSession admission, UniversitySession university,
            QuizBank bank, IRandom random)
        {
            _school = school ?? throw new ArgumentNullException(nameof(school));
            _admission = admission;
            _university = university;
            _bank = bank;
            _random = random;
        }

        /// <summary>지금 단계.</summary>
        public JobPhase Phase { get; private set; } = JobPhase.NotStarted;

        /// <summary>진로를 한 번이라도 골랐는지.</summary>
        public bool HasCareer { get; private set; }

        /// <summary>고른 진로 (고르기 전에는 기본값).</summary>
        public Career Career { get; private set; }

        /// <summary>학력 (Begin에서 정해요).</summary>
        public Education Education { get; private set; }

        /// <summary>대학 등급. 4년제는 그 대학 등급, 전문대는 데이터의 "E", 고졸은 null이에요.</summary>
        public string UniversityGrade { get; private set; }

        /// <summary>시작한 취업 준비 해의 수.</summary>
        public int PrepYears { get; private set; }

        /// <summary>
        /// 다음 자격증까지 모은 자격증 공부 단계 (0~1, 2가 모이면 자격증 1개, TBD-004). 단계는 칸 날수에 비례해
        /// 쌓여서 한 해 4칸에 3단계예요 (결정 397).
        /// </summary>
        public int CertificateProgress { get; private set; }

        /// <summary>가진 자격증 수 (최대 3).</summary>
        public int Certificates { get; private set; }

        /// <summary>진로별 연습 레벨 (0~3). 진로를 바꾸면 0이에요 (설계 4-3).</summary>
        public int PracticeLevel { get; private set; }

        /// <summary>면접 스터디를 마쳐 다음 지원 시즌에 쓸 보정이 남았는지 (한 시즌만, 설계 4-2).</summary>
        public bool InterviewStudyPending { get; private set; }

        /// <summary>정장을 샀는지 (영구 +1%p).</summary>
        public bool HasSuit { get; private set; }

        /// <summary>정장 사기 (게시판 11). 한 번만이고 돈이 모자라면 false예요. 칸은 쓰지 않아요.</summary>
        public bool BuySuit()
        {
            if (HasSuit || _school.Money < SuitPrice)
            {
                return false;
            }

            _school.AddMoney(-SuitPrice);
            HasSuit = true;
            return true;
        }

        /// <summary>정장 값(원). 데이터의 "정장 사기" 줄에서 읽어요.</summary>
        public int SuitPrice => _school.FindChoice(JobPrepRules.SuitId).cost.money;

        /// <summary>인턴을 했는지 (한 번만).</summary>
        public bool InternDone { get; private set; }

        /// <summary>병역을 마쳤는지. 대학 쪽에서 마친 것도 이어받아요 (설계 6-1).</summary>
        public bool MilitaryServed => _servedHere || (UniversityStarted && _university.MilitaryServed);

        /// <summary>남성이고 병역을 아직 안 마쳤는지.</summary>
        public bool NeedsMilitary => _school.Gender == "male" && !MilitaryServed;

        /// <summary>
        /// 지금 병역을 시작할 수 있는지. 취준 중에는 해 시작(진로 고르기)에서만 돼요. 칸 도중에는 false예요 (R2).
        /// </summary>
        public bool CanServeMilitaryNow => Phase == JobPhase.PickCareer && NeedsMilitary && !_school.IsSpanRunning;

        /// <summary>그 해 칸 4개가 끝나 지원 시즌을 열 수 있는지. 조기 종료한 판은 아니에요.</summary>
        public bool SeasonReady =>
            Phase == JobPhase.Preparing && _school.IsSchoolLifeComplete && !_school.IsEarlyEnded;

        private bool UniversityStarted => _university != null && _university.Started;

        /// <summary>
        /// 취업을 시작해요. 대학을 졸업했거나 진학 안 함으로 고교(와 재수)를 끝낸 판에서 한 번만 돼요. 조기 종료한 판,
        /// 대학 도중, 고교 도중은 예외예요.
        /// </summary>
        public void Begin()
        {
            if (Phase != JobPhase.NotStarted || _school.IsEarlyEnded || !(Graduated || SkippedAfterHighSchool))
            {
                throw new InvalidOperationException("학교를 끝낸 판에서 한 번만 취업을 시작할 수 있어요.");
            }

            SetEducation();
            _school.ChoiceCompleted += OnChoiceCompleted;
            _school.SetChoiceFilter(Allowed);
            _attached = true;
            Phase = JobPhase.PickCareer;
        }

        /// <summary>
        /// 고교 세션에서 떼어 내요. 보기 완료 알림을 그만 받고 보기 거르기를 풀어요. 컨트롤러가 같은 고교 세션으로
        /// 새 판을 시작하기 전에 불러요. 여러 번 불러도 괜찮아요.
        /// </summary>
        public void Detach()
        {
            if (!_attached)
            {
                return;
            }

            _school.ChoiceCompleted -= OnChoiceCompleted;
            _school.SetChoiceFilter(null);
            _attached = false;
        }

        /// <inheritdoc />
        public void Dispose() => Detach();

        /// <summary>
        /// 사직 뒤 다시 취업을 알아봐요 (구현계획_이직휴직 C11). 입사한 뒤에만 되고, 직장 세션이 비운 보기 거르기와 칸 알림을
        /// 다시 붙여요. PickCareer에서 사직 전 진로나 자영업만 골라요 (결정 374·693). 경력 연수는 전체 근속이에요.
        /// </summary>
        public void Rejoin(int careerYears)
        {
            RequirePhase(JobPhase.Joined);
            if (careerYears < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(careerYears));
            }

            Reattach();
            CareerYears = careerYears;
            CareerFixed = true;
            FixedCareer = Career;
            InterviewStudyPending = false; // 지난 취준 해의 면접 스터디 보정은 한 시즌만이라 다시 고를 수 있어요
            _appliedThisSeason.Clear();
            Current = null; // 첫 입사 지원서가 남아 있으면 재취업 시즌의 첫 지원이 막혀요
            HiredCompany = null;
            Hire = null;
            Phase = JobPhase.PickCareer;
        }

        // 직장 세션이 떼어 낸 보기 완료 알림과 보기 거르기를 다시 붙여요 (Detach를 안 불렀으면 알림은 그대로예요).
        private void Reattach()
        {
            if (!_attached)
            {
                _school.ChoiceCompleted += OnChoiceCompleted;
                _attached = true;
            }

            _school.SetChoiceFilter(Allowed);
        }

        private bool Graduated => UniversityStarted && _university.IsGraduated;

        private bool SkippedAfterHighSchool => !UniversityStarted && _admission != null
            && _admission.Phase == AdmissionPhase.Result && _admission.SkippedCollege && _school.IsSchoolLifeComplete;

        private void SetEducation()
        {
            if (!Graduated)
            {
                Education = Education.HighSchool;
                UniversityGrade = null;
                return;
            }

            UniversityData university = _university.University;
            Education = university.junior ? Education.JuniorCollege : Education.University;
            UniversityGrade = university.grade;
        }

        /// <summary>
        /// 병역 한 해(365일)를 시작해요. 해 시작(진로 고르기)이거나, 합격한 뒤나 가게 결산(결정 697)에서 미필일 때만 돼요. 대학에 다녔으면
        /// 대학 쪽 병역으로 가서 두 곳의 기록이 같아요. 끝나면 체력 상한 +10, 병역을 마친 것이 돼요 (R2·R20).
        /// </summary>
        public SpanLoop StartMilitary()
        {
            bool waiting = (Phase == JobPhase.Hired || Phase == JobPhase.Shop)
                && NeedsMilitary && !_school.IsSpanRunning;
            if (!CanServeMilitaryNow && !waiting)
            {
                throw new InvalidOperationException("지금은 병역을 갈 수 없어요.");
            }

            if (UniversityStarted)
            {
                return _university.StartMilitaryForJobSearch();
            }

            return new SpanLoop(_school, EffectPlan.Of(UniversityRules.MilitaryPay), FinishMilitary)
            {
                Owner = SpanOwner.JobMilitary,
                LeaveKind = LeaveKind.Military,
            };
        }

        /// <summary>
        /// 저장한 취준 병역 기간을 이어 갈 루프로 되살려요 (S6·S14). 끝난 뒤 동작은 주인(<c>JobMilitary</c>)으로 다시 만든
        /// <c>FinishMilitary</c>예요. 대학에 다녔으면 병역은 대학 쪽이라(<c>UniversitySession.ResumeSpan</c>) 여기서는 안 돼요.
        /// 주인·종류가 맞지 않으면 ArgumentException, 단계(해 시작·입사 확정 전·가게)나 대학 여부가 맞지 않으면
        /// InvalidOperationException이에요 (S9).
        /// </summary>
        public SpanLoop ResumeMilitary(SpanSaveData data)
        {
            if (data == null || data.owner != (int)SpanOwner.JobMilitary || data.leave_kind != (int)LeaveKind.Military)
            {
                throw new ArgumentException("취준 병역 기간의 주인이나 종류가 저장과 맞지 않아요.", nameof(data));
            }

            if (UniversityStarted
                || (Phase != JobPhase.PickCareer && Phase != JobPhase.Hired && Phase != JobPhase.Shop))
            {
                throw new InvalidOperationException("지금 단계에서는 취준 병역을 이어 갈 수 없어요.");
            }

            return SpanLoop.Resume(_school, data, FinishMilitary);
        }

        private void FinishMilitary()
        {
            _school.RaiseMax(GaugeType.Stamina, UniversityRules.MilitaryStaminaMax);
            _servedHere = true;
        }

        /// <summary>그 직업의 여는 조건을 채웠는지예요 (게시판 13). 저장한 진로를 되살릴 때는 안 봐요.</summary>
        public bool Qualifies(Career career) =>
            !CareerTable.Of(career).FourYearOnly || Education == Education.University;

        /// <summary>조건을 채웠고 그 직업의 문제 묶음도 있어서 지금 고를 수 있는지예요. 자영업은 병역 전에도 돼요 (697).</summary>
        public bool CanChoose(Career career) => career == Career.Shop
            ? ShopUnlocked && !OwesShopMoney
            : (!CareerFixed || career == FixedCareer) && Qualifies(career) && (_bank == null || _bank.Has(career));

        /// <summary>
        /// 사직 전 진로예요 (<see cref="CareerFixed"/>일 때만 뜻이 있어요, 결정 703). 재취준 해에 자영업을 고르면
        /// <see cref="Career"/>가 바뀌어서 따로 들어요.
        /// </summary>
        public Career FixedCareer { get; private set; }

        /// <summary>남은 창업 대출과 가게 빚을 알려 줘요. 게임은 판을 만들 때 이어요. 없으면 빚이 없어요.</summary>
        public Func<long> ShopOwed { get; set; }

        /// <summary>갚을 가게 돈이 남았는지예요. 다 갚아야 다시 열어요 (결정 694).</summary>
        public bool OwesShopMoney => (ShopOwed?.Invoke() ?? 0) > 0;

        /// <summary>자영업을 고를 수 있게 열었는지예요. 게임은 판을 만들 때 열어요 (게시판 13). 저장하지 않아요.</summary>
        public bool ShopUnlocked { get; set; }

        /// <summary>가게를 연 적이 있는 판인지예요. 여는 횟수에는 제한이 없어요 (결정 696).</summary>
        public bool HadShop { get; private set; }

        /// <summary>취준 해를 마치고 가게를 여는 판으로 넘어가요. 지원 시즌은 없어요.</summary>
        public void OpenShop()
        {
            RequireShopReady();
            InterviewStudyPending = false;
            HadShop = true;
            Phase = JobPhase.Shop;
            Detach(); // 가게가 자기 보기 거르기를 붙여요
        }

        /// <summary>가게를 열 돈이 없거나 미루면 진로를 다시 골라요.</summary>
        public void PassShop()
        {
            RequireShopReady();
            InterviewStudyPending = false;
            Phase = JobPhase.PickCareer;
        }

        /// <summary>
        /// 가게를 접은 해가 끝났어요. 직장에 다닌 적 없으면 어느 진로든, 사직했으면 사직 전 진로나 자영업만 골라요
        /// (결정 655·703).
        /// </summary>
        public void LeaveShop()
        {
            RequirePhase(JobPhase.Shop);
            Reattach();
            Phase = JobPhase.PickCareer;
        }

        private void RequireShopReady()
        {
            if (!SeasonReady || Career != Career.Shop)
            {
                throw new InvalidOperationException("지금은 가게를 고를 수 없어요.");
            }
        }

        /// <summary>
        /// 진로를 고르고 취업 준비 해(칸 4개)를 시작해요. 진로 고르기에서만 돼요. 진로가 바뀌면 연습 레벨이 0이에요.
        /// 재취업(CareerFixed)에서 사직 전 진로도 자영업도 아닌 것을 고르면 ArgumentException이에요.
        /// </summary>
        public void ChooseCareer(Career career)
        {
            if (Phase != JobPhase.PickCareer || _school.IsSpanRunning)
            {
                throw new InvalidOperationException("지금은 진로를 고를 수 없어요.");
            }

            if (!CanChoose(career))
            {
                throw new ArgumentException("아직 고를 수 없는 진로예요: " + career, nameof(career));
            }

            SwitchCareer(career);
            Career = career;
            HasCareer = true;
            AddCareerChoices();
            _school.AddJobPrepYear();
            PrepYears++;
            Phase = JobPhase.Preparing;
        }

        // 진로가 바뀌면 연습이 0에서 다시 시작해요. 재취업의 진로 제한은 CanChoose가 봐요.
        private void SwitchCareer(Career career)
        {
            if (HasCareer && career != Career)
            {
                PracticeLevel = 0;
                _practiceCarry = 0; // 앞 진로의 연습 나머지는 새 진로로 넘기지 않아요
            }
        }

        private void AddCareerChoices()
        {
            _school.AddChoice(JobPrepRules.AbilityStudy(Career, Education));
            for (var i = 0; i < JobPrepRules.PracticeIds.Count; i++)
            {
                _school.AddChoice(JobPrepRules.Practice(i, Career, Education));
            }
        }

        /// <summary>
        /// 취업 준비 상태와 지원 시즌을 저장 칸에 담아요 (구현계획_저장 Task 3b, 결정 382·386). 회사 표는 데이터에서 다시
        /// 읽고, 보기 거르기·칸 알림은 <c>attached</c>만 담아 되살릴 때 다시 붙여요 (S14).
        /// </summary>
        public JobSaveData ToSave() => new JobSaveData
        {
            phase = (int)Phase,
            has_career = HasCareer,
            career = (int)Career,
            education = (int)Education,
            university_grade = UniversityGrade ?? string.Empty,
            prep_years = PrepYears,
            certificate_progress = CertificateProgress,
            certificates = Certificates,
            practice_level = PracticeLevel,
            interview_study_pending = InterviewStudyPending,
            has_suit = HasSuit,
            intern_done = InternDone,
            served_here = _servedHere,
            attached = _attached,
            practice_carry = _practiceCarry,
            certificate_carry = _certificateCarry,
            shop_had = HadShop,
            resigned_career = CareerFixed && FixedCareer != Career ? (int)FixedCareer + 1 : 0, // 0이면 career와 같아요
            season = SeasonToSave(),
            recent_questions = new List<string>(_recentQuestions),
        };

        /// <summary>
        /// 저장한 취업 준비 상태로 되살려요 (S14). 막 만든 세션에만, 학교·입시·대학이 되살아난 뒤 학교 칸 중간보다 앞에
        /// 불러요. <c>Begin()</c>은 부르지 않고(진로 고르기를 다시 열지 않아요) 진로 보기를 다시 더하고, 붙어 있었으면
        /// 칸 알림과 보기 거르기를 다시 붙여요. 값이 맞지 않으면 ArgumentException, 진행 중이거나 대학·학교 상태가 저장과
        /// 어긋나면 InvalidOperationException이고 이때 세션은 바뀌지 않아요 (S9).
        /// </summary>
        public void Restore(JobSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (!IsFresh)
            {
                throw new InvalidOperationException("진행 중인 취업 준비에는 되살릴 수 없어요.");
            }

            CheckSave(data);
            SeasonState season = ReadSeason(data);
            CheckEducationMatchesUniversity(data);
            Apply(data, season);
        }

        // 막 만든 세션인지 (Begin도, 진로도, 시즌도 아직 없어요).
        private bool IsFresh => Phase == JobPhase.NotStarted && !_attached && !HasCareer && !_servedHere
            && PrepYears == 0 && CertificateProgress == 0 && Certificates == 0 && PracticeLevel == 0
            && !InterviewStudyPending && !HasSuit && !InternDone && !HadShop
            && _practiceCarry == 0 && _certificateCarry == 0
            && UniversityGrade == null && Education == Education.HighSchool
            && _recentQuestions.Count == 0 && IsSeasonFresh;

        private static void CheckSave(JobSaveData data)
        {
            bool valid = data.season != null && data.university_grade != null
                && Enum.IsDefined(typeof(JobPhase), data.phase) && Enum.IsDefined(typeof(Career), data.career)
                && Enum.IsDefined(typeof(Education), data.education)
                && (data.education != (int)Education.HighSchool) == (data.university_grade.Length > 0)
                && data.prep_years >= 0 && data.certificates >= 0 && data.certificates <= JobPrepRules.MaxCertificates
                && data.certificate_progress >= 0 && data.certificate_progress < JobPrepRules.CertificateStepsPerCert
                && data.practice_level >= 0 && data.practice_level <= JobPrepRules.MaxPracticeLevel
                && Math.Abs(data.practice_carry) < SlotWeight.Denominator
                && Math.Abs(data.certificate_carry) < SlotWeight.Denominator
                && data.resigned_career >= 0 && data.resigned_career <= (int)Career.Shop; // 0 또는 직장 진로 + 1
            // 진로를 고른 뒤의 단계에는 진로가 있고, 시작하지 않은 판에는 붙은 것도 군 다녀온 것도 없어요.
            bool staged = data.phase == (int)JobPhase.NotStarted
                ? !data.has_career && !data.attached && !data.served_here && data.prep_years == 0
                : data.phase < (int)JobPhase.Preparing || data.has_career;
            if (!valid || !staged)
            {
                throw new ArgumentException("취업 준비 세이브의 값이 맞지 않아요.", nameof(data));
            }
        }

        // 대졸·전문대졸 판은 되살린 대학이 시작해 있고 등급·전문대 여부가 맞아야 해요 (전공 일치가 대학 전공을 읽어요).
        private void CheckEducationMatchesUniversity(JobSaveData data)
        {
            if (data.education == (int)Education.HighSchool)
            {
                return;
            }

            bool junior = data.education == (int)Education.JuniorCollege;
            if (!UniversityStarted || _university.University.grade != data.university_grade
                || _university.University.junior != junior)
            {
                throw new InvalidOperationException("취업 준비 세이브의 학력이 되살린 대학과 맞지 않아요.");
            }
        }

        private void Apply(JobSaveData data, SeasonState season)
        {
            Phase = (JobPhase)data.phase;
            HasCareer = data.has_career;
            Career = (Career)data.career;
            FixedCareer = data.resigned_career == 0 ? Career : (Career)(data.resigned_career - 1);
            Education = (Education)data.education;
            UniversityGrade = data.university_grade.Length == 0 ? null : data.university_grade;
            PrepYears = data.prep_years;
            CertificateProgress = data.certificate_progress;
            Certificates = data.certificates;
            PracticeLevel = data.practice_level;
            InterviewStudyPending = data.interview_study_pending;
            HasSuit = data.has_suit;
            InternDone = data.intern_done;
            HadShop = data.shop_had;
            _servedHere = data.served_here;
            _practiceCarry = data.practice_carry;
            _certificateCarry = data.certificate_carry;
            Remember(data.recent_questions ?? new List<string>()); // 옛 세이브에는 없어요
            ApplySeason(season, data.season);
            RestoreHooks(data);
        }

        // 진로를 골랐다면 더해 둔 보기를 다시 더하고(같은 id는 바꿔 끼워요), 붙어 있었다면 알림·거르기를 다시 붙여요.
        private void RestoreHooks(JobSaveData data)
        {
            if (HasCareer)
            {
                AddCareerChoices();
            }

            if (data.attached)
            {
                Reattach();
            }
        }

        /// <summary>지금 스펙으로 만든 합격률 계산 입력이에요. 경력 연수는 전체 근속이고 첫 취업은 0이에요 (R17).</summary>
        public HireProfile Profile()
        {
            return new HireProfile
            {
                Career = Career, Education = Education, UniversityGrade = UniversityGrade, MajorMatch = MajorMatch,
                VocationalPreferred = VocationalPreferred,
                Ability = _school.Gauges.Get(JobPrepRules.CareerAbility(Career, Education)),
                CareerYears = CareerYears, Intern = InternDone, Certificates = Certificates,
                PartTimeYear = UniversityStarted && _university.PartTimeYearTaken,
                GradeA = UniversityStarted && Education != Education.HighSchool && _university.Grade == 'A',
                InterviewStudy = InterviewStudyPending, Suit = HasSuit, PracticeLevel = PracticeLevel,
            };
        }

        // 전공 일치는 4년제(전문대 아님)에서 직업 표의 전공일 때뿐이에요 (결정 111, R16).
        private bool MajorMatch
        {
            get
            {
                if (Education != Education.University)
                {
                    return false;
                }

                return _university.Major?.id == CareerTable.Of(Career).Major;
            }
        }

        // 취업학교를 기술 70 이상으로 졸업했는지 (결정 90, R15). 자퇴하면 우대가 없어요 (결정 717).
        private bool VocationalPreferred => !_school.DroppedOut
            && _school.EnrolledSchoolId == AdmissionSession.VocationalSchoolId
            && _school.TechnicalAtGraduation >= HiringRules.VocationalTechnicalMin;

        // 취준 칸의 보기를 마쳤을 때 준비 상태를 올려요.
        private void OnChoiceCompleted(ChoiceData choice)
        {
            if (!_school.IsJobPrepPhase)
            {
                return;
            }

            if (choice.id == JobPrepRules.CertificateId)
            {
                AddCertificateSteps(SlotShare(ref _certificateCarry));
            }
            else if (IsPractice(choice.id))
            {
                PracticeLevel = Math.Min(JobPrepRules.MaxPracticeLevel, PracticeLevel + SlotShare(ref _practiceCarry));
            }
            else
            {
                MarkOneTime(choice.id); // 한 번만 하는 표시는 나누지 않아요 (달력 개편 C7)
            }
        }

        // 칸 끝에 세는 +1을 막 끝낸 칸의 날수에 비례해 나눠요 (+1·+0·+1·+1, 한 해 합 3). 나머지는 다음 칸으로 (결정 397).
        private int SlotShare(ref int carry) => SlotWeight.Apply(1, _school.CompletedSlotInYear, ref carry);

        private void AddCertificateSteps(int steps)
        {
            for (var i = 0; i < steps && Certificates < JobPrepRules.MaxCertificates; i++)
            {
                CertificateProgress++;
                if (CertificateProgress >= JobPrepRules.CertificateStepsPerCert)
                {
                    CertificateProgress = 0;
                    Certificates++;
                }
            }
        }

        private void MarkOneTime(string id)
        {
            InterviewStudyPending |= id == JobPrepRules.InterviewStudyId;
            HasSuit |= id == JobPrepRules.SuitId;
            InternDone |= id == JobPrepRules.InternId;
        }

        // 보기 거르기 (R7): 진로 전에는 진로 보기, 상한에 닿은 자격증·연습, 대기 중인 스터디, 한 번 한 인턴을 숨겨요. 정장은 회사
        // 고르기에서 바로 사서 늘 숨겨요 (게시판 11). 데이터 줄은 값과 옛 세이브의 정장 칸 때문에 남겨요.
        private bool Allowed(ChoiceData choice)
        {
            string id = choice.id;
            if (id == JobPrepRules.AbilityStudyId || IsPractice(id))
            {
                return HasCareer && (!IsPractice(id) || PracticeLevel < JobPrepRules.MaxPracticeLevel);
            }

            return id == JobPrepRules.CertificateId ? Certificates < JobPrepRules.MaxCertificates
                : id == JobPrepRules.InterviewStudyId ? !InterviewStudyPending
                : id == JobPrepRules.SuitId ? false
                : id != JobPrepRules.InternId || !InternDone;
        }

        private static bool IsPractice(string id)
        {
            for (var i = 0; i < JobPrepRules.PracticeIds.Count; i++)
            {
                if (JobPrepRules.PracticeIds[i] == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
