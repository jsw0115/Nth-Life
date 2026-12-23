using System;
using System.Collections.Generic;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 사건 카드에 사람과 이야기를 입혀요 (게시판 47·75, 설계 3-2-4): 시킨 사람, 무슨 일, 지금 호감, 직급에 맞는 고르기, 상사의
    /// 한마디. 이름·얼굴은 회사+상사의 직급으로 늘 같고 무작위를 뽑지 않아요. 문구는 모두 초안이에요.
    /// </summary>
    public static class BossPresenter
    {
        private static readonly string[] s_surnames =
            { "서", "강", "윤", "한", "오", "문", "배", "남", "임", "조" };
        private static readonly string[] s_hairs =
            { "hair_side", "hair_bob", "hair_long", "hair_senior", "hair_curly" };
        private static readonly string[] s_hairColors = { "#2B1F1D", "#4A3028", "#6B5B52", "#9A9A9A" };
        private static readonly string[] s_shirts = { "#4F6D9A", "#7A5C8E", "#3F7F6B", "#9A5B4F", "#565A66" };

        // 마을 어른과 같은 몸 비율이에요 (CharacterParts의 worker).
        private static readonly Vector3 s_adult = new Vector3(1f, 1f, 0.86f);

        // 직급 묶음(사원~과장, 부장~이사, 대표) × 일(야근, 마감, 장애) × 상황 5개.
        private static readonly string[][][] s_situations =
        {
            new[]
            {
                new[]
                {
                    "거래처 자료를 내일까지 고쳐 달래요", "회의 자료를 처음부터 다시 만들래요", "갑자기 손님이 와서 저녁 자리에 남으래요",
                    "어제 보고서의 숫자가 틀렸대요", "옆 팀 일이 밀려서 도와 달래요",
                },
                new[]
                {
                    "제안서 마감이 오늘 밤이에요", "출시 날짜가 하루 당겨졌어요", "감사 자료를 오늘 안에 내야 해요",
                    "발표가 내일 아침인데 자료가 비었어요", "계약서 초안을 지금 달래요",
                },
                new[]
                {
                    "결제 화면이 안 열려요", "로그인이 자꾸 튕겨요", "밤사이 저장 공간이 가득 찼어요",
                    "알림이 두 번씩 나가요", "앱이 켜지자마자 꺼져요",
                },
            },
            new[]
            {
                new[]
                {
                    "팀원이 올린 결재가 밤까지 밀렸어요", "팀 안에서 일 나누기로 다툼이 났어요", "거래처가 책임자를 찾아요",
                    "새로 온 팀원이 일을 못 끝냈대요", "윗선 보고가 내일로 당겨졌어요",
                },
                new[]
                {
                    "팀 예산안을 오늘 확정해야 해요", "팀 평가서 마감이 오늘이에요", "큰 프로젝트 검수가 오늘 끝나요",
                    "팀원의 제안서를 지금 봐 줘야 해요", "분기 보고를 오늘 올려야 해요",
                },
                new[]
                {
                    "우리 팀 서비스가 멈췄어요", "배포한 뒤로 오류가 쏟아져요", "고객 정보 화면이 느려 터졌어요",
                    "당직자가 혼자 못 고치겠대요", "옆 부서가 우리 서버를 탓해요",
                },
            },
            new[]
            {
                new[]
                {
                    "투자사 대표가 저녁을 먹자고 해요", "이사회가 밤에 긴급 회의를 잡았어요", "큰 거래처 회장이 직접 오래요",
                    "해외 지사와 새벽 회의가 있어요", "기자가 오늘 안에 답을 달래요",
                },
                new[]
                {
                    "큰 계약의 서명이 오늘까지예요", "투자 제안서를 오늘 보내야 해요", "이사회 안건을 지금 정해야 해요",
                    "인수할 회사의 답이 오늘 마감이에요", "올해 사업 계획을 확정해야 해요",
                },
                new[]
                {
                    "회사 서비스 전체가 멈췄어요", "뉴스에 우리 장애가 나왔어요", "가장 큰 고객사가 접속을 못 해요",
                    "결제가 모두 실패하고 있어요", "보안 경보가 울렸어요",
                },
            },
        };

        // 진로마다 다른 상황 글이에요 (게시판 13): 직급 묶음 × (야근, 마감) × 5. 없는 진로는 위의 글을 써요.
        // 장애는 개발자만 있고, 대표가 되는 새 직업은 없어요. 초안.
        private static readonly Dictionary<Career, string[][][]> s_careerSituations =
            new Dictionary<Career, string[][][]>
            {
                [Career.Researcher] = new[]
                {
                    new[]
                    {
                        new[]
                        {
                            "실험이 실패해서 오늘 다시 돌려야 한대요", "장비 예약이 밤에만 비어 있대요", "시료가 상해서 새로 만들래요",
                            "특허 자료를 내일까지 고쳐 달래요", "측정값이 안 맞아 다시 재 보래요",
                        },
                        new[]
                        {
                            "논문 마감이 오늘 밤이에요", "특허 출원을 오늘 해야 해요", "학회 발표 자료를 내일 아침까지 달래요",
                            "과제 보고서를 오늘 내야 해요", "논문 심사 의견에 오늘 답해야 해요",
                        },
                    },
                    new[]
                    {
                        new[]
                        {
                            "팀 실험이 또 실패해서 같이 봐 달래요", "장비가 멈춰서 팀 일정이 밀렸어요", "후배의 실험 결과가 이상하대요",
                            "특허 다툼 자료를 급히 찾아 달래요", "과제 점검이 내일로 당겨졌대요",
                        },
                        new[]
                        {
                            "과제 계획서 마감이 오늘이에요", "팀 논문을 오늘 내야 해요", "특허 명세서를 오늘 확정해야 해요",
                            "연구비 정산이 오늘까지예요", "학회에 낼 초록을 오늘 골라야 해요",
                        },
                    },
                },
                [Career.Civil] = new[]
                {
                    new[]
                    {
                        new[]
                        {
                            "민원이 밀려서 오늘 다 답해야 한대요", "감사 자료를 내일까지 찾아 달래요", "명절에 당직을 바꿔 달래요",
                            "비가 많이 와서 비상 근무래요", "행사 준비에 손이 모자란대요",
                        },
                        new[]
                        {
                            "민원 답변 기한이 오늘이에요", "감사 답변서를 오늘 내야 해요", "예산 요청서를 오늘 올려야 해요",
                            "보도 자료를 내일 아침까지 달래요", "회의 자료를 오늘 확정해야 해요",
                        },
                    },
                    new[]
                    {
                        new[]
                        {
                            "큰 민원이 들어와 직접 봐 달래요", "감사가 내일로 당겨졌대요", "명절 비상 근무를 챙겨 달래요",
                            "장관 보고가 갑자기 잡혔어요", "팀 업무가 밀려 같이 봐 달래요",
                        },
                        new[]
                        {
                            "국회 답변 자료를 오늘 내야 해요", "내년 예산안을 오늘 확정해야 해요", "감사 지적에 오늘 답해야 해요",
                            "새 제도 안내문을 오늘 내야 해요", "부처 회의 안건을 오늘 정해야 해요",
                        },
                    },
                },
            };

        // 상사 호감이 높음·보통·낮음일 때의 한마디예요.
        private static readonly string[][] s_remarks =
        {
            new[] { "이걸 벌써?", "역시 믿고 맡겨요", "덕분에 살았어요", "다음에도 부탁해요", "커피 한잔 살게요" },
            new[] { "수고했어요", "잘 받았어요", "이 정도면 됐어요", "확인해 볼게요", "고생 많았어요" },
            new[] { "이제야 끝났어요?", "다음엔 좀 빨리요", "음, 일단 받을게요", "두 번 말하게 하지 마요", "그래요, 가 봐요" },
        };

        /// <summary>상사 호감의 높음·낮음 기준이에요 (초안, 게시판 47).</summary>
        private const int HighFavor = 70;
        private const int LowFavor = 40;

        private static readonly Dictionary<string, Texture2D> s_faces = new Dictionary<string, Texture2D>();

        /// <summary>호감 값의 이름이에요. 대표는 "이사회 신뢰"이고 값은 같아요.</summary>
        public static string FavorName(WorkSession work) => work.IsCeo ? "이사회 신뢰" : "상사 호감";

        /// <summary>상사의 이름이에요 ("서 과장님"). 회사와 상사의 직급이 같으면 늘 같고, 대표에게는 "이사회"예요.</summary>
        public static string Name(WorkSession work)
        {
            if (work.IsCeo)
            {
                return "이사회";
            }

            string surname = s_surnames[(int)(Seed(work) % (uint)s_surnames.Length)];
            return $"{surname} {BossRank(work)}님";
        }

        // 두 단계 위가 상사예요. 이미 맨 위 직급이면 상사는 대표예요.
        private static string BossRank(WorkSession work) => work.Level >= work.TopLevel
            ? CareerTable.Of(work.Career).TopBoss
            : WorkRules.RankName(work.Career, work.Track, Math.Min(work.Level + 2, work.TopLevel));

        /// <summary>상사의 얼굴(도트 그림)이에요. 대표는 얼굴이 없어요.</summary>
        public static Texture2D Face(WorkSession work)
        {
            if (work.IsCeo)
            {
                return null;
            }

            uint seed = Seed(work);
            string key = seed.ToString();
            if (!s_faces.TryGetValue(key, out Texture2D face) || face == null)
            {
                face = PixelFigure.Draw(Look(seed), new PixelPose(
                    new CharacterPose { Yaw = CharacterPose.StandYaw, Eyes = 1f })).ToTexture("상사 얼굴");
                s_faces[key] = face;
            }

            return face;
        }

        /// <summary>그 일의 지금 상황 글이에요. 그 일을 한 번 끝낼 때마다 다음 글로 넘어가요.</summary>
        public static string Situation(WorkSession work, WorkEventKind kind)
        {
            string[][][] own = s_careerSituations.TryGetValue(work.Career, out string[][][] found)
                ? found : s_situations;
            string[][] kinds = own[Math.Min(Tier(work), own.Length - 1)];
            kinds = (int)kind < kinds.Length ? kinds : s_situations[Tier(work)]; // 그 진로에 없는 종류
            return kinds[(int)kind][work.TurnsOf(kind) % 5];
        }

        /// <summary>일을 끝낸 뒤의 한마디예요 ("서 과장님: \"수고했어요\"").</summary>
        public static string Remark(WorkSession work)
        {
            int band = work.BossFavor >= HighFavor ? 0 : work.BossFavor >= LowFavor ? 1 : 2;
            return $"{Name(work)}: \"{s_remarks[band][work.TurnsTotal % 5]}\"";
        }

        // 업무함 카드에서 얼굴까지 360×640에 들어가는 버튼 수예요.
        private const int FaceButtons = 6;

        /// <summary>
        /// 업무함 카드에 상사의 한마디를 넣어요. 버튼이 꽉 찬 카드라 줄을 늘리지 않고 첫 안내 줄을 바꾸고, 얼굴은 버튼이
        /// 6개 이하일 때만 넣어요 (게시판 3-2-4).
        /// </summary>
        public static void Quote(WorkCardData card, WorkSession work, string remark)
        {
            int end = card.Message.IndexOf('\n');
            card.Message = remark + (end < 0 ? string.Empty : card.Message.Substring(end));
            card.Face = card.Buttons.Count <= FaceButtons ? Face(work) : null;
        }

        /// <summary>승진한 날, 신입 때 듣던 말 한 줄이에요 (설계 3-2-5). 상사가 하던 한마디라 후배에게 하는 말투가 맞아요.</summary>
        public static string OldWords(WorkSession work) => s_remarks[1][work.TurnsTotal % 5];

        /// <summary>
        /// 승진한 날의 알림이에요 (설계 3-2-5): 내 자리, 맡길 수 있게 된 것, 신입 때 듣던 말을 이번에는 내가 해요. 자리가 바뀌지
        /// 않는 승진도 있어요 (2→3단계, 관리 트랙 4→5단계).
        /// </summary>
        public static WorkCardData Promoted(WorkSession work, Action close)
        {
            string room = CareerTable.Of(work.Career).TopRoom;
            string seat = TeamPresenter.SeatName(work.Level, work.TopLevel, room);
            string now = seat == TeamPresenter.SeatName(work.Level - 1, work.TopLevel, room) ? "계속" : "이제";
            string unlock = work.Level == TeamRules.HireLevel ? "이제 팀원을 뽑고 일을 맡길 수 있어요\n" : string.Empty;
            return new WorkCardData
            {
                Title = $"승진! {work.RankName}",
                Message = $"{now} {seat}에서 일해요\n{unlock}후배에게 한마디: \"{OldWords(work)}\"",
                Move = SeatMove(work),
                Buttons = new List<CardButton> { WorkEventPresenter.Button("확인", close) },
            };
        }

        // 앞 직급의 자리에서 새 자리로 걸어가요. 대표실은 앞 자리가 다른 방이라 방에 서 있던 곳에서 들어가요.
        private static SeatMoveData SeatMove(WorkSession work)
        {
            (int level, int top) = (work.Level, work.TopLevel);
            if (TeamPresenter.SeatName(level, top) == TeamPresenter.SeatName(level - 1, top))
            {
                return null;
            }

            return new SeatMoveData
            {
                Scene = TeamPresenter.OfficeScene(level, top, work.Career),
                From = level >= top ? PixelScenes.CeoSpots[0] : TeamPresenter.OfficeSeat(level - 1, top),
                To = TeamPresenter.OfficeSeat(level, top),
            };
        }

        /// <summary>
        /// 사건 카드에 시킨 사람·상황·지금 호감과 직급에 맞는 고르기를 입혀요. 버튼의 순서와 하는 일은 그대로예요.
        /// </summary>
        public static void Dress(WorkCardData card, WorkSession work, WorkEventKind kind)
        {
            foreach ((string from, string to) in Labels(Tier(work)))
            {
                Rename(card, from, to);
            }

            if (work.IsCeo)
            {
                card.Message = card.Message.Replace("상사 호감", FavorName(work));
            }

            card.Message = $"{Asker(work, kind)}\n\"{Situation(work, kind)}\"\n"
                + $"지금 {FavorName(work)} {work.BossFavor}\n{card.Message}";
            card.Face = Face(work);
        }

        /// <summary>마감 연타의 단추 글자예요: 직급이 오르면 서류를 쓰지 않고 결재·서명해요 (게시판 75, 초안).</summary>
        public static string PaperLabel(WorkSession work) => s_papers[Tier(work)];

        private static readonly string[] s_papers = { "서류 쓰기!", "결재하기!", "서명하기!" };

        // 사원~과장 0, 부장~이사 1, 대표 2 (게시판 75의 표: 보상은 같고 글과 고르기만 달라요).
        private static int Tier(WorkSession work) => work.IsCeo ? 2 : work.Level >= 4 ? 1 : 0;

        private static string Asker(WorkSession work, WorkEventKind kind)
        {
            switch (Tier(work))
            {
                case 0: return $"{Name(work)}이 시켰어요";
                case 1: return work.Team.Members.Count > 0
                    ? $"팀원 {UiText.Subject(work.Team.Members[work.TurnsOf(kind) % work.Team.Members.Count].Name)} 올렸어요"
                    : "팀에서 올라온 일이에요";
                default: return "대표가 정할 일이에요";
            }
        }

        private static IEnumerable<(string, string)> Labels(int tier)
        {
            if (tier == 1)
            {
                yield return ("받기", "직접 챙기기");
                yield return ("거절", "돌려보내기");
                yield return ("도전하기", "직접 검토하기");
                yield return ("바로 고치기", "바로 수습하기");
            }
            else if (tier == 2)
            {
                yield return ("받기", "참석하기");
                yield return ("거절", "미루기");
                yield return ("도전하기", "계약 챙기기");
                yield return ("바로 고치기", "비상 지휘하기");
            }
        }

        // 버튼 글자와 안내 줄의 "이름:"을 함께 바꿔요.
        private static void Rename(WorkCardData card, string from, string to)
        {
            CardButton button = card.Buttons.Find(b => b.Label == from);
            if (button != null)
            {
                button.Label = to;
                card.Message = card.Message.Replace(from + ":", to + ":");
            }
        }

        // 회사와 상사의 직급으로 정해서 대표는 회사마다 한 사람이에요.
        private static uint Seed(WorkSession work) => Hash($"{work.CompanyName}:{BossRank(work)}");

        // string.GetHashCode는 실행 환경마다 달라질 수 있어서 직접 섞어요 (FNV-1a). 얼굴을 늘 같게 만들 때 써요.
        internal static uint Hash(string text)
        {
            uint hash = 2166136261;
            foreach (char c in text)
            {
                hash = unchecked((hash ^ c) * 16777619);
            }

            return hash;
        }

        /// <summary>상사의 모습이에요. 카드의 얼굴과 사무실의 상사가 같이 써요.</summary>
        public static PixelLook Look(WorkSession work) => Look(Seed(work));

        private static PixelLook Look(uint seed)
        {
            string Pick(string[] list, int shift) => list[(int)((seed >> shift) % (uint)list.Length)];
            var parts = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("head", "#F1CBAF"),
                new KeyValuePair<string, string>(Pick(s_hairs, 4), Pick(s_hairColors, 8)),
                new KeyValuePair<string, string>("eyes", "#2B1F1D"),
                new KeyValuePair<string, string>("top_shirt", Pick(s_shirts, 12)),
                new KeyValuePair<string, string>("leg_pants", "#3A3F4B"),
                new KeyValuePair<string, string>("shoe_loafer", "#2B1F1D"),
            };
            if (((seed >> 16) & 1) == 1)
            {
                parts.Add(new KeyValuePair<string, string>("glasses", "#3A3A44"));
            }

            return PixelLook.From(parts, s_adult);
        }
    }
}
