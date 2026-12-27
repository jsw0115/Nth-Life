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
    public sealed partial class AdmissionPresenter
    {
        /// <summary>정정당당 문구 (설계 4-2, 결정 247).</summary>
        public const string FairPlayNotice = "이 시험은 실력으로만 결정돼요. 유료 아이템과 광고 보상은 적용되지 않아요.";

        private static readonly string[] s_trackKeys = { SuneungRules.Science, SuneungRules.Humanities, SuneungRules.Arts };
        // 영역마다 규칙 한두 줄이에요 (게시판 14, 문구는 제안).
        private static readonly string[] s_rules =
        {
            "문제에 맞는 낱말이 땅에 닿기 전에 눌러요.", "계산하고 맞는 답을 눌러요.",
            "그림과 영어 낱말을 하나씩 눌러 짝을 맞춰요.", "위에 나온 그림과 같은 그림만 모두 눌러요.",
        };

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

            if (_admission.CanGoStraightToWork)
            {
                data.Tracks.Add(WorkCard(pick));
            }

            return data;
        }

        /// <summary>[바로 취업] 카드의 키예요. 수능 성향이 아니에요 (게시판 82).</summary>
        public const string WorkKey = "work";

        /// <summary>등급 기준 한 줄이에요. 모의고사와 수능 결과가 같은 줄을 써요 (게시판 14).</summary>
        public static string CutLine(bool artsMajor, int cutVersion)
        {
            double[] cuts = SuneungRules.Cuts(artsMajor, cutVersion);
            return $"{SuneungRules.MaxScore}점 만점 · "
                + string.Join(" · ", cuts.Select((cut, i) => $"{SuneungRules.Grades[i]} {cut:0.#}")) + "점부터";
        }

        /// <summary>지금 볼 영역의 규칙 카드예요. 누를 때 할 일은 컨트롤러가 채워요.</summary>
        public ExamAreaScreenData ExamArea()
        {
            IReadOnlyList<int> done = _admission.ExamScores;
            string scores = string.Join(" · ", done.Select((score, i) => $"{SuneungRules.AreaNames[i]} {score}점"));
            return new ExamAreaScreenData
            {
                Hud = Hud("수능"), Notice = FairPlayNotice,
                Title = $"수능 {done.Count + 1}교시 · {SuneungRules.AreaNames[done.Count]}",
                Rule = $"{s_rules[done.Count]}\n{SuneungPlayRules.Seconds:0}초 동안 봐요. 틀리면 맞힌 수에서 하나 빼요.\n"
                    + $"시간 제한 없이 풀면 {SuneungPlayRules.FreeQuestions}문제, 최고 {SuneungPlayRules.FreeMaxScore}점이에요.",
                DoneText = done.Count == 0 ? string.Empty : "끝낸 영역: " + scores,
                LastChanceText = _admission.AreaStarts == 0
                    ? string.Empty : "도중에 또 끄면 이 영역은 맡기기 점수로 끝나요.",
            };
        }

        /// <summary>방금 끝낸 영역의 채점 카드예요. game이 null이면 맡긴 영역이에요.</summary>
        public ExamOutcomeData ExamOutcome(int area, SuneungGame game)
        {
            bool last = _admission.Phase == AdmissionPhase.ExamResult;
            int score = last ? _admission.Exam.Inquiry : _admission.ExamScores[area];
            return new ExamOutcomeData
            {
                Headline = $"{SuneungRules.AreaNames[area]} {score}점",
                Detail = game == null ? "맡겨서 푼 점수와 능력치를 반씩 섞었어요"
                    : $"맞힘 {game.Right} · 틀림 {game.Wrong} → 시험 {game.Score}점\n능력치와 반씩 섞은 점수예요",
                ButtonLabel = last ? "수능 결과 보기" : "다음 영역으로",
            };
        }

        // 취업학교 회사 우대는 자퇴하면 없어져서 그 말도 빼요 (결정 717).
        private TrackCardData WorkCard(Action<string> pick)
        {
            string preferred = _session.DroppedOut ? string.Empty
                : $" · 기술 {HiringRules.VocationalTechnicalMin}이면 합격률 +{HiringRules.VocationalPreferred}%p";
            return new TrackCardData
            {
                Key = WorkKey, Name = "바로 취업", Description = "수능 없이 취업 준비로 가요" + preferred,
                Pick = () => pick(WorkKey),
            };
        }

        // 재수 뒤 수능은 졸업 뒤예요 (게시판 83-2). 자퇴생이 [한 해 더]로 보낸 해는 재수가 아니라 진짜 재수만 세요 (R10).
        private void MarkRetake(TrackPickScreenData data)
        {
            int retakes = _session.DroppedOut ? _admission.RetakeCount : _session.RetakeYears;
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
            double[] weights = SuneungRules.Weights(exam.Track);
            int[] scores = { exam.Korean, exam.Math, exam.English, exam.Inquiry };
            var data = new ExamResultScreenData
            {
                Hud = Hud("수능"), Notice = FairPlayNotice, TrackName = TrackName(exam.Track),
                ScoreText = $"수능 점수 {exam.Score:0.0}점 / {SuneungRules.MaxScore}점", Grade = exam.Grade,
                CutText = CutLine(false, exam.CutVersion), GrowthText = GrowthText(),
                PracticalText = exam.Track == SuneungRules.Arts ? PracticalText(exam) : string.Empty,
            };
            for (int i = 0; i < scores.Length; i++)
            {
                data.Areas.Add(new ExamAreaLine
                {
                    Name = SuneungRules.AreaNames[i], Score = scores[i], Weight = $"비중 ×{weights[i]:0.#}",
                });
            }

            return data;
        }

        private int Practical => _session.Gauges.Get(SuneungSystem.PracticalAbility(_session.Gauges));

        // 실기와, 실기를 섞은 예체능 지원 점수예요 (게시판 81).
        private string PracticalText(SuneungResult exam)
        {
            double score = SuneungSystem.ArtsScore(exam.Score, _session.Gauges);
            string ability = UiText.GaugeName(SuneungSystem.PracticalAbility(_session.Gauges));
            return $"실기({ability}) {Practical}점 · 예체능 지원은 수능과 반씩 섞어 {score:0.0}점 "
                + $"{SuneungSystem.GradeOf(score, true, exam.CutVersion)}등급";
        }

        // 고1에 시작한 값보다 가장 많이 오른 능력치예요. 값이 같으면 앞의 것이에요.
        private string GrowthText()
        {
            GaugeType best = GaugeTypes.Abilities.OrderByDescending(Growth).First();
            return Growth(best) > 0 ? $"고교 동안 가장 많이 오른 능력: {UiText.GaugeName(best)} +{Growth(best)}" : string.Empty;
        }

        private int Growth(GaugeType type) => _session.Gauges.Get(type) - _session.StartAbility(type);

        // "수능 20.4 + 실기 28 → 24.2 (반씩 · B 기준 24.5)". 기준은 한 등급 위이고, S면 S 기준이에요 (게시판 81).
        private string ArtsScoreText(MajorOption option)
        {
            SuneungResult exam = _admission.Exam;
            int above = Math.Max(0, Array.IndexOf(SuneungRules.Grades, option.Grade) - 1);
            double cut = SuneungRules.Cuts(true, exam.CutVersion)[above];
            return $"수능 {exam.Score:0.0} + 실기 {Practical} → {option.Score:0.0} "
                + $"(반씩 · {SuneungRules.Grades[above]} 기준 {cut:0.0})";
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
                ? $"{college.name} · 합격률 {odds}% · {InterviewText(college)}"
                : $"{college.name} · 불합격{(_admission.CanRetake ? " (재수 뒤 다시 지원)" : string.Empty)}";
            data.CanRetake = _admission.CanRetake;
            data.RetakeText = RetakeText();
            return data;
        }

        /// <summary>입학 결과 (진학 안 함 포함).</summary>
        public EnrollResultScreenData EnrollResult()
        {
            var data = new EnrollResultScreenData { Hud = Hud("입학") };
            // 졸업 말은 수능 결과 뒤에 해요 (게시판 45). 자퇴생은 검정고시에 붙었을 때만 고졸이에요 (R10).
            if (_admission.RetakeCount == 0 && (!_session.DroppedOut || _session.GedPassed))
            {
                data.Lines.Add(_session.DroppedOut ? "검정고시로 고졸이 됐어요" : "고등학교를 졸업했어요");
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
            UniversityData university = University(_admission.EnrolledUniversityId);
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
            string next = _admission.CanRetake ? "다른 곳에 지원하거나 재수할 수 있어요" : "다른 곳에 지원할 수 있어요";
            return $"{University(result.UniversityId).name} 불합격 (합격률 {result.Odds}%). {next}";
        }

        private MajorCardData MajorCard(MajorOption option, SchoolData school, Action<string, string> apply)
        {
            var card = new MajorCardData
            {
                Name = option.Major.name, GradeText = $"{option.Grade}급",
                ScoreText = option.Major.track == SuneungRules.Arts ? ArtsScoreText(option) : string.Empty,
                BonusText = option.Bonus > 0 ? $"{school.name} 가산 +{option.Bonus}%p" : string.Empty,
            };
            foreach (UniversityData university in option.Universities)
            {
                card.Universities.Add(UniversityRow(option, university, apply));
            }

            return card;
        }

        private static UniversityRowData UniversityRow(
            MajorOption option, UniversityData university, Action<string, string> apply)
        {
            int odds = UniversitySystem.Odds(option.Grade, university, option.Bonus, 0);
            int plain = UniversitySystem.Odds(option.Grade, university, 0, 0); // 가산 없는 원래 확률 (게시판 20)
            string before = plain == odds ? string.Empty : $" (가산 전 {plain}%)";
            return new UniversityRowData
            {
                Name = university.name, GradeText = $"{university.grade}급", OddsText = $"합격률 {odds}%{before}",
                InterviewText = InterviewText(university),
                Pick = () => apply(university.id, option.Major.id),
            };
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
