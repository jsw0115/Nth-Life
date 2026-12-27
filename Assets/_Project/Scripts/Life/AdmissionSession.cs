using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>졸업 뒤 흐름의 단계예요 (수능·대학 입학 설계 4-1).</summary>
    public enum AdmissionPhase
    {
        /// <summary>진로 성향을 고르는 중.</summary>
        PickTrack,
        /// <summary>수능 결과를 보는 중.</summary>
        ExamResult,
        /// <summary>전공과 대학을 고르는 중.</summary>
        PickPath,
        /// <summary>재수 해를 마을에서 보내는 중.</summary>
        Retake,
        /// <summary>입학 결과를 보는 중 (진학 안 함 포함).</summary>
        Result,
        /// <summary>수능을 영역마다 보는 중 (게시판 14). 정수로 저장해서 맨 끝에 있어요.</summary>
        Exam,
        /// <summary>대학 학과 면접을 보는 중 (SCR-31, 결정 730). 정수로 저장해서 맨 끝에 더해요.</summary>
        Interview,
    }

    /// <summary>
    /// 전공 하나의 지원 정보예요. 예체능은 실기를 섞은 점수와 예체능 컷으로 등급을 정해요 (결정 89·108).
    /// </summary>
    public sealed class MajorOption
    {
        /// <summary>전공.</summary>
        public MajorData Major { get; set; }
        /// <summary>이 전공으로 지원할 때의 점수.</summary>
        public double Score { get; set; }
        /// <summary>이 전공으로 지원할 때의 등급.</summary>
        public string Grade { get; set; }
        /// <summary>학교의 대입 가산 (합격률 %p).</summary>
        public int Bonus { get; set; }
        /// <summary>지원할 수 있는 4년제 대학.</summary>
        public IReadOnlyList<UniversityData> Universities { get; set; }
    }

    /// <summary>
    /// 지원 한 번의 결과예요.
    /// </summary>
    public sealed class ApplyResult
    {
        /// <summary>합격했는지.</summary>
        public bool Admitted { get; set; }
        /// <summary>합격률(%).</summary>
        public int Odds { get; set; }
        /// <summary>가산과 답 보정을 더하기 전의 기본 합격률(%).</summary>
        public int BaseOdds { get; set; }
        /// <summary>학과 면접 답이 바꾼 값(%p).</summary>
        public int AnswerAdjust { get; set; }
        /// <summary>더해진 대입 가산(%p).</summary>
        public int Bonus { get; set; }
        /// <summary>지원한 대학.</summary>
        public string UniversityId { get; set; }
        /// <summary>지원한 전공 (전문대는 null).</summary>
        public string MajorId { get; set; }
    }

    /// <summary>
    /// 고교 졸업 뒤 수능·대학 입학을 진행해요. 화면은 값을 읽기만 하고, 값을 바꾸는 것은 공개 메서드만 해요.
    /// </summary>
    public sealed partial class AdmissionSession
    {
        private readonly SchoolLifeSession _school;
        private readonly SchoolSystem _schools;
        private readonly UniversityTable _table;
        private readonly UniversitySystem _universities;
        private readonly IRandom _random;
        private readonly IRandom _delegateRandom; // [맡기기] 놀이 점수는 합격 판정과 따로 뽑아요 (91차 670)
        private int _delegatePlay; // 이 시험에 뽑은 맡기기 놀이 점수. 0이면 아직이에요
        private int _examCuts = SuneungRules.NewestCuts; // 보는 중인 시험을 매길 컷 버전
        private readonly HashSet<string> _rejected = new HashSet<string>();
        private readonly List<int> _examScores = new List<int>();

        /// <summary>
        /// 끝난(또는 곧 끝날) 고교 세션과 데이터, 무작위 수를 받아 만들어요. delegateRandom은 [맡기기] 점수를 뽑는 무작위예요.
        /// </summary>
        public AdmissionSession(SchoolLifeSession school, SchoolTable schools, UniversityTable universities,
            IRandom random, IRandom delegateRandom = null)
        {
            _delegateRandom = delegateRandom ?? random;
            _school = school;
            _schools = new SchoolSystem(schools);
            _table = universities;
            _universities = new UniversitySystem(universities);
            _random = random;
        }

        /// <summary>지금 단계.</summary>
        public AdmissionPhase Phase { get; private set; } = AdmissionPhase.PickTrack;

        /// <summary>고른 진로 성향 (고르기 전에는 null).</summary>
        public string Track { get; private set; }

        /// <summary>가장 최근에 본 수능 결과 (보기 전에는 null).</summary>
        public SuneungResult Exam { get; private set; }

        /// <summary>수능을 보는 중에 끝낸 영역의 점수예요. 국어부터 차례로 들어 있어서 수가 곧 지금 볼 영역이에요.</summary>
        public IReadOnlyList<int> ExamScores => _examScores;

        /// <summary>재수한 횟수.</summary>
        public int RetakeCount { get; private set; }

        /// <summary>재수할 수 있는 횟수예요 (결정 728, 인생 초안 2-2). 자퇴생의 [한 해 더]는 세지 않아요 (결정 720).</summary>
        public const int MaxRetakes = 2;

        /// <summary>앞으로 재수할 수 있는 횟수예요. 한도가 없던 때의 세이브가 한도를 넘었으면 0이에요.</summary>
        public int RetakesLeft => Math.Max(0, MaxRetakes - RetakeCount);

        /// <summary>지금 재수를 시작할 수 있는지 (전공·대학 고르기이고 횟수가 남았어요).</summary>
        public bool CanRetake => Phase == AdmissionPhase.PickPath && RetakesLeft > 0;

        /// <summary>입학한 대학 id (진학 안 함이면 null).</summary>
        public string EnrolledUniversityId { get; private set; }

        /// <summary>입학한 전공 id (전문대·진학 안 함이면 null).</summary>
        public string EnrolledMajorId { get; private set; }

        /// <summary>진학 안 함을 골랐는지.</summary>
        public bool SkippedCollege { get; private set; }

        /// <summary>취업학교 id예요 (결정 90).</summary>
        public const string VocationalSchoolId = "school_vocational_high";

        /// <summary>고3 겨울에 수능 없이 바로 취업 준비로 갈 수 있는지예요. 취업학교와 자퇴한 판이에요 (게시판 82, 결정 94).</summary>
        public bool CanGoStraightToWork => Phase == AdmissionPhase.PickTrack && RetakeCount == 0
            && _school.IsSchoolLifeComplete && !_school.IsEarlyEnded
            && (_school.DroppedOut || _school.EnrolledSchoolId == VocationalSchoolId);

        /// <summary>수능 없이 입학 결과(진학 안 함)로 가요 (게시판 82).</summary>
        public void GoStraightToWork()
        {
            if (!CanGoStraightToWork)
            {
                throw new InvalidOperationException("지금은 바로 취업할 수 없어요.");
            }

            SkippedCollege = true;
            Phase = AdmissionPhase.Result;
        }

        /// <summary>전문대에 떨어졌는지. 재수 전까지 다시 지원할 수 없어요 (화면 명세 11-3, 결정 254).</summary>
        public bool JuniorCollegeRejected => _rejected.Contains(RejectKey(_universities.JuniorCollege.id, null));

        /// <summary>
        /// 가장 높은 능력치로 정한 기본 진로 성향이에요. 언어는 문과, 미술·운동은 예체능, 그 밖은 이과예요 (설계 4-3).
        /// </summary>
        public string DefaultTrack()
        {
            GaugeType top = _school.Gauges.HighestAbility();
            if (top == GaugeType.Language)
            {
                return SuneungRules.Humanities;
            }

            return top == GaugeType.Art || top == GaugeType.Sports ? SuneungRules.Arts : SuneungRules.Science;
        }

        /// <summary>한 영역의 놀이를 시작할 수 있는 횟수 (게시판 14, 초안). 도중에 꺼지면 한 번 더 풀어요.</summary>
        public const int MaxAreaStarts = 2;

        /// <summary>지금 영역의 놀이를 시작하고도 못 끝낸 횟수예요. 영역을 끝내면 0이에요.</summary>
        public int AreaStarts { get; private set; }

        /// <summary>지금 영역의 놀이를 시작했다고 적어요. 저장은 부른 쪽이 해요.</summary>
        public void StartArea()
        {
            RequirePhase(AdmissionPhase.Exam);
            AreaStarts++;
        }

        /// <summary>진로 성향을 고르고 네 영역을 모두 맡겨서 수능을 봐요.</summary>
        public void ChooseTrack(string track)
        {
            StartExam(track);
            for (int area = 0; area < SuneungRules.Areas; area++)
            {
                FinishArea(area, null);
            }
        }

        /// <summary>진로 성향을 고르고 수능을 시작해요. 영역은 국어부터 <see cref="FinishArea"/>로 하나씩 끝내요 (게시판 14).</summary>
        public void StartExam(string track)
        {
            if (Phase != AdmissionPhase.PickTrack || !_school.IsSchoolLifeComplete || _school.IsEarlyEnded)
            {
                throw new InvalidOperationException("지금은 수능을 볼 수 없어요.");
            }

            SuneungSystem.CheckTrack(track);
            Track = track;
            _examScores.Clear();
            _delegatePlay = 0;
            _examCuts = SuneungRules.NewestCuts;
            Phase = AdmissionPhase.Exam;
        }

        // 맡긴 영역의 놀이 점수는 시험마다 한 번만 뽑아요 (91차 670). 뽑아 둔 값은 저장해서 다시 켜도 같아요.
        private int DelegatedPlay()
        {
            if (_delegatePlay == 0)
            {
                _delegatePlay = SuneungSystem.DrawPlay(_delegateRandom);
            }

            return _delegatePlay;
        }

        /// <summary>
        /// 지금 영역을 끝내요. play는 직접 푼 점수(0~100)이고 null이면 맡긴 거예요. 끝낸 영역은 다시 못 해서, 지금 영역이 아니면
        /// 아무것도 바꾸지 않고 예외예요. 네 영역이 끝나면 점수와 등급을 매기고 수능 결과로 넘어가요.
        /// </summary>
        public void FinishArea(int area, int? play)
        {
            RequirePhase(AdmissionPhase.Exam);
            if (area != _examScores.Count)
            {
                throw new InvalidOperationException("지금 볼 영역이 아니에요.");
            }

            _examScores.Add(SuneungSystem.AreaScore(_school.Gauges, Track, area, play ?? DelegatedPlay()));
            AreaStarts = 0;
            if (_examScores.Count == SuneungRules.Areas)
            {
                Exam = SuneungSystem.Grade(Track, _examScores, _examCuts);
                _examScores.Clear();
                Phase = AdmissionPhase.ExamResult;
            }
        }

        /// <summary>
        /// 수능 결과를 보고 전공·대학 고르기로 넘어가요.
        /// </summary>
        public void ContinueToPath()
        {
            RequirePhase(AdmissionPhase.ExamResult);
            Phase = AdmissionPhase.PickPath;
        }

        /// <summary>
        /// 전공별 등급과 지원 가능한 대학을 돌려줘요.
        /// </summary>
        public IReadOnlyList<MajorOption> MajorOptions()
        {
            RequirePhase(AdmissionPhase.PickPath);
            return Options(Exam, _rejected);
        }

        /// <summary>
        /// 4년제 대학과 전공에 면접 없이 지원해요. 합격하면 입학 결과로 가고, 불합격이면 고르기에 남아요. 화면은 학과 면접
        /// (<see cref="BeginInterview"/>)을 쓰고, 이 메서드는 면접 문제가 없을 때 써요.
        /// </summary>
        public ApplyResult Apply(string universityId, string majorId)
        {
            RequirePhase(AdmissionPhase.PickPath);
            return Decide(ApplicationFor(universityId, majorId, MajorOptions()), 0);
        }

        /// <summary>
        /// 전문대에 면접 없이 지원해요 (모두에게 열려 있어요).
        /// </summary>
        public ApplyResult ApplyJuniorCollege()
        {
            RequireJuniorOpen();
            return Decide(JuniorApplication(Exam), 0);
        }

        /// <summary>
        /// 진학하지 않고 바로 입학 결과(진학 안 함)로 가요 (결정 110).
        /// </summary>
        public void SkipCollege()
        {
            RequirePhase(AdmissionPhase.PickPath);
            SkippedCollege = true;
            EnrolledUniversityId = null;
            EnrolledMajorId = null;
            Phase = AdmissionPhase.Result;
        }

        /// <summary>
        /// 재수를 시작해요. 고교 세션에 한 해를 더하고 마을에서 보내요 (결정 126). 횟수를 다 썼으면 예외예요 (결정 728).
        /// </summary>
        public void StartRetake()
        {
            RequirePhase(AdmissionPhase.PickPath);
            if (RetakesLeft == 0)
            {
                throw new InvalidOperationException($"재수는 {MaxRetakes}번까지만 할 수 있어요.");
            }

            _school.AddRetakeYear();
            RetakeCount++;
            Phase = AdmissionPhase.Retake;
        }

        /// <summary>
        /// 재수 해가 끝난 뒤 진로 성향 고르기로 돌아와요.
        /// </summary>
        public void FinishRetake()
        {
            RequirePhase(AdmissionPhase.Retake);
            if (!_school.IsSchoolLifeComplete)
            {
                throw new InvalidOperationException("재수 해가 아직 끝나지 않았어요.");
            }

            Exam = null;
            Track = null;
            _rejected.Clear();
            Phase = AdmissionPhase.PickTrack;
        }

        /// <summary>
        /// 입시 상태를 저장 칸에 담아요 (구현계획_저장 Task 3a). 수능 결과는 본 뒤에만 담고(<c>has_exam</c>), 떨어진 지원은
        /// 키 글자를 정렬해 담아요(같은 상태는 같은 저장이에요). 지원 보기는 시험에서 다시 계산하니 담지 않아요.
        /// </summary>
        public AdmissionSaveData ToSave()
        {
            var data = new AdmissionSaveData
            {
                phase = (int)Phase,
                track = Track ?? string.Empty,
                has_exam = Exam != null,
                exam = Exam == null ? new SuneungSaveData() : ExamToSave(Exam),
                retake_count = RetakeCount,
                enrolled_university_id = EnrolledUniversityId ?? string.Empty,
                enrolled_major_id = EnrolledMajorId ?? string.Empty,
                skipped_college = SkippedCollege,
                area_starts = AreaStarts,
                delegate_play = _delegatePlay,
                exam_cuts = _examScores.Count > 0 && _examCuts == SuneungRules.NewestCuts ? _examCuts : 0, // 끝낸 영역만큼
            };

            data.rejected.AddRange(_rejected.OrderBy(key => key, StringComparer.Ordinal));
            data.exam_scores.AddRange(_examScores);
            InterviewToSave(data);
            return data;
        }

        private static SuneungSaveData ExamToSave(SuneungResult exam)
        {
            return new SuneungSaveData
            {
                track = exam.Track ?? string.Empty,
                korean = exam.Korean, math = exam.Math, english = exam.English, inquiry = exam.Inquiry,
                score = exam.Score, grade = exam.Grade ?? string.Empty,
                new_cuts = exam.CutVersion >= SuneungRules.PlayCuts,
                // 컷을 올리기 전 시험은 예전처럼 0으로 남겨 new_cuts로 읽어요 (91차 665)
                cut_version = exam.CutVersion == SuneungRules.NewestCuts ? SuneungRules.NewestCuts : 0,
            };
        }

        /// <summary>
        /// 저장한 입시 상태로 되살려요 (S14). 막 만든 세션에만, 학교 세션이 되살아난 뒤에 불러요. 수능을 다시 보거나
        /// 합격을 다시 굴리지 않고 값만 넣어요. 값이 맞지 않으면 ArgumentException, 진행 중이면 InvalidOperationException이고
        /// 이때 세션은 바뀌지 않아요 (S9).
        /// </summary>
        public void Restore(AdmissionSaveData data)
        {
            CheckRestorable(data);
            RestoreInterview(data); // 값이 맞지 않으면 여기서 멈춰서, 다른 값을 넣기 전에 해요
            Phase = (AdmissionPhase)data.phase;
            Track = data.has_exam || Phase == AdmissionPhase.Exam ? data.track : null;
            _examScores.AddRange(data.exam_scores);
            AreaStarts = data.area_starts;
            bool drawn = data.delegate_play >= SuneungRules.DelegateMinPlay
                && data.delegate_play <= SuneungRules.DelegateMaxPlay;
            _delegatePlay = drawn ? data.delegate_play : 0; // 이상한 값은 다시 뽑아요 (판을 버리지 않아요)
            // exam_cuts 칸이 없는 세이브에서 이미 끝낸 영역이 있으면 옛 식으로 본 것이라 옛 컷으로 매겨요 (91차 665).
            _examCuts = data.exam_cuts == SuneungRules.NewestCuts || data.exam_scores.Count == 0
                ? SuneungRules.NewestCuts : SuneungRules.PlayCuts;
            Exam = data.has_exam ? ExamFromSave(data.exam) : null;
            RetakeCount = data.retake_count;
            EnrolledUniversityId = NullIfEmpty(data.enrolled_university_id);
            EnrolledMajorId = NullIfEmpty(data.enrolled_major_id);
            SkippedCollege = data.skipped_college;
            _rejected.UnionWith(data.rejected);
        }

        private static string NullIfEmpty(string text) => string.IsNullOrEmpty(text) ? null : text;

        private void CheckRestorable(AdmissionSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (Phase != AdmissionPhase.PickTrack || Track != null || Exam != null || RetakeCount != 0
                || SkippedCollege || EnrolledUniversityId != null || _rejected.Count != 0)
            {
                throw new InvalidOperationException("진행 중인 입시에는 되살릴 수 없어요.");
            }

            CheckSave(data);
        }

        private static SuneungResult ExamFromSave(SuneungSaveData exam)
        {
            return new SuneungResult
            {
                Track = exam.track, Korean = exam.korean, Math = exam.math, English = exam.english,
                Inquiry = exam.inquiry, Score = exam.score, Grade = exam.grade, CutVersion = CutVersionOf(exam),
            };
        }

        // cut_version 칸이 없는 세이브는 new_cuts가 참이면 컷을 올리기 전, 거짓이면 놀이를 넣기 전 시험이에요 (91차 665).
        private static int CutVersionOf(SuneungSaveData exam) =>
            exam.cut_version == SuneungRules.NewestCuts ? SuneungRules.NewestCuts
                : exam.new_cuts ? SuneungRules.PlayCuts : SuneungRules.OldScaleCuts;

        // 수능 결과는 시험을 다 본 뒤에만 있고(진로 성향 고르기와 시험 중이 아니면 있어요), 입학한 곳은 입학 결과 단계에만 있어요.
        private void CheckSave(AdmissionSaveData data)
        {
            bool valid = Enum.IsDefined(typeof(AdmissionPhase), data.phase) && data.retake_count >= 0
                && data.rejected != null && !data.rejected.Contains(null)
                && (WentStraightToWork(data)
                    || data.has_exam == (data.phase != (int)AdmissionPhase.PickTrack && !InExam(data)))
                && ExamScoresFit(data) && data.area_starts >= 0
                && (!data.has_exam || (_school.EnrolledSchoolId != null && IsKnownExam(data)))
                && IsKnownEnrollment(data);
            if (!valid)
            {
                throw new ArgumentException("입시 세이브의 값이 맞지 않아요.", nameof(data));
            }
        }

        // [바로 취업]은 수능 없이 입학 결과에 있어요 (게시판 82).
        private static bool WentStraightToWork(AdmissionSaveData data) =>
            data.phase == (int)AdmissionPhase.Result && data.skipped_college && !data.has_exam;

        private static bool InExam(AdmissionSaveData data) => data.phase == (int)AdmissionPhase.Exam;

        private static bool IsKnownTrack(string track) =>
            track == SuneungRules.Science || track == SuneungRules.Humanities || track == SuneungRules.Arts;

        // 끝낸 영역 점수는 시험을 보는 중에만 있고, 네 영역이 다 끝나면 결과로 넘어가서 셋까지예요 (게시판 14).
        private bool ExamScoresFit(AdmissionSaveData data)
        {
            if (data.exam_scores == null || !InExam(data))
            {
                return data.exam_scores != null && data.exam_scores.Count == 0;
            }

            return IsKnownTrack(data.track) && _school.EnrolledSchoolId != null
                && data.exam_scores.Count < SuneungRules.Areas
                && data.exam_scores.All(score => score >= 0 && score <= SuneungRules.MaxScore);
        }

        private static bool IsKnownExam(AdmissionSaveData data)
        {
            SuneungSaveData exam = data.exam;
            return exam != null && data.track == exam.track && IsKnownTrack(data.track)
                && Array.IndexOf(SuneungRules.Grades, exam.grade) >= 0
                && !double.IsNaN(exam.score) && !double.IsInfinity(exam.score);
        }

        // 입학 결과 단계에서만 입학한 대학(없으면 진학 안 함)이 있고, 전공은 대학이 있을 때만 있어요.
        private bool IsKnownEnrollment(AdmissionSaveData data)
        {
            bool result = data.phase == (int)AdmissionPhase.Result;
            bool enrolled = !string.IsNullOrEmpty(data.enrolled_university_id);
            bool majorKnown = string.IsNullOrEmpty(data.enrolled_major_id)
                || (enrolled && _table.majors.Any(m => m.id == data.enrolled_major_id));
            bool universityKnown = !enrolled || _table.universities.Any(u => u.id == data.enrolled_university_id);
            bool consistent = result ? data.skipped_college != enrolled : !enrolled && !data.skipped_college;
            return majorKnown && universityKnown && consistent;
        }

        private List<MajorOption> Options(SuneungResult exam, ICollection<string> rejected)
        {
            SchoolData school = _school.DroppedOut ? null : _schools.Find(_school.EnrolledSchoolId); // 결정 717
            return _table.majors.Select(major => Option(major, school, exam, rejected)).ToList();
        }

        private MajorOption Option(
            MajorData major, SchoolData school, SuneungResult exam, ICollection<string> rejected)
        {
            bool arts = major.track == SuneungRules.Arts;
            double score = arts ? SuneungSystem.ArtsScore(exam.Score, _school.Gauges) : exam.Score;
            string grade = arts ? SuneungSystem.GradeOf(score, true, exam.CutVersion) : exam.Grade;
            return new MajorOption
            {
                Major = major, Score = score, Grade = grade, Bonus = UniversitySystem.Bonus(school, major),
                Universities = _universities.Applicable(grade)
                    .Where(u => !rejected.Contains(RejectKey(u.id, major.id))).ToList(),
            };
        }

        // 합격률을 정하고 붙었는지 굴려요. answerAdjust는 학과 면접 답 보정(%p)이에요.
        private ApplyResult Decide(Application target, int answerAdjust)
        {
            int odds = target.Odds(answerAdjust);
            bool admitted = UniversitySystem.Admit(odds, _random);
            if (admitted)
            {
                EnrolledUniversityId = target.University.id;
                EnrolledMajorId = target.MajorId;
                SkippedCollege = false;
                Phase = AdmissionPhase.Result;
            }
            else
            {
                _rejected.Add(RejectKey(target.University.id, target.MajorId));
            }

            return new ApplyResult
            {
                Admitted = admitted, Odds = odds, BaseOdds = target.BaseOdds, AnswerAdjust = answerAdjust,
                Bonus = target.Bonus, UniversityId = target.University.id, MajorId = target.MajorId,
            };
        }

        private static string RejectKey(string universityId, string majorId) => universityId + "|" + majorId;

        private void RequirePhase(AdmissionPhase expected)
        {
            if (Phase != expected)
            {
                throw new InvalidOperationException($"지금은 {expected} 단계가 아니에요 ({Phase}).");
            }
        }
    }
}
