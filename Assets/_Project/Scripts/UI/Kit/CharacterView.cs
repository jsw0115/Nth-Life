using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 장면 위 캐릭터예요. 그림이 있으면 보여 주고, 하나도 없으면 도형 자리를 그대로 둬요.
    /// </summary>
    public sealed class CharacterView : MonoBehaviour
    {
        /// <summary>숨쉬기 한 번의 길이(초).</summary>
        public const float BreathSeconds = 2.4f;

        private const float BreathAmount = 0.02f;

        [SerializeField] private CharacterSet _set;
        [SerializeField] private Image[] _slots;
        [SerializeField] private GameObject _placeholder;

        /// <summary>그림 목록, 그림 칸, 도형 자리를 연결해요.</summary>
        public void Init(CharacterSet set, Image[] slots, GameObject placeholder)
        {
            _set = set;
            _slots = slots;
            _placeholder = placeholder;
        }

        /// <summary>칸 순서대로 그림을 보여 줘요.</summary>
        public void Show(params string[] keys)
        {
            bool any = false;
            for (int i = 0; i < _slots.Length; i++)
            {
                Sprite sprite = _set != null && i < keys.Length ? _set.Find(keys[i]) : null;
                _slots[i].sprite = sprite;
                _slots[i].gameObject.SetActive(sprite != null);
                any |= sprite != null;
            }

            _placeholder.SetActive(!any);
        }

        /// <summary>시간에 따른 세로 배율. 발끝을 기준으로 아주 조금 늘었다 줄어요.</summary>
        public static float BreathScale(float seconds)
        {
            return 1f + BreathAmount * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * seconds / BreathSeconds));
        }

        private void Update()
        {
            var scale = new Vector3(1f, BreathScale(Time.unscaledTime), 1f);
            foreach (Image slot in _slots)
            {
                slot.rectTransform.localScale = scale;
            }
        }
    }
}
