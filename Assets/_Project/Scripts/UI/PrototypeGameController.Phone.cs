using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    // 핸드폰이에요 (게시판 3-5). 보는 동안 시간은 흐르고 고를 때만 멈춰요 (결정 586). 규칙은 Phone에 있어요.
    public sealed partial class PrototypeGameController
    {
        private const float TapGameSeconds = 10f;
        private const float TapRestSeconds = 1f; // 끝난 바로 뒤의 누름이 새 판을 시작하지 않게 해요

        private IRandom _phoneRandom; // 모의 투자 씨앗은 다른 뽑기와 따로 써요
        private Phone _phone;
        private PhoneView _phoneView; // 처음 쓸 때 만들어요 (씬에 저장하지 않아요)
        private PhoneApp _phoneApp;
        private float _tapStartedAt = -1f;
        private int _taps;
        private float _tapEndedAt = -TapRestSeconds;
        private readonly HashSet<PhotoKind> _pastPhotos = new HashSet<PhotoKind>(); // 켜기 전에 이미 지난 일

        private void NewPhone()
        {
            _phoneRandom = _phoneRandom ?? new SystemRandom(Environment.TickCount + 4);
            _phone = new Phone(_phoneRandom);
            _tapStartedAt = -1f;
            _taps = 0;
            _pastPhotos.Clear();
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
            PhoneMessage last = _phone.Messages.LastOrDefault();
            int month = _phone.Months;
            _phone.PassDay(CurrentPhoneStage, partner, family != null && family.Children.Count > 0, Studying);
            RecordPhotos();
            RedrawPhone(_phone.Messages.LastOrDefault() != last, _phone.Months != month);
        }

        // 보고 있는 화면의 값이 바뀐 날에만 다시 그려요. 옛 가격으로 사고팔지 않게 해요.
        private void RedrawPhone(bool newMessage, bool newPrice)
        {
            bool stale = newMessage && _phoneApp == PhoneApp.Messenger || newPrice && _phoneApp == PhoneApp.Stock;
            if (stale && _phoneView != null && _phoneView.IsOpen)
            {
                DrawPhone(_phoneApp);
            }
        }

        private PhoneStage CurrentPhoneStage => _session.TownStage == "dropout" ? PhoneStage.Free // 학교 사람이 없어요
            : Studying ? (_session.Stage == "high" ? PhoneStage.High : PhoneStage.University)
            : Employed != null && !Retired ? PhoneStage.Working : PhoneStage.Free; // 가게 주인은 상사·동기가 없어요

        // 새로 생긴 일만 처음 한 번씩 남겨요. 하루가 지날 때와 저장하기 전에 불러요. 축제는 카드를 고를 때 남겨요.
        private void RecordPhotos()
        {
            foreach (PhotoKind kind in PhotoFacts())
            {
                if (!_pastPhotos.Contains(kind))
                {
                    _phone?.AddPhoto(kind, _session.Age);
                }
            }
        }

        // 이어 하는 판에서 이미 지난 일은 그때 나이를 몰라서 지금 나이로 남기지 않아요.
        private void SkipPastPhotos() => _pastPhotos.UnionWith(PhotoFacts());

        private List<PhotoKind> PhotoFacts()
        {
            FamilyLedger family = _finance?.Family;
            var facts = new List<PhotoKind>();
            Fact(facts, _session.EnrolledSchoolId != null, PhotoKind.Entrance);
            Fact(facts, !_session.DroppedOut && _session.SlotsDone >= _session.HighSchoolSlots, PhotoKind.Graduation);
            Fact(facts, Employed != null || AtShop, PhotoKind.FirstWork); // 가게를 연 사람도 남겨요 (93차 결정 685)
            Fact(facts, family?.Relation == Relation.Married, PhotoKind.Wedding);
            Fact(facts, family != null && family.Children.Count > 0, PhotoKind.Baby);
            Fact(facts, _work != null && _work.Level > 1, PhotoKind.Promotion);
            return facts;
        }

        private static void Fact(List<PhotoKind> facts, bool happened, PhotoKind kind)
        {
            if (happened)
            {
                facts.Add(kind);
            }
        }

        // 마을이 보이면 시간이 멈춘 노후에도 버튼이 있어요. 큰 카드가 뜨면 접어요 (게시판 3-5).
        private void UpdatePhone()
        {
            if (_loop == null)
            {
                return;
            }

            if (!_grade.gameObject.activeSelf)
            {
                ClosePhone(); // 결산·결과처럼 마을이 가려지면 접어요 (게시판 3-5)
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

        private bool PhoneOpen => _phoneView != null && _phoneView.IsOpen;

        // 고르는 순간(답장, 10초 누르기)이에요. 사고팔기는 확인 카드가 멈춰요.
        private bool PhoneChoosing => PhoneOpen && (_phoneApp == PhoneApp.Game && _tapStartedAt >= 0f
            || _phoneApp == PhoneApp.Messenger && PhonePresenter.Waiting(_phone) != null);

        private void ClosePhone()
        {
            if (_phoneView != null)
            {
                _phoneView.Close();
            }
        }

        private void ShowPhone(PhoneApp app)
        {
            if (app == PhoneApp.Today)
            {
                StampAttendance(); // 켜 둔 채 날이 바뀌었으면 여기서 찍어요
            }

            DrawPhone(app);
            if (app == PhoneApp.Messenger)
            {
                SaveLifeIfAllowed(); // 읽음을 남겨요
            }
        }

        // 저장은 하지 않아요. 날이 지나며 다시 그릴 때 저장하면, 칸의 마지막 날 값이 남아 다음에 판을 못 읽어요.
        private void DrawPhone(PhoneApp app)
        {
            ShowPhoneButton();
            _phoneApp = app;
            if (app == PhoneApp.Messenger)
            {
                _phone.MarkRead();
                _phoneView.SetBadge(0);
            }

            _phoneView.Show(PhonePageOf(app));
        }

        // 취업을 시작하면 학생이 아니에요. 진로를 고르기 전에는 Stage가 아직 학교예요.
        private bool Studying => (_session.Stage == "high" || _session.Stage == "university") && !JobStarted;

        private PhonePage PhonePageOf(PhoneApp app)
        {
            bool student = Studying;
            switch (app)
            {
                case PhoneApp.Messenger: return PhonePresenter.Messenger(_phone, OnPhoneReply);
                case PhoneApp.Bank:
                    return PhonePresenter.Bank(_phone, _session.Money, student, MoneyFromPhone(MoneyTab.Saving));
                case PhoneApp.Stock:
                    return PhonePresenter.Stock(_phone, student, i => ConfirmMockTrade(i, true),
                        i => ConfirmMockTrade(i, false), MoneyFromPhone(MoneyTab.Stock));
                case PhoneApp.Game: return PhonePresenter.Game(_phone, _taps, _tapStartedAt >= 0f, student, OnPhoneTap);
                case PhoneApp.Album: return PhonePresenter.Album(_phone);
                case PhoneApp.Todo: return PhonePresenter.Todo(_schoolEvents.Missed, OnPhoneTodo, WorkTodo());
                case PhoneApp.Today: return DailyPresenter.Page(DailyPage());
                default: return HomePage();
            }
        }

        private PhonePage HomePage() =>
            PhonePresenter.Home(_phone.Unread, _schoolEvents.Missed.Count + WorkTodo().Count,
                DailyPresenter.Count(DailyPage()), ShowPhone);

        private void OnPhoneReply(PhoneMessage message, int option)
        {
            _phone.Reply(message, option);
            SaveLifeIfAllowed();
            ShowPhone(PhoneApp.Messenger);
        }

        private void ConfirmMockTrade(int stock, bool buy)
        {
            string name = _phone.Market.Stocks[stock].Name;
            ShowConfirm("모의 투자", buy ? $"{name} 주식을 살까요?" : $"{name} 주식을 모두 팔까요?", buy ? "사기" : "팔기",
                () => OnMockTrade(buy ? _phone.Buy(stock) : _phone.Sell(stock)), () => ShowPhone(PhoneApp.Stock));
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

        private List<string> WorkTodo() => (ShopRunning ? _shop.Inbox : Employed?.Inbox)?.Items
            .Select(item => UiText.WorkEventLabel(item.Kind)).ToList() ?? new List<string>();

        private void OnPhoneTodo(SchoolEvent missed)
        {
            if (PopupOpen())
            {
                return;
            }

            ClosePhone();
            ShowCard(SchoolEventPresenter.Card(
                missed, option => Guarded(() => OnSchoolEventPicked(missed, option)), _grade.Map.Look));
        }

        // 첫 번째 누름이 10초를 시작해요. 누를 때마다 화면을 다시 만들면 누르던 버튼이 사라져서 글만 바꿔요.
        private void OnPhoneTap()
        {
            float now = Time.unscaledTime;
            if (_tapStartedAt < 0f)
            {
                if (now - _tapEndedAt < TapRestSeconds)
                {
                    return;
                }

                _tapStartedAt = now;
                _taps = 1;
            }
            else if (now - _tapStartedAt < TapGameSeconds)
            {
                _taps++;
            }
            else
            {
                FinishTaps();
                return;
            }

            RefreshTaps();
        }

        private void FinishTaps()
        {
            _tapStartedAt = -1f;
            _tapEndedAt = Time.unscaledTime;
            _phone.RecordTaps(_taps);
            SaveLifeIfAllowed();
            RefreshTaps();
        }

        private void RefreshTaps()
        {
            if (_phoneView != null && _phoneView.IsOpen && _phoneApp == PhoneApp.Game)
            {
                _phoneView.SetLines(PhonePageOf(PhoneApp.Game).Lines);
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
