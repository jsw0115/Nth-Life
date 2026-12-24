using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 처음 시작할 때의 안내예요 (게시판 18·30, CB-04): 이름 고르기, 학교 확인, 처음 나오는 말 풀이, 인생 코인.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private const int StartNameChoices = 3;

        private IRandom _nameRandom; // 이름 후보는 따로 뽑아요 (세션의 무작위 순서가 바뀌지 않게)
        private string _pendingName = string.Empty; // 골랐지만 아직 태어나기 전인 이름이에요
        private int _rolledTier = -1; // 태어나기 전에 굴린 집안 형편이에요. 뒤로 가도 다시 안 뽑아요

        private string _pendingPartner = string.Empty; // 고른 연애 상대 성별이에요 (빈 글자면 나와 다른 성별, 결정 630)

        // 성별을 누르면 이름부터 골라요. 고르면 next, [돌아가기]는 back이에요.
        private void PickName(string gender, Action next, Action back)
        {
            _pendingName = string.Empty;
            _nameRandom = _nameRandom ?? new SystemRandom(Environment.TickCount + 2);
            ShowNames(gender, ChildNames.Pick(_nameRandom, StartNameChoices), next, back);
        }

        // 이름 카드예요. 연애 상대 성별은 여기서 함께 골라요 (게시판 69, 결정 630): 눌러서 바꾸고 이름 후보는 그대로예요.
        private void ShowNames(string gender, IReadOnlyList<string> names, Action next, Action back)
        {
            List<CardButton> buttons = names
                .Select(name => WorkEventPresenter.Button(name, () => Guarded(() => TakeName(name, next)))).ToList();
            buttons.Add(WorkEventPresenter.Button("다시 뽑기", () => Guarded(() => PickName(gender, next, back))));
            bool male = new Partner { Preference = _pendingPartner }.GenderFor(gender) == "male";
            buttons.Add(WorkEventPresenter.Button(male ? "연애 상대: 남자" : "연애 상대: 여자", () => Guarded(() =>
            {
                _pendingPartner = male ? "female" : "male";
                ShowNames(gender, names, next, back);
            })));
            ShowCard(new WorkCardData
            {
                Title = UiText.NameCardTitle, Message = "이번 인생에서 불릴 이름이에요", Buttons = buttons,
                Footer = "돌아가기", FooterTap = () => Guarded(back),
            });
        }

        private void TakeName(string name, Action next)
        {
            _pendingName = name;
            _workCard.Hide();
            next();
        }

        // 첫 인생의 [남자 아이]·[여자 아이]예요. 학교 고르기의 [돌아가기]는 이름 고르기로 와요.
        private void OnGenderChosen(string gender) => PickName(gender, () => StartLife(gender), _workCard.Hide);

        private void BackToName(string gender)
        {
            ShowOnly(_start);
            OnGenderChosen(gender);
        }

        private int RolledTier()
        {
            if (_rolledTier < 0)
            {
                _rolledTier = _random.Next(_rules.allowance_per_slot.Length);
            }

            return _rolledTier;
        }

        // 태어났어요: 고른 이름을 넣고, 다음 인생의 형편은 새로 굴려요. 이어받은 자녀는 자녀의 이름 그대로예요.
        private void TakePickedName()
        {
            if (_pendingName.Length > 0)
            {
                _name = _pendingName;
            }

            _pendingName = string.Empty;
            _partner.Preference = _pendingPartner;
            _pendingPartner = string.Empty;
            _rolledTier = -1;
        }

        // 학교를 누르면 한 번 더 물어요. [이 학교로]를 눌러야 인생이 시작돼요.
        private void ConfirmSchool(SchoolCardData school, Action pick)
        {
            ShowCard(new WorkCardData
            {
                Title = $"{school.Name}에 갈까요?", Message = $"{school.Condition}\n{school.Bonus}",
                Buttons = new List<CardButton> { WorkEventPresenter.Button("이 학교로 갈게요", pick) },
                Footer = "다시 고를게요", FooterTap = () => Guarded(_workCard.Hide),
            });
        }

        private const int StudentWords = 0b00011; // 올해 선택·성향. 직장인에게는 본 것으로 쳐요 (옛 세이브에 쏟아지지 않게)
        private const int WordCount = 5; // NewWord의 말 수
        private const int AllWords = (1 << WordCount) - 1;

        // 말 풀이를 띄워도 되는지: 도착한 칸이고 말풍선도 팝업도 없는 마을의 오전이에요. 걷는 중에 띄우면 도착할 때, 오후에
        // 띄우면 퇴근과 밤에 다 읽기 전에 지워져요 (게시판 18).
        private bool TownQuiet => _loop.Slot != null && _loop.Arrived && _grade.gameObject.activeSelf && !PopupOpen()
            && !_grade.Map.Sleeping && _grade.Map.BubbleText.Length == 0 && ClockNow < TimeOfDay.NoonMinutes;

        // 처음 나오는 말은 그때 한 번 말풍선으로 풀어 줘요 (게시판 18). 하던 말이 있거나 마을이 가려지면 다음에요.
        private void ExplainNewWord()
        {
            AccountData account = _saves?.Data?.account;
            int seen = (account?.seen_words ?? AllWords) | (_work != null ? StudentWords : 0);
            if (seen == AllWords || !TownQuiet)
            {
                return;
            }

            for (int i = 0; i < WordCount; i++)
            {
                (bool met, string text) = NewWord(i, account);
                if (met && (seen & (1 << i)) == 0)
                {
                    account.seen_words |= 1 << i;
                    _grade.Map.Bubble(text);
                    return;
                }
            }
        }

        // 처음 나오는 말과 나온 때예요. 차례가 저장 비트라서 뒤에만 더해요. 매 프레임 봐서 배열을 만들지 않아요.
        private (bool met, string text) NewWord(int bit, AccountData account) => bit switch
        {
            0 => (_session.SlotsDone > 0, UiText.ChoiceWord),
            1 => (_session.Tendency.Score != 0, UiText.TendencyWord),
            2 => (_closet.Coins > 0, UiText.CoinWord),
            3 => (account.rebirth_stones > 0, UiText.StoneWord),
            _ => (_work?.PayCount >= 1 || (_shop != null && _shop.HadPayday), UiText.MoneyEntryWord),
        };

        // 판에 한 번인 때의 코인을 주고, 받았으면 저장해요.
        private void PayMoment(CoinMoment moment, string why)
        {
            int coins = _coins.ForMoment(moment);
            PayCoins(coins, why);
            if (coins > 0)
            {
                SaveLifeOrAccount();
            }
        }

        // 졸업·취업·승진·결혼 코인이에요 (게시판 30). 받은 기록은 판에, 코인은 계정에 남아서 부르는 쪽이 함께 저장해요.
        private void PayCoins(int coins, string why)
        {
            if (coins == 0)
            {
                return;
            }

            _closet.Earn(coins);
            _grade.SetCoins(_closet.Coins);
            _achievementNews.Add($"{why} · 코인 +{coins}"); // 업적 소식처럼 마을이 보일 때 떠요
        }
    }
}
