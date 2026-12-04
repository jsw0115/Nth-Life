using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 장면 자리의 캐릭터가 가만히 있어도 숨 쉬고 눈을 깜빡여요 (제안, 아트 방향은 결정 95로 미정).
    /// 몸은 위아래로, 머리는 몸보다 조금 늦게 더 크게 움직여서 말랑한 느낌을 줘요. 눈은 머리를 따라가요.
    /// </summary>
    public sealed class SceneIdle : MonoBehaviour
    {
        private const float BreathSpeed = 2.2f;
        private const float HeadLag = 0.6f;
        private const float BlinkSeconds = 0.14f;

        private RectTransform _body;
        private RectTransform _head;
        private RectTransform _eyeLeft;
        private RectTransform _eyeRight;
        private Vector2 _bodyHome;
        private Vector2 _headHome;
        private Vector2 _eyeLeftHome;
        private Vector2 _eyeRightHome;
        private float _blinkStart = -10f;
        private float _nextBlink;

        /// <summary>
        /// 장면의 안쪽 칸(Fill)에 붙여요. 자식 수가 맞지 않으면(그림이 바뀐 경우) 붙이지 않아요.
        /// </summary>
        public static bool TryAttach(Transform fill)
        {
            if (fill.childCount != SceneArt.ShapeCount || fill.GetComponent<SceneIdle>() != null)
            {
                return false;
            }

            fill.gameObject.AddComponent<SceneIdle>().Init(fill);
            return true;
        }

        private void Init(Transform fill)
        {
            _body = (RectTransform)fill.GetChild(SceneArt.BodyIndex);
            _head = (RectTransform)fill.GetChild(SceneArt.HeadIndex);
            _eyeLeft = (RectTransform)fill.GetChild(SceneArt.EyeLeftIndex);
            _eyeRight = (RectTransform)fill.GetChild(SceneArt.EyeRightIndex);
            _bodyHome = _body.anchoredPosition;
            _headHome = _head.anchoredPosition;
            _eyeLeftHome = _eyeLeft.anchoredPosition;
            _eyeRightHome = _eyeRight.anchoredPosition;
            _nextBlink = Time.unscaledTime + 2f;
        }

        private void OnDisable()
        {
            if (_body != null)
            {
                Place(0f, 0f, 0f, 1f);
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime * BreathSpeed;
            float bodyBob = Mathf.Sin(t) * UiFactory.Px(1.2f);
            float headBob = Mathf.Sin(t - HeadLag) * UiFactory.Px(1.8f);
            float headSway = Mathf.Sin(t * 0.5f) * UiFactory.Px(1f);
            Place(bodyBob, headBob, headSway, EyeOpenness(Time.unscaledTime));
        }

        private void Place(float bodyBob, float headBob, float headSway, float eyeOpen)
        {
            _body.anchoredPosition = _bodyHome + new Vector2(0f, bodyBob);
            var head = new Vector2(headSway, headBob);
            _head.anchoredPosition = _headHome + head;
            _eyeLeft.anchoredPosition = _eyeLeftHome + head;
            _eyeRight.anchoredPosition = _eyeRightHome + head;
            var scale = new Vector3(1f, eyeOpen, 1f);
            _eyeLeft.localScale = scale;
            _eyeRight.localScale = scale;
        }

        // 2.5~5.5초마다 한 번, 눈이 얇아졌다 돌아와요.
        private float EyeOpenness(float now)
        {
            if (now >= _nextBlink)
            {
                _blinkStart = now;
                _nextBlink = now + Random.Range(2.5f, 5.5f);
            }

            float k = (now - _blinkStart) / BlinkSeconds;
            return k < 0f || k >= 1f ? 1f : 1f - 0.9f * Mathf.Sin(k * Mathf.PI);
        }
    }
}
