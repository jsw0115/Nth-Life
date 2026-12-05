using System;
using NthLife.Core;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 수능 규칙 상수예요 (결정 87~89·108·109·117·269, MVP 수치 초안 3장). 모든 수치는 초안이에요.
    /// 등급 컷은 고1 시작(능력치 10에서 9칸) 기준으로 다시 정했어요 (설계 7장 #1, 결정 87의 방법: 한 분야에 집중한 학생의
    /// 상위 5%가 S, 70%가 B 이상, A는 S와 B의 가운데, C·D는 같은 간격). 값은 SuneungDistributionReport의 제안을 0.5점
    /// 단위로 반올림했고, 이전 값(S 79.5 등)은 초·중을 거친 능력치 기준이었어요.
    /// shortcut: 코드 상수예요. 능력치 상승 수치가 바뀌면 보고 테스트를 다시 돌려 이 한 곳만 고치면 돼요.
    /// </summary>
    public static class SuneungRules
    {
        /// <summary>진로 성향: 이과.</summary>
        public const string Science = "science";
        /// <summary>진로 성향: 문과.</summary>
        public const string Humanities = "humanities";
        /// <summary>진로 성향: 예체능.</summary>
        public const string Arts = "arts";
        /// <summary>등급 이름. 앞쪽이 높아요.</summary>
        public static readonly string[] Grades = { "S", "A", "B", "C", "D", "E" };
        /// <summary>S~D 최소 점수 (수능). E는 그 아래.</summary>
        public static readonly double[] GeneralCuts = { 48.5, 37.0, 25.5, 13.5, 2.0 };
        /// <summary>S~D 최소 점수 (예체능 전공, 수능과 실기를 섞은 점수).</summary>
        public static readonly double[] ArtsCuts = { 33.5, 29.0, 24.5, 20.5, 16.0 };
        /// <summary>영역 비중 (국어, 수학, 영어, 탐구): 이과.</summary>
        public static readonly double[] ScienceWeights = { 0.5, 1.5, 0.5, 1.5 };
        /// <summary>영역 비중 (국어, 수학, 영어, 탐구): 문과·예체능.</summary>
        public static readonly double[] EqualWeights = { 1.0, 1.0, 1.0, 1.0 };
        /// <summary>미니게임 결과를 쓰는 비율 (나머지는 능력치).</summary>
        public const double MiniGameShare = 0.5;
        /// <summary>임시 미니게임 결과의 무작위 폭 (±). 미니게임이 생기면 없애요.</summary>
        public const int PlaceholderSpread = 10;
        /// <summary>예체능 전공에서 실기가 차지하는 비율.</summary>
        public const double PracticalShare = 0.5;
    }

    /// <summary>
    /// 수능 한 번의 결과예요.
    /// </summary>
    public sealed class SuneungResult
    {
        /// <summary>진로 성향.</summary>
        public string Track { get; set; }
        /// <summary>국어 점수.</summary>
        public int Korean { get; set; }
        /// <summary>수학 점수.</summary>
        public int Math { get; set; }
        /// <summary>영어 점수.</summary>
        public int English { get; set; }
        /// <summary>탐구 점수.</summary>
        public int Inquiry { get; set; }
        /// <summary>4영역 가중 평균.</summary>
        public double Score { get; set; }
        /// <summary>수능 등급 "S"~"E".</summary>
        public string Grade { get; set; }
    }

    /// <summary>
    /// 수능 점수와 등급을 계산해요. 화면과 무관한 순수 계산이에요.
    /// </summary>
    public static class SuneungSystem
    {
        /// <summary>
        /// 수능을 봐요. 미니게임 결과 자리는 지금 능력치에 무작위 ±10을 더한 값이에요 (설계 4-2).
        /// </summary>
        public static SuneungResult Take(GaugeSet gauges, string track, IRandom random)
        {
            GaugeType inquiryAbility = InquiryAbility(track);
            double[] weights = track == SuneungRules.Science ? SuneungRules.ScienceWeights : SuneungRules.EqualWeights;
            int korean = Area(gauges.Get(GaugeType.Language), random);
            int math = Area(gauges.Get(GaugeType.MathScience), random);
            int english = Area(gauges.Get(GaugeType.Language), random);
            int inquiry = Area(gauges.Get(inquiryAbility), random);
            double total = korean * weights[0] + math * weights[1] + english * weights[2] + inquiry * weights[3];
            double score = total / (weights[0] + weights[1] + weights[2] + weights[3]);
            return new SuneungResult
            {
                Track = track, Korean = korean, Math = math, English = english, Inquiry = inquiry,
                Score = score, Grade = GradeOf(score, false),
            };
        }

        /// <summary>
        /// 점수의 등급을 돌려줘요. 예체능 전공은 따로 정한 컷을 써요 (결정 108·269).
        /// </summary>
        public static string GradeOf(double score, bool artsMajor)
        {
            double[] cuts = artsMajor ? SuneungRules.ArtsCuts : SuneungRules.GeneralCuts;
            for (int i = 0; i < cuts.Length; i++)
            {
                if (score >= cuts[i])
                {
                    return SuneungRules.Grades[i];
                }
            }

            return SuneungRules.Grades[SuneungRules.Grades.Length - 1];
        }

        /// <summary>
        /// 예체능 전공 점수: 수능 점수와 실기(미술과 운동 중 높은 능력치)를 섞어요 (결정 89).
        /// </summary>
        public static double ArtsScore(double suneungScore, GaugeSet gauges)
        {
            int practical = Math.Max(gauges.Get(GaugeType.Art), gauges.Get(GaugeType.Sports));
            return suneungScore * (1 - SuneungRules.PracticalShare) + practical * SuneungRules.PracticalShare;
        }

        private static GaugeType InquiryAbility(string track)
        {
            switch (track)
            {
                case SuneungRules.Science: return GaugeType.MathScience;
                case SuneungRules.Humanities: return GaugeType.Language;
                case SuneungRules.Arts: return GaugeType.Art;
                default: throw new ArgumentException("알 수 없는 진로 성향이에요.", nameof(track));
            }
        }

        private static int Area(int ability, IRandom random)
        {
            int spread = SuneungRules.PlaceholderSpread;
            int mini = ability + (int)(random.NextDouble() * (spread * 2 + 1)) - spread;
            mini = Math.Max(0, Math.Min(100, mini));
            double mixed = mini * SuneungRules.MiniGameShare + ability * (1 - SuneungRules.MiniGameShare);
            return (int)Math.Round(mixed, MidpointRounding.AwayFromZero);
        }
    }
}
