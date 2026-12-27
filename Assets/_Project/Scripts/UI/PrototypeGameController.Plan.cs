using System.Collections.Generic;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>장소를 누르면 장면 아래에 뜨는 "다음에 할 일" 버튼 줄이에요 (게시판 1).</summary>
    public sealed partial class PrototypeGameController
    {
        private PlacePlanBar _planBar; // 처음 쓸 때 만들어요 (씬에 저장하지 않아요)
        private int _planSlot; // 보기를 보여 준 칸. 칸이 바뀌면 감춰요

        private void ShowPlanBar(Place place)
        {
            List<ChoiceData> options = _touring ? null : _loop.PlanOptions(place);
            if (options == null || options.Count == 0)
            {
                HidePlanBar();
                return;
            }

            if (_planBar == null)
            {
                _planBar = PlacePlanBar.Create(new UiFactory(_assets), _grade.Map.Frame);
            }

            _planSlot = _session.SlotsDone;
            _planBar.Show(options.ConvertAll(
                choice => new CardButton { Label = choice.title, Click = () => OnPlanPicked(choice) }));
            if (_phoneView != null)
            {
                _phoneView.transform.SetAsLastSibling(); // 할 일 줄이 핸드폰 화면을 덮지 않아요
            }
        }

        private void OnPlanPicked(ChoiceData choice)
        {
            HidePlanBar();
            _loop.Reserve(choice);
            MarkDailyChoice();
            _grade.Map.Bubble($"다음엔 {choice.title}!");
            ShowStatus();
            SaveLifeIfAllowed();
        }

        private void HidePlanBar()
        {
            if (_planBar != null)
            {
                _planBar.Hide();
            }
        }

        private void HideStalePlanBar()
        {
            if (_planBar != null && _planSlot != _session.SlotsDone)
            {
                _planBar.Hide();
            }
        }
    }
}
