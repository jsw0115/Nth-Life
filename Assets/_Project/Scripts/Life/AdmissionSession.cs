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
    public sealed class AdmissionSession
    {
        private readonly SchoolLifeSession _school;
        private readonly SchoolSystem _schools;
        private readonly UniversityTable _table;
        private readonly UniversitySystem _universities;
        private readonly IRandom _random;
        private readonly HashSet<string> _rejected = new HashSet<string>();

        /// <summary>
        /// 끝난(또는 곧 끝날) 고교 세션과 데이터, 무작위 수를 받아 만들어요.
        /// </summary>
        public AdmissionSession(SchoolLifeSession school, SchoolTable schools, UniversityTable universities, IRandom random)
        {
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

        /// <summary>재수한 횟수.</summary>
        public int RetakeCount { get; private set; }

        /// <summary>입학한 대학 id (진학 안 함이면 null).</summary>
        public string EnrolledUniversityId { get; private set; }

        /// <summary>입학한 전공 id (전문대·진학 안 함이면 null).</summary>
        public string EnrolledMajorId { get; private set; }

        /// <summary>진학 안 함을 골랐는지.</summary>
        public bool SkippedCollege { get; private set; }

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

        /// <summary>
        /// 진로 성향을 고르고 수능을 봐요.
        /// </summary>
        public void ChooseTrack(string track)
        {
            if (Phase != AdmissionPhase.PickTrack || !_school.IsSchoolLifeComplete || _school.IsEarlyEnded)
            {
                throw new InvalidOperationException("지금은 수능을 볼 수 없어요.");
            }

            Exam = SuneungSystem.Take(_school.Gauges, track, _random);
            Track = track;
            Phase = AdmissionPhase.ExamResult;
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
            SchoolData school = _schools.Find(_school.EnrolledSchoolId);
            return _table.majors.Select(major => Option(major, school)).ToList();
        }

        /// <summary>
        /// 4년제 대학과 전공에 지원해요. 합격하면 입학 결과로 가고, 불합격이면 고르기에 남아요.
        /// </summary>
        public ApplyResult Apply(string universityId, string majorId)
        {
            RequirePhase(AdmissionPhase.PickPath);
            MajorOption option = MajorOptions().FirstOrDefault(o => o.Major.id == majorId)
                ?? throw new ArgumentException("알 수 없는 전공이에요.", nameof(majorId));
            UniversityData target = option.Universities.FirstOrDefault(u => u.id == universityId)
                ?? throw new ArgumentException("지원할 수 없거나 이미 떨어진 대학이에요.", nameof(universityId));
            int odds = UniversitySystem.Odds(option.Grade, target, option.Bonus, 0);
            return Decide(odds, option.Bonus, target.id, majorId);
        }

        /// <summary>
        /// 전문대에 지원해요 (모두에게 열려 있어요).
        /// </summary>
        public ApplyResult ApplyJuniorCollege()
        {
            RequirePhase(AdmissionPhase.PickPath);
            if (JuniorCollegeRejected)
            {
                throw new InvalidOperationException("떨어진 전문대에는 재수 전까지 다시 지원할 수 없어요.");
            }

            UniversityData junior = _universities.JuniorCollege;
            int odds = UniversitySystem.Odds(Exam.Grade, junior, 0, 0);
            return Decide(odds, 0, junior.id, null);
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
        /// 재수를 시작해요. 고교 세션에 한 해를 더하고 마을에서 보내요 (결정 126).
        /// </summary>
        public void StartRetake()
        {
            RequirePhase(AdmissionPhase.PickPath);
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

        private MajorOption Option(MajorData major, SchoolData school)
        {
            bool arts = major.track == SuneungRules.Arts;
            double score = arts ? SuneungSystem.ArtsScore(Exam.Score, _school.Gauges) : Exam.Score;
            string grade = arts ? SuneungSystem.GradeOf(score, true) : Exam.Grade;
            return new MajorOption
            {
                Major = major, Score = score, Grade = grade, Bonus = UniversitySystem.Bonus(school, major),
                Universities = _universities.Applicable(grade).Where(u => !_rejected.Contains(RejectKey(u.id, major.id))).ToList(),
            };
        }

        private ApplyResult Decide(int odds, int bonus, string universityId, string majorId)
        {
            bool admitted = UniversitySystem.Admit(odds, _random);
            if (admitted)
            {
                EnrolledUniversityId = universityId;
                EnrolledMajorId = majorId;
                SkippedCollege = false;
                Phase = AdmissionPhase.Result;
            }
            else
            {
                _rejected.Add(RejectKey(universityId, majorId));
            }

            return new ApplyResult
            {
                Admitted = admitted, Odds = odds, Bonus = bonus, UniversityId = universityId, MajorId = majorId,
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
