using System;
using System.Collections.Generic;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>휴학 선택지 하나.</summary>
    public sealed class LeaveOptionData
    {
        /// <summary>휴학 종류.</summary>
        public LeaveKind Kind { get; set; }
        /// <summary>한 줄 글자 ("병역 · 체력 최대치 +10 · +1,305만 원").</summary>
        public string Label { get; set; } = string.Empty;
        /// <summary>눌렀을 때.</summary>
        public Action Pick { get; set; } = () => { };
    }

    /// <summary>휴학 제안 (한 해가 시작될 때).</summary>
    public sealed class LeaveScreenData
    {
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>제목.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>지금 고를 수 있는 선택지.</summary>
        public List<LeaveOptionData> Options { get; set; } = new List<LeaveOptionData>();
        /// <summary>쉬지 않고 다니는 버튼 글자.</summary>
        public string DeclineLabel { get; set; } = string.Empty;
        /// <summary>그대로 다닐 때.</summary>
        public Action Decline { get; set; } = () => { };
    }

    /// <summary>등록금 줄 하나.</summary>
    public sealed class BillLine
    {
        /// <summary>이름 ("등록금").</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>금액(원).</summary>
        public int Amount { get; set; }
        /// <summary>금액 글자 ("3,500,000원").</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>학기 등록금.</summary>
    public sealed class TermBillScreenData
    {
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>제목.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>등록금, 국가장학금, (성적 장학금), 낼 돈.</summary>
        public List<BillLine> Lines { get; set; } = new List<BillLine>();
        /// <summary>현금으로 낼 수 있는지 (모자라면 대출로만 내요).</summary>
        public bool CashOk { get; set; }
        /// <summary>현금이 모자랄 때 안내 글자.</summary>
        public string CashNotice { get; set; } = string.Empty;
        /// <summary>[등록금 대출로 내기] 글자.</summary>
        public string LoanLabel { get; set; } = string.Empty;
        /// <summary>[현금으로 내기] 글자.</summary>
        public string CashLabel { get; set; } = string.Empty;
        /// <summary>생활비 대출 토글 글자 (꺼진 상태).</summary>
        public string LivingLabel { get; set; } = string.Empty;
        /// <summary>생활비 대출 토글 글자 (켜진 상태, 게시판 21).</summary>
        public string LivingOffLabel { get; set; } = string.Empty;
        /// <summary>[섞어 내기] 글자. 비면 섞어 낼 일이 없어요 (게시판 21).</summary>
        public string MixLabel { get; set; } = string.Empty;
        /// <summary>대출 이자와 갚는 때 (게시판 21).</summary>
        public string LoanNote { get; set; } = string.Empty;
        /// <summary>섞어 낼 때 (생활비 대출을 받는지).</summary>
        public Action<bool> Mix { get; set; } = living => { };
        /// <summary>낼 때 (등록금을 대출로 내는지, 생활비 대출을 받는지).</summary>
        public Action<bool, bool> Settle { get; set; } = (tuition, living) => { };
    }

    /// <summary>연애·이별 안내 팝업.</summary>
    public sealed class FamilyPopupData
    {
        /// <summary>제목.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>한 줄 안내 ("헤어졌어요 · 멘탈 −15").</summary>
        public string Message { get; set; } = string.Empty;
        /// <summary>함께 보여 줄 사람의 얼굴이에요 (소꿉친구, 게시판 18). 없으면 null이에요.</summary>
        public Texture2D Face { get; set; }
        /// <summary>버튼 글자. 기본은 "확인", POP-20은 "병역 가기"예요.</summary>
        public string ButtonLabel { get; set; } = "확인";
    }

    /// <summary>졸업 화면.</summary>
    public sealed class GraduationScreenData
    {
        /// <summary>축하 화면의 캐릭터를 지금 모습으로 입혀요. 비면 캐릭터 없이 보여 줘요 (게시판 16).</summary>
        public Action<CharacterRig> Dress { get; set; }
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>제목.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>대학, 전공, 휴학, 학자금 대출, 연애 줄.</summary>
        public List<string> Lines { get; set; } = new List<string>();
        /// <summary>병역이 남았는지 (남성 미필).</summary>
        public bool NeedsMilitary { get; set; }
        /// <summary>병역 안내 글자.</summary>
        public string MilitaryText { get; set; } = string.Empty;
        /// <summary>[병역 가기] 글자.</summary>
        public string ServeLabel { get; set; } = string.Empty;
        /// <summary>[졸업하기] 글자.</summary>
        public string FinishLabel { get; set; } = string.Empty;
        /// <summary>[졸업하기]를 누를 수 있는지. 병역은 입사 전까지라 병역 전에도 돼요 (취업 구현 계획 R3).</summary>
        public bool CanFinish { get; set; } = true;
        /// <summary>병역을 갈 때.</summary>
        public Action Serve { get; set; } = () => { };
        /// <summary>졸업하고 다음으로 갈 때.</summary>
        public Action Finish { get; set; } = () => { };
    }
}
