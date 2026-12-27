using System;
using System.Collections.Generic;
using NthLife.Characters;

namespace NthLife.UI
{
    /// <summary>
    /// 계정·계정 삭제·광고 보상·앱 정보 카드에 보여 줄 값을 만들어요 (결정 734~738). 문구는 모두 제안이에요.
    /// 로그인이나 광고 창구가 없으면(출시 빌드) 그 버튼은 "준비 중"이에요.
    /// </summary>
    public static class AccountPresenter
    {
        /// <summary>로그인·로그아웃을 마치지 못했을 때의 줄.</summary>
        public const string SignInFailed = "마치지 못했어요. 다시 해 주세요";

        /// <summary>계정을 지우지 못했을 때의 줄.</summary>
        public const string DeleteFailed = "지우지 못했어요. 잠시 뒤 다시 해 주세요";

        /// <summary>광고를 끝까지 보지 못했을 때의 줄.</summary>
        public const string AdNotFinished = "광고를 끝까지 보지 못했어요";

        /// <summary>광고 보상을 받은 뒤의 줄.</summary>
        public static string AdRewarded(AdPrize prize) => PrizeName(prize) + "를 받았어요";

        private const string Preparing = " · 준비 중";

        /// <summary>
        /// 계정 카드예요. 게스트면 [Google로 이어 하기][Apple로 이어 하기], 이어져 있으면 [로그아웃]이 있고, 그 아래
        /// [뒤로][계정 삭제]예요. link가 null이면 로그인 창구가 없는 것이에요.
        /// </summary>
        public static WorkCardData Account(SignInProvider current, string note, Action<SignInProvider> link,
            Action signOut, Action back, Action delete)
        {
            var buttons = new List<CardButton>();
            if (current == SignInProvider.Guest)
            {
                buttons.Add(LinkButton(SignInProvider.Google, link));
                buttons.Add(LinkButton(SignInProvider.Apple, link));
            }
            else
            {
                buttons.Add(Button("로그아웃", signOut, ButtonKind.Secondary));
            }

            buttons.Add(Button("뒤로", back, ButtonKind.Secondary));
            buttons.Add(Button("계정 삭제", delete, ButtonKind.Danger));
            string who = current == SignInProvider.Guest ? "지금은 게스트예요" : $"{current} 계정에 이어져 있어요";
            return Card("계정", Head(note) + who + "\n기록은 이 기기에만 저장해요\n앱을 지우면 기록이 사라질 수 있어요", buttons);
        }

        /// <summary>계정 삭제 첫 카드: 지워지는 것을 보여 줘요 (결정 222·738). 저장할 수 없으면 지울 수도 없어요.</summary>
        public static WorkCardData AskDelete(bool canDelete, Action next, Action cancel)
        {
            CardButton button = Button(canDelete ? "다음" : "지금은 지울 수 없어요", next, ButtonKind.Danger);
            button.Enabled = canDelete;
            return Card("계정 삭제", "이것들이 모두 지워져요\n지금 인생 · 코인 · 환생석\n옷 · 업적 · 앨범 · 다음 인생 유산\n"
                + "구매 내역 · 설정\n지우면 되돌릴 수 없어요",
                new List<CardButton> { button, Button("취소", cancel, ButtonKind.Secondary) });
        }

        /// <summary>계정 삭제 마지막 카드 (POP-17).</summary>
        public static WorkCardData ConfirmDelete(Action confirm, Action cancel) => Card("정말 지울까요?",
            "[모두 지우기]를 누르면\n바로 지우고 처음부터 시작해요", new List<CardButton>
            {
                Button("모두 지우기", confirm, ButtonKind.Danger), Button("취소", cancel, ButtonKind.Secondary),
            });

        /// <summary>광고 보상을 못 받는 까닭이에요. 받을 수 있으면 null이에요. 광고 제거를 샀으면 광고 창구가 없어도 받아요.</summary>
        public static string WhyNoAd(bool hasAds, bool removed, bool canSave, int left)
        {
            if (!hasAds && !removed)
            {
                return "광고 준비 중";
            }

            // 저장할 수 없으면 받은 것이 앱을 끌 때 사라져요.
            return !canSave ? "지금은 받을 수 없어요" : left == 0 ? "오늘은 다 받았어요" : null;
        }

