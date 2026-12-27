using System;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 대학 학과 면접(SCR-31)을 화면에 이어요 (결정 730). 대학 고르기 → 문항(회사 면접과 같은 화면) → 결과 → 입학 결과나 다시
    /// 고르기예요. 뽑은 문항, 답, 판정을 그때마다 저장해서 껐다 켜도 문항과 결과가 바뀌지 않아요 (결정 386).
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        [SerializeField] private TextAsset _majorEngineeringJson;
        [SerializeField] private TextAsset _majorNaturalScienceJson;
        [SerializeField] private TextAsset _majorHumanitiesJson;
        [SerializeField] private TextAsset _majorArtsJson;

        // 전공 묶음도 씬에 연결돼 있을 때만 더해요 (직업 묶음과 같아요).
        private void AddMajorBanks()
        {
            AddMajorBank("major_engineering", _majorEngineeringJson);
            AddMajorBank("major_natural_science", _majorNaturalScienceJson);
            AddMajorBank("major_humanities", _majorHumanitiesJson);
            AddMajorBank("major_arts", _majorArtsJson);
        }

        private void AddMajorBank(string majorId, TextAsset json)
        {
            if (json != null)
            {
                _quizBank.AddMajor(majorId, Bank(json));
            }
        }

        private void StartMajorInterview(Action begin)
        {
            begin();
            SaveLifeIfAllowed(); // 뽑은 문항을 바로 저장해요 (S16)
            ShowMajorInterview();
        }

        private void ShowMajorInterview()
        {
            _quiz.Bind(_admissionPresenter.InterviewQuiz(
                index => Guarded(() => OnMajorAnswered(index)), () => Guarded(OnMajorNext)));
            ShowOnly(_quiz);
        }

        // 답 바로 뒤, 정답을 보여 주기 전에 저장해요. 꺼도 본 정답으로 답을 바꿀 수 없어요 (게시판 9).
        private void OnMajorAnswered(int index)
        {
            InterviewSession run = _admissionSession.Interview;
            int right = run.CorrectCount;
            if (run.TryAnswer(index))
            {
                HearAnswer(run, right);
                SaveLifeIfAllowed();
                ShowMajorInterview();
            }
        }

        // [다음]: 저장하지 않아요. 여기서 꺼지면 같은 정답을 한 번 더 볼 뿐이에요.
        private void OnMajorNext()
        {
            if (_admissionSession.Interview.Next())
            {
                ResumeMajorInterview();
            }
        }

        // 보여 줄 문항이 있으면 그 문항, 다 풀었으면 합격을 판정해요. 이어 하기도 여기로 와요.
        private void ResumeMajorInterview()
        {
            if (_admissionSession.Interview.Showing)
            {
                ShowMajorInterview();
                return;
            }

            DecideMajorInterview();
        }

        // 굴린 판정을 바로 저장하고 결과를 보여 줘요. 여기서 꺼도 다시 굴리지 못해요 (S3 ③).
        private void DecideMajorInterview()
        {
            InterviewSession run = _admissionSession.Interview;
            ApplyResult result = _admissionSession.FinishInterview();
            SaveLifeIfAllowed();
            HearSuccess(result.Admitted);
            _applyResult.Bind(_admissionPresenter.InterviewResult(result, run,
                () => Guarded(ShowEnrollResult), () => Guarded(ShowPathPick), () => Guarded(OnRetake)));
            ShowOnly(_applyResult);
        }
    }
}
