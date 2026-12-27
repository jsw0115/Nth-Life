using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;

namespace NthLife.UI
{
    /// <summary>
    /// 상점, 결제 상품, 구매 내역, 복원 결과 카드에 보여 줄 값을 만들어요 (게시판 29, 결정 649). 문구는 초안이에요.
    /// 스토어가 없으면(출시 빌드) 구매·복원 버튼은 "결제 준비 중"이고 가격 칸은 비어 있어요.
    /// </summary>
    public static class StorePresenter
    {
        /// <summary>산 직후 상품 카드 맨 위 줄.</summary>
        public const string Thanks = "받았어요! 옷장에서 입어 보세요";

        /// <summary>광고 제거를 산 직후의 줄 (결정 735).</summary>
        public const string AdsRemoved = "받았어요! 이제 광고 없이 받아요";

        /// <summary>결제는 됐는데 지급하지 못했을 때의 줄.</summary>
        public const string NotGranted = "지급하지 못했어요. 구매 복원을 눌러 주세요";

        private const string Preparing = "결제 준비 중";
        private const string RemoveAdsName = "광고 제거";

        // 청약철회 안내 (명세서 8-3, 기획서 13-6). 법률 확인 필요.
        private const string RefundNotice = "사용하지 않은 유료 아이템은\n7일 안에 환불받을 수 있어요";

        // shortcut: 카드 높이에 맞춰 최근 8줄만 보여요. 상품이 늘면 목록 화면으로 옮겨요.
        private const int HistoryLines = 8;

        /// <summary>
        /// 상점 카드: 결제 옷마다 버튼 하나, 그 아래 [환생석·코인 받기][구매 내역][구매 복원][옷장 열기][닫기]예요. restore가 null이면
        /// 스토어가 없는 것이에요.
        /// </summary>
        // shortcut: 카드 버튼은 8개이고 높이도 거의 찼어요. 결제 옷이 셋이 되면 목록 화면으로 옮겨요.
        public static WorkCardData Shop(IEnumerable<OutfitData> products, Action<OutfitData> open, Action ads,
            Action history, Action restore, Action closet, Action close, bool canSave = true)
        {
            var buttons = new List<CardButton>();
            foreach (OutfitData outfit in products)
            {
                OutfitData picked = outfit;
                buttons.Add(Button(outfit.name, () => open(picked), ButtonKind.Primary));
            }

            buttons.Add(Button("환생석·코인 받기", ads));
            buttons.Add(Button("구매 내역", history));
            buttons.Add(RestoreButton(restore, canSave));
            buttons.Add(Button("옷장 열기", closet));
            buttons.Add(Button("닫기", close));
            string pay = restore == null ? "유료 상품 결제는 준비 중이에요" : "지금은 시험 결제라 돈이 안 나가요";
            return new WorkCardData
            {
                Title = "상점", Message = "코인 옷은 옷장에서 살 수 있어요\n" + pay, Buttons = buttons,
            };
        }

        // 저장할 수 없으면 구매처럼 복원도 안 해요. 되살린 옷이 앱을 끄면 사라져요.
        private static CardButton RestoreButton(Action restore, bool canSave)
        {
            string label = restore == null ? "구매 복원 · " + Preparing
                : canSave ? "구매 복원" : "지금은 복원할 수 없어요";
            CardButton button = Button(label, restore);
            button.Enabled = restore != null && canSave;
            return button;
        }

        /// <summary>
        /// 구매 버튼의 글자와 누를 수 있는지예요. 지금 못 입는 옷은 팔지 않고 (결정 606), 저장할 수 없으면 팔지 않아요.
        /// </summary>
        public static (string label, bool enabled) BuyButton(OutfitData outfit, Closet closet, string gender,
            string stage, bool hasStore, bool canSave)
        {
            if (closet.Owns(outfit.id))
            {
                return ("이미 가졌어요", false);
            }

            if (!hasStore)
            {
                return (Preparing, false);
            }

            if (!Wardrobe.Fits(outfit, gender, stage))
            {
                return (ClosetView.FromWhen(outfit, gender, stage), false);
            }

            return canSave ? ("사기", true) : ("지금은 살 수 없어요", false);
        }

        /// <summary>
        /// 상품 카드: 옷 그림, 받는 것, 가격 칸(price가 없으면 비움), 7일 환불 안내, [구매][뒤로]예요.
        /// </summary>
        public static WorkCardData Product(OutfitData outfit, string price, (string label, bool enabled) buy,
            string note, Action pay, Action back, Action<CharacterRig> dress)
        {
            CardButton button = Button(buy.label, pay, ButtonKind.Primary);
            button.Enabled = buy.enabled;
            string head = string.IsNullOrEmpty(note) ? string.Empty : note + "\n";
            return new WorkCardData
            {
                Title = outfit.name,
                Message = head + "받는 것: 옷 한 벌\n한 번 사면 다음 인생에도 남아요\n"
                    + $"{ClosetView.StagesOf(outfit)}에 입어요\n가격: {price}\n{RefundNotice}",
                Buttons = new List<CardButton> { button, Button("뒤로", back) },
                Dress = dress,
            };
        }

        /// <summary>광고 제거와 묶음의 구매 버튼 글자와 누를 수 있는지예요. 묶음은 owned가 늘 false예요.</summary>
        public static (string label, bool enabled) PlainButton(bool owned, bool hasStore, bool canSave)
        {
            if (owned)
            {
                return ("이미 가졌어요", false);
            }

            return !hasStore ? (Preparing, false) : canSave ? ("사기", true) : ("지금은 살 수 없어요", false);
        }

