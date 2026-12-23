using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>소꿉친구 라이벌의 값이에요 (결정 515~517, 초안).</summary>
    public static class RivalRules
    {
        /// <summary>실력(능력치와 같은 자)의 가장 낮은 값.</summary>
        public const int MinScore = 20;

        /// <summary>실력의 가장 높은 값.</summary>
        public const int MaxScore = 50;

        /// <summary>고3 모의고사 때 실력은 수능 때의 몇 %인지예요.</summary>
        public const int MockPercent = 70;

        /// <summary>모의고사 장면은 학교 칸을 이만큼 끝낸 뒤예요.</summary>
        public const int MockSlots = 8;
    }

    /// <summary>판마다 한 번 뽑는 소꿉친구 라이벌이에요 (결정 514~517). 이겨도 져도 효과가 없어요.</summary>
    public sealed class Rival
    {
        /// <summary>이름. 라이벌이 없으면 빈 글자예요.</summary>
        public string Name { get; private set; } = "";

        /// <summary>성별 ("male"/"female").</summary>
        public string Gender { get; private set; } = "";

        /// <summary>
        /// 실력이에요. 능력치와 같은 자라서 저장 값은 그대로예요. 놀이를 넣은 수능(게시판 14)의 점수는 <see cref="ExamScore"/>가
        /// 능력치처럼 바꿔요.
        /// </summary>
        public int Score { get; private set; }

        /// <summary>수능 점수예요. 놀이를 넣기 전에 본 수능(oldScale)이면 실력이 그대로 점수예요.</summary>
        public int ExamScore(bool oldScale) => oldScale ? Score : SuneungSystem.Estimate(Score);

        /// <summary>본 장면 수: 0(없음)·1(입학)·2(모의고사까지).</summary>
        public int Seen { get; set; }

        /// <summary>고3 모의고사 점수예요. 실수 오차가 없게 정수로 반올림해요.</summary>
        public int MockScore => SuneungSystem.Estimate((Score * RivalRules.MockPercent + 50) / 100);

        /// <summary>라이벌이 있는 판인지예요.</summary>
        public bool Known => Name.Length > 0;

        /// <summary>names에서 내 이름을 빼고 뽑아요. 남는 이름이 없으면 라이벌이 없어요.</summary>
        public static Rival Roll(IRandom random, IReadOnlyList<string> names, string myName)
        {
            List<string> pool = names.Where(name => name != myName).ToList();
            if (pool.Count == 0)
            {
                return new Rival();
            }

            return new Rival
            {
                Name = pool[random.Next(pool.Count)],
                Gender = random.Next(2) == 0 ? "male" : "female",
                Score = RivalRules.MinScore + random.Next(RivalRules.MaxScore - RivalRules.MinScore + 1),
            };
        }

        /// <summary>저장한 값으로 되살려요. 예전 세이브는 이름이 비어 있어 라이벌이 없어요.</summary>
        public static Rival From(RivalSaveData data) => new Rival
        {
            Name = data.name ?? "", Gender = data.gender ?? "", Score = data.score, Seen = data.seen,
        };

        /// <summary>저장할 값이에요.</summary>
        public RivalSaveData ToSave() => new RivalSaveData { name = Name, gender = Gender, score = Score, seen = Seen };
    }
}
