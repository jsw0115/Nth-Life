using System;

namespace NthLife.Characters
{
    /// <summary>로그인한 방법이에요.</summary>
    public enum SignInProvider
    {
        /// <summary>게스트(익명). 처음에는 모두 게스트예요 (명세서 7장).</summary>
        Guest,
        /// <summary>구글 계정.</summary>
        Google,
        /// <summary>애플 계정.</summary>
        Apple,
    }

    /// <summary>
    /// 로그인 창구예요. 지금은 에디터·시험의 가짜 로그인(<c>FakeSignIn</c>)뿐이고 출시 빌드에는 없어요. 진짜 로그인
    /// (Firebase Authentication)을 붙일 때 이 창구를 만들어 넣어요 (결정 734). 끝나면 done을 한 번만 불러요.
    /// </summary>
    public interface ISignIn
    {
        /// <summary>지금 로그인한 방법.</summary>
        SignInProvider Current { get; }

        /// <summary>게스트를 구글이나 애플 계정에 이어요. 취소·실패면 false예요.</summary>
        void Link(SignInProvider provider, Action<bool> done);

        /// <summary>로그아웃하고 게스트로 돌아가요.</summary>
        void SignOut(Action<bool> done);

        /// <summary>계정을 지워요. 게스트 계정도 지울 수 있어요 (결정 222).</summary>
        void Delete(Action<bool> done);
    }
}
