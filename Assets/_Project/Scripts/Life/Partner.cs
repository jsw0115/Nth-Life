using System;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>헤어질 위기에 고른 것 (게시판 3-3-2). 저장이 숫자라 끝에만 더해요.</summary>
    public enum CrisisAnswer
    {
        None,
        Tried,
        LetBe,
    }

    /// <summary>지난 데이트의 분위기 (게시판 3-3-1). 저장이 숫자라 끝에만 더해요.</summary>
    public enum DateMood
    {
        Normal,
        Close,
        Distant,
    }

    /// <summary>
    /// 지금 연애 상대(결혼하면 배우자)의 이름과, 처음에 고른 연애 상대 성별이에요 (게시판 69, 결정 630). 대학과 직장이 같은 한
    /// 사람을 써요. 성별을 고른 적이 없으면 나와 다른 성별이에요 (E-12: 진행 중이던 인생). 저장 칸은 <c>life.family</c>에 있고
    /// 돈 세션이 없어도(대학) 써요. 값이 이상해도 판을 버리지 않고 기본값으로 읽어요.
    /// </summary>
    public sealed class Partner
    {
        private const int MaxNameLength = 8;
        private const int MaxMeetMental = 100; // 만남으로 오른 멘탈은 게이지 끝을 못 넘어요

        /// <summary>이름 (없으면 빈 글자).</summary>
        public string Name { get; private set; } = string.Empty;

        /// <summary>고른 연애 상대 성별 ("male"·"female", 빈 글자면 나와 다른 성별).</summary>
        public string Preference { get; set; } = string.Empty;

        /// <summary>마지막으로 헤어진 때의 SlotsDone이에요 (깨진 하트, 게시판 3-4-4). 없거나 새로 만나면 -1이에요.</summary>
        public int BrokeSlot { get; private set; } = -1;

        /// <summary>사귀기 시작한 때의 SlotsDone이에요. -1은 옛 저장이라 오래 전으로 봐요 (E-13).</summary>
        public int Since { get; private set; } = -1;

        /// <summary>만난 곳 (빈 글자면 몰라요, 게시판 3-3-1).</summary>
        public string Place { get; private set; } = string.Empty;

        /// <summary>만남 카드의 답을 기다리면 만났을 때 오른 멘탈이고, 아니면 -1이에요. 답이 없어도 사귀는 중이에요.</summary>
        public int MeetMental { get; private set; } = -1;

        /// <summary>헤어질 위기가 온 때의 SlotsDone (없으면 -1, 게시판 3-3-2). 다음 칸 끝에 결판나요.</summary>
        public int CrisisSlot { get; private set; } = -1;

        /// <summary>위기에 고른 것.</summary>
        public CrisisAnswer Answer { get; set; }

        /// <summary>지난 데이트의 분위기예요. 다음 위기 확률만 바꿔요.</summary>
        public DateMood Mood { get; set; }

        /// <summary>데이트 카드가 남았어요.</summary>
        public bool DateDue { get; set; }

        /// <summary>청혼을 거절당한 때의 SlotsDone (없으면 -1, E-13).</summary>
        public int RejectedSlot { get; set; } = -1;

        /// <summary>이별 확률의 배수예요 (데이트 분위기, 초안).</summary>
        public double BreakupFactor => Mood == DateMood.Close ? 0.5 : Mood == DateMood.Distant ? 1.5 : 1.0;

        /// <summary>내 성별이 mine일 때 연애 상대의 성별이에요.</summary>
        public string GenderFor(string mine) => Known(Preference) ? Preference : mine == "male" ? "female" : "male";

        /// <summary>이름만 정해요 (옛 저장·대학에서 이어받은 상대). 남은 위기·데이트는 그대로예요.</summary>
        public void Fill(string name) => Name = name;

        /// <summary>새 상대를 만났어요.</summary>
        public void Meet(string name, int slot = -1, string place = "", int mental = -1)
        {
            Clear();
            (Name, Since, Place, MeetMental) = (name, slot, place, mental);
        }

        /// <summary>[만나 보기]. 답을 기다리지 않아요.</summary>
        public void Keep() => MeetMental = -1;

        /// <summary>slot(SlotsDone)에 헤어질 위기가 왔어요.</summary>
        public void StartCrisis(int slot)
        {
            (CrisisSlot, Answer, MeetMental, DateDue) = (slot, CrisisAnswer.None, -1, false);
        }

        /// <summary>위기가 끝났어요.</summary>
        public void EndCrisis() => (CrisisSlot, Answer) = (-1, CrisisAnswer.None);

        /// <summary>결혼했어요: 남은 만남·위기·데이트를 지워요. 이름과 사귄 때는 남아요.</summary>
        public void Wed()
        {
            EndCrisis();
            (MeetMental, DateDue, Mood) = (-1, false, DateMood.Normal);
        }

        /// <summary>상대가 없어졌어요 (거절·비혼). 고른 성별은 남아요.</summary>
        public void Clear()
        {
            Wed();
            (Name, Since, Place, RejectedSlot, BrokeSlot) = (string.Empty, -1, string.Empty, -1, -1);
        }

        /// <summary>slot(SlotsDone)에 헤어졌어요.</summary>
        public void BreakUp(int slot)
        {
            Clear();
            BrokeSlot = slot;
        }

        /// <summary>저장 칸에 담아요.</summary>
        public void Save(FamilySaveData data)
        {
            (data.partner_name, data.partner_gender, data.broke_slot) = (Name, Preference, BrokeSlot);
            (data.partner_since, data.partner_place, data.meet_wait) = (Since, Place, MeetMental);
            (data.crisis_slot, data.crisis_answer, data.date_mood) = (CrisisSlot, (int)Answer, (int)Mood);
            (data.date_due, data.rejected_slot) = (DateDue, RejectedSlot);
        }

        /// <summary>저장 칸에서 되살려요.</summary>
        public static Partner From(FamilySaveData data, int slotsDone = int.MaxValue)
        {
            if (data == null)
            {
                return new Partner();
            }

            return new Partner
            {
                Name = Short(data.partner_name), Place = Short(data.partner_place),
                Preference = Known(data.partner_gender) ? data.partner_gender : string.Empty,
                BrokeSlot = SlotOr(data.broke_slot, slotsDone), Since = SlotOr(data.partner_since, slotsDone),
                MeetMental = SlotOr(data.meet_wait, MaxMeetMental), CrisisSlot = SlotOr(data.crisis_slot, slotsDone),
                Answer = data.crisis_answer >= 0 && data.crisis_answer <= 2 ? (CrisisAnswer)data.crisis_answer : 0,
                Mood = data.date_mood >= 0 && data.date_mood <= 2 ? (DateMood)data.date_mood : 0,
                DateDue = data.date_due, RejectedSlot = SlotOr(data.rejected_slot, slotsDone),
            };
        }

        // 깨진 저장의 값은 버리지 않고 범위 안으로 잘라요.
        private static int SlotOr(int value, int max) => value > -1 ? Math.Min(value, max) : -1;

        private static string Short(string text)
        {
            string value = text ?? string.Empty;
            bool fits = value.Length <= MaxNameLength && value.IndexOfAny(new[] { ' ', '\t', '　' }) < 0;
            return fits ? value : string.Empty;
        }

        /// <summary>글자로 정하는 시드예요 (FNV-1a). 실행 환경과 관계없이 같아요.</summary>
        public static int Seed(string text)
        {
            uint hash = 2166136261;
            foreach (char c in text)
            {
                hash = unchecked((hash ^ c) * 16777619);
            }

            return unchecked((int)hash);
        }

        private static bool Known(string gender) => gender == "male" || gender == "female";
    }
}
