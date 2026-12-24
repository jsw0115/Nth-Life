using System;
using System.Collections.Generic;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>자녀 쪽 장부예요 (구현계획_가족 Task 6·7, 결정 437·446·447·480). 저장 칸은 <c>life.family</c>예요.</summary>
    public sealed partial class FamilyLedger
    {
        private readonly List<Child> _children = new List<Child>();

        public IReadOnlyList<Child> Children => _children;

        /// <summary>출산 카드(이름 짓기)가 떠 있는지.</summary>
        public bool BirthDue { get; private set; }

        /// <summary>출산에 성공했을 때 정해 둔 아이 성별이에요.</summary>
        public Sex PendingSex { get; private set; }

        /// <summary>육아휴직 카드가 떠 있는지 (F21 ①). 컨트롤러가 켜고 꺼요 (구현계획_가족 Task 8).</summary>
        public bool LeaveDue { get; private set; }

        /// <summary>
        /// 출산을 굴려요 (F5). 결혼했고 28~38세이고 자녀가 3명 미만이고 카드가 아직 없을 때만 뽑아요(아니면 굴리지 않아요).
        /// 되면 성별을 한 번 더 굴려 정해 둬요.
        /// </summary>
        public bool RollBirth(int age, IRandom random)
        {
            bool waiting = Plan == BabyPlan.Later || Plan == BabyPlan.TwoOnly;
            if (Relation != Relation.Married || waiting || BirthDue || _children.Count >= FamilyRules.MaxChildren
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
            HomeDue |= _children.Count == 2; // 나·배우자·아이 둘이면 식구 넷이에요 (3-3-7)
            return voucher;
        }

        /// <summary>
        /// 칸이 끝날 때 자녀를 차례로 불러요. 쪽지가 나온 자녀를 모두 태어난 차례로 돌려줘요 (터울 3·9·10년이면 한 칸에
        /// 둘이 겹쳐요, Task 6 리뷰). 없으면 빈 목록이에요.
        /// </summary>
        public IReadOnlyList<(Child child, FamilyNote note)> PassSlot(int slotsDone, IRandom random)
        {
            var notes = new List<(Child child, FamilyNote note)>();
            foreach (Child child in _children)
            {
                FamilyNote note = child.PassSlot(slotsDone, random);
                if (note != FamilyNote.None)
                {
                    notes.Add((child, note));
                }
            }

            return notes;
        }

        /// <summary>육아휴직 카드를 띄우거나 닫아요. 자녀가 없는데 띄우면 InvalidOperationException이에요.</summary>
        public void SetLeaveDue(bool due)
        {
            if (due && _children.Count == 0)
            {
                throw new InvalidOperationException("자녀가 있을 때만 육아휴직 카드가 떠요.");
            }

            LeaveDue = due;
        }

        /// <summary>막내가 아직 신생아(2세 전)인지.</summary>
        public bool HasNewborn(int slotsDone)
        {
            return _children.Count > 0
                && _children[_children.Count - 1].AgeAt(slotsDone) < FamilyRules.NewbornMaxAge;
        }

        // 자녀·출산 카드·육아휴직 카드를 저장 칸에 담아요. 출산 카드가 없으면 성별은 0이에요.
        private void ChildrenToSave(FamilySaveData data)
        {
            data.birth_due = BirthDue;
            data.birth_sex = BirthDue ? (int)PendingSex : 0;
            data.leave_due = LeaveDue;
            foreach (Child child in _children)
            {
                data.children.Add(new ChildSaveData
                {
                    name = child.Name, sex = (int)child.Sex, born_slot = child.BornSlot, married = child.Married,
                    marry_rolled = child.MarryRolled,
                });
            }
        }

        // 자녀는 많아야 3명이고 결혼한 뒤에만 있어요. 결혼 전·3명인데 출산 카드, 출산 카드 없는 성별, 자녀 없는 육아휴직
        // 카드를 막고, 자녀마다 ChildrenValid로 봐요.
        private static void CheckChildren(FamilySaveData data, int slotsDone)
        {
            List<ChildSaveData> children = data.children;
            bool married = data.relation == (int)Relation.Married;
            bool valid = children != null && children.Count <= FamilyRules.MaxChildren
                && (children.Count == 0 || married) && (!data.leave_due || children.Count > 0)
                && (data.birth_due ? married && children.Count < FamilyRules.MaxChildren : data.birth_sex == 0)
                && Enum.IsDefined(typeof(Sex), data.birth_sex) && ChildrenValid(children, slotsDone);
            if (!valid)
            {
                throw new ArgumentException("가족 세이브의 자녀·출산 카드·육아휴직 카드 값이 맞지 않아요.", nameof(data));
            }
        }

        // 성별, 태어난 칸(0 이상, 앞 자녀 이상, 지금 칸 이하), 굴림 없는 결혼을 봐요. 이름이 틀리면 ArgumentException이에요.
        private static bool ChildrenValid(List<ChildSaveData> children, int slotsDone)
        {
            int after = 0;
            foreach (ChildSaveData child in children)
            {
                bool valid = child != null && Enum.IsDefined(typeof(Sex), child.sex) && child.born_slot >= after
                    && child.born_slot <= slotsDone && (child.marry_rolled || !child.married);
                if (!valid)
                {
                    return false;
                }

                ChildNames.Check(child.name);
                after = child.born_slot;
            }

            return true;
        }

        private void RestoreChildren(FamilySaveData data)
        {
            BirthDue = data.birth_due;
            PendingSex = (Sex)data.birth_sex;
            LeaveDue = data.leave_due;
            foreach (ChildSaveData child in data.children)
            {
                var sex = (Sex)child.sex;
                _children.Add(new Child(child.name, sex, child.born_slot, child.married, child.marry_rolled));
            }
        }
    }
}
