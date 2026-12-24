using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 3D 캐릭터의 한 순간 자세예요 (결정 302). 각도는 도, 팔·다리의 Swing은 앞(보는 쪽)이 +, Bend는 접히는 정도,
    /// Out은 옆으로 벌어지는 정도예요. 걸을 때는 실제 걸음처럼 다리를 번갈아 내딛고 무릎을 접고
    /// 몸이 걸음마다 오르내려요.
    /// </summary>
    public struct CharacterPose
    {
        /// <summary>걸을 때 한 발이 한 바퀴 도는 횟수(초당). 한 바퀴에 두 걸음이에요.</summary>
        public const float WalkCycles = 1.3f;

        /// <summary>서 있을 때 보는 방향: 보는 사람 쪽에서 살짝 오른쪽으로 돌아서 있어요.</summary>
        public const float StandYaw = 18f;

        private const float BlinkEvery = 3.4f;
        private const float BlinkSeconds = 0.14f;

        /// <summary>몸이 보는 방향 (0은 보는 사람 쪽, +는 화면 오른쪽으로 돌아섬, 90은 오른쪽 옆모습).</summary>
        public float Yaw;
        /// <summary>몸이 위로 뜬 높이 (캐릭터 단위, 키 약 1.7).</summary>
        public float Bob;
        /// <summary>몸이 옆으로 쏠린 정도 (캐릭터 단위, +는 캐릭터의 오른쪽).</summary>
        public float Sway;
        /// <summary>윗몸을 앞으로 숙인 각도.</summary>
        public float Lean;
        /// <summary>윗몸을 골반에 대해 돌린 각도 (걸을 때 어깨가 엉덩이와 반대로 돌아요).</summary>
        public float Twist;
        /// <summary>숨쉴 때 윗몸의 세로 배율.</summary>
        public float Breath;
        /// <summary>고개를 숙인 각도 (+가 아래).</summary>
        public float Nod;
        /// <summary>눈 뜬 정도 (1은 활짝, 0.1은 감음).</summary>
        public float Eyes;
        /// <summary>지친 얼굴 (눈썹이 처지고 입이 작아져요).</summary>
        public bool Tired;
        /// <summary>얼굴에 겹치는 상태 (눈의 불꽃·다크서클, 게시판 3-4-1·2).</summary>
        public FaceMood Mood;
        /// <summary>침대에 누우면 1(머리가 오른쪽)이나 -1(왼쪽), 아니면 0이에요 (게시판 28).</summary>
        public int Lying;
        /// <summary>동작 이름 (idle, walk, study ...). 도트 그림이 어떤 그림을 쓸지 정해요 (결정 305).</summary>
        public string Action;
        /// <summary>동작이 시작된 뒤 지난 시간(초). 도트 그림의 걸음·박자를 정해요.</summary>
        public float Time;
        public Limb LegBack;
        public Limb LegFront;
        public Limb ArmBack;
        public Limb ArmFront;

        /// <summary>서 있는 자세.</summary>
        public static CharacterPose Still => new CharacterPose { Breath = 1f, Eyes = 1f, Yaw = StandYaw };

        /// <summary>두 자세 사이 (t=0이면 a, 1이면 b). 지친 얼굴은 반을 넘으면 바뀌어요.</summary>
        public static CharacterPose Lerp(CharacterPose a, CharacterPose b, float t)
        {
            return new CharacterPose
            {
                Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t),
                Bob = Mathf.Lerp(a.Bob, b.Bob, t),
                Sway = Mathf.Lerp(a.Sway, b.Sway, t),
                Lean = Mathf.Lerp(a.Lean, b.Lean, t),
                Twist = Mathf.Lerp(a.Twist, b.Twist, t),
                Breath = Mathf.Lerp(a.Breath, b.Breath, t),
                Nod = Mathf.Lerp(a.Nod, b.Nod, t),
                Eyes = Mathf.Lerp(a.Eyes, b.Eyes, t),
                Tired = t < 0.5f ? a.Tired : b.Tired,
                Mood = b.Mood,
                Lying = b.Lying,
                Action = t < 0.5f ? a.Action : b.Action,
                Time = b.Time,
                LegBack = Limb.Lerp(a.LegBack, b.LegBack, t),
                LegFront = Limb.Lerp(a.LegFront, b.LegFront, t),
                ArmBack = Limb.Lerp(a.ArmBack, b.ArmBack, t),
                ArmFront = Limb.Lerp(a.ArmFront, b.ArmFront, t),
            };
        }

        /// <summary>책상에 앉아서 하는 동작인지 (게시판 3).</summary>
        public static bool Sitting(string action) =>
            action == "write" || action == "type" || action == "raise" || action == "doze";

        /// <summary>동작과 시간에 따른 자세. 모르는 동작은 숨쉬기예요.</summary>
        public static CharacterPose For(string action, float seconds)
        {
            CharacterPose pose = Idle(seconds);
            pose.Action = action;
            pose.Time = seconds;
            if (action == "walk")
            {
                return Gait(pose, seconds, 1f);
            }

            return action == "sports" ? Gait(pose, seconds, 1.7f) : Busy(action, pose, seconds);
        }

        // 걷기·달리기: 두 다리를 번갈아 내딛고, 앞으로 나가는 다리는 무릎을 접어 들어 올려요.
        // 팔은 같은 쪽 다리와 반대로 흔들고, 몸은 걸음마다 오르내리고 어깨가 엉덩이와 반대로 돌아요.
        private static CharacterPose Gait(CharacterPose pose, float seconds, float effort)
        {
            float phase = 2f * Mathf.PI * seconds * WalkCycles * (effort > 1f ? 1.7f : 1f);
            // 다리가 비스듬할수록 몸이 내려가서 디딘 발이 땅에서 뜨지 않아요.
            float tilt = Mathf.Deg2Rad * Mathf.Min(24f * effort, 30f) * Mathf.Abs(Mathf.Sin(phase));
            pose.Bob = -(Figure3D.ThighLength + Figure3D.ShinLength) * (1f - Mathf.Cos(tilt));
            pose.Sway = 0.012f * Mathf.Sin(phase);
            pose.Lean = 3f + 6f * (effort - 1f);
            pose.Twist = -7f * effort * Mathf.Sin(phase);
            pose.LegFront = Leg(phase, effort);
            pose.LegBack = Leg(phase + Mathf.PI, effort);
            pose.ArmFront = Arm(phase, effort);
            pose.ArmBack = Arm(phase + Mathf.PI, effort);
            return pose;
        }

        private static Limb Leg(float phase, float effort)
        {
            return new Limb
            {
                Swing = 24f * effort * Mathf.Sin(phase),
                Bend = 6f + 40f * effort * Mathf.Max(0f, Mathf.Cos(phase)),
            };
        }

        private static Limb Arm(float phase, float effort)
        {
            return new Limb
            {
                Swing = -22f * effort * Mathf.Sin(phase),
                Bend = 14f + 18f * effort * Mathf.Max(0f, -Mathf.Sin(phase)) + (effort > 1f ? 45f : 0f),
                Out = 6f,
            };
        }

        // 손을 쓰는 동작: 책상 공부(필기·타자·손들기·졸기), 놀기(손 흔들며 콩콩), 그리기(팔을 앞으로).
        private static CharacterPose Busy(string action, CharacterPose pose, float seconds)
        {
            if (Sitting(action))
            {
                return Desk(action, pose, seconds);
            }

            switch (action)
            {
                case "play":
                    pose.Bob = Mathf.Abs(Mathf.Sin(seconds * 6f)) * 0.06f;
                    pose.ArmFront = new Limb { Swing = 8f, Bend = 25f + Mathf.Sin(seconds * 8f) * 20f, Out = 128f };
                    pose.ArmBack = new Limb { Swing = -10f, Bend = 12f, Out = 14f };
                    pose.LegFront = pose.LegBack = new Limb { Bend = 10f };
                    return pose;
                case "draw":
                    pose.Lean = 5f;
                    pose.Nod = 12f;
                    pose.Twist = Mathf.Sin(seconds * 2.3f) * 3f;
                    pose.ArmFront = new Limb { Swing = 62f + Mathf.Sin(seconds * 7f) * 10f, Bend = 60f, Out = 6f };
                    pose.ArmBack = new Limb { Swing = 20f, Bend = 40f, Out = 6f };
                    return pose;
                default:
                    return Settled(action, pose, seconds);
            }
        }

        // 앉은 자세: 다리를 접고 팔을 책상에 올려요.
        private static CharacterPose Desk(string action, CharacterPose pose, float seconds)
        {
            float tap = Mathf.Sin(seconds * 6f) * 4f;
            pose.LegFront = pose.LegBack = new Limb { Swing = 80f, Bend = 85f };
            pose.Lean = action == "doze" ? 16f : 7f;
            pose.Nod = action == "doze" ? 30f : action == "raise" ? -4f : action == "type" ? 8f : 18f;
            pose.ArmFront = new Limb { Swing = 48f, Bend = 85f + tap, Out = 3f };
            pose.ArmBack = new Limb { Swing = 38f, Bend = action == "type" ? 85f - tap : 90f, Out = 3f };
            if (action == "raise")
            {
                pose.ArmFront = new Limb { Swing = 170f, Bend = 5f, Out = 20f };
            }
            else if (action == "doze")
            {
                pose.Eyes = 0.1f;
            }

            return pose;
        }

        private static CharacterPose Settled(string action, CharacterPose pose, float seconds)
        {
            if (action == "rest")
            {
                pose.Eyes = 0.1f;
                pose.Nod = 10f;
                pose.Lean = -2f;
                pose.Breath = 1f + 0.03f * (0.5f - 0.5f * Mathf.Cos(seconds * 1.5f));
            }
            else if (action == "tired")
            {
                pose.Tired = true;
                pose.Eyes = 0.45f;
                pose.Nod = 22f + Mathf.Sin(seconds * 1.2f) * 2f;
                pose.Lean = 12f;
                pose.ArmFront = pose.ArmBack = new Limb { Swing = 6f, Bend = 10f, Out = 4f };
                pose.LegFront = pose.LegBack = new Limb { Bend = 10f };
            }

            return pose;
        }

        // 숨쉬기와 깜빡임, 몸무게를 옮기는 작은 흔들림. 사람마다 시간이 달라 한꺼번에 깜빡이지 않아요.
        private static CharacterPose Idle(float seconds)
        {
            float blink = Mathf.Repeat(seconds, BlinkEvery);
            float closed = blink < BlinkSeconds ? Mathf.Sin(Mathf.PI * blink / BlinkSeconds) : 0f;
            return new CharacterPose
            {
                Yaw = StandYaw,
                Sway = Mathf.Sin(seconds * 0.7f) * 0.008f,
                Breath = CharacterView.BreathScale(seconds),
                Eyes = 1f - closed * 0.9f,
                Nod = Mathf.Sin(seconds * 0.9f) * 2f,
                ArmBack = new Limb { Swing = Mathf.Sin(seconds * 1.3f) * 2f, Bend = 8f, Out = 8f },
                ArmFront = new Limb { Swing = -Mathf.Sin(seconds * 1.3f + 0.6f) * 2f, Bend = 8f, Out = 8f },
            };
        }

        /// <summary>팔이나 다리 하나의 각도 (도).</summary>
        public struct Limb
        {
            /// <summary>어깨·엉덩이에서 앞(+)·뒤(-)로 흔든 각도.</summary>
            public float Swing;
            /// <summary>팔꿈치·무릎이 접힌 각도.</summary>
            public float Bend;
            /// <summary>옆으로 벌어진 각도.</summary>
            public float Out;

            /// <summary>두 각도 사이.</summary>
            public static Limb Lerp(Limb a, Limb b, float t)
            {
                return new Limb
                {
                    Swing = Mathf.Lerp(a.Swing, b.Swing, t),
                    Bend = Mathf.Lerp(a.Bend, b.Bend, t),
                    Out = Mathf.Lerp(a.Out, b.Out, t),
                };
            }
        }
    }
}
