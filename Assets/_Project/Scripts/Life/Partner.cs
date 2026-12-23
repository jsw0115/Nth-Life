using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 지금 연애 상대(결혼하면 배우자)의 이름과, 처음에 고른 연애 상대 성별이에요 (게시판 69, 결정 630). 대학과 직장이 같은 한
    /// 사람을 써요. 성별을 고른 적이 없으면 나와 다른 성별이에요 (E-12: 진행 중이던 인생). 저장 칸은 <c>life.family</c>에 있고
    /// 돈 세션이 없어도(대학) 써요. 값이 이상해도 판을 버리지 않고 기본값으로 읽어요.
    /// </summary>
    public sealed class Partner
    {
        private const int MaxNameLength = 8;

        /// <summary>이름 (없으면 빈 글자).</summary>
        public string Name { get; private set; } = string.Empty;

        /// <summary>고른 연애 상대 성별 ("male"·"female", 빈 글자면 나와 다른 성별).</summary>
        public string Preference { get; set; } = string.Empty;

        /// <summary>마지막으로 헤어진 때의 SlotsDone이에요 (깨진 하트, 게시판 3-4-4). 없거나 새로 만나면 -1이에요.</summary>
        public int BrokeSlot { get; private set; } = -1;

        /// <summary>내 성별이 mine일 때 연애 상대의 성별이에요.</summary>
        public string GenderFor(string mine) => Known(Preference) ? Preference : mine == "male" ? "female" : "male";

        /// <summary>새 상대를 만났어요.</summary>
        public void Meet(string name)
        {
            Name = name;
            BrokeSlot = -1;
        }

        /// <summary>slot(SlotsDone)에 헤어졌어요. 고른 성별은 남아요.</summary>
        public void BreakUp(int slot)
        {
            Name = string.Empty;
            BrokeSlot = slot;
        }

        /// <summary>저장 칸에 담아요.</summary>
        public void Save(FamilySaveData data)
        {
            data.partner_name = Name;
            data.partner_gender = Preference;
            data.broke_slot = BrokeSlot;
        }

        /// <summary>저장 칸에서 되살려요.</summary>
        public static Partner From(FamilySaveData data)
        {
            string name = data?.partner_name ?? string.Empty;
            bool fits = name.Length <= MaxNameLength && name.IndexOfAny(new[] { ' ', '\t', '　' }) < 0;
            return new Partner
            {
                Name = fits ? name : string.Empty,
                Preference = Known(data?.partner_gender) ? data.partner_gender : string.Empty,
                BrokeSlot = data != null && data.broke_slot > -1 ? data.broke_slot : -1,
            };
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
