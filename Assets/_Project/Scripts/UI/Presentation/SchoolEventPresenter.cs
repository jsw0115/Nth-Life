using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Gauges;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 학교 사건의 말풍선 글자와 카드예요 (게시판 3-1). 고르기 차례와 보상은 <see cref="SchoolEvents"/>에 있고, 버튼의 숫자는
    /// 거기서 읽어 적어요. 문구는 모두 초안이에요.
    /// </summary>
    public static class SchoolEventPresenter
    {
        private const string Dot = " · ";

        /// <summary>말풍선 이름표 글자.</summary>
        public static string BubbleLabel(SchoolEventKind kind)
        {
            switch (kind)
            {
                case SchoolEventKind.Exam: return "시험!";
                case SchoolEventKind.Class: return "수업!";
                case SchoolEventKind.GroupWork: return "조별!";
                case SchoolEventKind.Festival: return "축제!";
                default: return "학원!";
            }
        }

        /// <summary>
        /// 사건 카드: 고르기마다 버튼 하나예요. 버튼에 오르내리는 값을 미리 적어요. 시험과 수업은 주인공 겉모습으로 그린
        /// 장면이 함께 보여요.
        /// </summary>
        public static WorkCardData Card(SchoolEvent e, Action<int> pick, PixelLook look = null)
        {
            (string title, string message, string[] options) = Texts(e);
            if (e.Missed)
            {
                message += "\n늦어서 보상은 절반이에요";
            }

            return new WorkCardData
            {
                Title = title,
                Message = message,
                Picture = Picture(e.Kind, look),
                Buttons = options.Select((label, i) => new CardButton
                {
                    Label = label + Dot + RewardText(SchoolEvents.RewardOf(e, i)),
                    Click = () => pick(i),
                }).ToList(),
            };
        }

        // 조별 과제·축제·학원 카드에는 그림이 없어요.
        private static Texture2D Picture(SchoolEventKind kind, PixelLook look)
        {
            switch (kind)
            {
                case SchoolEventKind.Exam: return CardPictures.NightDesk(look);
                case SchoolEventKind.Class: return CardPictures.ClassSeats(look);
                default: return null;
            }
        }

        /// <summary>시험 뒤의 성적표 한 장이에요 (3-1-1). 지금 능력치를 적어요.</summary>
        public static WorkCardData ReportCard(GaugeSet gauges, string reward, Action close)
        {
            IEnumerable<string> lines = GaugeTypes.Abilities.Select(a => $"{UiText.GaugeName(a)} {gauges.Get(a)}");
            return new WorkCardData
            {
                Title = "성적표",
                Message = string.Join("\n", lines) + $"\n이번 시험: {reward}",
                Buttons = new List<CardButton> { new CardButton { Label = "확인", Click = close } },
            };
        }

        /// <summary>보상 한 줄: "언어 +1 · 체력 −5".</summary>
        public static string RewardText(SchoolReward reward)
        {
            var parts = new List<string>();
            if (reward.Ability.HasValue)
            {
                parts.Add($"{UiText.GaugeName(reward.Ability.Value)} +1");
            }

            AddPart(parts, GaugeType.Stamina, reward.Stamina);
            AddPart(parts, GaugeType.Mental, reward.Mental);
            if (reward.Money != 0)
            {
                parts.Add(UiText.Money(reward.Money));
            }

            return string.Join(Dot, parts);
        }

        private static void AddPart(List<string> parts, GaugeType type, int value)
        {
            if (value != 0)
            {
                parts.Add($"{UiText.GaugeName(type)} {UiText.Signed(value)}");
            }
        }

        // 고르기 글은 SchoolEvents의 보상과 같은 차례예요.
        private static (string, string, string[]) Texts(SchoolEvent e)
        {
            string subject = UiText.GaugeName(e.Subject);
            switch (e.Kind)
            {
                case SchoolEventKind.Exam:
                    return ("학기 끝 시험", $"{subject} 시험이 코앞이에요", new[] { "밤새우기", "일찍 자기", "노트 빌리기" });
                case SchoolEventKind.Class:
                    return ("수업 중", $"선생님이 {subject} 문제를 물어봐요", new[] { "대답하기", "신호 보내기", "자는 척" });
                case SchoolEventKind.GroupWork:
                    return ("조별 과제", "조원들이 아무것도 안 해 와요", new[] { "혼자 하기", "설득하기", "이름 빼기" });
                case SchoolEventKind.Festival:
                    return ("가을 축제", "학교가 축제로 들썩여요", new[] { "무대", "음식 팔기", "구경" });
                default:
                    return ("학원 반 편성", "어느 반에 들어갈까요?", new[] { "어려운 반", "어려운 반", "어려운 반", "맞는 반" });
            }
        }
    }
}