        /// <summary>
        /// 환생석·코인 받기 카드 (화면 명세 11-8, 결정 740)의 글이에요: 오늘 남은 횟수와 지금 가진 환생석·코인이에요.
        /// </summary>
        public static string AdsMessage(int left, int stones, int coins, string note) => Head(note)
            + $"광고 보상은 하루 {AdRewards.DailyCap}번까지예요\n오늘 {left}번 남았어요\n환생석 {stones}개 · 코인 {coins}개\n"
            + "시험·면접·승진 결과는 바뀌지 않아요";

        /// <summary>
        /// 환생석·코인 받기 카드예요. [광고 보고 환생석][광고 보고 코인][묶음 사기][광고 제거][뒤로]이고, 못 받으면(why) 앞의
        /// 둘 대신 까닭을 적은 꺼진 버튼 하나예요.
        /// </summary>
        public static WorkCardData Ads(string message, string why, bool removed, Action<AdPrize> show, Action packs,
            Action remove, Action back)
        {
            var buttons = new List<CardButton>();
            if (why != null)
            {
                CardButton off = Button(why, () => { }, ButtonKind.Primary);
                off.Enabled = false;
                buttons.Add(off);
            }
            else
            {
                buttons.Add(PrizeButton(AdPrize.Stones, removed, show));
                buttons.Add(PrizeButton(AdPrize.Coins, removed, show));
            }

            buttons.Add(Button("묶음 사기", packs, ButtonKind.Secondary));
            buttons.Add(Button("광고 제거", remove, ButtonKind.Secondary));
            buttons.Add(Button("뒤로", back, ButtonKind.Secondary));
            return Card("환생석·코인 받기", message, buttons);
        }

        private static CardButton PrizeButton(AdPrize prize, bool removed, Action<AdPrize> show) => Button(
            removed ? PrizeName(prize) + " 받기" : "광고 보고 " + PrizeName(prize), () => show(prize),
            ButtonKind.Primary);

        private static string PrizeName(AdPrize prize) => prize == AdPrize.Coins
            ? $"코인 {AdRewards.CoinsPerAd}개" : $"환생석 {AdRewards.StonesPerAd}개";

        /// <summary>앱 정보 카드: 앱 이름, 버전, 개발자, 문의 이메일, 글꼴과 [문의하기][개인정보처리방침][뒤로]예요.</summary>
        public static WorkCardData AppInfo(AppProfile app, string version, Action mail, Action privacy, Action back) =>
            Card("앱 정보", $"{AppProfile.Name} ({AppProfile.EnglishName})\n버전 {version}\n"
                + $"개발자: {OrPreparing(app.Developer)}\n문의: {OrPreparing(app.Email)}\n"
                + "글꼴: Jua, Noto Sans KR,\nLiberation Sans\n(SIL Open Font License 1.1)",
                new List<CardButton>
                {
                    LinkButton("문의하기", app.Email, mail), LinkButton("개인정보처리방침", app.PrivacyUrl, privacy),
                    Button("뒤로", back, ButtonKind.Secondary),
                });

        private static CardButton LinkButton(SignInProvider provider, Action<SignInProvider> link)
        {
            CardButton button = Button($"{provider}로 이어 하기" + (link == null ? Preparing : string.Empty),
                () => link?.Invoke(provider), ButtonKind.Primary);
            button.Enabled = link != null;
            return button;
        }

        // 값이 비어 있으면 누를 수 없어요.
        private static CardButton LinkButton(string label, string value, Action open)
        {
            bool empty = string.IsNullOrEmpty(value);
            CardButton button = Button(empty ? label + Preparing : label, open, ButtonKind.Primary);
            button.Enabled = !empty;
            return button;
        }

        private static string OrPreparing(string value) => string.IsNullOrEmpty(value) ? "준비 중" : value;

        private static string Head(string note) => string.IsNullOrEmpty(note) ? string.Empty : note + "\n";

        private static WorkCardData Card(string title, string message, List<CardButton> buttons) =>
            new WorkCardData { Title = title, Message = message, Buttons = buttons };

        private static CardButton Button(string label, Action click, ButtonKind kind)
        {
            CardButton button = WorkEventPresenter.Button(label, click);
            button.Kind = kind;
            return button;
        }
    }
}
