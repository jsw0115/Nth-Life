using System.Linq;
using NUnit.Framework;
using NthLife.Core;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 수능 점수·등급 계산 (수능·대학 입학 설계 4-2, MVP 수치 초안 3장).
    /// </summary>
    public sealed class SuneungSystemTests
    {
        private static GaugeSet Gauges(int language, int mathScience, int art = 0, int sports = 0)
        {
            var gauges = new GaugeSet(0, 80);
            gauges.Set(GaugeType.Language, language);
            gauges.Set(GaugeType.MathScience, mathScience);
            gauges.Set(GaugeType.Art, art);
            gauges.Set(GaugeType.Sports, sports);
            return gauges;
        }

        [Test]
        public void GradeBoundaries()
        {
            // 91차 665: 학교 카드 보장(게시판 15·6)과 함께 올린 컷이에요.
            Assert.That(SuneungSystem.GradeOf(63.5, false), Is.EqualTo("S"));
            Assert.That(SuneungSystem.GradeOf(63.4, false), Is.EqualTo("A"));
            Assert.That(SuneungSystem.GradeOf(54.0, false), Is.EqualTo("A"));
            Assert.That(SuneungSystem.GradeOf(45.0, false), Is.EqualTo("B"));
            Assert.That(SuneungSystem.GradeOf(35.5, false), Is.EqualTo("C"));
            Assert.That(SuneungSystem.GradeOf(27.0, false), Is.EqualTo("D"));
            Assert.That(SuneungSystem.GradeOf(26.9, false), Is.EqualTo("E"));
            Assert.That(SuneungSystem.GradeOf(45.5, true), Is.EqualTo("S"));
            Assert.That(SuneungSystem.GradeOf(45.4, true), Is.EqualTo("A"));
            Assert.That(SuneungSystem.GradeOf(24.5, true), Is.EqualTo("D"));
        }

        [Test]
        public void OldExamsKeepTheOldCuts()
        {
            Assert.That(SuneungSystem.GradeOf(48.5, false, SuneungRules.OldScaleCuts), Is.EqualTo("S"));
            Assert.That(SuneungSystem.GradeOf(1.9, false, SuneungRules.OldScaleCuts), Is.EqualTo("E"));
            Assert.That(SuneungSystem.GradeOf(33.4, true, SuneungRules.OldScaleCuts), Is.EqualTo("A"));
            Assert.That(SuneungSystem.GradeOf(61.5, false, SuneungRules.PlayCuts), Is.EqualTo("S"));
            Assert.That(SuneungSystem.GradeOf(46.4, true, SuneungRules.PlayCuts), Is.EqualTo("A"));
        }

        // 맡긴 시험은 시험마다 한 번 뽑은 놀이 점수(40~90)를 영역마다 능력치와 반씩 섞어요 (91차 670).
        [Test]
        public void DelegatedPlayIsBetween40And90()
        {
            var random = new SystemRandom(3);
            int[] plays = Enumerable.Range(0, 500).Select(_ => SuneungSystem.DrawPlay(random)).ToArray();
            Assert.That((plays.Min(), plays.Max()), Is.EqualTo((40, 90)));
        }

        [Test]
        public void EstimateFollowsTheExamVersion()
        {
            Assert.That(SuneungSystem.Estimate(40), Is.EqualTo(53), "(65 + 40) ÷ 2");
            Assert.That(SuneungSystem.Estimate(40, SuneungRules.PlayCuts), Is.EqualTo(55), "(58 + 40 × 0.3 + 40) ÷ 2");
            Assert.That(SuneungSystem.Estimate(40, SuneungRules.OldScaleCuts), Is.EqualTo(40));
        }

        [Test]
        public void ScienceTrackWeightsMathAndInquiry()
        {
            SuneungResult result = SuneungSystem.Take(Gauges(40, 80), "science", 65);
            // 놀이 65점과 능력치를 반씩 섞어요 (게시판 14, 91차 670).
            Assert.That((result.Korean, result.Math, result.English, result.Inquiry), Is.EqualTo((53, 73, 53, 73)));
            Assert.That(result.Score, Is.EqualTo(68.0).Within(0.001));
            Assert.That(result.Grade, Is.EqualTo("S"));
            Assert.That(result.CutVersion, Is.EqualTo(SuneungRules.NewestCuts));
        }

        [Test]
        public void HumanitiesTrackUsesLanguageForInquiry()
        {
            SuneungResult result = SuneungSystem.Take(Gauges(40, 80), "humanities", 65);
            Assert.That(result.Inquiry, Is.EqualTo(53));
            Assert.That(result.Score, Is.EqualTo(58.0).Within(0.001));
            Assert.That(result.Grade, Is.EqualTo("A"));
        }

        [Test]
        public void ArtsTrackUsesArtForInquiry()
        {
            SuneungResult result = SuneungSystem.Take(Gauges(40, 80, art: 90), "arts", 65);
            Assert.That(result.Inquiry, Is.EqualTo(78));
        }

        [Test]
        public void ArtsScoreMixesPracticalWithHigherOfArtAndSports()
        {
            double score = SuneungSystem.ArtsScore(70.0, Gauges(0, 0, art: 60, sports: 90));
            Assert.That(score, Is.EqualTo(80.0).Within(0.001));
        }

        [Test]
        public void UnknownTrackThrows()
        {
            Assert.Throws<System.ArgumentException>(() => SuneungSystem.Take(Gauges(10, 10), "none", 65));
        }
    }
}
