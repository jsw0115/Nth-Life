using System;
using System.Collections.Generic;

namespace NthLife.DataModels
{
    /// <summary>
    /// 취업 준비 세션 상태예요 (<c>life.job</c>, Task 3b). 회사 표는 데이터에서 다시 읽고,
    /// 보기 거르기는 되살릴 때 다시 붙여요 (S14).
    /// </summary>
    [Serializable]
    public sealed class JobSaveData
    {
        /// <summary>단계 (<c>JobPhase</c>).</summary>
        public int phase;
        /// <summary>진로를 한 번이라도 골랐는지.</summary>
        public bool has_career;
        /// <summary>고른 진로 (<c>Career</c>).</summary>
        public int career;
        /// <summary>학력 (<c>Education</c>).</summary>
        public int education;
        /// <summary>대학 등급 (고졸은 빈 글자).</summary>
        public string university_grade = "";
        /// <summary>시작한 취업 준비 해 수.</summary>
        public int prep_years;
        /// <summary>자격증 진행도.</summary>
        public int certificate_progress;
        /// <summary>딴 자격증 수.</summary>
        public int certificates;
        /// <summary>코딩 연습 단계.</summary>
        public int practice_level;
        /// <summary>면접 공부가 쌓여 있는지.</summary>
        public bool interview_study_pending;
        /// <summary>정장이 있는지.</summary>
        public bool has_suit;
        /// <summary>인턴을 마쳤는지.</summary>
        public bool intern_done;
        /// <summary>이 판에서 이미 복무했는지 (<c>_servedHere</c>).</summary>
        public bool served_here;
        /// <summary>칸 알림·거르기가 붙어 있었는지 (<c>_attached</c>).</summary>
        public bool attached;
        /// <summary>연습 칸 이월 (<c>_practiceCarry</c>, S11).</summary>
        public int practice_carry;
        /// <summary>자격증 칸 이월 (<c>_certificateCarry</c>, S11).</summary>
        public int certificate_carry;
        /// <summary>가게를 연 적이 있는 판인지예요 (게시판 13).</summary>
        public bool shop_had;
        /// <summary>사직 전 진로(<c>Career</c>) + 1이에요 (결정 703). 0이면 <c>career</c>가 그 진로예요.</summary>
        public int resigned_career;
        /// <summary>지원 시즌.</summary>
        public JobSeasonSaveData season = new JobSeasonSaveData();
        /// <summary>최근에 낸 시험 문항 id들, 오래된 것부터. 옛 세이브는 빈 목록이에요 (게시판 51).</summary>
        public List<string> recent_questions = new List<string>();
    }

    /// <summary>
    /// 지원 시즌 상태예요 (<c>life.job.season</c>). 회사 제안은 <c>Offers()</c>가 다시 계산해서 안 담아요.
    /// 이직 시즌이면 <c>current</c>를 비워 저장해요 (S12).
    /// </summary>
    [Serializable]
    public sealed class JobSeasonSaveData
    {
        /// <summary>이번 시즌에 지원한 회사 (<c>_appliedThisSeason</c>, 등급 글자).</summary>
        public List<string> applied_this_season = new List<string>();
        /// <summary>진행 중인 지원이 있는지.</summary>
        public bool has_current;
        /// <summary>진행 중인 지원 (<c>Current</c>).</summary>
        public JobApplicationSaveData current = new JobApplicationSaveData();
        /// <summary>입사한 회사가 있는지 (<c>HiredCompany</c>).</summary>
        public bool has_hired_company;
        /// <summary>입사한 회사 등급.</summary>
        public string hired_company_grade = "";
        /// <summary>입사 기록이 있는지 (<c>Hire</c>).</summary>
        public bool has_hire;
        /// <summary>입사 기록.</summary>
        public HireRecordSaveData hire = new HireRecordSaveData();
        /// <summary>첫 입사 기록이 있는지 (<c>FirstHire</c>).</summary>
        public bool has_first_hire;
        /// <summary>첫 입사 기록.</summary>
        public HireRecordSaveData first_hire = new HireRecordSaveData();
        /// <summary>이직 시즌인지.</summary>
        public bool is_transfer;
        /// <summary>진로를 고정했는지.</summary>
        public bool career_fixed;
        /// <summary>진로 경력 해 수.</summary>
        public int career_years;
        /// <summary>지금 다니는 회사 등급 (<c>_currentGrade</c>, 없으면 빈 글자).</summary>
        public string current_grade = "";
    }

