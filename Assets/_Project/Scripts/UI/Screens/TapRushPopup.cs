using System;
using NthLife.Life;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 마감 야근의 탭 연타 팝업이에요: 큰 서류 버튼을 10초 안에 20번 눌러요
    /// (구현계획_직장말풍선 Task 4, 결정 341·351). 시간은 <see cref="Time.unscaledDeltaTime"/>으로 흘리고, 한 프레임에
    /// <see cref="TownLoop.MaxStep"/>까지만 흘려요.
    /// </summary>
    public sealed class TapRushPopup : PopupView
    {
        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private TextMeshProUGUI _count;
        [SerializeField] private TextMeshProUGUI _time;
        [SerializeField] private ClayButton _paper;

        private TapRush _rush;

        /// <summary>끝났을 때 (성공이면 true). 목표를 채우거나 시간이 다 되면 한 번만 와요.</summary>
        public event Action<bool> Finished;

        /// <summary>새 연타를 시작하고 보여 줘요.</summary>
        public void Begin(string paper = "서류 쓰기!")
        {
            _paper.SetLabel(paper);
            _rush = new TapRush();
            Refresh();
            Show();
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform modal = ModalColumn(ui);
            string title = UiText.WorkEventLabel(WorkEventKind.DeadlineOvertime);
            ui.Text(modal, title, TextStyle.Heading(26).Aligned(s_center));
            _count = ui.Text(modal, string.Empty, TextStyle.Heading(34).Aligned(s_center));
            _time = ui.Text(modal, string.Empty, TextStyle.Body(14, UiTheme.SubInk).Aligned(s_center));
            _paper = ui.ActionButton(modal, "서류 쓰기!", ButtonKind.Primary);
            UiFactory.Size(_paper, -1f, 120f);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _paper.OnClick(OnPaper);
        }

        private void Update()
        {
            if (_rush == null)
            {
                return;
            }

            _rush.Tick(Mathf.Min(Time.unscaledDeltaTime, TownLoop.MaxStep)); // 멈칫한 프레임에 실패하지 않게
            Refresh();
            Complete();
        }

        private void OnPaper()
        {
            if (_rush == null)
            {
                return;
            }

            _rush.Tap();
            Refresh();
            Complete();
        }

        private void Complete()
        {
            if (_rush == null || !_rush.Done)
            {
                return;
            }

            bool success = _rush.Succeeded;
            _rush = null;
            Finished?.Invoke(success);
        }

        private void Refresh()
        {
            _count.text = $"{_rush.Taps} / {WorkRules.RushGoal}";
            _time.text = $"{Mathf.CeilToInt(_rush.Left)}초 남았어요";
        }
    }
}
