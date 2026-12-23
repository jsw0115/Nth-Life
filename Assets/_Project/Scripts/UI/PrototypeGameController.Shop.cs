using NthLife.Core;
using NthLife.Life;

namespace NthLife.UI
{
    // 자영업 (게시판 13, 결정 655). 지금은 저장과 되살리기만 이어요. 화면과 달마다의 흐름은 뒤 단계에서 붙여요.
    public sealed partial class PrototypeGameController
    {
        private ShopSession _shop;
        private IRandom _shopRandom; // 가게 전용 무작위예요 (다른 흐름의 굴림을 바꾸지 않아요). 테스트가 먼저 넣으면 그것이에요

        // 가게 세션을 만들어요. 학자금은 대학 장부를 이어 써요 (대학을 안 갔으면 빈 장부예요).
        private ShopSession NewShop()
        {
            _shopRandom = _shopRandom ?? new SystemRandom(System.Environment.TickCount + 7);
            _shop = new ShopSession(_session, _university.Loan, _shopRandom);
            return _shop;
        }

        // 새 판마다 가게를 비워요.
        private void ClearShop()
        {
            _shop?.Detach();
            _shop = null;
        }
    }
}
