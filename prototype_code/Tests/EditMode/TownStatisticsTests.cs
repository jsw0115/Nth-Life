using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 장소 전략마다의 고교 도달률과 조기 종료율을 출력해요 (마을 방치 화면 설계 8장). 수치 판정은 하지 않아요.
    /// </summary>
    [Category("Statistics")]
    public sealed class TownStatisticsTests
    {
        private const int Plays = 1000;

        private static readonly object[] s_strategies =
        {
            new object[] { "학교만", new[] { Place.School } },
            new object[] { "놀이터만", new[] { Place.Playground } },
            new object[] { "학원만", new[] { Place.Academy } },
            new object[] { "집만", new[] { Place.Home } },
            new object[] { "돌아가며", new[] { Place.School, Place.Playground, Place.Academy, Place.Home } },
        };

        [TestCaseSource(nameof(s_strategies))]
        public void ReportRates(string name, Place[] route)
        {
            PrototypeRulesData rules = TestData.Rules();
            SchoolTable schools = TestData.Schools();
            var session = new SchoolLifeSession(TestData.Choices(), schools, rules, new SystemRandom(7));
            var passed = new int[schools.schools.Length];
            int early = 0;
            for (int i = 0; i < Plays; i++)
            {
                Play(session, new TownLoop(session, rules), route, i % rules.allowance_per_slot.Length);
                early += session.IsEarlyEnded ? 1 : 0;
                if (!session.IsEarlyEnded)
                {
                    foreach (SchoolData school in session.GetEligibleSchools())
                    {
                        passed[System.Array.FindIndex(schools.schools, s => s.id == school.id)]++;
                    }
                }
            }

            TestContext.WriteLine($"{name}: 조기 종료 {early * 100.0 / Plays:F1}%");
            for (int i = 0; i < passed.Length; i++)
            {
                TestContext.WriteLine($"{name}: {schools.schools[i].name} {passed[i] * 100.0 / Plays:F1}%");
            }

            Assert.That(session.IsEarlyEnded || session.IsSchoolLifeComplete, Is.True);
        }

        // 선택 칸은 고를 수 있는 첫 보기(위험하면 강제 휴식)를 고르고, 장소는 route를 차례로 돌아요.
        // 위험해서 멈추면 같은 장소를 다시 눌러요 (가장 둔한 플레이어).
        private static void Play(SchoolLifeSession session, TownLoop loop, Place[] route, int tier)
        {
            session.Start(tier);
            int step = 0;
            while (!session.IsSchoolLifeComplete && !session.IsEarlyEnded)
            {
                SlotKind kind = loop.Begin();
                if (kind == SlotKind.Hospital)
                {
                    session.ConfirmHospital();
                    loop.Finish(Place.Home);
                }
                else if (kind == SlotKind.Choice)
                {
                    PickFirst(session, loop);
                }
                else
                {
                    loop.Tap(route[step++ % route.Length]);
                    loop.Arrive();
                    loop.Tap(loop.Place);
                    while (!loop.Tick(TownLoop.MaxStep))
                    {
                    }
                }
            }
        }

        private static void PickFirst(SchoolLifeSession session, TownLoop loop)
        {
            if (loop.Slot.ForcedRestAvailable)
            {
                session.ChooseForcedRest();
                loop.Finish(Place.Home);
                return;
            }

            ChoiceData pick = loop.Slot.Affordable[0];
            session.Choose(pick);
            loop.Finish(Places.Of(pick));
        }
    }
}
