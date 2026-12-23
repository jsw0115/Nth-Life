using System;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 수능 미니게임을 화면에 이어요 (게시판 14): 진로 성향 → 영역 넷(규칙 카드 → 놀이 → 채점) → 수능 결과. 영역을 끝낼 때마다 바로
    /// 저장해서, 도중에 꺼도 끝낸 영역은 남고 하던 영역만 처음부터 한 번 더 봐요. 또 끄면 맡긴 점수로 끝나요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        [SerializeField] private TextAsset _suneungKoreanJson;
        [SerializeField] private TextAsset _suneungMathJson;
        [SerializeField] private TextAsset _suneungEnglishJson;
        [SerializeField] private TextAsset _suneungInquiryJson;
        [SerializeField] private SuneungPlayView _suneungPlay;

        private SuneungBank _suneungBank;
        // 문항을 섞는 무작위예요. 합격 판정 같은 기존 무작위 순서가 바뀌지 않게 따로 써요.
        private readonly IRandom _suneungRandom = new SystemRandom(Environment.TickCount + 2);

        // 수능 자료 4개를 읽어요. 오류가 있으면 그 문구를, 정상이면 null을 돌려줘요.
        private string LoadSuneungBank()
        {
            _suneungBank = new SuneungBank(
                SuneungData(_suneungKoreanJson), SuneungData(_suneungMathJson),
                SuneungData(_suneungEnglishJson), SuneungData(_suneungInquiryJson));
            return _suneungBank.Validate();
        }

        private static SuneungBankData SuneungData(TextAsset json) => JsonUtility.FromJson<SuneungBankData>(json.text);

        private void ShowExamArea()
        {
            int area = _admissionSession.ExamScores.Count;
            ExamAreaScreenData data = _admissionPresenter.ExamArea();
            data.NewGame = free => NewAreaGame(area, free);
            data.Delegate = () => Guarded(() => FinishExamArea(area, null));
            data.Finish = game => FinishExamArea(area, game); // 시간이 다 돼도 오는 알림이라 Guarded로 막지 않아요
            _suneungPlay.Bind(data);
            ShowOnly(_suneungPlay);
            if (_admissionSession.AreaStarts >= AdmissionSession.MaxAreaStarts)
            {
                FinishExamArea(area, null); // 두 번 시작하고도 못 끝냈어요 (게시판 14)
            }
        }

        // 시작한 것을 먼저 저장해요. 갑자기 꺼져도 남아야 해서 일시 정지를 기다리지 않아요.
        private SuneungGame NewAreaGame(int area, bool free)
        {
            _admissionSession.StartArea();
            SaveLifeIfAllowed();
            return _suneungBank.NewGame(area, free, _suneungRandom);
        }

        // 영역 점수를 매기고 바로 저장한 뒤 채점 카드를 띄워요 (S3 ③). 마지막 영역이면 등급까지 정해져요.
        private void FinishExamArea(int area, SuneungGame game)
        {
            _admissionSession.FinishArea(area, game?.Score);
            bool last = _admissionSession.Phase == AdmissionPhase.ExamResult;
            if (last)
            {
                GrantAll(AchievementJudge.Suneung(_admissionSession.Exam.Grade)); // 수능 S (ACH-10, 결정 32)
            }

            SaveLifeIfAllowed();
            ExamOutcomeData outcome = _admissionPresenter.ExamOutcome(area, game);
            outcome.Next = () => Guarded(last ? ShowExamResult : (Action)ShowExamArea);
            _suneungPlay.ShowOutcome(outcome);
        }
    }
}
