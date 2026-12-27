using System;
using System.Collections.Generic;
using System.Globalization;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>[돈] 메뉴의 탭 넷이에요 (SB-11, 구현계획_돈메뉴 M1·M2).</summary>
    public enum MoneyTab
    {
        /// <summary>[집]. 사는 곳·이사·신용 (구현계획_주거 H10).</summary>
        House,

        /// <summary>예금과 청년미래적금.</summary>
        Saving,

        /// <summary>주식.</summary>
        Stock,

        /// <summary>행운 복권.</summary>
        Lottery,
    }

    /// <summary>[돈] 메뉴의 줄 하나예요: 글자, 버튼(최대 5개), 그래프(주식 탭의 고른 기업 줄에만).</summary>
    public sealed class MoneyRow
    {
        /// <summary>줄 글자. 비면 글자 줄을 감춰요.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>줄의 버튼들 (최대 5개). 없으면 버튼 줄을 감춰요.</summary>
        public List<CardButton> Buttons { get; set; } = new List<CardButton>();

        /// <summary>true면 글자를 버튼 왼쪽 같은 줄에 둬요 (업종 줄). false면 글자가 버튼 위 줄이에요.</summary>
        public bool Inline { get; set; }

        /// <summary>그래프 막대 값(달말 가격, 처음 가격부터). 그래프가 없는 줄은 null이에요.</summary>
        public long[] Bars { get; set; }
    }

    /// <summary>[돈] 메뉴에 보여 줄 값이에요: 머리 3줄, 탭, 줄 목록(최대 8줄), 고지.</summary>
    public sealed class MoneyMenuData
    {
        /// <summary>"가진 돈 82,400,000원".</summary>
        public string Cash { get; set; } = string.Empty;

        /// <summary>"순자산 141,000,000원 · 신용 3등급".</summary>
        public string NetWorth { get; set; } = string.Empty;

        /// <summary>"파이어족까지 1.4억 / 5억".</summary>
        public string FireText { get; set; } = string.Empty;

        /// <summary>파이어족 막대가 찬 정도 (0~1).</summary>
        public float FireFill { get; set; }

        /// <summary>지금 탭.</summary>
        public MoneyTab Tab { get; set; }

        /// <summary>줄 목록.</summary>
        public List<MoneyRow> Rows { get; set; } = new List<MoneyRow>();

        /// <summary>맨 아래 고지 (주식 탭의 투자 조언 아님, 복권 탭의 LOTTO-01). 없으면 빈 글자예요.</summary>
        public string Notice { get; set; } = string.Empty;
    }

    /// <summary>[돈] 메뉴 버튼이 부르는 일들이에요. 컨트롤러가 채우고, 안 채운 것은 아무 일도 안 해요.</summary>
    public sealed class MoneyActions
    {
        /// <summary>예금에 넣어요 (원).</summary>
        public Action<long> Put { get; set; } = amount => { };

        /// <summary>예금에서 빼요 (원).</summary>
        public Action<long> Take { get; set; } = amount => { };

        /// <summary>청년미래적금에 들어요 (월 납입액, 원).</summary>
        public Action<int> Join { get; set; } = monthly => { };

        /// <summary>적금을 해지해요.</summary>
        public Action Cancel { get; set; } = () => { };

        /// <summary>주식 기업을 골라요 (0~9).</summary>
        public Action<int> Select { get; set; } = stock => { };

        /// <summary>고른 기업을 그 금액(원)어치 사요.</summary>
        public Action<long> Buy { get; set; } = budget => { };

        /// <summary>고른 기업을 팔아요. false는 절반(<see cref="MoneyPresenter.HalfShares"/>), true는 모두예요.</summary>
        public Action<bool> SellHalfOrAll { get; set; } = all => { };

        /// <summary>경제 신문을 켜거나 꺼요 (true가 구독).</summary>
        public Action<bool> Newspaper { get; set; } = on => { };

        /// <summary>복권을 한 장 사요.</summary>
        public Action Ticket { get; set; } = () => { };

        /// <summary>그 단계로 이사해요 ([집] 탭, 결정 457).</summary>
        public Action<HomeStage> Move { get; set; } = stage => { };

        /// <summary>집 사기 카드를 띄워요 ([집] 탭의 [사기], 결정 460).</summary>
        public Action BuyHouse { get; set; } = () => { };

        /// <summary>집 팔기 카드를 띄워요 ([집] 탭의 [팔기]).</summary>
        public Action SellHouse { get; set; } = () => { };

        /// <summary>가구를 하나 사요 ([집] 탭, 결정 231).</summary>
        public Action<Furniture> BuyFurniture { get; set; } = item => { };

        /// <summary>생활비 대출을 그 금액(원)만큼 먼저 갚아요 ([집] 탭, 결정 553). 남은 빚보다 많으면 빚만큼만 갚아요.</summary>
        public Action<long> PayLiving { get; set; } = amount => { };

        /// <summary>[가게 빚 갚기]예요 (결정 672).</summary>
        public Action<long> PayShop { get; set; } = amount => { };
    }

    /// <summary>
    /// [돈] 메뉴(SB-11)에 보여 줄 값을 만들어요. 값은 읽기만 해요: 버튼을 누르면 <see cref="MoneyActions"/>를 부르고,
    /// 돈이 바뀌는 일은 컨트롤러가 FinanceSession에 시켜요. 글자는 모두 초안이에요 (구현계획_돈메뉴 Task 5).
    /// 탭마다 줄을 만드는 코드는 MoneyPresenter.Saving.cs(예금·적금), MoneyPresenter.Stock.cs(주식),
    /// MoneyPresenter.Lottery.cs(복권)에 있어요.
    /// </summary>
    public sealed partial class MoneyPresenter
    {
        /// <summary>메뉴 줄 칸 수 (주식 탭이 가장 많은 8줄).</summary>
        public const int MaxRows = 8;

        /// <summary>줄마다 버튼 칸 수.</summary>
        public const int MaxRowButtons = 5;

        private const string StockNotice = "게임 속 투자는 실제 투자 조언이 아니에요";

        private readonly SchoolLifeSession _school;
        private readonly FinanceSession _finance;
        private readonly Func<long> _loanBalance;
        private int _selectedStock;

        /// <summary>세션들과 학자금 잔액을 알려 주는 함수를 받아 만들어요.</summary>
        public MoneyPresenter(SchoolLifeSession school, FinanceSession finance, Func<long> loanBalance)
        {
            _school = school ?? throw new ArgumentNullException(nameof(school));
            _finance = finance ?? throw new ArgumentNullException(nameof(finance));
            _loanBalance = loanBalance ?? throw new ArgumentNullException(nameof(loanBalance));
        }

        /// <summary>
        /// true면 취준 해 메뉴예요 (결정 549·550): 예금 빼기·주식 팔기·생활비 대출 갚기와 기업 고르기만 켜고, 새로 사거나 들거나
        /// 옮기는 버튼은 모두 꺼요. 꺼야 하는 버튼은 <see cref="Gated"/>로 만들어서 이 깃발 하나로 꺼져요.
        /// </summary>
        public bool Restricted { get; set; }

        /// <summary>[가게 빚 갚기] 줄에 보일 남은 가게 빚이에요. 0이면 줄이 없어요 (결정 672).</summary>
        public long ShopOwed { get; set; }

        /// <summary>주식 탭에서 골라 둔 기업 (0~9). 소문 카드의 [사러 가기]가 바꿔요.</summary>
        public int SelectedStock
        {
            get => _selectedStock;
            set => _selectedStock = Math.Max(0, Math.Min(FinanceRules.StockCount - 1, value));
        }

        /// <summary>절반 팔기가 파는 주 수: 가진 수의 절반을 올려요 (1주만 있어도 팔 수 있게, 제안).</summary>
        public static int HalfShares(int shares) => (shares + 1) / 2;

        /// <summary>그 탭의 메뉴 값을 만들어요. 머리 3줄은 모든 탭이 같아요 (M3).</summary>
        public MoneyMenuData Menu(MoneyTab tab, MoneyActions actions)
        {
            MoneyMenuData data = Header(tab);
            RowsFor(tab)(data, actions ?? new MoneyActions());
            return data;
        }

        private Action<MoneyMenuData, MoneyActions> RowsFor(MoneyTab tab)
        {
            switch (tab)
            {
                case MoneyTab.Saving: return SavingRows;
                case MoneyTab.Stock: return StockRows;
                case MoneyTab.Lottery: return LotteryRows;
                default: return HouseRows;
            }
        }

        private MoneyMenuData Header(MoneyTab tab)
        {
            long loan = _loanBalance();
            long net = _finance.NetWorth(loan);
            return new MoneyMenuData
            {
                Cash = $"가진 돈 {UiText.Number(_school.Money)}원",
                NetWorth = $"순자산 {UiText.Number(net)}원 · 신용 {_finance.Housing.Credit.Grade}등급",
                FireText = FireText(net),
                FireFill = (float)_finance.FireProgress(loan),
                Tab = tab,
            };
        }

        // 파이어족은 45세까지라(결정 121) 그 뒤에는 빈 글자예요. 화면이 막대까지 감춰요 (게시판 78).
        private string FireText(long net) => _school.Age > EndingRules.FireMaxAge ? string.Empty
            : $"파이어족까지 {UiText.Eok(net)} / {UiText.Eok(FinanceRules.FireGoal)} · {EndingRules.FireMaxAge}세까지";

        // 취준 해 메뉴(Restricted)에서 꺼지는 버튼이에요. 평소에는 enabled 그대로예요.
        private CardButton Gated(string label, Action click, bool enabled = true)
        {
            return WorkEventPresenter.Button(label, click, enabled && !Restricted);
        }

        private static MoneyRow Row(string text, params CardButton[] buttons)
        {
            return new MoneyRow { Text = text, Buttons = new List<CardButton>(buttons) };
        }

        // 10만, 100만, 1,000만 (원 → "10만").
        private static string Man(long won) => UiText.Number(won / 10_000L) + "만";
    }
}
