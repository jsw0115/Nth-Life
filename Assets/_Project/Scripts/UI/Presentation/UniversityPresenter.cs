using System;
using System.Collections.Generic;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 대학 화면(휴학 제안, 등록금, 연애 팝업, 졸업)에 보여 줄 값을 만들어요. 값을 읽기만 하고 바꾸지 않아요
    /// (대학 4년 설계 4장, 구현 계획 Task 7). 문구는 모두 초안이에요.
    /// </summary>
    public sealed class UniversityPresenter
    {
        private const int FirstLeaveDay = 100; // 첫 휴가 날 (초안, 게시판 71)
        private static readonly int[] s_postcardDays = { 120, 240 }; // 엽서 오는 날 (초안, 게시판 4)

        private readonly SchoolLifeSession _session;
        private readonly UniversitySession _campus;

        /// <summary>
        /// 세션들을 받아 만들어요. 규칙은 칩 줄 시간 글자를 위해 받아 둬요.
        /// </summary>
        public UniversityPresenter(SchoolLifeSession session, UniversitySession campus, PrototypeRulesData rules)
        {
            _session = session;
            _campus = campus;
            Rules = rules;
        }

        /// <summary>규칙.</summary>
        public PrototypeRulesData Rules { get; }

        /// <summary>휴학 제안. 지금 고를 수 있는 선택지만 나와요.</summary>
        public LeaveScreenData LeaveOffer(Action<LeaveKind> take, Action decline)
        {
            var data = new LeaveScreenData
            {
                Hud = Hud("휴학"), Title = "이번 해를 쉬어갈까요?", DeclineLabel = "그대로 다니기", Decline = decline,
            };
            foreach (LeaveKind kind in _campus.LeaveOptions())
            {
                LeaveKind captured = kind;
                data.Options.Add(new LeaveOptionData
                {
                    Kind = kind, Label = LeaveLabel(kind), Pick = () => take(captured),
                });
            }

            return data;
        }

        /// <summary>이번 학기 등록금. 현금이 모자라면 대출로만 낼 수 있어요.</summary>
        public TermBillScreenData TermBill(Action<bool, bool> settle, Action<bool> mix = null)
        {
            TermBill bill = _campus.CurrentBill();
            bool covered = bill.NetTuition == 0; // 낼 돈이 없으면 고를 것이 없어 [확인] 하나예요 (결정 659)
            var data = new TermBillScreenData
            {
                Hud = Hud("등록금"), Title = TermTitle(bill),
                CashOk = !bill.MustBorrowTuition,
                CashNotice = bill.MustBorrowTuition ? "돈이 모자라 대출로 내요" : string.Empty,
                LoanLabel = covered ? string.Empty : "등록금 대출로 내기", CashLabel = covered ? "확인" : "현금으로 내기",
                LivingLabel = $"생활비 대출 {Won(bill.MaxLivingLoan)} 받기",
                LivingOffLabel = $"생활비 대출 {Won(bill.MaxLivingLoan)} 안 받기", Settle = settle,
                MixLabel = bill.MustBorrowTuition && _session.Money > 0 ? "섞어 내기 · 나머지만 대출" : string.Empty,
                LoanNote = $"대출은 연 {UniversityRules.LoanRate * 100:0.0}% 이자 {UiText.BaseYear} · 취업한 뒤 해마다 연봉에서 갚아요\n"
                    + UiText.PolicyNotice,
                Mix = mix ?? (living => { }),
            };
            AddBillLines(data.Lines, bill);
            return data;
        }

        // 장학금만으로 다 낸 학기는 집에서 냈다고 하지 않아요 (91차 668).
        private static string TermTitle(TermBill bill) => bill.NetTuition != 0 ? "등록금을 낼 시간이에요"
            : bill.FamilyHelp > 0 ? "등록금은 집에서 내 줘요" : "등록금은 장학금으로 다 내요";

        private static void AddBillLines(List<BillLine> lines, TermBill bill)
        {
            lines.Add(Line("등록금", bill.Tuition));
            lines.Add(Line("국가장학금 " + UiText.BaseYear, bill.Scholarship));
            if (bill.FamilyHelp > 0)
            {
                lines.Add(Line("집에서 내 줘요", bill.FamilyHelp));
            }

            if (bill.Merit > 0)
            {
                lines.Add(Line("성적 장학금", bill.Merit));
            }

            lines.Add(Line("낼 돈", bill.NetTuition));
        }

        /// <summary>휴학을 고른 뒤 보여 줄 안내. 한 해가 지나가고 무엇이 바뀌었는지 한 줄로 알려 줘요.</summary>
        public FamilyPopupData LeavePopup(LeaveKind kind)
        {
            switch (kind)
            {
                case LeaveKind.Military:
                    return Discharged();
                case LeaveKind.WorkingHoliday: // 번 돈과 배운 언어로 정리해요 (게시판 4)
                    return Card("워킹홀리데이를 다녀왔어요", $"일하며 번 돈 {WonChange(UniversityRules.WorkingHolidayPay)}\n"
                        + $"배운 언어 {UiText.Signed(UniversityRules.WorkingHolidayGain)}");
                default:
                    return Card("한 해를 쉬었어요", LeaveLabel(kind));
            }
        }

        /// <summary>
        /// 졸업 화면. 병역이 남은 남성에게는 [병역 가기]도 보여 줘요. [졸업하기]는 병역 전에도 누를 수 있어요
        /// (병역은 입사 확정 POP-20에서 막아요, 취업 구현 계획 R3).
        /// </summary>
        public GraduationScreenData Graduation(Action serve, Action finish)
        {
            var data = new GraduationScreenData
            {
                Hud = Hud("졸업"), Title = "대학 졸업!", NeedsMilitary = _campus.NeedsMilitary,
                MilitaryText = "입사 전에 병역을 다녀와야 해요", ServeLabel = "병역 가기", FinishLabel = "졸업하기",
                CanFinish = true, Serve = serve, Finish = finish,
            };
            data.Lines.AddRange(StudyLines());
            data.Lines.Add(_campus.Dating ? "연애 중" : "솔로");
            return data;
        }

        /// <summary>최종 요약에 넣을 한 줄 ("대학 … · 전공 … · 휴학 1번 · 학자금 대출 …원"). 연애는 가족 줄이 알려요 (게시판 68).</summary>
        public string GraduationSummary()
        {
            return string.Join(" · ", StudyLines());
        }

        private string[] StudyLines()
        {
            return new[]
            {
                $"대학 {_campus.University.name}", $"전공 {_campus.Major.name}", $"휴학 {_campus.LeaveCount}번",
                $"학자금 대출 {UiText.Number(_campus.Loan.Borrowed)}원",
            };
        }

        /// <summary>
        /// 한 해 기간에 집 대신 보여 줄 장면 (게시판 4·71). 병역은 낮에 훈련장, 밤에 생활관이에요. 알바 1년은 null(집 그대로).
        /// </summary>
        public static string SpanScene(LeaveKind kind, bool asleep)
        {
            switch (kind)
            {
                case LeaveKind.Military: return asleep ? "barracks" : "drill";
                case LeaveKind.LanguageStudy: return "academy_class";
                case LeaveKind.WorkingHoliday: return "cafe_abroad";
                case LeaveKind.StudyAbroad: return "dorm";
                default: return null;
            }
        }

        /// <summary>그 장면에서 하는 동작이에요.</summary>
        public static string SpanAction(LeaveKind kind) =>
            kind == LeaveKind.Military ? "sports"
                : kind == LeaveKind.LanguageStudy || kind == LeaveKind.StudyAbroad ? "write" : "idle";

        /// <summary>입대할 때의 카드 (게시판 71).</summary>
        public static FamilyPopupData Enlisted() =>
            Card("입대했어요", "한 해 동안 복무해요. 그동안에는 장소를 고를 수 없어요.");

        /// <summary>전역 카드. 병역 한 해가 끝나면 어느 길에서든 보여 줘요 (게시판 71). shopClosed면 병역 중에 닫힌 가게를 알려요.</summary>
        public FamilyPopupData Discharged(bool shopClosed = false) => Card("전역했어요",
            $"병역을 마쳤어요 · {WonChange(UniversityRules.MilitaryPay)}\n"
            + $"체력 최대치 {UiText.Signed(UniversityRules.MilitaryStaminaMax)} · 최대 {_session.MaxOf(GaugeType.Stamina)}"
            + (shopClosed ? "\n그사이 가게는 빚 때문에 문을 닫았어요" : string.Empty));

        /// <summary>
        /// 기간의 from일 뒤부터 to일까지 지나며 만난 마지막 카드(엽서·첫 휴가)예요. 없으면 null. 여러 날을 건너뛰어도 마지막 것만
        /// 보여 줘요 (E-08). 저장하지 않고 날짜로 정해요.
        /// </summary>
        public static FamilyPopupData SpanCard(LeaveKind kind, int from, int to)
        {
            if (kind == LeaveKind.Military)
            {
                return from < FirstLeaveDay && to >= FirstLeaveDay
                    ? Card("첫 휴가", "첫 휴가를 나왔어요. 집밥이 이렇게 맛있었나 싶어요.") : null;
            }

            string[] cards = Postcards(kind);
            for (int i = s_postcardDays.Length - 1; cards != null && i >= 0; i--)
            {
                if (from < s_postcardDays[i] && to >= s_postcardDays[i])
                {
                    return Card("엽서", cards[i]);
                }
            }

            return null;
        }

        // 집에 보내는 엽서 두 장 (초안, 게시판 4). 알바 1년은 없어요.
        private static string[] Postcards(LeaveKind kind)
        {
            switch (kind)
            {
                case LeaveKind.LanguageStudy:
                    return new[] { "수업에서 처음으로 길게 말했어요.", "이제 길거리 간판이 읽혀요." };
                case LeaveKind.WorkingHoliday:
                    return new[] { "카페에서 첫 주급을 받았어요.", "단골손님이 이름을 불러 줘요." };
                case LeaveKind.StudyAbroad:
                    return new[] { "기숙사 창밖에 눈이 와요. 가족이 보고 싶어요.", "과제 발표를 무사히 마쳤어요." };
                default:
                    return null;
            }
        }

        private static FamilyPopupData Card(string title, string message) =>
            new FamilyPopupData { Title = title, Message = message, ButtonLabel = "확인" };

        private static string LeaveLabel(LeaveKind kind)
        {
            switch (kind)
            {
                case LeaveKind.Military:
                    return $"병역 · 체력 최대치 {UiText.Signed(UniversityRules.MilitaryStaminaMax)} · "
                        + WonChange(UniversityRules.MilitaryPay);
                case LeaveKind.LanguageStudy:
                    return $"어학연수 · 언어 {UiText.Signed(UniversityRules.LanguageStudyGain)} · "
                        + WonChange(-UniversityRules.LanguageStudyCost);
                case LeaveKind.WorkingHoliday:
                    return $"워킹홀리데이 · 언어 {UiText.Signed(UniversityRules.WorkingHolidayGain)} · "
                        + WonChange(UniversityRules.WorkingHolidayPay);
                case LeaveKind.StudyAbroad:
                    return $"유학 · 언어 {UiText.Signed(UniversityRules.StudyAbroadGain)} · "
                        + WonChange(-UniversityRules.StudyAbroadCost);
                default:
                    return $"알바 1년 · {WonChange(UniversityRules.PartTimeYearPay)} · "
                        + $"체력 {UiText.Signed(UniversityRules.PartTimeYearStamina)} · "
                        + $"경력 +{HiringRules.PartTimeYearCareer}%p";
            }
        }

        private static BillLine Line(string name, int amount) =>
            new BillLine { Name = name, Amount = amount, Text = Won(amount) };

        // 화면의 돈은 "13,050,000원" 한 가지예요 (게시판 39). 0도 "0원"이에요 (UiText.Won은 "무료").
        private static string Won(int won) => UiText.Number(won) + "원";

        private static string WonChange(int won) => (won < 0 ? "−" : "+") + Won(Math.Abs(won));

        private HudData Hud(string time)
        {
            return new HudData { Time = time, Tier = _session.WealthTier, Money = _session.Money };
        }
    }
}
