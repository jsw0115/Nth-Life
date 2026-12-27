#if UNITY_EDITOR
using System;

namespace NthLife.Characters
{
    /// <summary>
    /// 에디터와 시험에서만 쓰는 가짜 로그인이에요. 진짜 계정에 이어지지 않아요. 파일 전체가 에디터 전용이라 출시 빌드에는
    /// 이 클래스가 없어요 (결정 734).
    /// </summary>
    public sealed class FakeSignIn : ISignIn
    {
        /// <inheritdoc />
        public SignInProvider Current { get; private set; }

        /// <inheritdoc />
        public void Link(SignInProvider provider, Action<bool> done)
        {
            Current = provider;
            done(true);
        }

        /// <inheritdoc />
        public void SignOut(Action<bool> done)
        {
            Current = SignInProvider.Guest;
            done(true);
        }

        /// <inheritdoc />
        public void Delete(Action<bool> done) => SignOut(done);
    }
}
#endif
