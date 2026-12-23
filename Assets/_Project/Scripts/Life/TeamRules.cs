using System;

namespace NthLife.Life
{
    /// <summary>
    /// 일터 팀(팀원·부서·장비)의 수치와 가격이에요. 팀 수치는 모두 여기에만 둬요.
    /// 숫자는 모두 초안이에요 (결정 561~568). 바꾸려면 이 파일만 고쳐요.
    /// </summary>
    public static class TeamRules
    {
        /// <summary>팀원을 고용할 수 있는 직급이에요 (초안, 결정 561).</summary>
        public const int HireLevel = 2;

        /// <summary>팀원에게 부서를 정해 줄 수 있는 직급이에요 (초안, 결정 561).</summary>
        public const int DeptLevel = 3;

        /// <summary>팀원은 최대 3명이에요 (초안, 결정 561).</summary>
        public const int MaxMembers = 3;

        /// <summary>고용 비용은 월급 몇 개월치인지예요 (초안, 결정 562).</summary>
        public const int HireMonths = 2;

        /// <summary>팀원 1명이 연초 성과에 더하는 값이에요. 개발 부서가 아닐 때예요 (초안, 결정 563).</summary>
        public const int MemberPerformance = 2;

        /// <summary>개발 부서 팀원 1명이 연초 성과에 더하는 값이에요 (초안, 결정 563).</summary>
        public const int DevPerformance = 3;

        /// <summary>기획 부서 팀원 1명이 연초 평판에 더하는 값이에요 (초안, 결정 563).</summary>
        public const int PlanningReputation = 1;

        /// <summary>영업 부서 팀원 1명이 보너스에 더하는 퍼센트예요 (초안, 결정 563).</summary>
        public const int SalesBonusPercent = 10;

        /// <summary>모니터 값은 월급 몇 개월치인지예요 (초안, 결정 564).</summary>
        public const int MonitorMonths = 3;

        /// <summary>의자 값은 월급 몇 개월치인지예요 (초안, 결정 564).</summary>
        public const int ChairMonths = 2;

        /// <summary>커피머신 값은 월급 몇 개월치인지예요 (초안, 결정 564).</summary>
        public const int CoffeeMonths = 1;

        /// <summary>모니터가 연초 성과에 더하는 값이에요 (초안, 결정 564).</summary>
        public const int MonitorPerformance = 3;

        /// <summary>의자가 휴식 회복에 더하는 퍼센트예요 (초안, 결정 564).</summary>
        public const int ChairRestPercent = 10;

        /// <summary>팀원 피로의 가장 큰 값이에요. 이 값이 되면 사직서를 내요 (초안, 결정 565).</summary>
        public const int FatigueMax = 4;

        /// <summary>해마다 팀원 피로가 느는 값이에요 (초안, 결정 565).</summary>
        public const int FatiguePerYear = 1;

        /// <summary>커피머신이 있으면 피로가 몇 해에 한 번 느는지예요 (초안, 결정 565).</summary>
        public const int CoffeeYears = 2;

        /// <summary>[면담]이 내 멘탈에 더하는 값이에요 (초안, 결정 565).</summary>
        public const int InterviewMental = -8;

        /// <summary>[면담]이 그 팀원 피로에 더하는 값이에요 (초안, 결정 565).</summary>
        public const int InterviewFatigue = -2;

        /// <summary>[송별회]로 보낼 때 평판에 더하는 값이에요 (초안, 결정 565).</summary>
        public const int FarewellReputation = 2;

        /// <summary>팀원 이름 목록이에요. 고용할 때 순서대로 써요 (초안, 결정 562).</summary>
        public static readonly string[] s_names = { "민지", "준호", "서연", "도윤", "하준", "지우" };

        /// <summary>성과급에 영업 팀원 수만큼 배율을 곱해요. 반올림해서 정수로 돌려주고 0이면 0이에요 (초안, 결정 563).</summary>
        public static int SalesBonus(int bonus, int salesCount) => (int)Math.Round(
            (long)bonus * (100 + SalesBonusPercent * salesCount) / 100.0, MidpointRounding.AwayFromZero);

        /// <summary>맡긴 일과 부서의 짝이에요: 개발 = 서버 장애, 기획 = 마감, 영업 = 야근(거래처 일) (E-03).</summary>
        public static bool Matches(Dept dept, WorkEventKind kind) =>
            (dept == Dept.Dev && kind == WorkEventKind.ServerOutage)
            || (dept == Dept.Planning && kind == WorkEventKind.DeadlineOvertime)
            || (dept == Dept.Sales && kind == WorkEventKind.ForcedOvertime);

        /// <summary>맡겨서 올라가는 피로는 여기까지예요. 이 값이면 더 못 맡겨요 (결정 663, 초안).</summary>
        public const int MaxDelegatedFatigue = 3;

        /// <summary>맡긴 일의 보상 비율(%)이에요: 부서가 맞으면 4분의 3, 아니면 절반이에요 (결정 662, 초안).</summary>
        public static int DelegatePercent(Dept dept, WorkEventKind kind) => Matches(dept, kind) ? 75 : 50;

        /// <summary>고용 비용이에요. 월급(MonthlyPay)이 int라 long으로 계산해요 (결정 355).</summary>
        public static long HireCost(int monthlyPay) => (long)monthlyPay * HireMonths;

        /// <summary>[송별회] 비용이에요: 월급 0.5개월분(월급 ÷ 2)을 long으로 계산해요 (초안, 결정 355·565).</summary>
        public static long FarewellCost(int monthlyPay) => (long)monthlyPay / 2;

        /// <summary>장비 값이에요. 월급 몇 개월치를 long으로 계산해요 (결정 355).</summary>
        public static long EquipmentCost(Equipment equipment, int monthlyPay)
        {
            switch (equipment)
            {
                case Equipment.Monitor: return (long)monthlyPay * MonitorMonths;
                case Equipment.Chair: return (long)monthlyPay * ChairMonths;
                case Equipment.Coffee: return (long)monthlyPay * CoffeeMonths;
                default: throw new ArgumentOutOfRangeException(nameof(equipment));
            }
        }
    }
}
