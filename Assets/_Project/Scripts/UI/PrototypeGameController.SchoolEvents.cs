using System;
using NthLife.Core;
using NthLife.Life;

namespace NthLife.UI
{
    // 학교 사건이에요 (게시판 2·3-1). 규칙은 SchoolEvents에 있어요.
    public sealed partial class PrototypeGameController
    {
        private IRandom _schoolRandom; // 학교 사건의 뽑기는 학교 진행과 따로 써요
        private SchoolEvents _schoolEvents;
        private bool _schoolEventsOff; // 시험에서만 켜요 (다른 흐름 시험에 사건이 끼지 않게)
        private bool _festivalShown; // 축제 카드 뒤에 축제 장면을 보여 주는 중

        private void NewSchoolEvents()
        {
            _schoolRandom = _schoolRandom ?? new SystemRandom(Environment.TickCount + 2);
            _schoolEvents = new SchoolEvents(_schoolRandom);
            NewPhone();
        }

        // 마을에 띄울 사건. 걷는 구경·기간·잠·위험 멈춤·입원·육아 때는 띄우지 않아요.
        private SchoolEvent ShownSchoolEvent()
        {
            if (_loop == null || _loop.Slot == null || _span != null || _loop.Asleep || _loop.Paused
                || (_loop.Kind != SlotKind.Place && _loop.Kind != SlotKind.Choice))
            {
                return null;
            }

            return _schoolEvents.Shown(_loop.DayIndex);
        }

        private void CloseFestivalIfDone()
        {
            if (_festivalShown && !_workCard.gameObject.activeSelf)
            {
                CloseFestival();
            }
        }

        private bool ShowSchoolEventBubble()
        {
            SchoolEvent shown = ShownSchoolEvent();
            if (shown == null)
            {
                return false;
            }

            _grade.Map.SetTapBubble(SchoolEventPresenter.BubbleLabel(shown.Kind));
            return true;
        }

        // 사건 말풍선을 눌렀으면 카드를 열고 true예요. 고르기 전에는 사건이 남아 있어 껐다 켜도 다시 떠요.
        private bool OpenSchoolCard()
        {
            SchoolEvent shown = ShownSchoolEvent();
            if (shown == null || _touring || PopupOpen())
            {
                return false;
            }

            _grade.Map.SetTapBubble(null);
            if (shown.Kind == SchoolEventKind.Festival)
            {
                _festivalShown = true;
                _grade.Map.SetAway("festival");
            }

            ShowCard(SchoolEventPresenter.Card(
                shown, option => Guarded(() => OnSchoolEventPicked(shown, option)), _grade.Map.Look));
            return true;
        }

        private void OnSchoolEventPicked(SchoolEvent e, int option)
        {
            string reward = SchoolEventPresenter.RewardText(SchoolEvents.RewardOf(e, option));
            _workCard.Hide();
            CloseFestival();
            if (!_schoolEvents.Choose(e, option, _session))
            {
                return;
            }

            RememberSchoolEvent(e);
            _grade.Map.Float(reward);
            _dayPassed = true; // 게이지를 바로 새로 보여 줘요
            SaveLifeIfAllowed();
            if (e.Kind == SchoolEventKind.Exam)
            {
                ShowCard(SchoolEventPresenter.ReportCard(_session.Gauges, reward, () => Guarded(_workCard.Hide)));
            }
        }

        // 해낸 사건은 오늘의 업무 처리로 치고, 축제는 사진도 남겨요.
        private void RememberSchoolEvent(SchoolEvent e)
        {
            MarkDailyWork();
            if (e.Kind == SchoolEventKind.Festival)
            {
                _phone.AddPhoto(PhotoKind.Festival, _session.Age);
            }
        }

        private void CloseFestival()
        {
            if (_festivalShown)
            {
                _festivalShown = false;
                _grade.Map.SetAway(null);
                ShowPlaceAgain();
            }
        }

        // 마을의 날이 지날 때마다(꺼 둔 진행도 같이) 사건을 정하고 넘겨요.
        private void OnSchoolDay(int passed)
        {
            if (!_schoolEventsOff)
            {
                // 잠든 밤에는 말풍선을 숨기니까 그날도 가려진 날이에요.
                bool night = GameCalendar.IsNight(GameCalendar.DayOfYear(_session.SlotInYear, passed));
                _schoolEvents.PassDay(passed, _session, _loop.Kind, night || _loop.Bubble != null);
            }
        }
    }
}
