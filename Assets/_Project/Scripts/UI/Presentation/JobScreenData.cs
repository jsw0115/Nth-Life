using System;
using System.Collections.Generic;
using NthLife.Characters;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>진로 선택지 하나 (SCR-35).</summary>
    public sealed class CareerOptionData
    {
        /// <summary>진로.</summary>
        public Career Career { get; set; }
        /// <summary>한 줄 글자 ("개발자 · 코딩 테스트를 봐요").</summary>
        public string Label { get; set; } = string.Empty;
        /// <summary>눌렀을 때.</summary>
        public Action Pick { get; set; } = () => { };
    }

    /// <summary>SCR-35 진로 고르기. 취준 해를 시작할 때마다 나와요 (취업 설계 4-3).</summary>
    public sealed class CareerPickScreenData
    {
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>제목.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>고를 수 있는 진로.</summary>
        public List<CareerOptionData> Options { get; set; } = new List<CareerOptionData>();
        /// <summary>아직 못 고르는 직업과 여는 조건 ("연구원 · 준비 중이에요", 게시판 13).</summary>
        public List<string> Locked { get; set; } = new List<string>();
        /// <summary>지금 병역을 갈 수 있는지 (해 시작의 남성 미필, R2).</summary>
        public bool CanServe { get; set; }
        /// <summary>[병역 가기] 글자.</summary>
        public string ServeLabel { get; set; } = string.Empty;
        /// <summary>병역을 갈 때.</summary>
        public Action Serve { get; set; } = () => { };
    }

    /// <summary>회사 카드 하나 (SCR-36). 성향 이름은 담지 않아요 (결정 134).</summary>
    public sealed class CompanyCardData
    {
        /// <summary>회사 등급 (S~E).</summary>
        public string Grade { get; set; } = string.Empty;
        /// <summary>"{이름} · {종류}".</summary>
        public string Line { get; set; } = string.Empty;
        /// <summary>소개 힌트 문구.</summary>
        public string Hint { get; set; } = string.Empty;
        /// <summary>"합격률 37%".</summary>
        public string RateText { get; set; } = string.Empty;
        public string PayText { get; set; } = string.Empty;
        public string RateDetail { get; set; } = string.Empty;
        /// <summary>지원할 수 있는지.</summary>
        public bool Open { get; set; }
        /// <summary>못 고르는 이유 (잠김, 이번 시즌 지원함). 고를 수 있으면 빈 글자.</summary>
        public string Notice { get; set; } = string.Empty;
        /// <summary>지원할 때.</summary>
        public Action Apply { get; set; } = () => { };
    }

    /// <summary>SCR-36 회사 고르기.</summary>
    public sealed class CompanyPickScreenData
    {
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>제목.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>회사 6곳 (S~E).</summary>
        public List<CompanyCardData> Cards { get; set; } = new List<CompanyCardData>();
        /// <summary>"정장 사기 · 20만 원 · 합격률 +1%p" (게시판 11).</summary>
        public string SuitLabel { get; set; } = string.Empty;
        /// <summary>지금 살 수 있는지 (아직 없고 돈이 돼요).</summary>
        public bool CanBuySuit { get; set; }
        /// <summary>정장을 살 때.</summary>
        public Action BuySuit { get; set; } = () => { };
        /// <summary>[다음 해로] 글자.</summary>
        public string NextLabel { get; set; } = string.Empty;
        /// <summary>이번 시즌을 끝낼 때.</summary>
        public Action NextYear { get; set; } = () => { };
    }

    /// <summary>SCR-15 코딩 테스트·SCR-14 면접의 문항 한 개. 시간 제한은 없어요.</summary>
    public sealed class QuizScreenData
    {
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>"코딩 테스트 3/10", "큰별그룹 면접 2/5".</summary>
        public string Header { get; set; } = string.Empty;
        /// <summary>문항 글자 (코드 블록을 뺀 부분).</summary>
        public string Question { get; set; } = string.Empty;
        /// <summary>코드 블록 (```로 감싼 부분). 없으면 빈 글자.</summary>
        public string Code { get; set; } = string.Empty;
        /// <summary>보기 (회사 등급의 선택지 수).</summary>
        public List<string> Options { get; set; } = new List<string>();
        /// <summary>정정당당 문구.</summary>
        public string Notice { get; set; } = string.Empty;
        /// <summary>보기 번호로 답할 때.</summary>
        public Action<int> Answer { get; set; } = index => { };
        /// <summary>지운 보기 번호들. 화면에 그리지 않아요 (게시판 9).</summary>
        public IReadOnlyList<int> Removed { get; set; } = new int[0];
        /// <summary>[보기 지우기] 글자. 빈 글자면 버튼이 없어요.</summary>
        public string HelpLabel { get; set; } = string.Empty;
        /// <summary>보기를 지울 때.</summary>
        public Action Help { get; set; }
        /// <summary>정답을 보여 주는 중인지. 그동안은 보기를 누를 수 없고 [다음]이 나와요.</summary>
        public bool Revealed { get; set; }
        /// <summary>고른 보기 번호 (정답을 보여 줄 때만).</summary>
        public int Picked { get; set; }
        /// <summary>정답 보기 번호 (정답을 보여 줄 때만).</summary>
        public int CorrectOption { get; set; }
        /// <summary>한 줄 해설. 빈 글자면 줄이 없어요.</summary>
        public string Explanation { get; set; } = string.Empty;
        /// <summary>[다음]을 누를 때.</summary>
        public Action Next { get; set; }
        /// <summary>면접관. 면접이 아니면(코딩 테스트, 승진 시험) null이에요 (게시판 10).</summary>
        public InterviewerData Interviewer { get; set; }
        /// <summary>정장을 입고 보는 면접이면 그 사람의 생김새, 아니면 null (게시판 11).</summary>
        public Appearance SuitLook { get; set; }
        /// <summary>정장을 입는 사람의 성별.</summary>
        public string SuitGender { get; set; }
    }

    /// <summary>면접관 한 사람이에요 (게시판 10).</summary>
    public sealed class InterviewerData
    {
        /// <summary>회사 이름. 얼굴을 정하는 씨앗이라 같은 회사는 늘 같은 사람이에요.</summary>
        public string Company { get; set; } = string.Empty;
        /// <summary>질문 앞에 하는 말. 회사 분위기에 따라 말투가 달라요.</summary>
        public string Line { get; set; } = string.Empty;
    }

    /// <summary>코딩 테스트 결과·면접 결과.</summary>
    public sealed class ApplyResultScreenData
    {
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>회사 이름.</summary>
        public string Headline { get; set; } = string.Empty;
        /// <summary>큰 글자.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>합격률 줄.</summary>
        public List<string> Lines { get; set; } = new List<string>();
        /// <summary>주 버튼 글자.</summary>
        public string PrimaryLabel { get; set; } = string.Empty;
        /// <summary>주 버튼.</summary>
        public Action Primary { get; set; } = () => { };
        /// <summary>보조 버튼 글자. 빈 글자면 버튼을 감춰요.</summary>
        public string SecondaryLabel { get; set; } = string.Empty;
        /// <summary>보조 버튼.</summary>
        public Action Secondary { get; set; } = () => { };
    }

    /// <summary>SCR-37 입사.</summary>
    public sealed class HireScreenData
    {
        /// <summary>축하 화면의 캐릭터를 지금 모습으로 입혀요. 비면 캐릭터 없이 보여 줘요 (게시판 16).</summary>
        public Action<CharacterRig> Dress { get; set; }
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>제목.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>회사 이름, 직급, 월급, 입사 나이, 학자금 대출 잔액.</summary>
        public List<string> Lines { get; set; } = new List<string>();
        /// <summary>[출근하기] 글자.</summary>
        public string StartLabel { get; set; } = string.Empty;
        /// <summary>출근할 때.</summary>
        public Action Start { get; set; } = () => { };
    }
}
