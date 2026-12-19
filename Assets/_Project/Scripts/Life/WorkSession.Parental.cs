using System;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 직장 단계의 육아휴직 쪽이에요 (구현계획_가족 Task 7, 결정 472·481, F20·F21). 육아 칸은 학교 세션에 예약하는 보기 없는
    /// 칸이고(회복·실적·직장 사건 없음), 휴직 동안 월급날에는 월급 대신 휴직 급여를 받아요. 육아 칸이 있던 해의 심사는 일한
    /// 칸에 쌓인 실적을 4칸 치로 늘려 보고, 네 칸 모두 육아 칸이면 심사가 없어요. 값은 2026년 기준 초안이에요.
    /// </summary>
    public sealed partial class WorkSession
    {
        // 휴직한 달 수 (1부터, 월급날마다 하나씩). 휴직 급여 상한을 정해요. 휴직이 끝나면 0이에요.
        private int _parentalMonth;

        // 올해(결산 사이) 지난 육아 칸 수와 올해 실적 시작값이에요 (결정 481).
        private int _yearParenting;
        private int _yearStartPerformance;

        /// <summary>남은 육아 칸 수예요. 0이면 휴직 중이 아니에요.</summary>
        public int ParentalSlotsLeft { get; private set; }

        /// <summary>육아휴직 중인지 (남은 육아 칸이 있음). 컨트롤러는 이때 직장 사건·주말 출근을 열지 않아요 (결정 472).</summary>
        public bool OnParentalLeave => ParentalSlotsLeft > 0;

        /// <summary>올해 지난 육아 칸 수예요 (결산 카드가 심사 없음·늘린 실적을 알릴 때 써요, 결정 481).</summary>
        public int YearParentingSlots => _yearParenting;

        // 네 칸 모두 육아 칸이면 그 해 심사가 없어요 (사직 해와 같음, 결정 418·481).
        private bool AllParenting => _yearParenting >= GameCalendar.SlotsPerYear;

        /// <summary>
        /// 육아휴직을 시작해요: 다음 칸부터 slots칸(1·2·4)이 육아 칸이에요 (결정 472). 0이면 아무것도 안 해요. 칸 사이에만
        /// 되고, 회사에 다니는 중(정년 아님)이고 휴직 중이 아닐 때만 돼요. 아니면 InvalidOperationException이에요. 사직서를
        /// 낸 해에도 돼요: 결산 전에 거두면 이어지고, 사직하면 결산에서 남은 육아 칸이 사라져요 (F21 ③).
        /// </summary>
        public void StartParentalLeave(int slots)
        {
            if (slots < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slots), slots, "육아 칸 수는 0 이상이에요.");
            }

            if (slots == 0)
            {
                return;
            }

            if (!_attached || IsRetired || OnParentalLeave)
            {
                throw new InvalidOperationException("일하는 중이고 휴직 중이 아닐 때만 육아휴직을 시작할 수 있어요.");
            }

            _school.ScheduleParenting(); // 칸 사이가 아니면 여기서 예외예요
            ParentalSlotsLeft = slots;
            _parentalMonth = 0;
            BurnoutStreak = 0; // 결정 484: 여행처럼 번아웃 연속을 비워요
        }

        // 월급날 받을 돈(생활비를 떼기 전)이에요. 육아 칸이면 휴직 급여 = min(그 달 상한, 월급)이고 휴직 달 수를 세요
        // (결정 472). 휴직 중이어도 먼저 온 입원 칸은 월급이에요 (결정 482).
        private int PaydayPay()
        {
            if (!OnParentalLeave || _school.CurrentSlot?.IsParenting != true)
            {
                return MonthlyPay;
            }

            _parentalMonth++;
            return ParentalLeave.MonthlyPay(MonthlyPay, _parentalMonth);
        }

        // 막 끝난 칸이 육아 칸이었으면(예약이 쓰였으면) 남은 칸을 줄이고 올해 육아 칸으로 세요. 남았으면 다음 칸도 예약하고,
        // 끝났으면 휴직 달 수를 비워요. 입원 칸이 먼저 와서 예약이 남았으면 육아 칸이 아니에요.
        private bool PassParentingSlot()
        {
            if (!OnParentalLeave || _school.ParentingPending)
            {
                return false;
            }

            ParentalSlotsLeft--;
            _yearParenting++;
            if (ParentalSlotsLeft == 0)
            {
                _parentalMonth = 0;
            }
            else if (!_school.IsEarlyEnded)
            {
                _school.ScheduleParenting();
            }

            return true;
        }

        // 결정 481: 육아 칸이 있던 해는 일한 칸에 쌓인 몫(실적 − 시작값)을 4칸 치로 늘려요 (0~100에서 자름).
        private int WorkedPerformance
        {
            get
            {
                int worked = GameCalendar.SlotsPerYear - _yearParenting;
                if (_yearParenting == 0 || worked <= 0)
                {
                    return Performance;
                }

                int gain = (Performance - _yearStartPerformance) * GameCalendar.SlotsPerYear / worked;
                return Math.Max(MinPerformance, Math.Min(MaxPerformance, _yearStartPerformance + gain));
            }
        }

        // 결정 483: 성과급은 늘리지 않은 실적(독기 포함)으로 셈하고, 네 칸 모두 육아 칸인 해는 0이에요.
        // 영업 팀원이 있으면 성과급이 늘어요 (T11, 결정 563).
        private int YearBonus => AllParenting ? 0 : TeamRules.SalesBonus(
            WorkRules.Bonus(MonthlyPay, Grit ? WorkRules.WithGrit(Performance) : Performance), Team.SalesCount);

        /// <summary>
        /// 학교 저장의 육아 칸 예약·지금 칸과 직장 저장의 남은 육아 칸이 맞는지 봐요 (직장 섹션이 직장을 만들기 전에 불러요).
        /// 육아 칸이 예약됐거나 지금 칸이면 휴직 중이어야 하고, 휴직 중이면(판이 끝난 뒤가 아니면) 둘 중 하나가 있어야 해요.
        /// 어긋나면 ArgumentException이에요.
        /// </summary>
        public static void CheckParentingMatches(WorkLifeSaveData work, SchoolSaveData school, SchoolSlotSaveData slot)
        {
            bool parenting = school.parenting_pending || (slot.has_slot && slot.is_parenting);
            bool leave = work.parental_slots_left > 0;
            if (parenting ? !leave : leave && !school.early_ended)
            {
                throw new ArgumentException("학교 세이브의 육아 칸과 직장 세이브의 남은 육아 칸이 맞지 않아요.", nameof(work));
            }
        }

        // 새 해(입사·결산·재입사)의 육아 칸 수와 실적 시작값을 정해요. 실적을 시작값으로 맞춘 뒤 불러요.
        private void StartParentingYear()
        {
            _yearParenting = 0;
            _yearStartPerformance = Performance;
        }

        // 사직하면 남은 육아 칸과 예약을 비워요. 재입사해도 돌아오지 않아요 (F21 ③).
        private void DropParentalLeave()
        {
            ParentalSlotsLeft = 0;
            _parentalMonth = 0;
            _school.CancelParenting();
        }

        // ---- 저장·불러오기 (life.work_life) ----

        private void ParentalToSave(WorkLifeSaveData life)
        {
            life.parental_slots_left = ParentalSlotsLeft;
            life.parental_month = _parentalMonth;
            life.year_parenting = _yearParenting;
            life.year_start_performance = _yearStartPerformance;
        }

        // 남은 칸은 가장 긴 휴직(4칸) 이하, 휴직이 아니면 달 수 0, 올해 육아 칸은 0~4, 시작값은 0~100이고 예전 세이브는 -1이에요.
        private static void CheckParentalSave(WorkLifeSaveData life)
        {
            int longest = FamilyRules.LeaveSlots[FamilyRules.LeaveSlots.Length - 1];
            bool valid = life.parental_slots_left >= 0 && life.parental_slots_left <= longest
                && life.parental_month >= 0 && (life.parental_slots_left > 0 || life.parental_month == 0)
                && life.year_parenting >= 0 && life.year_parenting <= GameCalendar.SlotsPerYear
                && life.year_start_performance >= -1 && life.year_start_performance <= MaxPerformance;
            if (!valid)
            {
                throw new ArgumentException("직장 세이브의 육아휴직 값이 맞지 않아요.", nameof(life));
            }
        }

        private void RestoreParental(WorkLifeSaveData life)
        {
            ParentalSlotsLeft = life.parental_slots_left;
            _parentalMonth = life.parental_month;
            _yearParenting = life.year_parenting;
            // 예전 세이브(-1)는 불러온 때 실적을 시작값으로 봐요 (RestoreBase가 실적을 먼저 넣어요).
            _yearStartPerformance = life.year_start_performance < 0 ? Performance : life.year_start_performance;
        }
    }
}
