using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>꺼 둔 동안 요약 팝업이에요 (구현계획_오프라인 Task 3, O10, 결정 357). 문구는 제안 문구예요.</summary>
    public sealed class PresenterOfflineTests
    {
        private const long Minute = 60000;
        private const long Hour = 60 * Minute;

        private static OfflineReport Report()
        {
            return new OfflineReport
            {
                OfflineMillis = 2 * Hour + 5 * Minute,
                UsedMillis = 2 * Hour + 5 * Minute,
                Days = 12,
                MoneyBefore = 100_000,
                MoneyAfter = 152_000,
                Pays = 1,
            };
        }

        [Test]
        public void DurationShowsHoursMinutesOrSeconds()
        {
            Assert.That(UiText.Duration(2 * Hour + 5 * Minute), Is.EqualTo("2시간 5분"));
            Assert.That(UiText.Duration(Hour), Is.EqualTo("1시간"));
            Assert.That(UiText.Duration(5 * Minute + 30000), Is.EqualTo("5분"));
            Assert.That(UiText.Duration(40000), Is.EqualTo("40초"));
            Assert.That(UiText.Duration(0), Is.EqualTo("0초"));
        }

        [Test]
        public void SummaryLines()
        {
            OfflineReport r = Report();
            r.Lines.Add("3월 2일 강제 야근을 놓쳤어요");
            r.OutageReports.Add("3월 5일 서버 장애를 놓쳤어요");
            FamilyPopupData popup = OfflinePresenter.Summary(r);
            Assert.That(popup.Title, Is.EqualTo("꺼 둔 동안"));
            string[] lines = popup.Message.Split('\n');
            Assert.That(lines[0], Is.EqualTo("꺼 둔 시간 2시간 5분 · 12일 지났어요"));
            Assert.That(lines[1], Is.EqualTo("번 돈 +₩ 52,000"));
            Assert.That(lines[2], Is.EqualTo("월급 1번"));
            Assert.That(lines[3], Is.EqualTo("3월 2일 강제 야근을 놓쳤어요"));
            Assert.That(lines[4], Is.EqualTo("장애 리포트 · 3월 5일 서버 장애를 놓쳤어요"));
            Assert.That(lines, Has.Length.EqualTo(5));
        }

        [Test]
        public void NoPayLineBeforeWork()
        {
            OfflineReport r = Report();
            r.Pays = 0;
            r.MoneyAfter = r.MoneyBefore;
            string message = OfflinePresenter.Summary(r).Message;
            Assert.That(message, Does.Not.Contain("월급"));
            Assert.That(message, Does.Not.Contain("번 돈"));
        }

        [Test]
        public void CappedAndClockBack()
        {
            OfflineReport capped = Report();
            capped.Capped = true;
            Assert.That(OfflinePresenter.Summary(capped).Message, Does.Contain("8시간까지만 진행했어요"));

            var back = new OfflineReport { ClockBack = true };
            string message = OfflinePresenter.Summary(back).Message;
            Assert.That(message, Does.Contain("기기 시계가 뒤로 가서 진행하지 않았어요"));
            Assert.That(message, Does.Not.Contain("지났어요"));
        }

        [Test]
        public void StopTexts()
        {
            Assert.That(UiText.OfflineStopText(OfflineStop.StageStep), Is.EqualTo("할 일이 기다리고 있어요"));
            Assert.That(UiText.OfflineStopText(OfflineStop.NeedsChoice), Is.EqualTo("고를 차례예요"));
            Assert.That(UiText.OfflineStopText(OfflineStop.Hospital), Is.EqualTo("입원했어요"));
            Assert.That(UiText.OfflineStopText(OfflineStop.SpanEnded), Is.EqualTo("기간이 끝났어요"));
            Assert.That(UiText.OfflineStopText(OfflineStop.Popup), Is.EqualTo("확인할 일이 기다리고 있어요"));
            Assert.That(UiText.OfflineStopText(OfflineStop.TimeUsed), Is.Empty);
        }

        // 5분 안에 돌아왔고 일이 없었으면 팝업을 건너뛰어요. 월급·놓친 사건·멈춤이 있으면 띄워요 (게시판 46).
        [Test]
        public void ShortQuietAbsenceSkipsThePopup()
        {
            var quiet = new OfflineReport { Days = 3, OfflineMillis = 4 * Minute };
            Assert.That(OfflinePresenter.Worth(quiet), Is.False);
            quiet.Pays = 1;
            Assert.That(OfflinePresenter.Worth(quiet), Is.True, "월급");
            quiet.Pays = 0;
            quiet.Stop = OfflineStop.StageStep;
            Assert.That(OfflinePresenter.Worth(quiet), Is.True, "멈춤");
            quiet.Stop = OfflineStop.TimeUsed;
            quiet.Lines.Add("놓친 일");
            Assert.That(OfflinePresenter.Worth(quiet), Is.True, "사건");
        }

        [Test]
        public void GaugeChangesAreListed()
        {
            OfflineReport r = Report();
            r.GaugeChanges[GaugeType.Stamina] = -12;
            r.GaugeChanges[GaugeType.Mental] = 3;
            r.GaugeChanges[GaugeType.Health] = 0;
            Assert.That(OfflinePresenter.Summary(r).Message.Split('\n'), Has.Member("체력 −12 · 멘탈 +3"));
        }

        // 8시간 안내는 정말 다 썼을 때만이에요. 그 앞에서 멈췄으면 멈춘 곳 이름만 알려요 (게시판 79).
        [Test]
        public void CapLineOnlyWhenAllOfItWasUsed()
        {
            OfflineReport r = Report();
            r.Capped = true;
            r.Stop = OfflineStop.StageStep;
            r.StopName = "연말 결산";
            string message = OfflinePresenter.Summary(r).Message;
            Assert.That(message, Does.Not.Contain("8시간까지만").And.Contain("연말 결산에서 멈췄어요"));
        }

        [Test]
        public void StopLineEndsSummary()
        {
            OfflineReport r = Report();
            r.Stop = OfflineStop.Hospital;
            string[] lines = OfflinePresenter.Summary(r).Message.Split('\n');
            Assert.That(lines[lines.Length - 1], Is.EqualTo("입원했어요"));
        }

        // 팝업에 스크롤이 없어서 사건·장애 리포트 줄은 MaxEventLines줄까지만 보여 주고 나머지는 한 줄로 세요 (제안 문구).
        [Test]
        public void EventLinesCapped()
        {
            OfflineReport r = Report();
            for (var i = 0; i < OfflinePresenter.MaxEventLines + 1; i++)
            {
                r.Lines.Add("사건 " + i);
            }

            r.OutageReports.Add("장애");
            string[] lines = OfflinePresenter.Summary(r).Message.Split('\n');
            Assert.That(lines[3], Is.EqualTo("사건 0"), "앞 세 줄은 시간·번 돈·월급");
            const int max = OfflinePresenter.MaxEventLines;
            Assert.That(lines[2 + max], Is.EqualTo("사건 " + (max - 1)));
            Assert.That(lines[3 + max], Is.EqualTo("그 밖에 2건 더 있었어요"));
            Assert.That(lines, Has.Length.EqualTo(4 + max));

            r.Lines.RemoveRange(max - 1, 2);
            Assert.That(OfflinePresenter.Summary(r).Message, Does.Not.Contain("그 밖에"), "꼭 맞으면 다 보여요");
        }

        [Test]
        public void WorthNeedsADayOrClockBack()
        {
            Assert.That(OfflinePresenter.Worth(new OfflineReport()), Is.False);
            Assert.That(OfflinePresenter.Worth(new OfflineReport { Days = 1, OfflineMillis = 10 * Minute }), Is.True);
            Assert.That(OfflinePresenter.Worth(new OfflineReport { ClockBack = true }), Is.True);
        }
    }
}
