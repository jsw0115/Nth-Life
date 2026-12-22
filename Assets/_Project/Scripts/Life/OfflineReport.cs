using System;
using System.Collections.Generic;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>꺼 둔 동안 진행의 규칙 값이에요 (구현계획_오프라인 O1·O7, 결정 236·357).</summary>
    public static class OfflineRules
    {
        /// <summary>꺼 둔 시간의 상한(밀리초): 8시간이에요.</summary>
        public const long CapMillis = 28800000;

        /// <summary>
        /// 생존 게이지의 바닥 값이에요 (결정 236 "최저 10%"). 시작할 때 이보다 낮던 게이지는 그 값이 바닥이에요 (올리지 않음).
        /// </summary>
        public const int SurvivalFloor = 10;

        /// <summary>
        /// 꺼 둔 시간(밀리초)이에요: 지금 − settledUntil(유닉스 밀리초). 지금이 더 앞이면(시계 역행) 0이고 clockBack이 true예요.
        /// 상한은 여기서 자르지 않고 <see cref="OfflineRun.Run"/>이 잘라요.
        /// </summary>
        public static long Elapsed(long settledUntil, DateTime nowUtc, out bool clockBack)
        {
            DateTime utc = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
            long diff = new DateTimeOffset(utc).ToUnixTimeMilliseconds() - settledUntil;
            clockBack = diff < 0;
            return clockBack ? 0 : diff;
        }
    }

    /// <summary>꺼 둔 진행이 멈춘 까닭이에요 (O5).</summary>
    public enum OfflineStop
    {
        /// <summary>시간을 다 썼어요 (호스트가 멈출 일이 없을 때도 이 값을 돌려줘요).</summary>
        TimeUsed,

        /// <summary>단계 화면을 띄울 차례예요 (연말 결산, 트랙·증설·이직 제안, 시험, 입시·대학·취업 화면).</summary>
        StageStep,

        /// <summary>고르는 칸이 시작됐어요. 위험해서 멈춘 칸도 같아요.</summary>
        NeedsChoice,

        /// <summary>입원 칸이 시작됐어요.</summary>
        Hospital,

        /// <summary>가족 사건 같은 팝업을 띄울 차례예요.</summary>
        Popup,

        /// <summary>기간(휴학·병역 같은 한 해짜리)이 끝났어요.</summary>
        SpanEnded,
    }

    /// <summary>꺼 둔 동안 진행한 결과예요. 요약 팝업이 이 값을 보여 줘요 (O10).</summary>
    public sealed class OfflineReport
    {
        /// <summary>꺼 둔 시간(밀리초). 상한을 자르기 전 값이에요.</summary>
        public long OfflineMillis { get; set; }

        /// <summary>실제로 진행한 시간(밀리초). 상한과 멈춤 때문에 꺼 둔 시간보다 짧을 수 있어요.</summary>
        public long UsedMillis { get; set; }

        /// <summary>꺼 둔 시간이 상한(8시간)을 넘었는지.</summary>
        public bool Capped { get; set; }

        /// <summary>시계가 거꾸로 가서 0으로 쳤는지 (O1).</summary>
        public bool ClockBack { get; set; }

        /// <summary>지난 날 수.</summary>
        public int Days { get; set; }

        /// <summary>진행 앞의 돈.</summary>
        public long MoneyBefore { get; set; }

        /// <summary>진행 뒤의 돈.</summary>
        public long MoneyAfter { get; set; }

        /// <summary>월급을 받은 횟수.</summary>
        public int Pays { get; set; }

        /// <summary>진행 앞뒤의 생존 게이지 변화예요 (게시판 46).</summary>
        public Dictionary<GaugeType, int> GaugeChanges { get; } = new Dictionary<GaugeType, int>();

        /// <summary>단계 화면 앞에서 멈췄을 때 그 화면 이름이에요 (게시판 79). 모르면 빈 글자예요.</summary>
        public string StopName { get; set; } = string.Empty;

        /// <summary>놓친 사건 줄 (날짜 순서).</summary>
        public List<string> Lines { get; } = new List<string>();

        /// <summary>놓친 서버 장애의 장애 리포트 줄 (O6).</summary>
        public List<string> OutageReports { get; } = new List<string>();

        /// <summary>멈춘 까닭.</summary>
        public OfflineStop Stop { get; set; }
    }

    /// <summary>
    /// <see cref="OfflineRun"/>이 칸 사이마다 부르는 호스트예요. 컨트롤러가 맡아요: 멈출 일(단계 화면·팝업)을 알려 주고,
    /// 돈 세션 같은 곁다리 하루 처리를 해요.
    /// </summary>
    public interface IOfflineHost
    {
        /// <summary>다음 칸을 시작하기 전에 불러요. 멈출 일이 없으면 <see cref="OfflineStop.TimeUsed"/>, 있으면 그 종류예요.</summary>
        OfflineStop BeforeNextSlot();

        /// <summary>칸 하나가 끝날 때마다 불러요.</summary>
        void AfterSlot(OfflineReport report);

        /// <summary>하루가 지날 때마다(직장 하루 처리와 생존 바닥을 끝낸 뒤) 불러요.</summary>
        void AfterDay(OfflineReport report);
    }
}
