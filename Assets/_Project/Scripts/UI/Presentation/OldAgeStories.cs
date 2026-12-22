using System.Collections.Generic;
using System.Linq;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>노후 이야기를 고를 때 보는 가족과 소꿉친구예요. 이름이 없으면 빈 글자예요 (게시판 76).</summary>
    public readonly struct OldAgeFacts
    {
        public OldAgeFacts(Relation relation, string child, bool grandchild, string rival, string wedding = "")
        {
            Wedding = wedding;
            Relation = relation;
            Child = child;
            Grandchild = grandchild;
            Rival = rival;
        }

        /// <summary>지금 가족 장부와 소꿉친구 이름에서 읽어요. 자녀는 첫째예요. slotsDone은 지금까지 지난 칸이에요.</summary>
        public OldAgeFacts(FamilyLedger family, string rival, int slotsDone) : this(family.Relation,
            family.Children.FirstOrDefault()?.Name ?? string.Empty, family.Children.Any(c => c.Married), rival,
            WeddingOf(family.Children, slotsDone))
        {
        }

        public Relation Relation { get; }

        /// <summary>이번 묶음에 결혼한 자녀의 이름이에요. 없으면 빈 글자예요.</summary>
        public string Wedding { get; }

        public string Child { get; }

        /// <summary>결혼한 자녀가 있어서 손주가 있는지예요.</summary>
        public bool Grandchild { get; }

        public string Rival { get; }

        public bool HasChild => Child.Length > 0;

        /// <summary>
        /// 처음 결혼한 자녀가 서른(결혼 나이)이 된 지 다섯 해 안이면 그 이름이에요. 묶음이 다섯 해라 한 인생에 한 묶음만
        /// 걸려요. 노후 전에 결혼했으면 그때 소식으로 알렸으니 다시 안 나와요 (게시판 76).
        /// </summary>
        public static string WeddingOf(IReadOnlyList<Child> children, int slotsDone)
        {
            Child first = children.FirstOrDefault(c => c.Married);
            int years = first == null ? -1 : first.AgeAt(slotsDone) - FamilyRules.ChildMarryAge;
            return years >= 0 && years < RetirementRules.BundleYears ? first.Name : string.Empty;
        }

        /// <summary>배우자나 연인이 있는지예요.</summary>
        public bool Together => Relation == Relation.Married || Relation == Relation.Dating;
    }

    /// <summary>노후 이야기 한 장이에요. 첫 고르기는 멘탈, 둘째 고르기는 건강이 올라요.</summary>
    public sealed class OldAgeStory
    {
        public OldAgeStory(string title, string message, string mentalChoice, string healthChoice)
        {
            Title = title;
            Message = message;
            MentalChoice = mentalChoice;
            HealthChoice = healthChoice;
        }

        public string Title { get; }

        public string Message { get; }

        public string MentalChoice { get; }

        public string HealthChoice { get; }
    }

    /// <summary>
    /// 노후 5년마다 한 장씩 뜨는 이야기예요 (게시판 76, 글은 모두 초안). 묶음이 끝난 나이의 5년 구간마다 다른 이야기 묶음이라,
    /// 저장하지 않아도 한 인생에 같은 이야기가 두 번 안 나와요: 묶음은 5년씩이라 구간이 겹치지 않고, 100세는 혼자 한 구간이에요.
    /// 자녀 결혼은 그 묶음의 이야기 대신 한 번 나와요.
    /// </summary>
    public static class OldAgeStories
    {
        /// <summary>endAge에 끝난 묶음의 이야기예요. 무작위가 없어요. 25세 전이면 null이에요.</summary>
        public static OldAgeStory Pick(int endAge, OldAgeFacts f) =>
            f.Wedding.Length > 0 ? Marriage(f.Wedding) : ByAge(endAge, f);

        private static OldAgeStory Marriage(string child) => new OldAgeStory(
            "자녀 결혼", $"{UiText.Subject(child)} 결혼식을 올렸어요. 반가운 얼굴이 다 모였어요", "축하해 줘요", "같이 춤춰요");

        private static OldAgeStory ByAge(int endAge, OldAgeFacts f)
        {
            return (endAge / RetirementRules.BundleYears * RetirementRules.BundleYears) switch
            {
                65 => Trip(f),
                70 => new OldAgeStory(
                    "옛 동료의 연락", "같이 일하던 후배가 밥을 사겠다고 찾아왔어요", "옛날이야기를 해요", "같이 걸어요"),
                75 => Visitors(f),
                80 => Eighty(endAge, f),
                85 => OldFriend(f),
                90 => new OldAgeStory(
                    "동네 노래자랑", "이웃들이 이름을 적어 냈어요. 다음이 내 차례예요", "한 곡 불러요", "춤만 춰요"),
                95 => Photos(f),
                100 => Hundred(f),
                _ => Early(endAge),
            };
        }

        // 일찍 은퇴한 판의 이야기예요. 가족과 상관없어요.
        private static OldAgeStory Early(int endAge) => (endAge / RetirementRules.BundleYears) switch
        {
            5 => new OldAgeStory("첫 배낭여행", "출근할 곳이 없으니 비행기표부터 샀어요", "골목을 구경해요", "산길을 걸어요"),
            6 => new OldAgeStory("기타 교실", "늘 배우고 싶던 기타를 이제야 잡았어요", "끝까지 배워요", "쉬엄쉬엄 해요"),
            7 => new OldAgeStory("새 이웃", "옆집에 이사 온 사람이 떡을 들고 왔어요", "차를 대접해요", "이사를 도와요"),
            8 => new OldAgeStory("동창회", "다들 회사 이야기를 하다가 나를 부러워해요", "끝까지 놀아요", "일찍 들어와요"),
            9 => new OldAgeStory("동네 달리기 대회", "번호표를 달고 출발선에 섰어요", "응원하며 뛰어요", "완주해요"),
            10 => new OldAgeStory("작은 책방", "단골 책방에서 하루만 가게를 봐 달래요", "책을 골라 줘요", "책장을 옮겨요"),
            11 => new OldAgeStory("옛 선생님", "학교 앞에서 선생님을 만났어요. 이름을 기억하세요", "안부를 나눠요", "모시고 걸어요"),
            12 => Sixty(endAge),
            _ => null,
        };

        // 묶음이 끝나는 나이는 은퇴한 나이에 따라 달라요. 나이 이름은 그 나이에만 불러요 (게시판 76).
        private static string Feast(int age, int named, string title) => age == named ? title : $"{age}세 생일 잔치";

        private static OldAgeStory Sixty(int age) => new OldAgeStory(
            Feast(age, 60, "환갑 잔치"), $"{(age == 60 ? "예순 " : $"{age}")}번째 생일이에요. 상이 가득해요",
            "사진을 남겨요", "나물부터 먹어요");

        private static OldAgeStory Trip(OldAgeFacts f)
        {
            string message = f.HasChild ? $"{UiText.Subject(f.Child)} 휴가를 내서 다 같이 바다에 갔어요"
                : f.Relation == Relation.Married ? "배우자와 기차를 타고 바다를 보러 갔어요"
                : f.Relation == Relation.Dating ? "오래 만난 연인과 기차를 타고 떠났어요"
                : f.Relation == Relation.Unmarried ? "가 보고 싶던 도시에서 혼자 한 달을 살았어요"
                : "동네 산악회와 단풍을 보러 갔어요";
            string title = f.HasChild ? "가족 여행" : f.Together ? "둘이 떠난 여행"
                : f.Relation == Relation.Unmarried ? "혼자 떠난 여행" : "단풍 여행";
            return new OldAgeStory(title, message, "사진을 남겨요", "오래 걸어요");
        }

        private static OldAgeStory Visitors(OldAgeFacts f) =>
            f.Grandchild ? new OldAgeStory("손주의 운동회", "손주가 달리다 말고 이쪽으로 손을 흔들어요", "크게 응원해요", "같이 뛰어요")
            : f.HasChild ? new OldAgeStory(
                "자녀의 저녁상", $"{UiText.Subject(f.Child)} 직접 만든 저녁을 차려 줬어요", "칭찬해 줘요", "골고루 먹어요")
            : f.Together ? new OldAgeStory("둘이 만든 텃밭", "작은 텃밭에서 첫 상추를 땄어요", "이웃과 나눠요", "바로 먹어요")
            : f.Relation == Relation.Unmarried
                ? new OldAgeStory("취미 전시회", "오래 즐긴 취미로 작은 전시회를 열었어요", "손님을 맞아요", "천천히 둘러봐요")
            : new OldAgeStory("놀이터 아이들", "동네 아이들이 인사하며 뛰어와요", "이야기를 들려줘요", "같이 놀아요");

        private static OldAgeStory Eighty(int age, OldAgeFacts f)
        {
            string message = f.HasChild ? $"{UiText.Subject(f.Child)} 잔치를 열고 온 가족을 불렀어요"
                : f.Together ? "둘이 케이크 하나를 놓고 촛불을 껐어요"
                : "친구들이 케이크를 들고 문을 두드렸어요";
            return new OldAgeStory(Feast(age, 80, "팔순 잔치"), message, "노래를 불러요", "춤을 춰요");
        }

        private static OldAgeStory OldFriend(OldAgeFacts f) => f.Rival.Length > 0
            ? new OldAgeStory(
                "소꿉친구와 다시", $"소꿉친구 {f.Rival}. 길에서 한눈에 알아봤어요\n\"아직도 안 지려고 하네.\"",
                "밤새 이야기해요", "걷기 내기를 해요")
            : new OldAgeStory("동네 친구", "공원에서 장기를 두다가 친구가 생겼어요", "한 판 더 둬요", "같이 걸어요");

        private static OldAgeStory Photos(OldAgeFacts f) => f.HasChild
            ? new OldAgeStory("가족사진", "사진관에 다 모였어요. 자리가 모자라요", "가운데 앉아요", "허리를 펴고 서요")
            : new OldAgeStory("오래된 사진첩", "서랍에서 어릴 때 사진첩이 나왔어요", "한 장씩 넘겨요", "서랍을 다 치워요");

        private static OldAgeStory Hundred(OldAgeFacts f)
        {
            string message = f.HasChild ? $"{UiText.Subject(f.Child)} 케이크에 초를 백 개 꽂았어요"
                : "동네 신문이 비결을 물으러 찾아왔어요";
            return new OldAgeStory("백 번째 생일", message, "살아온 이야기를 해요", "아침 운동을 자랑해요");
        }
    }
}
