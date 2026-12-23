using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>지금 화면이 처리할 대학 일이에요.</summary>
    public enum CampusStep
    {
        /// <summary>없음 (바로 칸을 시작해도 돼요).</summary>
        None,
        /// <summary>한 해가 시작될 때 휴학을 제안해요.</summary>
        LeaveOffer,
        /// <summary>학기 등록금을 내요.</summary>
        TermBill,
    }

    /// <summary>휴학으로 하는 일이에요 (대학 4년 설계 4-3).</summary>
    public enum LeaveKind
    {
        /// <summary>병역 (남성만, 한 번).</summary>
        Military,
        /// <summary>어학연수.</summary>
        LanguageStudy,
        /// <summary>워킹홀리데이.</summary>
        WorkingHoliday,
        /// <summary>유학 (제안값, TBD-005).</summary>
        StudyAbroad,
        /// <summary>알바 1년.</summary>
        PartTimeYear,
    }

    /// <summary>
    /// 학기 등록금 청구서예요.
    /// </summary>
    public sealed class TermBill
    {
        /// <summary>
        /// 값을 받아 만들어요.
        /// </summary>
        public TermBill(int tuition, int scholarship, int familyHelp, int netTuition, int maxLivingLoan,
            bool mustBorrowTuition, int merit = 0)
        {
            Merit = merit;
            Tuition = tuition;
            Scholarship = scholarship;
            FamilyHelp = familyHelp;
            NetTuition = netTuition;
            MaxLivingLoan = maxLivingLoan;
            MustBorrowTuition = mustBorrowTuition;
        }

        /// <summary>등록금.</summary>
        public int Tuition { get; }
        /// <summary>국가장학금.</summary>
        public int Scholarship { get; }
        /// <summary>집에서 내 주는 돈 (결정 659).</summary>
        public int FamilyHelp { get; }
        /// <summary>바로 앞 학기가 A면 붙는 성적 장학금. 없으면 0이에요 (91차 668).</summary>
        public int Merit { get; }
        /// <summary>낼 돈 (등록금 − 국가장학금 − 집에서 주는 돈 − 성적 장학금).</summary>
        public int NetTuition { get; }
        /// <summary>받을 수 있는 생활비 대출 상한.</summary>
        public int MaxLivingLoan { get; }
        /// <summary>돈이 모자라 등록금 대출로 내야 하는지 (구현 계획 R3).</summary>
        public bool MustBorrowTuition { get; }
    }

    /// <summary>
    /// 입학한 뒤 대학 고유 상태(학기 청구, 휴학, 병역, 학자금)를 들어요. 칸 진행은 SchoolLifeSession이 계속 맡아요
    /// (구현 계획 R1). 화면은 값을 읽기만 하고, 값을 바꾸는 것은 공개 메서드만 해요.
    /// </summary>
    public sealed class UniversitySession
    {
        private const string UniversityStage = "university";

        private readonly SchoolLifeSession _school;
        private readonly AdmissionSession _admission;
        private readonly UniversityTable _table;
        private readonly FamilyEventDirector _family;
        private int _offerSlot = -1;
        private int _billSlot = -1;
        private int _refusedSlot = -1; // 휴학을 거절한 칸 (게시판 6)
        private int _gradePoints; // 학기 학점 점수 합 (게시판 22)
        private int _gradeTerms;
        private int _lastPoints; // 바로 앞 학기 점수. A면 다음 학기에 장학금이 더해져요
        private readonly List<LeaveKind> _leaveKinds = new List<LeaveKind>();

        /// <summary>
        /// 고교 세션, 입학 상태, 대학 데이터, 무작위 수를 받아 만들어요. 무작위 수는 가족 이벤트가 써요 (Task 6).
        /// </summary>
        public UniversitySession(SchoolLifeSession school, AdmissionSession admission, UniversityTable table,
            IRandom random)
        {
            _school = school;
            _admission = admission;
            _table = table;
            // 칸마다 굴리는 확률은 한 해 4칸에 맞춰 줄여서 한 해 확률을 3칸 때와 같게 해요 (결정 406).
            _family = new FamilyEventDirector(random, SlotWeight.PerSlotChance(UniversityRules.MeetChance),
                SlotWeight.PerSlotChance(UniversityRules.BreakupChance));
            _school.SlotCompleted += GradeTerm;
        }

        /// <summary>학기 칸이 끝나 학점이 매겨질 때 불러요 (학점 글자).</summary>
        public event Action<char> TermGraded;

        /// <summary>졸업 학점 글자예요. 학기를 아직 하나도 안 마쳤으면 null이에요.</summary>
        public char? Grade =>
            _gradeTerms == 0 ? (char?)null : UniversityRules.GradeLetter((double)_gradePoints / _gradeTerms);

        // 1학기·2학기 칸만 세요. 방학·휴학·계절학기는 안 세요 (게시판 22).
        private void GradeTerm(ChoiceData choice)
        {
            int inYear = (_school.SlotsDone - 1) % GameCalendar.SlotsPerYear;
            if (!Started || _school.Stage != UniversityStage || (inYear != 0 && inYear != 2))
            {
                return;
            }

            _lastPoints = UniversityRules.TermPoints(choice);
            _gradePoints += _lastPoints;
            _gradeTerms++;
            TermGraded?.Invoke(UniversityRules.GradeLetter(_lastPoints));
        }

        /// <summary>시작했는지.</summary>
        public bool Started { get; private set; }

        /// <summary>입학한 대학.</summary>
        public UniversityData University { get; private set; }

        /// <summary>입학한 전공. 전문대는 전공이 없어서 고른 진로 성향에 맞는 전공을 써요.</summary>
        public MajorData Major { get; private set; }

        /// <summary>학자금 대출 장부.</summary>
        public LoanLedger Loan { get; } = new LoanLedger();

        /// <summary>휴학한 횟수 (병역 뒤 졸업 병역은 세지 않아요).</summary>
        public int LeaveCount { get; private set; }

        /// <summary>
        /// 병역을 뺀 마지막 휴학의 이름. 없으면 null이에요. 종류를 모르는 옛 세이브의 휴학은 "휴학"이에요 (게시판 10).
        /// </summary>
        public string LastLeaveName
        {
            get
            {
                List<LeaveKind> own = _leaveKinds.Where(kind => kind != LeaveKind.Military).ToList();
                return own.Count > 0 ? UniversityRules.LeaveName(own[own.Count - 1])
                    : UnknownOwnLeaves > 0 ? "휴학" : null;
            }
        }

        // 종류를 모르는 휴학 가운데 병역이 아닌 수예요. 옛 세이브는 병역을 마쳤으면 그중 하나를 병역으로 쳐요 (게시판 10).
        private int UnknownOwnLeaves => LeaveCount - _leaveKinds.Count
            - (MilitaryServed && !_leaveKinds.Contains(LeaveKind.Military) ? 1 : 0);

        /// <summary>알바 1년 휴학을 한 적이 있는지. 취업 합격률의 경력으로 쳐요 (게시판 23).</summary>
        public bool PartTimeYearTaken => _leaveKinds.Contains(LeaveKind.PartTimeYear);

        /// <summary>병역을 마쳤는지.</summary>
        public bool MilitaryServed { get; private set; }

        /// <summary>지금 연애 중인지.</summary>
        public bool Dating => _family.Dating;

        /// <summary>지금까지 헤어진 횟수.</summary>
        public int Breakups => _family.Breakups;

        /// <summary>대학을 끝까지 다녔는지. 조기 종료한 판은 아니에요. 취준 해를 더해도 true로 남아요 (취업 구현 계획 R4).</summary>
        public bool IsGraduated => Started && _school.UniversityComplete && !_school.IsEarlyEnded;

        /// <summary>졸업했는데 병역이 남은 남성인지.</summary>
        public bool NeedsMilitary => IsGraduated && IsMale && !MilitaryServed;

        private bool IsMale => _school.Gender == "male";

        /// <summary>
        /// 입학한 판에서 대학을 시작해요. 진학하지 않았거나 불합격이면 예외예요.
        /// </summary>
        public void Begin()
        {
            bool enrolled = _admission.Phase == AdmissionPhase.Result && !_admission.SkippedCollege
                && _admission.EnrolledUniversityId != null;
            if (!enrolled || Started)
            {
                throw new InvalidOperationException("입학한 판에서 한 번만 대학을 시작할 수 있어요.");
            }

            University = _table.universities.First(u => u.id == _admission.EnrolledUniversityId);
            Major = FindMajor();
            _school.BeginUniversity(University.junior ? UniversityRules.JuniorYears : UniversityRules.CollegeYears);
            ApplyCampus();
            Started = true;
        }

        /// <summary>
        /// 그 칸(한 해 안 번호)에 캠퍼스(학교)가 그 보기를 내놓는지 (결정 394). 겨울방학 칸의 캠퍼스 보기는 계절학기뿐이고,
        /// 그 밖의 칸에는 계절학기가 안 나와요. 캠퍼스가 아닌 곳(집·학원·놀이터)의 보기는 늘 그대로예요.
        /// </summary>
        public bool CampusAllows(ChoiceData choice, int slotInYear)
        {
            bool winter = slotInYear == GameCalendar.WinterSlot;
            if (choice.id == UniversityRules.SeasonalTermId)
            {
                return winter;
            }

            return !(winter && Places.Of(choice) == Place.School);
        }

        /// <summary>
        /// 지금 처리할 일을 돌려줘요. 한 해의 첫 칸에는 휴학 제안(첫해와 거절한 다음 해, 두 번 쉬었으면 건너뜀), 학기 칸(한 해 칸 4개 중
        /// 1학기·2학기)의 시작에는 등록금이 와요. 여름방학·겨울방학 칸에는 청구가 없어요 (결정 394). 끝났거나 조기
        /// 종료한 판은 늘 None이에요. 값은 바꾸지 않아요.
        /// </summary>
        public CampusStep NextStep()
        {
            if (!Started || _school.Stage != UniversityStage || _school.IsEarlyEnded || _school.IsSchoolLifeComplete
                || _school.IsSpanRunning)
            {
                return CampusStep.None; // 취준 중에는 늘 None이에요 (휴학·등록금 없음, 취업 구현 계획 R4)
            }

            int slot = _school.SlotsDone;
            int inYear = slot % GameCalendar.SlotsPerYear;
            if (CanTakeLeave && AsksLeave(slot))
            {
                return CampusStep.LeaveOffer;
            }

            bool termStart = inYear == 0 || inYear == 2;
            return termStart && _billSlot != slot ? CampusStep.TermBill : CampusStep.None;
        }

        // 휴학할 수 있는 때: 해의 첫 칸에서 등록금을 내기 전, 그 칸에 아직 정하지 않았고 횟수가 남았을 때예요.
        private bool CanTakeLeave
        {
            get
            {
                bool studying = Started && _school.Stage == UniversityStage && !_school.IsEarlyEnded
                    && !_school.IsSchoolLifeComplete && !_school.IsSpanRunning;
                int slot = _school.SlotsDone;
                return studying && slot % GameCalendar.SlotsPerYear == 0 && _offerSlot != slot && _billSlot != slot
                    && LeaveCount < UniversityRules.MaxLeaves;
            }
        }

        // 휴학은 첫해에 묻지 않고, 거절하면 한 해 쉬었다 물어요 (게시판 6).
        private bool AsksLeave(int slot) => slot >= _school.HighSchoolSlots + GameCalendar.SlotsPerYear
            && (_refusedSlot < 0 || slot - _refusedSlot >= 2 * GameCalendar.SlotsPerYear);

        private void RequireLeaveTime()
        {
            if (!CanTakeLeave)
            {
                throw new InvalidOperationException("지금은 휴학을 정할 때가 아니에요.");
            }
        }

        /// <summary>
        /// 이번 학기 청구서예요.
        /// </summary>
        public TermBill CurrentBill()
        {
            int scholarship = UniversityRules.ScholarshipPerTerm(_school.WealthTier);
            int rest = Math.Max(0, UniversityRules.TuitionPerTerm - scholarship);
            int family = UniversityRules.FamilyHelp(_school.WealthTier, rest);
            // 집에서 주는 몫을 먼저 빼고, 성적 장학금은 남은 돈까지만 붙어요 (결정 659·668).
            int merit = _lastPoints == UniversityRules.GradeAPoints
                ? Math.Min(UniversityRules.MeritScholarship, rest - family)
                : 0;
            int net = rest - family - merit;
            return new TermBill(UniversityRules.TuitionPerTerm, scholarship, family, net,
                UniversityRules.LivingLoanPerTerm, net > 0 && _school.Money < net, // 낼 돈이 없으면 빚이 있어도 빌리지 않아요
                merit: merit);
        }

        /// <summary>
        /// 등록금을 내요. 대출로 내거나 현금이 모자라면 낼 돈을 학자금으로 받아요 (돈은 그대로, 구현 계획 R3).
        /// 생활비 대출을 받으면 돈이 그만큼 늘어요.
        /// </summary>
        public void SettleTerm(bool borrowTuition, bool borrowLiving)
        {
            TermBill bill = DueBill();
            if (borrowTuition || bill.MustBorrowTuition)
            {
                Loan.Borrow(bill.NetTuition);
            }
            else
            {
                _school.AddMoney(-bill.NetTuition);
            }

            FinishTerm(bill, borrowLiving);
        }

        private TermBill DueBill()
        {
            if (NextStep() != CampusStep.TermBill)
            {
                throw new InvalidOperationException("지금은 등록금을 낼 때가 아니에요.");
            }

            return CurrentBill();
        }

        private void FinishTerm(TermBill bill, bool borrowLiving)
        {
            if (borrowLiving)
            {
                Loan.Borrow(bill.MaxLivingLoan);
                _school.AddMoney(bill.MaxLivingLoan);
            }

            _billSlot = _school.SlotsDone;
        }

        /// <summary>
        /// 섞어 내기: 가진 돈을 먼저 내고 모자란 만큼만 대출로 내요 (게시판 21). 낼 돈보다 적게 가졌을 때의 선택이에요.
        /// </summary>
        public void SettleTermMixed(bool borrowLiving)
        {
            TermBill bill = DueBill();
            int cash = (int)Math.Max(0L, Math.Min(_school.Money, bill.NetTuition));
            _school.AddMoney(-cash);
            if (bill.NetTuition > cash)
            {
                Loan.Borrow(bill.NetTuition - cash);
            }

            FinishTerm(bill, borrowLiving);
        }

        /// <summary>
        /// 지금 고를 수 있는 휴학 종류예요. 병역은 남성이고 아직 안 갔을 때만, 어학연수·유학은 돈이 있을 때만 있어요.
        /// </summary>
        public IReadOnlyList<LeaveKind> LeaveOptions()
        {
            var options = new List<LeaveKind>();
            if (IsMale && !MilitaryServed)
            {
                options.Add(LeaveKind.Military);
            }

            if (_school.Money >= UniversityRules.LanguageStudyCost)
            {
                options.Add(LeaveKind.LanguageStudy);
            }

            options.Add(LeaveKind.WorkingHoliday);
            if (_school.Money >= UniversityRules.StudyAbroadCost)
            {
                options.Add(LeaveKind.StudyAbroad);
            }

            options.Add(LeaveKind.PartTimeYear);
            return options;
        }

        /// <summary>
        /// 휴학해요. 휴학 제안 때만 되고, 한 해(365일)를 남김없이 곧바로 지나 끝낸 결과가 돼요. 칸은 쓰지 않아요
        /// (구현 계획 R7). StartLeave로 시작해 모든 날을 지난 것과 같아요.
        /// </summary>
        public void TakeLeave(LeaveKind kind) => StartLeave(kind).RunToEnd();

        /// <summary>
        /// 휴학 한 해를 시작해요 (하루 흐름 R3). 돌려준 진행자가 365일을 하루씩 지나며 효과를 쌓고, 마지막 날이 지나면
        /// 휴학 횟수·병역·휴학 해를 지금까지와 똑같이 처리해요. 그동안 NextStep은 None이에요.
        /// </summary>
        public SpanLoop StartLeave(LeaveKind kind)
        {
            RequireLeaveTime();
            if (!LeaveOptions().Contains(kind))
            {
                throw new ArgumentException("지금 고를 수 없는 휴학이에요.", nameof(kind));
            }

            var span = new SpanLoop(_school, LeavePlan(kind), () => FinishLeave(kind, true))
            {
                Owner = SpanOwner.UniversityLeave,
                LeaveKind = kind,
            };
            _offerSlot = _school.SlotsDone;
            return span;
        }

        /// <summary>
        /// 휴학 제안을 거절하고 그대로 다녀요.
        /// </summary>
        public void DeclineLeave()
        {
            RequireLeaveTime();
            _offerSlot = _refusedSlot = _school.SlotsDone;
        }

        /// <summary>
        /// 졸업한 뒤 남은 병역을 다녀와요. 남성이고 미필일 때 한 번만 돼요. StartMilitaryService로 모든 날을 지난 것과 같아요.
        /// </summary>
        public void ServeMilitary() => StartMilitaryService().RunToEnd();

        /// <summary>
        /// 졸업한 뒤 남은 병역 한 해를 시작해요 (하루 흐름 R3). 마지막 날이 지나야 병역을 마친 것이 돼요.
        /// 취준 해를 한 번이라도 더한 뒤에는 늘 못 가요. 그때 병역은 JobSearchSession.StartMilitary(해 시작이나
        /// 합격 뒤 입사 확정 전)로만 가요 (취업 구현 계획 R2, POP-20).
        /// </summary>
        public SpanLoop StartMilitaryService()
        {
            if (_school.IsJobPrepPhase)
            {
                throw new InvalidOperationException("지금은 병역을 갈 수 없어요.");
            }

            return StartMilitaryForJobSearch();
        }

        // 병역 한 해를 시작해요. 취준 중에는 JobSearchSession이 언제 갈 수 있는지를 먼저 확인하고 불러요.
        internal SpanLoop StartMilitaryForJobSearch()
        {
            if (!NeedsMilitary || _school.IsSpanRunning)
            {
                throw new InvalidOperationException("지금은 병역을 갈 수 없어요.");
            }

            return new SpanLoop(_school, LeavePlan(LeaveKind.Military), () => FinishLeave(LeaveKind.Military, false))
            {
                Owner = SpanOwner.UniversityMilitary,
                LeaveKind = LeaveKind.Military,
            };
        }

        /// <summary>
        /// 대학 상태를 저장 칸에 담아요 (구현계획_저장 Task 3a). 대학·전공은 id만 담고, 대학이 더한 보기·거르기와 등록금
        /// 계산 값은 담지 않아요(되살릴 때 다시 붙이고 다시 계산해요). 연애·이별도 같이 담아요. 학자금 장부는 직장이 같은
        /// 객체를 받아서 <c>LoanSection</c>이 따로 한 번만 담아요.
        /// </summary>
        public UniversitySaveData ToSave()
        {
            return new UniversitySaveData
            {
                started = Started,
                university_id = University?.id ?? string.Empty,
                major_id = Major?.id ?? string.Empty,
                leave_count = LeaveCount,
                leave_kinds = _leaveKinds.ConvertAll(kind => (int)kind),
                military_served = MilitaryServed,
                offer_slot = _offerSlot,
                refused_slot = _refusedSlot,
                bill_slot = _billSlot,
                grade_points = _gradePoints,
                grade_terms = _gradeTerms,
                grade_last = _lastPoints,
                dating = Dating,
                breakups = Breakups,
            };
        }

        /// <summary>
        /// 저장한 대학 상태로 되살려요 (S14). 막 만든 세션에만, 학교·입시가 되살아난 뒤에 불러요. <c>Begin()</c>은 부르지
        /// 않고(대학 해를 다시 열지 않아요) 대학·전공을 표에서 id로 찾아, 시작했으면 전공 공부·계절 학기 보기와 칸 거르기를
        /// 다시 붙여요. 값이 맞지 않으면 ArgumentException, 진행 중이거나 학교가 대학 단계가 아니면 InvalidOperationException
        /// 이고 이때 세션은 바뀌지 않아요 (S9).
        /// </summary>
        public void Restore(UniversitySaveData data)
        {
            CheckRestorable(data);
            if (!data.started)
            {
                return;
            }

            University = _table.universities.First(u => u.id == data.university_id);
            Major = _table.majors.First(m => m.id == data.major_id);
            ApplyCampus();
            Started = true;
            LeaveCount = data.leave_count;
            // 면접 질문에만 쓰는 값이라 이상한 값은 예외 없이 버려요 (판을 잃지 않게, S9). 옛 세이브에는 없어요.
            _leaveKinds.AddRange((data.leave_kinds ?? new List<int>())
                .Where(kind => Enum.IsDefined(typeof(LeaveKind), kind)).Select(kind => (LeaveKind)kind));
            MilitaryServed = data.military_served;
            _offerSlot = data.offer_slot;
            _refusedSlot = data.refused_slot;
            _billSlot = data.bill_slot;
            // 학점은 덤이라 이상한 값은 버리고 0부터 다시 세요. 옛 세이브도 불러온 뒤 학기부터 세요.
            _gradeTerms = Math.Max(0, data.grade_terms);
            _gradePoints = _gradeTerms > 0 ? Math.Max(0, data.grade_points) : 0;
            _lastPoints = Math.Max(0, data.grade_last);
            _family.Restore(data.dating, data.breakups);
        }

        private void CheckRestorable(UniversitySaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (Started || LeaveCount != 0 || MilitaryServed || _offerSlot != -1 || _billSlot != -1 || Dating
                || Breakups != 0)
            {
                throw new InvalidOperationException("진행 중인 대학에는 되살릴 수 없어요.");
            }

            CheckSave(data);
        }

        // 시작하지 않은 대학은 다른 값이 모두 기본값이어야 하고, 시작했으면 표에 있는 대학·전공과 대학 단계의 학교가 있어야 해요.
        private void CheckSave(UniversitySaveData data)
        {
            bool counted = data.leave_count >= 0 && data.leave_count <= UniversityRules.MaxLeaves && data.breakups >= 0
                && data.offer_slot >= -1 && data.bill_slot >= -1 && data.refused_slot >= -1;
            bool fresh = data.leave_count == 0 && !data.military_served && data.offer_slot == -1
                && data.bill_slot == -1 && data.refused_slot == -1 && !data.dating && data.breakups == 0
                && string.IsNullOrEmpty(data.university_id) && string.IsNullOrEmpty(data.major_id);
            bool known = _table.universities.Any(u => u.id == data.university_id)
                && _table.majors.Any(m => m.id == data.major_id);
            if (!counted || (data.started ? !known : !fresh))
            {
                throw new ArgumentException("대학 세이브의 값이 맞지 않아요.", nameof(data));
            }

            if (data.started && !_school.IsUniversityPhase)
            {
                throw new InvalidOperationException("학교 세션이 대학 단계가 아니라 대학을 되살릴 수 없어요.");
            }
        }

        // 대학이 더하는 칸 보기(전공 공부·계절 학기)와 캠퍼스 거르기를 붙여요 (Begin과 Restore가 같이 써요).
        private void ApplyCampus()
        {
            _school.AddChoice(UniversityRules.MajorStudy(University, Major));
            _school.AddChoice(UniversityRules.SeasonalTerm(University, Major));
            _school.SetSlotChoiceFilter(CampusAllows);
        }

        /// <summary>
        /// 저장한 휴학·병역 기간을 이어 갈 루프로 되살려요 (S6·S14). 끝난 뒤 동작은 주인으로 다시 만들어요:
        /// 대학 휴학은 <c>FinishLeave(kind, true)</c>, 대학 병역은 <c>FinishLeave(Military, false)</c>예요. 시작하지 않은
        /// 대학이거나 이 대학의 주인이 아니면 InvalidOperationException·ArgumentException이에요 (S9).
        /// </summary>
        public SpanLoop ResumeSpan(SpanOwner owner, LeaveKind kind, SpanSaveData data)
        {
            if (!Started)
            {
                throw new InvalidOperationException("시작하지 않은 대학은 기간을 이어 갈 수 없어요.");
            }

            bool military = owner == SpanOwner.UniversityMilitary;
            bool mine = military || owner == SpanOwner.UniversityLeave;
            bool kindOk = Enum.IsDefined(typeof(LeaveKind), kind) && (!military || kind == LeaveKind.Military);
            if (data == null || !mine || !kindOk
                || data.owner != (int)owner || data.leave_kind != (int)kind)
            {
                throw new ArgumentException("이 대학의 기간 주인이나 종류가 저장과 맞지 않아요.", nameof(owner));
            }

            return SpanLoop.Resume(_school, data, () => FinishLeave(kind, !military));
        }

        /// <summary>
        /// 가족 이벤트를 한 번 굴리고 멘탈에 반영해요. 대학이 아니거나(취준 중 포함) 조기 종료한 판에서는 굴리지 않아요.
        /// </summary>
        public FamilyEvent RollFamily(bool hold = false, double breakupFactor = 1.0)
        {
            if (!Started || _school.Stage != UniversityStage || _school.IsEarlyEnded)
            {
                return FamilyEvent.None;
            }

            FamilyEvent result = _family.Roll(hold, breakupFactor);
            if (result == FamilyEvent.MetPartner)
            {
                _school.AddGauge(GaugeType.Mental, UniversityRules.MetPartnerMental);
            }
            else if (result == FamilyEvent.BrokeUp)
            {
                _school.AddGauge(GaugeType.Mental, UniversityRules.BreakupMental);
            }

            return result;
        }

        /// <summary>대학에서 사귄 상대와 헤어져요 (위기 결판, 게시판 3-3-2). 졸업 뒤 취업 전에도 돼요.</summary>
        public void BreakUpPartner()
        {
            _family.BreakUp();
            _school.AddGauge(GaugeType.Mental, UniversityRules.BreakupMental);
        }

        /// <summary>[괜찮아요]: 사귀지 않고, 만났을 때 오른 멘탈을 되돌려요 (게시판 3-3-1).</summary>
        public void DeclinePartner(int gained)
        {
            _family.Decline();
            _school.AddGauge(GaugeType.Mental, -gained);
        }

        // 휴학 한 해 동안 쌓을 게이지·돈 변화 합이에요 (예전에 즉시 적용하던 값과 같아요).
        private static EffectPlan LeavePlan(LeaveKind kind)
        {
            return kind switch
            {
                LeaveKind.Military => EffectPlan.Of(UniversityRules.MilitaryPay),
                LeaveKind.LanguageStudy => EffectPlan.Of(GaugeType.Language, UniversityRules.LanguageStudyGain,
                    -UniversityRules.LanguageStudyCost),
                LeaveKind.WorkingHoliday => EffectPlan.Of(GaugeType.Language, UniversityRules.WorkingHolidayGain,
                    UniversityRules.WorkingHolidayPay),
                LeaveKind.StudyAbroad => EffectPlan.Of(GaugeType.Language, UniversityRules.StudyAbroadGain,
                    -UniversityRules.StudyAbroadCost),
                _ => EffectPlan.Of(GaugeType.Stamina, UniversityRules.PartTimeYearStamina,
                    UniversityRules.PartTimeYearPay),
            };
        }

        // 마지막 날이 지나 세션이 기간을 끝낸 뒤(게이지·돈·휴학 해) 대학 쪽 기록을 처리해요.
        private void FinishLeave(LeaveKind kind, bool countsAsLeave)
        {
            if (kind == LeaveKind.Military)
            {
                _school.RaiseMax(GaugeType.Stamina, UniversityRules.MilitaryStaminaMax);
                MilitaryServed = true;
            }

            if (countsAsLeave)
            {
                LeaveCount++;
                _leaveKinds.Add(kind);
            }
        }

        // 전문대는 전공이 없어서(진로 성향만 있어서) 성향에 맞는 전공으로 전공 공부 보기를 만들어요 (제안).
        private MajorData FindMajor()
        {
            if (_admission.EnrolledMajorId != null)
            {
                return _table.majors.First(m => m.id == _admission.EnrolledMajorId);
            }

            string track = _admission.Track;
            return _table.majors.FirstOrDefault(m => m.track == track) ?? _table.majors[0];
        }
    }
}
