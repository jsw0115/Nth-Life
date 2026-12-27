#if UNITY_EDITOR
using System;
using System.Collections.Generic;

namespace NthLife.Characters
{
    /// <summary>
    /// 에디터와 시험에서만 쓰는 가짜 결제예요. 돈이 나가지 않아요. 파일 전체가 에디터 전용이라 출시 빌드에는
    /// 이 클래스가 없어요 (결정 649).
    /// </summary>
    public sealed class FakeStore : IStore
    {
        private readonly List<StoreTransaction> _past = new List<StoreTransaction>();

        /// <inheritdoc />
        public string Price(string product) => "시험 결제라 돈이 안 나가요";

        /// <inheritdoc />
        public void Buy(string product, Action<StoreTransaction?> done)
        {
            var bought = new StoreTransaction("test-" + Guid.NewGuid().ToString("N"), product);
            _past.Add(bought);
            done(bought);
        }

        /// <inheritdoc />
        public void Past(Action<IReadOnlyList<StoreTransaction>> done) => done(_past);
    }
}
#endif
