using System;
using System.Collections.Generic;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>진로 성향 카드 하나.</summary>
    public sealed class TrackCardData
    {
        /// <summary>성향 키 (science, humanities, arts).</summary>
        public string Key { get; set; } = string.Empty;
        /// <summary>이름 ("이과").</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>한 줄 설명.</summary>
        public string Description { get; set; } = string.Empty;
        /// <summary>가장 높은 능력치로 정한 추천인지.</summary>
        public bool Recommended { get; set; }
        /// <summary>눌렀을 때.</summary>
        public Action Pick { get; set; } = () => { };
    }

    /// <summary>진로 성향 고르기 (수능 선택과목 자리).</summary>
    public sealed class TrackPickScreenData
    {
        /// <summary>제목 (게시판 45·83-2).</summary>
        public string Title { get; set; } = "고3 겨울 · 수능을 준비해요";
        /// <summary>부제.</summary>
        public string Subtitle { get; set; } = "어느 쪽으로 준비할지 골라요";
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>카드 3개. 취업학교는 [바로 취업]까지 4개예요 (게시판 82).</summary>
        public List<TrackCardData> Tracks { get; set; } = new List<TrackCardData>();
    }

    /// <summary>수능 영역 하나를 시작하기 전의 규칙 카드 (게시판 14).</summary>
    public sealed class ExamAreaScreenData
    {
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>"수능 1교시 · 국어".</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>놀이 규칙 한두 줄.</summary>
        public string Rule { get; set; } = string.Empty;
        /// <summary>끝낸 영역의 점수 ("끝낸 영역: 국어 52점"). 없으면 빈 글자예요.</summary>
        public string DoneText { get; set; } = string.Empty;
        /// <summary>마지막 기회라는 한 줄. 아니면 빈 글자예요.</summary>
        public string LastChanceText { get; set; } = string.Empty;
        /// <summary>정정당당 문구.</summary>
        public string Notice { get; set; } = string.Empty;
        /// <summary>놀이를 새로 만들어요 (true면 시간 제한 없는 방식).</summary>
        public Func<bool, SuneungGame> NewGame { get; set; }
        /// <summary>[맡기기]를 눌렀을 때.</summary>
        public Action Delegate { get; set; } = () => { };
        /// <summary>놀이가 끝났을 때. 한 번만 와요.</summary>
        public Action<SuneungGame> Finish { get; set; } = game => { };
    }

    /// <summary>수능 영역 하나를 끝낸 뒤의 채점 카드 (게시판 14).</summary>
    public sealed class ExamOutcomeData
    {
        /// <summary>"국어 52점".</summary>
        public string Headline { get; set; } = string.Empty;
        /// <summary>점수가 나온 까닭.</summary>
        public string Detail { get; set; } = string.Empty;
        /// <summary>버튼 글자.</summary>
        public string ButtonLabel { get; set; } = string.Empty;
        /// <summary>버튼을 눌렀을 때.</summary>
        public Action Next { get; set; } = () => { };
    }

    /// <summary>수능 영역 한 줄.</summary>
    public sealed class ExamAreaLine
    {
        /// <summary>영역 이름.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>영역 점수.</summary>
        public int Score { get; set; }
        /// <summary>점수 계산 비중 글자 ("비중 ×1.5").</summary>
        public string Weight { get; set; } = string.Empty;
    }

    /// <summary>수능 결과 (화면 명세 SCR-12).</summary>
    public sealed class ExamResultScreenData
    {
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>정정당당 문구.</summary>
        public string Notice { get; set; } = string.Empty;
        /// <summary>고른 진로 성향 이름.</summary>
        public string TrackName { get; set; } = string.Empty;
        /// <summary>영역 4개.</summary>
        public List<ExamAreaLine> Areas { get; set; } = new List<ExamAreaLine>();
        /// <summary>수능 점수 글자 ("수능 점수 47.5점 / 100점").</summary>
        public string ScoreText { get; set; } = string.Empty;
        /// <summary>수능 등급 ("B").</summary>
        public string Grade { get; set; } = string.Empty;
        /// <summary>등급 기준 한 줄 (게시판 14).</summary>
        public string CutText { get; set; } = string.Empty;
        /// <summary>실기와 예체능 지원 점수 (게시판 81). 예체능 성향이 아니면 빈 글자예요.</summary>
        public string PracticalText { get; set; } = string.Empty;
        /// <summary>고교 동안 가장 많이 오른 능력 (게시판 14). 오른 것이 없으면 빈 글자예요.</summary>
        public string GrowthText { get; set; } = string.Empty;
        /// <summary>소꿉친구 라이벌의 수능과 나와의 차이. 라이벌이 없으면 빈 글자예요.</summary>
        public string RivalText { get; set; } = string.Empty;
    }

    /// <summary>지원 가능한 대학 한 줄.</summary>
    public sealed class UniversityRowData
    {
        /// <summary>대학 이름.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>등급 글자 ("B급").</summary>
        public string GradeText { get; set; } = string.Empty;
        /// <summary>합격률 글자 ("합격률 63%").</summary>
        public string OddsText { get; set; } = string.Empty;
        /// <summary>학과 면접의 문항 수와 보기 수 ("면접 4문항 · 보기 4개").</summary>
        public string InterviewText { get; set; } = string.Empty;
        /// <summary>눌렀을 때 (지원).</summary>
        public Action Pick { get; set; } = () => { };
    }

    /// <summary>전공 카드 하나.</summary>
    public sealed class MajorCardData
    {
        /// <summary>전공 이름.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>이 전공으로 지원할 때의 등급 글자 ("B급").</summary>
        public string GradeText { get; set; } = string.Empty;
        /// <summary>지원 점수 계산 (게시판 81). 수능만 보는 전공은 빈 글자예요.</summary>
        public string ScoreText { get; set; } = string.Empty;
        /// <summary>대입 가산 글자 ("과학고 가산 +3%p"). 없으면 빈 글자.</summary>
        public string BonusText { get; set; } = string.Empty;
        /// <summary>지원할 수 있는 대학.</summary>
        public List<UniversityRowData> Universities { get; set; } = new List<UniversityRowData>();
    }

    /// <summary>전공·대학 고르기 (화면 명세 SCR-13·30).</summary>
    public sealed class PathPickScreenData
    {
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>내 수능 등급 안내 ("내 수능 등급 B · 점수 41.2").</summary>
        public string GradeText { get; set; } = string.Empty;
        /// <summary>전공 4개.</summary>
        public List<MajorCardData> Majors { get; set; } = new List<MajorCardData>();
        /// <summary>전문대 안내 ("전문대(가칭) · 합격률 85%").</summary>
        public string JuniorText { get; set; } = string.Empty;
        /// <summary>전문대에 아직 지원할 수 있는지. 떨어지면 재수 전까지 닫혀요.</summary>
        public bool JuniorOpen { get; set; } = true;
        /// <summary>재수 횟수와 학원비 안내. 전문대 안내 아랫줄이에요 (결정 728·729).</summary>
        public string RetakeText { get; set; } = string.Empty;
        /// <summary>재수할 수 있는지. 두 번을 다 쓰면 [재수]가 사라져요.</summary>
        public bool CanRetake { get; set; } = true;
        /// <summary>전문대에 지원할 때.</summary>
        public Action Junior { get; set; } = () => { };
    }

    /// <summary>입학 결과.</summary>
    public sealed class EnrollResultScreenData
    {
        /// <summary>축하 화면의 캐릭터를 지금 모습으로 입혀요. 비면 캐릭터 없이 보여 줘요 (게시판 16).</summary>
        public Action<CharacterRig> Dress { get; set; }
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>윗줄 ("합격!", "진학 안 함").</summary>
        public string Headline { get; set; } = string.Empty;
        /// <summary>큰 글자 (대학과 전공).</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>설명 줄.</summary>
        public List<string> Lines { get; set; } = new List<string>();
    }
}
