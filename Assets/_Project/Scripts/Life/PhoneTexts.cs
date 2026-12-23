using System.Collections.Generic;

namespace NthLife.Life
{
    /// <summary>
    /// 메신저 글 표예요 (게시판 3-5-1). 저장에는 번호만 남겨서 표의 순서를 바꾸지 않고 맨 끝에만 더해요. 글은 초안이에요.
    /// </summary>
    public static class PhoneTexts
    {
        // "읽씹이야?"는 누구에게서 온 것인지 알 수 있게 원래 글 번호에 이 값을 더해요.
        private const int NagBase = 1000;
        private const string NagBody = "읽씹이야?";

        private const int Partner = 8;
        private const int Child = 9;

        // 보낸 사람, 글, 답 두 가지
        private static readonly string[][] s_texts =
        {
            new[] { "소꿉친구", "수능 때 보자 ㅋㅋ", "좋아, 지지 않을 거야", "ㅋㅋ 살살 해" },
            new[] { "엄마", "저녁 먹었니?", "응, 먹었어요", "아직이요" },
            new[] { "반 단톡방", "내일 준비물 까먹지 마!", "알겠어", "뭐 챙겨?" },
            new[] { "아빠", "용돈 아껴 써라.", "네!", "조금만 더요" },
            new[] { "소꿉친구", "이번 시험 어땠어?", "괜찮았어", "묻지 마..." },
            new[] { "반 단톡방", "축제 부스 뭐 할까?", "먹거리!", "아무거나" },
            new[] { "상사", "내일 회의 자료 부탁해요.", "네, 준비할게요", "확인해 볼게요" },
            new[] { "동기 단톡방", "점심 뭐 먹을까?", "국밥", "샐러드" },
            new[] { "연인", "오늘 저녁 시간 돼?", "당연하지", "조금 늦어" },
            new[] { "아이", "언제 와요?", "금방 갈게", "오늘은 늦어" },
            new[] { "부모님", "건강 챙기면서 일해라.", "네, 걱정 마세요", "요즘 바빠요" },
            new[] { "동기 단톡방", "주말에 볼 사람?", "나!", "이번엔 패스" },
        };

        /// <summary>지금 받을 수 있는 글 번호예요. 연인·아이 글은 있을 때만이에요.</summary>
        public static int[] Pool(bool student, bool partner, bool child)
        {
            if (student)
            {
                return new[] { 0, 1, 2, 3, 4, 5 };
            }

            var pool = new List<int> { 6, 7, 10, 11 };
            if (partner)
            {
                pool.Add(Partner);
            }

            if (child)
            {
                pool.Add(Child);
            }

            return pool.ToArray();
        }

        public static int NagOf(int text) => NagBase + text;

        public static bool IsKnown(int text)
        {
            int index = text >= NagBase ? text - NagBase : text;
            return index >= 0 && index < s_texts.Length;
        }

        public static string From(int text) => s_texts[text >= NagBase ? text - NagBase : text][0];

        public static string Body(int text) => text >= NagBase ? NagBody : s_texts[text][1];

        /// <summary>고를 답이에요. 답이 없는 글은 null이에요.</summary>
        public static string[] Replies(int text) =>
            text >= NagBase ? null : new[] { s_texts[text][2], s_texts[text][3] };
    }
}
