using System;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 직장 단계의 저장·불러오기 쪽이에요 (구현계획_저장 Task 4a, S8·S9·S11·S14·S16, 결정 382). 부분 파일마다 자기 값을
    /// 담고 검사하고 되살리고(<c>XxxToSave</c>·<c>CheckXxxSave</c>·<c>RestoreXxx</c>), 이 파일이 그것을 한데 묶어요.
    /// 사건 일정(<see cref="Events"/>)과 입사 값(<see cref="StartToSave"/>)은 따로 저장해요.
    /// </summary>
    public sealed partial class WorkSession
    {
        /// <summary>지금 입사 값(이직·재입사 뒤에는 새 회사 값)을 저장 칸에 담아요 (<c>life.work_start</c>).</summary>
        public WorkStartSaveData StartToSave() => _start.ToSave();

        /// <summary>
        /// 직장 상태를 저장 칸 셋에 담아요 (<c>life.career</c>·<c>work_life</c>·<c>dev</c>). 칸 값을 덮어써요.
        /// 입사 값은 <see cref="StartToSave"/>, 사건은 <see cref="WorkEvents.ToSave"/>가 따로 담아요.
        /// </summary>
        public void ToSave(CareerData career, WorkLifeSaveData life, DevSaveData dev)
        {
            RequireAll(career, life, dev);
            BaseToSave(career);
            PromotionToSave(career);
            CareerToSave(career);
            BalanceToSave(life);
            WeekendToSave(life);
            TeamToSave(life);
            InboxToSave(life);
            life.exam_boost = ExamBoost;
            life.days_off_used = DaysOffUsed;
            DeveloperToSave(dev);
        }

        /// <summary>
        /// 저장한 값으로 막 만든 직장 세션을 되살려요. 입사 값은 <c>WorkStart.From</c>으로 만들어 생성자에 넘긴 뒤여야 해요.
        /// <c>Begin()</c>·<c>PlanEvents()</c>·<c>BeginWork()</c>는 부르지 않고(사건 일정은 <see cref="WorkEvents.Restore"/>가
        /// 되살려요) 무작위도 뽑지 않아요 (S8). 붙어 있었으면 <c>Attach()</c>만 해서 칸 알림과 보기 거르기를 다시 붙여요.
        /// 값이 맞지 않으면 ArgumentException, 진행 중인 세션이거나 학교 세션이 저장과 어긋나면 InvalidOperationException이고
        /// 이때 세션은 바뀌지 않아요 (S9).
        /// </summary>
        public void Restore(CareerData career, WorkLifeSaveData life, DevSaveData dev)
        {
            RequireAll(career, life, dev);
            if (!IsFresh)
            {
                throw new InvalidOperationException("진행 중인 직장에는 되살릴 수 없어요.");
            }

            CheckSave(career, life, dev);
            CheckSchoolMatches(career);
            InterviewSession exam = career.has_exam_run ? InterviewSession.Restore(career.exam_run) : null;
            RestoreBase(career);
            RestorePromotion(career);
            RestoreCareer(career);
            RestoreWorkLife(life);
            RestoreDeveloper(dev);
            ExamRun = exam;
            if (career.attached)
            {
                Attach();
            }
        }

        // 직장 생활 칸(균형·주말·팀·업무함)을 되살려요.
        private void RestoreWorkLife(WorkLifeSaveData life)
        {
            RestoreBalance(life);
            RestoreWeekend(life);
            RestoreTeam(life);
            RestoreInbox(life);
            ExamBoost = life.exam_boost;
            DaysOffUsed = life.days_off_used;
        }

        // 막 만든 세션이에요 (Begin도 입사 뒤 어떤 일도 아직 없어요).
        private bool IsFresh => !_attached && !Resigned && !IsRetired && Level == 1 && PayCount == 0 && TotalYears == 0
            && PaidTotal == 0 && Performance == 0 && ExamRun == null && Events.Waiting == 0 && Events.Active == null;

        private static void RequireAll(CareerData career, WorkLifeSaveData life, DevSaveData dev)
        {
            if (career == null || life == null || dev == null)
            {
                string name = career == null ? nameof(career) : life == null ? nameof(life) : nameof(dev);
                throw new ArgumentNullException(name);
            }
        }

        private void BaseToSave(CareerData career)
        {
            career.performance = Performance;
            career.attached = _attached;
            career.start_slot = _startSlot;
            career.year_pay = _yearPay;
            career.year_living = _yearLiving;
            career.performance_carry = _performanceCarry;
            career.year_app = _yearApp;
            career.level = Level;
            career.paid_total = PaidTotal;
            career.pay_count = PayCount;
            career.years_in_rank = YearsInRank;
            career.total_years = TotalYears;
            career.repay_percent = RepayPercent;
            career.reputation = Reputation;
            career.boss_favor = BossFavor;
            career.burnout_streak = BurnoutStreak;
            career.pending_leave = (int)PendingLeave;
            career.retired = IsRetired;
        }

        // 값을 하나도 넣기 전에 모두 검사해요 (S9). 시험 문항은 따로 InterviewSession.Restore가 검사해요.
        private void CheckSave(CareerData career, WorkLifeSaveData life, DevSaveData dev)
        {
            CheckBaseSave(career);
            CheckPromotionSave(career);
            CheckCareerSave(career);
            CheckBalanceSave(life);
            CheckWeekendSave(life);
            CheckTeamSave(career, life);
            CheckInboxSave(life);
            CheckCommuteSave(life);
            CheckDaysOffSave(life);
            CheckDeveloperSave(dev);
        }

        private void CheckBaseSave(CareerData career)
        {
            bool money = career.paid_total >= 0 && career.year_pay >= 0 && career.year_living >= 0
                && career.year_app >= 0 && career.pay_count >= 0;
            bool years = career.years_in_rank >= 0 && career.years_in_rank <= career.total_years;
            // 번아웃 연속은 휴직 칸이 잡히면 0이지만, 판이 조기 종료된 칸에서는 4(BurnoutSlots)로 남아요.
            bool values = career.performance >= 0 && career.performance <= MaxPerformance
                && career.reputation >= 0 && career.reputation <= MaxPerformance
                && career.boss_favor >= 0 && career.boss_favor <= MaxPerformance
                && career.burnout_streak >= 0 && career.burnout_streak <= WorkRules.BurnoutSlots
                && Math.Abs(career.performance_carry) < SlotWeight.Denominator;
            bool kinds = Enum.IsDefined(typeof(LeaveCause), career.pending_leave)
                && Enum.IsDefined(typeof(WorkTrack), career.track)
                && (career.repay_percent == 5 || career.repay_percent == 10 || career.repay_percent == 20);
            bool level = kinds && career.level >= 1
                && career.level <= WorkRules.TopLevelOf(_start.Career, (WorkTrack)career.track);
            if (!money || !years || !values || !level)
            {
                throw new ArgumentException("직장 세이브의 직급·월급·실적 값이 맞지 않아요.", nameof(career));
            }
        }

        // 학교 세션이 되살아난 뒤여야 해요: 붙어 있었으면 직장 단계이고, 시작 칸은 지금 칸 수 이하예요.
        private void CheckSchoolMatches(CareerData career)
        {
            if (career.attached && !_school.IsWorkPhase)
            {
                throw new InvalidOperationException("직장 세이브가 붙어 있는데 학교 세션이 직장 단계가 아니에요.");
            }

            if (career.start_slot > _school.SlotsDone)
            {
                throw new InvalidOperationException("직장 세이브의 시작 칸이 지금 칸보다 뒤예요.");
            }
        }

        private void RestoreBase(CareerData career)
        {
            Performance = (int)career.performance;
            _startSlot = career.start_slot;
            _yearPay = career.year_pay;
            _yearLiving = career.year_living;
            _performanceCarry = career.performance_carry;
            _yearApp = career.year_app;
            Level = career.level;
            PaidTotal = career.paid_total;
            PayCount = career.pay_count;
            YearsInRank = career.years_in_rank;
            TotalYears = career.total_years;
            RepayPercent = career.repay_percent;
            Reputation = career.reputation;
            BossFavor = career.boss_favor;
            BurnoutStreak = career.burnout_streak;
            _pendingLeave = (LeaveCause)career.pending_leave;
            IsRetired = career.retired;
        }
    }
}
