namespace NthLife.UI
{
    /// <summary>
    /// 마을 배속 버튼: 1x → 2x → 4x → 1x로 돌아요 (하루 흐름 ★4). 건너뛰기 대신 배속만 있어요.
    /// </summary>
    public static class GameSpeed
    {
        /// <summary>눌렀을 때 다음 배속. 모르는 값은 1이에요.</summary>
        public static int Next(int speed)
        {
            switch (speed)
            {
                case 1: return 2;
                case 2: return 4;
                default: return 1;
            }
        }

        /// <summary>버튼이 고를 수 있는 배속(1·2·4)인지. 이어 하기가 저장한 배속을 볼 때 써요 (구현계획_저장 S18).</summary>
        public static bool IsSpeed(int speed) => speed == 1 || speed == 2 || speed == 4;

        /// <summary>버튼 글자 "1x".</summary>
        public static string Label(int speed) => speed + "x";
    }
}
