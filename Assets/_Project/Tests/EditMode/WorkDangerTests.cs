using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 어른(직장 단계)의 위험 멈춤이에요: 생존 게이지가 경고 기준 미만이면 집 밖에서 시간이 멈추고, 집에서는 강제 휴식이에요
    /// (결정 348, 구현계획_알림대기열 Task 1). 코드는 학교 단계와 같아서 지금 동작을 못 박아요.
    /// </summary>
    public sealed class WorkDangerTests
    {
        private PrototypeRulesData _rules;
        private SchoolLifeSession _school;
        private TownLoop _loop;
        private int _days;

        // 경고 기준보다 낮아 위험한 멘탈 (기준 값은 데이터에서 읽어요).
        private int Danger => _rules.warning_threshold - 10;

        [SetUp]
        public void SetUp()
        {
            _rules = TestData.Rules();
            _days = 0;
        }

        // 직장 첫 칸 앞의 판에서 멘탈을 그 값으로 맞추고 마을 진행을 만들어요 (칸 사이).
        private void Rig(int mental)
        {
            (_school, _) = WorkSessionTests.BeginWork(_rules, 40);
            _school.Gauges.Set(GaugeType.Mental, mental);
            _loop = new TownLoop(_school, _rules);
            _loop.DayPassed += _ => _days++;
        }

        // 그 장소를 눌러 새 칸을 시작하고 도착해요.
        private void GoTo(Place place)
        {
            _loop.Tap(place);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place), "직장 단계는 모든 칸이 장소 칸이에요");
            _loop.Arrive();
        }

        private bool Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += TownLoop.MaxStep)
            {
                if (_loop.Tick(TownLoop.MaxStep))
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void AwayFromHomePauses()
        {
            Rig(Danger);
            GoTo(Place.School); // 직장 단계에서 학교 버튼은 회사예요
            Assert.That(_loop.Place, Is.EqualTo(Place.Work));
            Assert.That(_loop.Paused, Is.True);
            Assert.That(Wait(20f), Is.False);
            Assert.That(_loop.DayIndex, Is.EqualTo(0));
            Assert.That(_days, Is.EqualTo(0), "하루도 안 지나서 월급날도 안 와요");
        }

        [Test]
        public void TapResumes()
        {
            Rig(Danger);
            GoTo(Place.School);
            Assert.That(_loop.Paused, Is.True, "멈춘 채 도착해요");
            _loop.Tap(Place.School);
            Assert.That(_loop.Paused, Is.False);
            Assert.That(Wait(_loop.SlotLength + 1f), Is.True);
        }

        [Test]
        public void AtHomeRests()
        {
            Rig(Danger);
            GoTo(Place.Home);
            Assert.That(_loop.Paused, Is.False);
            Assert.That(_loop.Resting, Is.True);
            Assert.That(Wait(_loop.SlotLength + 1f), Is.True);
            Assert.That(_school.History[_school.History.Count - 1].Label, Is.EqualTo("강제 휴식"));
        }

        // 칸을 시작할 때 생존 게이지가 먼저 줄어요(칸 감소). 그래서 시작한 뒤 멘탈이 value가 되도록 줄어들 몫을 미리 더해 둬요.
        private void RigForMentalAfterBegin(int value)
        {
            Rig(100);
            GoTo(Place.School);
            int decay = _school.SlotDecay(GaugeType.Mental);
            Rig(value + decay);
            GoTo(Place.School);
            Assert.That(_school.Gauges.LowestSurvival(), Is.EqualTo(value), "다른 게이지는 더 높아서 가장 낮은 값이 멘탈이에요");
        }

        [Test]
        public void ThresholdIsExclusive()
        {
            RigForMentalAfterBegin(_rules.warning_threshold);
            Assert.That(_loop.Paused, Is.False, "기준과 같으면 멈추지 않아요");
            RigForMentalAfterBegin(_rules.warning_threshold - 1);
            Assert.That(_loop.Paused, Is.True, "기준보다 1 낮으면 멈춰요");
        }
    }
}
