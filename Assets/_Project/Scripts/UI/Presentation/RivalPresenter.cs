using System;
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

            var random = new SystemRandom(unchecked((int)BossPresenter.Hash(r.Name + r.Gender)));
            Appearance look = Appearance.Roll(wardrobe.Table, r.Gender, random);
            OutfitData outfit = wardrobe.DefaultFor(r.Gender, "high", null);
            var layers = CharacterLayers.For(wardrobe.Table, look, outfit, r.Gender, "high");
            var pose = new PixelPose(new CharacterPose { Yaw = CharacterPose.StandYaw, Eyes = 1f });
            return PixelFigure.Draw(PixelLook.From(layers, parts.Rig.Stage("high")), pose).ToTexture("친구 얼굴");
        }

        /// <summary>고3 모의고사 카드. 마지막 줄은 누가 높은지에 따라 달라요.</summary>
        public static FamilyPopupData Mock(Rival r, int myScore)
        {
            string word = myScore > r.MockScore ? "\"이번엔 졌네. 수능은 몰라.\""
                : myScore < r.MockScore ? "\"수능까지 따라올 수 있겠어?\""
                : "\"똑같네. 수능에서 보자.\"";
            return new FamilyPopupData
            {
                Title = "고3 모의고사",
                Message = $"나 {myScore}점 · {Grade(myScore)}등급\n"
                    + $"{r.Name} {r.MockScore}점 · {Grade(r.MockScore)}등급\n"
                    + $"{AdmissionPresenter.CutLine(false, false)}\n{word}",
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

            int score = r.ExamScore(mine.OldScale);
            if (retakes > 0)
            {
                string when = retakes == 1 ? "작년에" : $"{retakes}년 전에";
                return $"소꿉친구 {r.Name} · {when} {score:0.0}점으로 대학에 갔어요";
            }

            double lead = Math.Round(mine.Score - score, 1, MidpointRounding.AwayFromZero);
            string gap = lead > 0 ? $"내가 {lead:0.0}점 앞서요" : lead < 0 ? $"내가 {-lead:0.0}점 뒤져요" : "나와 똑같아요";
            return $"소꿉친구 {r.Name} · {SuneungSystem.GradeOf(score, false, mine.OldScale)}등급 · {score:0.0}점 · {gap}";
        }

        private static string Grade(int score) => SuneungSystem.GradeOf(score, false);
    }
}
