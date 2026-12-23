using System.Linq;
using System.Reflection;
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
    /// 고객 게시판 카드와 메뉴 (CB-04): 축하 화면(16), 분류 그림(42), 결산 큰 줄(53), 돈 메뉴(57), 옷장 확인(66),
    /// 구경에서 마무리로(83-4).
    /// </summary>
    public sealed class GuideCardsTests
    {
        private static string Texts(Component view) =>
            string.Join("\n", view.GetComponentsInChildren<TMP_Text>().Select(text => text.text));

        private static ClayButton Named(TownRig rig, Component view, string label)
        {
            rig.Set("_locked", false);
            return view.GetComponentsInChildren<ClayButton>()
                .FirstOrDefault(b => b.GetComponentInChildren<TMP_Text>().text == label);
        }

        private static void Press(TownRig rig, Component view, string label)
        {
            ClayButton button = Named(rig, view, label);
            Assert.That(button, Is.Not.Null, $"[{label}] 버튼이 없어요");
            button.GetComponent<Button>().onClick.Invoke();
        }

        private static float Bottom(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return corners[0].y;
        }

        [Test]
        public void CategoryTilesArePictures()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var view = rig.Get<ResultView>("_result");
                view.Show();
                view.Bind(new ResultScreenData { Title = "공부", CategoryKey = "study" });
                Image picture = view.GetComponentsInChildren<Image>().FirstOrDefault(i => i.name == "분류 그림");
                Assert.That(picture, Is.Not.Null);
                Assert.That(picture.sprite, Is.Not.Null);
                Assert.That(Texts(view).Split('\n'), Has.None.EqualTo("공"));
                Sprite[] all = new[] { "study", "play", "arts", "rest", "hospital" }
                    .Select(PixelIcons.Category).ToArray();
                Assert.That(all.Distinct().Count(), Is.EqualTo(all.Length));
            }
        }

        // 선택 화면의 빈자리에 지금 장소가 작게 보여요. 아침이라 걸어 나가는 중이어도 거리가 아니에요 (게시판 42).
        [Test]
        public void ChoiceShowsThePlaceIAmAt()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                string room = rig.Map.CurrentScene;
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                rig.Loop.Begin();
                Assert.That((rig.Loop.Place, rig.Map.CurrentScene), Is.EqualTo((Place.Academy, "street")));
                rig.Loop.Slot.Affordable.Clear();
                rig.Call("ShowWaitingSlot");
                Image scene = rig.Get<ChoiceView>("_choice").GetComponentsInChildren<Image>()
                    .FirstOrDefault(image => image.name == "작은 장면");
                Assert.That(scene, Is.Not.Null);
                SkyPhase sky = TimeOfDay.PhaseOf(rig.Loop.ClockMinutes);
                Assert.That(scene.sprite, Is.EqualTo(PixelScenes.Find(room, sky).back), room);
            }
        }

        // 해를 넘긴 뒤의 선택 화면은 앞 해 마지막 밤·겨울이 아니라 새 칸의 낮·봄 그림이에요 (게시판 42).
        [Test]
        public void ChoiceAfterTheYearShowsTheNewMorning()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                StayHomeUntilTheYearEnds(rig);
                Sprite lastNight = PixelScenes.Find("home", SkyPhase.Night, Season.Winter).back;
                Assert.That(rig.Map.PlacePicture, Is.EqualTo(lastNight), "앞 해의 마지막 밤이에요");
                rig.Loop.Begin();
                rig.Loop.Slot.Affordable.Clear();
                rig.Call("ShowWaitingSlot");
                Image scene = rig.Get<ChoiceView>("_choice").GetComponentsInChildren<Image>()
                    .First(image => image.name == "작은 장면");
                Sprite morning = PixelScenes.Find("home", SkyPhase.Day, Season.Spring).back;
                Assert.That(morning, Is.Not.EqualTo(lastNight), "창문이 있는 장면이에요");
                Assert.That(scene.sprite, Is.EqualTo(morning));
                Assert.That(rig.Map.Sky, Is.EqualTo(SkyPhase.Day), "뒤의 마을도 같은 때예요");
            }
        }

        // 집에서 해의 마지막 칸 밤까지 보내요. 첫 칸은 고르는 칸이라 결과 화면이 떠요.
        private static void StayHomeUntilTheYearEnds(TownRig rig)
        {
            rig.Call("TapPlace", Place.Home);
            rig.PassDaysUntil(() => rig.Loop.Slot == null);
            rig.Call("OnResultConfirmed");
            for (int i = 1; i < GameCalendar.SlotsPerYear; i++)
            {
                rig.Refill();
                rig.WaitForNextSlot();
                rig.StepMap();
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
            }

            rig.Frame(0f);
        }

        [Test]
        public void JoiningShowsTheCharacterAndConfetti()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var enroll = rig.Get<EnrollResultView>("_enrollResult");
                var data = new EnrollResultScreenData { Title = "한빛대", Dress = rig.Map.DressLikeMe };
                enroll.Show();
                enroll.Bind(data);
                enroll.Bind(data); // 다시 그려도 하나예요
                Assert.That(enroll.GetComponentsInChildren<CharacterRig>().Count(), Is.EqualTo(1));
                Assert.That(enroll.GetComponentsInChildren<Image>().Count(i => i.name == "꽃가루"), Is.GreaterThan(5));
                Assert.That(Named(rig, enroll, "다음"), Is.Not.Null);
                var hire = rig.Get<HireView>("_hire");
                hire.Show();
                hire.Bind(new HireScreenData { Dress = rig.Map.DressLikeMe });
                Assert.That(hire.GetComponentsInChildren<CharacterRig>().Count(), Is.EqualTo(1));
                var graduation = rig.Get<GraduationView>("_graduation");
                graduation.Show();
                graduation.Bind(new GraduationScreenData { Dress = rig.Map.DressLikeMe });
                Assert.That(graduation.GetComponentsInChildren<CharacterRig>().Count(), Is.EqualTo(1));
            }
        }

        [Test]
        public void YearEndShowsThreeBigLinesAndTheRestOnRequest()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            YearEndScreenData data = play.Presenter().YearEnd(p => { }, () => { });
            Assert.That(data.Highlights.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(data.Highlights[1], Does.StartWith("성과급"));
            Assert.That(data.Highlights[2], Does.Contain("월급"));
            Assert.That(data.Note, Does.Contain("60"), "성과급 기준을 적어요");
            using (TownRig rig = TownRig.AtAcademy())
            {
                var view = rig.Get<YearEndView>("_yearEnd");
                view.Show();
                view.Bind(data);
                Assert.That(Texts(view), Does.Contain(data.Highlights[2]).And.Not.Contain("직장 학습"));
                Press(rig, view, "자세히");
                Assert.That(Texts(view), Does.Contain("직장 학습"));
                view.Bind(data); // 상환 비율을 골라도 펼친 채예요
                Assert.That(Texts(view), Does.Contain("직장 학습"));
                Press(rig, view, "간단히");
                Assert.That(Texts(view), Does.Not.Contain("직장 학습"));
            }
        }

        [Test]
        public void CloseStaysAtTheSameSpotOnEveryMoneyTab()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(10_000_000);
            play.Work.Events.Clear();
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.Call("AttachFinance", new FinanceSession(play.School, new FakeRandom(0.5, 0.0, 0.5)));
                var menu = rig.Get<MoneyMenuView>("_moneyMenu");
                var spots = new System.Collections.Generic.List<float>();
                foreach (MoneyTab tab in new[] { MoneyTab.House, MoneyTab.Saving, MoneyTab.Stock, MoneyTab.Lottery })
                {
                    rig.Call("OpenMoneyMenu", tab);
                    Canvas.ForceUpdateCanvases();
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)menu.transform);
                    spots.Add(Bottom((RectTransform)Named(rig, menu, "닫기").transform));
                }

                Assert.That(spots.Max() - spots.Min(), Is.LessThan(1f), string.Join(",", spots));
            }
        }

        [Test]
        public void SavingAsksBeforeJoiningAndAShortGraphSaysWhen()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(10_000_000);
            play.Work.Events.Clear();
            var finance = new FinanceSession(play.School, new FakeRandom(0.5, 0.0, 0.5));
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.Call("AttachFinance", finance);
                rig.Call("OpenMoneyMenu", MoneyTab.Stock);
                Assert.That(Texts(rig.Get<MoneyMenuView>("_moneyMenu")), Does.Contain("다음 달부터 나와요"));
                rig.Call("OpenMoneyMenu", MoneyTab.Saving);
                rig.Call("OnMoneyJoin", 100_000);
                Assert.That(finance.Saving.Joined, Is.False, "확인하기 전이에요");
                var card = rig.Get<WorkCardPopup>("_workCard");
                float now = 1000000f; // 화면이 묶인 실제 시각보다 뒤예요
                card.Clock = () => now += 10f;
                Press(rig, card, "가입하기");
                Assert.That(finance.Saving.Joined, Is.True);
                Assert.That(card.gameObject.activeSelf, Is.False);
            }
        }

        [Test]
        public void ClosetAsksOnceMoreAndCheersAfterBuying()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var view = rig.Get<ClosetView>("_closetView");
                var closet = new Closet(new ClosetData { coins = 100 });
                view.Open(closet, new Appearance(), "male", "high", null);
                view.Select("shop_mint_hoodie");
                Tap(view);
                Assert.That(closet.Owns("shop_mint_hoodie"), Is.False);
                Assert.That(Named(rig, view, "80코인으로 살까요?"), Is.Not.Null);
                Tap(view);
                Assert.That(closet.Equipped, Is.EqualTo("shop_mint_hoodie"), "산 옷을 바로 입어요");
                Assert.That(closet.Coins, Is.EqualTo(20));
                Assert.That(Texts(view), Does.Contain(UiText.ClosetCheer));
            }
        }

        // 화면 버튼은 실행 중에만 이어져서 아래 큰 버튼의 동작을 바로 불러요.
        private static void Tap(ClosetView view) =>
            typeof(ClosetView).GetMethod("Act", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);

        [Test]
        public void TourUsesTheUniformAndReturnsToTheFinalScreen()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Call("StartTour");
                FieldInfo worn = typeof(TownMap).GetField("_closet", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(worn.GetValue(rig.Map), Is.Null, "구경 중에는 고교 교복이에요");
                Assert.That(Texts(rig.Grade), Does.Contain("마무리로"));
                rig.Call("OnGradeAction");
                Assert.That(rig.Get<FinalView>("_final").gameObject.activeSelf, Is.True);
                Assert.That(worn.GetValue(rig.Map), Is.Not.Null);
            }
        }

        // 지금 단계에 안 보이는 옷을 샀을 때는 "잘 어울려요"라고 하지 않아요 (게시판 66).
        [Test]
        public void BoughtOutfitThatDoesNotFitIsNotWorn()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var view = rig.Get<ClosetView>("_closetView");
                var closet = new Closet(new ClosetData { coins = 1000 });
                view.Open(closet, new Appearance(), "male", "elementary", null);
                view.Select("shop_doctor");
                Tap(view);
                Tap(view);
                Assert.That(closet.Owns("shop_doctor"), Is.True);
                Assert.That(Texts(view), Does.Not.Contain(UiText.ClosetCheer));
            }
        }

        // 졸업·취업 코인은 받은 기록이 판과 함께 저장돼서, 껐다 켜도 또 받지 않아요 (게시판 30).
        [TestCase(CoinMoment.Graduation)]
        [TestCase(CoinMoment.Hired)]
        public void MomentCoinsAreSavedWithTheLife(CoinMoment moment)
        {
            JobPlay jobs = JobPlay.Graduated("female");
            jobs.ReachSeason(Career.Office);
            Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
            using (TownRig rig = TownRig.WithPlay(jobs))
            {
                rig.Call("ShowJoin");
                rig.Call(moment == CoinMoment.Hired ? "StartWork" : "ShowGraduation");
                var saved = rig.Reload().Data;
                Assert.That(saved.account.closet.coins, Is.GreaterThanOrEqualTo(LifeCoins.MomentBonus));
                Assert.That(saved.life.life_coins.moments & (int)moment, Is.Not.Zero);
            }
        }

        // [첫 출근하기] 뒤 첫 칸은 회사("더 일하기")예요 (게시판 55).
        [Test]
        public void FirstSlotAfterHiringIsAtWork()
        {
            JobPlay jobs = JobPlay.Graduated("female");
            jobs.ReachSeason(Career.Office);
            Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
            using (TownRig rig = TownRig.WithPlay(jobs))
            {
                rig.Refill();
                rig.Call("ShowJoin");
                rig.Call("StartWork");
                Assert.That(rig.Loop.Place, Is.EqualTo(Place.Work));
            }
        }

        // 개발자가 마감을 해내면 "첫 배포"예요. 실패는 아니에요 (게시판 55).
        [TestCase(true, true)]
        [TestCase(false, false)]
        public void FirstDeadlineSuccessIsTheFirstDeploy(bool success, bool granted)
        {
            WorkPlay play = WorkPlay.Begin(Career.Developer);
            play.Work.Events.Clear();
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.Call("OnDeadlineSnack", success, LateSnack.None, null);
                Assert.That(rig.Saves.Data.account.achievements.Contains(AchievementTable.FirstDeploy),
                    Is.EqualTo(granted));
            }
        }

        // 꺼 둔 진행이 멈출 수 있는 직장 화면에는 모두 이름이 있어요 (게시판 79).
        [Test]
        public void EveryWorkStopHasAName()
        {
            foreach (WorkStep step in System.Enum.GetValues(typeof(WorkStep)))
            {
                Assert.That(UiText.StageName(step).Length > 0, Is.EqualTo(step != WorkStep.None), step.ToString());
            }
        }

        // 다른 화면의 내 캐릭터도 마을과 같은 계절 옷이에요 (게시판 16·31).
        [Test]
        public void CharacterOnOtherScreensWearsTheSeason()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                FieldInfo mine = typeof(TownMap).GetField("_rig", BindingFlags.Instance | BindingFlags.NonPublic);
                var me = (CharacterRig)mine.GetValue(rig.Map);
                var hire = rig.Get<HireView>("_hire");
                hire.Show();
                foreach (Season season in new[] { Season.Summer, Season.Spring })
                {
                    rig.Map.SetSeason(season);
                    hire.Bind(new HireScreenData { Dress = rig.Map.DressLikeMe });
                    CharacterRig shown = hire.GetComponentInChildren<CharacterRig>();
                    Assert.That((shown.Look.Top, shown.Look.Sleeve, shown.Look.Outer),
                        Is.EqualTo((me.Look.Top, me.Look.Sleeve, me.Look.Outer)), season.ToString());
                }
            }
        }

        [Test]
        public void GuideCardTextsAreInTheFont()
        {
            var assets = UnityEditor.AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            string texts = UiText.MoneyEntryWord + UiText.ClosetCheer + "자세히 간단히 다음 그래프는 다음 달부터 나와요 다달이 넣을까요? 가입하기 돌아가기"
                + "코인으로 살까요? 새 옷이에요! 잘 어울려요 마무리로 번 돈 넘으면 받아요 리팩토링 한 칸이면 −30"
                + "섞어 내기 · 나머지만 대출 해마다 연봉에서 갚아요 이번 인생에서 불릴 이름이에요 다달이 원씩 넣을까요 "
                + "개발자로 첫 마감이나 앱 출시를 해냄 선택 결과 엔딩 노후 계획 승진 시험 트랙 선택 서버 증설 이직 제안 "
                + "연말 결산 진로 고르기 회사 지원 입사 등록금 휴학 정하기에서 멈췄어요 가게를 넓혔어요 문을 닫았어요 접으면 은퇴해요 업무함 정리 수능 준비 대학 졸업 휴직했어요 체력 건강 멘탈 +−0123456789";
            Assert.That(texts.Where(c => !assets.BodyFont.HasCharacter(c, true, true)), Is.Empty);
        }
    }
}
