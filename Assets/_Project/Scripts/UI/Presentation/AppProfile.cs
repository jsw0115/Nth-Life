using System;

namespace NthLife.UI
{
    /// <summary>
    /// [앱 정보] 카드에 보이는 값이에요 (결정 737). <b>출시 전에 <see cref="Current"/>의 빈칸 셋을 채워요.</b>
    /// 비어 있으면 그 줄은 "준비 중"이고 버튼도 꺼져 있어요. 스토어에 적는 값과 같아야 해요.
    /// </summary>
    public sealed class AppProfile
    {
        /// <summary>앱 이름 (결정 17·736).</summary>
        public const string Name = "N회차 인생";

        /// <summary>영어 이름 (결정 736).</summary>
        public const string EnglishName = "Nth Life";

        /// <summary>지금 앱의 값이에요.</summary>
        public static readonly AppProfile Current = new AppProfile(
            developer: "", // 개발자 이름
            email: "", // 문의 이메일
            privacyUrl: ""); // 개인정보처리방침 주소 (https://로 시작)

        /// <summary>값을 받아 만들어요.</summary>
        public AppProfile(string developer, string email, string privacyUrl)
        {
            Developer = developer;
            Email = email;
            PrivacyUrl = privacyUrl;
        }

        /// <summary>개발자 이름.</summary>
        public string Developer { get; }

        /// <summary>문의 이메일.</summary>
        public string Email { get; }

        /// <summary>개인정보처리방침 주소.</summary>
        public string PrivacyUrl { get; }

        /// <summary>메일 앱을 여는 주소예요. 제목만 채워 둬요.</summary>
        public string MailUrl => "mailto:" + Email + "?subject=" + Uri.EscapeDataString("[" + Name + "] 문의");
    }
}
