using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// POP-01 입원 안내: 이번 칸은 입원이고 회복량을 보여 줘요 (화면 명세 7장, 결정 7·37).
    /// </summary>
    public sealed class HospitalPopup : PopupView
    {
        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        private const string SchoolTitle = "입원했어요";
        private const string SchoolSubtitle = "이번 학기는 쉬어요";
        private const string SchoolWarning = "한 번 더 쓰러지면 인생 1막이 끝나요";

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _subtitle;
        [SerializeField] private TextMeshProUGUI[] _recovery;
        [SerializeField] private TextMeshProUGUI _warning;
        [SerializeField] private ClayButton _confirm;

        /// <summary>[확인]을 눌렀을 때.</summary>
        public event Action Confirmed;

        /// <summary>
        /// 학창 시절 입원 안내: 회복량 글자를 보여 줘요 ("체력 +30"). 제목·부제·경고는 학교 글자 그대로예요.
        /// </summary>
        public void Bind(List<string> recovery)
        {
            Bind(new LeaveNoticeData
            {
                Title = SchoolTitle, Subtitle = SchoolSubtitle, Recovery = recovery, Warning = SchoolWarning,
            });
        }

        /// <summary>
        /// 제목·부제·회복량·경고를 보여 줘요 (직장 휴직 안내도 써요). 경고가 비어 있으면 경고 줄을 감춰요.
        /// </summary>
        public void Bind(LeaveNoticeData data)
        {
            _title.text = data.Title;
            _subtitle.text = data.Subtitle;
            for (int i = 0; i < _recovery.Length; i++)
            {
                bool has = i < data.Recovery.Count;
                _recovery[i].transform.parent.gameObject.SetActive(has);
                _recovery[i].text = has ? data.Recovery[i] : string.Empty;
            }

            _warning.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(data.Warning));
            _warning.text = data.Warning;
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform modal = ModalColumn(ui);
            Cross(ui, ui.Centered(modal, 0));
            _title = ui.Text(modal, SchoolTitle, TextStyle.Heading(26).Aligned(s_center));
            _subtitle = ui.Text(modal, SchoolSubtitle, TextStyle.Body(14, UiTheme.SubInk).Aligned(s_center));
            RectTransform row = ui.RowNode(modal, "회복량", 6);
            _recovery = new TextMeshProUGUI[3];
            for (int i = 0; i < _recovery.Length; i++)
            {
                ClayBox chip = ui.Box(row, "Recovery", BoxStyle.Flat(UiTheme.GoodSoft, 10));
                UiFactory.EqualWidth(chip);
                ui.Row(chip, 0, 6, 4).childAlignment = TextAnchor.MiddleCenter;
                _recovery[i] = ui.Text(chip.Rect, string.Empty, TextStyle.Strong(12, UiTheme.Good));
            }

            _warning = Warning(ui, modal, SchoolWarning);
            _confirm = ui.ActionButton(modal, "확인", ButtonKind.Primary, "check");
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _confirm.OnClick(() => Confirmed?.Invoke());
        }

        private static void Cross(UiFactory ui, Transform parent)
        {
            ClayBox tile = ui.Box(parent, "Icon 병원", new BoxStyle(UiTheme.GoodSoft, UiTheme.Ink, 20, 2, 0));
            UiFactory.Size(tile, 72f, 72f);
            Bar(ui, tile.Rect, new Vector2(14f, 40f));
            Bar(ui, tile.Rect, new Vector2(40f, 14f));
        }

        private static void Bar(UiFactory ui, RectTransform tile, Vector2 sizeDesign)
        {
            RectTransform bar = ui.Node(tile, "Bar");
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0.5f);
            bar.sizeDelta = sizeDesign * UiTheme.Unit;
            ui.Rounded(bar, UiTheme.Danger, 3f);
        }

        private static TextMeshProUGUI Warning(UiFactory ui, Transform parent, string message)
        {
            ClayBox box = ui.Box(parent, "Warning", BoxStyle.Flat(UiTheme.Hex(0xFFF2F2), 10));
            ui.Row(box, 0, 8, 10).childAlignment = TextAnchor.MiddleCenter;
            return ui.Text(box.Rect, message, TextStyle.Strong(12, UiTheme.DangerInk).Aligned(s_center));
        }
    }
}
