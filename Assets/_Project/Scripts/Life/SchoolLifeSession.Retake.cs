using NthLife.DataModels;

namespace NthLife.Life
{
    // 재수 학원비예요 (결정 729, 인생 초안 2-2). 재수 해의 공부 보기는 원래 비용 대신 학원비를 내고, 돈이 모자라면 독학이라
    // 돈은 안 들고 효과는 절반이에요. 읽어 온 보기 표는 바꾸지 않아요. 자퇴생의 [한 해 더]는 재수가 아니에요 (결정 720·724).
    public sealed partial class SchoolLifeSession
    {
        /// <summary>재수 학원비(원, 초안)예요. 다른 비용처럼 칸 날수에 비례해 내요 (결정 390).</summary>
        public const int RetakeTuition = 1000000;

        /// <summary>한 해 내내 공부할 때의 학원비(원)예요. 한 해 몫은 비용의 3배예요 (결정 390).</summary>
        public const int RetakeYearTuition = RetakeTuition * SlotWeight.BaseSlots;

        private const int SelfStudyDivisor = 2;
        private const string StudyCategory = "study";

        /// <summary>지금 칸에 그 보기를 하는 비용(원)이에요. 칸 날수로 나누기 전 값이에요.</summary>
        public int CostOf(ChoiceData choice) => CostAt(choice, SlotInYear);

        /// <summary>지금 칸에 그 보기를 하는 효과예요. 독학이면 절반(0 쪽으로 버림)이에요.</summary>
        public GaugeValues EffectsOf(ChoiceData choice) =>
            IsSelfStudy(choice) ? choice.effects.DividedBy(SelfStudyDivisor) : choice.effects;

        /// <summary>지금 칸에 그 보기를 하면 독학인지 (재수 해의 공부 보기인데 학원비가 모자라요).</summary>
        public bool IsSelfStudy(ChoiceData choice) => NeedsTuition(choice) && !CanPayTuition(SlotInYear);

        /// <summary>지금 하는 공부가 독학인지. 칸 도중에 돈이 바뀌거나 저장했다 이어 해도 고를 때 정한 그대로예요.</summary>
        public bool StudyingAlone => IsAccruing && _planChoice != null && NeedsTuition(_planChoice) && _plan.Money == 0;

        private int CostAt(ChoiceData choice, int slotInYear) => !NeedsTuition(choice) ? choice.cost.money
            : CanPayTuition(slotInYear) ? RetakeTuition : 0;

        private bool NeedsTuition(ChoiceData choice) =>
            IsRetakeYear && TownStage == "retake" && choice.category == StudyCategory;

        private bool CanPayTuition(int slotInYear) => SlotWeight.CeilingMoney(RetakeTuition, slotInYear) <= Money;
    }
}
