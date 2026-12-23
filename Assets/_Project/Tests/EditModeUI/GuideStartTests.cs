using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 고객 게시판 처음 시작·등록금·코인·업적 (CB-04): 이름과 학교 확인(18), 섞어 내기(21), 코인 받는 때(30), 진행 값(34).
    /// </summary>
    public sealed class GuideStartTests
    {
        private static float s_now = 1000000f; // 카드가 묶인 실제 시각보다 뒤예요

        private static void Press(Component screen, TownRig rig, string name)
        {
            rig.Set("_locked", false);
            Button button = screen.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == name
                || b.GetComponentsInChildren<TMP_Text>().Any(text => text.text.StartsWith(name)));
            Assert.That(button, Is.Not.Null, $"[{name}] 버튼이 없어요");
            button.onClick.Invoke();
        }

        private static WorkCardPopup Card(TownRig rig)
        {
            var card = rig.Get<WorkCardPopup>("_workCard");
            card.Clock = () => s_now += 10f;
            return card;
        }

        private static string Title(TownRig rig) =>
            Card(rig).GetComponentsInChildren<TMP_Text>().First().text;

        // 카드의 첫 버튼(이름 후보)의 글자예요.
        private static string[] Buttons(TownRig rig) => Card(rig).GetComponentsInChildren<ClayButton>()
            .Select(b => b.GetComponentInChildren<TMP_Text>().text).ToArray();

        // 시작 화면의 [남자 아이]예요. 화면 버튼은 실행 중에만 이어져서 컨트롤러를 바로 불러요.
        private static void PressGender(TownRig rig) => rig.Call("OnGenderChosen", "male");

        [Test]
        public void GenderThenNameThenSchoolCheckStartsTheLife()
        {
            using (TownRig rig = TownRig.Build())
            {
                PressGender(rig);
                Assert.That(Title(rig), Is.EqualTo(UiText.NameCardTitle));
                string name = Buttons(rig)[0];
                Press(Card(rig), rig, name);
                var admission = rig.Get<AdmissionView>("_admission");
                Assert.That(admission.gameObject.activeSelf, Is.True);
                Press(admission, rig, "일반고");
                Assert.That(Title(rig), Does.Contain("갈까요"));
                Assert.That(rig.Session.SlotsDone, Is.EqualTo(0));
                Assert.That(rig.Grade.gameObject.activeSelf, Is.False, "아직 확정 전이에요");
                Press(Card(rig), rig, "이 학교로");
                Assert.That(rig.Get<string>("_name"), Is.EqualTo(name));
                Assert.That(Card(rig).gameObject.activeSelf, Is.False);
            }
        }

        // 연애 상대 성별은 이름 카드에서 함께 골라요. 바꿔도 이름 후보는 그대로예요 (게시판 69, 결정 630).
        [Test]
        public void PartnerGenderIsChosenWithTheName()
        {
            using (TownRig rig = TownRig.Build())
            {
                PressGender(rig);
                string[] names = Buttons(rig).Take(3).ToArray();
                Press(Card(rig), rig, "연애 상대: 여자");
                Assert.That(Buttons(rig).Take(3), Is.EqualTo(names));
                Assert.That(Buttons(rig), Does.Contain("연애 상대: 남자"));
                Press(Card(rig), rig, names[0]);
                Press(rig.Get<AdmissionView>("_admission"), rig, "일반고");
                Press(Card(rig), rig, "이 학교로");
                Assert.That(rig.Get<Partner>("_partner").Preference, Is.EqualTo("male"));
            }
        }

        [Test]
        public void GoingBackKeepsTheSameHouse()
        {
            using (TownRig rig = TownRig.Build())
            {
                PressGender(rig);
                Press(Card(rig), rig, Buttons(rig)[0]);
                int tier = rig.Get<int>("_pendingTier");
                var admission = rig.Get<AdmissionView>("_admission");
                for (int i = 0; i < 6; i++)
                {
                    Press(admission, rig, "돌아가기");
                    Assert.That(Title(rig), Is.EqualTo(UiText.NameCardTitle));
                    Press(Card(rig), rig, "돌아가기");
                    Assert.That(rig.Get<StartView>("_start").gameObject.activeSelf, Is.True);
                    PressGender(rig);
                    Press(Card(rig), rig, Buttons(rig)[0]);
                    Assert.That(rig.Get<int>("_pendingTier"), Is.EqualTo(tier), "집안 형편은 다시 안 뽑아요");
                }
            }
        }

        [Test]
        public void RerollOffersOtherNames()
        {
            using (TownRig rig = TownRig.Build())
            {
                PressGender(rig);
                string[] first = Buttons(rig).Take(3).ToArray();
                Press(Card(rig), rig, "다시 뽑기");
                Assert.That(Buttons(rig).Take(3), Is.Not.EqualTo(first));
            }
        }

        [Test]
        public void NewWordsAreExplainedOnce()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                AccountData account = rig.Saves.Data.account;
                rig.Session.Tendency.Restore(5, 0);
                rig.Map.Bubble(string.Empty);
                rig.Frame(0f);
                Assert.That(rig.Map.BubbleText, Is.EqualTo(UiText.TendencyWord));
                Assert.That(account.seen_words, Is.Not.EqualTo(0));
                rig.Map.Bubble(string.Empty);
                rig.Frame(0f);
                Assert.That(rig.Map.BubbleText, Is.Not.EqualTo(UiText.TendencyWord), "한 번만 풀어 줘요");
            }
        }

        // 옛 세이브의 직장인에게는 학생 때의 말(올해 선택·성향)을 새로 풀어 주지 않아요 (게시판 18).
        [Test]
        public void WorkersAreNotTaughtStudentWords()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Work.Events.Clear();
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.Refill();
                rig.Session.Tendency.Restore(5, 0);
                rig.Saves.Data.account.seen_words = 0;
                for (int i = 0; i < 3; i++)
                {
                    rig.Map.Bubble(string.Empty);
                    rig.Frame(0f);
                    Assert.That(new[] { UiText.ChoiceWord, UiText.TendencyWord }, Does.Not.Contain(rig.Map.BubbleText));
                }
            }
        }

        [Test]
        public void OldSaveFieldsDefaultToNotYet()
        {
            Assert.That(JsonUtility.FromJson<AccountData>("{}").seen_words, Is.EqualTo(0));
            LifeCoinsSaveData old = JsonUtility.FromJson<LifeCoinsSaveData>("{\"paid_years\":3}");
            var coins = new LifeCoins(old.paid_years, old.ending_paid, old.moments, old.paid_level);
            Assert.That(coins.ForYears(3), Is.EqualTo(0));
            Assert.That(coins.ForMoment(CoinMoment.Graduation), Is.EqualTo(10));
        }

        [Test]
        public void CoinMomentsPayOnceAndSurviveSaving()
        {
            var coins = new LifeCoins();
            Assert.That(coins.ForMoment(CoinMoment.Graduation), Is.EqualTo(10));
            Assert.That(coins.ForMoment(CoinMoment.Graduation), Is.EqualTo(0));
            Assert.That(coins.ForMoment(CoinMoment.Hired), Is.EqualTo(10));
            Assert.That(coins.ForMoment(CoinMoment.Married), Is.EqualTo(20));
            Assert.That(coins.ForPromotion(2), Is.EqualTo(10));
            Assert.That(coins.ForPromotion(2), Is.EqualTo(0));
            LifeCoinsSaveData data = coins.ToSave();
            var again = new LifeCoins(data.paid_years, data.ending_paid, data.moments, data.paid_level);
            Assert.That(again.ForMoment(CoinMoment.Married), Is.EqualTo(0));
            Assert.That(again.ForPromotion(2), Is.EqualTo(0));
            Assert.That(again.ForPromotion(3), Is.EqualTo(10));
        }

        // 승진 코인은 받은 기록과 같은 저장에 담겨요: 그사이 업적이 계정만 저장해도 코인만 남지 않아요 (게시판 30).
        [Test]
        public void PromotionCoinIsSavedWithItsRecord()
        {
            JobPlay jobs = EndingFlowTests.Hired(out WorkSession work, firstYears: 1);
            JobFlowTests.PrepSlots(jobs);
            work.RecordExam(100, new FakeRandom(0.99));
            work.ClearInbox();
            using (TownRig rig = TownRig.WithPlay(jobs, work))
            {
                rig.Call("ShowYearEnd");
                SaveData data = rig.Saves.Data;
                int before = data.account.closet.coins;
                bool coinOnly = false;
                rig.Files.WriteFilter = (name, text) =>
                {
                    coinOnly |= data.account.closet.coins > before && data.life.life_coins.paid_level == 0;
                    return text;
                };
                rig.Call("OnYearEndConfirmed");
                Assert.That(work.Level, Is.EqualTo(2), "승진했어요");
                Assert.That(data.account.closet.coins, Is.GreaterThanOrEqualTo(before + LifeCoins.MomentBonus));
                Assert.That(data.life.life_coins.paid_level, Is.EqualTo(2));
                Assert.That(coinOnly, Is.False);
            }
        }

        // 취업 코인은 첫 출근과 같은 저장에 담겨요: 첫 출근만 저장된 채 꺼지면 코인을 영영 못 받아요 (게시판 30).
        [Test]
        public void HiringCoinIsSavedWithTheFirstDay()
        {
            using (TownRig rig = HiredRig())
            {
                SaveData data = rig.Saves.Data;
                bool workOnly = false;
                rig.Files.WriteFilter = (name, text) =>
                {
                    bool paid = (data.life.life_coins.moments & (int)CoinMoment.Hired) != 0;
                    workOnly |= data.life.career.attached && !paid;
                    return text;
                };
                rig.Call("StartWork");
                Assert.That(data.life.career.attached, Is.True);
                Assert.That(workOnly, Is.False);
                Card(rig).Hide(); // 이사 카드를 닫으면 머리 위에 글자가 떠요
                Assert.That(FloatsOf(rig), Has.Some.Contains("취업 · 코인 +10"));
            }
        }

        // 첫 출근의 첫 저장에서 꺼져도 회사에서 첫 칸을 시작하고 코인은 한 번이에요 (게시판 30·55).
        [Test]
        public void ResumingFromTheFirstHiringSaveStartsAtWork()
        {
            using (TownRig rig = HiredRig())
            {
                KeepFirstHiringSave(rig);
                rig.Call("StartWork");
                int coins = rig.Get<Closet>("_closet").Coins;
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(resumed.Loop.Slot, Is.Not.Null);
                    Assert.That(resumed.Loop.Place, Is.EqualTo(Place.Work));
                    Assert.That(resumed.Saves.Data.account.closet.coins, Is.EqualTo(coins));
                    Assert.That(resumed.Get<LifeCoins>("_coins").ForMoment(CoinMoment.Hired), Is.EqualTo(0));
                }
            }
        }

        // 직장이 담긴 첫 저장 뒤의 저장은 버려요 (그 저장 바로 뒤에 꺼진 것과 같아요).
        private static void KeepFirstHiringSave(TownRig rig)
        {
            var first = new Dictionary<string, string>();
            rig.Files.WriteFilter = (name, text) =>
            {
                if (rig.Saves.Data.life.career.attached && !first.ContainsKey(name))
                {
                    first[name] = text;
                }

                return first.TryGetValue(name, out string kept) ? kept : text;
            };
        }

        // 합격해서 입사 화면을 보고 있는 판이에요. 취준 해의 코인은 해 끝에 이미 받았어요.
        private static TownRig HiredRig()
        {
            JobPlay jobs = JobPlay.Graduated("female");
            jobs.ReachSeason(Career.Office);
            Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
            TownRig rig = TownRig.WithPlay(jobs);
            rig.Refill();
            rig.Call("RefreshTown");
            rig.Call("ShowJoin");
            return rig;
        }

        // 머리 위에 차례로 뜨는 글자를 모두 모아요.
        private static List<string> FloatsOf(TownRig rig)
        {
            var shown = new List<string>();
            for (int i = 0; i < 8; i++)
            {
                rig.Frame(0f);
                shown.Add(rig.Map.FloatText);
                rig.Map.Step(TownMap.FloatSeconds);
            }

            return shown;
        }

        [Test]
        public void GraduationPaysCoinsOnce()
        {
            using (TownRig rig = TownRig.WithPlay(JobPlay.Graduated("female")))
            {
                Closet closet = rig.Get<Closet>("_closet");
                int before = closet.Coins;
                rig.Call("ShowGraduation");
                rig.Call("ShowGraduation");
                Assert.That(closet.Coins, Is.EqualTo(before + 10));
            }
        }

        [Test]
        public void MixedButtonIsOfferedOnlyWithSomeCash()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            using (TownRig rig = TownRig.Build())
            {
                var view = rig.Get<TermBillView>("_termBill");
                string mixed = null;
                var data = new TermBillScreenData
                {
                    CashLabel = "현금으로 내기", LoanLabel = "등록금 대출로 내기", MixLabel = "섞어 내기",
                    Mix = living => mixed = "mix", LoanNote = "이자", CashOk = false,
                };
                view.Bind(data);
                Press(view, rig, "섞어 내기");
                Assert.That(mixed, Is.EqualTo("mix"));
                data.CashOk = true;
                data.MixLabel = string.Empty;
                view.Bind(data);
                ClayButton[] buttons = view.GetComponentsInChildren<ClayButton>();
                Assert.That(buttons[1].GetComponentInChildren<TMP_Text>().text, Is.EqualTo("현금으로 내기"),
                    "넉넉하면 현금이 주요 버튼이에요");
                Assert.That(buttons[2].GetComponentInChildren<TMP_Text>().text, Is.EqualTo("등록금 대출로 내기"));
            }
        }

        [Test]
        public void ClosetSaysHowCoinsAreEarnedAndDropsTheCheckMark()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var view = rig.Get<ClosetView>("_closetView");
                view.Open(new Closet(new ClosetData()), new Appearance(), "female", "high", null);
                var wardrobe = rig.Get<UiAssets>("_assets").Parts.Wardrobe;
                OutfitData dear = wardrobe.Shop.First(o => !Wardrobe.IsPaid(o));
                view.Select(dear.id);
                Assert.That(view.GetComponentsInChildren<TMP_Text>().Select(t => t.text),
                    Has.Some.Contain(UiText.CoinWays));
                Assert.That(view.GetComponentsInChildren<Image>(false).Where(i => i.name == "아이콘"), Is.Empty);
            }
        }

        [Test]
        public void GuideStartTextsAreInTheFont()
        {
            var assets = UnityEditor.AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            string texts = UiText.NameCardTitle + UiText.ChoiceWord + UiText.TendencyWord + UiText.CoinWord
                + UiText.StoneWord + UiText.CoinWays + "섞어 내기 현금 대출 다시 뽑기 이 학교로 갈게요 다시 고를게요 갈까요 "
                + "대출은 연 1.7% 이자 · 취업한 뒤 월급에서 갚아요 졸업 취업 승진 결혼 코인 0/50";
            Assert.That(texts.Where(c => !assets.BodyFont.HasCharacter(c, true, true)), Is.Empty);
        }
    }
}
