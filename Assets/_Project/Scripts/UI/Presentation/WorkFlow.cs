using System;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>칸을 시작하기 전에 직장 쪽에서 먼저 띄울 화면이에요 (직장 뼈대 구현 계획 Task 6).</summary>
    public enum WorkStep
    {
        /// <summary>직장 화면 없이 칸을 시작해요.</summary>
        None,
        /// <summary>채운 엔딩 카드를 띄워요 (결정 439·494).</summary>
        Ending,
        /// <summary>은퇴한 판의 노후 카드예요 (결정 440).</summary>
        OldAge,
        /// <summary>해가 끝나 업무함에 남은 일을 정리해요. 시험·결산보다 먼저예요 (게시판 48·72, 결정 580).</summary>
        Inbox,
        /// <summary>심사 해가 끝나 결산 앞에 승진 시험을 봐요 (구현계획_승진시험 P2, 결정 344).</summary>
        Exam,
        /// <summary>개발자가 시니어가 되어 트랙(기술·관리)을 골라요 (구현계획_승진시험 P6).</summary>
        Track,
        /// <summary>4단계 개발자가 된 결산 뒤 서버 증설을 골라요 (구현계획_개발자특화 Task 6, Q2 A).</summary>
        Servers,
        /// <summary>두 번째 누락부터 누락한 결산 뒤 이직 제안 카드를 띄워요 (구현계획_이직휴직 C9).</summary>
        TransferOffer,
        /// <summary>한 해(칸 4개)가 끝나 연말 결산 카드를 띄워요 (설계 3-5).</summary>
        YearEnd,
    }

    /// <summary>
    /// 직장을 시작한 판에서 다음 화면을 골라요. 직장이 시작되면 취업 분기(JobFlow)를 타지 않아요
    /// (입사 뒤 JobPhase.Joined가 계속 Join을 돌려주기 때문).
    /// </summary>
    public static class WorkFlow
    {
        /// <summary>
        /// 직장 세션(없으면 null)으로 다음 화면을 정해요. 새로 채운 엔딩(endingDue, 취준 해에도)이 맨 앞이지만, 승진 시험이나
        /// 결산을 기다리는 중(YearEndPending)이면 결산 바로 뒤로 미뤄요 (결정 506). 그다음은 노후 → 트랙 → 서버 증설 → 이직 제안 → 업무함
        /// 정리 → 시험 → 결산 순서예요 (구현계획_승진시험 Task 5, 구현계획_개발자특화 Task 6, 구현계획_이직휴직 Task 6, 결정 580).
        /// 시험을 본 뒤에는 곧바로 결산이라 그사이 칸이 시작되지 않아요.
        /// </summary>
        public static WorkStep BeforeSlot(WorkSession work, bool endingDue = false)
        {
            // 결산(과 그 앞의 승진 시험)이 먼저고, 엔딩 카드는 결산 바로 뒤예요 (결정 506).
            bool ending = endingDue && !(work != null && work.YearEndPending);
            if (ending || work == null)
            {
                return ending ? WorkStep.Ending : WorkStep.None;
            }

            return work.IsRetired ? WorkStep.OldAge
                : work.TrackPending ? WorkStep.Track
                : work.ServerOfferPending ? WorkStep.Servers
                : work.TransferOfferPending ? WorkStep.TransferOffer
                : work.InboxReviewDue ? WorkStep.Inbox
                : work.ExamDue ? WorkStep.Exam
                : work.YearEndPending ? WorkStep.YearEnd : WorkStep.None;
        }

        /// <summary>
        /// 직장 사건 말풍선이 뜰 수 있는 칸인지예요. 여행(놀러가기)·입원 칸에서는 뜨지 않고 줄에서 기다려요
        /// (구현계획_직장말풍선 E1, 결정 350).
        /// </summary>
        public static bool EventsOpen(SlotKind kind, Place place) => WorkEvents.OpenIn(kind, place);

        /// <summary>
        /// 휴직(입원)·육아휴직(육아 칸)인지예요. 휴직 중에는 주말 출근을 못 해요 (구현계획_주말출근 Task 4, 결정 133·472).
        /// </summary>
        public static bool OnLeave(SlotKind kind) => kind == SlotKind.Hospital || kind == SlotKind.Parenting;

        /// <summary>
        /// 동기 단톡방 카드를 띄울지예요. 승진에서 누락한 해만이고, 정년 해는 다음 심사가 없어서 띄우지 않아요.
        /// 사직 결산도 띄우지 않아요 (결정 414).
        /// </summary>
        public static bool OpensGroupChat(YearEndReport report)
        {
            return report.Promotion == PromotionOutcome.Missed && !report.Retired && !report.Resigned;
        }

        /// <summary>
        /// 취업 세션을 떼어 낸 뒤 직장을 시작해요. 취업 Detach가 보기 거르기를 비우므로 순서가 바뀌면
        /// 직장의 보기 거르기(회사원 부업 닫기 등)가 지워져요.
        /// </summary>
        public static void Start(JobSearchSession job, WorkSession work)
        {
            if (work == null)
            {
                throw new ArgumentNullException(nameof(work));
            }

            job?.Detach();
            work.Begin();
        }

        /// <summary>
        /// 사직 뒤 다시 합격한 회사로 재입사해요 (구현계획_이직휴직 C11). Start와 같이 취업 세션을 먼저 떼어 내야
        /// 재입사가 다시 붙인 직장 보기 거르기가 지워지지 않아요.
        /// </summary>
        public static void Rejoin(JobSearchSession job, WorkSession work, WorkStart next)
        {
            if (work == null)
            {
                throw new ArgumentNullException(nameof(work));
            }

            job?.Detach();
            work.Rejoin(next);
        }
    }
}
