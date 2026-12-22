using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 졸업 뒤 화면(진로 성향, 수능 결과, 갈 길 고르기, 입학 결과)에 보여 줄 값을 만들어요.
    /// 값을 읽기만 하고 바꾸지 않아요 (수능·대학 입학 설계 4장).
    /// </summary>
    public sealed class AdmissionPresenter
    {
        /// <summary>정정당당 문구 (설계 4-2, 결정 247).</summary>
        public const string FairPlayNotice = "이 시험은 실력으로만 결정돼요. 유료 아이템과 광고 보상은 적용되지 않아요.";

        private static readonly string[] s_trackKeys = { SuneungRules.Science, SuneungRules.Humanities, SuneungRules.Arts };
        private static readonly string[] s_areaNames = { "국어", "수학", "영어", "탐구" };

        private readonly SchoolLifeSession _session;
        private readonly AdmissionSession _admission;
        private readonly PrototypeRulesData _rules;
        private readonly SchoolTable _schools;
        private readonly UniversityTable _table;
        private readonly UniversitySystem _universities;

        /// <summary>
        /// 세션과 데이터를 받아 만들어요.
        /// </summary>
        public AdmissionPresenter(SchoolLifeSession session, AdmissionSession admission, PrototypeRulesData rules,
            SchoolTable schools, UniversityTable table)
        {
            _session = session;
            _admission = admission;
            _rules = rules;
            _schools = schools;
            _table = table;
            _universities = new UniversitySystem(table);
        }

        /// <summary>진로 성향 이름 ("이과").</summary>
        public static string TrackName(string track)
        {
            return track == SuneungRules.Science ? "이과" : track == SuneungRules.Humanities ? "문과" : "예체능";
        }

        /// <summary>진로 성향 고르기. 가장 높은 능력치로 정한 성향에 "추천"이 붙어요.</summary>
        public TrackPickScreenData TrackPick(Action<string> pick)
        {
            string recommended = _admission.DefaultTrack();
            var data = new TrackPickScreenData { Hud = Hud("고3 겨울") };
            MarkRetake(data);
            foreach (string key in s_trackKeys)
            {
                string captured = key;
                data.Tracks.Add(new TrackCardData
                {
                    Key = key, Name = TrackName(key), Description = TrackDescription(key),
                    Recommended = key == recommended, Pick = () => pick(captured),
                });
            }

            return data;
        }

        // 재수 뒤 수능은 졸업 뒤예요 (게시판 83-2).
        private void MarkRetake(TrackPickScreenData data)
        {
            int retakes = _session.RetakeYears;
            if (retakes <= 0)
            {
                return;
            }

            data.Hud = Hud($"재수 {retakes}년 끝");
            data.Title = $"재수 {retakes}년 끝!";
            data.Subtitle = "수능 전에 어느 쪽으로 준비할지 골라요";
        }

        /// <summary>수능 결과. 영역 4개와 점수, 등급이에요.</summary>
        public ExamResultScreenData ExamResult()
        {
            SuneungResult exam = _admission.Exam;
            double[] weights = exam.Track == SuneungRules.Science ? SuneungRules.ScienceWeights : SuneungRules.EqualWeights;
            int[] scores = { exam.Korean, exam.Math, exam.English, exam.Inquiry };
            var data = new ExamResultScreenData
            {
                Hud = Hud("수능"), Notice = FairPlayNotice, TrackName = TrackName(exam.Track),
                ScoreText = $"수능 점수 {exam.Score:0.0}", Grade = exam.Grade,
            };
            for (int i = 0; i < scores.Length; i++)
            {
                data.Areas.Add(new ExamAreaLine { Name = s_areaNames[i], Score = scores[i], Weight = $"비중 ×{weights[i]:0.#}" });
            }

            return data;
        }

        /// <summary>전공 4개와 지원 가능한 대학, 전문대 안내.</summary>
        public PathPickScreenData PathPick(Action<string, string> apply, Action junior)
        {
            SchoolData school = _schools.schools.FirstOrDefault(s => s.id == _session.EnrolledSchoolId);
            var data = new PathPickScreenData { Hud = Hud("대학 지원"), Junior = junior };
            data.GradeText = $"내 수능 등급 {_admission.Exam.Grade} · {_admission.Exam.Score:0.0}점";
            foreach (MajorOption option in _admission.MajorOptions())
            {
                data.Majors.Add(MajorCard(option, school, apply));
            }

            UniversityData college = _universities.JuniorCollege;
            int odds = UniversitySystem.Odds(_admission.Exam.Grade, college, 0, 0);
            data.JuniorOpen = !_admission.JuniorCollegeRejected;
            data.JuniorText = data.JuniorOpen
                ? $"{college.name} · 합격률 {odds}%"
                : $"{college.name} · 불합격 (재수 뒤 다시 지원)";
            return data;
        }

        /// <summary>입학 결과 (진학 안 함 포함).</summary>
        public EnrollResultScreenData EnrollResult()
        {
            var data = new EnrollResultScreenData { Hud = Hud("입학") };
            if (_admission.RetakeCount == 0)
            {
                data.Lines.Add("고등학교를 졸업했어요"); // 졸업 말은 수능 결과 뒤에 해요 (게시판 45)
            }

            if (_admission.SkippedCollege)
            {
                data.Headline = "진학 안 함";
                data.Title = "대학에 가지 않았어요";
                data.Lines.Add("바로 사회로 나가요");
                return data;
            }

            ApplyAdmitted(data);
            return data;
        }

        private void ApplyAdmitted(EnrollResultScreenData data)
        {
            UniversityData university = _table.universities.First(u => u.id == _admission.EnrolledUniversityId);
            MajorData major = _table.majors.FirstOrDefault(m => m.id == _admission.EnrolledMajorId);
            data.Headline = "합격!";
            data.Title = major == null ? university.name : $"{university.name} {major.name}";
            data.Lines.Add($"수능 {_admission.Exam.Grade}등급 · {_admission.Exam.Score:0.0}점");
            if (_admission.RetakeCount > 0)
            {
                data.Lines.Add($"재수 {_admission.RetakeCount}번 끝에 들어갔어요");
            }
        }

        /// <summary>최종 요약에 넣을 한 줄 ("입학: B급 대학(가칭) 공대", "진학 안 함").</summary>
        public string EnrollSummary()
        {
            return _admission.SkippedCollege ? "진학 안 함" : "입학: " + EnrollResult().Title;
        }

        /// <summary>불합격 안내 글자.</summary>
        public string RejectedNotice(ApplyResult result)
        {
            UniversityData university = _table.universities.First(u => u.id == result.UniversityId);
            return $"{university.name} 불합격 (합격률 {result.Odds}%). 다른 곳에 지원하거나 재수할 수 있어요";
        }

        private MajorCardData MajorCard(MajorOption option, SchoolData school, Action<string, string> apply)
        {
            var card = new MajorCardData
            {
                Name = option.Major.name, GradeText = $"{option.Grade}급",
                BonusText = option.Bonus > 0 ? $"{school.name} 가산 +{option.Bonus}%p" : string.Empty,
            };
            foreach (UniversityData university in option.Universities)
            {
                string universityId = university.id;
                string majorId = option.Major.id;
                int odds = UniversitySystem.Odds(option.Grade, university, option.Bonus, 0);
                int plain = UniversitySystem.Odds(option.Grade, university, 0, 0); // 가산 없는 원래 확률 (게시판 20)
                string before = plain == odds ? string.Empty : $" (가산 전 {plain}%)";
                card.Universities.Add(new UniversityRowData
                {
                    Name = university.name, GradeText = $"{university.grade}급", OddsText = $"합격률 {odds}%{before}",
                    Pick = () => apply(universityId, majorId),
                });
            }

            return card;
        }

        private HudData Hud(string time)
        {
            return new HudData { Time = time, Tier = _session.WealthTier, Money = _session.Money };
        }

        private static string TrackDescription(string key)
        {
            return key == SuneungRules.Science ? "수학·탐구 비중이 커요"
                : key == SuneungRules.Humanities ? "국어·수학·영어·탐구를 고르게 봐요"
                : "수능에 미술·운동 실기가 더해져요";
        }
    }
}
