using System;
using System.Collections.Generic;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>가게 저장과 되살리기예요 (life.shop_*). 상태 0(문을 안 염)은 가게가 없는 판이에요.</summary>
    public sealed partial class ShopSession
    {
        // 자리 운은 10억분의 1 정수로 담아요. 정수라 값이 없는 예전 저장은 0이에요.
        private const double PlaceScale = 1_000_000_000d;

        // 저장 검사의 느슨한 상한이에요. 초안 수치를 줄여도 저장한 판이 버려지지 않아요 (남은 대출 달은 HomeLoan이 봐요).
        private const int MaxSavedLossStreak = 1200;

        /// <summary>지금 가게를 판에 담아요.</summary>
        public void ToSave(LifeData life)
        {
            if (State == ShopState.NotOpened)
            {
                return;
            }

            life.shop_state = (int)State;
            BooksToSave(life);
            life.shop_loan_balance = Startup.Balance;
            life.shop_loan_months = Startup.MonthsLeft;
            life.shop_debt = Debt;
            life.shop_start_slot = _startSlot;
            life.shop_months = _months;
            life.shop_repay = RepayPercent == WorkRules.DefaultRepayPercent ? 0 : RepayPercent; // 0은 기본(10%)
            InboxToSave(life);
        }

        private void BooksToSave(LifeData life)
        {
            life.shop_kind = (int)Books.Kind;
            life.shop_spot = (int)Books.Spot;
            life.shop_place_ppb = (int)Math.Round(Books.PlaceLuck * PlaceScale);
            life.shop_stage = Books.Stage;
            life.shop_regulars = Books.Regulars;
            life.shop_year_profit = Books.YearProfit;
            life.shop_slump = Books.Slump;
            life.shop_loss_streak = Books.LossStreak;
            life.shop_loss_card = Books.LossCard;
            life.shop_years = new List<long>(Books.Years);
        }

        /// <summary>
        /// 막 만든 세션에 저장한 가게를 되살려요. 학교 세션이 먼저 되살아 있어야 해요. 값이 맞지 않으면 ArgumentException이에요.
        /// </summary>
        public void Restore(LifeData life)
        {
            Require(State == ShopState.NotOpened, "문을 연 가게에는 되살릴 수 없어요.");
            if (!IsValid(life))
            {
                throw new ArgumentException("가게 세이브의 값이 맞지 않아요.", nameof(life));
            }

            var kind = (ShopKind)life.shop_kind;
            var state = (ShopState)life.shop_state;
            var books = new ShopBooks(kind, life.shop_place_ppb / PlaceScale, (ShopSpot)life.shop_spot)
            {
                Stage = life.shop_stage, Regulars = life.shop_regulars, YearProfit = life.shop_year_profit,
            };
            books.Restore(life.shop_slump, life.shop_loss_streak, life.shop_loss_card, state != ShopState.Open,
                life.shop_years);
            Startup = HomeLoan.Restore(life.shop_loan_balance, ShopRules.LoanRate, life.shop_loan_months,
                ShopRules.Installment(ShopRules.Loan(kind)), false);
            Books = books;
            State = state;
            Debt = life.shop_debt;
            _startSlot = life.shop_start_slot;
            _months = life.shop_months;
            RepayPercent = life.shop_repay == 0 ? WorkRules.DefaultRepayPercent : life.shop_repay;
            RestoreInbox(life);
            if (IsRunning || state == ShopState.Retired)
            {
                Attach();
            }
        }

        private bool IsValid(LifeData life)
        {
            bool shape = life.shop_state > (int)ShopState.NotOpened && life.shop_state <= (int)ShopState.Retired
                && Enum.IsDefined(typeof(ShopKind), life.shop_kind) && life.shop_years != null
                && Enum.IsDefined(typeof(ShopSpot), life.shop_spot)
                && life.shop_place_ppb > 0 && life.shop_stage >= 0 && life.shop_stage < ShopRules.StageCount;
            bool counts = life.shop_regulars >= 0 && life.shop_loss_streak >= 0
                && life.shop_loss_streak <= MaxSavedLossStreak && life.shop_debt >= 0 && life.shop_months >= 0
                && life.shop_start_slot >= 0 && life.shop_start_slot <= _school.SlotsDone
                && (life.shop_repay == 0 || WorkRules.IsRepayPercent(life.shop_repay));
            bool working = life.shop_state != (int)ShopState.Left;
            return shape && counts && IsInboxValid(life) && (!working || _school.IsWorkPhase);
        }
    }
}
