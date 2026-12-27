using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>카드의 버튼 하나예요.</summary>
    public sealed class CardButton
    {
        /// <summary>버튼 글자.</summary>
        public string Label { get; set; } = string.Empty;
        /// <summary>누를 수 있는지.</summary>
        public bool Enabled { get; set; } = true;
        /// <summary>골라져 있는지 (돈 메뉴의 기업 버튼처럼 눌러서 고른 칸을 강조할 때). 카드에서는 쓰지 않아요.</summary>
        public bool Selected { get; set; }
        /// <summary>버튼 종류 (주요·보통·위험, 게시판 35).</summary>
        public ButtonKind Kind { get; set; } = ButtonKind.Primary;
        /// <summary>눌렀을 때.</summary>
        public Action Click { get; set; } = () => { };
    }

    /// <summary>직장 사건 카드 하나에 보여 줄 값이에요 (버튼은 최대 8개).</summary>
    public sealed class WorkCardData
    {
        /// <summary>카드 버튼 칸 수예요.</summary>
        public const int MaxButtons = 8;

        /// <summary>제목.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>안내 글자. 줄바꿈으로 여러 줄이에요.</summary>
        public string Message { get; set; } = string.Empty;
        /// <summary>버튼들 (최대 8개: 메뉴에 [가족]·[은퇴하기]가 다 있으면 여덟이에요).</summary>
        public List<CardButton> Buttons { get; set; } = new List<CardButton>();
        /// <summary>맨 아래 작은 줄. 없으면 빈 글자예요 (지금 쓰는 카드는 없어요).</summary>
        public string Footer { get; set; } = string.Empty;
        /// <summary>제목 밑에 보이는 시킨 사람의 얼굴이에요. 없으면 null이에요 (게시판 47).</summary>
        public Texture2D Face { get; set; }
        /// <summary>승진 카드의 새 자리로 옮기는 장면이에요. 없으면 null이에요 (게시판 3-2-5).</summary>
        public SeatMoveData Move { get; set; }
        /// <summary>상점 상품 카드의 옷 그림을 입혀요. 없으면 null이에요 (게시판 29).</summary>
        public Action<CharacterRig> Dress { get; set; }

        /// <summary>글 위에 통째로 보이는 장면 그림이에요 (결혼식·출산·송별회). 없으면 null이에요.</summary>
        public Texture2D Picture { get; set; }
        /// <summary>맨 아래 줄을 눌렀을 때.</summary>
        public Action FooterTap { get; set; } = () => { };
    }

    /// <summary>
    /// 직장 사건 카드(야근 요청, 야식, 마감, 서버 장애, 워라밸 포인트)와 칼퇴 안내에 보여 줄 값을 만들어요
    /// (구현계획_직장말풍선 Task 4, 결정 341·351). 문구는 모두 초안이고, 값은 읽기만 해요.
    /// </summary>
    public static class WorkEventPresenter
    {
        private const string Dot = " · ";
        private const string LateLine = "\n늦어서 보상은 절반이에요";

        /// <summary>
        /// 강제 야근 카드: [받기][거절]. later가 있으면 업무함에서 늦게 연 카드라 이로운 값이 절반이고 [나중에]가 있어요
        /// (E-02). 아래 마감·장애·사직서 카드도 같아요.
        /// </summary>
        public static WorkCardData Overtime(
            Action accept, Action decline, Action later = null, int mental = WorkRules.ForcedAcceptMental)
        {
            bool late = later != null;
            string take = $"받기: 실적 {Gain(WorkRules.ForcedAcceptPerformance, late)}{Dot}"
                + $"멘탈 {UiText.Signed(mental)}{Dot}"
                + $"상사 호감 {Gain(WorkRules.ForcedAcceptFavor, late)}\n"
                + $"택시비 +{UiText.Won(WorkRules.Gain(WorkRules.TaxiFare, late))} 받음";
            string refuse = $"거절: 상사 호감 {UiText.Signed(WorkRules.ForcedDeclineFavor)}{Dot}"
                + $"워라밸 {UiText.Signed(WorkRules.DeclinedOvertimePoints)}";
            return EventCard(WorkEventKind.ForcedOvertime, take + "\n" + refuse, later,
                Button("받기", accept), Button("거절", decline));
        }

        /// <summary>야식 카드: 치킨·피자·컵라면 (인생 초안 3-4).</summary>
        public static WorkCardData Snacks(string title, Action<LateSnack> pick)
        {
            return new WorkCardData
            {
                Title = title,
                Message = "야식을 골라요",
                Buttons = new List<CardButton>
                {
                    Button($"치킨{Dot}멘탈 {UiText.Signed(5)}", () => pick(LateSnack.Chicken)),
                    Button($"피자{Dot}체력 {UiText.Signed(5)}", () => pick(LateSnack.Pizza)),
                    Button($"컵라면{Dot}멘탈 {UiText.Signed(2)}{Dot}체력 {UiText.Signed(2)}{Dot}건강 {UiText.Signed(-2)}",
                        () => pick(LateSnack.CupRamen)),
                },
            };
        }

        /// <summary>마감 야근 카드: [도전하기][넘기기].</summary>
        public static WorkCardData Deadline(Action start, Action skip, Action later = null)
        {
            bool late = later != null;
            string win = $"성공: 실적 {Gain(WorkRules.DeadlinePassPerformance, late)}{Dot}"
                + $"{UiText.Won(WorkRules.Gain(WorkRules.DeadlineReward, late))}{Dot}"
                + $"상사 호감 {Gain(WorkRules.DeadlinePassFavor, late)}";
            string lose = late ? "실패해도 벌점은 없어요" : $"실패: 실적 {UiText.Signed(WorkRules.DeadlineFailPerformance)}{Dot}"
                + $"평판 {UiText.Signed(WorkRules.DeadlineFailReputation)}";
            return EventCard(WorkEventKind.DeadlineOvertime,
                $"{(int)WorkRules.RushSeconds}초 안에 {WorkRules.RushGoal}번 눌러요\n{win}\n{lose}", later,
                Button("도전하기", start), Button("넘기기", skip));
        }

        /// <summary>서버 장애 카드: [바로 고치기]와, dig가 있으면 [원인까지 찾기] (게시판 47).</summary>
        public static WorkCardData Outage(Action handle, Action later = null, Action dig = null)
        {
            string fix = $"바로 고치기: 실적 {Gain(WorkRules.OutageFixPerformance, later != null)}{Dot}"
                + $"평판 {Gain(WorkRules.OutageFixReputation, later != null)}";
            var buttons = new List<CardButton> { Button("바로 고치기", handle) };
            if (dig != null)
            {
                fix += $"\n원인까지 찾기: 보상은 같고\n멘탈 {UiText.Signed(WorkRules.RootCauseMental)}{Dot}"
                    + $"기술 부채 {UiText.Signed(-WorkRules.RootCauseDebt)}";
                buttons.Add(Button("원인까지 찾기", dig));
            }

            return EventCard(WorkEventKind.ServerOutage, fix, later, buttons.ToArray());
        }

        private static string Line(string text) => text.Length == 0 ? string.Empty : text + "\n";

        private static string Gain(int value, bool late) => UiText.Signed(WorkRules.Gain(value, late));

        // 사건 카드의 틀이에요. 업무함에서 연 카드(later)면 늦었다는 줄과 [나중에]를 붙여요.
        internal static WorkCardData EventCard(
            WorkEventKind kind, string message, Action later, params CardButton[] buttons)
        {
            var card = new WorkCardData
            {
                Title = UiText.WorkEventLabel(kind), Message = message, Buttons = new List<CardButton>(buttons),
            };
            if (later != null)
            {
                card.Message += LateLine;
                card.Buttons.Add(Button("나중에", later));
            }

            return card;
        }

        /// <summary>
        /// 사직서 카드: [면담]·[송별회]. 숫자는 TeamRules에서 와요 (구현계획_팀부서장비 Task 7, 결정 565). 돈이 모자라면
        /// [송별회]는 닫히고 까닭이 버튼 글자에 있어요. 문구는 초안이에요.
        /// </summary>
        public static WorkCardData Resignation(
            string name, bool canFarewell, long farewellCost, Action interview, Action farewell, Action later = null,
            string reason = "")
        {
            string talk = $"면담: 내 멘탈 {UiText.Signed(TeamRules.InterviewMental)}{Dot}"
                + $"피로 {UiText.Signed(TeamRules.InterviewFatigue)}, 팀에 남아요";
            string party = $"송별회: {UiText.Won(farewellCost)}{Dot}"
                + $"평판 {Gain(TeamRules.FarewellReputation, later != null)}";
            return EventCard(WorkEventKind.TeamResignation,
                $"팀원 {name}, 지쳐서 사직서를 냈어요\n{Line(reason)}{talk}\n{party}", later,
                Button($"면담{Dot}멘탈 {UiText.Signed(TeamRules.InterviewMental)}", interview),
                Button(canFarewell ? $"송별회{Dot}{UiText.Won(farewellCost)}" : $"송별회 불가{Dot}돈 부족",
                    farewell, canFarewell));
        }

        /// <summary>동료의 부탁 카드예요: 보상 없이 직접 해야 해요 (E-04).</summary>
        public static WorkCardData Favor(Action help, Action later) => new WorkCardData
        {
            Title = UiText.WorkEventLabel(WorkEventKind.ColleagueFavor),
            Message = "지난번에 도와준 동료의 부탁이에요\n보상은 없고 직접 해야 해요\n"
                + $"갚기 전에는 다시 부탁할 수 없어요\n도와주기: 멘탈 {UiText.Signed(WorkRules.FavorMental)}",
            Buttons = new List<CardButton> { Button("도와주기", help), Button("나중에", later) },
        };

        /// <summary>
        /// 주식 급등 소문 카드: [사러 가기](돈 메뉴 주식 탭을 그 기업으로)·[넘기기]. 글자는 콘텐츠 목록 RUMOR-01이에요
        /// (구현계획_돈메뉴 M10). 소문이 맞는지는 알려 주지 않아요.
        /// </summary>
        public static WorkCardData Rumor(string company, Action go, Action skip)
        {
            return new WorkCardData
            {
                Title = UiText.WorkEventLabel(WorkEventKind.StockRumor),
                Message = $"야, {company} 다음 달에 두 배 간다더라. 아는 사람만 아는 거야.",
                Buttons = new List<CardButton> { Button("사러 가기", go), Button("넘기기", skip) },
            };
        }

        /// <summary>폭락장 카드: [버티기][팔기]. [팔기]는 가진 주식을 모두 팔아요. 글자는 CRASH-01이에요 (M9). 제목은 제안이에요.</summary>
        public static WorkCardData Crash(Action hold, Action sell)
        {
            return new WorkCardData
            {
                Title = "폭락장!",
                Message = "시장 전체가 크게 떨어졌어요. 지금 팔면 손실이 확정돼요. 버틸까요?",
                Buttons = new List<CardButton> { Button("버티기", hold), Button("팔기", sell) },
            };
        }

        /// <summary>청년미래적금 만기 카드. payout은 넣은 돈에 기여금을 더한 금액이에요 (M5). 문구는 제안이에요.</summary>
        public static WorkCardData SavingMatured(long payout, Action ok)
        {
            return new WorkCardData
            {
                Title = "적금 만기!",
                Message = $"청년미래적금이 끝났어요\n넣은 돈과 기여금 {UiText.Number(payout)}원을 받았어요",
                Buttons = new List<CardButton> { Button("확인", ok) },
            };
        }

        /// <summary>복권 1·2등 당첨 카드 (M16). 3·4등과 꽝은 카드 없이 돈 칩에 글자만 떠요. 문구는 제안이에요.</summary>
        public static WorkCardData LotteryWin(int rank, long prize, Action ok)
        {
            return new WorkCardData
            {
                Title = $"복권 {rank}등 당첨!",
                Message = $"상금 {UiText.Number(prize)}원을 받았어요",
                Buttons = new List<CardButton> { Button("확인", ok) },
            };
        }

        /// <summary>
        /// 워라밸 카드: [멘탈 +10 (1점)], 취미 3개 열기(3점), 연 취미가 있으면 [취미하러 가기], 맨 아래 [닫기] (E4).
        /// </summary>
        public static WorkCardData LifePoints(WorkSession work, Action spend, Action<string> unlock, Action go,
            Action close)
        {
            List<CardButton> buttons = LifeButtons(work, spend, unlock, go);
            buttons.Add(Button("닫기", close));
            return new WorkCardData
            {
                Title = "워라밸",
                Message = $"워라밸 포인트 {work.LifePoints}점\n야근을 거절하면 {WorkRules.DeclinedOvertimePoints}점", // 게시판 58
                Buttons = buttons,
            };
        }

        /// <summary>칼퇴 문화가 열렸다는 안내 팝업 (E9: 다음 해 일정부터 강제 야근이 2번이에요).</summary>
        public static FamilyPopupData Kaltoe()
        {
            return new FamilyPopupData
            {
                Title = "칼퇴 문화가 열렸어요",
                Message = $"다음 해부터 강제 야근이 {WorkRules.ForcedAfterKaltoe}번만 와요",
            };
        }

        /// <summary>
        /// 첫 입사 이사 카드: [본가에 남기][원룸 구하기][오피스텔] (결정 434·459, 구현계획_주거 H7). 보증금이 모자라면 그 버튼이
        /// 꺼지고 줄에 까닭이 나와요 (게시판 56). 전세는 [집] 탭에서만 옮겨요. 글자는 제안이에요.
        /// </summary>
        public static WorkCardData MoveCard(HousingLedger housing, long money, Action<HomeStage> pick)
        {
            IEnumerable<string> lines = new[] { HomeStage.Parents, HomeStage.OneRoom, HomeStage.Officetel }
                .Select(stage => MoveLine(stage, housing.Shortage(stage, money)));
            return new WorkCardData
            {
                Title = "독립할까요?",
                Message = string.Join("\n", lines),
                Buttons = new List<CardButton>
                {
                    Button("본가에 남기", () => pick(HomeStage.Parents)),
                    Button("원룸 구하기", () => pick(HomeStage.OneRoom), housing.CanMoveTo(HomeStage.OneRoom, money)),
                    Button("오피스텔", () => pick(HomeStage.Officetel), housing.CanMoveTo(HomeStage.Officetel, money)),
                },
            };
        }

        /// <summary>
        /// 집 사기 카드: 집값, 계약금·대출, 월 상환액·기간, 금리(신용 등급 기준)와 [사기][그만두기] (H15, 결정 460). 살 수 없으면
        /// [사기]가 꺼져요. 글자는 제안이에요.
        /// </summary>
        public static WorkCardData BuyCard(HousePurchase p, int grade, int age, Action buy, Action cancel)
        {
            string rate = (p.Rate * 100).ToString("0.0", CultureInfo.InvariantCulture);
            var lines = new[]
            {
                $"집값 {UiText.Number(p.Price)}원",
                $"계약금 {UiText.Number(p.Down)}원{Dot}대출 {UiText.Number(p.Loan)}원",
                $"월 상환액 {UiText.Number(p.Monthly)}원{Dot}{HousingRules.LoanMonths / 12}년",
                $"연 {rate}% (신용 {grade}등급)",
                PayoffLine(age + HousingRules.LoanMonths / 12),
            };
            return HouseCard("집 사기", lines, Button("사기", buy, p.CanBuy), cancel);
        }

        // 언제까지 갚는지. 은퇴 나이를 넘기면 그 뒤에도 나간다고 알려 줘요 (게시판 83-10).
        private static string PayoffLine(int endAge)
        {
            string line = $"{endAge}세까지 갚아요";
            return endAge > WorkRules.RetireAge ? line + Dot + "은퇴 뒤에도 매달 나가요" : line;
        }

        /// <summary>
        /// 집 팔기 카드: 집값, 남은 대출, 세금(차익의 20%), 받는 돈과 [팔기][그만두기]. 팔 수 없으면 [팔기]가 꺼져요.
        /// 받는 돈이 음수면 앞에 −를 붙여요. 글자는 제안이에요.
        /// </summary>
        public static WorkCardData SellCard(HouseSale s, Action sell, Action cancel)
        {
            string tax = s.Tax > 0
                ? $"세금 {UiText.Number(s.Tax)}원 (차익의 {HousingRules.SaleTaxPercent}%)"
                : "세금 0원 (차익이 없어요)";
            string receive = (s.Receive < 0 ? "−" : string.Empty) + UiText.Number(Math.Abs(s.Receive));
            var lines = new[]
            {
                $"집값 {UiText.Number(s.Price)}원", $"남은 대출 {UiText.Number(s.LoanLeft)}원", tax, $"받는 돈 {receive}원",
            };
            return HouseCard("집 팔기", lines, Button("팔기", sell, s.CanSell), cancel);
        }

        private static WorkCardData HouseCard(string title, string[] lines, CardButton ok, Action cancel)
        {
            return new WorkCardData
            {
                Title = title,
                Message = string.Join("\n", lines),
                Buttons = new List<CardButton> { ok, Button("그만두기", cancel) },
            };
        }

        // "오피스텔: 매달 800,000원 · 보증금 1,000만 · 쉬기 회복 +5%", 못 고르면 "오피스텔: 보증금이 300만 원 모자라요".
        // 모자란 돈은 만 원 단위로 올려요 (버리면 그만큼 모아도 또 모자라요).
        internal static string MoveLine(HomeStage stage, long shortage)
        {
            if (shortage > 0)
            {
                return $"{UiText.HomeStageName(stage)}: 보증금이 {UiText.ManEok(shortage + 9_999L)} 원 모자라요";
            }

            var parts = new List<string> { $"매달 {UiText.Number(HousingRules.MonthlyCost[(int)stage])}원" };
            long deposit = HousingRules.Deposit[(int)stage];
            if (deposit > 0)
            {
                parts.Add($"보증금 {UiText.ManEok(deposit)}");
            }

            string effect = UiText.HomeEffect(stage);
            if (effect.Length > 0)
            {
                parts.Add(effect);
            }

            return $"{UiText.HomeStageName(stage)}: " + string.Join(Dot, parts);
        }

        // [멘탈 +10 (1점)](멘탈이 이미 상한이면 닫힘), 취미 3개, 연 취미가 있으면 [취미하러 가기].
        private static List<CardButton> LifeButtons(WorkSession work, Action spend, Action<string> unlock, Action go)
        {
            var buttons = new List<CardButton>
            {
                Button($"멘탈 {UiText.Signed(WorkRules.PointMental)} (1점)", spend, work.CanSpendPoint),
            };
            foreach (string id in WorkSession.HobbyIds)
            {
                buttons.Add(HobbyButton(work, id, unlock));
            }

            if (work.Hobbies.Count > 0)
            {
                buttons.Add(Button("취미하러 가기", go));
            }

            return buttons;
        }

        private static CardButton HobbyButton(WorkSession work, string id, Action<string> unlock)
        {
            string name = UiText.HobbyName(id);
            if (work.Hobbies.Contains(id))
            {
                return Button($"{name} (열림)", () => { }, false);
            }

            return Button($"{name} 열기 ({work.HobbyUnlockCost}점)", () => unlock(id), work.CanUnlockHobby(id));
        }

        internal static CardButton Button(string label, Action click, bool enabled = true)
        {
            return new CardButton { Label = label, Click = click, Enabled = enabled };
        }
    }
}
