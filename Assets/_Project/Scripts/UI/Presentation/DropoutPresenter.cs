using System;
using System.Collections.Generic;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>고교 자퇴와 검정고시의 카드예요 (구현계획_고교자퇴 Task 2, 결정 710~721). 문구는 모두 제안이에요.</summary>
    public static class DropoutPresenter
    {
        /// <summary>자퇴 예약 확인 카드예요 (결정 711).</summary>
        public static WorkCardData Confirm(Action yes, Action no)
        {
            CardButton cancel = WorkEventPresenter.Button("취소", no);
            cancel.Kind = ButtonKind.Secondary;
            return Card("자퇴", "해가 끝나면 학교를 그만둬요. 고3 나이가 끝날 때까지 학교 없이 지내며 검정고시를 봐요. "
                + "해가 끝나기 전에는 취소할 수 있어요.", WorkEventPresenter.Button("자퇴 예약", yes), cancel);
        }

        /// <summary>해가 끝나 자퇴를 적용하는 카드예요.</summary>
        public static WorkCardData Dropped(Action ok) => Card("학교를 그만뒀어요",
            "학원·문제집·알바를 할 수 있어요. 해가 끝날 때마다 검정고시를 봐요.", WorkEventPresenter.Button("확인", ok));

        /// <summary>검정고시 결과 카드예요. score는 평균(내림)이에요 (결정 713).</summary>
        public static WorkCardData GedResult(bool passed, int score, Action ok)
        {
            int need = DropoutRules.PassSum / 2;
            string message = passed
                ? $"평균 {score}점이에요 ({need}점 이상 합격). 고3 나이가 끝나면 수능을 볼 수 있어요."
                : $"평균 {score}점이에요. {need}점이 필요해요.";
            return Card(passed ? "검정고시 합격" : "검정고시 불합격", message, WorkEventPresenter.Button("확인", ok));
        }

        /// <summary>검정고시에 붙지 못한 채 고3 나이가 끝난 카드예요 (구현계획_고교자퇴 R5).</summary>
        public static WorkCardData FailedAtGraduation(Action extraYear, Action jobPrep) => Card("어떻게 할까요?",
            "검정고시에 붙지 못한 채 고교 나이가 끝났어요.", WorkEventPresenter.Button("한 해 더", extraYear),
            WorkEventPresenter.Button("취업 준비", jobPrep));

        private static WorkCardData Card(string title, string message, params CardButton[] buttons) =>
            new WorkCardData { Title = title, Message = message, Buttons = new List<CardButton>(buttons) };
    }
}
