using System;
using System.Collections.Generic;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>소꿉친구 라이벌의 카드와 수능 결과 한 줄을 만들어요 (구현계획_라이벌장면, 문구는 제안).</summary>
    public static class RivalPresenter
    {
        private static readonly Dictionary<string, Texture2D> s_faces = new Dictionary<string, Texture2D>();

        /// <summary>고1 입학의 소개 카드.</summary>
        public static FamilyPopupData Intro(Rival r)
        {
            string sex = r.Gender == "male" ? "남" : "여";
            return new FamilyPopupData
            {
                Title = "소꿉친구",
                Message = $"{r.Name} · {sex} · 같은 동네에서 자랐어요\n\"고등학교에서도 지지 않을 거야.\"",
            };
        }

        /// <summary>
        /// 친구의 얼굴(도트 그림)이에요 (게시판 18). 이름·성별로 정해 늘 같고, 게임의 무작위는 뽑지 않아요. 옷장이 없으면 null이에요.
        /// </summary>
        public static Texture2D Face(CharacterParts parts, Rival r)
        {
            Wardrobe wardrobe = parts != null ? parts.Wardrobe : null;
            if (wardrobe == null)
            {
                return null;
            }

            string key = r.Name + r.Gender;
            if (!s_faces.TryGetValue(key, out Texture2D face) || face == null)
            {
                face = Draw(parts, wardrobe, r);
                s_faces[key] = face;
            }

            return face;
        }

        private static Texture2D Draw(CharacterParts parts, Wardrobe wardrobe, Rival r)
        {
            var random = new SystemRandom(unchecked((int)BossPresenter.Hash(r.Name + r.Gender)));
            Appearance look = Appearance.Roll(wardrobe.Table, r.Gender, random);
            OutfitData outfit = wardrobe.DefaultFor(r.Gender, "high", null);
            var layers = CharacterLayers.For(wardrobe.Table, look, outfit, r.Gender, "high");
            var pose = new PixelPose(new CharacterPose { Yaw = CharacterPose.StandYaw, Eyes = 1f });
            return PixelFigure.Draw(PixelLook.From(layers, parts.Rig.Stage("high")), pose).ToTexture("친구 얼굴");
        }

        /// <summary>취업학교의 고3은 모의고사 대신 현장 실습 카드예요 (게시판 82).</summary>
        public static FamilyPopupData Practice(Rival r) => new FamilyPopupData
        {
            Title = "현장 실습",
            Message = $"공장과 회사에 실습을 나갔어요\n{r.Name}은 모의고사를 봤대요\n\"나도 곧 따라갈게.\"",
        };

        /// <summary>모의고사 앞의 내기 카드예요 (게시판 3-1-6). 받기·피하기를 골라요.</summary>
        public static WorkCardData Bet(Rival r, Action accept, Action skip)
        {
            return new WorkCardData
            {
                Title = "모의고사 내기",
                Message = $"{r.Name}: \"이번 모의고사로 내기할래?\"\n"
                    + $"이기면 멘탈 +{RivalRules.BetMental} · 져도 벌점 없음",
                Buttons = new List<CardButton>
                {
                    new CardButton { Label = "내기 받기", Click = accept },
                    new CardButton { Label = "피하기", Kind = ButtonKind.Secondary, Click = skip },
                },
            };
        }

        /// <summary>고3 모의고사 카드. 마지막 줄은 누가 높은지에 따라 달라요. bet이면 내기 결과도 적어요.</summary>
        public static FamilyPopupData Mock(Rival r, int myScore, bool bet = false)
        {
            string word = myScore > r.MockScore ? "\"이번엔 졌네. 수능은 몰라.\""
                : myScore < r.MockScore ? "\"수능까지 따라올 수 있겠어?\""
                : "\"똑같네. 수능에서 보자.\"";
            return new FamilyPopupData
            {
                Title = "고3 모의고사",
                Message = $"나 {myScore}점 · {Grade(myScore)}등급\n"
                    + $"{r.Name} {r.MockScore}점 · {Grade(r.MockScore)}등급\n"
                    + (bet ? BetLine(myScore > r.MockScore) + "\n" : "")
                    + $"{AdmissionPresenter.CutLine(false, SuneungRules.NewestCuts)}\n{word}",
            };
        }

        /// <summary>
        /// 수능 결과 화면의 한 줄: 친구의 등급과 점수, 나와의 차이 (게시판 14). 라이벌이 없으면 빈 글자예요.
        /// 재수한 해(retakes가 1 이상)면 친구는 첫 수능 점수로 이미 대학에 갔어요 (게시판 83-3).
        /// </summary>
        public static string ExamLine(Rival r, SuneungResult mine, int retakes = 0)
        {
            if (!r.Known)
            {
                return string.Empty;
            }

            int score = r.ExamScore(mine.CutVersion);
            if (retakes > 0)
            {
                string when = retakes == 1 ? "작년에" : $"{retakes}년 전에";
                return $"소꿉친구 {r.Name} · {when} {score:0.0}점으로 대학에 갔어요";
            }

            double lead = Math.Round(mine.Score - score, 1, MidpointRounding.AwayFromZero);
            string gap = lead > 0 ? $"내가 {lead:0.0}점 앞서요" : lead < 0 ? $"내가 {-lead:0.0}점 뒤져요" : "나와 똑같아요";
            return $"소꿉친구 {r.Name} · {SuneungSystem.GradeOf(score, false, mine.CutVersion)}등급 · {score:0.0}점 · {gap}";
        }

        private static string Grade(int score) => SuneungSystem.GradeOf(score, false);

        private static string BetLine(bool won) =>
            won ? $"내기에서 이겼어요 · 멘탈 +{RivalRules.BetMental}" : "내기는 못 이겼어요 · 벌점은 없어요";
    }
}
