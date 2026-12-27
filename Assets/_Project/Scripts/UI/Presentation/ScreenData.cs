using System;
using System.Collections.Generic;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>게이지 한 줄의 표시 값.</summary>
    public sealed class GaugeLine
    {
        /// <summary>이름.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>값.</summary>
        public int Value { get; set; }
        /// <summary>막대 색.</summary>
        public Color Color { get; set; }
        /// <summary>경고인지.</summary>
        public bool Warning { get; set; }
        /// <summary>상한이 늘었으면 그 값 (병역 뒤 110, 게시판 71). 아니면 0.</summary>
        public int Max { get; set; }
    }

    /// <summary>위쪽 칩 줄 (나이·형편·돈).</summary>
    public sealed class HudData
    {
        /// <summary>"14세 · 중2 · 2학기".</summary>
        public string Time { get; set; } = string.Empty;
        /// <summary>형편 0~4.</summary>
        public int Tier { get; set; }
        /// <summary>가진 돈.</summary>
        public long Money { get; set; }
        /// <summary>형편 칩에 형편 이름 대신 보일 글자. 비어 있으면 형편 이름이에요 (직장 단계는 이동 수단, 결정 407).</summary>
        public string TierText { get; set; } = string.Empty;
        /// <summary>시간 칩을 눌러 회사 카드를 열 수 있는지. 직장 재직 중 마을 화면에서만 true예요 (결정 412).</summary>
        public bool TimeTappable { get; set; }
    }

    /// <summary>입원·휴직 안내 팝업(POP-01)에 보여 줄 글자예요. 경고가 비어 있으면 경고 줄을 감춰요.</summary>
    public sealed class LeaveNoticeData
    {
        /// <summary>제목 ("입원했어요", "쓰러져서 휴직해요").</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>제목 아래 한 줄 ("이번 학기는 쉬어요").</summary>
        public string Subtitle { get; set; } = string.Empty;
        /// <summary>회복량 글자 ("체력 +30").</summary>
        public List<string> Recovery { get; set; } = new List<string>();
        /// <summary>경고 줄. 비어 있으면 감춰요.</summary>
        public string Warning { get; set; } = string.Empty;
    }

    /// <summary>SCR-02 학년.</summary>
    public sealed class GradeScreenData
    {
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>캐릭터 그림 이름 ("female_middle"). 모르면 null.</summary>
        public string CharacterKey { get; set; }
        /// <summary>성별. 모르면 null.</summary>
        public string Gender { get; set; }
        /// <summary>단계 (elementary, middle, high).</summary>
        public string Stage { get; set; } = string.Empty;
        /// <summary>고교 계열. 없으면 null.</summary>
        public string Track { get; set; }
        /// <summary>대학 단계인지 (마을 버튼 이름이 "대학", "도서관"으로 바뀌어요).</summary>
        public bool Campus { get; set; }
        /// <summary>마을 버튼 이름을 고르는 단계 ("high", "university", "jobprep"). 그림 단계(Stage)와 따로예요.</summary>
        public string TownStage { get; set; } = "high";

        /// <summary>장사 중인 가게 주인이면 늘 닫히는 직장 버튼을 감춰요.</summary>
        public bool ShopOwner { get; set; }
        /// <summary>사는 집. 집 장면이 이 값을 따라요 (게시판 56).</summary>
        public HomeStage Home { get; set; } = HomeStage.Parents;
        /// <summary>생존 게이지 3개.</summary>
        public List<GaugeLine> Survival { get; set; } = new List<GaugeLine>();
        /// <summary>능력치 게이지 6개.</summary>
        public List<GaugeLine> Abilities { get; set; } = new List<GaugeLine>();
        /// <summary>경고 기준 안내 ("하나라도 30 미만이면 경고").</summary>
        public string WarningHint { get; set; } = string.Empty;
        /// <summary>재능 표시를 할지.</summary>
        public bool Talent { get; set; }
        /// <summary>성향 막대를 보일지 (중학교부터).</summary>
        public bool ShowTendency { get; set; }
        /// <summary>성향 막대 위치 0(모범생)~1(자유로운 영혼).</summary>
        public float TendencyPosition { get; set; } = 0.5f;
        /// <summary>성향 꼬리표 글자.</summary>
        public string TendencyLabel { get; set; } = string.Empty;
        /// <summary>올해 쓴 칸 수.</summary>
        public int SlotsUsed { get; set; }
        /// <summary>1년 칸 수.</summary>
        public int SlotsPerYear { get; set; } = 4;
        /// <summary>아래 버튼 글자. 빈 글자면 버튼을 감춰요 (고교 생활 보기에서만 "처음으로").</summary>
        public string ActionLabel { get; set; } = string.Empty;
    }

    /// <summary>SCR-03의 보기 카드.</summary>
    public sealed class ChoiceCardData
    {
        /// <summary>이름.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>계열 키 (study, play, arts, rest).</summary>
        public string CategoryKey { get; set; } = string.Empty;
        /// <summary>비용 글자.</summary>
        public string Cost { get; set; } = string.Empty;
        /// <summary>효과 글자 (배율 적용 값, 결정 97·113).</summary>
        public string Effect { get; set; } = string.Empty;
        /// <summary>고를 수 있는지.</summary>
        public bool Enabled { get; set; }
        /// <summary>강제 휴식 카드인지 (바탕을 붉게).</summary>
        public bool Warning { get; set; }
        /// <summary>눌렀을 때.</summary>
        public Action Pick { get; set; } = () => { };
    }

    /// <summary>SCR-03 선택.</summary>
    public sealed class ChoiceScreenData
    {
        /// <summary>제목 (단계에 맞춰요, 게시판 43).</summary>
        public string Title { get; set; } = "이번 학기엔 뭘 할까?";
        /// <summary>부제 (카드 수에 맞춰요, 게시판 43).</summary>
        public string Subtitle { get; set; } = "계열마다 하나씩, 셋 중 하나를 골라요";
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>생존 게이지 (용돈·자연 감소 뒤 값).</summary>
        public List<GaugeLine> Survival { get; set; } = new List<GaugeLine>();
        /// <summary>카드.</summary>
        public List<ChoiceCardData> Cards { get; set; } = new List<ChoiceCardData>();
        public string Footnote { get; set; } = string.Empty;
        /// <summary>지금 장소의 그림. 카드가 적어 자리가 남을 때만 보여요 (게시판 42). 없으면 null.</summary>
        public Sprite Scene { get; set; }
    }

    /// <summary>SCR-04의 바뀐 값 한 줄.</summary>
    public sealed class ChangeLine
    {
        /// <summary>이름.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>전 값 글자. 비어 있으면 바뀐 만큼만 보여요 (합격률).</summary>
        public string Before { get; set; } = string.Empty;
        /// <summary>후 값 글자.</summary>
        public string After { get; set; } = string.Empty;
        /// <summary>변화량.</summary>
        public long Delta { get; set; }
        /// <summary>변화량 글자.</summary>
        public string DeltaText { get; set; } = string.Empty;
    }

    /// <summary>SCR-04 선택 결과.</summary>
    public sealed class ResultScreenData
    {
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>고른 보기 이름 ("입원", "강제 휴식" 포함).</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>계열 키.</summary>
        public string CategoryKey { get; set; } = string.Empty;
        /// <summary>바뀐 값.</summary>
        public List<ChangeLine> Changes { get; set; } = new List<ChangeLine>();
        /// <summary>작은 글씨: 이번 칸 용돈·자연 감소.</summary>
        public string Footnote { get; set; } = string.Empty;
        /// <summary>쓰러짐 안내 (없으면 빈 글자).</summary>
        public string Notice { get; set; } = string.Empty;
    }

    /// <summary>SCR-05의 학교 카드.</summary>
    public sealed class SchoolCardData
    {
        /// <summary>학교 이름.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>이후 보너스 글자.</summary>
        public string Bonus { get; set; } = string.Empty;
        /// <summary>입학금 글자 ("입학금 1,500,000원").</summary>
        public string Condition { get; set; } = string.Empty;
        /// <summary>상태 글자 ("입학 가능", "돈 부족").</summary>
        public string State { get; set; } = string.Empty;
        /// <summary>고를 수 있는지 (입학금을 낼 수 있으면 true, 결정 316).</summary>
        public bool Eligible { get; set; }
        /// <summary>눌렀을 때.</summary>
        public Action Pick { get; set; } = () => { };
    }

    /// <summary>SCR-05 학교 고르기.</summary>
    public sealed class AdmissionScreenData
    {
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>학교 카드 5개.</summary>
        public List<SchoolCardData> Schools { get; set; } = new List<SchoolCardData>();
        /// <summary>[돌아가기]를 눌렀을 때. 없으면 버튼이 없어요 (다음 인생 학교 고르기만, 결정 523).</summary>
        public Action Back { get; set; }
    }

    /// <summary>SCR-06 결과.</summary>
    public sealed class FinalScreenData
    {
        /// <summary>윗줄 ("고교 졸업!", "인생 1막 종료").</summary>
        public string Headline { get; set; } = string.Empty;
        /// <summary>큰 글자 ("과학고 진학", "조기 종료").</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>보너스 글자.</summary>
        public string Bonus { get; set; } = string.Empty;
        /// <summary>회사 우대 안내 (없으면 빈 글자).</summary>
        public string Preferred { get; set; } = string.Empty;
        /// <summary>입학 줄 ("입학: B급 대학(가칭) 공대"). 조기 종료면 빈 글자.</summary>
        public string Enrollment { get; set; } = string.Empty;
        /// <summary>정산 줄: 받은 뱃지와 환생석 (정산하지 않았으면 빈 글자).</summary>
        public string Record { get; set; } = string.Empty;
        /// <summary>사진첩의 사진 세 장 (게시판 3-5-5). 없으면 감춰요.</summary>
        public List<PhonePicture> Photos { get; set; } = new List<PhonePicture>();
        /// <summary>형편 0~4.</summary>
        public int Tier { get; set; }
        /// <summary>플레이 시간 글자.</summary>
        public string PlayTime { get; set; } = string.Empty;
        /// <summary>[고교 생활 보기]를 보일지.</summary>
        public bool CanTour { get; set; }
        /// <summary>최종 게이지 9개.</summary>
        public List<GaugeLine> Gauges { get; set; } = new List<GaugeLine>();
        /// <summary>선택 기록 (때, 고른 것).</summary>
        public List<KeyValuePair<string, string>> History { get; set; } = new List<KeyValuePair<string, string>>();
    }
}
