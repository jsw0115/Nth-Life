using System;

namespace NthLife.DataModels
{
    /// <summary>
    /// 문제 은행 JSON 한 묶음이에요 (Assets/_Project/Data/QuizBank/v1/, 결정 259~264).
    /// 필드 이름은 JSON 그대로예요. JSON에 없는 필드는 기본값으로 남아요.
    /// </summary>
    [Serializable]
    public sealed class QuizBankData
    {
        /// <summary>묶음 이름 (exam, job_interview, company_interview, style_interview).</summary>
        public string bank = "";
        /// <summary>분야 (developer, office, company, style).</summary>
        public string field = "";
        /// <summary>은행 버전.</summary>
        public int version;
        /// <summary>문항.</summary>
        public QuizQuestionData[] questions = new QuizQuestionData[0];
    }

    /// <summary>
    /// 문항 한 개예요. 정답형은 options·answer_index, 성향형은 answers를 써요.
    /// </summary>
    [Serializable]
    public sealed class QuizQuestionData
    {
        /// <summary>고유 번호.</summary>
        public string id = "";
        /// <summary>진로: developer, office, any (회사 특화 문항에는 없어요).</summary>
        public string career = "";
        /// <summary>회사 등급 S~E (회사 특화 문항에만 있어요).</summary>
        public string company = "";
        /// <summary>난이도: easy, normal, hard (성향 문항에는 없어요).</summary>
        public string difficulty = "";
        /// <summary>문제 본문.</summary>
        public string text = "";
        /// <summary>보기 (정답형). 5개예요.</summary>
        public string[] options = new string[0];
        /// <summary>정답 보기 번호 (정답형).</summary>
        public int answer_index;
        /// <summary>보기와 성향 (성향형). 5개예요.</summary>
        public StyleAnswerData[] answers = new StyleAnswerData[0];
        /// <summary>한 줄 해설. 없으면 빈 글자이고 화면이 해설 줄을 보여 주지 않아요 (게시판 9).</summary>
        public string explanation = "";
        /// <summary>같은 틀에서 나온 문항을 묶는 이름. 없으면 빈 글자예요 (게시판 51).</summary>
        public string template = "";
    }

    /// <summary>성향형 보기 한 개예요.</summary>
    [Serializable]
    public sealed class StyleAnswerData
    {
        /// <summary>보기 글자.</summary>
        public string text = "";
        /// <summary>성향: challenge, cooperation, stability, none.</summary>
        public string style = "";
    }
}
