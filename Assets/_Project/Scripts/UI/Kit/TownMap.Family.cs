using System.Collections.Generic;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>집에 함께 사는 가족 한 사람이에요 (게시판 69). 이름으로 생김새가 늘 같아요.</summary>
    public sealed class FamilyMember
    {
        public string Name { get; set; }
        public string Gender { get; set; }

        /// <summary>모습의 단계 (elementary·middle·high·university·worker·senior).</summary>
        public string Stage { get; set; }

        /// <summary>몸 크기 (1이 그 단계의 크기, 어린 아이는 작아요).</summary>
        public float Size { get; set; } = 1f;

        /// <summary>나(주인공)의 피부색을 이어받아요 (자녀).</summary>
        public bool MySkin { get; set; }
    }

    // 집의 가족이에요 (게시판 69·3-3). 대신 보여 주는 장면(SetAway)이 아닌 집에서만 붙박이(부모님)보다 먼저 서요.
    // 한 장면에 나 말고 PeopleSlots명까지라 가족이 먼저이고 남는 자리에 붙박이가 서요.
    public sealed partial class TownMap
    {
        private const float DateGap = 0.1f; // 거리에서 상대가 서는 옆 간격 (그림 가로 비율)
        private readonly List<FamilyMember> _household = new List<FamilyMember>();
        private readonly List<Image> _thingImages = new List<Image>();
        private IReadOnlyList<PixelScenes.Person> _standing;
        private List<PixelScenes.Desk> _things = new List<PixelScenes.Desk>();
        private (bool crib, bool crawl, bool toys, bool couple) _babyThings;
        private FamilyMember _date; // 사귀는 상대 (카페·거리에 함께 서요)

        /// <summary>지금 장면에 선 사람들이에요 (나 말고, 앞에서부터 PeopleSlots명이 보여요).</summary>
        public IReadOnlyList<PixelScenes.Person> Standing => _standing;

        /// <summary>지금 장면에 겹친 아이 물건이에요 (아기 침대·기는 아기·장난감).</summary>
        public IReadOnlyList<PixelScenes.Desk> Things => _things;

        /// <summary>
        /// 집에 함께 사는 가족이에요 (배우자 먼저, 그다음 태어난 차례). null이면 없어요. 0살이 있으면 crib, 1살이면 crawl,
        /// 2~7살이면 toys를 켜요 (게시판 3-3-6).
        /// </summary>
        public void SetFamily(
            IEnumerable<FamilyMember> family, bool crib = false, bool crawl = false, bool toys = false,
            bool couple = false)
        {
            _babyThings = (crib, crawl, toys, couple);
            _household.Clear();
            if (family != null)
            {
                _household.AddRange(family);
            }

            if (CurrentScene != null && PixelScenes.IsHome(CurrentScene))
            {
                DressPeople(CurrentScene);
                Apply();
            }
        }

        /// <summary>사귀는 상대예요. 카페와 거리에서 손님 한 사람 자리에 서요. null이면 없어요 (게시판 3-3-1).</summary>
        public void SetSweetheart(FamilyMember sweetheart)
        {
            _date = sweetheart;
            if (CurrentScene != null && DateScene(CurrentScene))
            {
                DressPeople(CurrentScene);
                Apply();
            }
        }

        private static bool DateScene(string scene) => scene == "cafe" || scene == "street" || scene == "street_work";

        // 마지막 손님 자리를 상대가 써요. 거리에서는 내가 가는 곳 옆이에요.
        private IReadOnlyList<PixelScenes.Person> WithDate(string scene, IReadOnlyList<PixelScenes.Person> own)
        {
            var people = new List<PixelScenes.Person>(own);
            int last = people.Count - 1;
            Vector2 spot = scene == "cafe" ? people[last].spot
                : PixelScenes.StreetStand(Places.StopOf(At(_place))) + new Vector2(DateGap, 0f);
            people[last] = Stand(_date, spot);
            return people;
        }

        private IReadOnlyList<PixelScenes.Person> Compose(string scene)
        {
            bool companions = _companions != null && scene == _away;
            IReadOnlyList<PixelScenes.Person> own = companions ? _companions : _scene?.people;
            bool home = scene != _away && PixelScenes.IsHome(scene);
            (bool crib, bool crawl, bool toys, bool couple) = _babyThings;
            _things = home
                ? PixelScenes.FamilyThings(scene, crib, crawl, toys, couple) : new List<PixelScenes.Desk>();
            if (_date != null && scene != _away && DateScene(scene) && own != null && own.Count > 0)
            {
                return WithDate(scene, own);
            }

            return _household.Count == 0 || !home ? own : WithHousehold(scene, own);
        }

        // 가족을 앞에 세우고 그 뒤에 붙박이 사람들이에요. 집의 가족 자리(4곳)까지만 서요.
        private IReadOnlyList<PixelScenes.Person> WithHousehold(string scene, IReadOnlyList<PixelScenes.Person> own)
        {
            Vector2[] spots = PixelScenes.FamilySpots(scene);
            var all = new List<PixelScenes.Person>();
            for (int i = 0; i < _household.Count && i < spots.Length; i++)
            {
                all.Add(Stand(_household[i], spots[i]));
            }

            all.AddRange(own ?? new PixelScenes.Person[0]);
            return all;
        }

        // 아이 물건은 책상 앞면처럼 발끝 높이로 사람과 앞뒤를 정해요.
        private void AddThings(List<(float y, RectTransform rect)> order)
        {
            while (_thingImages.Count < _things.Count)
            {
                _thingImages.Add(NewDesk());
            }

            for (int i = 0; i < _thingImages.Count; i++)
            {
                _thingImages[i].gameObject.SetActive(i < _things.Count);
                if (i < _things.Count)
                {
                    SetPicture(_thingImages[i], _things[i].front);
                    order.Add((_things[i].seat.y, _thingImages[i].rectTransform));
                }
            }
        }

        private PixelScenes.Person Stand(FamilyMember member, Vector2 spot) => new PixelScenes.Person
        {
            who = CharacterKeys.For(member.Gender, member.Stage), name = member.Name, spot = spot,
            look = LookOf(member),
        };

        /// <summary>
        /// 그 사람의 모습이에요. 이름으로 정해서 집·카페·카드에서 늘 같아요. 부품 에셋이 없으면 null이에요.
        /// </summary>
        public PixelLook LookOf(FamilyMember member)
        {
            Wardrobe wardrobe = _parts != null ? _parts.Wardrobe : null;
            if (wardrobe == null)
            {
                return null;
            }

            Appearance look = Appearance.Roll(wardrobe.Table, member.Gender, new SystemRandom(Seed(member.Name, 0)));
            look.Skin = member.MySkin ? _look.Skin : look.Skin;
            OutfitData outfit = Wardrobe.InSeason(
                wardrobe.DefaultFor(member.Gender, member.Stage, null, _onBreak), Weather);
            return PixelLook.From(Parts(wardrobe.Table, look, outfit, member), Scale(member));
        }

        private static List<KeyValuePair<string, string>> Parts(
            OutfitTable table, Appearance look, OutfitData outfit, FamilyMember member)
        {
            var parts = new List<KeyValuePair<string, string>>();
            foreach (CharacterLayer layer in CharacterLayers.For(table, look, outfit, member.Gender, member.Stage))
            {
                if (member.Size >= 1f || !layer.Part.StartsWith("backpack")) // 작은 아이는 가방을 안 메요
                {
                    parts.Add(new KeyValuePair<string, string>(layer.Part, layer.Color));
                }
            }

            return parts;
        }

        private Vector3 Scale(FamilyMember member)
        {
            CharacterParts.StageScale stage = _parts.Rig.Stage(member.Stage);
            return new Vector3(stage.legs * member.Size, stage.torso * member.Size,
                stage.head * (1f + member.Size) / 2f); // 작아도 머리는 덜 줄어요
        }
    }
}
