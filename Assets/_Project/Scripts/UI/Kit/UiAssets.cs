using System;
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
        [SerializeField] private CharacterSet _characters;
        [SerializeField] private CharacterSet _icons;
        [SerializeField] private SceneSet _scenes;
        [SerializeField] private CharacterParts _parts;
        [SerializeField] private AudioClip[] _sfx;

        /// <summary>제목·버튼 글꼴 (Jua).</summary>
        public TMP_FontAsset TitleFont => _titleFont;

        /// <summary>본문·숫자 글꼴 (Noto Sans KR).</summary>
        public TMP_FontAsset BodyFont => _bodyFont;

        /// <summary>둥근 사각형 9-slice 스프라이트 (모서리 반지름 64px).</summary>
        public Sprite Rounded => _rounded;

        /// <summary>캐릭터 그림 목록. 없으면 장면에 도형 자리를 보여 줘요.</summary>
        public CharacterSet Characters => _characters;

        /// <summary>
        /// 에디터에서 캐릭터 그림 목록을 연결해요.
        /// </summary>
        public void SetCharacters(CharacterSet characters)
        {
            _characters = characters;
        }

        /// <summary>버튼 그림 목록 (home, school, check 등).</summary>
        public CharacterSet Icons => _icons;

        /// <summary>
        /// 에디터에서 버튼 그림 목록을 연결해요.
        /// </summary>
        public void SetIcons(CharacterSet icons)
        {
            _icons = icons;
        }

        /// <summary>거리와 실내 장면 목록.</summary>
        public SceneSet Scenes => _scenes;

        /// <summary>
        /// 에디터에서 장면 목록을 연결해요.
        /// </summary>
        public void SetScenes(SceneSet scenes)
        {
            _scenes = scenes;
        }

        /// <summary>캐릭터 부품과 착장 표 (결정 297). 없으면 도형 자리를 보여 줘요.</summary>
        public CharacterParts Parts => _parts;

        /// <summary>
        /// 에디터에서 캐릭터 부품을 연결해요.
        /// </summary>
        public void SetParts(CharacterParts parts)
        {
            _parts = parts;
        }

        /// <summary>효과음 파일 (이름이 <see cref="SfxId"/>와 같은 것). 없으면 null이에요.</summary>
        public AudioClip Sfx(SfxId id)
        {
            return _sfx == null ? null : Array.Find(_sfx, clip => clip != null && clip.name == id.ToString());
        }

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
