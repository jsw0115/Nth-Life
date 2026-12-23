using NUnit.Framework;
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

        // 0.5는 미니게임 오프셋 0이에요 ((int)(0.5 * 41) - 20 == 0).
        private static FakeRandom NoOffset() => new FakeRandom(0.5, 0.5, 0.5, 0.5);

        [Test]
        public void GradeBoundaries()
        {
            // 놀이를 넣고 다시 정한 컷 (게시판 14, 결정 87 방법, 분포 보고 테스트의 제안값을 0.5점 단위로 반올림)
            Assert.That(SuneungSystem.GradeOf(61.5, false), Is.EqualTo("S"));
            Assert.That(SuneungSystem.GradeOf(61.4, false), Is.EqualTo("A"));
            Assert.That(SuneungSystem.GradeOf(52.5, false), Is.EqualTo("A"));
            Assert.That(SuneungSystem.GradeOf(44.0, false), Is.EqualTo("B"));
            Assert.That(SuneungSystem.GradeOf(35.5, false), Is.EqualTo("C"));
            Assert.That(SuneungSystem.GradeOf(27.0, false), Is.EqualTo("D"));
            Assert.That(SuneungSystem.GradeOf(26.9, false), Is.EqualTo("E"));
            Assert.That(SuneungSystem.GradeOf(46.5, true), Is.EqualTo("S"));
            Assert.That(SuneungSystem.GradeOf(46.4, true), Is.EqualTo("A"));
            Assert.That(SuneungSystem.GradeOf(24.5, true), Is.EqualTo("D"));
        }

        [Test]
        public void OldExamsKeepTheOldCuts()
        {
            Assert.That(SuneungSystem.GradeOf(48.5, false, true), Is.EqualTo("S"));
            Assert.That(SuneungSystem.GradeOf(1.9, false, true), Is.EqualTo("E"));
            Assert.That(SuneungSystem.GradeOf(33.4, true, true), Is.EqualTo("A"));
        }

        [Test]
        public void ScienceTrackWeightsMathAndInquiry()
        {
            SuneungResult result = SuneungSystem.Take(Gauges(40, 80), "science", NoOffset());
            // 맡긴 영역: (58 + 능력치 × 0.3)과 능력치를 반씩 섞어요 (게시판 14).
            Assert.That(result.Korean, Is.EqualTo(55));
            Assert.That(result.Math, Is.EqualTo(81));
            Assert.That(result.English, Is.EqualTo(55));
            Assert.That(result.Inquiry, Is.EqualTo(81));
            Assert.That(result.Score, Is.EqualTo(74.5).Within(0.001));
            Assert.That(result.Grade, Is.EqualTo("S"));
        }

        [Test]
        public void HumanitiesTrackUsesLanguageForInquiry()
        {
            SuneungResult result = SuneungSystem.Take(Gauges(40, 80), "humanities", NoOffset());
            Assert.That(result.Inquiry, Is.EqualTo(55));
            Assert.That(result.Score, Is.EqualTo(61.5).Within(0.001));
            Assert.That(result.Grade, Is.EqualTo("S"));
        }

        [Test]
        public void ArtsTrackUsesArtForInquiry()
        {
            SuneungResult result = SuneungSystem.Take(Gauges(40, 80, art: 90), "arts", NoOffset());
            Assert.That(result.Inquiry, Is.EqualTo(88));
        }

        [Test]
        public void ArtsScoreMixesPracticalWithHigherOfArtAndSports()
        {
            double score = SuneungSystem.ArtsScore(70.0, Gauges(0, 0, art: 60, sports: 90));
            Assert.That(score, Is.EqualTo(80.0).Within(0.001));
        }

        [Test]
        public void RandomOffsetIsClampedTo0To100()
        {
            SuneungResult high = SuneungSystem.Take(Gauges(100, 100), "science", new FakeRandom(0.99, 0.99, 0.99, 0.99));
            Assert.That(high.Korean, Is.EqualTo(100));
            Assert.That(high.Score, Is.EqualTo(100.0).Within(0.001));
            SuneungResult low = SuneungSystem.Take(Gauges(0, 0), "science", new FakeRandom(0.0, 0.0, 0.0, 0.0));
            Assert.That(low.Korean, Is.EqualTo(19), "능력치 0이어도 맡기면 (58 − 20) ÷ 2점이에요");
        }

        [Test]
        public void UnknownTrackThrows()
        {
            Assert.Throws<System.ArgumentException>(() => SuneungSystem.Take(Gauges(10, 10), "none", NoOffset()));
        }
    }
}
