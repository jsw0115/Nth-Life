using System;
using System.Collections.Generic;

namespace NthLife.DataModels
{
    /// <summary>
    /// 가족 장부 상태예요 (<c>life.family</c>, <c>FamilyLedger</c>, 구현계획_가족 Task 4). 장부는 돈 세션 안에 있어서
    /// <c>has_family</c>가 거짓이면 예전 세이브예요: 대학의 연애 중 여부와 이별 횟수로 이어받아요 (결정 436).
    /// 한 칸 굴림의 쪽지는 장부가 쌓아 두지 않고 돌려주기만 해서 저장할 대기열이 없어요.
    /// </summary>
    [Serializable]
    public sealed class FamilySaveData
    {
        /// <summary>가족 장부가 저장되어 있는지 (예전 세이브는 거짓).</summary>
        public bool has_family;
        /// <summary>지금 관계 (<c>Relation</c> 값, 0 미혼).</summary>
        public int relation;
        /// <summary>지금 연애가 사내 연애인지.</summary>
        public bool office;
        /// <summary>지금까지 헤어진 횟수.</summary>
        public int breakups;
        /// <summary>배우자 직업 (<c>SpouseJob</c> 값, 0 없음).</summary>
        public int spouse;
        /// <summary>청혼 카드가 떠 있는지.</summary>
        public bool proposal_due;
        /// <summary>결혼 카드(신혼집 고르기)가 남았는지. 결혼했을 때만 참이에요 (예전 세이브는 거짓, 결정 476).</summary>
        public bool honeymoon_due;
        /// <summary>출산 카드(이름 짓기)가 떠 있는지 (구현계획_가족 Task 7, 예전 세이브는 거짓).</summary>
        public bool birth_due;
        /// <summary>출산 카드의 아이 성별 (<c>Sex</c> 값). 출산 카드가 없으면 0이에요.</summary>
        public int birth_sex;
        /// <summary>육아휴직 카드가 떠 있는지 (F21 ①, 예전 세이브는 거짓).</summary>
        public bool leave_due;
        /// <summary>아기 계획 (<c>BabyPlan</c> 값, 0 안 고름, 게시판 3-3-5).</summary>
        public int baby_plan;
        /// <summary>결혼 뒤 아기 계획 카드가 남았는지.</summary>
        public bool plan_due;
        /// <summary>"집이 좁아졌어요" 카드가 남았는지 (게시판 3-3-7).</summary>
        public bool home_due;
        /// <summary>자녀 목록 (태어난 차례, 많아야 3명, 예전 세이브는 빈 목록).</summary>
        public List<ChildSaveData> children = new List<ChildSaveData>();
        // 연애 상대 칸은 돈 세션이 없는 대학에서도 담아요 (컨트롤러가 CaptureExtras에서 써요, 게시판 69).
        /// <summary>연애 상대·배우자 이름 (예전 세이브는 빈 글자, 켤 때 정해요).</summary>
        public string partner_name = "";
        /// <summary>처음에 고른 연애 상대 성별 (빈 글자면 나와 다른 성별, 결정 630).</summary>
        public string partner_gender = "";
        /// <summary>마지막으로 헤어진 때의 SlotsDone (없으면 -1, 게시판 3-4-4).</summary>
        public int broke_slot = -1;
        /// <summary>사귀기 시작한 때의 SlotsDone (-1이면 오래 전, E-13).</summary>
        public int partner_since = -1;
        /// <summary>만난 곳 (게시판 3-3-1).</summary>
        public string partner_place = "";
        /// <summary>만남 카드의 답을 기다리면 만났을 때 오른 멘탈, 아니면 -1.</summary>
        public int meet_wait = -1;
        /// <summary>헤어질 위기가 온 때의 SlotsDone (없으면 -1, 게시판 3-3-2).</summary>
        public int crisis_slot = -1;
        /// <summary>위기에 고른 것 (<c>CrisisAnswer</c> 값).</summary>
        public int crisis_answer;
        /// <summary>지난 데이트의 분위기 (<c>DateMood</c> 값).</summary>
        public int date_mood;
        /// <summary>데이트 카드가 남았는지.</summary>
        public bool date_due;
        /// <summary>청혼을 거절당한 때의 SlotsDone (없으면 -1).</summary>
        public int rejected_slot = -1;
    }

    /// <summary>자녀 한 명이에요 (<c>Child</c>, 구현계획_가족 Task 7, 결정 447·480).</summary>
    [Serializable]
    public sealed class ChildSaveData
    {
        /// <summary>이름 (띄어쓰기 없이 1~8자).</summary>
        public string name = "";
        /// <summary>성별 (<c>Sex</c> 값).</summary>
        public int sex;
        /// <summary>태어난 때의 SlotsDone. 0 이상, 지금 칸 수 이하예요.</summary>
        public int born_slot;
        /// <summary>30세 결혼 굴림에서 결혼했는지.</summary>
        public bool married;
        /// <summary>30세 결혼 굴림을 이미 했는지.</summary>
        public bool marry_rolled;
    }
}
