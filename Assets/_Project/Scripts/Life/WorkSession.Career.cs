using System;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 직장 단계의 회사 쪽이에요 (구현계획_이직휴직 Task 3, C5·C7~C11, 결정 345·413, 인생 초안 2-4·3-3): 그 회사 근속,
    /// 이직 알아보기·이직 제안·회사 바꾸기, 사직 예약, 사직 뒤 재입사. 정년·사직 퇴직금 계산은 WorkSession.cs에 있어요.
    /// </summary>
    public sealed partial class WorkSession
    {
        // 올해 이직을 알아봤는지 (한 해에 한 번, C7). 결산하면 비워요.
        private bool _soughtThisYear;

        // 이직 면접 중인지. 회사를 바꾸면 끄고, 결산하면 비워요.
        private bool _seeking;

        // 결산에서 켠 이직 제안이에요 (두 번째 누락부터, C9).
        private bool _transferOffer;

        /// <summary>지금 회사에서 마친 결산 수예요. 이직·재입사하면 0이에요 (C5). 이직이 없으면 TotalYears와 같아요.</summary>
        public int CompanyYears { get; private set; }

        /// <summary>그 회사 근속이 10년 이상이라 정년을 온전히 인정받는지 (결정 345, 제안값).</summary>
        public bool FullTenure => WorkRules.FullTenure(CompanyYears);

        /// <summary>
        /// 이직을 알아볼 수 있는지: 재직 중(정년 전)이고, 결산을 1번 이상 마쳤고, 올해 아직 안 알아봤고, 사직 예약이 없고,
        /// 결산을 기다리는 중(마지막 칸과 결산 카드 사이)이 아니고, 육아휴직 칸이 남아 있지 않고, 은퇴 예약이 없어요
        /// (C7, 결정 156·485·500).
        /// </summary>
        public bool CanSeekTransfer => _attached && CareerTable.Of(Career).Employer == null && !IsRetired
            && !ResignPending && !_soughtThisYear && !YearEndPending && !OnParentalLeave && !RetirePending
            && TotalYears >= WorkRules.TransferMinYears;

        /// <summary>이직 제안 카드([면접 보기][남기])를 띄울지. 두 번째 누락부터 누락한 결산 뒤에 켜져요 (C9).</summary>
        public bool TransferOfferPending => _transferOffer && CanSeekTransfer;

        /// <summary>사직서를 냈는지. 올해 결산 때 처리하고, 그 전에는 취소할 수 있어요 (C10).</summary>
        public bool ResignPending { get; private set; }

        // 은퇴 예약 없이 사직서를 낸 해예요. 나이와 관계없이 승진 시험도 심사도 없어요 (결정 418·501).
        private bool ResignYear => ResignPending && !RetirePending;

        // 이번 결산이 사직 결산인지: 정년이면 정년이 먼저라 사직이 아니에요 (C10). 대표는 정년이 없어 60세 뒤에도 사직해요.
        private bool ResignsAtSettle => ResignYear && (_school.Age < WorkRules.RetireAge || IsCeo);

        /// <summary>대표(관리 트랙 6단계)인지. 정년이 없고 100세 결산에만 끝나요 (결정 161·507).</summary>
        public bool IsCeo => Level == WorkRules.ManagementTopLevel;

        /// <summary>[은퇴하기]를 띄울지: 재직 중인 대표이고 은퇴 전이에요.</summary>
        public bool CanRetire => _attached && !IsRetired && IsCeo;

        /// <summary>은퇴를 예약했는지. 다음 해 끝(결산, 사직했으면 취준 해 끝)에 은퇴해요 (결정 439).</summary>
        public bool RetirePending { get; private set; }

        /// <summary>은퇴·사직 결산 때 월급(원). 아직 없으면 0이에요.</summary>
        public int LastPay { get; private set; }

        /// <summary>은퇴를 예약해요. 재직 중이거나 사직한 상태(취준 해)이고 은퇴 전이면 돼요 (결정 491).</summary>
        public void ReserveRetirement()
        {
            if (IsRetired || (!_attached && !Resigned))
            {
                throw new InvalidOperationException("지금은 은퇴를 예약할 수 없어요.");
            }

            RetirePending = true;
        }

        /// <summary>예약한 은퇴를 거둬요 (결산 전, 사직했으면 취준 해 끝 전, 결정 499).</summary>
        public void CancelRetirement()
        {
            if (!RetirePending || IsRetired)
            {
                throw new InvalidOperationException("예약한 은퇴가 없어요.");
            }

            RetirePending = false;
        }

        /// <summary>사직한 사람이 취준 해 끝에 은퇴할지: 예약이 있거나 정년 나이예요 (결정 491). 값은 안 바뀌어요.</summary>
        public bool RetireDue => Resigned && !IsRetired && (RetirePending || _school.Age >= WorkRules.RetireAge);

        /// <summary>
        /// 사직한 사람의 취준 해 끝에 불러요. 예약이 있거나 정년 나이면 은퇴하고 true예요 (결정 491). 퇴직금은 사직 때
        /// 받아서 돈은 바뀌지 않아요.
        /// </summary>
        public bool RetireIfDue()
        {
            if (!RetireDue)
            {
                return false;
            }

            IsRetired = true;
            return true;
        }

        /// <summary>사직 결산을 마쳐 회사를 떠났는지. 재입사(Rejoin)하면 false예요 (C11).</summary>
        public bool Resigned { get; private set; }

        /// <summary>지금 그만두면 받을 퇴직금(원). 지금 월급 × 그 회사 근속이에요 (인생 초안 3-3).</summary>
        public int SeveranceNow => WorkRules.Severance(MonthlyPay, CompanyYears);

        /// <summary>
        /// 신입 월급이 startingPay인 회사로 옮기거나 다시 들어가면 받을 월급이에요. JoinCompany 뒤의 MonthlyPay와 같은
        /// 셈이에요 (게시판 83-6).
        /// </summary>
        public int PayAt(int startingPay) =>
            WorkRules.MonthlyPay(Negotiate(startingPay), _start.Career, Track, Level, TotalYears);

        // 공무원 봉급은 정해져 있어서 다시 들어가도 협상이 없어요 (게시판 13, 결정 654).
        private int Negotiate(int startingPay) =>
            CareerTable.Of(_start.Career).Employer != null ? startingPay : WorkRules.Negotiated(startingPay);

        /// <summary>이직에 성공한 횟수예요. ChangeCompany마다 1씩 늘고 판 안에서 이어져요 (업적 이직 성공, 결정 32).</summary>
        public int CompanyChanges { get; private set; }

        /// <summary>이직을 알아보기 시작해요. 올해 한 번으로 표시하고 이직 제안을 꺼요 (C7·C9).</summary>
        public void BeginTransfer()
        {
            if (!CanSeekTransfer)
            {
                throw new InvalidOperationException("지금은 이직을 알아볼 수 없어요.");
            }

            _soughtThisYear = true;
            _seeking = true;
            _transferOffer = false;
        }

        /// <summary>이직 제안에 [남기]를 골라요. 다음 누락 결산 때 다시 떠요 (C9).</summary>
        public void DeclineTransferOffer()
        {
            if (!TransferOfferPending)
            {
                throw new InvalidOperationException("이직 제안이 없어요.");
            }

            _transferOffer = false;
        }

        /// <summary>
        /// 이직 합격으로 지금 바로 회사를 바꿔요 (C8). 옛 회사 퇴직금(월급 × 그 회사 근속)을 돈에 더하고 돌려줘요. 기본 월급은
        /// 새 회사 기본 월급 × 1.05, 그 회사 근속 0, 상사 호감 50이고 회사에 딸린 개발자 상태는 처음으로 돌려요 (결정 413).
        /// 직급·직급 근속·전체 근속·실적·평판·트랙은 이어져요. BeginTransfer 뒤 한 번만 되고, 진로가 다르면 예외예요.
        /// </summary>
        public int ChangeCompany(WorkStart next)
        {
            EnsureSameCareer(next);
            if (!_seeking || !_attached || IsRetired || RetirePending)
            {
                throw new InvalidOperationException("이직을 알아보는 중이 아니에요.");
            }

            int severance = SeveranceNow;
            _school.AddMoney(severance);
            _seeking = false;
            JoinCompany(next);
            CompanyChanges++;
            return severance;
        }

        /// <summary>사직서를 내요. 남은 칸은 다니고 올해 결산 때 그만둬요 (C10). 재직 중(정년 전)에 한 번만 돼요.</summary>
        public void RequestResign()
        {
            if (!_attached || IsRetired || ResignPending)
            {
                throw new InvalidOperationException("지금은 사직서를 낼 수 없어요.");
            }

            ResignPending = true;
        }

        /// <summary>낸 사직서를 거둬요 (결산 전, 회사 카드에서).</summary>
        public void CancelResign()
        {
            if (!ResignPending)
            {
                throw new InvalidOperationException("낸 사직서가 없어요.");
            }

            ResignPending = false;
        }

        /// <summary>
        /// 사직 뒤 취준 해를 마치고 다시 입사해요 (C11). 같은 세션이 이어지고 월급은 이직과 같이 정해요 (C8, 결정 413).
        /// 결산이 다시 4칸마다 오게 시작 칸을 맞추고, 번아웃 연속은 비우고, 사건 일정을 새로 뽑아요. 휴직 예약은 학교
        /// 세션에 입원 칸이 잡혀 있으면(취준 마지막 칸에 쓰러짐) 쓰러짐, 아니면 비워요. 사직 해 마지막 칸 끝의 사내 이별 여파는
        /// 옛 회사의 것이라 비워요 (결정 471).
        /// </summary>
        public void Rejoin(WorkStart next)
        {
            EnsureSameCareer(next);
            if (!Resigned || _attached || IsRetired)
            {
                throw new InvalidOperationException("사직한 뒤에만 다시 입사할 수 있어요.");
            }

            _school.BeginWork();
            JoinCompany(next);
            Resigned = false;
            BurnoutStreak = 0;
            _officeBreakup = false;
            _pendingLeave = _school.HospitalPending ? LeaveCause.Collapse : LeaveCause.None;
            _startSlot = _school.SlotsDone - TotalYears * GameCalendar.SlotsPerYear;
            Attach();
            StartNewYear();
        }

        // 새 회사에 들어가요: 기본 월급은 협상(× 1.05)한 값, 그 회사 근속 0, 상사 호감 50, 연속 누락 0, 회사에 딸린 개발자
        // 상태는 처음으로 (C8, 결정 413·417). 첫 승진 햇수는 첫 입사 값 그대로예요 (이직 합격 기록의 값은 자리표시, Task 6).
        // 사직 예약은 새 회사로 이어지지 않아요. 넘겨받은 WorkStart는 바꾸지 않아요.
        private void JoinCompany(WorkStart next)
        {
            _start = new WorkStart
            {
                CompanyGrade = next.CompanyGrade, CompanyName = next.CompanyName, Career = next.Career,
                Education = next.Education, BasePay = Negotiate(next.BasePay),
                FirstPromotionYears = _start.FirstPromotionYears,
            };
            CompanyYears = 0;
            ResignPending = false;
            BossFavor = WorkRules.StartBossFavor;
            MissStreak = 0;
            _transferOffer = false;
            Team.Clear(); // 새 회사에는 팀과 장비를 못 가져가요 (T9, 결정 567)
            Inbox.Clear(); // 옛 회사의 일도 두고 가요
            ResetCompanyDeveloper();
        }

        // 결산 끝: 그 회사 근속 +1, 올해 이직 표시를 비우고, 두 번째 누락부터 이직 제안을 켜요. 사직 예약은 이번 결산으로
        // 처리돼요 (은퇴와 겹치면 은퇴가 먼저라 사직 없음). 마지막 월급은 퇴직금과 같은 기준이에요: 승진은 반영하고,
        // 근속은 방금 늘린 한 해를 빼요 (해마다 오르는 직업, 게시판 13).
        private void EndCareerYear(YearEndReport report)
        {
            CompanyYears++;
            _soughtThisYear = false;
            _seeking = false;
            _transferOffer = report.Promotion == PromotionOutcome.Missed && MissStreak >= WorkRules.TransferMisses;
            ResignPending = false;
            Resigned = report.Resigned;
            if (report.Retired || report.Resigned)
            {
                LastPay = WorkRules.MonthlyPay(_start.BasePay, _start.Career, Track, Level, TotalYears - 1);
            }
        }

        // 새 해를 시작하거나, 사직 결산이면 세션에서 떼고 남은 육아 칸을 비운 뒤 취준 단계로 돌아가요 (C10·C11, F21 ③).
        // 새 해는 재입사 때 시작해요.
        private void NextYearOrLeave()
        {
            if (!Resigned)
            {
                if (IsRetired)
                {
                    Inbox.Clear();
                    Team.Clear(); // 정년퇴직하면 팀과 장비도 없어져요: 노후 쉬기에 의자 덤이 안 붙어요 (결정 571)
                }

                StartNewYear();
                return;
            }

            Detach();
            Team.Clear();
            DropParentalLeave();
            _school.EndWork();
        }

        // ---- 저장·불러오기 (구현계획_저장 Task 4a, 결정 382) ----

        private void CareerToSave(CareerData career)
        {
            career.sought_this_year = _soughtThisYear;
            career.seeking = _seeking;
            career.transfer_offer = _transferOffer;
            career.company_years = CompanyYears;
            career.resign_pending = ResignPending;
            career.resigned = Resigned;
            career.company_changes = CompanyChanges;
            career.retire_pending = RetirePending;
            career.last_pay = LastPay;
        }

        // 일하는 중이거나 사직해서 떠난 상태 둘 중 하나예요 (떠난 뒤 취준 해에 은퇴할 수 있어요). 이직 알아보기와
        // 사직서는 재직 중에만 있어요.
        private static void CheckCareerSave(CareerData career)
        {
            bool counts = career.company_years >= 0 && career.company_years <= career.total_years
                && career.company_changes >= 0 && career.last_pay >= 0;
            bool working = career.attached && !career.resigned;
            bool left = !career.attached && career.resigned && !career.resign_pending && !career.seeking;
            bool seeking = !career.seeking || (working && career.sought_this_year);
            bool pending = !career.resign_pending || (working && !career.retired);
            if (!counts || !(working || left) || !seeking || !pending)
            {
                throw new ArgumentException("직장 세이브의 회사·이직 값이 맞지 않아요.", nameof(career));
            }
        }

        private void RestoreCareer(CareerData career)
        {
            _soughtThisYear = career.sought_this_year;
            _seeking = career.seeking;
            _transferOffer = career.transfer_offer;
            CompanyYears = career.company_years;
            ResignPending = career.resign_pending;
            Resigned = career.resigned;
            CompanyChanges = career.company_changes;
            RetirePending = career.retire_pending;
            LastPay = career.last_pay;
        }

        // 직급·트랙이 진로에 딸려서 이직·재입사는 같은 진로만 돼요.
        private void EnsureSameCareer(WorkStart next)
        {
            if (next == null)
            {
                throw new ArgumentNullException(nameof(next));
            }

            if (next.Career != _start.Career)
            {
                throw new ArgumentException("이직·재입사는 같은 진로만 돼요: " + next.Career, nameof(next));
            }
        }
    }
}
