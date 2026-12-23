using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>
    /// 단계·계열·직업마다 다른 기본 착장, 옷장(코인으로 사기·입기), 코인 지급, 부품 순서예요 (결정 297~300).
    /// </summary>
    public sealed class WardrobeTests
    {
        private OutfitTable _table;
        private Wardrobe _wardrobe;

        [SetUp]
        public void SetUp()
        {
            _table = TestData.Outfits();
            _wardrobe = new Wardrobe(_table);
        }

        [TestCase("male", "elementary", null, "kid_play")]
        [TestCase("female", "elementary", null, "kid_play_skirt")]
        [TestCase("male", "middle", null, "middle_uniform")]
        [TestCase("female", "high", "general", "high_uniform_skirt")]
        [TestCase("male", "high", "science", "science_uniform")]
        [TestCase("female", "high", "foreign", "foreign_uniform_skirt")]
        [TestCase("female", "high", "arts", "arts_uniform")]
        [TestCase("male", "high", "vocational", "vocational_uniform")]
        [TestCase("male", "university", "engineering", "campus_engineering")]
        [TestCase("female", "university", "humanities", "campus_humanities")]
        [TestCase("male", "worker", null, "job_developer")]
        [TestCase("female", "worker", "office", "job_office")]
        [TestCase("male", "university", "medicine", "medical_gown")]
        [TestCase("female", "worker", "doctor", "medical_gown")]
        [TestCase("female", "senior", null, "senior_cardigan")]
        public void EachStageAndTrackHasItsOwnDefault(string gender, string stage, string track, string expected)
        {
            Assert.That(_wardrobe.DefaultFor(gender, stage, track).id, Is.EqualTo(expected));
        }

        [Test]
        public void UnknownTrackFallsBackToTheStageDefault()
        {
            Assert.That(_wardrobe.DefaultFor("male", "high", "nothing").id, Is.EqualTo("high_uniform"));
        }

        [Test]
        public void EveryOutfitHasAName()
        {
            foreach (OutfitData outfit in _table.outfits)
            {
                Assert.That(outfit.name, Is.Not.Empty, outfit.id);
                Assert.That(outfit.top, Is.Not.Empty, outfit.id);
                Assert.That(outfit.bottom, Is.Not.Empty, outfit.id);
                Assert.That(outfit.shoes, Is.Not.Empty, outfit.id);
            }
        }

        // 군복은 병역 때만 입혀요: 가게에도 없고 누구의 기본 옷도 아니에요 (게시판 71).
        [Test]
        public void MilitaryUniformIsNeitherSoldNorDefault()
        {
            OutfitData uniform = _wardrobe.Find("military_uniform");
            Assert.That(uniform, Is.Not.Null);
            Assert.That(uniform.defaults, Is.Empty);
            Assert.That(_wardrobe.Shop.Any(o => o.id == uniform.id), Is.False);
        }

        [Test]
        public void ShopHasCoinItemsAndPaidSlotsButNoDefaults()
        {
            List<OutfitData> shop = _wardrobe.Shop.ToList();
            Assert.That(shop.Any(o => o.id == "shop_doctor" && o.price > 0), Is.True);
            Assert.That(shop.Any(Wardrobe.IsPaid), Is.True);
            Assert.That(shop.Any(Wardrobe.IsDefault), Is.False);
        }

        [Test]
        public void BuyingNeedsEnoughCoinsAndEquipsTheOutfit()
        {
            var closet = new Closet(new ClosetData());
            OutfitData doctor = _wardrobe.Find("shop_doctor");
            Assert.That(closet.Buy(doctor), Is.EqualTo(BuyResult.NotEnoughCoins));
            closet.Earn(doctor.price + 5);
            Assert.That(closet.Buy(doctor), Is.EqualTo(BuyResult.Bought));
            Assert.That(closet.Coins, Is.EqualTo(5));
            Assert.That(closet.Equipped, Is.EqualTo("shop_doctor"));
            Assert.That(closet.Buy(doctor), Is.EqualTo(BuyResult.AlreadyOwned));
            Assert.That(closet.Coins, Is.EqualTo(5));
        }

        [Test]
        public void PaidAndDefaultOutfitsAreNotSoldForCoins()
        {
            var closet = new Closet(new ClosetData { coins = 99999 });
            Assert.That(closet.Buy(_wardrobe.Find("premium_white_suit")), Is.EqualTo(BuyResult.NotForCoins));
            Assert.That(closet.Buy(_wardrobe.Find("kid_play")), Is.EqualTo(BuyResult.NotForCoins));
            Assert.That(closet.Coins, Is.EqualTo(99999));
        }

        [Test]
        public void EquipOnlyOwnedOutfitsAndEmptyMeansDefault()
        {
            var data = new ClosetData();
            data.owned.Add("shop_mint_hoodie");
            var closet = new Closet(data);
            Assert.That(closet.Equip("shop_doctor"), Is.False);
            Assert.That(closet.Equip("shop_mint_hoodie"), Is.True);
            Assert.That(_wardrobe.Wear("male", "middle", null, closet).id, Is.EqualTo("shop_mint_hoodie"));
            Assert.That(closet.Equip(null), Is.True);
            Assert.That(_wardrobe.Wear("male", "middle", null, closet).id, Is.EqualTo("middle_uniform"));
        }

        [Test]
        public void OutfitThatDoesNotFitTheStageFallsBackToDefault()
        {
            var data = new ClosetData { equipped = "shop_doctor" };
            data.owned.Add("shop_doctor");
            var closet = new Closet(data);
            Assert.That(_wardrobe.Wear("female", "elementary", null, closet).id, Is.EqualTo("kid_play_skirt"));
            Assert.That(_wardrobe.Wear("female", "worker", null, closet).id, Is.EqualTo("shop_doctor"));
        }

        [Test]
        public void CoinsArePaidOncePerYearAndOnceAtTheEnding()
        {
            var coins = new LifeCoins();
            Assert.That(coins.ForYears(1), Is.EqualTo(LifeCoins.PerYear));
            Assert.That(coins.ForYears(1), Is.EqualTo(0));
            Assert.That(coins.ForYears(3), Is.EqualTo(LifeCoins.PerYear * 2));
            Assert.That(coins.ForEnding(), Is.EqualTo(LifeCoins.EndingBonus));
            Assert.That(coins.ForEnding(), Is.EqualTo(0));
        }

        [TestCase("male")]
        [TestCase("female")]
        public void RolledHairFitsTheGenderAndTurnsGreyWhenOld(string gender)
        {
            Appearance look = Appearance.Roll(_table, gender, new FakeRandom(0.9));
            HairStyleData young = look.Style(_table, gender, "high");
            HairStyleData old = look.Style(_table, gender, "senior");
            Assert.That(young.senior, Is.False);
            Assert.That(young.genders.Length == 0 || young.genders.Contains(gender), Is.True);
            Assert.That(old.senior, Is.True);
            Assert.That(_table.senior_hair_colors, Does.Contain(look.HairColorOf(_table, "senior")));
            Assert.That(look.Glasses, Is.False);
        }

        [Test]
        public void DeveloperWearsHoodieJeansGlassesAndHoldsALaptop()
        {
            List<CharacterLayer> layers = LayersFor("job_developer", "worker");
            Assert.That(Parts(layers), Does.Contain("top_hoodie").And.Contain("leg_jeans").And.Contain("glasses"));
            CharacterLayer last = layers[layers.Count - 1];
            Assert.That(last.Part, Is.EqualTo("laptop"));
            Assert.That(last.Slot, Is.EqualTo(CharacterLayers.ArmFront));
        }

        [Test]
        public void DoctorGownHasCoatSleevesAndStethoscope()
        {
            List<string> parts = Parts(LayersFor("shop_doctor", "worker"));
            Assert.That(parts, Does.Contain("outer_coat").And.Contain("sleeve_outer").And.Contain("stethoscope"));
        }

        [Test]
        public void SkirtShowsLegsAndBackLimbsAreShaded()
        {
            List<CharacterLayer> layers = LayersFor("middle_uniform_skirt", "middle");
            Assert.That(Parts(layers), Does.Contain("leg_skin").And.Contain("hips_skirt").And.Not.Contain("leg_pants"));
            Assert.That(layers.Where(l => l.Slot == CharacterLayers.LegBack).All(l => l.Back), Is.True);
            Assert.That(layers.Where(l => l.Slot == CharacterLayers.ArmFront).Any(l => l.Back), Is.False);
            Assert.That(layers.First(l => l.Part == "top_shirt").Color, Is.EqualTo("#F4F3EF"));
        }

        private List<CharacterLayer> LayersFor(string outfitId, string stage)
        {
            Appearance look = Appearance.Roll(_table, "female", new FakeRandom(0.9));
            return CharacterLayers.For(_table, look, _wardrobe.Find(outfitId), "female", stage);
        }

        private static List<string> Parts(List<CharacterLayer> layers) => layers.Select(l => l.Part).ToList();
    }
}
