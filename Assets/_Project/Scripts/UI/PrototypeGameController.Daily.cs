using System;
using NthLife.Characters;
using NthLife.Core;
using NthLife.Life;

namespace NthLife.UI
{
    // 핸드폰의 오늘의 업무 지시예요: 일일 퀘스트·점심 룰렛·퇴근길 (결정 226~230·751). 하루 한 번은 DailyPlan이 세요.
    public sealed partial class PrototypeGameController
    {
        private const int LunchMenus = 4;

        private IRandom _dailyRandom; // 다른 뽑기의 차례가 바뀌지 않게 따로 써요

        private IRandom DailyRandom =>
            _dailyRandom = _dailyRandom ?? new SystemRandom(Environment.TickCount + 5);

        // 저장할 수 없으면 null이에요. 적지 못하면 하루에 여러 번 받을 수 있어서요.
        private DailyPlan Daily => _saves != null && _saves.CanWrite ? new DailyPlan(_saves.Data.account) : null;

        // 사건 말풍선이 뜨는 칸과 같아요: 여행·입원·육아 칸과 한 해 기간에는 점심도 퇴근길도 없어요.
        private bool AtJob => Employed != null && !Retired && _span == null
            && WorkFlow.EventsOpen(_loop.Kind, _loop.Place);

        private DailyPageData DailyPage()
        {
            DailyPlan plan = Daily;
            if (plan == null)
            {
                return null;
            }

            DateTime today = _clock.Today;
            bool lunch = plan.LunchLeft(today), commute = plan.CommuteLeft(today);
            return new DailyPageData
            {
                Stamped = plan.Stamped(today), Choice = plan.ChoiceDone(today), Work = plan.WorkDone(today),
                Paid = plan.QuestPaid(today), Employed = Employed != null && !Retired,
                LunchLeft = lunch, CommuteLeft = commute,
                Claim = plan.CanClaimQuest(today) ? OnQuestClaimed : (Action)null,
                Lunch = lunch && AtJob ? () => FromPhone(ShowLunch) : (Action)null,
                Commute = commute && AtJob ? () => FromPhone(ShowCommute) : (Action)null,
            };
        }

        // 핸드폰을 접고 카드를 띄워요. 다른 창이 떠 있으면 그대로예요.
        private void FromPhone(Action show)
        {
            if (!PopupOpen())
            {
                ClosePhone();
                show();
            }
        }

        private void OnQuestClaimed()
        {
            if (PopupOpen() || Daily?.ClaimQuest(_clock.Today) != true)
            {
                return;
            }

            SaveAccount();
            ClosePhone();
            ShowCard(DailyPresenter.Claimed(_saves.Data.account.rebirth_stones, () => Guarded(CloseWorkCard)));
        }

        private void ShowLunch() =>
            ShowOpened(DailyPresenter.Lunch(() => Guarded(OnLunchSpun), () => Guarded(CloseWorkCard)));

        private void OnLunchSpun()
        {
            if (!AtJob || Daily?.UseLunch(_clock.Today) != true)
            {
                CloseWorkCard();
                return;
            }

            var menu = (LunchMenu)DailyRandom.Next(LunchMenus);
            _work.EatLunch(menu);
            ShowDailyResult(DailyPresenter.LunchResult(menu, () => Guarded(CloseWorkCard)));
        }

        private void ShowCommute() => ShowOpened(DailyPresenter.Commute(_work, _session.Money,
            stop => Guarded(() => OnStopPicked(stop)), () => Guarded(CloseWorkCard)));

        // 들른 뒤에만 하루 몫을 써요. 상사 전화는 말풍선에서 꺼낸 강제 야근과 같아서, 꺼져도 켤 때 야근 카드가 떠요.
        private void OnStopPicked(CommuteStop stop)
        {
            DailyPlan plan = Daily;
            if (!AtJob || plan?.CommuteLeft(_clock.Today) != true || !_work.StopBy(stop))
            {
                CloseWorkCard();
                return;
            }

            plan.UseCommute(_clock.Today);
            CommuteEvent met = CommuteRules.EventOf(DailyRandom.NextDouble());
            _work.MeetOnCommute(met);
            bool call = met == CommuteEvent.BossCall;
            _claimedEvent = call ? (int)WorkEventKind.ForcedOvertime : -1;
            ShowDailyResult(DailyPresenter.CommuteResult(stop, met,
                call ? () => Guarded(() => ShowOvertimeCard(null)) : (Action)(() => Guarded(CloseWorkCard))));
        }

        private void ShowDailyResult(WorkCardData card)
        {
            RefreshHud();
            ShowCard(card);
            SaveLifeOrAccount();
        }

        private void MarkDailyChoice()
        {
            if (Daily?.DidChoice(_clock.Today) == true)
            {
                SaveAccount();
            }
        }

        // 회사·가게·학교 사건 하나를 끝낸 때예요 (학생과 가게 주인도 할 수 있게, 제안).
        private void MarkDailyWork()
        {
            if (Daily?.DidWork(_clock.Today) == true)
            {
                SaveAccount();
            }
        }
    }
}
