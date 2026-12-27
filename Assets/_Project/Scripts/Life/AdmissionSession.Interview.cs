using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    // 대학 학과 면접이에요 (SCR-31, 결정 730). 대학 고르기 → 면접(전공 문제) → 합격 판정 차례예요. 문항은 InterviewSession이
    // 만들고 채점하고, 여기서는 어디에 지원했는지와 답 보정을 더한 합격 판정만 맡아요.
    public sealed partial class AdmissionSession
    {
        /// <summary>전문대는 등급이 없어서 E대학의 문항 수·보기 수·난이도를 써요 (면접 설계 2장).</summary>
        public const string JuniorRules = "E";

        private Application _application;

        /// <summary>보는 중인 학과 면접이에요. 면접 중이 아니면 null이에요.</summary>
        public InterviewSession Interview { get; private set; }

        /// <summary>면접을 보는 대학 id예요. 면접 중이 아니면 null이에요.</summary>
        public string AppliedUniversityId => _application?.University.id;

        /// <summary>면접을 보는 전공 id예요. 전문대이거나 면접 중이 아니면 null이에요.</summary>
        public string AppliedMajorId => _application?.MajorId;

        /// <summary>지금까지 답한 문제를 더한 합격률(%)이에요 (기본 + 대입 가산 + 답 보정). 면접 중이 아니면 0이에요.</summary>
        public int InterviewOdds => _application?.Odds(HiringRules.KnowledgeAdjust(Interview.Tally)) ?? 0;

        /// <summary>4년제 대학과 전공에 지원하고 학과 면접을 시작해요. random은 문항을 뽑는 무작위예요.</summary>
        public void BeginInterview(string universityId, string majorId, QuizBank bank, IRandom random)
        {
            RequirePhase(AdmissionPhase.PickPath);
            Begin(ApplicationFor(universityId, majorId, MajorOptions()), bank, random);
        }

        /// <summary>전문대에 지원하고 면접을 시작해요. 전공이 없어서 모든 전공의 문제를 섞어요 (결정 731).</summary>
        public void BeginJuniorInterview(QuizBank bank, IRandom random)
        {
            RequireJuniorOpen();
            Begin(JuniorApplication(Exam), bank, random);
        }

        /// <summary>
        /// 모든 문항에 답한 뒤 답 보정(+4 / −3)을 더해 합격을 정해요 (결정 253). 합격이면 입학 결과로, 불합격이면 전공·대학
        /// 고르기로 가요. 답할 문항이 남았으면 예외예요.
        /// </summary>
        public ApplyResult FinishInterview()
        {
            RequirePhase(AdmissionPhase.Interview);
            if (!Interview.Done)
            {
                throw new InvalidOperationException("아직 답하지 않은 문항이 있어요.");
            }

            Application target = _application;
            int adjust = HiringRules.KnowledgeAdjust(Interview.Tally);
            Interview = null;
            _application = null;
            Phase = AdmissionPhase.PickPath;
            return Decide(target, adjust);
        }

        private void Begin(Application target, QuizBank bank, IRandom random)
        {
            string grade = target.University.junior ? JuniorRules : target.University.grade;
            Interview = InterviewSession.MajorInterview(bank, target.MajorId, grade, random);
            _application = target;
            Phase = AdmissionPhase.Interview;
        }

        private void RequireJuniorOpen()
        {
            RequirePhase(AdmissionPhase.PickPath);
            if (JuniorCollegeRejected)
            {
                throw new InvalidOperationException("떨어진 전문대에는 재수 전까지 다시 지원할 수 없어요.");
            }
        }

        private static Application ApplicationFor(
            string universityId, string majorId, IEnumerable<MajorOption> options)
        {
            MajorOption option = options.FirstOrDefault(o => o.Major.id == majorId)
                ?? throw new ArgumentException("알 수 없는 전공이에요.", nameof(majorId));
            UniversityData target = option.Universities.FirstOrDefault(u => u.id == universityId)
                ?? throw new ArgumentException("지원할 수 없거나 이미 떨어진 대학이에요.", nameof(universityId));
            return new Application(target, majorId, option.Grade, option.Bonus);
        }

        private Application JuniorApplication(SuneungResult exam) =>
            new Application(_universities.JuniorCollege, null, exam.Grade, 0);

        private void InterviewToSave(AdmissionSaveData data)
        {
            if (Interview == null)
            {
                return;
            }

            data.applied_university_id = AppliedUniversityId;
            data.applied_major_id = AppliedMajorId ?? string.Empty;
            data.interview = Interview.ToSave();
        }

        // 면접 단계의 세이브만 되살려요. 합격률은 수능 결과에서 다시 계산하고, 문항은 저장한 그대로예요 (S16).
        private void RestoreInterview(AdmissionSaveData data)
        {
            if (data.phase != (int)AdmissionPhase.Interview)
            {
                return;
            }

            if (data.interview == null)
            {
                throw new ArgumentException("학과 면접 세이브에 문항이 없어요.", nameof(data));
            }

            Application target = SavedApplication(data);
            Interview = InterviewSession.Restore(data.interview);
            _application = target;
        }

        private Application SavedApplication(AdmissionSaveData data)
        {
            SuneungResult exam = ExamFromSave(data.exam);
            string junior = _universities.JuniorCollege.id;
            bool toJunior = data.applied_university_id == junior && string.IsNullOrEmpty(data.applied_major_id)
                && !data.rejected.Contains(RejectKey(junior, null));
            return toJunior ? JuniorApplication(exam)
                : ApplicationFor(data.applied_university_id, data.applied_major_id, Options(exam, data.rejected));
        }

        // 지원한 곳 하나와 그곳의 기본 합격률·가산이에요.
        private sealed class Application
        {
            private readonly string _grade;

            public Application(UniversityData university, string majorId, string grade, int bonus)
            {
                University = university;
                MajorId = majorId;
                Bonus = bonus;
                _grade = grade;
            }

            public UniversityData University { get; }
            public string MajorId { get; }
            public int Bonus { get; }
            public int BaseOdds => UniversitySystem.BaseOdds(_grade, University);

            public int Odds(int answerAdjust) => UniversitySystem.Odds(_grade, University, Bonus, answerAdjust);
        }
    }
}
