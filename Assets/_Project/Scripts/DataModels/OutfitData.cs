using System;

namespace NthLife.DataModels
{
    /// <summary>
    /// outfits.json 최상위예요: 피부·머리 색, 머리 모양, 착장 (결정 297~300).
    /// </summary>
    [Serializable]
    public sealed class OutfitTable
    {
        /// <summary>형식 번호.</summary>
        public int version;
        /// <summary>피부색 ("#RRGGBB").</summary>
        public string[] skins = new string[0];
        /// <summary>머리 색.</summary>
        public string[] hair_colors = new string[0];
        /// <summary>노년 단계의 머리 색.</summary>
        public string[] senior_hair_colors = new string[0];
        /// <summary>머리 모양.</summary>
        public HairStyleData[] hairstyles = new HairStyleData[0];
        /// <summary>착장 (기본, 코인 가게, 결제 상품).</summary>
        public OutfitData[] outfits = new OutfitData[0];
    }

    /// <summary>머리 모양 한 개. front·back은 부품 이름이에요.</summary>
    [Serializable]
    public sealed class HairStyleData
    {
        /// <summary>고유 이름.</summary>
        public string id;
        /// <summary>얼굴 앞 머리 부품.</summary>
        public string front;
        /// <summary>머리 뒤 부품. 없으면 빈 글자예요.</summary>
        public string back;
        /// <summary>고를 수 있는 성별. 비면 모두예요.</summary>
        public string[] genders = new string[0];
        /// <summary>노년 단계 머리인지.</summary>
        public bool senior;
    }

    /// <summary>
    /// 착장 한 벌. 옷 이름(top, outer…)은 부품 이름의 뒷부분이에요 (top_hoodie 등).
    /// price가 0보다 크면 코인 가게, product가 있으면 결제 상품, 둘 다 없으면 기본 착장이에요.
    /// </summary>
    [Serializable]
    public sealed class OutfitData
    {
        /// <summary>고유 이름.</summary>
        public string id;
        /// <summary>화면 이름.</summary>
        public string name;
        /// <summary>윗옷 (tee, hoodie, shirt, knit).</summary>
        public string top;
        /// <summary>긴소매 윗옷을 반소매로 입는지 (여름 셔츠, 게시판 31).</summary>
        public bool short_sleeves;
        /// <summary>겉옷 (vest, blazer, coat, cardigan, apron). 없으면 빈 글자예요.</summary>
        public string outer;
        /// <summary>아래옷 (pants, jeans, shorts, skirt).</summary>
        public string bottom;
        /// <summary>신발 (sneaker, loafer).</summary>
        public string shoes;
        /// <summary>넥타이·리본 (tie, ribbon).</summary>
        public string accent;
        /// <summary>손에 든 것 (laptop, book).</summary>
        public string held;
        /// <summary>몸에 다는 것 (backpack, glasses, badge, beret, stethoscope).</summary>
        public string[] props = new string[0];
        /// <summary>칸마다의 색.</summary>
        public OutfitColors colors = new OutfitColors();
        /// <summary>사람마다 다르게 고르는 윗옷 색. 비면 colors.top이에요.</summary>
        public string[] top_choices = new string[0];
        /// <summary>입을 수 있는 단계. 비면 모두예요.</summary>
        public string[] stages = new string[0];
        /// <summary>입을 수 있는 성별. 비면 모두예요.</summary>
        public string[] genders = new string[0];
        /// <summary>기본 착장으로 쓰는 "단계" 또는 "단계:계열".</summary>
        public string[] defaults = new string[0];
        /// <summary>코인 가격 (초안).</summary>
        public int price;
        /// <summary>결제 상품 이름 (로드맵 5단계에서 스토어와 연결).</summary>
        public string product;
    }

    /// <summary>착장 칸마다의 색 ("#RRGGBB").</summary>
    [Serializable]
    public sealed class OutfitColors
    {
        /// <summary>윗옷.</summary>
        public string top;
        /// <summary>겉옷.</summary>
        public string outer;
        /// <summary>아래옷.</summary>
        public string bottom;
        /// <summary>신발.</summary>
        public string shoes;
        /// <summary>넥타이·리본.</summary>
        public string accent;
    }
}
