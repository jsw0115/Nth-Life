#if UNITY_EDITOR
using System;

namespace NthLife.Characters
{
    /// <summary>
    /// 에디터와 시험에서만 쓰는 가짜 광고예요. 바로 끝까지 본 것으로 알려 줘요. 파일 전체가 에디터 전용이라 출시 빌드에는
    /// 이 클래스가 없어요 (결정 734).
    /// </summary>
    public sealed class FakeRewardAds : IRewardAds
    {
        /// <inheritdoc />
        public void Show(Action<bool> done) => done(true);
    }
}
#endif
