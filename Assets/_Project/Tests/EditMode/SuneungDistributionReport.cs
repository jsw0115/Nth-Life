using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 고1 시작 기준 수능 등급 분포예요 (설계 7장 #1, 게시판 14). 직접 푼 학생은 놀이 점수가 40~90점에 고르게 있다고 보고(D-11,
    /// 한 학생의 네 영역은 같은 실력), 맡긴 학생은 [맡기기] 점수를 써요. 말풍선과 행사를 모두 놓친 학생이에요. 분포와 컷 제안은
    /// 로그로 찍고, 지금 컷이 결정 87·108의 목표에 맞는지는 테스트로 지켜요. 시드가 고정이라 결과가 매번 같아요.
    /// </summary>
    public sealed class SuneungDistributionReport
    {
        private const int Runs = 200;
        private const int MinSkill = 40;
        private const int MaxSkill = 90;
        private const string PlayedMode = "직접";
        private const string DelegatedMode = "맡김";
        private const string FreeMode = "시간 제한 없음(다 맞힘)";

        private static readonly string[] s_schools =
        {
            "school_general_high", "school_science_high", "school_gifted_high",
        };

        private static readonly (string Name, GaugeType? Focus, string Track)[] s_strategies =
        {
            ("수리·과학 집중", GaugeType.MathScience, SuneungRules.Science),
            ("언어 집중", GaugeType.Language, SuneungRules.Humanities),
            ("미술 집중 (예체능 점수)", GaugeType.Art, SuneungRules.Arts),
            ("아무거나", null, null),
        };

        private List<Student> _students;

        // 고교를 마친 학생 한 명: 직접 푼 점수와 맡긴 점수 (예체능은 수능과 실기를 섞은 점수).
        private sealed class Student
        {
            public string School;
            public string Strategy;
            public bool Focused;
            public bool Arts;
            public double Played;
            public double Delegated;
            public double Free;

            public double Score(string mode) => mode == PlayedMode ? Played : mode == FreeMode ? Free : Delegated;
        }

        [OneTimeSetUp]
        public void PlayAll()
        {
            _students = new List<Student>();
            foreach (string school in s_schools)
            {
                foreach ((string name, GaugeType? focus, string track) in s_strategies)
                {
                    var skills = new SystemRandom(9); // 고교 3년의 무작위와 섞이지 않게 따로 써요
                    for (int seed = 0; seed < Runs; seed++)
                    {
                        Add(school, name, focus, track, seed, MinSkill + skills.Next(MaxSkill - MinSkill + 1));
                    }
                }
            }
        }

        private void Add(string school, string name, GaugeType? focus, string track, int seed, int skill)
        {
            var random = new SystemRandom(seed);
            SchoolLifeSession session = Play(school, focus, random);
            if (session.IsEarlyEnded)
            {
                return;
            }

            string pick = track ?? BestTrack(session.Gauges);
            _students.Add(new Student
            {
                School = school, Strategy = name, Focused = focus != null, Arts = pick == SuneungRules.Arts,
                Played = Direct(session.Gauges, pick, skill),
                Free = Direct(session.Gauges, pick, SuneungPlayRules.FreeMaxScore),
                Delegated = Final(
                    SuneungSystem.Take(session.Gauges, pick, SuneungSystem.DrawPlay(random)), session.Gauges),
            });
        }

        // 네 영역을 같은 놀이 점수로 직접 풀어요 (무작위 없음).
        private static double Direct(GaugeSet gauges, string track, int play)
        {
            int[] areas = Enumerable.Range(0, SuneungRules.Areas)
                .Select(area => SuneungSystem.AreaScore(gauges, track, area, play)).ToArray();
            return Final(SuneungSystem.Grade(track, areas), gauges);
        }

        private static double Final(SuneungResult result, GaugeSet gauges) =>
            result.Track == SuneungRules.Arts ? SuneungSystem.ArtsScore(result.Score, gauges) : result.Score;

        [Test]
        public void ReportGradeDistribution()
        {
            var text = new StringBuilder("[수능 등급 분포] 형편 5단계(영재고 입학금 때문에), 9칸, 200판, 놀이 실력 40~90\n");
            string[] modes = { PlayedMode, DelegatedMode, FreeMode };
            foreach (string mode in modes)
            {
                foreach (var group in _students.GroupBy(s => (s.School, s.Strategy)))
                {
                    string name = $"{mode} / {group.Key.School} / {group.Key.Strategy}";
                    text.AppendLine($"{name}: {Counts(group, mode)}");
                }
            }

            foreach (bool arts in new[] { false, true })
            {
                List<Student> focused = Focused(arts);
                text.AppendLine(string.Join(" | ", modes.Select(mode => Shares(focused, arts, mode))));
                text.AppendLine(string.Join(" | ", modes.Select(mode => Cuts(focused, mode))));
            }

            Log(text.ToString());
            Assert.Pass();
        }

        /// <summary>결정 87·108의 목표: 한 분야에 집중한 학생의 약 70%가 B 이상, S는 5% 안팎이에요.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void FocusedPlayersMeetTheTarget(bool arts)
        {
            Assert.That(Share(Focused(arts), PlayedMode, "B"), Is.InRange(0.67, 0.73), "B 이상");
            Assert.That(Share(Focused(arts), PlayedMode, "S"), Is.InRange(0.03, 0.07), "S");
        }

        /// <summary>
        /// 맡겨도, 시간 제한 없이 다 맞혀도, 시간 안에 풀어도 기대 등급이 크게 다르지 않아요 (게시판 14). 등급 하나가 1이에요.
        /// </summary>
        [TestCase("수리·과학 집중")]
        [TestCase("언어 집중")]
        [TestCase("미술 집중 (예체능 점수)")]
        [TestCase("아무거나")]
        public void NoWayIsPunished(string strategy)
        {
            List<Student> group = _students.Where(s => s.Strategy == strategy).ToList();
            double played = group.Average(s => Rank(s, PlayedMode));
            foreach (string mode in new[] { DelegatedMode, FreeMode })
            {
                Assert.That(group.Average(s => Rank(s, mode)), Is.EqualTo(played).Within(0.4), mode + ": 평균 등급 차이");
            }
        }

        private List<Student> Focused(bool arts) => _students.Where(s => s.Focused && s.Arts == arts).ToList();

        private static int Rank(Student s, string mode) =>
            Array.IndexOf(SuneungRules.Grades, SuneungSystem.GradeOf(s.Score(mode), s.Arts));

        private static double Share(List<Student> students, string mode, string atLeast)
        {
            int worst = Array.IndexOf(SuneungRules.Grades, atLeast);
            return students.Count(s => Rank(s, mode) <= worst) / (double)students.Count;
        }

        private static string Counts(IEnumerable<Student> students, string mode)
        {
            List<Student> all = students.ToList();
            string grades = string.Join(" ", SuneungRules.Grades.Select(
                (g, i) => $"{g}:{all.Count(s => Rank(s, mode) == i)}"));
            return $"{grades} (평균 점수 {all.Average(s => s.Score(mode)):F1})";
        }

        private static string Shares(List<Student> focused, bool arts, string mode)
        {
            string name = (arts ? "예체능" : "일반") + " 집중 " + mode;
            return $"{name}: S {Share(focused, mode, "S"):P1}, B 이상 {Share(focused, mode, "B"):P1}";
        }

        // 결정 87·MVP 수치 초안 3장 방법: S는 상위 5%, B는 상위 70%, A는 가운데, C·D는 같은 간격.
        private static string Cuts(List<Student> focused, string mode)
        {
            List<double> sorted = focused.Select(v => v.Score(mode)).OrderBy(v => v).ToList();
            double s = sorted[(int)(sorted.Count * 0.95)];
            double b = sorted[(int)(sorted.Count * 0.30)];
            double a = (s + b) / 2;
            double gap = a - b;
            return $"컷 제안({mode}): n={sorted.Count} S {s:F1} A {a:F1} B {b:F1} C {b - gap:F1} "
                + $"D {b - gap * 2:F1} (최소 {sorted.First():F1}, 최대 {sorted.Last():F1})";
        }

        private static SchoolLifeSession Play(string school, GaugeType? focus, IRandom random)
        {
            var session = new SchoolLifeSession(
                TestData.Choices(), TestData.Schools(), TestData.Rules(), random);
            session.Start(4, "female", school);
            while (!session.IsEarlyEnded && !session.IsSchoolLifeComplete)
            {
                SlotStart slot = session.BeginSlot();
                if (slot.IsHospital)
                {
                    session.ConfirmHospital();
                }
                else if (slot.Affordable.Count == 0)
                {
                    session.ChooseForcedRest();
                }
                else
                {
                    session.Choose(Best(slot.Affordable, focus, random));
                }
            }

            return session;
        }

        private static ChoiceData Best(List<ChoiceData> options, GaugeType? focus, IRandom random)
        {
            if (focus == null)
            {
                return options[random.Next(options.Count)];
            }

            return options.OrderByDescending(o => o.effects.Get(focus.Value)).First();
        }

        private static string BestTrack(GaugeSet gauges)
        {
            GaugeType top = gauges.HighestAbility();
            if (top == GaugeType.Language) return SuneungRules.Humanities;
            if (top == GaugeType.Art || top == GaugeType.Sports) return SuneungRules.Arts;
            return SuneungRules.Science;
        }

        private static void Log(string message)
        {
#if UNITY_5_3_OR_NEWER
            UnityEngine.Debug.Log(message);
#else
            Console.WriteLine(message);
#endif
        }
    }
}
