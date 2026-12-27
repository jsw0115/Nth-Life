using System.Linq;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;
using UnityEngine;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 직장 사건 카드·글자예요: 강제 야근, 야식, 마감, 장애, 워라밸 카드와 칼퇴 안내
    /// (구현계획_직장말풍선 Task 4, 결정 341·351). 문구는 모두 초안이에요.
    /// </summary>
    public sealed class PresenterWorkEventTests
    {
        private static readonly System.Action s_none = () => { };

        [Test]
        public void OvertimeCardHasAcceptAndDecline()
        {
            WorkCardData card = WorkEventPresenter.Overtime(s_none, s_none);
            Assert.That(card.Title, Is.EqualTo("야근 요청!"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "받기", "거절" }));
            Assert.That(card.Message, Does.Contain("실적 +3 · 멘탈 −8"));
            Assert.That(card.Message, Does.Contain("상사 호감 −5 · 워라밸 +2"));
            Assert.That(card.Footer, Is.Empty, "놓쳤을 때의 대답은 없앴어요 (D-06)");
        }

        // 업무함에서 늦게 연 카드: 이로운 값만 절반이고 [나중에]가 있어요 (E-02).
        [Test]
        public void LateCardsShowHalvedGains()
        {
            WorkCardData overtime = WorkEventPresenter.Overtime(s_none, s_none, s_none);
            Assert.That(overtime.Message, Does.Contain("실적 +1 · 멘탈 −8 · 상사 호감 +1"));
            Assert.That(overtime.Message, Does.Contain("늦어서 보상은 절반이에요"));
            Assert.That(overtime.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "받기", "거절", "나중에" }));
            WorkCardData deadline = WorkEventPresenter.Deadline(s_none, s_none, s_none);
            Assert.That(deadline.Message, Does.Contain("성공: 실적 +4"));
            Assert.That(deadline.Message, Does.Contain("실패해도 벌점은 없어요").And.Not.Contain("평판 −3"), "결정 747");
            Assert.That(WorkEventPresenter.Outage(s_none, s_none).Message, Does.Contain("실적 +1 · 평판 +1"));
            Assert.That(WorkEventPresenter.Resignation("김하늘", true, 1000, s_none, s_none, s_none).Message,
                Does.Contain("평판 +1"));
        }

        [Test]
        public void OvertimeButtonsCallBack()
        {
            string log = string.Empty;
            WorkCardData card = WorkEventPresenter.Overtime(() => log += "A", () => log += "D");
            card.Buttons[0].Click();
            card.Buttons[1].Click();
            Assert.That(log, Is.EqualTo("AD"));
            Assert.That(card.Buttons.All(b => b.Enabled), Is.True);
        }

        [Test]
        public void SnackCardListsThreeSnacksWithEffects()
        {
            LateSnack picked = LateSnack.None;
            WorkCardData card = WorkEventPresenter.Snacks("야식 고르기", snack => picked = snack);
            Assert.That(card.Title, Is.EqualTo("야식 고르기"));
            Assert.That(card.Buttons.Count, Is.EqualTo(3));
            Assert.That(card.Buttons[0].Label, Is.EqualTo("치킨 · 멘탈 +5"));
            Assert.That(card.Buttons[1].Label, Is.EqualTo("피자 · 체력 +5"));
            Assert.That(card.Buttons[2].Label, Is.EqualTo("컵라면 · 멘탈 +2 · 체력 +2 · 건강 −2"));
            card.Buttons[2].Click();
            Assert.That(picked, Is.EqualTo(LateSnack.CupRamen));
            card.Buttons[0].Click();
            Assert.That(picked, Is.EqualTo(LateSnack.Chicken));
            card.Buttons[1].Click();
            Assert.That(picked, Is.EqualTo(LateSnack.Pizza));
            Assert.That(card.Footer, Is.Empty);
        }

        [Test]
        public void DeadlineCardStartsOrSkips()
        {
            string log = string.Empty;
            WorkCardData card = WorkEventPresenter.Deadline(() => log += "S", () => log += "K");
            Assert.That(card.Title, Is.EqualTo("마감 임박!"));
            Assert.That(card.Message, Does.Contain("20번"));
            Assert.That(card.Message, Does.Contain("실적 +8 · 500,000원 · 상사 호감 +3"));
            Assert.That(card.Message, Does.Contain("실적 −5 · 평판 −3"));
            Assert.That(card.Buttons.Count, Is.EqualTo(2));
            card.Buttons[0].Click();
            card.Buttons[1].Click();
            Assert.That(log, Is.EqualTo("SK"));
        }

        [Test]
        public void OutageCardHandles()
        {
            bool handled = false;
            WorkCardData card = WorkEventPresenter.Outage(() => handled = true);
            Assert.That(card.Buttons[0].Label, Is.EqualTo("바로 고치기"));
            Assert.That(card.Title, Is.EqualTo("서버 장애!"));
            Assert.That(card.Message, Does.Contain("실적 +3 · 평판 +2"));
            Assert.That(card.Message, Does.Not.Contain("놓치면"), "놓쳐도 벌점이 없어요 (결정 580)");
            Assert.That(card.Buttons.Count, Is.EqualTo(1));
            card.Buttons[0].Click();
            Assert.That(handled, Is.True);
        }

        // 게시판 47: 택시비는 받는 돈이고, 장애는 원인까지 찾을 수 있어요.
        [Test]
        public void TaxiFareReadsAsIncomeAndOutageCanDig()
        {
            Assert.That(WorkEventPresenter.Overtime(s_none, s_none).Message,
                Does.Contain($"\n택시비 +{UiText.Won(WorkRules.TaxiFare)} 받음\n"), "택시비는 자기 줄이에요");
            string log = string.Empty;
            WorkCardData card = WorkEventPresenter.Outage(() => log += "A", null, () => log += "D");
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "바로 고치기", "원인까지 찾기" }));
            Assert.That(card.Message, Does.Contain("\n원인까지 찾기: 보상은 같고\n멘탈 −3 · 기술 부채 −5"));
            card.Buttons.ForEach(b => b.Click());
            Assert.That(log, Is.EqualTo("AD"));
        }

        // 게시판 47·3-2-4: 상사는 회사+직급으로 늘 같고, 카드에 시킨 사람·상황·지금 호감이 붙어요.
        [Test]
        public void EventCardsTellWhoAskedWhat()
        {
            WorkPlay play = WorkPlay.Begin();
            string name = BossPresenter.Name(play.Work);
            Assert.That(name, Is.EqualTo(BossPresenter.Name(WorkPlay.Begin().Work)).And.EndsWith("님"));
            Assert.That(BossPresenter.Face(play.Work), Is.SameAs(BossPresenter.Face(play.Work)).And.Not.Null);
            WorkCardData card = Dressed(play.Work, WorkEventKind.ForcedOvertime);
            Assert.That(card.Message, Does.StartWith($"{name}이 시켰어요\n\""));
            Assert.That(card.Message, Does.Contain($"지금 상사 호감 {play.Work.BossFavor}"));
            Assert.That(card.Face, Is.Not.Null);
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "받기", "거절" }));
            var seen = new System.Collections.Generic.List<string>();
            for (var i = 0; i < 5; i++)
            {
                seen.Add(BossPresenter.Situation(play.Work, WorkEventKind.ForcedOvertime));
                play.Work.Turn(WorkEventKind.ForcedOvertime);
            }

            Assert.That(seen.Distinct().Count(), Is.EqualTo(5));
            Assert.That(BossPresenter.Remark(play.Work), Does.StartWith(name + ": \""));
        }

        // 게시판 75: 직급마다 글과 고르기가 달라요. 보상 줄은 같아요.
        [Test]
        public void SeniorRanksGetOtherChoices()
        {
            WorkPlay manager = WorkPlay.AtLevel(4);
            WorkCardData card = Dressed(manager.Work, WorkEventKind.ForcedOvertime);
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "직접 챙기기", "돌려보내기" }));
            Assert.That(card.Message, Does.Contain("직접 챙기기: 실적 +3").And.Contain("돌려보내기: 상사 호감"));
            Assert.That(card.Message, Does.Contain("팀에서 올라온 일이에요"));
            Assert.That(BossPresenter.Name(WorkPlay.AtLevel(5).Work), Does.EndWith(" 대표님"), "이사의 상사");
            EndingFlowTests.Ceo(out WorkSession ceo);
            card = Dressed(ceo, WorkEventKind.ForcedOvertime);
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "참석하기", "미루기" }));
            Assert.That(card.Message, Does.Contain($"지금 이사회 신뢰 {ceo.BossFavor}").And.Not.Contain("상사 호감"));
            Assert.That(card.Face, Is.Null);
            Assert.That(BossPresenter.Name(ceo), Is.EqualTo("이사회"));
        }

        // 게시판 75의 표: 고르기 이름이 직급 묶음과 사건 종류마다 맞고, 안내 줄의 이름도 같이 바뀌어요.
        [TestCase(WorkEventKind.ForcedOvertime, "받기 거절", "직접 챙기기 돌려보내기", "참석하기 미루기")]
        [TestCase(WorkEventKind.DeadlineOvertime, "도전하기 넘기기", "직접 검토하기 넘기기", "계약 챙기기 넘기기")]
        [TestCase(WorkEventKind.ServerOutage, "바로 고치기", "바로 수습하기", "비상 지휘하기")]
        public void ChoicesAreNamedByRankForEveryKind(WorkEventKind kind, params string[] byRank)
        {
            EndingFlowTests.Ceo(out WorkSession ceo);
            WorkSession[] ranks = { WorkPlay.Begin().Work, WorkPlay.AtLevel(4).Work, ceo };
            for (var i = 0; i < ranks.Length; i++)
            {
                WorkCardData card = Dressed(ranks[i], kind);
                Assert.That(string.Join(" ", card.Buttons.Select(b => b.Label)), Is.EqualTo(byRank[i]));
                Assert.That(card.Message, Does.Contain(BossPresenter.Situation(ranks[i], kind)));
                if (kind != WorkEventKind.DeadlineOvertime)
                {
                    Assert.That(card.Message, Does.Contain(card.Buttons[0].Label + ": 실적"));
                }
            }
        }

        // 상사는 회사와 직급으로 정해져서 이직하거나 상사의 직급이 바뀌면 다른 사람이에요 (게시판 47).
        [Test]
        public void TransferAndPromotionBringAnotherBoss()
        {
            WorkPlay play = WorkPlay.Tenured(3);
            Texture2D rookie = BossPresenter.Face(play.Work);
            Assert.That(BossPresenter.Face(WorkPlay.AtLevelTwo().Work), Is.Not.SameAs(rookie), "승진");
            string company = play.Work.CompanyName;
            play.MoveToBrightLabs();
            Assert.That(play.Work.CompanyName, Is.Not.EqualTo(company));
            Assert.That(BossPresenter.Face(play.Work), Is.Not.SameAs(rookie), "이직");
        }

        // 대표는 회사마다 한 사람이라 팀장 때와 본부장 때의 대표가 같아요.
        [Test]
        public void EveryCompanyHasOnePresident()
        {
            WorkPlay play = WorkPlay.AtLevel(3, Career.Developer);
            play.Work.ChooseTrack(WorkTrack.Management);
            play.ClimbTo(4);
            string name = BossPresenter.Name(play.Work);
            Texture2D face = BossPresenter.Face(play.Work);
            Assert.That(name, Does.EndWith(" 대표님"));
            play.ClimbTo(5);
            Assert.That(BossPresenter.Name(play.Work), Is.EqualTo(name));
            Assert.That(BossPresenter.Face(play.Work), Is.SameAs(face));
        }

        // 승진한 날 후배에게 하는 말은 상사가 하던 한마디예요 ("~래요"는 시킨 일의 상황 글이라 후배에게 하는 말이 아니에요).
        [Test]
        public void WordsToTheJuniorAreTheBossRemarks()
        {
            WorkSession work = WorkPlay.Begin().Work;
            for (var i = 0; i < 5; i++)
            {
                Assert.That(BossPresenter.Remark(work), Does.EndWith($"\"{BossPresenter.OldWords(work)}\""));
                work.Turn(WorkEventKind.ServerOutage);
            }
        }

        // E-04: 동료에게 갚을 부탁은 이직하거나 정년퇴직하면 사라져요.
        [Test]
        public void TransferAndRetirementDropTheFavor()
        {
            WorkPlay moved = OwingFavor(WorkPlay.Tenured(3));
            moved.MoveToBrightLabs();
            Assert.That(moved.Work.Inbox.Count, Is.EqualTo(0));
            WorkPlay retired = OwingFavor(WorkPlay.Retiring(3));
            Assert.That(retired.Work.Settle().Retired, Is.True);
            Assert.That(retired.Work.Inbox.Count, Is.EqualTo(0));
        }

        private static WorkPlay OwingFavor(WorkPlay play)
        {
            play.Work.Miss(new WorkEvent(WorkEventKind.ServerOutage, 5));
            Assert.That(play.Work.AskColleague(play.Work.Inbox.Items.Last()), Is.True);
            return play;
        }

        private static WorkCardData Dressed(WorkSession work, WorkEventKind kind)
        {
            WorkCardData card = kind == WorkEventKind.ForcedOvertime ? WorkEventPresenter.Overtime(s_none, s_none)
                : kind == WorkEventKind.DeadlineOvertime ? WorkEventPresenter.Deadline(s_none, s_none)
                : WorkEventPresenter.Outage(s_none);
            BossPresenter.Dress(card, work, kind);
            return card;
        }

        [Test]
        public void LifePointsCardWithNoPointsDisablesEverything()
        {
            WorkPlay play = WorkPlay.Begin();
            WorkCardData card = Points(play);
            Assert.That(card.Message, Does.Contain($"야근을 거절하면 {WorkRules.DeclinedOvertimePoints}점"));
            Assert.That(card.Buttons.Count, Is.EqualTo(5));
            Assert.That(card.Buttons[0].Label, Is.EqualTo("멘탈 +10 (1점)"));
            Assert.That(card.Buttons[0].Enabled, Is.False);
            Assert.That(card.Buttons.Skip(1).Take(3).Select(b => b.Enabled), Is.All.False);
            Assert.That(card.Buttons.Any(b => b.Label == "취미하러 가기"), Is.False);
            Assert.That(card.Buttons.Last().Label, Is.EqualTo("닫기"));
            Assert.That(card.Buttons.Last().Enabled, Is.True);
        }

        [Test]
        public void LifePointsCardWithThreePointsOpensEveryHobby()
        {
            WorkPlay play = WorkPlay.Begin();
            Earn(play, 3);
            play.School.AddGauge(GaugeType.Mental, -50);
            WorkCardData card = Points(play);
            Assert.That(card.Buttons[0].Enabled, Is.True);
            Assert.That(card.Buttons.Skip(1).Take(3).Select(b => b.Enabled), Is.All.True);
            Assert.That(card.Buttons.Skip(1).Take(3).Select(b => b.Label),
                Is.EqualTo(new[] { "운동 열기 (3점)", "악기 열기 (3점)", "독서 열기 (3점)" }));
        }

        // 비혼이면 취미 열기가 2점이에요: 글자도 2점이고 점수 둘로 열려요 (인생 초안 4-4).
        [Test]
        public void LifePointsCardShowsUnmarriedHobbyCost()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Work.HobbyCostCut = FamilyRules.UnmarriedHobbyCostCut;
            Earn(play, 2);
            WorkCardData card = Points(play);
            Assert.That(card.Buttons.Skip(1).Take(3).Select(b => b.Label),
                Is.EqualTo(new[] { "운동 열기 (2점)", "악기 열기 (2점)", "독서 열기 (2점)" }));
            Assert.That(card.Buttons.Skip(1).Take(3).Select(b => b.Enabled), Is.All.True);
        }

        [Test]
        public void LifePointsCardShowsOpenedHobbyAndGoButton()
        {
            WorkPlay play = WorkPlay.Begin();
            Earn(play, 3);
            Assert.That(play.Work.UnlockHobby(WorkSession.HobbyExerciseId), Is.True);
            Earn(play, 3);
            WorkCardData card = Points(play);
            Assert.That(card.Buttons[1].Label, Is.EqualTo("운동 (열림)"));
            Assert.That(card.Buttons[1].Enabled, Is.False);
            Assert.That(card.Buttons[2].Enabled, Is.True);
            Assert.That(card.Buttons.Count, Is.EqualTo(6));
            Assert.That(card.Buttons[4].Label, Is.EqualTo("취미하러 가기"));
            Assert.That(card.Buttons[5].Label, Is.EqualTo("닫기"));
        }

        // 멘탈이 이미 최대면 [멘탈 +10 (1점)]은 눌리지 않아요. 포인트를 헛되이 쓰지 않게요 (최종 리뷰 Minor 5).
        [Test]
        public void LifePointsSpendDisabledAtMaxMental()
        {
            WorkPlay play = WorkPlay.Begin();
            Earn(play, 1);
            Assert.That(play.School.Gauges.Get(GaugeType.Mental), Is.EqualTo(100));
            Assert.That(Points(play).Buttons[0].Enabled, Is.False, "멘탈 100");
            play.School.AddGauge(GaugeType.Mental, -1);
            Assert.That(Points(play).Buttons[0].Enabled, Is.True, "멘탈 99");
        }

        [Test]
        public void LifePointsButtonsCallBack()
        {
            WorkPlay play = WorkPlay.Begin();
            Earn(play, 3);
            string log = string.Empty;
            WorkCardData card = WorkEventPresenter.LifePoints(
                play.Work, () => log += "S", id => log += id, () => log += "G", () => log += "C");
            card.Buttons[0].Click();
            card.Buttons[2].Click();
            card.Buttons.Last().Click();
            Assert.That(log, Is.EqualTo("S" + WorkSession.HobbyInstrumentId + "C"));
        }

        [Test]
        public void LifePointsCardTitleShowsPoints()
        {
            WorkPlay play = WorkPlay.Begin();
            Earn(play, 2);
            Assert.That(Points(play).Message, Does.Contain("2점"));
        }

        [Test]
        public void EventLabels()
        {
            Assert.That(UiText.WorkEventLabel(WorkEventKind.ForcedOvertime), Is.EqualTo("야근 요청!"));
            Assert.That(UiText.WorkEventLabel(WorkEventKind.DeadlineOvertime), Is.EqualTo("마감 임박!"));
            Assert.That(UiText.WorkEventLabel(WorkEventKind.ServerOutage), Is.EqualTo("서버 장애!"));
        }

        // 놓치면 벌점 없이 업무함으로 가요. 종류마다 이름이 달라야 해요 (빠진 종류는 서버 장애로 보여요).
        [TestCase(WorkEventKind.ForcedOvertime, "업무함 +1 · 야근 요청")]
        [TestCase(WorkEventKind.DeadlineOvertime, "업무함 +1 · 마감 임박")]
        [TestCase(WorkEventKind.ServerOutage, "업무함 +1 · 서버 장애")]
        [TestCase(WorkEventKind.TeamResignation, "업무함 +1 · 사직서 도착")]
        public void MissedTexts(WorkEventKind kind, string expected) =>
            Assert.That(UiText.WorkEventMissed(kind), Is.EqualTo(expected));

        [Test]
        public void RumorLabelAndMissedText()
        {
            Assert.That(UiText.WorkEventLabel(WorkEventKind.StockRumor), Is.EqualTo("급등 소문!"));
            Assert.That(UiText.WorkEventMissed(WorkEventKind.StockRumor),
                Is.EqualTo("소문은 흘려들었어요"));
        }

        // 돈 메뉴 카드 (구현계획_돈메뉴 M9·M10, 콘텐츠 목록 5장 RUMOR-01·CRASH-01).
        [Test]
        public void RumorCardNamesTheCompany()
        {
            string log = string.Empty;
            WorkCardData card = WorkEventPresenter.Rumor("반짝랩스", () => log += "G", () => log += "S");
            Assert.That(card.Title, Is.EqualTo("급등 소문!"));
            Assert.That(card.Message, Is.EqualTo("야, 반짝랩스 다음 달에 두 배 간다더라. 아는 사람만 아는 거야."));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "사러 가기", "넘기기" }));
            card.Buttons[0].Click();
            card.Buttons[1].Click();
            Assert.That(log, Is.EqualTo("GS"));
        }

        [Test]
        public void CrashCardAsksHoldOrSell()
        {
            string log = string.Empty;
            WorkCardData card = WorkEventPresenter.Crash(() => log += "H", () => log += "S");
            Assert.That(card.Message, Is.EqualTo("시장 전체가 크게 떨어졌어요. 지금 팔면 손실이 확정돼요. 버틸까요?"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "버티기", "팔기" }));
            card.Buttons[0].Click();
            card.Buttons[1].Click();
            Assert.That(log, Is.EqualTo("HS"));
        }

        [Test]
        public void SavingMaturedCardShowsPayout()
        {
            int ok = 0;
            WorkCardData card = WorkEventPresenter.SavingMatured(19_080_000, () => ok++);
            Assert.That(card.Title, Is.EqualTo("적금 만기!"));
            Assert.That(card.Message, Does.Contain("19,080,000원"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "확인" }));
            card.Buttons[0].Click();
            Assert.That(ok, Is.EqualTo(1));
        }

        [Test]
        public void LotteryWinCardShowsRankAndPrize()
        {
            int ok = 0;
            WorkCardData card = WorkEventPresenter.LotteryWin(1, 1_000_000_000L, () => ok++);
            Assert.That(card.Title, Is.EqualTo("복권 1등 당첨!"));
            Assert.That(card.Message, Does.Contain("1,000,000,000원"));
            Assert.That(WorkEventPresenter.LotteryWin(2, 20_000_000L, () => { }).Title, Is.EqualTo("복권 2등 당첨!"));
            card.Buttons[0].Click();
            Assert.That(ok, Is.EqualTo(1));
        }

        [Test]
        public void KaltoePopupExplainsNextYear()
        {
            FamilyPopupData popup = WorkEventPresenter.Kaltoe();
            Assert.That(popup.Title, Is.EqualTo("칼퇴 문화가 열렸어요"));
            Assert.That(popup.Message, Does.Contain("다음 해부터"));
            Assert.That(popup.Message, Does.Contain("2번"));
            Assert.That(popup.ButtonLabel, Is.EqualTo("확인"));
        }

        // 첫 입사 이사 카드: 본가에 남기·원룸·오피스텔(보증금이 모자라면 꺼짐). 누르면 그 단계를 알려요 (결정 434·459).
        [Test]
        public void MoveCardButtons()
        {
            var housing = new HousingLedger();
            HomeStage picked = HomeStage.Owned;

            WorkCardData card = WorkEventPresenter.MoveCard(housing, 0, stage => picked = stage);

            Assert.That(card.Title, Is.EqualTo("독립할까요?"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "본가에 남기", "원룸 구하기", "오피스텔" }));
            Assert.That(card.Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { true, true, false }));
            string[] lines = card.Message.Split('\n');
            Assert.That(lines.Length, Is.EqualTo(3), "집마다 한 줄이에요 (게시판 56)");
            Assert.That(lines[1], Is.EqualTo("원룸 월세: 매달 500,000원"));
            Assert.That(lines[2], Is.EqualTo("오피스텔: 보증금이 10,000,000원 모자라요"), "못 고르는 까닭");
            string[] near = WorkEventPresenter.MoveCard(housing, 6_995_000, stage => { }).Message.Split('\n');
            Assert.That(near[2], Is.EqualTo("오피스텔: 보증금이 3,005,000원 모자라요"), "모자란 돈 그대로예요");
            string rich = WorkEventPresenter.MoveCard(housing, 10_000_000, stage => { }).Message.Split('\n')[2];
            Assert.That(rich, Does.Contain("· 보증금 10,000,000원 ·"), "이사 카드의 보증금도 전체 숫자예요");
            card.Buttons[1].Click();
            Assert.That(picked, Is.EqualTo(HomeStage.OneRoom));
            card.Buttons[0].Click();
            Assert.That(picked, Is.EqualTo(HomeStage.Parents));
            Assert.That(WorkEventPresenter.MoveCard(housing, 10_000_000, stage => { }).Buttons[2].Enabled, Is.True);
        }

        // 집 사기 카드: 집값, 계약금·대출, 월 상환액·기간, 금리·신용 등급, [사기][그만두기] (H15, 결정 460).
        [Test]
        public void BuyCardShowsMonthly()
        {
            int bought = 0;
            int cancelled = 0;
            var purchase = new HousePurchase(500_000_000, 150_000_000, 350_000_000, 1_878_876, 0.05, true);

            WorkCardData card = WorkEventPresenter.BuyCard(purchase, 3, 55, () => bought++, () => cancelled++);

            Assert.That(card.Title, Is.EqualTo("집 사기"));
            Assert.That(card.Message, Is.EqualTo("집값 500,000,000원\n계약금 150,000,000원 · 대출 350,000,000원\n"
                + "월 상환액 1,878,876원 · 30년\n연 5.0% (신용 3등급)\n85세까지 갚아요 · 은퇴 뒤에도 매달 나가요"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "사기", "그만두기" }));
            Assert.That(card.Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { true, true }));
            card.Buttons[0].Click();
            card.Buttons[1].Click();
            Assert.That((bought, cancelled), Is.EqualTo((1, 1)));
            var short_ = new HousePurchase(500_000_000, 150_000_000, 350_000_000, 1_878_876, 0.05, false);
            Assert.That(WorkEventPresenter.BuyCard(short_, 3, 55, s_none, s_none).Buttons[0].Enabled, Is.False);
            Assert.That(WorkEventPresenter.BuyCard(purchase, 3, 25, s_none, s_none).Message,
                Does.EndWith("55세까지 갚아요"), "은퇴 전에 다 갚으면 은퇴 말이 없어요");
        }

        // 집 팔기 카드: 집값, 남은 대출, 세금(차익의 20%), 받는 돈. 못 팔면 [팔기]가 꺼져요.
        [Test]
        public void SellCardShowsTax()
        {
            int sold = 0;
            var sale = new HouseSale(600_000_000, 340_000_000, 20_000_000, 240_000_000, true);

            WorkCardData card = WorkEventPresenter.SellCard(sale, () => sold++, s_none);

            Assert.That(card.Title, Is.EqualTo("집 팔기"));
            Assert.That(card.Message, Is.EqualTo("집값 600,000,000원\n남은 대출 340,000,000원\n"
                + "세금 20,000,000원 (차익의 20%)\n받는 돈 240,000,000원"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "팔기", "그만두기" }));
            card.Buttons[0].Click();
            Assert.That(sold, Is.EqualTo(1));
            var loss = new HouseSale(450_000_000, 500_000_000, 0, -50_000_000, false);
            WorkCardData lossCard = WorkEventPresenter.SellCard(loss, s_none, s_none);
            Assert.That(lossCard.Message, Does.Contain("세금 0원 (차익이 없어요)").And.Contain("받는 돈 −50,000,000원"));
            Assert.That(lossCard.Buttons[0].Enabled, Is.False);
        }

        [Test]
        public void HousingNoteTexts()
        {
            Assert.That(UiText.HousingNoteText(HousingNote.CreditDown, 4), Is.EqualTo("신용 4등급으로 내려갔어요"));
            Assert.That(UiText.HousingNoteText(HousingNote.CreditUp, 2), Is.EqualTo("신용 2등급으로 올랐어요"));
            Assert.That(UiText.HousingNoteText(HousingNote.Nag, 3), Is.EqualTo("부모님 잔소리… 멘탈 −2"));
            Assert.That(UiText.HousingNoteText(HousingNote.SubsidyEnded, 3), Is.EqualTo("청년월세 지원이 끝났어요"));
            Assert.That(UiText.HousingNoteText(HousingNote.LoanPaidOff, 3), Is.EqualTo("대출을 다 갚았어요"));
            Assert.That(UiText.HousingNoteText(HousingNote.None, 3), Is.EqualTo(string.Empty));
        }

        [Test]
        public void HomeStageNames()
        {
            Assert.That(
                new[] { HomeStage.Parents, HomeStage.OneRoom, HomeStage.Officetel, HomeStage.Jeonse, HomeStage.Owned }
                    .Select(UiText.HomeStageName),
                Is.EqualTo(new[] { "본가", "원룸 월세", "오피스텔", "전세", "내 집" }));
        }

        private static WorkCardData Points(WorkPlay play)
        {
            return WorkEventPresenter.LifePoints(play.Work, s_none, id => { }, s_none, s_none);
        }

        private static void Earn(WorkPlay play, int points)
        {
            for (int i = 0; i < points; i++)
            {
                play.Work.Miss(new WorkEvent(WorkEventKind.ForcedOvertime));
            }

            play.Work.ClearInbox(); // 정리한 야근마다 1점이에요 (E-05)
        }
    }
}