    /// <summary>진행 중인 지원 한 건이에요 (<c>JobApplication</c>).</summary>
    [Serializable]
    public sealed class JobApplicationSaveData
    {
        /// <summary>회사 등급 (<c>Company.Grade</c>).</summary>
        public string company_grade = "";
        /// <summary>표시 합격률.</summary>
        public int shown_rate;
        /// <summary>코딩 테스트 점수 (<c>int?</c>, 없으면 -1, S15).</summary>
        public int coding_score = -1;
        /// <summary>코딩 테스트가 있는지.</summary>
        public bool has_coding_test;
        /// <summary>코딩 테스트 문항 (S16).</summary>
        public QuizSaveData coding_test = new QuizSaveData();
        /// <summary>면접이 있는지.</summary>
        public bool has_interview;
        /// <summary>면접 문항 (S16).</summary>
        public QuizSaveData interview = new QuizSaveData();
    }

    /// <summary>입사 기록이에요 (<c>HireRecord</c> 9개 값).</summary>
    [Serializable]
    public sealed class HireRecordSaveData
    {
        /// <summary>회사 등급.</summary>
        public string company_grade = "";
        /// <summary>회사 이름.</summary>
        public string company_name = "";
        /// <summary>직급.</summary>
        public string rank = "";
        /// <summary>월급.</summary>
        public int monthly_pay;
        /// <summary>입사 나이.</summary>
        public int age_at_hire;
        /// <summary>학력 (<c>Education</c>).</summary>
        public int education;
        /// <summary>진로 (<c>Career</c>).</summary>
        public int career;
        /// <summary>첫 승진까지 해 수.</summary>
        public int first_promotion_years;
        /// <summary>찍어 둔 남은 빚.</summary>
        public int loan_balance;
    }

    /// <summary>
    /// 시험 문항 세션이에요 (<c>InterviewSession</c>). 오답 보기를 무작위로 섞어서 문항 그대로 저장하고
    /// 되살릴 때 <c>QuizBank</c>를 쓰지 않아요 (S16, 결정 386).
    /// </summary>
    [Serializable]
    public sealed class QuizSaveData
    {
        /// <summary>문항 목록 (<c>QuizItem</c>).</summary>
        public List<QuizItemSaveData> items = new List<QuizItemSaveData>();
        /// <summary>회사 성향 (<c>_companyStyle</c>, 없으면 빈 글자).</summary>
        public string company_style = "";
        /// <summary>지금 풀 문항 번호.</summary>
        public int index;
        /// <summary>맞은 수.</summary>
        public int correct_count;
        /// <summary>아는 문제를 맞힌 수 (<c>AnswerTally.KnownRight</c>).</summary>
        public int known_right;
        /// <summary>아는 문제를 틀린 수.</summary>
        public int known_wrong;
        /// <summary>성향이 맞은 수.</summary>
        public int style_match;
        /// <summary>성향이 안 맞은 수.</summary>
        public int style_miss;
        /// <summary>남은 보기 지우기 수. 옛 세이브는 0번이에요 (게시판 9).</summary>
        public int helps_left;
        /// <summary>바로 앞 문항의 정답을 보여 주는 중인지. 옛 세이브는 아니에요 (게시판 9).</summary>
        public bool revealed;
        /// <summary>정답을 보여 주는 문항에서 고른 보기 번호. revealed일 때만 써요.</summary>
        public int picked;
    }

    /// <summary>시험 문항 한 개예요 (<c>QuizItem</c>).</summary>
    [Serializable]
    public sealed class QuizItemSaveData
    {
        /// <summary>문항 id.</summary>
        public string question_id = "";
        /// <summary>문제 글.</summary>
        public string text = "";
        /// <summary>보기들 (섞인 차례 그대로).</summary>
        public List<string> options = new List<string>();
        /// <summary>정답 번호 (성향 문항은 -1).</summary>
        public int answer_index = -1;
        /// <summary>보기별 성향 (성향 문항만, 아니면 빈 목록).</summary>
        public List<string> styles = new List<string>();
        /// <summary>한 줄 해설 (없으면 빈 글자).</summary>
        public string explanation = "";
        /// <summary>지운 보기 번호들. 옛 세이브는 빈 목록이에요 (게시판 9).</summary>
        public List<int> removed = new List<int>();
    }
}
