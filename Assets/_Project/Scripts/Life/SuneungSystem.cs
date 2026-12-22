using System;
using System.Collections.Generic;
using NthLife.Core;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 수능 규칙 상수예요 (결정 87~89·108·109·117·269, MVP 수치 초안 3장). 모든 수치는 초안이에요.
    /// 등급 컷은 놀이 네 가지(게시판 14)를 넣고 다시 정했어요 (결정 87의 방법: 한 분야에 집중한 학생의 상위 5%가 S, 70%가
    /// B 이상, A는 S와 B의 가운데, C·D는 같은 간격). 놀이 실력은 40~90점이 고르게 나온다고 봤고(D-11), 말풍선과 행사를 모두
    /// 놓친 학생 기준이에요. 값은 SuneungDistributionReport의 제안을 0.5점 단위로 반올림했어요.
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
        public static readonly double[] GeneralCuts = { 61.5, 52.5, 44.0, 35.5, 27.0 };
        /// <summary>S~D 최소 점수 (예체능 전공, 수능과 실기를 섞은 점수).</summary>
        public static readonly double[] ArtsCuts = { 46.5, 41.0, 35.5, 30.0, 24.5 };
        /// <summary>놀이를 넣기 전에 본 수능(옛 세이브)의 컷이에요 (결정 317).</summary>
        public static readonly double[] OldGeneralCuts = { 48.5, 37.0, 25.5, 13.5, 2.0 };
        /// <summary>놀이를 넣기 전에 본 수능(옛 세이브)의 예체능 컷이에요 (결정 317).</summary>
        public static readonly double[] OldArtsCuts = { 33.5, 29.0, 24.5, 20.5, 16.0 };
        /// <summary>영역 비중 (국어, 수학, 영어, 탐구): 이과.</summary>
        public static readonly double[] ScienceWeights = { 0.5, 1.5, 0.5, 1.5 };
        /// <summary>영역 비중 (국어, 수학, 영어, 탐구): 문과·예체능.</summary>
        public static readonly double[] EqualWeights = { 1.0, 1.0, 1.0, 1.0 };
        /// <summary>영역 이름. 시험 보는 차례예요.</summary>
        public static readonly string[] AreaNames = { "국어", "수학", "영어", "탐구" };
        /// <summary>영역 수.</summary>
        public const int Areas = 4;
        /// <summary>점수 만점.</summary>
        public const int MaxScore = 100;
        /// <summary>미니게임 결과를 쓰는 비율 (나머지는 능력치).</summary>
        public const double MiniGameShare = 0.5;
        /// <summary>
        /// [맡기기]의 미니게임 점수 = 이 값 + 능력치 × <see cref="PlaceholderAbility"/> ± <see cref="PlaceholderSpread"/>예요.
        /// 직접 풀 때와 기대 등급이 비슷하게 맞춘 초안이에요 (게시판 14).
        /// </summary>
        public const int PlaceholderBase = 58;
        /// <summary>[맡기기]에서 능력치를 넣는 비율 (초안, 게시판 14).</summary>
        public const double PlaceholderAbility = 0.3;
        /// <summary>[맡기기] 점수의 무작위 폭 (±, 초안, 게시판 14).</summary>
        public const int PlaceholderSpread = 20;
        /// <summary>예체능 전공에서 실기가 차지하는 비율.</summary>
        public const double PracticalShare = 0.5;

        /// <summary>그 진로 성향의 영역 비중이에요.</summary>
        public static double[] Weights(string track) => track == Science ? ScienceWeights : EqualWeights;

        /// <summary>등급 컷이에요. oldScale은 놀이를 넣기 전에 본 수능이에요.</summary>
        public static double[] Cuts(bool artsMajor, bool oldScale)
        {
            return artsMajor ? (oldScale ? OldArtsCuts : ArtsCuts) : (oldScale ? OldGeneralCuts : GeneralCuts);
        }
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
        /// <summary>놀이를 넣기 전에 본 수능인지. 옛 세이브의 결과라서 옛 등급 컷으로 읽어요 (게시판 14).</summary>
        public bool OldScale { get; set; }
    }

    /// <summary>
    /// 수능 점수와 등급을 계산해요. 화면과 무관한 순수 계산이에요.
    /// </summary>
    public static class SuneungSystem
    {
        /// <summary>네 영역을 모두 맡겨서 수능을 봐요.</summary>
        public static SuneungResult Take(GaugeSet gauges, string track, IRandom random)
        {
            var scores = new int[SuneungRules.Areas];
            for (int area = 0; area < scores.Length; area++)
            {
                scores[area] = AreaScore(gauges, track, area, null, random);
            }

            return Grade(track, scores);
        }

        /// <summary>
        /// 영역 하나의 점수예요: 미니게임 점수(0~100)와 능력치를 섞어요. play가 null이면 맡긴 것이라 능력치로 어림한 점수에
        /// 무작위를 더해요 (설계 4-2, 게시판 14). 직접 푼 영역은 무작위를 뽑지 않아요.
        /// </summary>
        public static int AreaScore(GaugeSet gauges, string track, int area, int? play, IRandom random)
        {
            int ability = gauges.Get(AbilityOf(track, area));
            return Mix(play ?? Placeholder(ability) + Offset(random), ability);
        }

        /// <summary>모르는 진로 성향이면 ArgumentException이에요.</summary>
        public static void CheckTrack(string track) => InquiryAbility(track);

        /// <summary>영역 점수 넷(국어, 수학, 영어, 탐구)으로 점수와 등급을 매겨요.</summary>
        public static SuneungResult Grade(string track, IReadOnlyList<int> scores)
        {
            double[] weights = SuneungRules.Weights(track);
            double total = 0.0;
            double sum = 0.0;
            for (int i = 0; i < weights.Length; i++)
            {
                total += scores[i] * weights[i];
                sum += weights[i];
            }

            double score = total / sum;
            return new SuneungResult
            {
                Track = track, Korean = scores[0], Math = scores[1], English = scores[2], Inquiry = scores[3],
                Score = score, Grade = GradeOf(score, false),
            };
        }

        /// <summary>능력치가 이만할 때 맡기면 나올 점수예요 (무작위 없음). 모의고사와 소꿉친구 점수에 써요.</summary>
        public static int Estimate(int ability) => Mix(Placeholder(ability), ability);

        /// <summary>
        /// 점수의 등급을 돌려줘요. 예체능 전공은 따로 정한 컷을 써요 (결정 108·269).
        /// </summary>
        public static string GradeOf(double score, bool artsMajor, bool oldScale = false)
        {
            double[] cuts = SuneungRules.Cuts(artsMajor, oldScale);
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
            int practical = gauges.Get(PracticalAbility(gauges));
            return suneungScore * (1 - SuneungRules.PracticalShare) + practical * SuneungRules.PracticalShare;
        }

        /// <summary>실기로 보는 능력치예요: 미술과 운동 중 높은 것 (결정 89).</summary>
        public static GaugeType PracticalAbility(GaugeSet gauges) =>
            gauges.Get(GaugeType.Sports) > gauges.Get(GaugeType.Art) ? GaugeType.Sports : GaugeType.Art;

        // 국어·영어는 언어, 수학은 수리·과학, 탐구는 진로 성향의 능력치예요 (결정 88).
        private static GaugeType AbilityOf(string track, int area)
        {
            GaugeType inquiry = InquiryAbility(track);
            return area == 3 ? inquiry : area == 1 ? GaugeType.MathScience : GaugeType.Language;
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

        private static double Placeholder(int ability) =>
            SuneungRules.PlaceholderBase + ability * SuneungRules.PlaceholderAbility;

        private static int Offset(IRandom random)
        {
            int spread = SuneungRules.PlaceholderSpread;
            return (int)(random.NextDouble() * (spread * 2 + 1)) - spread;
        }

        private static int Mix(double mini, int ability)
        {
            double clamped = Math.Max(0.0, Math.Min(SuneungRules.MaxScore, mini));
            double mixed = clamped * SuneungRules.MiniGameShare + ability * (1 - SuneungRules.MiniGameShare);
            return (int)Math.Round(mixed, MidpointRounding.AwayFromZero);
        }
    }
}
