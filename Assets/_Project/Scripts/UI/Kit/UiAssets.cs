using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 화면이 쓰는 글꼴과 스프라이트예요. 에디터 메뉴(NthLife/프로토타입 화면 만들기)가 만들어요.
    /// </summary>
    [CreateAssetMenu(menuName = "NthLife/UI Assets", fileName = "UiAssets")]
    public sealed class UiAssets : ScriptableObject
    {
        [SerializeField] private TMP_FontAsset _titleFont;
        [SerializeField] private TMP_FontAsset _bodyFont;
        [SerializeField] private Sprite _rounded;

        /// <summary>제목·버튼 글꼴 (Jua).</summary>
        public TMP_FontAsset TitleFont => _titleFont;

        /// <summary>본문·숫자 글꼴 (Noto Sans KR).</summary>
        public TMP_FontAsset BodyFont => _bodyFont;

        /// <summary>둥근 사각형 9-slice 스프라이트 (모서리 반지름 64px).</summary>
        public Sprite Rounded => _rounded;

        /// <summary>
        /// 에디터에서 값을 채워요.
        /// </summary>
        public void Set(TMP_FontAsset titleFont, TMP_FontAsset bodyFont, Sprite rounded)
        {
            _titleFont = titleFont;
            _bodyFont = bodyFont;
            _rounded = rounded;
        }
    }
}
