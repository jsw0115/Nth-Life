using System;
using System.Collections.Generic;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>정산에 넣는 인생의 마지막 값이에요.</summary>
    public sealed class SettlementInput
    {
        /// <summary>장부에 적은 엔딩이에요. 행복한 노후·조기 종료는 정산이 알아서 더해요.</summary>
        public IReadOnlyList<EndingKind> Filled { get; set; } = Array.Empty<EndingKind>();

        public int Age { get; set; }

        public int Health { get; set; }

        public int Mental { get; set; }

        public bool EarlyEnded { get; set; }

        /// <summary>생존 게이지가 두 번째로 0이 됐는지예요. 행복한 노후를 못 받고 환생석 두 배도 없어요 (결정 158·238·551).</summary>
        public bool SecondZero { get; set; }

        /// <summary>갚을 수 있는 빚(생활비 대출, 주택·전세 대출)이 남았는지예요. 남았으면 행복한 노후를 못 받아요 (게시판 77).</summary>
        public bool InDebt { get; set; }

        public bool Retired { get; set; }

        /// <summary>이번 인생을 시작한 형편 번호예요.</summary>
        public int StartTier { get; set; }

        /// <summary>순자산(원)이에요. 집을 넣고 학자금을 뺀 값이에요 (결정 442).</summary>
        public long NetWorth { get; set; }

        public IReadOnlyList<Child> Children { get; set; } = Array.Empty<Child>();

        public string Name { get; set; } = "";

        /// <summary>직급 글자예요.</summary>
        public string Rank { get; set; } = "";

        /// <summary>가족 글자예요.</summary>
        public string Family { get; set; } = "";

        public long PlaySeconds { get; set; }
    }

    /// <summary>정산 결과예요. 화면에 보여요.</summary>
    public sealed class SettlementResult
    {
        public SettlementResult(EndingKind? album, List<EndingKind> badges, int stones, bool doubled)
        {
            Album = album;
            Badges = badges;
            Stones = stones;
            Doubled = doubled;
        }

        /// <summary>앨범에 남는 엔딩이에요. 채운 것이 없으면 null이에요.</summary>
        public EndingKind? Album { get; }

        public List<EndingKind> Badges { get; }

        public int Stones { get; }

        /// <summary>환생석을 두 배로 받았는지예요. 받은 것이 없으면 거짓이에요.</summary>
        public bool Doubled { get; }
    }

    /// <summary>
    /// 인생 정산이에요 (구현계획_엔딩대물림 G12·G13). 계정의 뱃지·앨범·유산·환생석만 바꾸고 저장은 부르는 쪽이 해요.
    /// </summary>
    public static class Settlement
    {
        /// <summary>인생을 한 번 정산해요. 다음 인생을 시작하기 전에 다시 부르면 예외예요.</summary>
        public static SettlementResult Apply(AccountData account, SettlementInput input)
        {
            if (account.legacy.pending)
            {
                throw new InvalidOperationException("이미 정산한 인생이에요. 다음 인생을 먼저 시작해야 해요.");
            }

            EndingLedger endings = Endings(input);
            bool doubled = input.StartTier == LegacyRules.PoorStartTier
                && !input.EarlyEnded && !input.SecondZero; // 결정 551
            int stones = Stones(account.badges, endings.Filled) * (doubled ? LegacyRules.PoorStartFactor : 1);
            var result = new SettlementResult(
                endings.Best(), new List<EndingKind>(endings.Filled), stones, doubled && stones > 0);
            Record(account, input, result);
            return result;
        }

        // 겹치는 것은 빼고 우선순위 차례로 모아요. 행복한 노후는 적혀 넘어와도 두 번째 0·조기 종료·남은 빚이면 빼요 (G9).
        private static EndingLedger Endings(SettlementInput input)
        {
            var filled = new List<EndingKind>(input.Filled);
            bool happy = filled.RemoveAll(kind => kind == EndingKind.HappyOld) > 0
                || EndingRules.IsHappyOld(input.Age, input.Health, input.Mental, input.InDebt);
            if (input.EarlyEnded)
            {
                filled.Add(EndingKind.EarlyEnd);
            }
            else if (happy && !input.SecondZero && !input.InDebt)
            {
                filled.Add(EndingKind.HappyOld);
            }

            var endings = new EndingLedger();
            endings.Record(filled);
            return endings;
        }

        private static int Stones(List<string> owned, IReadOnlyList<EndingKind> badges)
        {
            int stones = 0;
            foreach (EndingKind kind in badges)
            {
                stones += owned.Contains(kind.ToString()) ? LegacyRules.AgainBadge : LegacyRules.FirstBadge;
            }

            return stones;
        }

        private static void Record(AccountData account, SettlementInput input, SettlementResult result)
        {
            // 던질 수 있는 일(자녀 읽기)을 먼저 끝내고 계정을 바꿔요. 예외가 나면 계정은 그대로예요.
            long netWorth = Math.Max(0L, input.NetWorth);
            AlbumEntry entry = Entry(input, result.Album, netWorth);
            LegacyData legacy = Legacy(input.Children, netWorth);
            foreach (EndingKind kind in result.Badges)
            {
                if (!account.badges.Contains(kind.ToString()))
                {
                    account.badges.Add(kind.ToString());
                }
            }

            account.rebirth_stones += result.Stones;
            account.life_album.Add(entry);
            account.legacy = legacy;
        }

        private static AlbumEntry Entry(SettlementInput input, EndingKind? album, long netWorth)
        {
            return new AlbumEntry
            {
                ending = album?.ToString() ?? "",
                name = input.Name,
                age = input.Age,
                rank = input.Rank,
                net_worth = netWorth,
                family = input.Family,
                play_seconds = input.PlaySeconds,
            };
        }

        private static LegacyData Legacy(IReadOnlyList<Child> children, long netWorth)
        {
            var legacy = new LegacyData { pending = true, tier = LegacyRules.TierOf(netWorth) };
            foreach (Child child in children)
            {
                string sex = child.Sex == Sex.Boy ? "male" : "female";
                legacy.children.Add(new HeirData { name = child.Name, sex = sex });
            }

            return legacy;
        }
    }
}
