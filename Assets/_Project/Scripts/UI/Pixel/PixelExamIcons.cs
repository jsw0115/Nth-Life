using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 수능 영어·탐구에 쓰는 24×24 도트 그림 63개예요 (결정 241·305, 게시판 14). 그림은 아래 표의 도형을 차례로 칠한 뒤 외곽선을
    /// 둘러요. 도형은 "글자 + 숫자들 + 색"이에요: r 네모(x,y,폭,높이), e 타원(중심x,y,반지름x,y), p 다각형(점들), l 선(두 점),
    /// c 네모 지우기, x 타원 지우기. 처음 쓸 때 한 번 그리고 기억해 둬요 (씬에 저장되지 않아 띄울 때 끼워요).
    /// 이름은 문제 은행의 영어 낱말과 탐구 그림 이름이에요.
    /// </summary>
    public static class PixelExamIcons
    {
        /// <summary>그림 한 변의 점 수.</summary>
        public const int Size = 24;

        private const float OutlineShade = 0.5f;

        private static readonly Dictionary<string, Sprite> s_sprites = new Dictionary<string, Sprite>();

        // 영어 낱말과 같은 탐구 그림은 하나로 써요.
        private static readonly Dictionary<string, string> s_same = new Dictionary<string, string>
        {
            { "태양", "sun" }, { "책", "book" }, { "편지", "envelope" }, { "우산", "umbrella" }, { "닻", "anchor" },
            { "깔때기", "funnel" }, { "화산", "volcano" },
        };

        private static readonly Dictionary<string, string> s_shapes = new Dictionary<string, string>
        {
            { "apple", "e9,14,6,7,D4553A e15,14,6,7,D4553A e8,11,2,2,F2A08A r11,4,2,5,7A4B32 e16,5,4,2,6FAE4E" },
            {
                "dog",
                "e12,12,8,8,C98A52 e4,11,3,6,8A5A38 e20,11,3,6,8A5A38 e12,16,5,4,F2DCC0 e12,14,2,1.5,3A2B2B " +
                "r8,9,2,2,3A2B2B r14,9,2,2,3A2B2B r11,17,2,3,D4553A"
            },
            {
                "book",
                "p2,5,12,8,12,21,2,18,3D7CC9 p22,5,12,8,12,21,22,18,3D7CC9 p4,4,12,7,12,19,4,16,FFFDF6 " +
                "p20,4,12,7,12,19,20,16,F0E6D0 l6,8,10,9,A89880 l6,11,10,12,A89880 l14,9,18,8,A89880 " +
                "l14,12,18,11,A89880"
            },
            {
                "chair",
                "r5,2,3,20,A8683C r5,2,12,2,C98A52 r5,6,12,2,C98A52 r5,12,14,3,C98A52 r16,15,3,7,A8683C " +
                "r14,2,3,10,A8683C"
            },
            {
                "sun",
                "e12,12,6,6,FFC53D e10,10,2,2,FFE9A0 r11,1,2,4,F29A2E r11,19,2,4,F29A2E r1,11,4,2,F29A2E " +
                "r19,11,4,2,F29A2E p4,4,7,5,5,7,F29A2E p20,4,19,7,17,5,F29A2E p4,20,5,17,7,19,F29A2E " +
                "p20,20,17,19,19,17,F29A2E"
            },
            {
                "fish",
                "e10,12,8,6,4FA3D9 p16,12,22,6,22,18,2F7FB5 e8,14,5,3,BFE3F7 r5,10,2,2,3A2B2B " +
                "p9,6,14,3,14,8,2F7FB5"
            },
            {
                "house",
                "r5,11,14,11,FFE3B8 p2,12,12,2,22,12,D4553A r10,15,4,7,7A4B32 r6,13,3,3,8CC9EE " +
                "r15,13,3,3,8CC9EE"
            },
            { "tree", "r10,14,4,8,8A5A38 e12,9,8,7,5FA64A e9,7,4,3,8CCB6A e17,12,4,4,4C8C3B" },
            {
                "car",
                "r2,11,20,7,D4553A p5,11,8,5,16,5,20,11,D4553A p7,11,9,7,11,7,11,11,BFE3F7 " +
                "p13,11,13,7,16,7,18,11,BFE3F7 e7,18,3,3,3A2B2B e17,18,3,3,3A2B2B r6,17,2,2,D9D0C4 " +
                "r16,17,2,2,D9D0C4"
            },
            {
                "shoe",
                "p3,6,10,6,12,11,20,13,22,18,3,18,3D7CC9 r2,17,20,3,FFFDF6 l10,8,13,7,FFFDF6 " +
                "l12,11,15,9,FFFDF6 r3,6,7,2,2A5E9E"
            },
            {
                "umbrella",
                "e12,11,10,9,D4553A c0,12,24,12 p7,12,9,4,12,2,15,4,17,12,F28A70 r11,11,2,10,7A4B32 " +
                "r7,19,2,2,7A4B32 r8,20,4,2,7A4B32"
            },
            {
                "ladder",
                "r5,2,2,20,A8683C r17,2,2,20,A8683C r7,4,10,2,E0AE72 r7,9,10,2,E0AE72 r7,14,10,2,E0AE72 " +
                "r7,19,10,2,E0AE72"
            },
            {
                "candle",
                "r9,10,6,11,FFFDF6 r9,10,2,11,E8DCC4 r11,7,2,3,5A4038 e12,5,2.5,4,F29A2E e12,6,1.5,2,FFE066 " +
                "r5,20,14,2,C98A52"
            },
            {
                "scissors",
                "p10,13,17,1,19,3,13,14,C4CCD4 p14,13,7,1,5,3,11,14,DDE4EA e7,18,4,4,D4553A " +
                "e17,18,4,4,D4553A c6,17,3,3 c16,17,3,3 r11,11,2,2,5A4038"
            },
            {
                "volcano",
                "p2,22,9,9,15,9,22,22,8A6A5A p8,11,9,8,15,8,17,13,14,11,12,15,10,11,E8502E e8,4,3,2,B8B0AA " +
                "e14,3,4,2,D0C8C2 r11,5,2,3,F29A2E"
            },
            {
                "pillow",
                "p2,7,12,5,22,7,20,12,22,18,12,20,2,18,4,12,E6EEF8 e12,12,7,4,FFFFFF l5,9,8,10,A8BCD6 " +
                "l19,9,16,10,A8BCD6 l5,16,8,15,A8BCD6 l19,16,16,15,A8BCD6"
            },
            {
                "envelope",
                "r2,5,20,14,FFF3D6 l2,5,12,13,B89A6A l21,5,12,13,B89A6A l2,18,9,11,D9C49A " +
                "l21,18,14,11,D9C49A r10,10,4,4,D4553A"
            },
            {
                "mirror",
                "e12,9,8,8,C98A52 e12,9,6,6,BFE3F7 l8,10,12,5,FFFFFF l9,12,15,6,FFFFFF r11,17,2,5,C98A52 " +
                "r9,20,6,2,A8683C"
            },
            {
                "feather",
                "p4,20,6,10,12,4,20,2,20,8,15,15,7,18,7FB6E6 l3,21,17,5,FFFFFF p9,13,7,10,9,8,4F8CC4 " +
                "p13,15,15,12,17,12,4F8CC4"
            },
            { "hammer", "r11,8,3,14,C98A52 r5,3,12,6,8C98A4 p17,3,21,5,21,8,17,7,6E7A86 r5,3,2,6,6E7A86" },
            {
                "anchor",
                "e12,4,3,3,5B7488 c11,3,2,2 r11,6,2,15,5B7488 r7,8,10,2,5B7488 " +
                "p2,13,6,16,12,20,18,16,22,13,20,19,12,23,4,19,5B7488"
            },
            {
                "anvil",
                "p1,6,8,6,8,12,4,11,6E7A86 r7,6,14,5,8C98A4 r10,11,7,5,6E7A86 r6,16,15,5,5A6672 " +
                "r7,6,14,1,C4CCD4"
            },
            {
                "hourglass",
                "r4,2,16,3,A8683C r4,19,16,3,A8683C p6,5,18,5,13,12,18,19,6,19,11,12,D8ECF6 " +
                "p8,8,16,8,12,12,F2C46A p7,19,12,14,17,19,F2C46A r12,12,1,3,F2C46A"
            },
            {
                "stethoscope",
                "l6,2,5,8,5A6672 l7,2,6,8,5A6672 l15,2,16,8,5A6672 l16,2,17,8,5A6672 l5,8,10,13,5A6672 " +
                "l6,8,11,12,5A6672 l17,8,12,13,5A6672 l16,8,11,13,5A6672 r11,12,2,7,5A6672 r12,19,6,2,5A6672 " +
                "r17,16,2,4,5A6672 e18,15,3,3,D4553A e18,15,1.5,1.5,FFFDF6"
            },
            {
                "thimble",
                "p7,6,17,6,20,20,4,20,C4CCD4 e12,6,5,3,DDE4EA r3,19,18,3,8C98A4 r8,10,1,1,6E7A86 " +
                "r11,10,1,1,6E7A86 r14,10,1,1,6E7A86 r7,13,1,1,6E7A86 r10,13,1,1,6E7A86 r13,13,1,1,6E7A86 " +
                "r16,13,1,1,6E7A86 r8,16,1,1,6E7A86 r12,16,1,1,6E7A86 r15,16,1,1,6E7A86"
            },
            { "funnel", "e12,5,10,3,8CC9EE p2,5,22,5,14,14,10,14,5FA8D6 r10,14,4,8,5FA8D6 e12,5,7,1.5,D8ECF6" },
            {
                "pulley",
                "r10,1,4,4,8C98A4 e12,10,7,7,C98A52 e12,10,5,5,E0AE72 e12,10,1.5,1.5,5A4038 " +
                "r4,10,2,10,A89880 r18,10,2,6,A89880 r15,16,7,6,6E7A86 r3,20,4,2,D4553A"
            },
            { "acorn", "e12,15,6,7,C98A52 e10,14,2,3,E6B47C e12,8,8,5,7A4B32 l6,8,18,8,A8683C r11,1,2,4,7A4B32" },
            {
                "lighthouse",
                "p8,22,10,8,14,8,16,22,FFFDF6 p9,18,9,14,15,14,15,18,D4553A r9,9,6,2,D4553A r9,5,6,4,FFE066 " +
                "p8,5,12,1,16,5,D4553A p15,6,23,3,23,9,FFF0A8 p9,6,1,3,1,9,FFF0A8"
            },
            {
                "wheelbarrow",
                "p5,7,21,7,17,15,8,15,5FA64A l1,8,9,16,A8683C l1,9,9,17,A8683C e18,18,3.5,3.5,3A2B2B " +
                "e18,18,1.5,1.5,D9D0C4 r6,16,2,6,A8683C"
            },
            {
                "지구",
                "e12,12,10,10,4FA3D9 p6,6,11,3,14,7,10,12,6,11,6FAE4E p14,12,20,11,19,17,15,20,6FAE4E " +
                "p7,15,11,16,10,20,8,19,6FAE4E e9,6,2,1,D8ECF6"
            },
            { "달", "e12,12,10,10,FFE08A x17,9,8,8" },
            { "토성", "e12,12,7,7,E6B47C r5,10,14,2,C98A52 p1,17,4,13,8,14,17,10,22,6,23,8,18,13,8,17,B08CC8" },
            {
                "현미경",
                "p9,3,13,1,17,10,13,12,5A6672 p14,11,17,10,18,13,15,14,8C98A4 " +
                "p7,7,4,12,6,18,9,18,8,13,10,9,8C98A4 r9,15,11,2,5A6672 r4,19,17,3,5A6672 r14,14,4,1,8CC9EE"
            },
            {
                "망원경",
                "p2,9,16,3,18,9,4,14,3D7CC9 p15,2,19,1,22,9,18,10,F2C46A p1,10,3,9,5,14,3,15,5A6672 " +
                "l11,12,6,22,A8683C l12,12,7,22,A8683C l12,12,18,22,A8683C l11,12,17,22,A8683C"
            },
            { "돋보기", "e10,10,8,8,5A6672 e10,10,6,6,BFE3F7 e8,8,2,2,FFFFFF p14,17,17,14,23,20,20,23,C98A52" },
            {
                "쌍안경",
                "r3,8,7,12,5A6672 r14,8,7,12,5A6672 r5,3,4,5,3A4652 r15,3,4,5,3A4652 r10,9,4,5,8C98A4 " +
                "r4,17,5,3,8CC9EE r15,17,5,3,8CC9EE"
            },
            {
                "지도",
                "p2,5,9,3,9,19,2,21,F2E2B0 p9,3,15,5,15,21,9,19,E0CC90 p15,5,22,3,22,19,15,21,F2E2B0 " +
                "e5,10,2,3,6FAE4E e18,14,3,3,6FAE4E l7,17,12,12,D4553A l12,12,18,8,D4553A r17,6,3,3,D4553A"
            },
            {
                "달력",
                "r3,4,18,18,FFFDF6 r3,4,18,5,D4553A r7,2,2,4,5A4038 r15,2,2,4,5A4038 r6,11,2,2,8A7468 " +
                "r11,11,2,2,8A7468 r16,11,2,2,8A7468 r6,15,2,2,8A7468 r11,15,2,2,D4553A r16,15,2,2,8A7468 " +
                "r6,19,2,1,8A7468 r11,19,2,1,8A7468"
            },
            {
                "나침반",
                "e12,12,10,10,C98A52 e12,12,8,8,FFFDF6 p12,4,15,12,9,12,D4553A p9,12,15,12,12,20,5A6672 " +
                "r11,11,2,2,FFFFFF"
            },
            {
                "시계",
                "e12,12,10,10,3D7CC9 e12,12,8,8,FFFDF6 r11,6,2,7,3A2B2B r12,11,5,2,3A2B2B r11,4,2,1,8A7468 " +
                "r11,19,2,1,8A7468 r4,11,1,2,8A7468 r19,11,1,2,8A7468"
            },
            {
                "속도계",
                "e12,14,11,11,5A6672 e12,14,9,9,FFFDF6 r3,14,18,8,5A6672 r4,11,2,2,6FAE4E r8,6,2,2,6FAE4E " +
                "r14,6,2,2,F2C46A r18,11,2,2,D4553A l12,14,17,8,D4553A l11,14,17,7,D4553A r10,13,4,3,3A2B2B " +
                "r7,18,10,2,8CC9EE"
            },
            { "과녁", "e12,12,10,10,D4553A e12,12,8,8,FFFDF6 e12,12,6,6,D4553A e12,12,4,4,FFFDF6 e12,12,2,2,D4553A" },
            {
                "플라스크",
                "p10,2,14,2,14,9,21,21,3,21,10,9,D8ECF6 p8,13,16,13,20,20,4,20,B08CC8 r9,1,6,2,8CC9EE " +
                "r9,16,2,2,E0CCF0 r13,18,2,2,E0CCF0"
            },
            {
                "비커",
                "r5,3,14,18,D8ECF6 r3,3,4,2,D8ECF6 r6,11,12,9,6FC48A r15,7,3,1,5A6672 r14,10,4,1,5A6672 " +
                "r15,13,3,1,3C7A52 r14,16,4,1,3C7A52"
            },
            {
                "시험관",
                "r9,2,6,16,D8ECF6 e12,18,3,4,D8ECF6 r7,1,10,2,8CC9EE r10,11,4,7,F28A70 e12,18,2,3,F28A70 " +
                "r10,5,1,4,FFFFFF"
            },
            {
                "온도계",
                "r10,2,4,14,FFFDF6 e12,18,5,5,FFFDF6 e12,18,3,3,E5484D r11,7,2,10,E5484D r15,4,3,1,5A6672 " +
                "r15,7,2,1,5A6672 r15,10,3,1,5A6672 r15,13,2,1,5A6672"
            },
            {
                "주사기",
                "r8,7,8,11,D8ECF6 r8,11,8,7,8CC9EE r6,6,12,2,5A6672 r11,2,2,5,8C98A4 r8,1,8,2,5A6672 " +
                "r10,18,4,2,5A6672 r11,20,2,3,8C98A4"
            },
            {
                "스포이트",
                "e12,5,4,4,D4553A r9,7,6,3,B03A28 r10,10,4,8,D8ECF6 r10,14,4,4,8CC9EE r11,18,2,3,D8ECF6 " +
                "e12,22,1,1,4FA3D9"
            },
            {
                "연필",
                "p4,16,16,4,20,8,8,20,F2C43D p4,16,8,20,2,22,F0D8B0 p2,20,4,22,2,22,3A2B2B " +
                "p16,4,18,2,22,6,20,8,F28A9A l6,17,17,6,D49A20"
            },
            {
                "자석",
                "p2,3,8,3,8,12,2,12,D4553A p16,3,22,3,22,12,16,12,D4553A e12,12,10,10,D4553A c8,0,8,12 " +
                "x12,12,4,4 r2,2,6,5,DDE4EA r16,2,6,5,DDE4EA c2,0,20,2"
            },
            {
                "소리굽쇠",
                "r6,2,3,11,8C98A4 r15,2,3,11,8C98A4 r7,12,10,3,8C98A4 r11,14,3,8,8C98A4 l3,4,3,10,4FA3D9 " +
                "l21,4,21,10,4FA3D9 l1,6,1,8,4FA3D9 l23,6,23,8,4FA3D9"
            },
            {
                "자물쇠",
                "e12,8,6,6,8C98A4 x12,8,4,4 r6,8,2,4,8C98A4 r16,8,2,4,8C98A4 r4,11,16,11,F2C43D " +
                "e12,15,2,2,5A4038 r11,16,2,4,5A4038"
            },
            {
                "클립",
                "r5,6,2,12,3D7CC9 r6,4,2,2,3D7CC9 r8,3,6,2,3D7CC9 r14,4,2,2,3D7CC9 r15,6,2,13,3D7CC9 " +
                "r14,18,2,2,3D7CC9 r11,19,4,2,3D7CC9 r9,18,2,2,3D7CC9 r8,8,2,11,3D7CC9 r9,7,3,2,3D7CC9 " +
                "r11,8,2,8,3D7CC9"
            },
            {
                "양팔저울",
                "r11,3,2,17,C98A52 r3,5,18,2,C98A52 r6,20,12,2,A8683C l5,6,2,13,8A7468 l5,6,8,13,8A7468 " +
                "l19,6,16,13,8A7468 l19,6,22,13,8A7468 p1,13,9,13,7,16,3,16,F2C43D " +
                "p15,13,23,13,21,16,17,16,F2C43D"
            },
            {
                "옷걸이",
                "l12,9,2,18,C98A52 l12,10,3,18,C98A52 l12,9,21,18,C98A52 l12,10,20,18,C98A52 " +
                "l12,8,1,18,C98A52 l12,8,22,18,C98A52 r1,18,22,3,C98A52 r11,5,2,4,8C98A4 r11,2,4,2,8C98A4 " +
                "r14,3,2,3,8C98A4"
            },
            {
                "전구",
                "e12,9,8,8,FFE066 e9,7,2,3,FFF6C4 p7,13,17,13,15,18,9,18,FFE066 r9,17,6,2,8C98A4 " +
                "r9,19,6,2,6E7A86 r10,21,4,1,5A6672 l10,10,12,13,F29A2E l14,10,12,13,F29A2E"
            },
            {
                "열기구",
                "e12,9,9,8,D4553A e12,9,5,8,F2C43D e12,9,2,8,D4553A l7,15,9,19,7A4B32 l17,15,15,19,7A4B32 " +
                "r9,18,6,5,A8683C"
            },
            { "물방울", "p12,1,18,11,6,11,4FA3D9 e12,15,7,7,4FA3D9 e9,15,2,3,BFE3F7" },
            {
                "풍선",
                "e12,9,7,8,E5688A e9,6,2,2,F8B8C8 p10,18,14,18,12,16,C04A6C l12,18,10,20,8A7468 " +
                "l10,20,13,23,8A7468"
            },
            { "산", "p1,21,8,8,15,21,6E9A5A p7,21,15,4,23,21,4C7C46 p12,10,15,4,18,10,16,9,15,11,13,9,FFFFFF" },
            { "피라미드", "p1,20,12,4,23,20,F2C46A p12,4,23,20,15,20,D49A48 l5,15,13,15,C98A52 l8,10,12,10,C98A52" },
            { "텐트", "p1,20,12,4,23,20,5FA64A p12,7,17,20,7,20,3A4652 p12,7,12,20,7,20,8CCB6A r11,1,2,4,A8683C" },
        };

        /// <summary>그 이름의 그림이 있는지.</summary>
        public static bool Has(string name) => s_shapes.ContainsKey(Key(name));

        /// <summary>이름에 맞는 그림. 모르는 이름이면 null이에요.</summary>
        public static Sprite Find(string name)
        {
            string key = Key(name);
            if (!s_sprites.TryGetValue(key, out Sprite sprite) || sprite == null)
            {
                sprite = Has(key) ? ToSprite(Draw(key), key) : null;
                s_sprites[key] = sprite;
            }

            return sprite;
        }

        /// <summary>그림 하나를 그려요.</summary>
        public static PixelCanvas Draw(string name)
        {
            var canvas = new PixelCanvas(Size, Size);
            foreach (string shape in s_shapes[Key(name)].Split(' '))
            {
                Paint(canvas, shape);
            }

            canvas.Outline(OutlineShade);
            return canvas;
        }

        private static string Key(string name) => s_same.TryGetValue(name, out string same) ? same : name;

        private static void Paint(PixelCanvas canvas, string shape)
        {
            string[] parts = shape.Substring(1).Split(',');
            bool erase = shape[0] == 'c' || shape[0] == 'x';
            Color32 color = erase ? default : PixelCanvas.Hex("#" + parts[parts.Length - 1], default);
            float[] n = Numbers(parts, erase ? parts.Length : parts.Length - 1);
            switch (shape[0])
            {
                case 'r':
                case 'c':
                    canvas.Rect((int)n[0], (int)n[1], (int)n[2], (int)n[3], color);
                    break;
                case 'l':
                    canvas.Line((int)n[0], (int)n[1], (int)n[2], (int)n[3], color);
                    break;
                case 'p':
                    canvas.Poly(Points(n), color);
                    break;
                default:
                    canvas.Ellipse(n[0], n[1], n[2], n[3], color);
                    break;
            }
        }

        private static float[] Numbers(string[] parts, int count)
        {
            var numbers = new float[count];
            for (int i = 0; i < count; i++)
            {
                numbers[i] = float.Parse(parts[i], CultureInfo.InvariantCulture);
            }

            return numbers;
        }

        private static Vector2[] Points(float[] numbers)
        {
            var points = new Vector2[numbers.Length / 2];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new Vector2(numbers[i * 2], numbers[i * 2 + 1]);
            }

            return points;
        }

        private static Sprite ToSprite(PixelCanvas canvas, string name)
        {
            Texture2D texture = canvas.ToTexture(name);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
