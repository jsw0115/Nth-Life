using System;
using NthLife.DataModels;

namespace NthLife.Characters
{
    /// <summary>옷을 사려고 했을 때의 결과예요.</summary>
    public enum BuyResult
    {
        /// <summary>샀어요.</summary>
        Bought,
        /// <summary>이미 가진 옷이에요.</summary>
        AlreadyOwned,
        /// <summary>코인이 모자라요.</summary>
        NotEnoughCoins,
        /// <summary>기본 착장이나 결제 상품이라 코인으로 사지 않아요.</summary>
        NotForCoins,
    }

    /// <summary>
    /// 옷장이에요: 코인, 가진 옷, 입은 옷 (결정 299). 값은 세이브의 계정 칸(ClosetData)에 그대로 들어 있어
    /// 인생이 바뀌어도 남아요. 코인은 시험·면접 결과에 영향을 주지 않아요 (정정당당 원칙).
    /// </summary>
    public sealed class Closet
    {
        private readonly ClosetData _data;

        /// <summary>세이브의 옷장 칸을 받아 그 위에서 바꿔요.</summary>
        public Closet(ClosetData data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }

        /// <summary>가진 코인.</summary>
        public int Coins => _data.coins;

        /// <summary>입은 옷 이름. 비면 기본 착장이에요.</summary>
        public string Equipped => _data.equipped;

        /// <summary>코인을 더해요. 0 이하는 무시해요.</summary>
        public void Earn(int coins)
        {
            if (coins > 0)
            {
                _data.coins += coins;
            }
        }

        /// <summary>가진 옷인지.</summary>
        public bool Owns(string id) => !string.IsNullOrEmpty(id) && _data.owned.Contains(id);

        /// <summary>값 없이 가진 옷에 넣어요 (결제 지급). 이미 있거나 이름이 비면 그대로예요. 입히지는 않아요.</summary>
        public void Give(string id)
        {
            if (!string.IsNullOrEmpty(id) && !Owns(id))
            {
                _data.owned.Add(id);
            }
        }

        /// <summary>코인으로 사요. 사면 바로 입어요.</summary>
        public BuyResult Buy(OutfitData outfit)
        {
            if (Wardrobe.IsDefault(outfit) || Wardrobe.IsPaid(outfit))
            {
                return BuyResult.NotForCoins;
            }

            if (Owns(outfit.id))
            {
                return BuyResult.AlreadyOwned;
            }

            if (_data.coins < outfit.price)
            {
                return BuyResult.NotEnoughCoins;
            }

            _data.coins -= outfit.price;
            _data.owned.Add(outfit.id);
            _data.equipped = outfit.id;
            return BuyResult.Bought;
        }

        /// <summary>가진 옷을 입어요. null이나 빈 글자면 기본 착장으로 돌아가요. 없는 옷이면 false예요.</summary>
        public bool Equip(string id)
        {
            if (!string.IsNullOrEmpty(id) && !Owns(id))
            {
                return false;
            }

            _data.equipped = id ?? string.Empty;
            return true;
        }
    }
}
