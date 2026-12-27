using System;
using System.Globalization;
using NthLife.DataModels;

namespace NthLife.Characters
{
    /// <summary>
    /// 보상형 광고 창구예요. 지금은 에디터·시험의 가짜 광고(<c>FakeRewardAds</c>)뿐이고 출시 빌드에는 없어요.
    /// 진짜 광고(AdMob)를 붙일 때 이 창구를 만들어 넣어요 (결정 734).
    /// </summary>
    public interface IRewardAds
    {
        /// <summary>광고를 보여 줘요. 끝까지 봤으면 true, 중간에 닫았거나 못 불러왔으면 false로 한 번만 불러요.</summary>
        void Show(Action<bool> done);
    }

    /// <summary>광고 보상으로 고르는 것이에요 (결정 740).</summary>
    public enum AdPrize
    {
        /// <summary>환생석.</summary>
        Stones,
        /// <summary>코인.</summary>
        Coins,
    }

    /// <summary>
    /// 광고 보상 규칙이에요: 한 번에 환생석 1개나 코인 10개, 하루 5번까지예요 (인생 초안 7장, 결정 6·735·740). 광고 제거를
    /// 산 계정도 받는 양과 횟수는 같고 광고만 안 봐요. 시험·면접·승진에는 쓰이지 않아요 (정정당당).
    /// </summary>
    public sealed class AdRewards
    {
        // shortcut: 기기 날짜로 세요. 서버를 붙이면 서버 날짜로 바꿔요 (화면 명세 11-8).

        /// <summary>하루에 받을 수 있는 횟수.</summary>
        public const int DailyCap = 5;

        /// <summary>한 번에 받는 환생석.</summary>
        public const int StonesPerAd = 1;

        /// <summary>한 번에 받는 코인 (초안).</summary>
        public const int CoinsPerAd = 10;

        private const string DateFormat = "yyyy-MM-dd";

        private readonly AccountData _account;

        /// <summary>계정의 광고 기록을 읽고 써요.</summary>
        public AdRewards(AccountData account)
        {
            _account = account;
        }

        /// <summary>오늘 더 받을 수 있는 횟수예요. 날짜가 거꾸로 가면 0이에요.</summary>
        public int Left(DateTime today)
        {
            DateTime? last = ReadLast();
            if (!last.HasValue || today.Date > last.Value)
            {
                return DailyCap;
            }

            return today.Date < last.Value ? 0 : Math.Max(0, DailyCap - _account.ads_today.count);
        }

        /// <summary>고른 보상을 주고 오늘 횟수를 세요. 오늘 몫을 다 썼으면 false예요 (저장은 부르는 쪽이 해요).</summary>
        public bool Claim(DateTime today, AdPrize prize = AdPrize.Stones)
        {
            int left = Left(today);
            if (left == 0)
            {
                return false;
            }

            _account.ads_today.date = today.ToString(DateFormat, CultureInfo.InvariantCulture);
            _account.ads_today.count = DailyCap - left + 1;
            if (prize == AdPrize.Coins)
            {
                new Closet(_account.closet).Earn(CoinsPerAd);
                return true;
            }

            _account.rebirth_stones += StonesPerAd;
            return true;
        }

        private DateTime? ReadLast() => DateTime.TryParseExact(_account.ads_today.date, DateFormat,
            CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day) ? day : (DateTime?)null;
    }
}
