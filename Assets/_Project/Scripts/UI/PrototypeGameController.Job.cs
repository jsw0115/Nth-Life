using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 취업 흐름을 화면에 이어요 (취업 구현 계획 Task 9). 진로 고르기(SCR-35) → 취준 해 칸 4개(마을, 날짜가 하루씩)
    /// → 지원 시즌(SCR-36, 문항, 결과) → POP-20 병역 365일(미필) → 입사(SCR-37) → 최종 화면이에요.
    /// 지원 시즌·문항·결과 화면은 사건이라 떠 있는 동안 마을이 안 보여 날짜가 흐르지 않아요 (R1).
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        [SerializeField] private TextAsset _examDeveloperJson;
        [SerializeField] private TextAsset _examOfficeJson;
        [SerializeField] private TextAsset _jobDeveloperJson;
        [SerializeField] private TextAsset _jobOfficeJson;
        [SerializeField] private TextAsset _companyInterviewJson;
        [SerializeField] private TextAsset _styleInterviewJson;
        [SerializeField] private TextAsset _examResearcherJson;
        [SerializeField] private TextAsset _jobResearcherJson;
        [SerializeField] private TextAsset _examCivilJson;
        [SerializeField] private TextAsset _jobCivilJson;
        [SerializeField] private CareerPickView _careerPick;
        [SerializeField] private CompanyPickView _companyPick;
        [SerializeField] private QuizView _quiz;
        [SerializeField] private ApplyResultView _applyResult;
        [SerializeField] private HireView _hire;

        private QuizBank _quizBank;
        private JobSearchSession _job;
        private JobPresenter _jobPresenter;
        private InterviewSession _quizRun; // 지금 풀고 있는 문항 묶음 (코딩 테스트 또는 면접)

        // 지울 보기를 고르는 무작위예요. 문항·합격 굴림의 순서가 바뀌지 않게 따로 써요 (라이벌과 같아요).
        private readonly IRandom _helpRandom = new SystemRandom(System.Environment.TickCount + 2);

        private ScreenView[] JobViews() => new ScreenView[] { _careerPick, _companyPick, _quiz, _applyResult, _hire };

        // 문제 은행을 읽어요. 오류가 있으면 그 문구를, 정상이면 null을 돌려줘요.
        private string LoadQuizBank()
        {
            _quizBank = new QuizBank(
                Bank(_examDeveloperJson), Bank(_jobDeveloperJson), Bank(_jobOfficeJson),
                Bank(_companyInterviewJson), Bank(_styleInterviewJson), Bank(_examOfficeJson));
            AddBank(Career.Researcher, _examResearcherJson, _jobResearcherJson);
            AddBank(Career.Civil, _examCivilJson, _jobCivilJson);
            AddMajorBanks();
            return _quizBank.Validate();
        }

        // 새 직업 묶음은 씬에 연결돼 있을 때만 더해요. 없으면 그 직업이 잠겨요 (게시판 13).
        private void AddBank(Career career, TextAsset exam, TextAsset job)
        {
            if (exam != null && job != null)
            {
                _quizBank.Add(career, Bank(exam), Bank(job));
            }
        }

        private static QuizBankData Bank(TextAsset json) => JsonUtility.FromJson<QuizBankData>(json.text);

        // 새 판마다 취업 세션을 새로 만들어요. 고교 세션은 판마다 같은 것을 다시 쓰므로, 이전 세션(직장·취업)을 먼저
        // 떼어 내요 (Detach가 공유 보기 거르기를 비우니 Begin 전에).
        private void NewJob()
        {
            ClearWork();
            ClearShop();
            _job?.Detach();
            _job = new JobSearchSession(_session, _admissionSession, _university, _quizBank, _random)
            {
                ShopUnlocked = true,
                ShopOwed = () => ShopOwedNow,
            };
            _jobPresenter = new JobPresenter(_session, _job, _rules);
            _quizRun = null;
        }

        // 칸을 시작하기 전에 취업 쪽 화면이 있으면 띄우고 true예요.
        private bool ShowJobStep()
        {
            switch (JobFlow.BeforeSlot(_job))
            {
                case JobStep.PickCareer:
                    ShowCareerPick();
                    return true;
                case JobStep.OpenSeason:
                    ShowSeason();
                    return true;
                case JobStep.CompanyPick:
                    ShowCompanyPick();
                    return true;
                case JobStep.Join:
                    ShowJoin();
                    return true;
                case JobStep.ShopPick:
                    ShowShopPick();
                    return true;
                default:
                    return false;
            }
        }

        // 대학 졸업 화면 [졸업하기]나 진학 안 함에서 취업을 시작해요 (R3).
        private void StartJobSearch()
        {
            _job.Begin();
            _phone.ReportDue = _phone.Traded; // 학생 생활이 끝나는 때예요 (초안)
            Debug.Log($"[Prototype] 취업 시작: 학력 {_job.Education}");
            SaveLifeIfAllowed(); // 취업을 시작했어요 (S3 ③)
            ShowCareerPick();
        }

        // 사직 뒤에는 '같은 진로'와 자영업을 골라요 (결정 693). 자영업을 못 열면 화면 없이 사직 전 진로로 취준 해를
        // 시작해요 (Q2 A, 결정 374, R2).
        private void ShowCareerPick()
        {
            if (_phone.ReportDue) // 확인하기 전에 껐으면 이어 할 때도 여기로 와요
            {
                ShowCard(PhonePresenter.Report(_phone.Value, () => Guarded(OnPhoneReportSeen)));
                return;
            }

            if (_job.CareerFixed && !_job.CanChoose(Career.Shop))
            {
                OnCareerPicked(_job.FixedCareer);
                return;
            }

            _careerPick.Bind(_jobPresenter.CareerPick(
                career => Guarded(() => OnCareerPicked(career)), () => Guarded(OnJobMilitary)));
            ShowOnly(_careerPick);
        }

        private void OnPhoneReportSeen()
        {
            _phone.ReportDue = false;
            _workCard.Hide();
            SaveLifeIfAllowed();
            ShowCareerPick();
        }

        // 진로를 고르면 취준 해(칸 4개)를 마을에서 하루씩 지나요.
        private void OnCareerPicked(Career career)
        {
            _job.ChooseCareer(career);
            Debug.Log($"[Prototype] 진로 {career}, 취준 {_job.PrepYears}년차");
            _grade.SetStatus(string.Empty);
            ShowOnly(_grade);
            NextSlot();
        }

        // 해 시작 병역: 마을에서 3월 1일부터 2월 28일까지 하루씩 지나고 다시 진로 고르기로 와요 (R2).
        private void OnJobMilitary()
        {
            StartSpan(_job.StartMilitary(), LeaveKind.Military, SpanEnd.CareerPick);
        }

        // 그 해 칸 4개가 끝났어요. 지원 시즌은 날짜가 흐르지 않는 사건이에요 (R1).
        private void ShowSeason()
        {
            _job.OpenSeason();
            SaveLifeIfAllowed();
            ShowCompanyPick();
        }

        private string _offeredGrade; // 이직 제안으로 왔으면 그 회사 등급이에요 (그 회사 한 곳만 보여요)

        private void ShowCompanyPick()
        {
            _companyPick.Bind(_jobPresenter.CompanyPick(
                grade => Guarded(() => OnCompanyApply(grade)), () => Guarded(OnNextYear), _work,
                () => Guarded(OnBuySuit), _job.IsTransfer ? _offeredGrade : null));
            ShowOnly(_companyPick);
        }

        private void OnBuySuit()
        {
            if (_job.BuySuit())
            {
                SaveLifeIfAllowed();
                ShowCompanyPick();
            }
        }

        // [다음 해로]: 시즌을 끝내고 다음 해의 진로 고르기로 가요. 이직 시즌의 [그만 알아보기]는 마을로 돌아가요.
        private void OnNextYear()
        {
            bool transfer = _job.IsTransfer;
            _job.EndSeason();
            SaveLifeIfAllowed();
            if (transfer)
            {
                CloseTransfer();
                return;
            }

            ShowCareerPick();
        }

        // 개발자는 코딩 테스트부터, 회사원은 곧바로 면접이에요. 뽑은 문항을 바로 저장해요 (S3 ③, S16).
        private void OnCompanyApply(string grade)
        {
            _offeredGrade = null; // 떨어진 뒤 다시 고를 때는 모든 회사예요
            JobApplication app = _job.Apply(grade);
            SaveLifeIfAllowed();
            bool coding = app.CodingTest != null;
            ShowQuiz(coding ? app.CodingTest : app.Interview,
                coding ? _jobPresenter.TestTitle : JobPresenter.InterviewTitle(app.Company));
        }

        private void ShowQuiz(InterviewSession run, string title)
        {
            _quizRun = run;
            QuizScreenData quiz = _jobPresenter.Quiz(run, title, index => Guarded(() => OnQuizAnswered(title, index)),
                () => Guarded(() => OnQuizHelp(title)), () => Guarded(() => OnQuizNext(title)));
            if (_job.HasSuit && run == _job.Current?.Interview)
            {
                quiz.SuitLook = _look;
                quiz.SuitGender = _session.Gender;
            }

            _quiz.Bind(quiz);
            ShowOnly(_quiz);
        }

        // 문항마다 답 바로 뒤, 정답을 보여 주기 전에 저장해요: 꺼도 본 정답으로 답을 바꿀 수 없어요 (결정 386, 게시판 9).
        private void OnQuizAnswered(string title, int index)
        {
            int right = _quizRun.CorrectCount;
            if (_quizRun.TryAnswer(index))
            {
                HearAnswer(_quizRun, right);
                SaveLifeIfAllowed();
                AfterQuizStep(title);
            }
        }

        // [다음]: 저장하지 않아요. 여기서 꺼지면 같은 정답을 한 번 더 볼 뿐이에요.
        private void OnQuizNext(string title)
        {
            if (_quizRun.Next())
            {
                AfterQuizStep(title);
            }
        }

        // [보기 지우기]: 쓴 도움을 바로 저장해서 껐다 켜도 다시 차지 않아요 (게시판 9).
        private void OnQuizHelp(string title)
        {
            if (_quizRun.RemoveWrong(_helpRandom))
            {
                SaveLifeIfAllowed();
                ShowQuiz(_quizRun, title);
            }
        }

        private void AfterQuizStep(string title)
        {
            if (_quizRun.Showing)
            {
                ShowQuiz(_quizRun, title);
            }
            else if (_quizRun == _job.Current.CodingTest)
            {
                ShowCodingResult();
            }
            else
            {
                DecideHire();
            }
        }

        private void ShowCodingResult()
        {
            _job.FinishCodingTest();
            SaveLifeIfAllowed(); // 코딩 점수 (S3 ③)
            ShowCodingResultScreen();
        }

        // 채용 판정을 굴리고 바로 저장한 뒤 결과 화면이에요 (S3 ③: 꺼서 다시 굴리지 못해요).
        private void DecideHire()
        {
            HireResult result = _job.Decide();
            SaveLifeIfAllowed();
            HearSuccess(result.Hired);
            ShowInterviewResult(result);
        }

        private void ShowCodingResultScreen()
        {
            _applyResult.Bind(_jobPresenter.CodingResult(
                () => Guarded(StartInterviewQuiz), () => Guarded(OnWithdraw)));
            ShowOnly(_applyResult);
        }

        // 이어 하기: 시험을 푸는 중(승진 시험, 또는 지원 시즌의 진행 중인 지원)이에요 (S5 ①).
        private bool QuizPending => ExamPending || (_job.Phase == JobPhase.Season && _job.Current != null);

        // 이어 하기: 진행 중인 시험을 다음 문항부터 이어요 (결정 386). 되살린 시험 객체를 _quizRun·_examRun이 다시 가리켜서
        // 마지막 답 뒤의 흐름(_quizRun == Current.CodingTest)이 같아요 (S16). 문항을 다 푼 채 꺼졌으면 그다음 단계로 가요.
        private void ResumeQuiz()
        {
            JobApplication app = _job.Current;
            if (ExamPending)
            {
                ResumeExam();
            }
            else if (app.Interview != null)
            {
                ResumeInterview(app);
            }
            else
            {
                ResumeCodingTest(app);
            }
        }

        // 코딩 테스트: 다음 문항, 다 풀었으면 점수를 매겨(아직 안 매겼을 때만) 결과 화면이에요.
        private void ResumeCodingTest(JobApplication app)
        {
            if (app.CodingTest.Showing)
            {
                ShowQuiz(app.CodingTest, _jobPresenter.TestTitle);
                return;
            }

            System.Action show = app.CodingScore.HasValue ? (System.Action)ShowCodingResultScreen : ShowCodingResult;
            show();
        }

        // 면접을 다 풀고 판정 전에 꺼졌으면 지금 처음으로 판정해요 (판정 뒤에는 Phase가 바뀌어 여기로 오지 않아요).
        private void ResumeInterview(JobApplication app)
        {
            if (app.Interview.Showing)
            {
                ShowQuiz(app.Interview, JobPresenter.InterviewTitle(app.Company));
                return;
            }

            _quizRun = app.Interview;
            DecideHire();
        }

        private void StartInterviewQuiz()
        {
            _job.StartInterview();
            SaveLifeIfAllowed(); // 면접 문항을 뽑았어요 (S16)
            ShowQuiz(_job.Current.Interview, JobPresenter.InterviewTitle(_job.Current.Company));
        }

        private void OnWithdraw()
        {
            _job.Withdraw();
            SaveLifeIfAllowed();
            ShowCompanyPick();
        }

        private void ShowInterviewResult(HireResult result)
        {
            Debug.Log($"[Prototype] 면접 결과: {result.CompanyGrade} {(result.Hired ? "합격" : "불합격")}");
            System.Action hired = _job.IsTransfer ? OnTransferHired : ShowJoin;
            _applyResult.Bind(_jobPresenter.InterviewResult(
                result, () => Guarded(result.Hired ? hired : ShowCompanyPick)));
            ShowOnly(_applyResult);
        }

        // 합격 뒤: 병역이 남았으면 POP-20 → 병역 365일 → 다시 여기, 아니면 입사 확정 → SCR-37. 사직 뒤 재취업이면
        // SCR-37 대신 재입사하고 옮김 카드예요.
        private void ShowJoin()
        {
            if (_jobPresenter.MilitaryBeforeHire)
            {
                _afterPopup = OnHireMilitary;
                _familyEvent.Bind(_jobPresenter.MilitaryRequired());
                _familyEvent.Show();
            }
            else if (_work != null && _work.Resigned && _job.Phase == JobPhase.Hired)
            {
                OnRejoinHired();
            }
            else
            {
                ConfirmAndShowHire();
            }
        }

        private void ConfirmAndShowHire()
        {
            if (_job.Phase == JobPhase.Hired)
            {
                _job.ConfirmHire();
                SaveLifeIfAllowed();
            }

            ShowHire();
        }

        private void OnHireMilitary()
        {
            StartSpan(_job.StartMilitary(), LeaveKind.Military, SpanEnd.Join);
        }

        private void ShowHire()
        {
            HireScreenData hire = _jobPresenter.Hire(() => Guarded(StartWork));
            hire.Dress = _grade.Map.DressLikeMe;
            _hire.Bind(hire);
            ShowOnly(_hire);
        }

        // 입사한 판의 최종 화면 머리글·제목과 요약 줄 (R19).
        private void MarkHired(FinalScreenData summary)
        {
            if (_shop?.Books != null)
            {
                string shop = ShopPresenter.Summary(_shop);
                summary.Enrollment =
                    string.IsNullOrEmpty(summary.Enrollment) ? shop : summary.Enrollment + "\n" + shop;
            }

            if (_job?.FirstHire == null)
            {
                return;
            }

            if (!_session.IsEarlyEnded) // 직장 중 조기 종료한 판은 "조기 종료" 제목을 그대로 둬요
            {
                (string headline, string title) = _jobPresenter.FinalTitle();
                summary.Headline = headline;
                summary.Title = title;
            }

            string hire = _jobPresenter.HireSummary();
            summary.Enrollment = string.IsNullOrEmpty(summary.Enrollment) ? hire : summary.Enrollment + "\n" + hire;
        }
    }
}
