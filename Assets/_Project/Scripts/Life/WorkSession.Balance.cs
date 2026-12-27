using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 직장 단계의 워라밸 쪽이에요 (구현계획_직장말풍선 Task 2, 결정 340~343): 강제 야근·마감 야근·서버 장애의 결과,
    /// 워라밸 포인트, 취미, 칼퇴 문화. 직급·월급·결산은 WorkSession.cs에 있어요.
    /// </summary>
    public sealed partial class WorkSession
    {
        /// <summary>취미 [운동] 보기 id.</summary>
        public const string HobbyExerciseId = "choice_work_hobby_exercise";

        /// <summary>취미 [악기] 보기 id.</summary>
        public const string HobbyInstrumentId = "choice_work_hobby_instrument";

        /// <summary>취미 [독서] 보기 id.</summary>
        public const string HobbyReadingId = "choice_work_hobby_reading";

        private static readonly string[] s_hobbyIds = { HobbyExerciseId, HobbyInstrumentId, HobbyReadingId };
        private static readonly IReadOnlyList<string> s_hobbyView = Array.AsReadOnly(s_hobbyIds);

        private readonly List<string> _hobbies = new List<string>();
        private int _hobbyCostCut;

        /// <summary>취미 보기 id 3개 (운동, 악기, 독서). 고칠 수 없는 목록이에요.</summary>
        public static IReadOnlyList<string> HobbyIds => s_hobbyView;

        /// <summary>쓸 수 있는 워라밸 포인트. 강제 야근을 거절하면 2점, 연말에 정리하면 1점씩 쌓여요 (E-05).</summary>
        public int LifePoints { get; private set; }

        /// <summary>지금까지 쌓은 워라밸 포인트 합계. 쓴 점수도 셈해요. 칼퇴 문화 조건이에요.</summary>
        public int LifePointsEarned { get; private set; }

        /// <summary>야근을 한 횟수예요. 받은 강제 야근과 마감 야근을 세고(늦게 한 것 포함) 거절은 안 세요 (업적 회사의 등불, 결정 32).</summary>
        public int OvertimeCount { get; private set; }

        /// <summary>강제 야근을 받은 횟수예요. 늦게 받은 것도 세요 (업적 칼퇴의 신, 결정 32).</summary>
        public int ForcedAccepted { get; private set; }

        /// <summary>서버 장애에 대응한 횟수예요. 업무함에서 늦게 한 것도 세요 (업적 첫 장애, 결정 32).</summary>
        public int OutagesHandled { get; private set; }

        /// <summary>칼퇴 문화가 열렸는지.</summary>
        public bool KaltoeUnlocked { get; private set; }

        /// <summary>칼퇴 문화가 열렸다는 안내를 아직 안 보여 줬는지. <see cref="AckKaltoe"/>로 꺼요.</summary>
        public bool KaltoeNewsPending { get; private set; }

        /// <summary>연 취미 id들 (열린 차례).</summary>
        public IReadOnlyCollection<string> Hobbies => _hobbies;

        /// <summary>
        /// 취미를 열 때 깎아 주는 점수예요 (0 또는 1). 비혼이면 1이에요 (인생 초안 4-4). 직장 저장(<c>work_life.hobby_cost_cut</c>)에
        /// 담겨요: 되살릴 때 취미 점수 검사는 저장한 깎기로 해요.
        /// </summary>
        public int HobbyCostCut
        {
            get => _hobbyCostCut;
            set => _hobbyCostCut = value >= 0 && value <= FamilyRules.UnmarriedHobbyCostCut
                ? value
                : throw new ArgumentOutOfRangeException(nameof(value), value, "취미 비용 깎기는 0 또는 1이에요.");
        }

        /// <summary>취미를 열 때 드는 점수예요 (비혼이면 1 깎여요).</summary>
        public int HobbyUnlockCost => WorkRules.HobbyCost - _hobbyCostCut;

        /// <summary>
        /// 강제 야근을 받아요. 실적 +3, 멘탈 -8과 야식(게이지마다 합쳐 한 번에), 상사 호감 +2, 택시비를 받아요 (인생 초안 3-4).
        /// late는 업무함에서 늦게 하는 일이에요: 실적·호감·돈이 절반이고 비용은 그대로예요 (E-02).
        /// </summary>
        public void AcceptOvertime(LateSnack snack, InboxItem late = null)
        {
            if (!Take(late))
            {
                return;
            }

            OvertimeGains(LatePercent(late != null));
            Turn(WorkEventKind.ForcedOvertime);
            WorkRules.ApplySnack(_school, snack, CareerTable.Of(Career).OvertimeMental);
            OvertimeCount++;
            ForcedAccepted++;
        }

        // 업무함에서 늦게 하면 이로운 값이 절반이에요 (E-02).
        private static int LatePercent(bool late) => late ? 50 : 100;

        private void OvertimeGains(int percent)
        {
            AddPerformance(WorkRules.Share(WorkRules.ForcedAcceptPerformance, percent));
            BossFavor = Clamp100(BossFavor + WorkRules.Share(WorkRules.ForcedAcceptFavor, percent));
            _school.AddMoney(WorkRules.Share(WorkRules.TaxiFare, percent));
        }

        /// <summary>강제 야근을 직접 거절해요. 상사 호감 -5, 워라밸 포인트 +2이고 늦게 거절해도 같아요 (E-05).</summary>
        public void DeclineOvertime(InboxItem late = null)
        {
            if (!Take(late))
            {
                return;
            }

            BossFavor = Clamp100(BossFavor + WorkRules.ForcedDeclineFavor);
            EarnLifePoints(WorkRules.DeclinedOvertimePoints);
            Turn(WorkEventKind.ForcedOvertime);
        }

        // 워라밸 포인트를 벌어요. 칼퇴 문화가 열릴 수 있어요.
        private void EarnLifePoints(int points)
        {
            LifePoints += points;
            LifePointsEarned += points;
            CheckKaltoe();
        }

        /// <summary>
        /// 마감 야근이 끝났어요. 성공 실적 +8·500000원·호감 +3, 실패 실적 -5·평판 -3. 택시비와 야식은 늘 받아요. 업무함에서 늦게 하면
        /// 실적·호감·돈의 이로운 값이 절반이고 실패해도 벌점이 없어요 (E-02, 결정 747).
        /// </summary>
        public void FinishDeadline(bool success, LateSnack snack, InboxItem late = null)
        {
            if (!Take(late))
            {
                return;
            }

            int percent = LatePercent(late != null);
            if (success)
            {
                PassDeadline(percent);
            }
            else if (late == null)
            {
                AddPerformance(WorkRules.DeadlineFailPerformance);
                Reputation = Clamp100(Reputation + WorkRules.DeadlineFailReputation);
            }

            _school.AddMoney(WorkRules.Share(WorkRules.TaxiFare, percent));
            WorkRules.ApplySnack(_school, snack);
            OvertimeCount++;
            Turn(WorkEventKind.DeadlineOvertime);
        }

        private void PassDeadline(int percent)
        {
            AddPerformance(WorkRules.Share(WorkRules.DeadlinePassPerformance, percent));
            BossFavor = Clamp100(BossFavor + WorkRules.Share(WorkRules.DeadlinePassFavor, percent));
            _school.AddMoney(WorkRules.Share(WorkRules.DeadlineReward, percent));
        }

        /// <summary>
        /// 서버 장애를 대응했어요. 실적 +3, 평판 +2이고 업무함에서 늦게 하면 절반이에요 (인생 초안 3-7, E-02).
        /// rootCause면 원인까지 찾아요 (게시판 47).
        /// </summary>
        public void HandleOutage(InboxItem late = null, bool rootCause = false)
        {
            if (!Take(late))
            {
                return;
            }

            OutageGains(LatePercent(late != null));
            OutagesHandled++;
            Turn(WorkEventKind.ServerOutage);
            if (rootCause)
            {
                DigUpRootCause();
            }
        }

        private void OutageGains(int percent)
        {
            AddPerformance(WorkRules.Share(WorkRules.OutageFixPerformance, percent));
            Reputation = Clamp100(Reputation + WorkRules.Share(WorkRules.OutageFixReputation, percent));
        }

        /// <summary>워라밸 포인트를 쓸 수 있는지: 1점 이상이고 멘탈이 아직 상한 아래예요 (포인트를 헛되이 쓰지 않게).</summary>
        public bool CanSpendPoint =>
            LifePoints >= 1 && _school.Gauges.Get(GaugeType.Mental) < _school.MaxOf(GaugeType.Mental);

        /// <summary>워라밸 포인트 1점으로 멘탈을 +10 올려요. 포인트가 없거나 멘탈이 이미 상한이면 false예요.</summary>
        public bool SpendPoint()
        {
            if (!CanSpendPoint)
            {
                return false;
            }

            LifePoints--;
            WorkRules.AddSurvival(_school, GaugeType.Mental, WorkRules.PointMental);
            return true;
        }

        /// <summary>그 취미를 지금 열 수 있는지: 포인트가 3점 이상이고 아직 안 열었어요. 모르는 id는 false예요.</summary>
        public bool CanUnlockHobby(string hobbyId)
        {
            return Array.IndexOf(s_hobbyIds, hobbyId) >= 0 && !_hobbies.Contains(hobbyId)
                && LifePoints >= HobbyUnlockCost;
        }

        /// <summary>워라밸 포인트 3점으로 취미를 열어요. 열 수 없으면 false, 모르는 id는 예외예요.</summary>
        public bool UnlockHobby(string hobbyId)
        {
            if (Array.IndexOf(s_hobbyIds, hobbyId) < 0)
            {
                throw new ArgumentException("모르는 취미예요: " + hobbyId, nameof(hobbyId));
            }

            if (!CanUnlockHobby(hobbyId))
            {
                return false;
            }

            LifePoints -= HobbyUnlockCost;
            _hobbies.Add(hobbyId);
            return true;
        }

        /// <summary>칼퇴 문화 안내를 보여 줬어요. 안내 표시를 꺼요.</summary>
        public void AckKaltoe() => KaltoeNewsPending = false;

        // 칼퇴 문화는 조건이 처음 맞는 순간 한 번만 열려요 (E9). 이미 뽑은 올해 일정은 그대로예요.
        private void CheckKaltoe()
        {
            if (!KaltoeUnlocked && WorkRules.KaltoeReady(Level, LifePointsEarned))
            {
                KaltoeUnlocked = true;
                KaltoeNewsPending = true;
            }
        }

        // ---- 저장·불러오기 (구현계획_저장 Task 4a, 결정 382) ----

        private void BalanceToSave(WorkLifeSaveData life)
        {
            life.life_points = LifePoints;
            life.life_points_earned = LifePointsEarned;
            life.overtime_count = OvertimeCount;
            life.forced_accepted = ForcedAccepted;
            life.outages_handled = OutagesHandled;
            life.kaltoe_unlocked = KaltoeUnlocked;
            life.kaltoe_news_pending = KaltoeNewsPending;
            life.hobbies = new List<string>(_hobbies);
            life.hobby_cost_cut = _hobbyCostCut;
            life.office_breakup = _officeBreakup;
            ParentalToSave(life);
        }

        // 쓴 점수(남은 점수 아래)와 취미 값(저장한 깎기를 뺀 점수씩)은 번 점수를 넘지 않아요. 받은 강제 야근은 야근 횟수에 들어가요.
        private void CheckBalanceSave(WorkLifeSaveData life)
        {
            bool counts = life.life_points >= 0 && life.overtime_count >= 0 && life.outages_handled >= 0
                && life.forced_accepted >= 0 && life.forced_accepted <= life.overtime_count;
            bool hobbies = life.hobbies != null && life.hobbies.All(id => Array.IndexOf(s_hobbyIds, id) >= 0)
                && life.hobbies.Distinct().Count() == life.hobbies.Count;
            bool cut = life.hobby_cost_cut >= 0 && life.hobby_cost_cut <= FamilyRules.UnmarriedHobbyCostCut;
            bool points = hobbies && cut && life.life_points
                + life.hobbies.Count * (WorkRules.HobbyCost - life.hobby_cost_cut) <= life.life_points_earned;
            bool kaltoe = life.kaltoe_unlocked || !life.kaltoe_news_pending;
            if (!counts || !points || !kaltoe)
            {
                throw new ArgumentException("직장 세이브의 워라밸 값이 맞지 않아요.", nameof(life));
            }

            CheckParentalSave(life);
        }

        private void RestoreBalance(WorkLifeSaveData life)
        {
            LifePoints = life.life_points;
            LifePointsEarned = life.life_points_earned;
            OvertimeCount = life.overtime_count;
            ForcedAccepted = life.forced_accepted;
            OutagesHandled = life.outages_handled;
            KaltoeUnlocked = life.kaltoe_unlocked;
            KaltoeNewsPending = life.kaltoe_news_pending;
            _hobbies.AddRange(life.hobbies);
            _hobbyCostCut = life.hobby_cost_cut;
            _officeBreakup = life.office_breakup;
            RestoreParental(life);
        }

        private static int Clamp100(int value) => Math.Max(0, Math.Min(100, value));
    }
}