        /// <summary>광고 제거 상품 카드 (명세서 8-2, 결정 735): 받는 양과 횟수는 광고를 볼 때와 같아요.</summary>
        public static WorkCardData RemoveAds(string price, (string label, bool enabled) buy, string note, Action pay,
            Action back)
        {
            CardButton button = Button(buy.label, pay, ButtonKind.Primary);
            button.Enabled = buy.enabled;
            string head = string.IsNullOrEmpty(note) ? string.Empty : note + "\n";
            return new WorkCardData
            {
                Title = RemoveAdsName,
                Message = head + "광고를 보지 않고 보상을 받아요\n받는 양과 하루 횟수는 그대로예요\n"
                    + $"한 번 사면 다음 인생에도 남아요\n가격: {price}\n{RefundNotice}",
                Buttons = new List<CardButton> { button, Button("뒤로", back) },
            };
        }

        /// <summary>묶음 목록 카드 (결정 739): 묶음마다 버튼 하나와 [뒤로]예요. 가격은 다음 카드에 있어요.</summary>
        public static WorkCardData Packs(Action<CurrencyPack> open, Action back)
        {
            List<CardButton> buttons = CurrencyPacks.All
                .Select(pack => Button(pack.Name, () => open(pack), ButtonKind.Primary)).ToList();
            buttons.Add(Button("뒤로", back));
            return new WorkCardData
            {
                Title = "묶음 사기", Message = "환생석은 다음 인생을 고를 때\n코인은 옷을 살 때 써요", Buttons = buttons,
            };
        }

        /// <summary>묶음을 산 직후의 줄.</summary>
        public static string PackThanks(CurrencyPack pack) => $"받았어요! {pack.Name}";

        /// <summary>묶음 상품 카드: 받는 것, 가격 칸, 7일 환불 안내, [사기][뒤로]예요.</summary>
        public static WorkCardData Pack(CurrencyPack pack, string price, (string label, bool enabled) buy, string note,
            Action pay, Action back)
        {
            CardButton button = Button(buy.label, pay, ButtonKind.Primary);
            button.Enabled = buy.enabled;
            string head = string.IsNullOrEmpty(note) ? string.Empty : note + "\n";
            return new WorkCardData
            {
                Title = pack.Name,
                Message = head + $"받는 것: {pack.Name}\n쓰면 없어지고 구매 복원이 안 돼요\n가격: {price}\n{RefundNotice}",
                Buttons = new List<CardButton> { button, Button("뒤로", back) },
            };
        }

        /// <summary>첫 결제 전에 한 번 묻는 카드예요 (기획서 13-6, 결정 755). 답은 저장하지 않아요. 법률 확인 필요.</summary>
        public static WorkCardData AskAge(Action adult, Action minor, Action cancel) => new WorkCardData
        {
            Title = "처음 결제하기 전에",
            Message = "만 19세 이상인가요?\n스토어에서 결제 비밀번호를 켜 두면\n실수로 사는 것을 막을 수 있어요",
            Buttons = new List<CardButton>
            {
                Button("만 19세 이상이에요", adult, ButtonKind.Primary), Button("만 19세 미만이에요", minor),
                Button("취소", cancel),
            },
        };

        /// <summary>미성년자에게 보호자 동의를 묻는 카드예요 (기획서 13-6, 결정 755).</summary>
        public static WorkCardData AskGuardian(Action agreed, Action cancel) => new WorkCardData
        {
            Title = "보호자 동의",
            Message = "보호자에게 먼저 물어봐 주세요\n동의 없이 한 결제는 취소할 수 있어요",
            Buttons = new List<CardButton>
            {
                Button("동의를 받았어요", agreed, ButtonKind.Primary), Button("취소", cancel),
            },
        };

        /// <summary>구매 내역 카드: 최근 것부터 "날짜 · 이름"이에요.</summary>
        public static WorkCardData History(IReadOnlyList<PurchaseData> purchases, Wardrobe wardrobe, Action back)
        {
            string lines = string.Join("\n", purchases.Reverse().Take(HistoryLines).Select(done =>
                $"{Day(done.bought_at)} · {NameOf(done.product_id, wardrobe)}"));
            return Notice("구매 내역", lines.Length > 0 ? lines : "아직 산 것이 없어요", back);
        }

        /// <summary>구매 복원 결과 카드예요.</summary>
        public static WorkCardData Restored(int count, Action back) => Notice("구매 복원",
            count > 0 ? $"구매한 것 {count}개를 되살렸어요" : "새로 되살릴 구매가 없어요", back);

        private static string NameOf(string product, Wardrobe wardrobe) => product == Purchases.RemoveAds
            ? RemoveAdsName
            : CurrencyPacks.Find(product)?.Name ?? wardrobe?.FindProduct(product)?.name ?? product;

        private static string Day(long utcMs) => DateTimeOffset.FromUnixTimeMilliseconds(utcMs).ToLocalTime()
            .ToString("yyyy.MM.dd", CultureInfo.InvariantCulture);

        private static WorkCardData Notice(string title, string message, Action back) => new WorkCardData
        {
            Title = title, Message = message, Buttons = new List<CardButton> { Button("뒤로", back) },
        };

        private static CardButton Button(string label, Action click, ButtonKind kind = ButtonKind.Secondary)
        {
            CardButton button = WorkEventPresenter.Button(label, click);
            button.Kind = kind;
            return button;
        }
    }
}
