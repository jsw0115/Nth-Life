using System;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 직장 단계의 승진 쪽이에요 (구현계획_승진시험 Task 3, P2·P4~P7·P9·P11, 결정 149·230·361): 승진 시험, 특급승진,
    /// 누락 독기, 개발자 트랙, 이동 수단. 성과급·학자금·정년은 WorkSession.cs에 있어요.
    /// </summary>
    public sealed partial class WorkSession
    {
        // 개발자가 트랙을 고르는 직급 (시니어, 기획서 6-2, P6).
        private const int TrackLevel = 3;

        private const int MinExamScore = 0;
        private const int MaxExamScore = 100;

        // 특급 심사 해에 RecordExam에서 굴린 결과예요 (P5·P11). 결산 끝에서 비워요.
        private bool _specialWon;

        /// <summary>개발자 트랙 (회사원과 트랙을 고르기 전은 None).</summary>
        public WorkTrack Track { get; private set; }

        /// <summary>개발자가 시니어(3단계)가 되어 트랙을 골라야 하는지. 고를 때까지 결산할 수 없어요 (P6).</summary>
        public bool TrackPending => _start.Career == Career.Developer && Level >= TrackLevel && Track == WorkTrack.None;

        /// <summary>이 직원이 오를 수 있는 가장 높은 직급 단계 (관리 트랙 6, 나머지 5).</summary>
        public int TopLevel => WorkRules.TopLevelOf(_start.Career, Track);

        /// <summary>회사 등급 (S~E). 시험 보기 수를 정해요 (결정 263).</summary>
        public string CompanyGrade => _start.CompanyGrade;

        /// <summary>
        /// 결산을 기다리는 심사 해(정규 해와 그 1년 전 특급 해)인데 아직 시험을 안 봤는지 (P2). 사직서를 낸 해(은퇴 예약이
        /// 없을 때)나 네 칸 모두 육아 칸인 해는 시험이 없어요 (결정 418·481·501).
        /// </summary>
        public bool ExamDue => YearEndPending && !ExamTaken && IsReviewYear && !SkipsReview;

        /// <summary>올해 승진 시험을 봤는지. 결산하면 비워요.</summary>
        public bool ExamTaken { get; private set; }

        /// <summary>올해 승진 시험 점수 (0~100). 안 봤으면 0이에요.</summary>
        public int ExamScore { get; private set; }

        /// <summary>
        /// 지금 풀고 있는 승진 시험 문항이에요. 없으면 null이고, 컨트롤러가 시험을 열 때 정하고 결과 카드를 닫을 때 비워요.
        /// 문항 그대로 저장하고 되살려요 (S16, 결정 386). 새 해가 시작되면 비워요.
        /// </summary>
        public InterviewSession ExamRun { get; set; }

        /// <summary>누락 독기가 켜져 있는지. 다음 결산 때 실적 × 1.2를 점수와 성과급에 써요 (결정 361, Q1 A).</summary>
        public bool Grit { get; private set; }

        /// <summary>연속 누락 수 (P9). 합격하면 0이에요. 특급 해 NotYet은 세지 않아요.</summary>
        public int MissStreak { get; private set; }

        /// <summary>지금 직급의 이동 수단 (결정 230).</summary>
        public Commute Commute => WorkRules.CommuteOf(Level);

        // 심사 해: 가장 높은 직급 아래이고, 이번 결산으로 근속이 최소 근속 − 1년(특급 해) 이상이에요.
        private bool IsReviewYear => Level < TopLevel && YearsInRank + 1 >= MinYears - 1;

        private int MinYears => WorkRules.MinYears(Level, _start.FirstPromotionYears);

        // 승진 점수에 쓰는 실적이에요. 육아 칸이 있던 해는 4칸 치로 늘린 값이고(결정 481), 독기가 켜져 있으면 그 위에
        // × 1.2 (100에서 자름). 성과급은 늘리지 않은 실적이에요 (YearBonus, 결정 483).
        private int ReviewPerformance => Grit ? WorkRules.WithGrit(WorkedPerformance) : WorkedPerformance;

        // 사직서를 낸 해와 네 칸 모두 육아 칸인 해는 심사가 없어요 (결정 418·481·501).
        private bool SkipsReview => ResignYear || AllParenting;

        /// <summary>
        /// 승진 시험 점수를 넣어요 (0~100). 시험 해에 한 번만 돼요. 특급 해에 점수가 90 이상이면 그 자리에서 주사위를
        /// 한 번 굴려(대졸 30·전문대 20·고졸 15%) 결과를 결산까지 들고 있어요. 미리 보기를 몇 번 그려도 같아요.
        /// </summary>
        public void RecordExam(int score, IRandom random)
        {
            if (score < MinExamScore || score > MaxExamScore)
            {
                throw new ArgumentOutOfRangeException(nameof(score), score, "시험 점수는 0~100이에요.");
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            if (!ExamDue)
            {
                throw new InvalidOperationException("지금은 승진 시험을 볼 때가 아니에요.");
            }

            ExamTaken = true;
            ExamScore = score;
            _specialWon = IsSpecialYear && WorkRules.SpecialPasses(ReviewScore()) && RollSpecial(random);
        }

        /// <summary>개발자 트랙을 골라요. 시니어가 되어 고를 때 한 번만 되고, 기술·관리만 돼요 (P6).</summary>
        public void ChooseTrack(WorkTrack track)
        {
            if (track != WorkTrack.Tech && track != WorkTrack.Management)
            {
                throw new ArgumentException("트랙은 기술이나 관리예요: " + track, nameof(track));
            }

            if (!TrackPending)
            {
                throw new InvalidOperationException("지금은 트랙을 고를 때가 아니에요.");
            }

            Track = track;
        }

        /// <summary>특급 해인지: 이번 결산 근속이 정규 심사보다 꼭 1년 모자라요 (P5).</summary>
        public bool IsSpecialYear => IsReviewYear && YearsInRank + 1 < MinYears;

        private double ReviewScore() => WorkRules.PromotionScore(ReviewPerformance, Reputation, BossFavor, ExamScore);

        /// <summary>특급 조건을 채웠을 때 특급승진할 확률(%)이에요. 학력마다 달라요 (결정 149).</summary>
        public int SpecialChance => WorkRules.SpecialChancePercent(_start.Education);

        private bool RollSpecial(IRandom random) => random.NextDouble() < SpecialChance / 100.0;

        // 결산 앞에 마칠 일: 해 끝 → 시험 → 트랙 → 서버 증설 순서로 보고, 남았으면 예외예요.
        private void EnsureCanSettle()
        {
            string blocker = !YearEndPending ? "결산할 해가 끝나지 않았어요."
                : ExamDue ? "승진 시험을 먼저 봐야 해요."
                : TrackPending ? "트랙을 먼저 골라야 해요."
                : ServerOfferPending ? "서버 증설을 먼저 골라야 해요." : null;
            if (blocker != null)
            {
                throw new InvalidOperationException(blocker);
            }
        }

        // 심사가 없는 해(사직서, 모두 육아 칸)는 NotYet·점수 0이에요 (결정 418·481).
        private void PreviewPromotion(YearEndReport report)
        {
            bool reviewed = IsReviewYear && !SkipsReview;
            PromotionOutcome outcome = SkipsReview ? PromotionOutcome.NotYet : Judge();
            int level = outcome == PromotionOutcome.Promoted ? Level + 1 : Level;
            report.Promotion = outcome;
            report.NewRank = WorkRules.RankName(_start.Career, Track, level);
            report.Score = reviewed ? ReviewScore() : 0;
            report.Special = outcome == PromotionOutcome.Promoted && IsSpecialYear;
        }

        // 심사: 가장 높은 직급 → 근속(정규 해 / 특급 해 / NotYet) → 점수 순서예요. 정규 해는 70.0 이상 합격,
        // 특급 해는 RecordExam에서 정한 주사위 결과에 점수 90 이상을 지금 점수로도 다시 봐요 (인생 초안 3-2, 결정 149).
        // 시험을 본 뒤 사건이 실적·평판·호감을 바꿔도 90 아래에서 특급이 되지 않아요. 저장·불러오기 때문에 시험 뒤 사건
        // 카드(결정 429)가 올 수 있어서 이 쪽을 골랐어요 (제안: 8-4 WU-02 첫 줄의 두 제안 중 "Judge가 SpecialPasses도
        // 본다". 사건을 막는 쪽은 이미 꺼낸 카드의 보상·벌을 못 받게 해서 고르지 않았어요).
        private PromotionOutcome Judge()
        {
            if (Level >= TopLevel)
            {
                return PromotionOutcome.Top;
            }

            if (YearsInRank + 1 >= MinYears)
            {
                return WorkRules.Passes(ReviewScore()) ? PromotionOutcome.Promoted : PromotionOutcome.Missed;
            }

            return IsSpecialYear && _specialWon && WorkRules.SpecialPasses(ReviewScore())
                ? PromotionOutcome.Promoted : PromotionOutcome.NotYet;
        }

        // 심사가 없는 해(사직서, 모두 육아 칸)는 직급·직급 근속·연속 누락·독기가 그대로예요 (결정 418·481).
        private void ApplyReview(YearEndReport report)
        {
            if (!SkipsReview)
            {
                ApplyPromotion(report);
            }
        }

        // 합격하면 독기를 끄고 연속 누락을 비우고, 누락하면 독기를 켜고 하나 세요. NotYet·Top은 근속만 늘어요.
        private void ApplyPromotion(YearEndReport report)
        {
            if (report.Promotion == PromotionOutcome.Promoted)
            {
                Level++;
                YearsInRank = 0;
                Grit = false;
                MissStreak = 0;
                return;
            }

            if (report.Promotion == PromotionOutcome.Missed)
            {
                Grit = true;
                MissStreak++;
            }

            YearsInRank++;
        }

        private void ClearExam()
        {
            ExamTaken = false;
            ExamScore = 0;
            _specialWon = false;
            ExamRun = null;
        }

        // ---- 저장·불러오기 (구현계획_저장 Task 4a, 결정 382) ----

        private void PromotionToSave(CareerData career)
        {
            career.track = (int)Track;
            career.miss_streak = MissStreak;
            career.grit = Grit;
            career.exam_taken = ExamTaken;
            career.exam_score = ExamScore;
            career.special_won = _specialWon;
            career.has_exam_run = ExamRun != null;
            career.exam_run = ExamRun != null ? ExamRun.ToSave() : new QuizSaveData();
        }

        // 트랙은 개발자가 시니어(3단계) 이상에서만 골랐고, 시험을 안 봤으면 점수도 특급 주사위 결과도 없어요.
        private void CheckPromotionSave(CareerData career)
        {
            bool track = Enum.IsDefined(typeof(WorkTrack), career.track)
                && (career.track == (int)WorkTrack.None
                    || (_start.Career == Career.Developer && career.level >= TrackLevel));
            bool exam = career.exam_score >= MinExamScore && career.exam_score <= MaxExamScore
                && (career.exam_taken || (career.exam_score == 0 && !career.special_won));
            if (!track || !exam || career.miss_streak < 0)
            {
                throw new ArgumentException("직장 세이브의 승진 값이 맞지 않아요.", nameof(career));
            }
        }

        // 시험 문항(ExamRun)은 WorkSession.Save.cs의 Restore가 검사하며 먼저 만들어 마지막에 넣어요.
        private void RestorePromotion(CareerData career)
        {
            Track = (WorkTrack)career.track;
            MissStreak = career.miss_streak;
            Grit = career.grit;
            ExamTaken = career.exam_taken;
            ExamScore = career.exam_score;
            _specialWon = career.special_won;
        }
    }
}
