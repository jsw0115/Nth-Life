using System.Collections.Generic;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// [돈] 메뉴 [집] 탭 줄이에요: 지금 사는 곳, 이사, 청년월세, 신용, 인테리어 자리 (구현계획_주거 H10, 결정 434·457).
    /// 글자는 모두 초안이에요. 월세·관리비는 보여 주기만 하고 따로 빼지 않아요 (결정 435).
    /// </summary>
    public sealed partial class MoneyPresenter
    {
        private static readonly HomeStage[] s_movable =
        {
            HomeStage.Parents, HomeStage.OneRoom, HomeStage.Officetel, HomeStage.Jeonse,
        };

        private void HouseRows(MoneyMenuData data, MoneyActions a)
        {
            HousingLedger housing = _finance.Housing;
            data.Rows.Add(Row(CurrentText(housing.Stage)));
            data.Rows.Add(Row(MoveText(housing), MoveButtons(housing, a)));
            if (SubsidyShown(housing))
            {
                data.Rows.Add(Row($"청년월세 지원 남은 {housing.SubsidyLeft}달"));
            }

            CreditGrade credit = housing.Credit;
            data.Rows.Add(Row($"신용 {credit.Grade}등급 · 제때 갚은 달 {credit.Streak}/{HousingRules.OnTimeMonths}"));
            data.Rows.Add(Row("인테리어 · 나중에 열려요"));
            data.Notice = $"월세·관리비는 생활비(월급의 {WorkRules.LivingPercent}%) 안에서 나가요";
        }

        // "지금 오피스텔 · 매달 800,000원(생활비 안) · 쉬기 회복 +5%"
        private static string CurrentText(HomeStage stage)
        {
            int cost = HousingRules.MonthlyCost[(int)stage];
            string text = $"지금 {UiText.HomeStageName(stage)} · 매달 {UiText.Number(cost)}원"
                + (cost > 0 ? "(생활비 안)" : string.Empty);
            string effect = UiText.HomeEffect(stage);
            return effect.Length > 0 ? text + " · " + effect : text;
        }

        private static string MoveText(HousingLedger housing)
        {
            return housing.Deposit > 0
                ? $"이사 · 맡긴 보증금 {UiText.ManEok(housing.Deposit)}은 나갈 때 돌려받아요"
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
                    buttons.Add(WorkEventPresenter.Button(MoveLabel(to), () => a.Move(to), can));
                }
            }

            return buttons.ToArray();
        }

        private static string MoveLabel(HomeStage stage)
        {
            long deposit = HousingRules.Deposit[(int)stage];
            string name = UiText.HomeStageName(stage);
            return deposit > 0 ? $"{name} · 보증금 {UiText.ManEok(deposit)}" : name;
        }

        // 청년월세는 월세 사는 나이(19~34세)에 남은 달이 있을 때만 보여요 (결정 463).
        private bool SubsidyShown(HousingLedger housing)
        {
            bool inAge = _school.Age >= HousingRules.SubsidyMinAge && _school.Age <= HousingRules.SubsidyMaxAge;
            return inAge && housing.SubsidyLeft > 0;
        }
    }
}
