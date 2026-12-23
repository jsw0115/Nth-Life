using System;

namespace NthLife.DataModels
{
    /// <summary>
    /// 수능 미니게임 자료 한 묶음이에요 (Assets/_Project/Data/QuizBank/v1/suneung_*.json, 결정 241, 게시판 14).
    /// 필드 이름은 JSON 그대로예요. 과목마다 쓰는 필드가 달라서, 없는 필드는 기본값으로 남아요.
    /// </summary>
    [Serializable]
    public sealed class SuneungBankData
    {
        /// <summary>묶음 이름 (suneung_korean, suneung_math, suneung_english, suneung_inquiry).</summary>
        public string bank = "";
        /// <summary>문항.</summary>
        public SuneungQuestionData[] questions = new SuneungQuestionData[0];
    }

    /// <summary>수능 문항 한 개예요. 국어·수학은 text·options, 영어는 word·meaning, 탐구는 target·others를 써요.</summary>
    [Serializable]
    public sealed class SuneungQuestionData
    {
        /// <summary>고유 번호.</summary>
        public string id = "";
        /// <summary>난이도: easy, normal, hard (탐구에는 없어요).</summary>
        public string difficulty = "";
        /// <summary>문제 본문 (국어·수학).</summary>
        public string text = "";
        /// <summary>보기 4개 (국어·수학).</summary>
        public string[] options = new string[0];
        /// <summary>정답 보기 번호 (국어·수학).</summary>
        public int answer_index;
        /// <summary>영어 낱말. 그림 이름도 이거예요.</summary>
        public string word = "";
        /// <summary>영어 낱말의 뜻.</summary>
        public string meaning = "";
        /// <summary>찾을 그림 (탐구).</summary>
        public string target = "";
        /// <summary>섞여 나오는 다른 그림 3개 (탐구).</summary>
        public string[] others = new string[0];
    }
}
