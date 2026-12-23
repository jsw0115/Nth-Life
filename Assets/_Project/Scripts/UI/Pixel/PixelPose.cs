using UnityEngine;

namespace NthLife.UI
{
    /// <summary>얼굴에 겹치는 상태예요 (게시판 3-4-1·2): 독기는 눈의 불꽃, 번아웃은 다크서클.</summary>
    public enum FaceMood
    {
        None,
        Fire,
        DarkCircles,
    }

    /// <summary>
    /// 도트 그림 한 장을 정하는 값이에요 (결정 305). 연속된 자세(CharacterPose)를
    /// "어느 쪽을 보고, 발을 어떻게 짚고, 눈을 어떻게 떴는지" 같은 몇 가지 칸으로 줄여서
    /// 같은 칸이면 같은 그림을 다시 쓰게 해요.
    /// </summary>
    public readonly struct PixelPose
    {
        /// <summary>쿼터뷰 방향은 4가지(앞오른쪽·앞왼쪽·뒤오른쪽·뒤왼쪽)이고, 왼쪽은 오른쪽 그림을 뒤집어 써요.</summary>
        public readonly bool Back;
        public readonly bool Left;
        /// <summary>걸음: 0은 두 발이 모인 때, 1은 왼발이, 2는 오른발이 들린 때.</summary>
        public readonly int Step;
        /// <summary>윗몸이 아래로 내려앉은 점 수 (0 또는 1).</summary>
        public readonly int Dip;
        /// <summary>눈: 0은 뜸, 1은 반쯤, 2는 감음.</summary>
        public readonly int Eyes;
        public readonly bool Tired;
        public readonly FaceMood Mood;
        public readonly int Lying;
        public readonly string Action;
        /// <summary>손동작이 번갈아 바뀌는 박자 (0 또는 1).</summary>
        public readonly int Beat;

        public PixelPose(CharacterPose pose)
        {
            float yaw = Mathf.DeltaAngle(0f, pose.Yaw);
            Back = Mathf.Abs(yaw) > 90f;
            Left = yaw < 0f && pose.Lying == 0;
            Action = string.IsNullOrEmpty(pose.Action) ? "idle" : pose.Action;
            Tired = pose.Tired;
            Mood = pose.Mood;
            Lying = pose.Lying;
            Eyes = pose.Lying != 0 || pose.Eyes < 0.3f ? 2 : pose.Eyes < 0.7f ? 1 : 0;
            Beat = (int)(pose.Time * 4f) & 1;
            bool walks = Action == "walk" || Action == "sports";
            Step = walks ? StepOf(pose.Time, Action == "sports" ? 1.7f : 1f) : 0;
            Dip = walks ? (Step == 0 ? 0 : 1) : (int)(pose.Time * 1.2f) & 1;
        }

        /// <summary>그림 하나를 가리키는 이름 (방향 뒤집기는 빼요: 그림은 같고 보여 줄 때 뒤집어요).</summary>
        public string Key => $"{(Back ? 'b' : 'f')}{Step}{Dip}{Eyes}{(Tired ? 't' : 'n')}{(int)Mood}{Lying}"
            + $"{Action}{Beat}";

        private static int StepOf(float time, float effort)
        {
            float s = Mathf.Sin(2f * Mathf.PI * time * CharacterPose.WalkCycles * effort);
            return s > 0.35f ? 1 : s < -0.35f ? 2 : 0;
        }
    }
}
