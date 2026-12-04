using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 팔·다리·머리 각도와 눈 깜빡임이에요 (도, 화면 기준 반시계가 +). 몸 전체의 들썩임과 기울기는
    /// TownMap.Motion이 맡고, 여기서는 관절만 움직여요 (마을 방치 화면 설계 6-3, 결정 297).
    /// </summary>
    public struct CharacterPose
    {
        private const float BlinkEvery = 3.4f;
        private const float BlinkSeconds = 0.14f;
        private const float StepRate = 2.6f; // TownMap 걸음 수/초와 같아요

        public float TorsoTurn;
        public float Breath;
        public float LegBack;
        public float LegFront;
        public float ArmBack;
        public float ArmFront;
        public float Head;
        public float Eyes;
        public bool Tired;

        /// <summary>서 있는 자세.</summary>
        public static CharacterPose Still => new CharacterPose { Breath = 1f, Eyes = 1f };

        /// <summary>두 자세 사이 (t=0이면 a, 1이면 b). 지친 얼굴은 반을 넘으면 바뀌어요.</summary>
        public static CharacterPose Lerp(CharacterPose a, CharacterPose b, float t)
        {
            return new CharacterPose
            {
                TorsoTurn = Mathf.Lerp(a.TorsoTurn, b.TorsoTurn, t),
                Breath = Mathf.Lerp(a.Breath, b.Breath, t),
                LegBack = Mathf.Lerp(a.LegBack, b.LegBack, t),
                LegFront = Mathf.Lerp(a.LegFront, b.LegFront, t),
                ArmBack = Mathf.Lerp(a.ArmBack, b.ArmBack, t),
                ArmFront = Mathf.Lerp(a.ArmFront, b.ArmFront, t),
                Head = Mathf.Lerp(a.Head, b.Head, t),
                Eyes = Mathf.Lerp(a.Eyes, b.Eyes, t),
                Tired = t < 0.5f ? a.Tired : b.Tired,
            };
        }

        /// <summary>동작과 시간에 따른 자세. 모르는 동작은 숨쉬기예요.</summary>
        public static CharacterPose For(string action, float seconds)
        {
            CharacterPose pose = Idle(seconds);
            if (action == "walk")
            {
                return pose.Swing(Mathf.Sin(Mathf.PI * seconds * StepRate), 20f, 16f);
            }

            return action == "sports" ? pose.Swing(Mathf.Sin(seconds * 10f), 26f, 32f) : Busy(action, pose, seconds);
        }

        // 손을 쓰는 동작: 공부(책·노트북 앞으로), 놀기(손 흔들기), 그리기(팔을 옆으로).
        private static CharacterPose Busy(string action, CharacterPose pose, float seconds)
        {
            switch (action)
            {
                case "study":
                    pose.ArmFront = -38f + Mathf.Sin(seconds * 6f) * 4f;
                    pose.ArmBack = 26f;
                    pose.Head = -3f + Mathf.Sin(seconds * 1.7f) * 2f;
                    return pose;
                case "play":
                    pose.ArmFront = 140f + Mathf.Sin(seconds * 8f) * 18f;
                    pose.ArmBack = -14f;
                    return pose;
                case "draw":
                    pose.ArmFront = 62f + Mathf.Sin(seconds * 7f) * 14f;
                    pose.Head = 4f;
                    return pose;
                default:
                    return Settled(action, pose, seconds);
            }
        }

        private static CharacterPose Settled(string action, CharacterPose pose, float seconds)
        {
            if (action == "rest")
            {
                pose.Eyes = 0.1f;
                pose.Head = 6f;
                pose.Breath = 1f + 0.03f * (0.5f - 0.5f * Mathf.Cos(seconds * 1.5f));
            }
            else if (action == "tired")
            {
                pose.Tired = true;
                pose.Eyes = 0.45f;
                pose.Head = -8f + Mathf.Sin(seconds * 1.2f) * 2f;
                pose.ArmBack = 1f;
                pose.ArmFront = -1f;
            }

            return pose;
        }

        // 숨쉬기와 깜빡임, 팔의 아주 작은 흔들림. 사람마다 시간이 달라 한꺼번에 깜빡이지 않아요.
        private static CharacterPose Idle(float seconds)
        {
            float blink = Mathf.Repeat(seconds, BlinkEvery);
            float closed = blink < BlinkSeconds ? Mathf.Sin(Mathf.PI * blink / BlinkSeconds) : 0f;
            return new CharacterPose
            {
                Breath = CharacterView.BreathScale(seconds),
                Eyes = 1f - closed * 0.9f,
                ArmBack = Mathf.Sin(seconds * 1.3f) * 1.5f,
                ArmFront = -Mathf.Sin(seconds * 1.3f + 0.6f) * 1.5f,
                Head = Mathf.Sin(seconds * 0.9f) * 1.2f,
            };
        }

        // 다리와 팔을 반대로 흔들어요 (오른다리가 앞이면 왼팔이 앞).
        private CharacterPose Swing(float phase, float legs, float arms)
        {
            LegBack = legs * phase;
            LegFront = -legs * phase;
            ArmBack = -arms * phase;
            ArmFront = arms * phase;
            TorsoTurn = -1.5f;
            return this;
        }
    }
}
