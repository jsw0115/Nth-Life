using System.Collections.Generic;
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

        /// <summary>팝업을 띄울 만한지: 하루도 안 지났고 시계가 거꾸로 가지도 않았으면 띄우지 않아요 (O10).</summary>
        public static bool Worth(OfflineReport r) => r.Days > 0 || r.ClockBack;

        /// <summary>
        /// 요약 팝업 값이에요. 줄 순서: 꺼 둔 시간(시계가 거꾸로 가면 그 안내), 8시간 상한, 번 돈, 월급 횟수,
        /// 놓친 사건, 장애 리포트, 멈춘 까닭. 월급 줄은 월급을 받았을 때(Pays &gt; 0)만 나와요.
        /// </summary>
        public static FamilyPopupData Summary(OfflineReport r)
        {
            var lines = new List<string>();
            AddTime(lines, r);
            AddMoney(lines, r);
            foreach (string line in r.Lines)
            {
                lines.Add(line);
            }

            foreach (string report in r.OutageReports)
            {
                lines.Add("장애 리포트 · " + report);
            }

            string stop = UiText.OfflineStopText(r.Stop);
            if (stop.Length > 0)
            {
                lines.Add(stop);
            }

            return new FamilyPopupData { Title = Title, Message = string.Join("\n", lines) };
        }

        private static void AddTime(List<string> lines, OfflineReport r)
        {
            if (r.ClockBack)
            {
                lines.Add("기기 시계가 뒤로 가서 진행하지 않았어요");
                return;
            }

            lines.Add($"꺼 둔 시간 {UiText.Duration(r.OfflineMillis)} · {r.Days}일 지났어요");
            if (r.Capped)
            {
                lines.Add($"{OfflineRules.CapMillis / 3600000L}시간까지만 진행했어요");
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
