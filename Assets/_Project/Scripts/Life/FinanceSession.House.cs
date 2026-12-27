namespace NthLife.Life
{
    /// <summary>집 사기 미리보기예요: 집값, 계약금, 대출, 월 상환액, 금리, 살 수 있는지 (인생 초안 4-2, 결정 460, 초안).</summary>
    public sealed class HousePurchase
    {
        public HousePurchase(long price, long down, long loan, long monthly, double rate, bool canBuy)
        {
            Price = price;
            Down = down;
            Loan = loan;
            Monthly = monthly;
            Rate = rate;
            CanBuy = canBuy;
        }

        /// <summary>집값(원).</summary>
        public long Price { get; }

        /// <summary>계약금(원). 집값의 30%예요.</summary>
        public long Down { get; }

        /// <summary>빌리는 돈(원). 집값의 70%예요.</summary>
        public long Loan { get; }

        /// <summary>월 상환액(원).</summary>
        public long Monthly { get; }

        /// <summary>연 금리예요 (지금 신용 등급 기준).</summary>
        public double Rate { get; }

        /// <summary>지금 살 수 있는지 (한 채만, 계약금을 낼 돈이 있어야 해요).</summary>
        public bool CanBuy { get; }
    }

    /// <summary>집 팔기 미리보기예요: 집값, 남은 대출, 세금, 받는 돈, 팔 수 있는지 (인생 초안 4-2, 초안).</summary>
    public sealed class HouseSale
    {
        public HouseSale(long price, long loanLeft, long tax, long receive, bool canSell)
        {
            Price = price;
            LoanLeft = loanLeft;
            Tax = tax;
            Receive = receive;
            CanSell = canSell;
        }

        /// <summary>집값(원).</summary>
        public long Price { get; }

        /// <summary>갚아야 할 남은 대출(원).</summary>
        public long LoanLeft { get; }

        /// <summary>세금(원). 차익의 20%이고 손해면 0이에요.</summary>
        public long Tax { get; }

        /// <summary>집값 - 남은 대출 - 세금 (원).</summary>
        public long Receive { get; }

        /// <summary>
        /// 지금 팔 수 있는지예요. 받는 돈이 음수여도(대출이 집값보다 큼) 가진 돈으로 메우면 돼요 (가진 돈 + 받는 돈이 0 이상).
        /// </summary>
        public bool CanSell { get; }
    }

    /// <summary>
    /// 돈 세션의 집 사기·팔기예요 (H15, 결정 460·462, 인생 초안 4-2). 안 되는 일은 false나 null을 돌려주고 아무것도 안 바꿔요.
    /// 값은 모두 초안이에요.
    /// </summary>
    public sealed partial class FinanceSession
    {
        /// <summary>
        /// 지금 집을 산다면 얼마인지 미리 봐요. 아무것도 바꾸지 않아요. 막내가 2세가 되기 전이면 금리가 1.0%p 낮아요
        /// (신생아 특례, 인생 초안 4-2, 결정 480).
        /// </summary>
        public HousePurchase PreviewPurchase()
        {
            long price = Housing.House.Price;
            long loan = price * HousingRules.LoanPercent / 100;
            long down = price - loan;
            double rate = HousingRules.RateFor(Housing.Credit.Grade) - NewbornCut;
            long monthly = HomeLoan.MonthlyPayment(loan, rate, HousingRules.LoanMonths);
            // 맡긴 보증금을 돌려받고 전세 대출을 갚은 뒤 가진 돈으로 계약금을 낼 수 있어야 해요.
            long cash = _school.Money + Housing.Deposit - Housing.LoanBalance;
            bool canBuy = Housing.Stage != HomeStage.Owned && cash >= down;
            return new HousePurchase(price, down, loan, monthly, rate, canBuy);
        }

        /// <summary>집을 사요. 못 사면 false이고 아무것도 안 바꿔요. 사면 [집 쉬기] 회복 배율도 내 집 값으로 바뀌어요.</summary>
        public bool BuyHouse()
        {
            HousePurchase purchase = PreviewPurchase();
            if (!purchase.CanBuy)
            {
                return false;
            }

            _school.AddMoney(Housing.BuyHome(purchase.Price, purchase.Loan, NewbornCut));
            ApplyRestBonus();
            return true;
        }

        /// <summary>가구를 하나 사요. 이미 있거나 돈이 모자라면 false이고 아무것도 안 바꿔요 (결정 231).</summary>
        public bool BuyFurniture(Furniture item)
        {
            long price = HousingRules.FurniturePrice[(int)item];
            if (Housing.Has(item) || _school.Money < price)
            {
                return false;
            }

            Housing.Place(item);
            _school.AddMoney(-price);
            ApplyRestBonus();
            return true;
        }

        // 주택 대출 금리에서 뺄 신생아 특례예요 (전세 대출은 그대로).
        private double NewbornCut => Family.HasNewborn(_school.SlotsDone) ? FamilyRules.NewbornRateCut : 0;

        /// <summary>지금 집을 판다면 얼마를 받는지 미리 봐요. 내 집이 아니면 null이에요.</summary>
        public HouseSale PreviewSale()
        {
            if (Housing.Stage != HomeStage.Owned)
            {
                return null;
            }

            long price = Housing.House.Price;
            long left = Housing.LoanBalance;
            long tax = HouseMarket.SaleTax(price, Housing.BoughtPrice);
            long receive = price - left - tax;
            return new HouseSale(price, left, tax, receive, _school.Money + receive >= 0);
        }

        /// <summary>
        /// 집을 팔아요. 내 집이 아니거나 팔 수 없으면(<see cref="HouseSale.CanSell"/>, 대출이 집값보다 커서 가진 돈이 음수가
        /// 되는 경우) false예요. 팔면 원룸에 살고 회복 배율도 바뀌어요.
        /// </summary>
        public bool SellHouse()
        {
            HouseSale sale = PreviewSale();
            if (sale == null || !sale.CanSell)
            {
                return false;
            }

            _school.AddMoney(sale.Receive);
            Housing.SellHome();
            ApplyRestBonus();
            return true;
        }
    }
}
