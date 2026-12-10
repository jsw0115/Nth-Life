using System;
using System.Collections.Generic;
using NthLife.Core;

namespace NthLife.Life
{
    /// <summary>가상 기업의 업종이에요 (결정 128). 업종마다 기업이 2곳씩 있어요.</summary>
    public enum StockSector
    {
        /// <summary>IT.</summary>
        It,

        /// <summary>반도체.</summary>
        Chip,

        /// <summary>식품.</summary>
        Food,

        /// <summary>금융.</summary>
        Finance,

        /// <summary>건설.</summary>
        Build,
    }

    /// <summary>가상 기업 하나의 이름과 업종이에요. 실제 기업과 관계없어요 (결정 128).</summary>
    public sealed class StockInfo
    {
        /// <summary>이름과 업종으로 만들어요.</summary>
        public StockInfo(string name, StockSector sector)
        {
            Name = name;
            Sector = sector;
        }

        /// <summary>기업 이름.</summary>
        public string Name { get; }

        /// <summary>기업 업종.</summary>
        public StockSector Sector { get; }
    }

    /// <summary>신문이 알려 주는 한 해 업종 힌트예요. 60%만 맞아요 (결정 243).</summary>
    public sealed class StockHint
    {
        /// <summary>업종과 오름 여부로 만들어요.</summary>
        public StockHint(StockSector sector, bool up)
        {
            Sector = sector;
            Up = up;
        }

        /// <summary>힌트가 가리키는 업종.</summary>
        public StockSector Sector { get; }

        /// <summary>그 업종 뉴스가 오른다고 알려 주면 true.</summary>
        public bool Up { get; }
    }

    /// <summary>
    /// 가상 기업 10곳 주식 시장이에요 (결정 128·143·242·243·372, 인생 초안 5장·5-1). 수치는 모두 초안이에요.
    /// 한 해를 PlanYear로 정하고(목표 가격), 달마다 CloseMonth로 그래프를 한 칸씩 그려요(제안: 12칸 선형).
    /// 연말 SettleYear가 결산 가격을 다음 해 처음 가격으로 넘기고 Month를 0으로 되돌려요.
    /// </summary>
    public sealed partial class StockMarket
    {
        private const int MonthsInYear = 12;

        private static readonly StockInfo[] Companies =
        {
            new StockInfo("반짝랩스", StockSector.It), new StockInfo("구름다리소프트", StockSector.It),
            new StockInfo("큰별그룹", StockSector.Chip), new StockInfo("반딧불칩스", StockSector.Chip),
            new StockInfo("햇살한끼", StockSector.Food), new StockInfo("포근푸드", StockSector.Food),
            new StockInfo("차곡증권", StockSector.Finance), new StockInfo("느티나무금융", StockSector.Finance),
            new StockInfo("주춧돌건설", StockSector.Build), new StockInfo("너른터건설", StockSector.Build),
        };

        private readonly long[] _start = new long[FinanceRules.StockCount];
        private readonly long[] _target = new long[FinanceRules.StockCount];
        private readonly double[] _move = new double[FinanceRules.StockCount];
        private readonly int[] _shares = new int[FinanceRules.StockCount];
        private readonly long[] _cost = new long[FinanceRules.StockCount];
        private int _recoveryLeft;

        /// <summary>처음 가격(10,000원)에서 시작하는 시장을 만들어요.</summary>
        public StockMarket()
        {
            for (int i = 0; i < FinanceRules.StockCount; i++)
            {
                _start[i] = FinanceRules.StartPrice;
                _target[i] = FinanceRules.StartPrice;
            }

            Hint = new StockHint(StockSector.It, true);
            RumorStock = -1;
            RumorDay = -1;
        }

        /// <summary>기업 10곳 (이름·업종 순서는 M7).</summary>
        public IReadOnlyList<StockInfo> Stocks => Companies;

        /// <summary>올해 지난 달 수 (0~12).</summary>
        public int Month { get; private set; }

        /// <summary>올해가 폭락 해이면 true.</summary>
        public bool CrashYear { get; private set; }

        /// <summary>올해 소문이 난 기업 번호. 소문이 없는 해(폭락 해)는 -1.</summary>
        public int RumorStock { get; private set; }

        /// <summary>소문이 좋은 소식이면 true, 나쁜 소식이면 false.</summary>
        public bool RumorUp { get; private set; }

        /// <summary>소문이 나는 날 (한 해 안 0~364). 소문이 없는 해는 -1.</summary>
        public int RumorDay { get; private set; }

        /// <summary>올해 신문 힌트. 구독 여부는 화면에서 따져요.</summary>
        public StockHint Hint { get; private set; }

        /// <summary>판 돈에서 산 값을 뺀 누적 이익(원).</summary>
        public long RealizedGain { get; private set; }

        /// <summary>지금 그래프 가격이에요. 폭락 해는 첫 달말에 한 번에 내려요.</summary>
        public long Price(int i) => PriceAt(i, Month);

        /// <summary>올해 month번째 달말(0은 처음 가격)의 그래프 가격이에요. 돈 메뉴 그래프가 지난 달을 그릴 때 써요.</summary>
        public long PriceAt(int i, int month)
        {
            CheckIndex(i);
            if (month <= 0)
            {
                return _start[i];
            }

            if (CrashYear)
            {
                return _target[i];
            }

            return _start[i] + (_target[i] - _start[i]) * Math.Min(month, MonthsInYear) / MonthsInYear;
        }

        /// <summary>올해 처음 가격.</summary>
        public long StartPrice(int i)
        {
            CheckIndex(i);
            return _start[i];
        }

        /// <summary>올해 연말 목표 가격 (내 회사 성과 반영 전).</summary>
        public long Target(int i)
        {
            CheckIndex(i);
            return _target[i];
        }

        /// <summary>가진 주 수.</summary>
        public int Shares(int i)
        {
            CheckIndex(i);
            return _shares[i];
        }

        /// <summary>가진 주식의 지금 값(원).</summary>
        public long Value
        {
            get
            {
                long total = 0;
                for (int i = 0; i < FinanceRules.StockCount; i++)
                {
                    total += _shares[i] * Price(i);
                }

                return total;
            }
        }

        /// <summary>가진 주식의 지금 값에서 산 값을 뺀 평가 이익(원).</summary>
        public long UnrealizedGain
        {
            get
            {
                long cost = 0;
                for (int i = 0; i < FinanceRules.StockCount; i++)
                {
                    cost += _cost[i];
                }

                return Value - cost;
            }
        }

        /// <summary>이름이 같은 기업 번호를 찾아요. 없으면 -1이에요.</summary>
        public int EmployerIndex(string companyName)
        {
            for (int i = 0; i < Companies.Length; i++)
            {
                if (Companies[i].Name == companyName)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>한 달을 보내 그래프를 한 칸 그려요. 12달 뒤에는 더 안 가요.</summary>
        public void CloseMonth()
        {
            if (Month < MonthsInYear)
            {
                Month++;
            }
        }

        private static void CheckIndex(int i)
        {
            if (i < 0 || i >= FinanceRules.StockCount)
            {
                throw new ArgumentOutOfRangeException(nameof(i), i, "기업 번호는 0~9예요");
            }
        }
    }
}
