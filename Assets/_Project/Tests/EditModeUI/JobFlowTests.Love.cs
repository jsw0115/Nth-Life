using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NthLife.Core;
using NthLife.Gauges;
using NthLife.Tests;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    // 가족·연애 (게시판 69·5·70·3-3, CB-06 Task 8, CB-10).
    public sealed partial class JobFlowTests
    {
        private static string[] AtHomeNames(TownRig rig)
        {
            rig.Call("RefreshTown");
            rig.Map.SetCompanions(null); // 회사에서 나와 집에 있어요
            rig.Map.SetAway(null);
            rig.Map.Teleport(Place.Home);
            return rig.Map.Standing.Select(p => p.name).Where(n => n != null).ToArray();
        }

        [Test]
        public void SpouseAndChildStandAtHome()
        {
            using (TownRig rig = MarriedRig(30, child: true))
            {
                string[] names = AtHomeNames(rig);
                Assert.That(names, Is.EqualTo(new[] { rig.Get<Partner>("_partner").Name, "하늘" }), "배우자, 아이 차례");
                Assert.That(names[0], Is.Not.EqualTo("하늘").And.Not.Empty);
                Assert.That(rig.Map.Standing[0].look, Is.Not.Null);
                Assert.That(rig.Map.Standing[0].who, Does.EndWith("_worker"));

                rig.Map.SetAway("company");
                Assert.That(rig.Map.Standing.Select(p => p.name), Does.Not.Contain("하늘"), "회사에는 가족이 없어요");
            }
        }

        // 이름이 없는 옛 저장의 배우자는 켤 때 이름을 받고, 다시 켜도 같은 이름이에요.
        [Test]
        public void OldSpouseGetsANameAndKeepsIt()
        {
            using (TownRig saved = MarriedRig(30, child: true))
            {
                saved.Call("SaveLife");
                saved.Saves.Data.life.family.partner_name = string.Empty;
                MemorySaveStore files = OldFiles(saved.Saves.Data);
                string name;
                using (TownRig first = TownRig.Resumed(files))
                {
                    name = first.Get<Partner>("_partner").Name;
                    Assert.That(name, Is.Not.Empty.And.Not.EqualTo("하늘"));
                    first.Call("SaveLife");
                    Assert.That(first.Saves.Data.life.family.partner_name, Is.EqualTo(name));
                }

                using (TownRig second = TownRig.Resumed(files))
                {
                    Assert.That(second.Get<Partner>("_partner").Name, Is.EqualTo(name));
                }
            }
        }

        // 나이에 따라 침대(0살)·기는 아기(1살)·작은 어린이와 장난감(2~7살)·교복, 20살부터는 집에 없어요 (게시판 3-3-6).
        [Test]
        public void ChildrenGrowAtHome()
        {
            using (TownRig rig = MarriedRig(34))
            {
                Assert.That(AtHomeAged(rig, 0), Is.EqualTo(("", 1)), "0살은 침대만");
                Assert.That(AtHomeAged(rig, 1), Is.EqualTo(("", 1)), "1살은 기는 아기만");
                Assert.That(AtHomeAged(rig, 5), Is.EqualTo(("female_elementary", 1)), "장난감");
                Assert.That(AtHomeAged(rig, 10), Is.EqualTo(("female_elementary", 0)));
                Assert.That(AtHomeAged(rig, 15), Is.EqualTo(("female_middle", 0)));
                Assert.That(AtHomeAged(rig, 19), Is.EqualTo(("female_high", 0)));
                Assert.That(AtHomeAged(rig, 20), Is.EqualTo(("", 0)), "독립했어요");
            }
        }

        // 집에 선 아이의 모습 키와 아이 물건 수예요.
        private static (string, int) AtHomeAged(TownRig rig, int age)
        {
            FamilyLedger family = rig.Get<FinanceSession>("_finance").Family;
            SetChild(family, rig.Session.SlotsDone - age * GameCalendar.SlotsPerYear);
            AtHomeNames(rig);
            string who = rig.Map.Standing.Where(p => p.name == "하늘").Select(p => p.who).FirstOrDefault() ?? "";
            return (who, rig.Map.Things.Count - 1); // 결혼한 집의 베개·컵 하나를 빼요 (3-3-4)
        }

        private static void SetChild(FamilyLedger family, int bornSlot)
        {
            var list = (List<Child>)typeof(FamilyLedger)
                .GetField("_children", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(family);
            list.Clear();
            list.Add(new Child("하늘", Sex.Girl, bornSlot));
        }

        // 아기가 있는 밤에는 가끔 "으앙"이 떠요. 누르면 멘탈 +1이고, 아기가 없으면 울지 않아요.
        [TestCase(0, "으앙", 1)]
        [TestCase(5, "", 0)]
        public void BabyCriesAtNight(int age, string label, int mental)
        {
            using (TownRig rig = MarriedRig(34))
            {
                SetChild(rig.Get<FinanceSession>("_finance").Family, rig.Session.SlotsDone - age * 4);
                rig.Set("_cryRandom", new ConstantRandom(0.0));
                rig.Session.AddGauge(GaugeType.Mental, -20);
                int before = rig.Session.Gauges.Get(GaugeType.Mental);
                rig.Call("OnSleepChanged", true);
                rig.Call("ShowDay");
                Assert.That(rig.Map.TapBubbleShown ? rig.Map.TapBubbleLabel : "", Is.EqualTo(label));
                rig.Call("OnBubbleTapped");
                Assert.That(rig.Session.Gauges.Get(GaugeType.Mental) - before, Is.EqualTo(mental));
            }
        }

        // 머리 위 상태는 마감 > 독기 > 연애 차례로 하나만 떠요. 결혼하면 하트가 없고, 막 헤어졌으면 깨진 하트예요 (게시판 3-4).
        [Test]
        public void HeadMarkFollowsPriority()
        {
            using (TownRig rig = DatingRig(30))
            {
                Assert.That(MarkAfterRefresh(rig), Is.EqualTo(StatusMark.Love));
                WorkSession work = WorkOf(rig);
                typeof(WorkSession).GetProperty(nameof(WorkSession.Grit)).SetValue(work, true);
                Assert.That(MarkAfterRefresh(rig), Is.EqualTo(StatusMark.Grit));
                rig.Map.Step(0.1f);
                Assert.That(rig.Map.CurrentPose.Mood, Is.EqualTo(FaceMood.Fire), "눈에 불꽃");
                work.Inbox.Add(new InboxItem(WorkEventKind.DeadlineOvertime, WorkEvents.UnknownDay));
                Assert.That(MarkAfterRefresh(rig), Is.EqualTo(StatusMark.Deadline));
            }
        }

        [Test]
        public void HeartbreakShowsForAWhile()
        {
            using (TownRig rig = AgedRig(30))
            {
                rig.Get<Partner>("_partner").BreakUp(rig.Session.SlotsDone);
                Assert.That(MarkAfterRefresh(rig), Is.EqualTo(StatusMark.Heartbreak));
                rig.Get<Partner>("_partner").BreakUp(rig.Session.SlotsDone - 2);
                Assert.That(MarkAfterRefresh(rig), Is.EqualTo(StatusMark.None));
            }
        }

        // 직장 사건 말풍선은 서버·야근·마감·주식 그림이 서로 달라요 (게시판 47·3-4-6).
        [Test]
        public void WorkBubblesHaveTheirOwnPictures()
        {
            var kinds = new[]
            {
                WorkEventKind.ServerOutage, WorkEventKind.ForcedOvertime, WorkEventKind.DeadlineOvertime,
                WorkEventKind.StockRumor,
            };
            var pictures = kinds.Select(PixelIcons.WorkBubble).ToList();
            pictures.Add(PixelIcons.NoteBubble());
            Assert.That(pictures.Distinct().Count(), Is.EqualTo(5));
        }

        // 합격·승진 반짝이는 카드가 떠 있는 동안 기다렸다가 닫힌 뒤에 보이고 사라져요 (게시판 3-4-5).
        [Test]
        public void CelebrationWaitsForTheCard()
        {
            using (TownRig rig = AgedRig(30))
            {
                rig.Set("_celebrate", 3f);
                rig.Call("OpenFamilyMenu");
                rig.Call("Advance", 5f);
                Assert.That(rig.Get<float>("_celebrate"), Is.EqualTo(3f));
                rig.Call("CloseWorkCard");
                rig.Call("Advance", 0.1f);
                Assert.That(rig.Map.Mark, Is.EqualTo(StatusMark.Celebrate));
                rig.Call("Advance", 5f);
                Assert.That(rig.Map.Mark, Is.EqualTo(StatusMark.None));
            }
        }

        private static StatusMark MarkAfterRefresh(TownRig rig)
        {
            rig.Set("_celebrate", 0f); // 첫 출근 반짝이는 3초예요
            rig.Call("ShowHeadMark");
            return rig.Map.Mark;
        }

        // 만남 카드는 누구를 어디서 만났는지 보여 줘요. [괜찮아요]면 사귀지 않고 멘탈이 돌아가요 (게시판 3-3-1).
        [Test]
        public void MeetCardCanBeDeclined()
        {
            using (TownRig rig = AgedRig(30))
            {
                rig.Session.AddGauge(GaugeType.Mental, -30);
                int before = rig.Session.Gauges.Get(GaugeType.Mental);
                Meet(rig);
                Assert.That(CardTitle(rig), Is.EqualTo("새 인연"));
                string name = rig.Get<Partner>("_partner").Name;
                Assert.That(CardText(rig), Does.Contain(name).And.Contain("에서"));
                ClickCard(rig, "괜찮아요");
                FamilyLedger family = rig.Get<FinanceSession>("_finance").Family;
                Assert.That((family.Relation, family.Breakups), Is.EqualTo((Relation.Single, 0)));
                Assert.That(rig.Session.Gauges.Get(GaugeType.Mental), Is.EqualTo(before));
                Assert.That(rig.Get<Partner>("_partner").Name, Is.Empty);
            }
        }

        // 답하지 않은 만남은 사귀는 중이고 저장돼서, 이어 하면 카드가 다시 떠요 (E-08).
        [Test]
        public void UnansweredMeetIsSaved()
        {
            using (TownRig rig = AgedRig(30))
            {
                Meet(rig);
                Partner partner = rig.Get<Partner>("_partner");
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(resumed.Get<Partner>("_partner").Name, Is.EqualTo(partner.Name));
                    resumed.Call("ShowFamilyCardIfDue");
                    Assert.That(CardTitle(resumed), Is.EqualTo("새 인연"));
                    ClickCard(resumed, "만나 보기");
                    Assert.That(resumed.Get<Partner>("_partner").MeetMental, Is.EqualTo(-1));
                }
            }
        }

        // 한 해의 첫째·셋째 칸 끝에 데이트 카드가 떠요. 함께하면 멘탈이 오르고 다음 위기 확률이 줄어요.
        [TestCase("같이 놀기", 5, 0.5)]
        [TestCase("바쁘다고 하기", 0, 1.5)]
        public void DateCardChangesMoodOnly(string answer, int mental, double factor)
        {
            using (TownRig rig = DatingRig(30))
            {
                rig.Session.AddGauge(GaugeType.Mental, -30);
                SetSlotsDone(rig, rig.Session.SlotsDone / 4 * 4 + 1); // 첫째 칸 끝
                rig.Set("_familyRandom", new ConstantRandom(0.99));
                rig.Call("RollFamilyAtSlotEnd");
                rig.Call("ShowFamilyCardIfDue");
                Assert.That(CardTitle(rig), Is.EqualTo("데이트"));
                int before = rig.Session.Gauges.Get(GaugeType.Mental);
                ClickCard(rig, answer);
                Assert.That(rig.Session.Gauges.Get(GaugeType.Mental) - before, Is.EqualTo(mental));
                Assert.That(rig.Get<Partner>("_partner").BreakupFactor, Is.EqualTo(factor));
            }
        }

        // 사귀는 동안 카페에는 상대가 서 있어요 (게시판 3-3-1).
        [Test]
        public void PartnerWaitsAtTheCafe()
        {
            using (TownRig rig = DatingRig(30))
            {
                rig.Call("RefreshTown");
                rig.Map.SetCompanions(null);
                rig.Map.SetAway(null);
                rig.Map.SetVenue("cafe");
                rig.Map.Teleport(Place.Outing);
                string name = rig.Get<Partner>("_partner").Name;
                Assert.That(rig.Map.Standing.Select(p => p.name), Has.Member(name));
            }
        }

        // 이별이 뽑히면 먼저 위기 카드예요. 시간을 내면 다음 칸 끝에 70%로 붙잡고, 답이 없거나 두면 헤어져요 (게시판 3-3-2).
        [TestCase("시간 내기", 0.0, Relation.Dating, 0)]
        [TestCase("선물하기", 0.9, Relation.Single, 1)]
        [TestCase("그대로 두기", 0.0, Relation.Single, 1)]
        [TestCase(null, 0.0, Relation.Single, 1)]
        public void CrisisIsSettledAtTheNextSlot(string answer, double roll, Relation after, int breakups)
        {
            using (TownRig rig = DatingRig(30))
            {
                rig.Set("_loveRandom", new ConstantRandom(roll));
                rig.Set("_familyRandom", new FakeRandom(0.0)); // 이별이 뽑혀요
                rig.Call("RollFamilyAtSlotEnd");
                rig.Call("ShowFamilyCardIfDue");
                Assert.That(CardTitle(rig), Is.EqualTo("요즘 서운해 보여요"));
                if (answer != null)
                {
                    ClickCard(rig, answer);
                }

                FamilyLedger family = rig.Get<FinanceSession>("_finance").Family;
                Assert.That(family.Relation, Is.EqualTo(Relation.Dating), "이번 칸에는 아직 사귀어요");
                SetSlotsDone(rig, rig.Session.SlotsDone + 1);
                rig.Set("_familyRandom", new ConstantRandom(0.99));
                rig.Call("RollFamilyAtSlotEnd");
                Assert.That((family.Relation, family.Breakups), Is.EqualTo((after, breakups)));
                Assert.That(rig.Get<Partner>("_partner").CrisisSlot, Is.EqualTo(-1));
            }
        }

        // 상대 이름을 다시 맞춰도 위기는 그대로고, 저장해 켜도 이어져요 (게시판 3-3-2).
        [Test]
        public void CrisisSurvivesSyncAndResume()
        {
            using (TownRig rig = DatingRig(27))
            {
                rig.Call("RefreshTown");
                Partner partner = rig.Get<Partner>("_partner");
                string name = partner.Name;
                partner.StartCrisis(rig.Session.SlotsDone);
                rig.Call("RefreshTown");
                Assert.That(partner.CrisisSlot, Is.EqualTo(rig.Session.SlotsDone));
                rig.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Partner back = resumed.Get<Partner>("_partner");
                    Assert.That((back.Name, back.CrisisSlot), Is.EqualTo((name, rig.Session.SlotsDone)));
                }
            }
        }

        // 해의 마지막 칸에 붙잡았으면 상대의 청혼도 그대로 굴려요. 붙잡았다고 짧게 알려요 (게시판 3-3-2).
        [Test]
        public void HeldCrisisAtYearEndStillRollsTheProposal()
        {
            using (TownRig rig = DatingRig(27))
            {
                ReachLastSlot(rig);
                Partner partner = rig.Get<Partner>("_partner");
                partner.StartCrisis(rig.Session.SlotsDone);
                partner.Answer = CrisisAnswer.Tried;
                rig.Set("_loveRandom", new ConstantRandom(0.0)); // 붙잡아요
                rig.Set("_familyRandom", new ConstantRandom(0.0));
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                Assert.That(finance.Family.Relation, Is.EqualTo(Relation.Dating));
                Assert.That(finance.Family.ProposalDue, Is.True);
                Assert.That(partner.CrisisSlot, Is.LessThan(0));
                Assert.That(rig.Get<Queue<string>>("_familyFloats"), Has.Some.Contains("다시 가까워졌어요"));
            }
        }

        // 답하지 않은 위기는 꺼 둔 진행에서도 다음 칸 끝에 지금 규칙대로 헤어져요 (E-08).
        [Test]
        public void UnansweredCrisisBreaksUpOffline()
        {
            using (TownRig rig = DatingRig(27))
            {
                Partner partner = rig.Get<Partner>("_partner");
                partner.StartCrisis(rig.Session.SlotsDone - 1);
                rig.Call("SaveLife");
                BackgroundFor(rig, (long)(rig.Loop.DaysInSlot * 4 * GameCalendar.DaySeconds * 1000f));
                Assert.That(rig.Get<FinanceSession>("_finance").Family.Relation, Is.EqualTo(Relation.Single));
                Assert.That(partner.CrisisSlot, Is.LessThan(0));
            }
        }

        // 연애의 새 칸에 모두 값이 있는 판이에요 (옛 저장 시험).
        private static TownRig CourtingRig()
        {
            TownRig rig = DatingRig(27);
            rig.Call("RefreshTown");
            Partner partner = rig.Get<Partner>("_partner");
            partner.Meet("지우", 1, "카페", 10);
            partner.StartCrisis(2);
            typeof(Partner).GetProperty(nameof(Partner.MeetMental)).SetValue(partner, 10);
            (partner.Answer, partner.Mood) = (CrisisAnswer.Tried, DateMood.Close);
            (partner.DateDue, partner.RejectedSlot) = (true, 3);
            return rig;
        }

        // 내가 청혼해요: 26~45세, 사귄 지 한 해. 거절당하면 한 해 뒤에 다시 할 수 있어요 (게시판 3-3-3).
        [TestCase(0.0, "결혼했어요!", Relation.Married)]
        [TestCase(0.9, "아직은 아니래요", Relation.Dating)]
        public void ProposeFromTheFamilyMenu(double roll, string title, Relation after)
        {
            using (TownRig rig = DatingRig(30))
            {
                rig.Set("_loveRandom", new ConstantRandom(roll));
                rig.Call("OpenFamilyMenu");
                ClickCard(rig, "청혼하기");
                ClickCard(rig, "카페에서");
                Assert.That(CardTitle(rig), Is.EqualTo(title));
                Assert.That(rig.Get<FinanceSession>("_finance").Family.Relation, Is.EqualTo(after));
                if (after == Relation.Dating)
                {
                    ClickCard(rig, "알겠어요");
                    rig.Call("OpenFamilyMenu");
                    Assert.That(CardButtons(rig), Has.No.Member("청혼하기"));
                }
            }
        }

        [TestCase(25, -1)]
        [TestCase(46, -1)]
        [TestCase(30, 0)]
        public void CannotProposeTooEarly(int age, int since)
        {
            using (TownRig rig = DatingRig(System.Math.Min(age, 40))) // 도우미는 스무 해까지만 늘려요
            {
                while (rig.Session.Age < age)
                {
                    rig.Session.AddLeaveYear();
                }

                if (since == 0)
                {
                    rig.Get<Partner>("_partner").Meet("지우", rig.Session.SlotsDone); // 막 만났어요
                }

                rig.Call("OpenFamilyMenu");
                Assert.That(CardButtons(rig), Has.No.Member("청혼하기"));
            }
        }

        // 결혼 뒤 아기 계획을 한 번 물어요. 둘이 살면 쉬기 회복이 늘고 아기를 뽑지 않아요 (게시판 3-3-5).
        [Test]
        public void PlanCardFollowsTheWedding()
        {
            using (TownRig rig = DatingRig(30))
            {
                rig.Set("_loveRandom", new ConstantRandom(0.0));
                rig.Call("OpenFamilyMenu");
                ClickCard(rig, "청혼하기");
                ClickCard(rig, "집에서");
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                int rest = rig.Session.RecoveryBonusPercent;
                ClickCard(rig, CardButtons(rig).Contains("확인") ? "확인" : "지금 집에 살기");
                rig.Call("Update"); // 게임처럼 다음 프레임에 떠요
                Assert.That(CardTitle(rig), Is.EqualTo("아기 계획"));
                ClickCard(rig, "둘이 살래요");
                Assert.That(rig.Session.RecoveryBonusPercent, Is.EqualTo(rest + FamilyRules.TwoOnlyRestPercent));
                Assert.That(finance.Family.RollBirth(30, new ConstantRandom(0.0)), Is.False);
            }
        }

        // [가족]에서 연 아기 계획을 띄운 채 앱을 내려도 접고 꺼 둔 시간이 진행돼요 (E-08).
        [Test]
        public void MenuPlanCardFoldsWhenTheAppGoesAway()
        {
            using (TownRig rig = MarriedRig(30))
            {
                rig.Call("OpenFamilyMenu");
                ClickCard(rig, "아기 계획");
                rig.Call("OnApplicationPause", true);
                ((FakeClock)rig.Get<IClock>("_clock")).UtcNow += TimeSpan.FromHours(8);
                rig.Call("OnApplicationPause", false);

                Assert.That(CardTitle(rig), Is.Not.EqualTo("아기 계획"));
            }
        }

        // 둘째부터는 글이 달라요. 식구가 넷이 되면 "집이 좁아졌어요"를 한 번 띄워요 (게시판 70·3-3-7).
        [Test]
        public void SecondChildCrowdsTheHome()
        {
            using (TownRig rig = MarriedRig(33, child: true))
            {
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                Assert.That(finance.Family.RollBirth(33, new FakeRandom(0.0, 0.0)), Is.True);
                rig.Call("Update"); // 게임처럼 다음 프레임에 떠요
                Assert.That(CardText(rig), Does.Contain("둘째가 찾아왔어요"));
                finance.AcceptBirth("바다");
                Assert.That(finance.Family.HomeDue, Is.True);
                rig.Call("CloseWorkCard");
                rig.Call("Update"); // 게임처럼 다음 프레임에 떠요
                Assert.That(CardTitle(rig), Is.EqualTo("집이 좁아졌어요"));
                ClickCard(rig, "지금 집에 살기");
                Assert.That(finance.Family.HomeDue, Is.False);
            }
        }

        [TestCase(2, 1, true)]
        [TestCase(9, 15, true)]
        [TestCase(9, 17, false)]
        public void HolidaysAreSeollalAndChuseok(int month, int day, bool holiday) =>
            Assert.That(PrototypeGameController.IsHolidayDate(month, day), Is.EqualTo(holiday));

        // 아이가 있으면 "둘이 살래요"가 없고 쉬기 덤도 늘지 않아요 (게시판 3-3-5).
        [Test]
        public void TwoOnlyNeedsNoChildren()
        {
            using (TownRig rig = MarriedRig(33, child: true))
            {
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                finance.ApplyRestBonus();
                int rest = rig.Session.RecoveryBonusPercent;
                finance.Family.Choose(BabyPlan.TwoOnly);
                finance.ApplyRestBonus();
                Assert.That(rig.Session.RecoveryBonusPercent, Is.EqualTo(rest));
                rig.Call("OpenFamilyMenu");
                ClickCard(rig, "아기 계획");
                Assert.That(CardButtons(rig), Has.No.Member("둘이 살래요"));
            }
        }

        // 대학에서 시작한 위기는 입사한 뒤 칸 끝에 결판나고, 상대 이름은 입사해도 그대로예요 (게시판 3-3-2).
        [Test]
        public void UniversityCrisisSettlesAfterHiring()
        {
            JobPlay jobs = JobPlay.Graduated("female");
            var love = (FamilyEventDirector)typeof(UniversitySession)
                .GetField("_family", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jobs.Univ);
            love.Restore(true, 0);
            jobs.ReachSeason(Career.Office);
            Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
            using (TownRig rig = TownRig.WithPlay(jobs))
            {
                Partner partner = rig.Get<Partner>("_partner");
                partner.Meet("지우", rig.Session.SlotsDone);
                partner.StartCrisis(rig.Session.SlotsDone - 1); // 앞 칸에 시작한 위기예요
                rig.Call("ShowJoin");
                rig.Call("StartWork");
                rig.Call("OnMovePicked", HomeStage.Parents);
                rig.Call("OpenFamilyMenu");
                Assert.That(CardText(rig), Does.Contain("지우"));
                rig.Call("CloseWorkCard");
                rig.Call("RollFamilyAtSlotEnd");
                FamilyLedger family = rig.Get<FinanceSession>("_finance").Family;
                Assert.That((family.Relation, family.Breakups), Is.EqualTo((Relation.Single, 1)));
                Assert.That(partner.CrisisSlot, Is.LessThan(0));
            }
        }

        // 연애 카드를 띄운 채 백그라운드로 가도 꺼 둔 시간은 흘러요 (E-08).
        [Test]
        public void LoveCardDoesNotEatOfflineTime()
        {
            using (TownRig rig = DatingRig(30))
            {
                rig.Get<WorkSession>("_work").Events.Clear();
                SetSlotsDone(rig, rig.Session.SlotsDone / 4 * 4 + 1); // 첫째 칸 끝
                rig.Set("_familyRandom", new ConstantRandom(0.99));
                rig.Call("RollFamilyAtSlotEnd");
                rig.Call("ShowFamilyCards");
                Assert.That(CardTitle(rig), Is.EqualTo("데이트"));
                int slots = rig.Session.SlotsDone;
                BackgroundFor(rig, (long)(rig.Loop.DaysInSlot * 2 * GameCalendar.DaySeconds * 1000f));
                Assert.That(rig.Session.SlotsDone, Is.GreaterThan(slots));
            }
        }

        // 잠깐 다녀와도 "헤어졌어요" 카드는 남고, [확인]해야 지워져요.
        [Test]
        public void BreakupCardSurvivesAShortBackground()
        {
            using (TownRig rig = DatingRig(30))
            {
                rig.Set("_loveNote", FamilyNote.BrokeUp);
                rig.Call("ShowFamilyCardIfDue");
                BackgroundFor(rig, 1000);
                rig.Call("Update");
                Assert.That(CardTitle(rig), Is.EqualTo("이별"));
                ClickCard(rig, "확인");
                Assert.That(rig.Get<FamilyNote>("_loveNote"), Is.EqualTo(FamilyNote.None));
            }
        }

        private static FamilyEventDirector LoveOf(UniversitySession university) => (FamilyEventDirector)
            typeof(UniversitySession).GetField("_family", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(university);

        // 은퇴하는 해의 마지막 칸 위기는 결산에서 결판나요. 다음 칸이 없어요. 결과는 노후 카드에 붙어요 (게시판 3-3-2).
        [TestCase(CrisisAnswer.Tried, Relation.Dating, "다시 가까워졌어요")]
        [TestCase(CrisisAnswer.LetBe, Relation.Single, "헤어졌어요")]
        public void RetirementSettlesTheCrisis(CrisisAnswer answer, Relation after, string news)
        {
            WorkPlay play = WorkPlay.Begin();
            play.Work.Events.Clear();
            play.Year();
            var finance = new FinanceSession(play.School, new ConstantRandom(0.5));
            finance.Family.TakeOver(true, 0);
            using (TownRig rig = TownRig.AtYearEnd(play, finance))
            {
                play.Work.ReserveRetirement();
                Partner partner = rig.Get<Partner>("_partner");
                partner.Meet("지우");
                partner.StartCrisis(rig.Session.SlotsDone);
                partner.Answer = answer;
                rig.Set("_loveRandom", new ConstantRandom(0.0));
                rig.Call("OnYearEndConfirmed");
                Assert.That(play.Work.IsRetired, Is.True);
                Assert.That((finance.Family.Relation, partner.CrisisSlot), Is.EqualTo((after, -1)));
                rig.Call("ShowOldAge");
                Assert.That(CardText(rig), Does.Contain(news));
            }
        }

        // 사직한 뒤 취준 해 끝에 은퇴해도 같아요.
        [Test]
        public void RetiringAfterAPrepYearSettlesTheCrisis()
        {
            JobPlay jobs = EndingFlowTests.Hired(out WorkSession work, 58);
            PrepSlots(jobs);
            work.RequestResign();
            work.Settle();
            jobs.Job.Rejoin(work.TotalYears);
            jobs.Job.ChooseCareer(Career.Office);
            PrepSlots(jobs);
            using (TownRig rig = EndingFlowTests.Rig(jobs, work))
            {
                rig.Get<FinanceSession>("_finance").Family.TakeOver(true, 0);
                Partner partner = rig.Get<Partner>("_partner");
                partner.Meet("지우");
                partner.StartCrisis(rig.Session.SlotsDone);
                rig.Call("NextSlot");
                // 아직 못 본 위기 카드가 은퇴 화면보다 먼저예요 (93차 결정 682).
                Assert.That((CardTitle(rig), work.IsRetired), Is.EqualTo(("요즘 서운해 보여요", false)));
                ClickCard(rig, "그대로 두기");
                rig.Call("NextSlot");
                Assert.That(work.IsRetired, Is.True);
                Assert.That(partner.CrisisSlot, Is.LessThan(0));
                Assert.That(rig.Get<FinanceSession>("_finance").Family.Relation, Is.EqualTo(Relation.Single));
            }
        }

        // 한 해 기간을 시작하면 남은 위기를 바로 결판내요. "다음 칸"이 한 해 뒤가 되지 않게요 (게시판 3-3-2).
        [Test]
        public void LeaveYearSettlesTheCrisis()
        {
            using (TownRig rig = TownRig.Build())
            {
                EnterUniversity(rig, "female");
                var university = rig.Get<UniversitySession>("_university");
                LoveOf(university).Restore(true, 0);
                Partner partner = rig.Get<Partner>("_partner");
                partner.Meet("지우");
                partner.StartCrisis(rig.Session.SlotsDone);
                rig.Call("OnLeaveTaken", LeaveKind.PartTimeYear);
                Assert.That(partner.CrisisSlot, Is.LessThan(0));
                Assert.That(university.Dating, Is.False, "답이 없었어요");
            }
        }

        // 구경 화면에는 앞 판의 날짜가 남지 않아요.
        [Test]
        public void TourShowsNoDate()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Map.SetDate("3월 1일 · 시험");
                rig.Call("StartTour");
                Assert.That(rig.Map.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text),
                    Has.No.Member("3월 1일 · 시험"));
            }
        }

        // 조기 종료한 인생은 위기와 데이트를 더 건드리지 않아요.
        [Test]
        public void EndedLifeLeavesLoveAlone()
        {
            using (TownRig rig = DatingRig(30))
            {
                Partner partner = rig.Get<Partner>("_partner");
                partner.Meet("지우");
                partner.Keep();
                partner.StartCrisis(rig.Session.SlotsDone - 1);
                rig.Session.EndByDebt();
                rig.Set("_familyRandom", new ConstantRandom(0.99));
                rig.Call("RollFamilyAtSlotEnd");
                FamilyLedger family = rig.Get<FinanceSession>("_finance").Family;
                Assert.That((family.Relation, family.Breakups), Is.EqualTo((Relation.Dating, 0)));
                partner.EndCrisis();
                SetSlotsDone(rig, rig.Session.SlotsDone / 4 * 4 + 1);
                rig.Call("RollFamilyAtSlotEnd");
                Assert.That(partner.DateDue, Is.False);
                partner.Meet("지우", 1, "카페", 5);
                rig.Call("RollFamilyAtSlotEnd");
                Assert.That(partner.MeetMental, Is.EqualTo(5));
                Assert.That(rig.Get<Queue<string>>("_familyFloats"), Is.Empty);
            }
        }

        // 답 없는 만남은 다음 칸 끝이면 사귀는 걸로 정하고 한 줄로 알려요. 나중에 [괜찮아요]로 지우지 못해요 (E-08).
        [Test]
        public void UnansweredMeetSettlesAtTheNextSlot()
        {
            using (TownRig rig = AgedRig(30))
            {
                Meet(rig);
                Partner partner = rig.Get<Partner>("_partner");
                rig.Call("CloseWorkCard");
                SetSlotsDone(rig, rig.Session.SlotsDone + 1);
                rig.Set("_familyRandom", new ConstantRandom(0.99));
                rig.Call("RollFamilyAtSlotEnd");
                Assert.That(partner.MeetMental, Is.EqualTo(-1));
                Assert.That(partner.Name, Is.Not.Empty);
                Assert.That(rig.Get<Queue<string>>("_familyFloats"), Has.Some.Contains("사귀고 있어요"));
            }
        }

        // [돈] 메뉴를 못 여는 때(전세, 생활비 대출 없는 취준 해)에는 "집이 좁아졌어요"를 미뤄요 (게시판 3-3-7).
        [Test]
        public void CrowdedHomeWaitsForTheHouseTab()
        {
            using (TownRig rig = MarriedRig(33, child: true))
            {
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                rig.Session.AddMoney(300_000_000);
                Assert.That(finance.MoveHome(HomeStage.Jeonse), Is.True);
                typeof(FamilyLedger).GetProperty(nameof(FamilyLedger.HomeDue)).SetValue(finance.Family, true);
                WorkSession work = rig.Get<WorkSession>("_work");
                var resigned = typeof(WorkSession).GetProperty(nameof(WorkSession.Resigned));
                resigned.SetValue(work, true);
                Assert.That((bool)rig.Call("ShowFamilyCardIfDue"), Is.False);
                resigned.SetValue(work, false);
                Assert.That((bool)rig.Call("ShowFamilyCardIfDue"), Is.True);
                Assert.That(CardTitle(rig), Is.EqualTo("집이 좁아졌어요"));
            }
        }

        // 해의 마지막 칸에는 접어도 진행할 시간이 없어요. 위기 카드를 그대로 두고 답을 기다려요 (게시판 3-3-2).
        [Test]
        public void LastSlotCrisisCardStaysThroughBackground()
        {
            using (TownRig rig = LastSlotCrisisRig())
            {
                BackgroundFor(rig, 1000);
                rig.Call("Update");
                Assert.That(CardTitle(rig), Is.EqualTo("요즘 서운해 보여요"));
                Assert.That(YearEndShown(rig), Is.False);
            }
        }

        // 앱을 죽였다 켜도 마지막 칸의 위기 카드가 결산보다 먼저예요.
        [Test]
        public void LastSlotCrisisCardComesFirstAfterRelaunch()
        {
            using (TownRig rig = LastSlotCrisisRig())
            {
                var clock = new FakeClock { Today = TownRig.DefaultDay, UtcNow = TownRig.DefaultDay.AddMinutes(10) };
                using (TownRig again = TownRig.Build(rig.Files, clock))
                {
                    Assert.That(CardTitle(again), Is.EqualTo("요즘 서운해 보여요"));
                    Assert.That(YearEndShown(again), Is.False);
                }
            }
        }

        // 연애 중인 직장인의 해 마지막 칸이 끝나며 위기 카드가 떴어요.
        private static TownRig LastSlotCrisisRig()
        {
            TownRig rig = DatingRig(30);
            ReachLastSlot(rig);
            rig.Set("_familyRandom", new ConstantRandom(0.0)); // 이별이 뽑혀요
            rig.PassDaysUntil(() => rig.Loop.Slot == null);
            Assert.That(CardTitle(rig), Is.EqualTo("요즘 서운해 보여요"));
            return rig;
        }

        private static void Meet(TownRig rig)
        {
            rig.Set("_familyRandom", new FakeRandom(0.0, 0.9)); // 만남, 사외
            rig.Call("RollFamilyAtSlotEnd");
            rig.Call("ShowFamilyCards");
        }

        private static void SetSlotsDone(TownRig rig, int slots) =>
            typeof(SchoolLifeSession).GetProperty(nameof(SchoolLifeSession.SlotsDone)).SetValue(rig.Session, slots);

        // 결혼 뒤 새 칸에 모두 값이 있는 판이에요 (옛 저장 시험).
        private static TownRig WeddedRig()
        {
            TownRig rig = MarriedRig(34, child: true);
            FamilyLedger family = rig.Get<FinanceSession>("_finance").Family;
            family.Choose(BabyPlan.Later);
            typeof(FamilyLedger).GetProperty(nameof(FamilyLedger.PlanDue)).SetValue(family, true);
            typeof(FamilyLedger).GetProperty(nameof(FamilyLedger.HomeDue)).SetValue(family, true);
            return rig;
        }

        private static TownRig PartnerRig()
        {
            TownRig rig = MarriedRig(30);
            rig.Get<Partner>("_partner").Preference = "female";
            rig.Call("RefreshTown"); // 이름이 정해져요
            Partner partner = rig.Get<Partner>("_partner");
            typeof(Partner).GetProperty(nameof(Partner.BrokeSlot)).SetValue(partner, 1); // 헤어진 칸에도 값이 있어요
            return rig;
        }
    }
}
