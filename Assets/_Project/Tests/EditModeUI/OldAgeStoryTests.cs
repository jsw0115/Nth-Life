using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;
using TMPro;
using static NthLife.UI.Tests.EndingFlowTests;

namespace NthLife.UI.Tests
{
    /// <summary>노후 5년마다 뜨는 이야기 카드와 은퇴하는 날의 송별회예요 (게시판 76).</summary>
    public sealed class OldAgeStoryTests
    {
        private const string FarewellTitle = "송별회";

        // 이야기가 갈리는 가족 상태 전부예요: 소꿉친구가 있고 없는 것도 섞어요.
        internal static IEnumerable<OldAgeFacts> AllFacts() =>
            from rival in new[] { "", "가나다라마바사아" }
            from facts in new[]
            {
                new OldAgeFacts(Relation.Single, "", false, rival),
                new OldAgeFacts(Relation.Unmarried, "", false, rival),
                new OldAgeFacts(Relation.Dating, "", false, rival),
                new OldAgeFacts(Relation.Married, "", false, rival),
                new OldAgeFacts(Relation.Married, "가나다라마바사아", false, rival),
                new OldAgeFacts(Relation.Married, "가나다라마바사아", true, rival),
            }
            select facts;

        // 몇 살에 은퇴하든 한 인생에 같은 이야기가 두 번 안 나오고, 묶음마다 꼭 하나 있어요. 60세면 여덟 장이에요.
        [Test]
        public void NoLifeRepeatsAStory()
        {
            foreach (OldAgeFacts facts in AllFacts())
            {
                for (var retire = 21; retire < RetirementRules.EndAge; retire++)
                {
                    List<string> titles =
                        BundleEnds(retire).Select(end => OldAgeStories.Pick(end, facts)?.Title).ToList();
                    Assert.That(titles, Is.Unique, $"{retire}세 은퇴, {facts.Relation}");
                    Assert.That(titles, Has.None.Null, $"{retire}세 은퇴, {facts.Relation}");
                }
            }

            Assert.That(BundleEnds(60).Count(), Is.EqualTo(8));
        }

        // 나이를 말하는 카드는 그 나이에만 그렇게 불러요. 은퇴한 나이에 따라 묶음이 끝나는 나이가 달라요 (게시판 76).
        [Test]
        public void AgeNamingCardsMatchTheRealAge()
        {
            (string word, int age)[] named = { ("팔순", 80), ("환갑", 60), ("예순", 60), ("백 번째", 100) };
            foreach (OldAgeFacts facts in AllFacts())
            {
                foreach (int end in Enumerable.Range(21, 79).SelectMany(BundleEnds).Where(end => end >= 25))
                {
                    OldAgeStory story = OldAgeStories.Pick(end, facts);
                    string text = $"{story.Title} {story.Message}";
                    foreach ((string word, int age) in named)
                    {
                        Assert.That(!text.Contains(word) || end == age, Is.True, $"{end}세: {text}");
                    }

                    foreach (Match match in Regex.Matches(text, @"(\d+)(?:세|번째 생일)"))
                    {
                        Assert.That(int.Parse(match.Groups[1].Value), Is.EqualTo(end), text);
                    }
                }
            }
        }

        // 자녀 결혼 이야기는 처음 결혼한 자녀가 서른이 된 묶음에 한 번이에요. 묶음이 어느 칸에 끝나도 그래요 (게시판 76).
        [Test]
        public void WeddingHappensInExactlyOneBundle()
        {
            Child[] three =
            {
                new Child("하늘", Sex.Girl, 0, false, true), new Child("바다", Sex.Boy, 4, true, true),
                new Child("구름", Sex.Girl, 8, true, true),
            };
            for (var offset = 0; offset < 20; offset++)
            {
                string[] weddings = Enumerable.Range(0, 16)
                    .Select(i => OldAgeFacts.WeddingOf(three, offset + i * 20))
                    .Where(name => name.Length > 0).ToArray();
                Assert.That(weddings, Is.EqualTo(new[] { "바다" }));
            }
        }

        // 서른이 되는 칸부터 다섯 해까지예요. 자녀가 없거나 결혼하지 않았으면 없어요.
        [TestCase(true, 119, "")]
        [TestCase(true, 120, "하늘")]
        [TestCase(true, 139, "하늘")]
        [TestCase(true, 140, "")]
        [TestCase(false, 120, "")]
        public void WeddingBoundaries(bool married, int slotsDone, string name)
        {
            Child[] one = { new Child("하늘", Sex.Girl, 0, married, true) };
            Assert.That(OldAgeFacts.WeddingOf(one, slotsDone), Is.EqualTo(name));
            Assert.That(OldAgeFacts.WeddingOf(new Child[0], slotsDone), Is.Empty);
        }

