using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>칸을 시작하기 전에 취업 쪽에서 먼저 띄울 화면이에요 (취업 구현 계획 Task 9).</summary>
    public enum JobStep
    {
        /// <summary>취업 화면 없이 기존 흐름(칸 시작, 또는 학교를 끝낸 화면)대로 가요.</summary>
        None,
        /// <summary>해 시작: 진로 고르기(SCR-35).</summary>
        PickCareer,
        /// <summary>취준 해 칸 4개가 끝나 지원 시즌을 열어요(SCR-36).</summary>
        OpenSeason,
        /// <summary>지원 시즌 중: 회사 고르기(SCR-36)로 돌아가요.</summary>
        CompanyPick,
        /// <summary>합격했거나 입사했어요: POP-20 또는 입사(SCR-37).</summary>
        Join,
        ShopPick,
    }

    /// <summary>
    /// 취업을 시작한 판에서 다음 화면을 골라요. 취업을 시작한 뒤에는 학교를 끝낸 화면(졸업·진로 성향)으로
    /// 다시 가지 않아요 (취준 해가 끝날 때마다 IsSchoolLifeComplete가 true가 되기 때문).
    /// </summary>
    public static class JobFlow
    {
        /// <summary>취업 세션(없으면 null)의 단계로 다음 화면을 정해요.</summary>
        public static JobStep BeforeSlot(JobSearchSession job)
        {
            if (job == null)
            {
                return JobStep.None;
            }

            switch (job.Phase)
            {
                case JobPhase.PickCareer:
                    return JobStep.PickCareer;
                case JobPhase.Preparing:
                    return !job.SeasonReady ? JobStep.None
                        : job.Career == Career.Shop ? JobStep.ShopPick : JobStep.OpenSeason;
                case JobPhase.Season:
                    return JobStep.CompanyPick;
                case JobPhase.Hired:
                case JobPhase.Joined:
                    return JobStep.Join;
                default:
                    return JobStep.None;
            }
        }
    }
}
