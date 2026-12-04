using NthLife.Characters;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 장면 위 캐릭터예요. "성별_단계" 이름마다 부품 캐릭터에 기본 착장을 입혀 숨 쉬게 하고,
    /// 부품이 없으면 도형 자리를 그대로 둬요 (결정 297).
    /// </summary>
    public sealed class CharacterView : MonoBehaviour
    {
        /// <summary>숨쉬기 한 번의 길이(초).</summary>
        public const float BreathSeconds = 2.4f;

        private const float BreathAmount = 0.02f;

        [SerializeField] private CharacterRig[] _slots;
        [SerializeField] private GameObject _placeholder;

        /// <summary>캐릭터 칸과 도형 자리를 연결해요.</summary>
        public void Init(CharacterRig[] slots, GameObject placeholder)
        {
            _slots = slots;
            _placeholder = placeholder;
        }

        /// <summary>칸 순서대로 "성별_단계" 사람을 보여 줘요. 모르는 이름의 칸은 비워요.</summary>
        public void Show(params string[] keys)
        {
            bool any = false;
            for (int i = 0; i < _slots.Length; i++)
            {
                bool shown = Dress(_slots[i], i < keys.Length ? keys[i] : null, i);
                _slots[i].gameObject.SetActive(shown);
                any |= shown;
            }

            _placeholder.SetActive(!any);
        }

        /// <summary>시작 화면 아이들의 정해진 생김새예요 (무작위가 아니어서 늘 같은 아이).</summary>
        public static Appearance StartLook(string gender, int index)
        {
            return new Appearance { Skin = 1 + index, HairColor = index, Hair = gender == "male" ? "short" : "pony" };
        }

        /// <summary>시간에 따른 세로 배율. 발끝을 기준으로 아주 조금 늘었다 줄어요.</summary>
        public static float BreathScale(float seconds)
        {
            return 1f + BreathAmount * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * seconds / BreathSeconds));
        }

        private static bool Dress(CharacterRig rig, string key, int index)
        {
            int cut = string.IsNullOrEmpty(key) ? -1 : key.IndexOf('_');
            if (cut <= 0)
            {
                rig.Dress(null, null, null, null);
                return false;
            }

            string gender = key.Substring(0, cut);
            rig.DressFor(StartLook(gender, index), gender, key.Substring(cut + 1), null, null);
            return rig.Dressed;
        }

        private void Update()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].Pose(CharacterPose.For("idle", Time.unscaledTime + i * 1.3f));
            }
        }
    }
}
