using System;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// POP-02 조기 종료: 생존 게이지가 두 번째로 0이 됨 (화면 명세 8장, 기획서 4-2 순화 표현).
    /// </summary>
    public sealed class EarlyEndPopup : PopupView
    {
        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private ClayButton _confirm;

        /// <summary>[결과 보기]를 눌렀을 때.</summary>
        public event Action Confirmed;

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform modal = ModalColumn(ui);
            Badge(ui, ui.Centered(modal, 0));
            ui.Text(modal, "인생 1막 종료", TextStyle.Heading(28).Aligned(s_center));
            ui.Text(modal, "너무 무리했어요. 이번 인생은 여기까지예요.", TextStyle.Body(13, UiTheme.SubInk).Aligned(s_center));
            RectTransform row = ui.Centered(modal, 0);
            ClayBox chip = ui.Box(row, "뱃지 안내", BoxStyle.Outline(UiTheme.Hex(0xFFF3C4), UiTheme.Ink, 12));
            ui.Row(chip, 0, 8, 12);
            ui.Text(chip.Rect, "조기 종료 엔딩 뱃지를 받았어요", TextStyle.Strong(12, UiTheme.Ink));
            _confirm = ui.ActionButton(modal, "결과 보기", ButtonKind.Primary, "check");
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _confirm.OnClick(() => Confirmed?.Invoke());
        }

        private static void Badge(UiFactory ui, Transform parent)
        {
            ClayBox badge = ui.Box(parent, "뱃지", new BoxStyle(UiTheme.Hex(0xFFD45C), UiTheme.Ink, 42, 2, 3));
            UiFactory.Size(badge, 84f, 84f);
            ui.Row(badge, 0, 0, 0).childAlignment = TextAnchor.MiddleCenter;
            ui.Text(badge.Rect, "★", TextStyle.Body(44, UiTheme.Ink).Aligned(s_center));
        }
    }
}
