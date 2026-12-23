using System;
using System.Collections.Generic;
using NthLife.Core;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 수능 규칙 상수예요 (결정 87~89·108·109·117·269, MVP 수치 초안 3장). 모든 수치는 초안이에요.
    /// 등급 컷은 놀이 네 가지(게시판 14)를 넣고 다시 정했고(결정 87의 방법), 학교 카드 보장(게시판 15·6)을 넣으며 올렸어요
    /// (91차 665). 놀이 실력은 40~90점이 고르게 나온다고 봤고(D-11), 말풍선과 행사를 모두 놓친 학생 기준이에요.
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
        public static readonly double[] GeneralCuts = { 63.5, 54.0, 45.0, 35.5, 27.0 };
        /// <summary>S~D 최소 점수 (예체능 전공, 수능과 실기를 섞은 점수).</summary>
        public static readonly double[] ArtsCuts = { 45.5, 40.5, 35.0, 29.5, 24.5 };
        /// <summary>컷을 올리기 전에 본 수능의 컷이에요 (결정 317 뒤, 91차 665 전).</summary>
        public static readonly double[] PlayGeneralCuts = { 61.5, 52.5, 44.0, 35.5, 27.0 };
        /// <summary>컷을 올리기 전에 본 수능의 예체능 컷이에요.</summary>
        public static readonly double[] PlayArtsCuts = { 46.5, 41.0, 35.5, 30.0, 24.5 };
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
        /// <summary>컷 버전 1: 놀이를 넣기 전에 본 수능 (옛 세이브).</summary>
        public const int OldScaleCuts = 1;
        /// <summary>컷 버전 2: 놀이를 넣고 컷을 올리기 전에 본 수능.</summary>
        public const int PlayCuts = 2;
        /// <summary>컷 버전 3: 지금 보는 수능 (91차 665).</summary>
        public const int NewestCuts = 3;
        /// <summary>[맡기기]가 뽑는 놀이 점수의 아래 끝 (직접 푼 점수와 같은 분포, 91차 670).</summary>
        public const int DelegateMinPlay = 40;
        /// <summary>[맡기기]가 뽑는 놀이 점수의 위 끝.</summary>
        public const int DelegateMaxPlay = 90;
        /// <summary>예체능 전공에서 실기가 차지하는 비율.</summary>
        public const double PracticalShare = 0.5;

        /// <summary>그 진로 성향의 영역 비중이에요.</summary>
        public static double[] Weights(string track) => track == Science ? ScienceWeights : EqualWeights;

        /// <summary>그 컷 버전의 등급 컷이에요.</summary>
        public static double[] Cuts(bool artsMajor, int version)
        {
            switch (version)
            {
                case OldScaleCuts:
                    return artsMajor ? OldArtsCuts : OldGeneralCuts;
                case PlayCuts:
                    return artsMajor ? PlayArtsCuts : PlayGeneralCuts;
                default:
                    return artsMajor ? ArtsCuts : GeneralCuts;
            }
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
        /// <summary>이 시험의 컷 버전이에요. 옛 세이브의 결과는 그때의 컷과 점수 식으로 읽어요 (게시판 14, 91차 665).</summary>
        public int CutVersion { get; set; } = SuneungRules.NewestCuts;
    }

    /// <summary>
    /// 수능 점수와 등급을 계산해요. 화면과 무관한 순수 계산이에요.
    /// </summary>
    public static class SuneungSystem
    {
        /// <summary>네 영역을 모두 맡겨서 수능을 봐요. play는 이 시험에 뽑은 놀이 점수예요 (91차 670).</summary>
        public static SuneungResult Take(GaugeSet gauges, string track, int play)
        {
            var scores = new int[SuneungRules.Areas];
            for (int area = 0; area < scores.Length; area++)
            {
                scores[area] = AreaScore(gauges, track, area, play);
            }

            return Grade(track, scores);
        }

        /// <summary>[맡기기]가 시험마다 한 번 뽑는 놀이 점수예요 (40~90, 균등).</summary>
        public static int DrawPlay(IRandom random) =>
            SuneungRules.DelegateMinPlay + random.Next(SuneungRules.DelegateMaxPlay - SuneungRules.DelegateMinPlay + 1);

        /// <summary>영역 하나의 점수예요: 놀이 점수(0~100)와 능력치를 섞어요 (설계 4-2, 게시판 14).</summary>
        public static int AreaScore(GaugeSet gauges, string track, int area, int play) =>
            Mix(play, gauges.Get(AbilityOf(track, area)));

        /// <summary>모르는 진로 성향이면 ArgumentException이에요.</summary>
        public static void CheckTrack(string track) => InquiryAbility(track);

        /// <summary>영역 점수 넷(국어, 수학, 영어, 탐구)으로 점수와 등급을 매겨요.</summary>
        public static SuneungResult Grade(
            string track, IReadOnlyList<int> scores, int version = SuneungRules.NewestCuts)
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
                Score = score, Grade = GradeOf(score, false, version), CutVersion = version,
            };
        }

        /// <summary>
        /// 능력치가 이만할 때의 점수예요 (무작위 없음). 모의고사와 소꿉친구 점수에 써요. 그 컷 버전이 쓰던 식을 따라요:
        /// 지금은 놀이 점수의 가운데(65)와 반씩, 컷을 올리기 전은 58 + 능력치 × 0.3과 반씩, 놀이를 넣기 전은 능력치 그대로예요.
        /// </summary>
        public static int Estimate(int ability, int version = SuneungRules.NewestCuts)
        {
            if (version == SuneungRules.OldScaleCuts)
            {
                return ability;
            }

            double middle = (SuneungRules.DelegateMinPlay + SuneungRules.DelegateMaxPlay) / 2.0;
            return Mix(version == SuneungRules.PlayCuts ? 58 + ability * 0.3 : middle, ability);
        }

        /// <summary>
        /// 점수의 등급을 돌려줘요. 예체능 전공은 따로 정한 컷을 써요 (결정 108·269).
        /// </summary>
        public static string GradeOf(double score, bool artsMajor, int version = SuneungRules.NewestCuts)
        {
            double[] cuts = SuneungRules.Cuts(artsMajor, version);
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

        private static int Mix(double mini, int ability)
        {
            double clamped = Math.Max(0.0, Math.Min(SuneungRules.MaxScore, mini));
            double mixed = clamped * SuneungRules.MiniGameShare + ability * (1 - SuneungRules.MiniGameShare);
            return (int)Math.Round(mixed, MidpointRounding.AwayFromZero);
        }
    }
}