        [Test]
        public void WeddingReplacesThatBundlesStory()
        {
            var facts = new OldAgeFacts(Relation.Married, "하늘", true, "", "하늘");
            foreach (int end in new[] { 60, 65, 70 })
            {
                OldAgeStory story = OldAgeStories.Pick(end, facts);
                Assert.That(story.Title, Is.EqualTo("자녀 결혼"));
                Assert.That(story.Message, Does.Contain("하늘"));
            }
        }

        // 게임에서도 결혼한 자녀가 서른이 된 묶음 뒤에 떠요. 다음 묶음에는 다시 안 떠요.
        [Test]
        public void WeddingCardInPlayOnce()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.AddMoney(3_000_000_000L);
                while (jobs.School.SlotsDone < 100)
                {
                    jobs.School.PassRetiredSlot(); // 자녀 나이는 지난 칸으로 세요
                }

                var data = new FamilySaveData
                {
                    has_family = true, relation = (int)Relation.Married, spouse = (int)SpouseJob.Office,
                };
                data.children.Add(new ChildSaveData
                {
                    name = "하늘", born_slot = jobs.School.SlotsDone - 100, // 이 묶음에 서른
                    married = true, marry_rolled = true,
                });
                rig.Get<FinanceSession>("_finance").RestoreFamily(data);
                Click(rig, "5년 보내기");
                Click(rig, "확인");
                Assert.That(Title(rig), Is.EqualTo("자녀 결혼"));
                Click(rig, Buttons(rig)[0]);
                Click(rig, "5년 보내기");
                Click(rig, "확인");
                Assert.That(Title(rig), Is.Not.EqualTo("자녀 결혼").And.Not.EqualTo("노후"));
            }
        }

        private static IEnumerable<int> BundleEnds(int retire)
        {
            for (int age = retire; age < RetirementRules.EndAge;)
            {
                age = Math.Min(age + RetirementRules.BundleYears, RetirementRules.EndAge);
                yield return age;
            }
        }

        // 60세부터 100세까지의 이야기만 세어도 열 가지가 넘고, 미혼·비혼·자녀 없는 부부는 다른 이야기를 봐요.
        [Test]
        public void StoriesDependOnFamily()
        {
            List<string> titles = AllFacts()
                .SelectMany(f => BundleEnds(60).Select(end => OldAgeStories.Pick(end, f).Title)).Distinct().ToList();
            Assert.That(titles.Count, Is.GreaterThanOrEqualTo(10));
            string[] trips = AllFacts().Take(5).Select(f => OldAgeStories.Pick(65, f).Message).ToArray();
            Assert.That(trips, Is.Unique, "65세 여행은 가족마다 달라요");
            foreach (OldAgeFacts alone in AllFacts().Where(f => f.Relation != Relation.Married))
            {
                string all = string.Join("\n", BundleEnds(21).Select(end => OldAgeStories.Pick(end, alone).Message));
                Assert.That(all, Does.Not.Contain("배우자").And.Not.Contain("손주").And.Not.Contain("온 가족"));
            }
        }

        // 결과 카드를 닫으면 이야기 한 장이 뜨고, 고르면 멘탈이나 건강이 조금 바뀌고 저장한 뒤 노후 카드예요.
        [TestCase(0, GaugeType.Mental, RetirementRules.StoryMental)]
        [TestCase(1, GaugeType.Health, RetirementRules.StoryHealth)]
        public void StoryFollowsTheResultCard(int choice, GaugeType type, int gain)
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.AddMoney(3_000_000_000L);
                Click(rig, "5년 보내기");
                OldAgeStory story = OldAgeStories.Pick(jobs.School.Age, Facts(rig));
                Assert.That(Title(rig), Does.Contain("→"), "결과 카드가 먼저예요");
                Click(rig, "확인");
                Assert.That((Title(rig), Message(rig)), Is.EqualTo((story.Title, story.Message)));
                Assert.That(Buttons(rig).Length, Is.EqualTo(2));
                jobs.School.Gauges.Set(type, 50);
                Click(rig, Buttons(rig)[choice]);
                Assert.That(jobs.School.Gauges.Get(type), Is.EqualTo(50 + gain));
                Assert.That(Title(rig), Is.EqualTo("노후"));
                Assert.That(TownRig.NewSaves(rig.Files, true).Data.life.in_progress, Is.True);
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That(again.Session.Gauges.Get(type), Is.EqualTo(50 + gain), "고른 것을 저장했어요");
                }
            }
        }

        private static OldAgeFacts Facts(TownRig rig) => new OldAgeFacts(
            rig.Get<FinanceSession>("_finance").Family.Relation, "", false, rig.Get<Rival>("_rival").Name);

        // 대출 카드로 멈춘 묶음은 끝까지 간 뒤에 이야기가 나와요: 멈춘 결과 뒤에는 안 나와요.
        [Test]
        public void StoppedBundleTellsItsStoryAtTheEnd()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.AddMoney(-jobs.School.Money);
                int end = jobs.School.Age + RetirementRules.BundleYears;
                Click(rig, "5년 보내기");
                Assert.That(Title(rig), Is.EqualTo(EndingPresenter.LoanTitle), "이야기가 끼지 않아요");
                jobs.School.AddMoney(3_000_000_000L); // 받은 뒤에는 끝까지 안 모자라요
                Click(rig, "대출 받기");
                Assert.That(jobs.School.Age, Is.EqualTo(end));
                Click(rig, "확인");
                Assert.That(Title(rig), Is.EqualTo(OldAgeStories.Pick(end, Facts(rig)).Title));
            }
        }

        // 100세에 닿은 묶음도 이야기를 본 뒤 마무리예요. 고른 것이 행복한 노후의 멘탈 50에 들어가요.
        [Test]
        public void LastStoryComesBeforeTheFinal()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.AddMoney(3_000_000_000L);
                while (jobs.School.Age < 99)
                {
                    jobs.School.AddLeaveYear();
                }

                rig.Call("NextSlot");
                Click(rig, "1년 보내기");
                Click(rig, "확인");
                Assert.That(Title(rig), Is.EqualTo(OldAgeStories.Pick(100, Facts(rig)).Title));
                jobs.School.Gauges.Set(GaugeType.Health, 100);
                jobs.School.Gauges.Set(GaugeType.Mental, 50 - RetirementRules.StoryMental);
                Click(rig, Buttons(rig)[0]);
                Assert.That(FinalTexts(rig), Does.Contain("행복한 노후"));
            }
        }

        // 은퇴하는 결산 뒤에 송별회 카드가 한 번 떠요: 다닌 햇수, 최고 직급, 함께한 후배. 닫으면 노후예요.
        [Test]
        public void FarewellShowsYearsRankAndJuniors()
        {
            JobPlay jobs = Ceo(out WorkSession work);
            using (TownRig rig = Rig(jobs, work))
            {
                Ledger(rig).Record(new[] { EndingKind.Ceo, EndingKind.Fire, EndingKind.InvestGod });
                jobs.School.AddMoney(1_000_000_000L);
                Assert.That(work.Hire() && work.Hire(), Is.True);
                string[] juniors = work.Team.Members.Select(m => m.Name).ToArray();
                work.ReserveRetirement();
                SettleOnly(rig, jobs);
                Assert.That(work.IsRetired, Is.True);
                Assert.That(Title(rig), Is.EqualTo(FarewellTitle));
                Assert.That(Message(rig), Does.Contain($"{work.TotalYears}년").And.Contain(work.RankName));
                foreach (string name in juniors)
                {
                    Assert.That(Message(rig), Does.Contain(name));
                }

                Click(rig, "고마웠어요");
                Assert.That(Title(rig), Is.EqualTo("노후"));
            }
        }

        // 후배가 없으면 후배 줄이 없어요. 사직·100세 마무리에는 송별회가 없어요.
        [Test]
        public void FarewellOnlyWhenRetiringIntoOldAge()
        {
            WorkCardData card = EndingPresenter.Farewell(1, "사원", Array.Empty<string>(), () => { });
            Assert.That(card.Message, Does.Contain("1년").And.Not.Contain("후배"));
            JobPlay jobs = Hired(out WorkSession work, 30);
            using (TownRig rig = Rig(jobs, work))
            {
                work.RequestResign();
                SettleOnly(rig, jobs);
                Assert.That(work.Resigned, Is.True);
                Assert.That(Title(rig), Is.Not.EqualTo(FarewellTitle));
            }

            JobPlay old = CeoAt99(out WorkSession boss);
            using (TownRig rig = Rig(old, boss))
            {
                boss.ReserveRetirement();
                SettleOnly(rig, old);
                Assert.That(Title(rig), Is.Null);
                Assert.That(FinalTexts(rig), Does.Contain("인생 마무리"));
            }
        }

        // 은퇴했는데 뒤 마을에 [회사]가 지금 장소로 남거나 다음 할 일 안내가 남지 않아요.
        [Test]
        public void TownBehindOldAgeIsHome()
        {
            using (TownRig rig = Retired(out _, out _))
            {
                rig.Map.Teleport(Place.Work);
                rig.Map.SetHint("다음은 회사 · 다시 누르면 취소", false);
                rig.Call("NextSlot");
                rig.Call("Update"); // 다음 프레임이 표시를 되돌리지 않는지도 봐요
                Assert.That(Title(rig), Is.EqualTo("노후"));
                Assert.That(rig.Map.Here, Is.EqualTo(Place.Home));
                string[] shown = rig.Map.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToArray();
                Assert.That(shown, Has.None.Contains("다음은"), "안내 줄을 감춰요");
            }
        }
    }
}
