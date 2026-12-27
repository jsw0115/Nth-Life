using NthLife.Core;

namespace NthLife.Life
{
    /// <summary>아이 성별이에요.</summary>
    public enum Sex
    {
        Girl,
        Boy,
    }

    /// <summary>
    /// 자녀 한 명이에요 (구현계획_가족 Task 6, 결정 447·480). 나이는 태어난 칸(<see cref="BornSlot"/>)부터 센 달력으로
    /// 구해요: 4칸이 1년이에요.
    /// </summary>
    public sealed class Child
    {
        private const int SlotsPerYear = 4;

        public Child(string name, Sex sex, int bornSlot, bool married = false, bool marryRolled = false)
        {
            Name = name;
            Sex = sex;
            BornSlot = bornSlot;
            Married = married;
            MarryRolled = marryRolled;
        }

        public string Name { get; }

        public Sex Sex { get; }

        /// <summary>태어난 때의 SlotsDone.</summary>
        public int BornSlot { get; }

        /// <summary>결혼했는지 (30세 굴림에서 이겼는지).</summary>
        public bool Married { get; private set; }

        /// <summary>30세 결혼 굴림을 이미 했는지. 굴림은 한 번만 해요.</summary>
        public bool MarryRolled { get; private set; }

        public int AgeAt(int slotsDone)
        {
            return (slotsDone - BornSlot) / SlotsPerYear;
        }

        /// <summary>
        /// 생일인 날(칸 안의 날 번호)이에요. 태어난 날짜는 저장하지 않아서 태어난 칸으로 정해요 (초안): 태어난 칸 첫 달의
        /// 2~20일이고, 20칸(5년) 터울이면 같은 날이에요.
        /// </summary>
        public int BirthdayInSlot => 1 + BornSlot * 7 % 20;

        /// <summary>오늘이 친구가 놀러 오는 생일인지. 아기와 어른 자녀에게는 안 와요 (게시판 3-3-7, 초안).</summary>
        public bool HasFriendOver(int slotsDone, int dayInSlot)
        {
            int age = AgeAt(slotsDone);
            return age >= FamilyRules.FriendFromAge && age < FamilyRules.FriendBelowAge
                && (slotsDone - BornSlot) % SlotsPerYear == 0 && dayInSlot == BirthdayInSlot;
        }

        /// <summary>그 칸의 월급날에 받는 부모급여예요. 0세 100만, 1세 50만, 그 뒤 0 (결정 437·480).</summary>
        public int Benefit(int slotsDone)
        {
            if (slotsDone < BornSlot)
            {
                return 0;
            }

            int age = AgeAt(slotsDone);
            return age == 0 ? FamilyRules.ParentBenefitAge0 : age == 1 ? FamilyRules.ParentBenefitAge1 : 0;
        }

        /// <summary>
        /// 칸이 끝날 때 한 칸마다 불러요. 8·17·20세가 되는 칸에 ChildAge, 30세가 되는 칸에 50%를 한 번 굴려 결혼하면
        /// Grandchild예요 (결정 447·480). 아니면 None이에요.
        /// </summary>
        public FamilyNote PassSlot(int slotsDone, IRandom random)
        {
            int slots = slotsDone - BornSlot;
            if (slots % SlotsPerYear == 0 && System.Array.IndexOf(FamilyRules.ChildCutAges, slots / SlotsPerYear) >= 0)
            {
                return FamilyNote.ChildAge;
            }

            if (MarryRolled || slots < FamilyRules.ChildMarryAge * SlotsPerYear)
            {
                return FamilyNote.None;
            }

            MarryRolled = true;
            Married = random.NextDouble() < FamilyRules.ChildMarryChance;
            return Married ? FamilyNote.Grandchild : FamilyNote.None;
        }
    }
}
