using System;
using System.Collections.Generic;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// [돈] 메뉴 [집] 탭 줄이에요: 지금 사는 곳, 이사 또는 집 사기·팔기, 대출, 청년월세, 신용, 인테리어
    /// (구현계획_주거 H10·H15, 결정 231·434·457·460).
    /// 글자는 모두 초안이에요. 월세·관리비는 보여 주기만 하고 따로 빼지 않아요 (결정 435).
    /// </summary>
    public sealed partial class MoneyPresenter
    {
        private static readonly HomeStage[] s_movable =
        {
            HomeStage.Parents, HomeStage.OneRoom, HomeStage.Officetel, HomeStage.Jeonse,
        };

        private static readonly Furniture[] s_furniture = { Furniture.Bed, Furniture.Sofa, Furniture.Lamp };

        private void HouseRows(MoneyMenuData data, MoneyActions a)
        {
            HousingLedger housing = _finance.Housing;
            data.Rows.Add(Row(CurrentText(housing.Stage)));
            if (housing.Stage == HomeStage.Owned)
            {
                OwnedRows(data, a);
            }
            else
            {
                RentRows(data, a);
            }

            CreditGrade credit = housing.Credit;
            data.Rows.Add(Row($"신용 {credit.Grade}등급 · 제때 갚은 달 {credit.Streak}/{HousingRules.OnTimeMonths}"));
            data.Rows.Add(FurnitureRow(housing, a));
            data.Notice = $"월세·관리비는 생활비(월급의 {WorkRules.LivingPercent}%) 안에서 나가요\n{UiText.PolicyNotice}";
        }

        // 가구 셋이에요. 산 것은 "있음"으로 끄고, 돈이 모자라면 꺼요 (결정 231).
        private MoneyRow FurnitureRow(HousingLedger housing, MoneyActions a)
        {
            var buttons = new List<CardButton>();
            foreach (Furniture item in s_furniture)
            {
                Furniture pick = item;
                long price = HousingRules.FurniturePrice[(int)item];
                bool has = housing.Has(item);
                string label = $"{UiText.FurnitureName(item)} {(has ? "있음" : UiText.Number(price) + "원")}";
                buttons.Add(Gated(label, () => a.BuyFurniture(pick), !has && _school.Money >= price));
            }

            return Row($"인테리어 · 하나마다 쉬기 회복 +{HousingRules.FurnitureRestPercent}%", buttons.ToArray());
        }

        // 본가·월세·전세: 이사 버튼, 청년월세, 전세 대출, 집값과 [사기].
        private void RentRows(MoneyMenuData data, MoneyActions a)
        {
            HousingLedger housing = _finance.Housing;
            data.Rows.Add(Row(MoveText(housing), MoveButtons(housing, a)));
            if (SubsidyShown(housing))
            {
                data.Rows.Add(Row($"청년월세 지원 남은 {housing.SubsidyLeft}달 {UiText.BaseYear}"));
            }

            AddLoanRow(data, housing);
            AddLivingRow(data, a);
            AddShopRow(data, a);
            data.Rows.Add(BuyRow(a));
        }

        // 내 집: 집값·산 값과 [팔기], 대출 줄, 이사 안내. 이사 버튼은 없어요: 내 집에서는 팔아야 이사해요 (H8 예외).
        private void OwnedRows(MoneyMenuData data, MoneyActions a)
        {
            HousingLedger housing = _finance.Housing;
            HouseSale sale = _finance.PreviewSale();
            string price = $"집값 {UiText.Number(sale.Price)}원 · 산 값 {UiText.Number(housing.BoughtPrice)}원";
            data.Rows.Add(Row(price, Gated("팔기", a.SellHouse, sale.CanSell)));
            AddLoanRow(data, housing);
            AddLivingRow(data, a);
            AddShopRow(data, a);
            data.Rows.Add(Row(sale.CanSell ? "팔아야 이사할 수 있어요" : "받는 돈이 모자라서 못 팔아요"));
        }

        // 대출이 있으면 남은 돈과 이번 달 낼 돈이에요. 내 집이면 대출이 없을 때 "대출 없어요"도 보여요.
        private static void AddLoanRow(MoneyMenuData data, HousingLedger housing)
        {
            if (housing.Loan != null)
            {
                string left = UiText.Number(housing.LoanBalance);
                data.Rows.Add(Row($"대출 남은 {left}원 · 월 {UiText.Number(housing.Loan.Due)}원"));
            }
            else if (housing.Stage == HomeStage.Owned)
            {
                data.Rows.Add(Row("대출 없어요"));
            }
        }

        // 생활비 대출이 열려 있으면 남은 빚·월 납입액과 먼저 갚기 버튼이에요 (결정 553). 버튼은 그 금액과 남은 빚 중 작은 만큼을
        // 갚고, 가진 돈이 그만큼 안 되면 꺼요 (구현계획_노후생활비후속 C6). 먼저 갚아도 월 납입액은 그대로예요.
        private void AddLivingRow(MoneyMenuData data, MoneyActions a)
        {
            LivingLoan loan = _finance.LivingLoan;
            if (!loan.IsOpen)
            {
                return;
            }

            long left = loan.Balance;
            string text = $"생활비 대출 남은 {UiText.Number(left)}원 · 월 {UiText.Number(loan.Due)}원";
            data.Rows.Add(Row(text, PayButtons(left, a.PayLiving)));
        }

        // 장사하지 않는 동안 남은 가게 빚이에요 (결정 672·694, 93차 676). 가게 빚을 먼저, 그다음 창업 대출을 갚아요.
        private void AddShopRow(MoneyMenuData data, MoneyActions a)
        {
            if (ShopOwed > 0)
            {
                string text = $"가게 빚 남은 {UiText.Number(ShopOwed)}원";
                data.Rows.Add(Row(text, PayButtons(ShopOwed, a.PayShop)));
            }
        }

        private CardButton[] PayButtons(long left, Action<long> pay) => new[]
        {
            PayButton("100만", 1_000_000L, left, pay), PayButton("1,000만", 10_000_000L, left, pay),
            PayButton("전부", left, left, pay),
        };

        private CardButton PayButton(string label, long amount, long left, Action<long> pay)
        {
            long part = Math.Min(amount, left);
            return WorkEventPresenter.Button(label, () => pay(part), _school.Money >= part);
        }

        // 집값과 계약금, [사기] (계약금이 모자라면 꺼요). 누르면 카드가 떠요.
        private MoneyRow BuyRow(MoneyActions a)
        {
            HousePurchase p = _finance.PreviewPurchase();
            string text = $"집값 {UiText.Number(p.Price)}원 · 계약금 {UiText.Number(p.Down)}원";
            return Row(text, Gated("사기", a.BuyHouse, p.CanBuy));
        }

        // "지금 오피스텔 · 매달 800,000원(생활비 안) · 쉬기 회복 +5%", 내 집은 "지금 내 집 · 관리비 200,000원(생활비 안) · …"
        private static string CurrentText(HomeStage stage)
        {
            int cost = HousingRules.MonthlyCost[(int)stage];
            string word = stage == HomeStage.Owned ? "관리비" : "매달";
            string text = $"지금 {UiText.HomeStageName(stage)} · {word} {UiText.Number(cost)}원"
                + (cost > 0 ? "(생활비 안)" : string.Empty);
            string effect = UiText.HomeEffect(stage);
            return effect.Length > 0 ? text + " · " + effect : text;
        }

        private static string MoveText(HousingLedger housing)
        {
            return housing.Deposit > 0
                ? $"이사 · 맡긴 보증금 {UiText.Number(housing.Deposit)}원은 나갈 때 돌려받아요"
                : "이사 · 보증금은 나갈 때 돌려받아요";
        }

        // 지금 사는 곳과 내 집을 빼고, 보증금이 모자라면 꺼요 (내 집은 구매로만이에요, 결정 457).
        private CardButton[] MoveButtons(HousingLedger housing, MoneyActions a)
        {
            var buttons = new List<CardButton>();
            foreach (HomeStage stage in s_movable)
            {
                if (stage != housing.Stage)
                {
                    HomeStage to = stage;
                    bool can = housing.CanMoveTo(to, _school.Money);
                    buttons.Add(Gated(MoveLabel(housing, to), () => a.Move(to), can));
                }
            }

            return buttons.ToArray();
        }

        private static string MoveLabel(HousingLedger housing, HomeStage stage)
        {
            long deposit = housing.MyNeed(stage); // 배우자가 보탠 몫은 빼요 (결정 470)
            string name = UiText.HomeStageName(stage);
            return deposit > 0 ? $"{name} · 보증금 {UiText.Number(deposit)}원" : name;
        }

        // 청년월세는 월세 사는 나이(19~34세)에 남은 달이 있을 때만 보여요 (결정 463).
        private bool SubsidyShown(HousingLedger housing)
        {
            bool inAge = _school.Age >= HousingRules.SubsidyMinAge && _school.Age <= HousingRules.SubsidyMaxAge;
            return inAge && housing.SubsidyLeft > 0;
        }
    }
}
