using System.Linq;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 머리 위 상태 아이콘이에요 (게시판 3-4-1~6, 설계 9장). 여럿이면 마감 &gt; 번아웃 &gt; 독기 &gt; 입사·승진 &gt; 이별 &gt; 연애
    /// 차례로 하나만 띄우고, 누르면 설명이 떠요. 효과는 없어요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private const float CelebrateSeconds = 3f; // 입사·승진 반짝이 (설계 9장)
        private const int HeartbreakSlots = 2; // 헤어진 뒤 깨진 하트가 남는 칸 수 (초안, 3-4-4)

        private float _celebrate; // 남은 반짝이 시간 (저장하지 않아요)

        private StatusMark HeadMark()
        {
            if (Employed != null && HasDeadline)
            {
                return StatusMark.Deadline;
            }

            if (Employed != null && _work.Burnout >= BurnoutStage.Exhausted)
            {
                return StatusMark.Burnout;
            }

            if (Employed != null && _work.Grit)
            {
                return StatusMark.Grit;
            }

            return _celebrate > 0f ? StatusMark.Celebrate : LoveMark();
        }

        // 반짝이 3초는 마을이 보이고 카드가 없을 때만 흘러요. 합격·승진 카드를 닫은 뒤에 보여요.
        private void TickCelebration(float seconds)
        {
            if (_celebrate > 0f && TimeRuns())
            {
                _celebrate = Mathf.Max(0f, _celebrate - seconds);
                ShowHeadMark();
            }
        }

        private void ShowHeadMark()
        {
            StatusMark mark = HeadMark();
            _grade.Map.SetMark(mark, mark == StatusMark.None ? string.Empty : MarkText(mark));
        }

        private bool HasDeadline => _work.Events.Active?.Kind == WorkEventKind.DeadlineOvertime
            || _work.Inbox.Items.Any(item => item.Kind == WorkEventKind.DeadlineOvertime);

        private StatusMark LoveMark()
        {
            if (_partner.BrokeSlot >= 0 && _session.SlotsDone - _partner.BrokeSlot < HeartbreakSlots)
            {
                return StatusMark.Heartbreak;
            }

            bool married = _finance != null && _finance.Family.Relation == Relation.Married;
            if (!HasPartner || married)
            {
                return StatusMark.None;
            }

            SyncPartner(); // 설명에 이름이 들어가요
            return StatusMark.Love;
        }

        private string MarkText(StatusMark mark)
        {
            switch (mark)
            {
                case StatusMark.Deadline: return "마감이 코앞이에요";
                case StatusMark.Burnout: return "너무 지쳤어요. 멘탈을 채우면 나아져요";
                case StatusMark.Grit: return "독기가 올랐어요 · 다음 심사까지 실적 1.2배";
                case StatusMark.Celebrate: return "새 출발이에요!";
                case StatusMark.Heartbreak: return "헤어진 지 얼마 안 됐어요";
                default: return $"{UiText.With(_partner.Name)} 연애 중이에요";
            }
        }
    }
}
