using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Save;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEngine.UI;
using static NthLife.UI.Tests.EndingFlowTests;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 인생 정산·앨범·다음 인생 카드가 게임 흐름에 이어졌는지 봐요 (구현계획_엔딩대물림 Task 8, 결정 21·25·442·443·509·510).
    /// </summary>
    public sealed class NextLifeFlowTests
    {
        private const string NextTitle = "다음 인생";
        private const long FireMoney = 600_000_000L;

        private static float s_now = 3e6f; // 카드마다 앞으로만 가는 시계 (입력 잠금 0.4초를 풀어요)

        [Test]
        public void FinalShowsEndingAndStones()
        {
            JobPlay jobs = Hired(out WorkSession work);
            jobs.School.AddMoney(FireMoney);
            PinWealthTier(jobs.School, LegacyRules.PoorStartTier); // 가장 낮은 집에서 시작해서 환생석이 두 배예요
            using (TownRig rig = Rig(jobs, work))
            {
                rig.Call("NextSlot");
                int before = Account(rig).rebirth_stones;
                Click(rig, "여기서 끝내기");
                Assert.That(FinalTexts(rig), Does.Contain("다음 인생").And.Contain("앨범 보기"));
                int stones = LegacyRules.FirstBadge * LegacyRules.PoorStartFactor;
                Assert.That(FinalTexts(rig), Does.Contain("파이어족").And.Contain($"환생석 +{stones}"));
                AccountData account = rig.Reload().Data.account;
                Assert.That(account.badges, Is.EqualTo(new[] { "Fire" }));
                Assert.That(account.rebirth_stones - before, Is.EqualTo(stones));
                Assert.That(account.legacy.pending, Is.True);
                Assert.That(account.closet.coins, Is.GreaterThan(0), "엔딩 코인");
                AssertFireEntry(account.life_album.Single(), work.RankName);
            }
        }

        // 시험 판은 형편 4로 시작해요. 두 배 규칙을 보려고 시작 형편만 바꿔요 (세션은 형편을 시작 때만 정해서 저장 칸 값이에요).
        private static void PinWealthTier(SchoolLifeSession school, int tier)
        {
            typeof(SchoolLifeSession).GetProperty(nameof(SchoolLifeSession.WealthTier)).SetValue(school, tier);
            Assert.That(school.WealthTier, Is.EqualTo(tier));
        }

        private static void AssertFireEntry(AlbumEntry entry, string rank)
        {
            Assert.That(entry.ending, Is.EqualTo("Fire"));
            Assert.That(ChildNames.All, Has.Member(entry.name), "이름이 없던 인생은 정산 때 지어요 (결정 509)");
            Assert.That(entry.rank, Is.EqualTo(rank));
        }

        [Test]
        public void ReopenAfterSettleShowsNextLife()
        {
            JobPlay jobs = Hired(out WorkSession work);
            jobs.School.AddMoney(FireMoney);
            using (TownRig rig = Rig(jobs, work))
            {
                rig.Call("NextSlot");
                Click(rig, "여기서 끝내기");
                string settled = Snapshot(rig.Reload().Data);
                rig.Call("ShowFinal");
                Assert.That(Snapshot(rig.Reload().Data), Is.EqualTo(settled), "한 번만 정산해요");
                using (TownRig again = TownRig.Build(rig.Files))
                {
                    Assert.That(Title(again), Is.EqualTo(NextTitle));
                    Assert.That(again.Get<StartView>("_start").gameObject.activeSelf, Is.False);
                    Assert.That(Snapshot(again.Reload().Data), Is.EqualTo(settled));
                }
            }
        }

        [Test]
        public void BornUsesHeirAndTier()
        {
            MemorySaveStore files = SeedParent();
            using (TownRig rig = TownRig.Build(files))
            {
                ChooseSecondChild(rig);
                int stones = Account(rig).rebirth_stones;
                AssertStillPending(files, stones);
                Pick(rig);
                AssertBornAsSecondChild(rig);
                var rival = new RivalSaveData { name = "바다", gender = "female", score = 41, seen = 1 };
                rig.Set("_rival", Rival.From(rival));
                rig.Call("SaveLife");
                SaveData saved = rig.Reload().Data;
                Assert.That(saved.account.legacy.pending, Is.False);
                Assert.That(saved.account.rebirth_stones, Is.EqualTo(stones - 30), "형편 20 + 재능 10");
                Assert.That(saved.life.name, Is.EqualTo("하늘"));
                LifeSaveAssert.AreSame(rival, saved.life.rival);
                using (TownRig resumed = TownRig.Resumed(files))
                {
                    Assert.That(resumed.Get<string>("_name"), Is.EqualTo("하늘"), "이어 해도 이름이 남아요");
                    LifeSaveAssert.AreSame(rival, resumed.Get<Rival>("_rival").ToSave());
                }
            }
        }

        // 환생석 100개와 자녀 둘을 남긴 2단계 유산이에요.
        internal static MemorySaveStore SeedParent()
        {
            var files = new MemorySaveStore();
            Seed(files, account =>
            {
                account.rebirth_stones = 100;
                account.life_album.Add(new AlbumEntry());
                account.legacy = new LegacyData { pending = true, tier = 2, children = Children() };
            });
            return files;
        }

        private static void AssertBornAsSecondChild(TownRig rig)
        {
            Assert.That(rig.Session.WealthTier, Is.EqualTo(3));
            Assert.That(rig.Session.Gender, Is.EqualTo("female"));
            Assert.That(rig.Session.Gauges.Get(GaugeType.Language),
                Is.GreaterThanOrEqualTo(TestData.Rules().start_ability + LegacyRules.TalentBonus));
        }

        // 둘째 자녀, 한 단계 위 집, 언어 재능을 골라 태어나요.
        internal static void ChooseSecondChild(TownRig rig)
        {
            Press(rig, "누구로");
            Press(rig, "집");
            Press(rig, "재능 카드");
            Press(rig, "언어");
            Press(rig, "돌아가기");
            Assert.That(Message(rig), Does.Contain("드는 값 30개"));
            Press(rig, "태어나기");
            Assert.That(Title(rig), Is.EqualTo("하늘 태어남"), "결정 487");
            Press(rig, "확인");
            Assert.That(rig.Get<WorkCardPopup>("_workCard").gameObject.activeSelf, Is.False);
        }

        // 다음 인생 학교 고르기의 [돌아가기]는 고른 것을 그대로 둔 [다음 인생] 카드예요 (결정 523). 첫 판에는 없어요.
        [Test]
        public void BackFromSchoolPickKeepsPicks()
        {
            using (TownRig rig = TownRig.Build(SeedParent()))
            {
                ChooseSecondChild(rig);
                PressBack(rig);
                Assert.That(rig.Get<AdmissionView>("_admission").gameObject.activeSelf, Is.False);
                Assert.That(Title(rig), Is.EqualTo(NextTitle));
                Assert.That(Message(rig), Does.Contain("드는 값 30개"));
                Press(rig, "태어나기");
                Press(rig, "확인");
                Pick(rig);
                AssertBornAsSecondChild(rig);
            }
        }

        [Test]
        public void FirstLifeSchoolPickGoesBackToTheName() // 게시판 18: 첫 판에도 [돌아가기]가 있어요
        {
            using (TownRig rig = TownRig.Build())
            {
                rig.Call("StartLife", "male");
                Assert.That(AdmissionButtons(rig), Has.Member("돌아가기"));
            }
        }

        private static string[] AdmissionButtons(TownRig rig) => rig.Get<AdmissionView>("_admission")
            .GetComponentsInChildren<ClayButton>().Select(b => b.GetComponentInChildren<TMP_Text>().text).ToArray();

        private static void PressBack(TownRig rig)
        {
            rig.Set("_locked", false);
            ClayButton back = rig.Get<AdmissionView>("_admission").GetComponentsInChildren<ClayButton>()
                .SingleOrDefault(b => b.GetComponentInChildren<TMP_Text>().text == "돌아가기");
            Assert.That(back, Is.Not.Null, "[돌아가기] 버튼이 없어요");
            back.GetComponentInChildren<Button>().onClick.Invoke();
        }

        [Test]
        public void FirstPlayStillRandomTier()
        {
            using (TownRig rig = TownRig.Build())
            {
                Assert.That(rig.Get<StartView>("_start").gameObject.activeSelf, Is.True);
                rig.Set("_random", new FakeRandom());
                rig.Call("StartLife", "male");
                Pick(rig);
                Assert.That(rig.Session.WealthTier, Is.EqualTo(0), "굴린 대로예요");
                Assert.That(rig.Get<string>("_name"), Is.Empty);
                Assert.That(Account(rig).life_album, Is.Empty);
            }
        }

        [Test]
        public void CenturyGrantsAch17()
        {
            JobPlay jobs = CeoAt99(out WorkSession work);
            using (TownRig rig = Rig(jobs, work))
            {
                work.ReserveRetirement();
                SettleYear(rig, jobs);
                Assert.That(Achievements(rig), Has.Member(AchievementTable.Centenarian));
                AssertNewsOnFinal(rig, AchievementTable.Centenarian);
                Assert.That(rig.Reload().Data.account.life_album.Single().age, Is.EqualTo(100));
            }
        }

        [Test]
        public void SevenBadgesGrantAch14()
        {
            var files = new MemorySaveStore();
            // 새 직업의 정점은 "엔딩 수집가"에 안 들어가요 (결정 656): 원래 일곱 가지만 있으면 받아요.
            Seed(files, account => account.badges.AddRange(AchievementJudge.CollectorEndings
                .Where(name => name != nameof(EndingKind.EarlyEnd))));
            using (TownRig rig = TownRig.Build(files))
            {
                rig.Set("_random", new FakeRandom());
                rig.Call("StartLife", "male");
                Pick(rig);
                Assert.That(Achievements(rig), Has.No.Member(AchievementTable.EndingCollector));
                JobFlowTests.EndEarly(rig);
                rig.Call("ShowFinal");
                Assert.That(Achievements(rig), Has.Member(AchievementTable.EndingCollector));
                AssertNewsOnFinal(rig, AchievementTable.EndingCollector);
                Assert.That(rig.Reload().Data.account.badges.Count, Is.EqualTo(7));
            }
        }

        // 은퇴 뒤의 두 번째 0은 조기 종료가 아니에요: 뱃지는 남고 행복한 노후·조기 종료 뱃지는 없어요 (결정 158·238).
        [Test]
        public void SecondZeroAfterRetireIsNotEarlyEnd()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                while (jobs.School.Age < 100)
                {
                    jobs.School.AddLeaveYear();
                }

                Ledger(rig).Record(new[] { EndingKind.Fire });
                for (var zero = 0; zero < 2; zero++)
                {
                    jobs.School.Gauges.Set(GaugeType.Stamina, 0);
                    jobs.School.CheckRetiredZeros();
                }

                rig.Refill();
                Assert.That(jobs.School.ZeroLimitReached, Is.True);
                rig.Call("ShowFinal");
                Assert.That(jobs.School.IsEarlyEnded, Is.False);
                Assert.That(rig.Reload().Data.account.badges, Is.EqualTo(new[] { "Fire" }));
            }
        }

        // 노후에 돈이 없으면 [5년 보내기]가 첫 칸 앞에서 멈춰 결과 카드 없이 대출 카드예요. [여기서 끝내기]는 조기 종료 팝업 없이
        // 마무리 화면이고, 조기 종료라 환생석 두 배는 없어요 (결정 533·535).
        [Test]
        public void DeclineLoanEndsLifeAsEarlyEnd()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.AddMoney(-jobs.School.Money);
                Click(rig, "5년 보내기");
                Assert.That(Title(rig), Is.EqualTo("생활비가 모자라요"));
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "대출 받기", "여기서 끝내기" }));
                Click(rig, "여기서 끝내기");
                Assert.That(jobs.School.EndedByDebt, Is.True);
                Assert.That(rig.Get<FinalView>("_final").gameObject.activeSelf, Is.True, "팝업 없이 마무리 화면");
                Assert.That(FinalTexts(rig), Does.Contain("생활비를 못 내서 인생이 끝나요").And.Contain("조기 종료"));
                Assert.That(FinalTexts(rig), Does.Not.Contain("배)"));
                Assert.That(rig.Reload().Data.account.badges, Does.Contain(nameof(EndingKind.EarlyEnd)));
                Assert.That(rig.Reload().Data.life.in_progress, Is.False);
            }
        }

        // [대출 받기]면 빌린 돈으로 남은 해를 이어 보내고 결과 카드를 보여 줘요 (결정 534·535).
        [Test]
        public void AcceptLoanContinuesBundle()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.AddMoney(-jobs.School.Money);
                int age = jobs.School.Age;
                Click(rig, "5년 보내기");
                Click(rig, "대출 받기");
                Assert.That(rig.Get<FinanceSession>("_finance").LivingLoan.IsOpen, Is.True);
                Assert.That(Title(rig), Does.StartWith($"{age}세 → "));
                Assert.That(jobs.School.Age, Is.GreaterThan(age));
            }
        }

        // 대출 카드가 뜬 채 끄고 다시 켜면 노후 카드로 돌아와 새 묶음을 보내요 (L11).
        [Test]
        public void ReloadWithLoanCardReturnsToOldAge()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.AddMoney(-jobs.School.Money);
                Click(rig, "5년 보내기");
                Assert.That(Title(rig), Is.EqualTo("생활비가 모자라요"));
                rig.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(Title(resumed), Is.EqualTo("노후"));
                    Click(resumed, "5년 보내기");
                    Assert.That(Title(resumed), Is.EqualTo("생활비가 모자라요"));
                }
            }
        }

        // 판을 버려도 앨범이 있으면 다음 인생 카드가 돌아와요. 쓴 환생석은 돌려주지 않아요 (결정 510).
        [Test]
        public void AbandonWithAlbumReturnsToNextLife()
        {
            var files = new MemorySaveStore();
            Seed(files, account =>
            {
                account.rebirth_stones = 50;
                account.life_album.Add(new AlbumEntry());
                account.legacy = new LegacyData { pending = true, tier = 1 };
            });
            using (TownRig rig = TownRig.Build(files))
            {
                Press(rig, "집");
                Press(rig, "태어나기");
                Assert.That(Title(rig), Is.EqualTo(UiText.NameCardTitle), "자녀가 아니면 이름을 골라요 (게시판 18)");
                Pick(rig);
                int stones = Account(rig).rebirth_stones;
                rig.Call("AbandonLife");
                Assert.That(Title(rig), Is.EqualTo(NextTitle));
                AccountData account = rig.Reload().Data.account;
                Assert.That(account.legacy.pending, Is.True);
                Assert.That(account.legacy.tier, Is.EqualTo(1));
                Assert.That(account.rebirth_stones, Is.EqualTo(stones));
            }
        }

        [Test]
        public void AlbumShowsNewestFirstInPages()
        {
            var files = new MemorySaveStore();
            Seed(files, account =>
            {
                for (var i = 1; i <= EndingPresenter.AlbumPageSize + 1; i++)
                {
                    account.life_album.Add(new AlbumEntry { name = $"인생{i}", age = 60 });
                }
            });
            using (TownRig rig = TownRig.Build(files))
            {
                rig.Call("ShowAlbum", 0);
                Assert.That(Message(rig), Does.Contain($"인생{EndingPresenter.AlbumPageSize + 1}"));
                Assert.That(Message(rig), Does.Not.Contain("인생1"));
                Press(rig, "더 예전");
                Assert.That(Message(rig), Does.Contain("인생1"));
                Press(rig, "닫기");
                Assert.That(rig.Get<WorkCardPopup>("_workCard").gameObject.activeSelf, Is.False);
            }
        }

        // [다음 인생] 카드에서 앨범을 보고 닫아도 고른 자녀·집·재능이 그대로예요 (결정 511).
        [Test]
        public void AlbumFromNextLifeKeepsChoices()
        {
            using (TownRig rig = TownRig.Build(SeedParent()))
            {
                Press(rig, "누구로");
                Press(rig, "집");
                Press(rig, "재능 카드");
                Press(rig, "언어");
                Press(rig, "돌아가기");
                (string, string, string) chosen = Card(rig);
                Press(rig, "앨범 보기");
                Assert.That(Title(rig), Is.EqualTo("인생 앨범"));
                Press(rig, "닫기");
                Assert.That(Card(rig), Is.EqualTo(chosen));
            }
        }

        // 버린 판에서 못 띄운 코인·업적 소식은 다음 인생의 마을에 뜨지 않아요 (게시판 30).
        [Test]
        public void DroppedLifeTakesItsNewsAway()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Get<List<string>>("_achievementNews").Add("취업 · 코인 +10");
                rig.Call("AbandonLife");
                Assert.That(rig.Get<List<string>>("_achievementNews"), Is.Empty);
            }
        }

        [Test]
        public void NextLifeCardWithoutAlbumHasNoButton()
        {
            var next = new NextLife(new LegacyData { pending = true }, 0);
            WorkCardData card = EndingPresenter.NextLifeCard(
                next, 0, "female", () => { }, () => { }, () => { }, () => { });
            Assert.That(card.Buttons.Select(b => b.Label), Has.No.Member("앨범 보기"));
        }

        // 정산에서 받은 업적은 마무리 화면에 보이고 다음 인생의 마을로 넘어가지 않아요 (결정 521).
        private static void AssertNewsOnFinal(TownRig rig, string id)
        {
            Assert.That(FinalTexts(rig), Does.Contain(UiText.AchievementFloat(AchievementTable.Find(id))));
            Assert.That(rig.Get<List<string>>("_achievementNews"), Is.Empty);
            Assert.That(rig.Get<string>("_attendanceNews"), Is.Empty);
        }

        private static (string, string, string) Card(TownRig rig) =>
            (Title(rig), Message(rig), string.Join("|", Buttons(rig)));

        private static List<HeirData> Children() => new List<HeirData>
        {
            new HeirData { name = "다솜", sex = "male" }, new HeirData { name = "하늘", sex = "female" },
        };

        private static AccountData Account(TownRig rig) => rig.Saves.Data.account;

        private static string Snapshot(SaveData data) => string.Join("|", data.account.rebirth_stones,
            data.account.closet.coins, data.account.life_album.Count, string.Join(",", data.account.badges),
            data.account.legacy.pending, data.life.in_progress);

        private static void Seed(MemorySaveStore files, Action<AccountData> setUp)
        {
            GameSaveStore saves = TownRig.NewSaves(files, true);
            setUp(saves.Data.account);
            Assert.That(saves.Commit(), Is.True);
        }

        // [태어나기]와 학교 고르기 사이에 꺼도 유산과 환생석이 남아요.
        private static void AssertStillPending(MemorySaveStore files, int stones)
        {
            using (TownRig again = TownRig.Build(files))
            {
                Assert.That(Title(again), Is.EqualTo(NextTitle));
                AccountData account = again.Reload().Data.account;
                Assert.That(account.legacy.pending, Is.True);
                Assert.That(account.rebirth_stones, Is.EqualTo(stones));
            }
        }

        private static void Pick(TownRig rig)
        {
            rig.Set("_locked", false);
            rig.Call("OnSchoolPicked", TestData.GeneralHigh);
        }

        // 그 글자로 시작하는 버튼을 눌러요.
        private static void Press(TownRig rig, string prefix)
        {
            var popup = rig.Get<WorkCardPopup>("_workCard");
            popup.Clock = () => s_now += 10f;
            rig.Set("_locked", false);
            ClayButton button = popup.GetComponentsInChildren<ClayButton>()
                .FirstOrDefault(b => b.GetComponentInChildren<TMP_Text>().text.StartsWith(prefix));
            Assert.That(button, Is.Not.Null, $"[{prefix}] 버튼이 없어요: {Title(rig)}");
            button.GetComponentInChildren<Button>().onClick.Invoke();
        }
    }
}
