using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NthLife.Characters
{
    /// <summary>환생석이나 코인 묶음 상품 하나예요.</summary>
    public sealed class CurrencyPack
    {
        /// <summary>상품 이름과 주는 양을 받아요.</summary>
        public CurrencyPack(string product, int stones, int coins)
        {
            Product = product;
            Stones = stones;
            Coins = coins;
        }

        /// <summary>스토어에 등록할 상품 이름 (제안).</summary>
        public string Product { get; }

        /// <summary>주는 환생석.</summary>
        public int Stones { get; }

        /// <summary>주는 코인.</summary>
        public int Coins { get; }

        /// <summary>화면에 보일 이름이에요 ("환생석 30개").</summary>
        public string Name => (Stones > 0 ? "환생석 " + Text(Stones) : "코인 " + Text(Coins)) + "개";

        private static string Text(int amount) => amount.ToString("N0", CultureInfo.InvariantCulture);
    }

    /// <summary>환생석·코인 묶음 목록이에요 (결정 739). 가격은 스토어에 적어요 (MVP_수치초안_인생전체 7-2).</summary>
    public static class CurrencyPacks
    {
        private static readonly CurrencyPack[] s_all =
        {
            new CurrencyPack("stones_30", 30, 0), new CurrencyPack("stones_100", 100, 0),
            new CurrencyPack("stones_300", 300, 0), new CurrencyPack("coins_100", 0, 100),
            new CurrencyPack("coins_330", 0, 330), new CurrencyPack("coins_1000", 0, 1000),
        };

        /// <summary>묶음 6개 (환생석, 코인 차례).</summary>
        public static IReadOnlyList<CurrencyPack> All => s_all;

        /// <summary>상품 이름으로 찾아요. 없으면 null이에요.</summary>
        public static CurrencyPack Find(string product) => s_all.FirstOrDefault(pack => pack.Product == product);
    }
}
