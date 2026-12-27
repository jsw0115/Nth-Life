using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 엔딩 카드·은퇴 확인·노후 카드·결과 카드에 보여 줄 값이에요 (구현계획_엔딩대물림 Task 5, 결정 439·440·494).
    /// 값은 읽기만 하고 문구는 모두 초안이에요.
    /// </summary>
    public static class EndingPresenter
    {
        /// <summary>
        /// 한 번에 채운 엔딩을 한 장에 적어요 (G4). fireButtons면 [은퇴하고 노후로]·[계속 일하기], 아니면 [더 살아 보기]예요.
        /// </summary>
        public static WorkCardData Card(IReadOnlyList<EndingKind> kinds, bool fireButtons, Action stop, Action goOn,
            Action retire)
        {
            var buttons = new List<CardButton> { Button("여기서 끝내기", stop) };
            if (fireButtons)
            {
                buttons.Add(Button("은퇴하고 노후로", retire));
            }

            buttons.Add(Button(fireButtons ? "계속 일하기" : "더 살아 보기", goOn));
            string lines = string.Join("\n", kinds.Select(k => $"{UiText.EndingName(k)} · {UiText.EndingNote(k)}"));
            return new WorkCardData { Title = "엔딩 조건을 채웠어요", Message = lines, Buttons = buttons };
        }

        /// <summary>대표의 [은퇴하기] 확인 카드예요 (결정 161·439).</summary>
        public static WorkCardData RetireConfirm(Action confirm, Action cancel)
        {
            return new WorkCardData
            {
                Title = "은퇴할까요?",
                Message = "올해 결산 때 은퇴해서 노후로 가요\n결산 전에는 [메뉴]에서 거둘 수 있어요",
                Buttons = new List<CardButton> { Button("은퇴 예약하기", confirm), Button("취소", cancel) },
            };
        }

        /// <summary>
        /// 노후 카드: 세 칸(누를 때마다 다음 일), [생활비](지금 단계와 돈이 떨어지는 나이, 게시판 77), [5년 보내기],
        /// [돈 관리], [메뉴]예요 (결정 440·488·495·496). 첫 카드가 소득 공백이면 안내 한 줄이 붙어요 (G10).
        /// 대출 카드로 멈춘 묶음(bundleEnd &gt; 0)이면 [N년 보내기]의 N은 끝 − 나이예요 (C9).
        /// </summary>
        public static WorkCardData OldAge(RetirementSession session, RetireActivity[] picks, SchoolLifeSession school,
            bool firstCard, Action<int> cycle, Action pass, Action spending, Action money, Action menu,
            int bundleEnd = 0)
        {
            var buttons = new List<CardButton>();
            for (var i = 0; i < picks.Length; i++)
            {
                int slot = i;
                buttons.Add(Button($"{slot + 1}칸 · {UiText.ActivityName(picks[slot])}", () => cycle(slot)));
            }

            int years = bundleEnd > 0 ? bundleEnd - school.Age
                : Math.Min(RetirementRules.BundleYears, RetirementRules.EndAge - school.Age);
            string percent = $"생활비 {RetirementRules.SpendingPercents[session.SpendingLevel]}%";
            buttons.Add(Button($"{percent} · {RunOutText(session.RunOutAge(picks))}", spending));
            buttons.Add(Button($"{years}년 보내기", pass));
            buttons.Add(Button("돈 관리", money));
            string message = OldAgeMessage(session, school, firstCard);
            return new WorkCardData
            {
                Title = "노후", Message = message, Buttons = buttons, Footer = "메뉴", FooterTap = menu,
            };
        }

        // 생활비 단계의 이름이에요 (RetirementRules.SpendingPercents의 차례, 게시판 77).
        private static readonly string[] s_spending = { "지금처럼", "보통", "아끼기" };

        /// <summary>
        /// 생활비 고르기 카드예요: 단계마다 월 생활비와 멘탈, 버튼에는 그렇게 살 때 돈이 떨어지는 나이예요 (게시판 77).
        /// </summary>
        public static WorkCardData Spending(RetirementSession session, RetireActivity[] picks, bool inDebt,
            Action<int> choose, Action back, bool studentLoan = false)
        {
            List<int> levels = Enumerable.Range(0, s_spending.Length).ToList();
            List<string> lines = levels.Select(level => SpendingLine(session, level)).ToList();
            if (inDebt)
            {
                // 은퇴 뒤에는 학자금을 갚을 길이 없어요.
                lines.Add(studentLoan ? "학자금이 남아 있어 행복한 노후는 못 받아요" : "100세까지 대출을 다 갚아야 행복한 노후예요");
            }

            List<CardButton> buttons = levels.Select(level => Button(
                $"{SpendingName(level)} · {RunOutText(session.RunOutAge(picks, level))}",
                () => choose(level))).ToList();
            buttons.Add(Button("돌아가기", back));
            return new WorkCardData { Title = "생활비 고르기", Message = string.Join("\n", lines), Buttons = buttons };
        }

        private static string SpendingName(int level) =>
            $"{s_spending[level]} {RetirementRules.SpendingPercents[level]}%";

        private static string SpendingLine(RetirementSession session, int level)
        {
            int mental = RetirementRules.SpendingMental[level];
            return $"{SpendingName(level)} · 월 {UiText.Number(session.LivingAt(level))}원"
                + (mental > 0 ? $" · 해마다 멘탈 −{mental}" : string.Empty);
        }

        private static string RunOutText(int? age) =>
            age.HasValue ? $"{age}세에 돈이 떨어져요" : "100세까지 괜찮아요";

        /// <summary>노후 이야기 카드예요: 둘 중 하나를 고르면 멘탈이나 건강이 조금 올라요 (게시판 76).</summary>
        public static WorkCardData Story(OldAgeStory story, Action<GaugeType, int> choose) => new WorkCardData
        {
            Title = story.Title,
            Message = story.Message,
            Buttons = new List<CardButton>
            {
                Button($"{story.MentalChoice} · 멘탈 +{RetirementRules.StoryMental}",
                    () => choose(GaugeType.Mental, RetirementRules.StoryMental)),
                Button($"{story.HealthChoice} · 건강 +{RetirementRules.StoryHealth}",
                    () => choose(GaugeType.Health, RetirementRules.StoryHealth)),
            },
        };

        /// <summary>
        /// 은퇴하는 날의 송별회 카드예요 (게시판 76). 직급은 내려가지 않아서 마지막 직급이 최고 직급이에요. 후배가 없으면 그 줄이
        /// 없어요.
        /// </summary>
        public static WorkCardData Farewell(
            int years, string rank, IReadOnlyList<string> juniors, Action close, Texture2D picture = null)
        {
            string together = juniors.Count > 0 ? $"\n함께한 후배 · {string.Join(", ", juniors)}" : string.Empty;
            return new WorkCardData
            {
                Title = "송별회",
                Picture = picture,
                Message = $"동료들이 꽃다발을 들고 모였어요\n다닌 햇수 · {years}년\n최고 직급 · {rank}{together}",
                Buttons = new List<CardButton> { Button("고마웠어요", close) },
            };
        }

        /// <summary>돈이 모자랄 때 대출 카드보다 먼저 한 번 뜨는 자녀 도움 카드예요 (게시판 77).</summary>
        public static WorkCardData ChildHelp(string name, Action take) => new WorkCardData
        {
            Title = "자녀가 도와줘요",
            Message = $"{UiText.ChildHelpText(name)}\n도움은 이번 한 번이에요",
            Buttons = new List<CardButton> { Button("고마워", take) },
        };

        /// <summary>노후 카드 끝에 소식을 붙여요. 셋부터는 카드가 넘치지 않게 첫 줄과 남은 수만 적어요 (게시판 77).</summary>
        public static void AddNews(WorkCardData card, IReadOnlyList<string> news)
        {
            IEnumerable<string> lines = news.Count <= MaxNewsLines ? news
                : news.Take(1).Append($"소식 {news.Count - 1}개 더 · [메뉴]의 [업적]에서 봐요");
            card.Message += string.Concat(lines.Select(line => "\n" + line));
        }

        private const int MaxNewsLines = 2;

        private static string OldAgeMessage(RetirementSession session, SchoolLifeSession school, bool firstCard)
        {
            string income = session.GapNotice ? "소득 공백" : $"연금 월 {UiText.Number(session.Pension)}원";
            string text = $"{school.Age}세 · 건강 {school.Gauges.Get(GaugeType.Health)} · "
                + $"멘탈 {school.Gauges.Get(GaugeType.Mental)}\n가진 돈 {UiText.Number(school.Money)}원\n"
                + $"생활비 월 {UiText.Number(session.Living)}원 · {income}"; // 생활비 줄은 제안 (결정 532)
            return firstCard && session.GapNotice
                ? text + $"\n{RetirementRules.PensionAge}세부터 연금이 나와요 {UiText.BaseYear}" // 한 줄이어야 카드에 들어가요
                : text;
        }

        /// <summary>
        /// 한 묶음 결과 카드예요. 돈은 가진 돈(현금)의 변화만이고, 자녀 소식에는 나이를 적지 않아요 (묶음 끝의 나이와 달라요).
        /// </summary>
        public static WorkCardData Result(
            BundleReport report, Action close, Texture2D picture = null) => new WorkCardData
        {
            Picture = picture,
            Title = report.FromAge == report.ToAge ? $"{report.FromAge}세" : $"{report.FromAge}세 → {report.ToAge}세",
            Message = string.Join("\n", ResultLines(report)),
            Buttons = new List<CardButton> { Button("확인", close) },
        };

        private static List<string> ResultLines(BundleReport report)
        {
            var lines = new List<string>(MoneyLines(report));
            lines.Add($"건강 {UiText.Signed(report.HealthChange)} · 멘탈 {UiText.Signed(report.MentalChange)}");
            if (report.Hospital)
            {
                lines.Add("입원해서 회복했어요");
            }

            lines.AddRange(report.Notes.Select(n => ChildLine(n.child, n.note)).Distinct());
            if (report.SecondZero || report.DebtEnd)
            {
                lines.Add(report.SecondZero ? "두 번째로 쓰러져 인생이 끝나요" : "생활비 대출을 다 못 갚아 인생이 끝나요");
            }

            return lines;
        }

        /// <summary>노후 생활비 대출 카드의 제목이에요 (제안).</summary>
        public const string LoanTitle = "생활비가 모자라요";

        /// <summary>직장 월급날 대출 카드의 제목이에요 (결정 540).</summary>
        public const string PaydayLoanTitle = "월급날 대출 상환이 모자라요";

        /// <summary>
        /// 생활비 대출 카드예요: 노후 결과 카드나 직장 월급날 위에 뜨고 [대출 받기]·[여기서 끝내기]만 있어요 (결정 533~535). 글자는 제안이에요.
        /// 기간은 새 대출(60달)만 "5년"이고, 합친 대출은 남은 달이에요. 남은 달이 1이면 마지막 납입을 적어요 (결정 544).
        /// </summary>
        public static WorkCardData LoanCard(LoanOffer offer, Action take, Action end, string title = LoanTitle)
        {
            string term = offer.Months == LivingLoan.Months ? $"{LivingLoan.Months / 12}년" : $"남은 {offer.Months}달";
            string rate = (offer.Rate * 100).ToString("0.0", CultureInfo.InvariantCulture);
            string terms = offer.Months == 1
                ? $"다음 월급날에 {UiText.Number(offer.Monthly)}원을 모두 갚아요 · 연 {rate}%"
                : $"{term} · 연 {rate}% · 월 {UiText.Number(offer.Monthly)}원";
            return new WorkCardData
            {
                Title = title,
                Message = $"대출 {UiText.Number(offer.Amount)}원 · {terms}" + "\n안 받으면 여기서 인생이 끝나요",
                Buttons = new List<CardButton> { Button("대출 받기", take), Button("여기서 끝내기", end) },
            };
        }

        // 현금 변화, 생활비·연금(둘 다 0이면 줄 없음), 그리고 당첨한 복권이 있으면 그 상금이에요 (결정 508·532).
        private static IEnumerable<string> MoneyLines(BundleReport report)
        {
            long change = report.MoneyChange;
            yield return $"현금 {(change < 0 ? "−" : "+")}{UiText.Number(Math.Abs(change))}원";
            if (report.Living > 0 || report.PensionPaid > 0)
            {
                yield return $"생활비 −{UiText.Number(report.Living)}원 · 연금 +{UiText.Number(report.PensionPaid)}원";
            }

            if (report.LotteryPrize > 0)
            {
                yield return $"복권 당첨 +{UiText.Number(report.LotteryPrize)}원";
            }
        }

        private static string ChildLine(Child child, FamilyNote note) =>
            note == FamilyNote.Grandchild ? UiText.GrandchildText(child.Name) : UiText.ChildGrewText(child.Name);

        /// <summary>앨범 한 쪽에 담는 인생 수예요. 초안.</summary>
        public const int AlbumPageSize = 4;

        /// <summary>
        /// 다음 인생 카드: 누구로(자녀가 있으면 자녀, 없으면 성별), 집, 재능 카드, [태어나기]예요 (결정 25·240·443).
        /// gender는 자녀가 없을 때 고른 성별이에요. album이 있으면 [앨범 보기]가 붙어요 (결정 511).
        /// </summary>
        public static WorkCardData NextLifeCard(NextLife next, int freeTier, string gender, Action who, Action house,
            Action talents, Action born, Action album = null)
        {
            string sex = SexName(next.Heir?.sex ?? gender, next.Heir != null);
            string name = next.Heir != null ? $"{next.Heir.name} ({sex})" : sex;
            string price = next.Tier > freeTier ? $" · {LegacyRules.TierCost[next.Tier]}개" : string.Empty;
            string message = $"환생석 {next.Stones}개 · 드는 값 {next.Cost}개 · 남는 {next.Stones - next.Cost}개\n"
                + $"{UiText.Tier(freeTier)}까지는 그냥 태어나요";
            var buttons = new List<CardButton>
            {
                Button($"누구로 · {name}", who), Button($"집 · {UiText.Tier(next.Tier)}{price}", house),
                Button($"재능 카드 · {next.Talents.Count}장", talents), Button("태어나기", born),
            };
            if (album != null)
            {
                buttons.Add(Button("앨범 보기", album));
            }

            return new WorkCardData { Title = "다음 인생", Message = message, Buttons = buttons };
        }

        private static string SexName(string sex, bool heir) =>
            sex == "male" ? heir ? "아들" : "남자 아이" : heir ? "딸" : "여자 아이";

        /// <summary>재능 카드 고르기: 능력치 여섯 장을 넣고 빼요. 환생석이 모자란 장은 눌리지 않아요 (결정 240).</summary>
        public static WorkCardData TalentCard(NextLife next, Action<GaugeType> toggle, Action back)
        {
            int left = next.Stones - next.Cost;
            var buttons = new List<CardButton>();
            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                bool picked = next.Talents.Contains(type);
                buttons.Add(WorkEventPresenter.Button(picked ? $"{UiText.GaugeName(type)} · 골랐어요"
                    : UiText.GaugeName(type), () => toggle(type), picked || left >= LegacyRules.TalentCost));
            }

            buttons.Add(Button("돌아가기", back));
            string message = $"한 장에 환생석 {LegacyRules.TalentCost}개 · 그 능력치 +{LegacyRules.TalentBonus}\n"
                + $"남는 환생석 {left}개";
            return new WorkCardData { Title = "재능 카드", Message = message, Buttons = buttons };
        }

        /// <summary>자녀를 이어받을 때의 카드예요 (결정 487).</summary>
        public static WorkCardData Born(string name, Action next) => new WorkCardData
        {
            Title = $"{name} 태어남",
            Message = "부모의 인생을 이어 새로 시작해요",
            Buttons = new List<CardButton> { Button("확인", next) },
        };

        /// <summary>인생 앨범 한 쪽이에요. 새 인생부터 보여요. page는 0이 가장 새 쪽이에요.</summary>
        public static WorkCardData Album(IReadOnlyList<AlbumEntry> album, int page, Action<int> turn, Action close)
        {
            int pages = Math.Max(1, (album.Count + AlbumPageSize - 1) / AlbumPageSize);
            IEnumerable<string> lines = album.Reverse().Skip(page * AlbumPageSize).Take(AlbumPageSize)
                .Select(UiText.AlbumText);
            var buttons = new List<CardButton>();
            if (pages > 1)
            {
                buttons.Add(WorkEventPresenter.Button("더 예전 인생", () => turn(page + 1), page + 1 < pages));
                buttons.Add(WorkEventPresenter.Button("더 최근 인생", () => turn(page - 1), page > 0));
            }

            buttons.Add(Button("닫기", close));
            return new WorkCardData
            {
                Title = pages > 1 ? $"인생 앨범 {page + 1}/{pages}" : "인생 앨범",
                Message = album.Count > 0 ? string.Join("\n\n", lines) : "아직 남긴 인생이 없어요",
                Buttons = buttons,
            };
        }

        private static CardButton Button(string label, Action click) => WorkEventPresenter.Button(label, click);
    }
}
