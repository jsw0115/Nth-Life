using System;
using System.Collections.Generic;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 주거 장부의 저장·불러오기 쪽이에요 (구현계획_주거 Task 5·8, H11). 대출·집값·산 값은 <c>HousingSaveData</c> 안에 담고
    /// 형식 번호는 그대로예요. 값은 범위만 봐요: 초안 값(<see cref="HousingRules"/>)을 고쳐도 저장한 판이 버려지지 않아요.
    /// </summary>
    public sealed partial class HousingLedger
    {
        /// <summary>장부를 저장 칸에 담아요 (<c>has_housing</c>은 참, 구현계획_주거 Task 5). 신용은 <see cref="Credit"/>이 따로 담아요.</summary>
        public HousingSaveData ToSave()
        {
            var data = new HousingSaveData
            {
                has_housing = true,
                stage = (int)Stage,
                deposit = Deposit, subsidy_left = SubsidyLeft,
                parent_months = ParentMonths,
                move_asked = MoveAsked,
                house_price = House.Price,
                bought_price = BoughtPrice,
                spouse_deposit = SpouseDeposit,
                interior = _interior.ConvertAll(item => (int)item),
            };
            foreach ((HousingNote note, int grade) in notes)
            {
                data.notes.Add((int)note);
                data.note_grades.Add(grade);
            }

            SaveLoan(data);
            return data;
        }

        private void SaveLoan(HousingSaveData data)
        {
            data.has_loan = Loan != null;
            if (Loan == null)
            {
                return;
            }

            data.loan_balance = Loan.Balance;
            data.loan_rate = Loan.Rate;
            data.loan_months_left = Loan.MonthsLeft;
            data.loan_monthly = Loan.Monthly;
            data.loan_interest_only = Loan.InterestOnly;
        }

        /// <summary>
        /// 저장한 값으로 되살려요. 처음 그대로인 장부에만 되고(아니면 InvalidOperationException), 값이 맞지 않으면
        /// ArgumentException이고 그때는 아무것도 바꾸지 않아요: 단계·등급·연속·쪽지 종류가 범위 밖이거나, 청년월세 남은 달이
        /// 0~24 밖이거나, 대출 남은 달이 0~360 밖이거나, 음수가 있을 때예요 (S9). 보증금과 대출은 낸·빌린 만큼이 진실이라
        /// 범위만 봐요: 초안 값(HousingRules.Deposit)을 고쳐도 저장한 판이 버려지지 않아요 (최종 리뷰 M-1).
        /// </summary>
        public void Restore(HousingSaveData housing, CreditSaveData credit)
        {
            if (housing == null)
            {
                throw new ArgumentNullException(nameof(housing));
            }

            EnsureFresh();
            var read = Read(housing, credit);
            Credit.Restore(credit);
            RestoreValues(housing);
            Loan = read.loan;
            House = read.market;
            for (int i = 0; i < read.queued.Length; i++)
            {
                notes.Enqueue((read.queued[i], read.grades[i]));
            }
        }

        private void RestoreValues(HousingSaveData housing)
        {
            Stage = (HomeStage)housing.stage;
            Deposit = housing.deposit;
            SubsidyLeft = housing.subsidy_left;
            ParentMonths = housing.parent_months;
            MoveAsked = housing.move_asked;
            BoughtPrice = housing.bought_price;
            SpouseDeposit = housing.spouse_deposit;
            _interior.AddRange(housing.interior.ConvertAll(item => (Furniture)item));
        }

        // 바꾸기 전에 값을 모두 검사하고 쪽지·등급·대출·집값을 만들어 둬요 (틀리면 ArgumentException, 아무것도 안 바뀌어요).
        private static (HousingNote[] queued, int[] grades, HomeLoan loan, HouseMarket market) Read(
            HousingSaveData housing, CreditSaveData credit)
        {
            HousingNote[] queued = Check(housing);
            CheckInterior(housing);
            CreditGrade.Check(credit);
            int[] grades = NoteGrades(housing, credit.grade);
            HomeLoan loan = housing.has_loan ? RestoreLoan(housing) : null;
            return (queued, grades, loan, new HouseMarket(housing.house_price));
        }

        // 가구는 있는 종류이고 하나씩만이에요 (결정 231).
        private static void CheckInterior(HousingSaveData data)
        {
            if (data.interior == null || data.interior.Exists(item => !Enum.IsDefined(typeof(Furniture), item))
                || new HashSet<int>(data.interior).Count != data.interior.Count)
            {
                throw new ArgumentException("주거 세이브의 가구가 맞지 않아요.", nameof(data));
            }
        }

        private void EnsureFresh()
        {
            if (Stage != HomeStage.Parents || Deposit != 0 || SubsidyLeft != HousingRules.SubsidyMonths
                || ParentMonths != 0 || MoveAsked || notes.Count != 0 || Loan != null || BoughtPrice != 0
                || House.Price != HousingRules.HouseStartPrice || SpouseDeposit != 0
                || _interior.Count != 0)
            {
                throw new InvalidOperationException("이미 쓴 장부에는 되살릴 수 없어요.");
            }
        }

        // 값이 맞는지 보고 쪽지를 종류로 바꿔요.
        private static HousingNote[] Check(HousingSaveData data)
        {
            bool stage = Enum.IsDefined(typeof(HomeStage), data.stage);
            if (!data.has_housing || !stage || data.notes == null || data.deposit < 0
                || data.subsidy_left < 0 || data.subsidy_left > HousingRules.SubsidyMonths || data.parent_months < 0
                || data.bought_price < 0 || data.spouse_deposit < 0)
            {
                throw new ArgumentException(
                    "주거 세이브가 없거나 단계·보증금·청년월세·본가 달·산 값·배우자 보증금이 맞지 않아요.", nameof(data));
            }

            return data.notes.ConvertAll(ToNote).ToArray();
        }

        private static HousingNote ToNote(int kind)
        {
            if (kind == (int)HousingNote.None || !Enum.IsDefined(typeof(HousingNote), kind))
            {
                throw new ArgumentException("주거 쪽지 종류가 맞지 않아요.");
            }

            return (HousingNote)kind;
        }

        // 쪽지마다 쌓을 때의 등급이에요. 목록이 모자라면(예전 세이브) 지금 등급(fallback)으로 이어요.
        private static int[] NoteGrades(HousingSaveData data, int fallback)
        {
            if (data.note_grades == null
                || data.note_grades.Exists(g => g < HousingRules.BestGrade || g > HousingRules.WorstGrade))
            {
                throw new ArgumentException("주거 쪽지 등급 목록이 없거나 1~5 밖이에요.", nameof(data));
            }

            var grades = new int[data.notes.Count];
            for (int i = 0; i < grades.Length; i++)
            {
                grades[i] = i < data.note_grades.Count ? data.note_grades[i] : fallback;
            }

            return grades;
        }

        private static HomeLoan RestoreLoan(HousingSaveData data)
        {
            return HomeLoan.Restore(data.loan_balance, data.loan_rate, data.loan_months_left, data.loan_monthly,
                data.loan_interest_only);
        }
    }
}
