using System;
using System.Collections.Generic;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 꺼 둔 동안 진행의 요약 팝업이에요 (구현계획_오프라인 O10, 결정 357). 가족 사건 팝업 모양을 그대로 써요.
    /// 문구는 제안 문구예요.
    /// </summary>
    public static class OfflinePresenter
    {
        /// <summary>요약 팝업의 제목이에요.</summary>
        public const string Title = "꺼 둔 동안";

        /// <summary>사건·장애 리포트 줄을 이만큼까지만 보여 줘요. 팝업에 스크롤이 없어서예요 (제안값).</summary>
        public const int MaxEventLines = 6;

        /// <summary>이보다 짧게 비웠고 일이 없었으면 팝업을 건너뛰어요 (초안, 게시판 46).</summary>
        public const long QuietMillis = 5 * 60 * 1000L;

        /// <summary>
        /// 팝업을 띄울 만한지: 시계가 거꾸로 갔거나, 하루라도 지났는데 짧고 조용한 외출이 아니었을 때예요 (O10, 게시판 46).
        /// </summary>
        public static bool Worth(OfflineReport r) => r.ClockBack || (r.Days > 0 && !Quiet(r));

        private static bool Quiet(OfflineReport r) => r.OfflineMillis < QuietMillis && r.Stop == OfflineStop.TimeUsed
            && r.Pays == 0 && r.Lines.Count == 0 && r.OutageReports.Count == 0;

        /// <summary>
        /// 요약 팝업 값이에요. 줄 순서: 꺼 둔 시간(시계가 거꾸로 가면 그 안내), 8시간 상한, 번 돈, 월급 횟수,
        /// 놓친 사건, 장애 리포트(둘을 합해 <see cref="MaxEventLines"/>줄까지), 멈춘 까닭. 월급 줄은 월급을 받았을 때(Pays &gt; 0)만 나와요.
        /// </summary>
        public static FamilyPopupData Summary(OfflineReport r)
        {
            var lines = new List<string>();
            AddTime(lines, r);
            AddMoney(lines, r);
            AddGauges(lines, r);
            AddEvents(lines, r);
            string stop = UiText.OfflineStopText(r.Stop, r.StopName);
            if (stop.Length > 0)
            {
                lines.Add(stop);
            }

            return new FamilyPopupData { Title = Title, Message = string.Join("\n", lines) };
        }

        /// <summary>
        /// 꺼 둔 동안 낸 대출 상환액 줄: "대출 상환 1,878,876원 · 남은 대출 340,000,000원". 전세 대출(이자만 내요)은 "대출 이자"예요
        /// (구현계획_주거 H5, 최종 리뷰 B, 제안 문구).
        /// </summary>
        public static string LoanLine(long repaid, long left, bool interestOnly = false) =>
            $"{(interestOnly ? "대출 이자" : "대출 상환")} {UiText.Number(repaid)}원 · 남은 대출 {UiText.Number(left)}원";

        /// <summary>꺼 둔 동안 낸 생활비 대출 납입액 줄: "생활비 대출 상환 300,000원 · 남은 생활비 대출 5,000,000원" (결정 544, 제안 문구).</summary>
        public static string LivingLine(long repaid, long left) =>
            $"생활비 대출 상환 {UiText.Number(repaid)}원 · 남은 생활비 대출 {UiText.Number(left)}원";

        /// <summary>꺼 둔 동안 받은 청년월세 지원금 줄: "청년월세 지원 +200,000원" (결정 463, 제안 문구).</summary>
        public static string SubsidyLine(long received) => $"청년월세 지원 +{UiText.Number(received)}원";

        /// <summary>꺼 둔 동안 받은 부모급여 줄: "부모급여 +1,000,000원" (결정 437, 제안 문구).</summary>
        public static string BenefitLine(long received) => $"부모급여 +{UiText.Number(received)}원";

        /// <summary>월급날 상환이 모자라 꺼 둔 진행이 멈춘 까닭 줄: "월급날 대출 상환에 878,876원이 모자라 멈췄어요" (결정 536, 제안 문구).</summary>
        public static string ShortLine(long shortfall) => $"월급날 대출 상환에 {UiText.Number(shortfall)}원이 모자라 멈췄어요";

        /// <summary>꺼 둔 동안 생활비 대출 마감을 넘겨 인생이 끝난 까닭 줄이에요. 노후 결과 카드 줄과 같아요 (결정 534, 제안 문구).</summary>
        public const string DebtEndLine = "생활비 대출을 다 못 갚아 인생이 끝나요";

        private static void AddTime(List<string> lines, OfflineReport r)
        {
            if (r.ClockBack)
            {
                lines.Add("기기 시계가 뒤로 가서 진행하지 않았어요");
                return;
            }

            lines.Add($"꺼 둔 시간 {UiText.Duration(r.OfflineMillis)} · {r.Days}일 지났어요");
            if (r.Capped && r.Stop == OfflineStop.TimeUsed) // 8시간을 정말 다 썼을 때만이에요 (게시판 79)
            {
                lines.Add($"{OfflineRules.CapMillis / 3600000L}시간까지만 진행했어요");
            }
        }

        // "체력 −12 · 멘탈 +3": 바뀐 생존 게이지만 한 줄이에요 (게시판 46).
        private static void AddGauges(List<string> lines, OfflineReport r)
        {
            var parts = new List<string>();
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                if (r.GaugeChanges.TryGetValue(type, out int change) && change != 0)
                {
                    parts.Add($"{UiText.GaugeName(type)} {UiText.Signed(change)}");
                }
            }

            if (parts.Count > 0)
            {
                lines.Add(string.Join(" · ", parts));
            }
        }

        // 놓친 사건 줄 다음에 장애 리포트 줄이에요. 넘치는 줄은 "그 밖에 N건 더 있었어요" 한 줄로 세요 (제안 문구).
        private static void AddEvents(List<string> lines, OfflineReport r)
        {
            var events = new List<string>(r.Lines);
            foreach (string report in r.OutageReports)
            {
                events.Add("장애 리포트 · " + report);
            }

            int shown = Math.Min(events.Count, MaxEventLines);
            lines.AddRange(events.GetRange(0, shown));
            if (events.Count > shown)
            {
                lines.Add($"그 밖에 {events.Count - shown}건 더 있었어요");
            }
        }

        private static void AddMoney(List<string> lines, OfflineReport r)
        {
            long gain = r.MoneyAfter - r.MoneyBefore;
            if (gain > 0)
            {
                lines.Add("번 돈 +" + UiText.Money(gain));
            }
            else if (gain < 0)
            {
                lines.Add("쓴 돈 −" + UiText.Money(-gain));
            }

            if (r.Pays > 0)
            {
                lines.Add($"월급 {r.Pays}번");
            }
        }
    }
}
