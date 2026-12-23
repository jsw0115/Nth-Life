using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    // 핸드폰이에요 (게시판 3-5). 보는 동안 시간은 흘러요 (결정 586). 규칙은 Phone에 있어요.
    public sealed partial class PrototypeGameController
    {
        private const float TapGameSeconds = 10f;

        private IRandom _phoneRandom; // 모의 투자 씨앗은 다른 뽑기와 따로 써요
        private Phone _phone;
        private PhoneView _phoneView; // 처음 쓸 때 만들어요 (씬에 저장하지 않아요)
        private PhoneApp _phoneApp;
        private float _tapStartedAt = -1f;
        private int _taps;

        private void NewPhone()
        {
            _phoneRandom = _phoneRandom ?? new SystemRandom(Environment.TickCount + 4);
            _phone = new Phone(_phoneRandom);
            _tapStartedAt = -1f;
            _taps = 0;
            if (_phoneView != null)
            {
                _phoneView.Close();
            }
        }

        private void OnPhoneDay(int passed)
        {
            FamilyLedger family = _finance?.Family;
            bool partner = (_university != null && _university.Dating)
                || family?.Relation == Relation.Dating || family?.Relation == Relation.Married;
            _phone.PassDay(Studying, partner, family != null && family.Children.Count > 0);
            RecordPhotos();
        }

        // 지금 상태를 보고 처음 한 번씩 남겨요. 축제는 카드를 고를 때 남겨요.
        private void RecordPhotos()
        {
            FamilyLedger family = _finance?.Family;
            Photo(_session.EnrolledSchoolId != null, PhotoKind.Entrance);
            Photo(_session.SlotsDone >= _session.HighSchoolSlots, PhotoKind.Graduation);
            Photo(Employed != null, PhotoKind.FirstWork);
            Photo(family?.Relation == Relation.Married, PhotoKind.Wedding);
            Photo(family != null && family.Children.Count > 0, PhotoKind.Baby);
            Photo(_work != null && _work.Level > 1, PhotoKind.Promotion);
        }

        private void Photo(bool happened, PhotoKind kind)
        {
            if (happened)
            {
                _phone.AddPhoto(kind, _session.Age);
            }
        }

        // 마을이 보이면 시간이 멈춘 노후에도 버튼이 있어요. 큰 카드가 뜨면 접어요 (게시판 3-5).
        private void UpdatePhone()
        {
            if (_loop == null || !_grade.gameObject.activeSelf)
            {
                return;
            }

            ShowPhoneButton();
            FinishTapsWhenTimeIsUp();
            if (PopupOpen())
            {
                ClosePhone();
            }
        }

        // 버튼은 마을에서만 보여요. 처음 쓸 때 장면 틀에 만들어요.
        private void ShowPhoneButton()
        {
            if (_phoneView == null)
            {
                _phoneView = PhoneView.Create(new UiFactory(_assets), _grade.Map.Frame);
                _phoneView.Opened += () => ShowPhone(PhoneApp.Home);
                _phoneView.BackPressed += () => ShowPhone(PhoneApp.Home);
            }

            _phoneView.gameObject.SetActive(!_touring);
            _phoneView.SetBadge(_phone.Unread);
        }

        private void ClosePhone()
        {
            if (_phoneView != null)
            {
                _phoneView.Close();
            }
        }

        private void ShowPhone(PhoneApp app)
        {
            ShowPhoneButton();
            _phoneApp = app;
            if (app == PhoneApp.Messenger)
            {
                _phone.MarkRead();
                SaveLifeIfAllowed();
                _phoneView.SetBadge(0);
            }

            _phoneView.Show(PhonePageOf(app));
        }

        private bool Studying => _session.TownStage == "high" || _session.TownStage == "university";

        private PhonePage PhonePageOf(PhoneApp app)
        {
            bool student = Studying;
            switch (app)
            {
                case PhoneApp.Messenger: return PhonePresenter.Messenger(_phone, OnPhoneReply);
                case PhoneApp.Bank:
                    return PhonePresenter.Bank(_phone, _session.Money, student, MoneyFromPhone(MoneyTab.Saving));
                case PhoneApp.Stock:
                    return PhonePresenter.Stock(_phone, student, i => OnMockTrade(_phone.Buy(i)),
                        i => OnMockTrade(_phone.Sell(i)), MoneyFromPhone(MoneyTab.Stock));
                case PhoneApp.Game: return PhonePresenter.Game(_phone, _taps, _tapStartedAt >= 0f, student, OnPhoneTap);
                case PhoneApp.Album: return PhonePresenter.Album(_phone);
                case PhoneApp.Todo: return PhonePresenter.Todo(_schoolEvents.Missed, OnPhoneTodo, WorkTodo());
                default: return HomePage();
            }
        }

        private PhonePage HomePage() =>
            PhonePresenter.Home(_phone.Unread, _schoolEvents.Missed.Count + WorkTodo().Count, ShowPhone);

        private void OnPhoneReply(PhoneMessage message, int option)
        {
            _phone.Reply(message, option);
            SaveLifeIfAllowed();
            ShowPhone(PhoneApp.Messenger);
        }

        private void OnMockTrade(bool traded)
        {
            if (traded)
            {
                SaveLifeIfAllowed();
            }

            ShowPhone(PhoneApp.Stock);
        }

        // 어른의 은행·주식은 지금의 [돈] 메뉴예요. 돈 세션이 없으면(취준 전 등) 버튼이 없어요.
        private Action MoneyFromPhone(MoneyTab tab) => _finance == null || !MoneyOpen ? (Action)null : () =>
        {
            ClosePhone();
            OpenMoneyMenu(tab);
        };

        private List<string> WorkTodo() => Employed == null ? new List<string>()
            : _work.Inbox.Items.Select(item => UiText.WorkEventLabel(item.Kind)).ToList();

        private void OnPhoneTodo(SchoolEvent missed)
        {
            if (PopupOpen())
            {
                return;
            }

            ClosePhone();
            ShowCard(SchoolEventPresenter.Card(missed, option => Guarded(() => OnSchoolEventPicked(missed, option))));
        }

        // 첫 번째 누름이 10초를 시작해요. 시간이 지난 뒤의 누름은 결과를 남기고 끝내요.
        private void OnPhoneTap()
        {
            if (_tapStartedAt < 0f)
            {
                _tapStartedAt = Time.unscaledTime;
                _taps = 1;
            }
            else if (Time.unscaledTime - _tapStartedAt < TapGameSeconds)
            {
                _taps++;
            }
            else
            {
                FinishTaps();
                return;
            }

            ShowPhone(PhoneApp.Game);
        }

        private void FinishTaps()
        {
            _tapStartedAt = -1f;
            _phone.RecordTaps(_taps);
            SaveLifeIfAllowed();
            if (_phoneView != null && _phoneView.IsOpen && _phoneApp == PhoneApp.Game)
            {
                ShowPhone(PhoneApp.Game);
            }
        }

        private void FinishTapsWhenTimeIsUp()
        {
            if (_tapStartedAt >= 0f && Time.unscaledTime - _tapStartedAt >= TapGameSeconds)
            {
                FinishTaps();
            }
        }
    }
}
