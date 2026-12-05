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
    /// 고1 시작 기준 수능 등급 분포를 로그로 찍는 보고용 테스트예요. 통과·실패를 가르지 않고, 오너가 등급 컷을
    /// 다시 정할 때 읽어요 (설계 7장 #1). 시드가 고정이라 결과가 매번 같아요.
    /// </summary>
    public sealed class SuneungDistributionReport
    {
        private const int Runs = 200;
        private static readonly List<double> s_general = new List<double>();
        private static readonly List<double> s_arts = new List<double>();

        [Test]
        public void ReportGradeDistribution()
        {
            s_general.Clear();
            s_arts.Clear();
            var text = new StringBuilder("[수능 등급 분포] 형편 5단계(영재고 입학금 때문에), 9칸, 200판, 미니게임 임시 값 포함\n");
            foreach (string school in new[] { "school_general_high", "school_science_high", "school_gifted_high" })
            {
                text.AppendLine(Line(school, "수리·과학 집중", GaugeType.MathScience, SuneungRules.Science));
                text.AppendLine(Line(school, "언어 집중", GaugeType.Language, SuneungRules.Humanities));
                text.AppendLine(Line(school, "미술 집중 (예체능 점수)", GaugeType.Art, SuneungRules.Arts));
                text.AppendLine(Line(school, "아무거나", null, null));
            }

            text.AppendLine(Cuts("일반 컷 제안 (한 분야 집중, S 상위 5%, B 상위 70%)", s_general));
            text.AppendLine(Cuts("예체능 컷 제안 (미술 집중)", s_arts));
            Log(text.ToString());
            Assert.Pass();
        }

        private static string Line(string school, string strategy, GaugeType? focus, string track)
        {
            var counts = SuneungRules.Grades.ToDictionary(g => g, g => 0);
            var scores = new List<double>();
            int early = 0;
            for (int seed = 0; seed < Runs; seed++)
            {
                var random = new SystemRandom(seed);
                SchoolLifeSession session = Play(school, focus, random);
                if (session.IsEarlyEnded)
                {
                    early++;
                    continue;
                }

                string pick = track ?? BestTrack(session.Gauges);
                SuneungResult result = SuneungSystem.Take(session.Gauges, pick, random);
                bool arts = pick == SuneungRules.Arts;
                string grade = arts ? SuneungSystem.GradeOf(SuneungSystem.ArtsScore(result.Score, session.Gauges), true) : result.Grade;
                counts[grade]++;
                scores.Add(result.Score);
                Collect(focus, track, result, session.Gauges);
            }

            string grades = string.Join(" ", SuneungRules.Grades.Select(g => $"{g}:{counts[g]}"));
            double mean = scores.Count == 0 ? 0 : scores.Average();
            return $"{school} / {strategy}: {grades} (조기종료 {early}, 평균 {mean:F1})";
        }

        private static void Collect(GaugeType? focus, string track, SuneungResult result, GaugeSet gauges)
        {
            if (focus == null)
            {
                return;
            }

            if (track == SuneungRules.Arts)
            {
                s_arts.Add(SuneungSystem.ArtsScore(result.Score, gauges));
            }
            else
            {
                s_general.Add(result.Score);
            }
        }

        // 결정 87·MVP 수치 초안 3장 방법: S는 상위 5%, B는 상위 70%, A는 가운데, C·D는 같은 간격.
        private static string Cuts(string label, List<double> scores)
        {
            List<double> sorted = scores.OrderBy(v => v).ToList();
            double s = sorted[(int)(sorted.Count * 0.95)];
            double b = sorted[(int)(sorted.Count * 0.30)];
            double a = (s + b) / 2;
            double gap = a - b;
            return $"{label}: n={sorted.Count} S {s:F1} A {a:F1} B {b:F1} C {b - gap:F1} D {b - gap * 2:F1} "
                + $"(최소 {sorted.First():F1}, 최대 {sorted.Last():F1})";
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
