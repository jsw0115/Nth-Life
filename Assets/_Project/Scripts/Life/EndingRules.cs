using System.Collections.Generic;

namespace NthLife.Life
{
    /// <summary>
    /// 엔딩이에요 (결정 8·31·147). 적은 차례가 곧 남는 엔딩의 우선순위고, 조기 종료는 항상 마지막이에요 (결정 448, 임시 순서 초안).
    /// </summary>
    public enum EndingKind
    {
        /// <summary>투자의 신.</summary>
        InvestGod,
        /// <summary>대표.</summary>
        Ceo,
        /// <summary>CTO.</summary>
        Cto,
        /// <summary>연구소장 (게시판 13). 새 정점은 대표·CTO 옆이에요 (결정 656). 저장은 이름이라 가운데에 넣어도 돼요.</summary>
        LabDirector,
        /// <summary>국장: 공무원의 맨 위 직급이에요 (결정 656).</summary>
        Bureau,
        /// <summary>우리 동네 브랜드: 가게의 맨 위 단계예요 (결정 656).</summary>
        LocalBrand,
        /// <summary>파이어족.</summary>
        Fire,
        /// <summary>정년퇴직.</summary>
        FullRetirement,
        /// <summary>행복한 노후.</summary>
        HappyOld,
        /// <summary>조기 종료.</summary>
        EarlyEnd,
    }

    /// <summary>엔딩 조건을 볼 때 쓰는 지금의 값이에요.</summary>
    public readonly struct EndingFacts
    {
        public EndingFacts(
            Career career, WorkTrack track, int level, int age, long netWorth, long investGain, bool fullTenureRetired)
        {
            Career = career;
            Track = track;
            Level = level;
            Age = age;
            NetWorth = netWorth;
            InvestGain = investGain;
            FullTenureRetired = fullTenureRetired;
        }

        public Career Career { get; }

        public WorkTrack Track { get; }

        public int Level { get; }

        public int Age { get; }

        public long NetWorth { get; }

        /// <summary>주식 이익이에요 (판 것 + 들고 있는 것, 결정 489).</summary>
        public long InvestGain { get; }

        /// <summary>정년 나이에 그 회사 10년을 채우고 은퇴했는지예요 (결정 345). 나이와 근속은 부르는 쪽이 봐요.</summary>
        public bool FullTenureRetired { get; }
    }

    /// <summary>엔딩 조건이에요 (구현계획_엔딩대물림 Task 1). 파이어족 자산은 <see cref="FinanceRules.FireGoal"/>이에요.</summary>
    public static class EndingRules
    {
        /// <summary>파이어족이 되는 가장 늦은 나이예요. 초안, 결정 121.</summary>
        public const int FireMaxAge = 45;

        /// <summary>투자의 신 순자산 목표(원)예요. 그 절반 이상이 투자로 번 돈이어야 해요. 초안, 결정 122.</summary>
        public const long InvestGodGoal = 5_000_000_000L;

        /// <summary>행복한 노후의 건강·멘탈 기준이에요. 초안, 결정 159.</summary>
        public const int HappyMin = 50;

        /// <summary>인생을 정산하는 나이예요. 초안, 결정 144.</summary>
        public const int HappyAge = 100;

        // 우선순위 차례예요. 행복한 노후와 조기 종료는 정산 때 따로 봐요.
        private static readonly EndingKind[] s_asked =
        {
            EndingKind.InvestGod, EndingKind.Ceo, EndingKind.Cto, EndingKind.LabDirector, EndingKind.Bureau,
            EndingKind.LocalBrand, EndingKind.Fire,
            EndingKind.FullRetirement,
        };

        /// <summary>지금 채운 엔딩이에요. 우선순위 차례로 줘요.</summary>
        public static IReadOnlyList<EndingKind> Met(EndingFacts f)
        {
            var met = new List<EndingKind>();
            foreach (EndingKind kind in s_asked)
            {
                if (IsMet(kind, f))
                {
                    met.Add(kind);
                }
            }

            return met;
        }

        /// <summary>100세 정산 때 행복한 노후인지예요 (결정 147·159). 빚이 남으면 아니에요 (게시판 77).</summary>
        public static bool IsHappyOld(int age, int health, int mental, bool inDebt)
        {
            return !inDebt && age >= HappyAge && health >= HappyMin && mental >= HappyMin;
        }

        // 트랙 없는 새 직업의 정점은 그 직업의 맨 위 직급이에요 (결정 656).
        private static bool IsPeak(EndingKind kind, EndingFacts f) => CareerTable.Of(f.Career).Peak == kind
            && f.Level >= WorkRules.TopLevelOf(f.Career, f.Track);

        private static bool IsMet(EndingKind kind, EndingFacts f)
        {
            bool developer = f.Career == Career.Developer;
            return kind switch
            {
                EndingKind.InvestGod => f.NetWorth >= InvestGodGoal && f.InvestGain * 2 >= f.NetWorth,
                EndingKind.Ceo => developer && f.Track == WorkTrack.Management
                    && f.Level >= WorkRules.ManagementTopLevel,
                EndingKind.Cto => developer && f.Track == WorkTrack.Tech && f.Level >= WorkRules.TopLevel,
                EndingKind.LabDirector => IsPeak(kind, f),
                EndingKind.Bureau => IsPeak(kind, f),
                EndingKind.LocalBrand => IsPeak(kind, f),
                EndingKind.Fire => f.Age <= FireMaxAge && f.NetWorth >= FinanceRules.FireGoal,
                EndingKind.FullRetirement => f.FullTenureRetired,
                _ => false,
            };
        }
    }
}
