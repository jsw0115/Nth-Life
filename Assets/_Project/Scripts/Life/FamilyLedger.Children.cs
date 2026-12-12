using System;
using System.Collections.Generic;
using NthLife.Core;

namespace NthLife.Life
{
    /// <summary>자녀 쪽 장부예요 (구현계획_가족 Task 6, 결정 437·446·447·480). 저장은 Task 7이 더해요.</summary>
    public sealed partial class FamilyLedger
    {
        private readonly List<Child> _children = new List<Child>();

        public IReadOnlyList<Child> Children => _children;

        /// <summary>출산 카드(이름 짓기)가 떠 있는지.</summary>
        public bool BirthDue { get; private set; }

        /// <summary>출산에 성공했을 때 정해 둔 아이 성별이에요.</summary>
        public Sex PendingSex { get; private set; }

        /// <summary>마지막 PassSlot 쪽지가 가리킨 자녀예요.</summary>
        public Child LastNoteChild { get; private set; }

        /// <summary>
        /// 출산을 굴려요 (F5). 결혼했고 28~38세이고 자녀가 3명 미만이고 카드가 아직 없을 때만 뽑아요(아니면 굴리지 않아요).
        /// 되면 성별을 한 번 더 굴려 정해 둬요.
        /// </summary>
        public bool RollBirth(int age, IRandom random)
        {
            if (Relation != Relation.Married || BirthDue || _children.Count >= FamilyRules.MaxChildren
                || age < FamilyRules.BirthMinAge || age > FamilyRules.BirthMaxAge)
            {
                return false;
            }

            BirthDue = random.NextDouble() < FamilyRules.BirthChance;
            if (BirthDue)
            {
                PendingSex = random.NextDouble() < 0.5 ? Sex.Girl : Sex.Boy;
            }

            return BirthDue;
        }

        /// <summary>[이번엔 넘어가기]. 출산 카드를 닫아요.</summary>
        public void DeclineBirth()
        {
            BirthDue = false;
        }

        /// <summary>아이를 맞이해요. 첫만남이용권 금액을 돌려줘요 (첫째 200만, 그 뒤 300만, 결정 437).</summary>
        public int AddChild(string name, int slotsDone)
        {
            ChildNames.Check(name);
            if (!BirthDue)
            {
                throw new InvalidOperationException("출산 카드가 있을 때만 아이를 맞이할 수 있어요.");
            }

            int voucher = _children.Count == 0 ? FamilyRules.FirstMeetFirst : FamilyRules.FirstMeetMore;
            _children.Add(new Child(name, PendingSex, slotsDone));
            BirthDue = false;
            return voucher;
        }

        /// <summary>칸이 끝날 때 자녀를 차례로 불러요. 쪽지는 한 칸에 하나라 먼저 나온 것을 돌려주고 LastNoteChild에 적어요.</summary>
        public FamilyNote PassSlot(int slotsDone, IRandom random)
        {
            var result = FamilyNote.None;
            LastNoteChild = null;
            foreach (Child child in _children)
            {
                FamilyNote note = child.PassSlot(slotsDone, random);
                if (result == FamilyNote.None && note != FamilyNote.None)
                {
                    result = note;
                    LastNoteChild = child;
                }
            }

            return result;
        }

        /// <summary>막내가 아직 신생아(2세 전)인지.</summary>
        public bool HasNewborn(int slotsDone)
        {
            return _children.Count > 0
                && _children[_children.Count - 1].AgeAt(slotsDone) < FamilyRules.NewbornMaxAge;
        }
    }
}
