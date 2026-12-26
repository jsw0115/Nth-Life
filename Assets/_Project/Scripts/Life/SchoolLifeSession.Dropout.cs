using System;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    // 고교 자퇴와 검정고시예요 (결정 710~717). 자퇴해도 EnrolledSchoolId는 남기고, 학교 혜택은 DroppedOut을 보고 꺼요.
    public sealed partial class SchoolLifeSession
    {
        private int _dropoutSlot; // 자퇴한 때의 SlotsDone (0 = 자퇴 안 함)
        private int _gedSlot; // 검정고시를 마지막으로 본 때의 SlotsDone

        /// <summary>자퇴했는지.</summary>
        public bool DroppedOut => _dropoutSlot > 0;

        /// <summary>자퇴를 예약했는지. 그 해가 끝나면 적용해요 (결정 711).</summary>
        public bool DropoutReserved { get; private set; }

        /// <summary>검정고시에 합격했는지.</summary>
        public bool GedPassed { get; private set; }

        // 합격한 뒤에 더한 해만 진짜 재수예요. 고교 나이 안에 붙었거나 [한 해 더] 해에 붙은 때까지는 자퇴예요 (결정 724).
        private bool RealRetake => GedPassed
            && HighSchoolSlots > Math.Max(_gedSlot, _rules.years * _rules.slots_per_year);

        /// <summary>지금 자퇴를 예약할 수 있는지. 칸 도중에도 돼요.</summary>
        public bool CanReserveDropout => Stage == "high" && !DroppedOut && !DropoutReserved && !IsEarlyEnded
            && SlotsDone < DropoutRules.ReserveYears * _rules.slots_per_year;

        /// <summary>예약한 자퇴를 지금 적용할 때인지 (해가 끝난 칸 사이).</summary>
        public bool DropoutDue => DropoutReserved && BetweenYears;

        /// <summary>지금 검정고시 결과를 받을 때인지. 자퇴한 다음 해부터 해마다 한 번, 합격할 때까지예요.</summary>
        public bool GedDue => DroppedOut && !GedPassed && Stage == "high" && BetweenYears
            && SlotsDone > _dropoutSlot && _gedSlot != SlotsDone;

        /// <summary>검정고시 점수: 언어와 수리·과학의 평균(내림)이에요.</summary>
        public int GedScore => GedSum / 2;

        private int GedSum => Gauges.Get(GaugeType.Language) + Gauges.Get(GaugeType.MathScience);

        // 칸 사이인지: 새 해 첫 칸이 진행 중이어도 SlotsDone은 4의 배수라서 함께 봐요.
        private bool BetweenYears =>
            IsYearComplete && _current == null && _plan == null && !_spanning && !IsEarlyEnded;

        /// <summary>자퇴를 예약해요 (결정 711). 예약할 수 없으면 InvalidOperationException이에요.</summary>
        public void ReserveDropout()
        {
            if (!CanReserveDropout)
            {
                throw new InvalidOperationException("지금은 자퇴를 예약할 수 없어요.");
            }

            DropoutReserved = true;
        }

        /// <summary>자퇴 예약을 지워요.</summary>
        public void CancelDropout() => DropoutReserved = false;

        /// <summary>예약한 자퇴를 적용해요. <see cref="DropoutDue"/>가 아니면 InvalidOperationException이에요.</summary>
        public void ApplyDropout()
        {
            if (!DropoutDue)
            {
                throw new InvalidOperationException("자퇴는 예약한 해가 끝난 칸 사이에만 적용해요.");
            }

            _dropoutSlot = SlotsDone;
            DropoutReserved = false;
            LeaveSchool();
        }

        /// <summary>
        /// 지금 능력치로 검정고시를 봐요 (결정 713). 붙으면 true예요. <see cref="GedDue"/>가 아니면
        /// InvalidOperationException이에요.
        /// </summary>
        public bool TakeGed()
        {
            if (!GedDue)
            {
                throw new InvalidOperationException("지금은 검정고시를 볼 때가 아니에요.");
            }

            _gedSlot = SlotsDone;
            GedPassed = GedSum >= DropoutRules.PassSum;
            return GedPassed;
        }

        // 학교 동아리를 끊고 자퇴생 알바를 더해요. 되살릴 때도 같이 불러요.
        private void LeaveSchool()
        {
            _choiceSystem.ClubsAtSchool = false;
            AddChoice(DropoutRules.PartTime());
        }

        private void ResetDropout()
        {
            _dropoutSlot = _gedSlot = 0;
            DropoutReserved = GedPassed = false;
        }

        private void CaptureDropout(SchoolSaveData data)
        {
            data.dropout_reserved = DropoutReserved;
            data.dropout_slot = _dropoutSlot;
            data.ged_passed = GedPassed;
            data.ged_slot = _gedSlot;
        }

        // 자퇴 칸을 되살리고, 학교 id가 정하는 동아리를 맞춘 뒤에 자퇴한 판이면 끊어요.
        private void RestoreSchoolPerks(SchoolSaveData data)
        {
            DropoutReserved = data.dropout_reserved;
            _dropoutSlot = data.dropout_slot;
            GedPassed = data.ged_passed;
            _gedSlot = data.ged_slot;
            _choiceSystem.ClubsAtSchool = EnrolledSchoolId == ChoiceSystem.ClubSchoolId;
            if (DroppedOut)
            {
                LeaveSchool();
            }
        }
    }
}
