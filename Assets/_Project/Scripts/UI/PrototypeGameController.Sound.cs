using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 게임에 소리와 진동을 이어요 (게시판 7). 창 닫힘·새 말풍선·시간 멈춤은 프레임 끝에 앞 프레임과 견주어 알아채요.
    /// 그래서 창을 여닫는 코드마다 소리를 부르지 않아도 돼요. 나머지는 일이 일어난 곳이 <see cref="SoundPlayer"/>를 불러요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private SoundPlayer _sound;
        private bool _heardPopup; // 앞 프레임에 창이 떠 있었는지
        private bool _heardStop; // 앞 프레임에 위험해서 시간이 멈춰 있었는지
        private long _heardMoney; // 앞 프레임의 돈
        private object _heardBubble; // 마지막으로 소리 낸 말풍선 (창에 가렸다 다시 보여도 또 소리 내지 않아요)

        private void OpenSound() => _sound = SoundPlayer.Create(
            gameObject, _assets, () => _saves.Data.account.settings, () => _offlineRunning);

        private void LateUpdate()
        {
            if (_sound == null)
            {
                return;
            }

            HearPopup();
            if (TimeRuns())
            {
                HearBubble();
                HearStop();
            }

            _sound.Flush();
        }

        // 날마다 쪼개 쌓는 돈(학원비·부업·취준 비용)을 뺀 값이에요. 그 몫은 날이 흘러도 조용해요 (게시판 7).
        private long HeardMoneyNow => _session.Money - _session.AccruedMoney;

        // 창이 떠 있던 동안 바뀐 돈은 창에서 누른 일(사고팔기·갚기·결혼 등)이거나 [돈] 메뉴 밑에서 들어온 월급이에요.
        private void HearPopup()
        {
            bool open = PopupOpen();
            long money = HeardMoneyNow;
            if (_heardPopup && !open)
            {
                SoundPlayer.Play(SfxId.Close);
            }

            if (_heardPopup && LifeStarted && money != _heardMoney)
            {
                SoundPlayer.Play(money > _heardMoney ? SfxId.MoneyIn : SfxId.MoneyOut);
            }

            _heardPopup = open;
            _heardMoney = money;
        }

        // 직장 사건은 새로 뜰 때 진동도 한 번이에요. 능력치 말풍선은 자주 떠서 소리만 나요.
        private void HearBubble()
        {
            WorkEvent work = ShownWorkEvent();
            object bubble = work ?? (_span == null ? (object)_loop.Bubble : null);
            if (bubble == null || ReferenceEquals(bubble, _heardBubble))
            {
                return;
            }

            _heardBubble = bubble;
            SoundPlayer.Play(SfxId.Bubble);
            if (work != null)
            {
                SoundPlayer.Buzz();
            }
        }

        // 위험한데 일하러 나가 "너무 힘들어..."로 멈춘 때예요. 도착해야 멈춘 것이 보여요.
        private void HearStop()
        {
            bool stopped = _loop.Paused && _loop.Arrived;
            if (stopped && !_heardStop)
            {
                SoundPlayer.Play(SfxId.TimeStop);
            }

            _heardStop = stopped;
        }

        // 답한 바로 뒤의 맞음·틀림 소리예요. 정답을 보여 주지 않는 성향 문항은 회사 성향이 드러나지 않게 조용해요 (결정 134).
        private static void HearAnswer(InterviewSession run, int rightBefore)
        {
            if (run.Revealed)
            {
                SoundPlayer.Play(run.CorrectCount > rightBefore ? SfxId.Right : SfxId.Wrong);
            }
        }

        // 대학 합격·취업 합격·승진이면 소리와 진동이에요. 떨어졌으면 아무것도 없어요.
        private static void HearSuccess(bool passed)
        {
            if (passed)
            {
                SoundPlayer.Play(SfxId.Success);
                SoundPlayer.Buzz();
            }
        }

        // 결산 카드의 "승진!" 줄이 처음 보일 때예요. 상환 비율을 바꿔 다시 그릴 때는 조용해요.
        private void HearPromotion()
        {
            if (!_yearEnd.gameObject.activeSelf)
            {
                HearSuccess(_work.Preview().Promotion == PromotionOutcome.Promoted);
            }
        }
    }
}
