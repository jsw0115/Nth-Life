using System.Collections.Generic;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>면접관이 물어볼 만한 살아온 기록이에요 (게시판 10). 없는 기록은 null이나 0이에요.</summary>
    public sealed class LifeRecord
    {
        /// <summary>4년제 대학의 전공 이름.</summary>
        public string Major { get; set; }

        /// <summary>마지막 휴학의 이름 ("워킹홀리데이"). 병역은 묻지 않아요.</summary>
        public string Leave { get; set; }

        /// <summary>인턴을 했는지.</summary>
        public bool InternDone { get; set; }

        /// <summary>자격증 수.</summary>
        public int Certificates { get; set; }

        /// <summary>학교를 다니며 가장 많이 고른 활동.</summary>
        public string Activity { get; set; }

        /// <summary>그 활동을 고른 수.</summary>
        public int ActivityCount { get; set; }
    }

    /// <summary>
    /// 면접의 첫 질문이에요. 살아온 기록 가운데 하나를 골라 묻고, 기록이 없으면 학교생활을 물어요 (게시판 10). 보기와 점수는
    /// 은행의 성향 문항과 같은 방식이에요 (+3/−2, 결정 253). 문구는 모두 초안이에요.
    /// </summary>
    public static class RecordQuestions
    {
        /// <summary>기록이 없을 때 묻는 문항의 id.</summary>
        public const string MemoryId = "record_memory";

        /// <summary>기록 하나를 골라 그 회사의 보기 수에 맞춘 문항으로 만들어요.</summary>
        public static QuizItem Item(LifeRecord record, Company company, IRandom random)
        {
            int options = HiringRules.OptionCount(company.Grade);
            return InterviewSession.BuildStyle(Pick(record, random), company.Style, options, random);
        }

        /// <summary>있는 기록 가운데 하나를 무작위로 골라요.</summary>
        public static QuizQuestionData Pick(LifeRecord record, IRandom random)
        {
            var questions = new List<QuizQuestionData>();
            AddSchool(questions, record);
            AddActivity(questions, record);
            AddWork(questions, record);
            return questions.Count > 0 ? questions[random.Next(questions.Count)] : Memory();
        }

        private static void AddSchool(List<QuizQuestionData> questions, LifeRecord record)
        {
            if (record.Major != null)
            {
                questions.Add(Question("record_major", $"{record.Major} 전공이시네요. 대학 공부에서 무엇이 가장 기억에 남나요?",
                    "남들이 피하는 어려운 과제를 골라 본 일", "조원들과 역할을 나눠 발표를 준비한 일",
                    "학기마다 세운 계획대로 공부한 일", "학교 앞 맛집을 모두 가 본 일", "공강 시간마다 낮잠을 잔 일"));
            }

            if (record.Leave != null)
            {
                questions.Add(Question("record_leave", $"대학 때 {record.Leave} 기록이 있네요. 그때 무엇을 얻었나요?",
                    "처음 하는 일에 먼저 부딪혀 보는 용기", "낯선 사람들과 어울려 지내는 법",
                    "혼자서도 하루 계획을 지키는 습관", "늦잠을 오래 자는 요령", "딱히 떠오르는 것이 없다"));
            }
        }

        private static void AddActivity(List<QuizQuestionData> questions, LifeRecord record)
        {
            if (record.Activity != null)
            {
                questions.Add(Question("record_activity",
                    $"학교 때 고른 활동 가운데 '{record.Activity}' {record.ActivityCount}번이 눈에 띄어요. 이유가 있나요?",
                    "할 때마다 더 어려운 목표를 세우는 재미", "같이 하는 사람들과 손발이 맞는 즐거움",
                    "꾸준히 하면 조금씩 느는 보람", "다른 것을 고르기 귀찮아서", "특별한 이유는 없다"));
            }
        }

        private static void AddWork(List<QuizQuestionData> questions, LifeRecord record)
        {
            if (record.InternDone)
            {
                questions.Add(Question("record_intern", "인턴을 해 보셨네요. 거기서 무엇을 배웠나요?",
                    "새로운 방법을 먼저 제안해 보는 태도", "모르는 것을 묻고 서로 돕는 법",
                    "맡은 일을 순서대로 빠짐없이 마치는 법", "회사 근처 맛집의 위치", "일하는 척하는 요령"));
            }

            if (record.Certificates > 0)
            {
                questions.Add(Question("record_certificate", $"자격증 {record.Certificates}개가 있네요. 어떻게 준비했나요?",
                    "가장 어려운 단원부터 풀어 봤다", "같이 공부할 사람을 모아 서로 가르쳤다",
                    "날마다 같은 시간에 조금씩 공부했다", "시험 전날 책을 처음 폈다", "운에 맡기고 찍었다"));
            }
        }

        private static QuizQuestionData Memory() => Question(MemoryId, "학교생활에서 가장 기억나는 일은 무엇인가요?",
            "처음 해 보는 일에 나섰던 날", "친구들과 힘을 모아 행사를 준비한 날", "하루도 빠지지 않고 학교에 간 것",
            "급식이 맛있었던 날", "잘 기억나지 않는다");

        // 보기 차례는 challenge, cooperation, stability, none, none이에요. 낼 때 섞어요.
        private static QuizQuestionData Question(string id, string text, params string[] answers)
        {
            string[] styles = { "challenge", "cooperation", "stability", "none", "none" };
            var question = new QuizQuestionData { id = id, text = text, answers = new StyleAnswerData[styles.Length] };
            for (int i = 0; i < styles.Length; i++)
            {
                question.answers[i] = new StyleAnswerData { text = answers[i], style = styles[i] };
            }

            return question;
        }
    }
}
