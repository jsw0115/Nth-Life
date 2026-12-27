using System;
using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.UI
{
    // 대학 학과 면접(SCR-31)의 질문·결과 화면과 재수 안내에 보여 줄 값이에요 (결정 728~731, 화면 명세 11-13). 문구는 제안이에요.
    public sealed partial class AdmissionPresenter
    {
        // 첫 문항, 가운데 문항, 마지막 문항에서 면접관이 하는 말이에요.
        private static readonly string[] s_interviewerLines =
        {
            "와 줘서 고마워요. 전공에 대해 물어볼게요.", "다음 질문이에요.", "마지막 질문이에요. 천천히 답해 주세요.",
        };

        /// <summary>학과 면접의 문항이에요. 머리글에 진행과 지금까지의 합격률이 있어요. 면접 중일 때만 불러요.</summary>
        public QuizScreenData InterviewQuiz(Action<int> answer, Action next)
        {
            InterviewSession run = _admission.Interview;
            string university = University(_admission.AppliedUniversityId).name;
            // 보기 지우기가 없어서 능력치 이름은 화면에 안 나와요.
            QuizScreenData data = JobPresenter.QuizOf(run, university + " 면접", GaugeType.Language);
            data.Header += $" · 합격률 {_admission.InterviewOdds}%";
            data.Hud = Hud("학과 면접");
            data.Answer = answer;
            data.Next = next;
            data.Interviewer = new InterviewerData { Company = university, Line = InterviewerLine(run) };
            return data;
        }

        private static string InterviewerLine(InterviewSession run)
        {
            int last = run.Items.Count - 1;
            return s_interviewerLines[run.ShownIndex == 0 ? 0 : run.ShownIndex == last ? 2 : 1];
        }

        /// <summary>
        /// 학과 면접 결과예요: 기본 합격률, 답 보정, 최종 합격률, 합격·불합격. 떨어졌으면 [다른 학과 지원]과, 횟수가 남았을 때만
        /// [재수하기]가 있어요. run은 막 끝난 면접이에요.
        /// </summary>
        public ApplyResultScreenData InterviewResult(
            ApplyResult result, InterviewSession run, Action enroll, Action other, Action retake)
        {
            bool canRetake = !result.Admitted && _admission.CanRetake;
            var data = new ApplyResultScreenData
            {
                Hud = Hud("학과 면접"), Headline = AppliedName(result), Title = result.Admitted ? "합격!" : "불합격",
                PrimaryLabel = result.Admitted ? "다음" : "다른 학과 지원", Primary = result.Admitted ? enroll : other,
                SecondaryLabel = canRetake ? "재수하기" : string.Empty, Secondary = retake,
            };
            string bonus = result.Bonus > 0 ? $" · 학교 가산 +{result.Bonus}%p" : string.Empty;
            data.Lines.Add($"기본 합격률 {result.BaseOdds}%{bonus}");
            data.Lines.Add($"{run.Items.Count}문항 가운데 {run.CorrectCount}문항 맞힘 · 답 보정 "
                + UiText.PercentPoint(result.AnswerAdjust));
            data.Lines.Add($"최종 합격률 {result.Odds}%");
            return data;
        }

        private string AppliedName(ApplyResult result)
        {
            string university = University(result.UniversityId).name;
            MajorData major = _table.majors.FirstOrDefault(m => m.id == result.MajorId);
            return major == null ? university : $"{university} {major.name}";
        }

        private UniversityData University(string id) => _table.universities.First(u => u.id == id);

        // "면접 4문항 · 보기 4개". 전문대는 E대학과 같아요 (면접 설계 2장).
        private static string InterviewText(UniversityData university)
        {
            string grade = university.junior ? AdmissionSession.JuniorRules : university.grade;
            return $"면접 {HiringRules.MajorDifficulties(grade).Count}문항 · 보기 {HiringRules.OptionCount(grade)}개";
        }

        // 재수 횟수와 학원비 안내예요 (결정 728·729).
        private string RetakeText() => _admission.CanRetake
            ? $"재수는 {_admission.RetakesLeft}번 더 할 수 있어요 · "
                + $"한 해 공부하면 학원비 {UiText.Won(SchoolLifeSession.RetakeYearTuition)}"
            : $"재수는 {AdmissionSession.MaxRetakes}번까지라 더 할 수 없어요";
    }
}
