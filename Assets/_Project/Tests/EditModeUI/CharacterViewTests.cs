using NthLife.Characters;
using NthLife.DataModels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 부품 캐릭터가 있으면 사람을, 없으면 기존 도형 자리를 보여 줘요. 팔·다리·눈이 움직여요 (결정 297).
    /// </summary>
    public sealed class CharacterViewTests
    {
        private CharacterParts _parts;
        private GameObject _root;
        private GameObject _placeholder;
        private CharacterRig[] _slots;
        private CharacterView _view;

        [SetUp]
        public void SetUp()
        {
            _parts = AssetDatabase.LoadAssetAtPath<CharacterParts>("Assets/_Project/Art/UI/CharacterParts.asset");
            _root = new GameObject("scene", typeof(RectTransform));
            _placeholder = new GameObject("placeholder", typeof(RectTransform));
            _placeholder.transform.SetParent(_root.transform, false);
            _slots = new[] { Slot(_parts), Slot(_parts) };
            _view = _root.AddComponent<CharacterView>();
            _view.Init(_slots, _placeholder);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private CharacterRig Slot(CharacterParts parts)
        {
            var cell = new GameObject("cell", typeof(RectTransform));
            cell.transform.SetParent(_root.transform, false);
            ((RectTransform)cell.transform).sizeDelta = new Vector2(120f, 180f);
            return CharacterRig.Create(parts, cell.transform);
        }

        [Test]
        public void KnownKeyDressesAPersonAndHidesPlaceholder()
        {
            _view.Show("male_elementary");
            Assert.That(_slots[0].Dressed, Is.True);
            Assert.That(_slots[0].OutfitId, Is.EqualTo("kid_play"));
            Assert.That(_slots[1].gameObject.activeSelf, Is.False);
            Assert.That(_placeholder.activeSelf, Is.False);
        }

        [Test]
        public void UnknownKeyKeepsPlaceholder()
        {
            _view.Show("male_elementary");
            _view.Show("nobody");
            Assert.That(_slots[0].gameObject.activeSelf, Is.False);
            Assert.That(_placeholder.activeSelf, Is.True);
        }

        [Test]
        public void MissingPartsKeepPlaceholder()
        {
            _view.Init(new[] { Slot(null) }, _placeholder);
            _view.Show("male_elementary");
            Assert.That(_placeholder.activeSelf, Is.True);
        }

        [Test]
        public void BreathingStaysSmallAndRepeats()
        {
            Assert.That(CharacterView.BreathScale(0f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(CharacterView.BreathScale(CharacterView.BreathSeconds / 2f), Is.EqualTo(1.02f).Within(0.0001f));
            Assert.That(CharacterView.BreathScale(CharacterView.BreathSeconds), Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void WalkingLiftsOneFootThenTheOther()
        {
            _view.Show("female_middle");
            float cycle = 1f / CharacterPose.WalkCycles;
            _slots[0].Pose(CharacterPose.For("walk", cycle * 0.25f));
            Texture first = _slots[0].Image;
            Assert.That(_slots[0].Shown.Step, Is.EqualTo(1));
            _slots[0].Pose(CharacterPose.For("walk", cycle * 0.75f));
            Assert.That(_slots[0].Shown.Step, Is.EqualTo(2));
            Assert.That(_slots[0].Image, Is.Not.SameAs(first), "발을 바꾸면 다른 그림이에요");
        }

        [Test]
        public void TheLegMovingForwardBendsItsKneeAndTheOtherStaysStraight()
        {
            CharacterPose pose = CharacterPose.For("walk", 0f);
            Assert.That(pose.LegFront.Bend, Is.GreaterThan(pose.LegBack.Bend + 20f));
            Assert.That(pose.LegBack.Bend, Is.LessThan(10f));
        }

        [Test]
        public void ArmsSwingAgainstTheLegs()
        {
            CharacterPose walk = CharacterPose.For("walk", 0.2f);
            Assert.That(Mathf.Sign(walk.LegFront.Swing), Is.EqualTo(-Mathf.Sign(walk.ArmFront.Swing)));
        }

        [Test]
        public void TheBodyDipsWhenTheLegsSpreadSoTheFootStaysOnTheGround()
        {
            Assert.That(CharacterPose.For("walk", 0f).Bob, Is.EqualTo(0f).Within(0.0001f));
            float quarter = 1f / (4f * CharacterPose.WalkCycles);
            Assert.That(CharacterPose.For("walk", quarter).Bob, Is.LessThan(-0.02f));
        }

        [Test]
        public void EyesBlinkNowAndThen()
        {
            Assert.That(CharacterPose.For("idle", 0.07f).Eyes, Is.LessThan(0.3f));
            Assert.That(CharacterPose.For("idle", 1f).Eyes, Is.EqualTo(1f));
            Assert.That(CharacterPose.For("rest", 1f).Eyes, Is.LessThan(0.3f));
            _view.Show("male_high");
            _slots[0].Pose(CharacterPose.For("idle", 0.07f));
            Assert.That(_slots[0].Shown.Eyes, Is.EqualTo(2));
            _slots[0].Pose(CharacterPose.For("idle", 1f));
            Assert.That(_slots[0].Shown.Eyes, Is.EqualTo(0));
        }

        [Test]
        public void EveryOutfitAndHairBuildsAPixelPerson()
        {
            OutfitTable table = _parts.Wardrobe.Table;
            foreach (OutfitData outfit in table.outfits)
            {
                foreach (HairStyleData hair in table.hairstyles)
                {
                    var look = new Appearance { Hair = hair.id, Glasses = true };
                    _slots[0].Dress(look, outfit, "female", hair.senior ? "senior" : "high");
                    Assert.That(_slots[0].Dressed, Is.True, outfit.id + " / " + hair.id);
                    Assert.That(_slots[0].Image, Is.Not.Null);
                }
            }

            _slots[0].Dress(null, null, null, null);
            Assert.That(_slots[0].Dressed, Is.False);
        }

        // 보관함이 넘치면 안 쓰는 그림은 메모리에서 지우고, 자세를 한 번만 잡은 사람의 그림은 남겨요 (게시판 28).
        [Test]
        public void FullPictureCacheFreesOnlyUnusedPictures()
        {
            _view.Show("female_high");
            Texture kept = _slots[0].Image;
            Texture dropped = null;
            for (int i = 0; i < 900; i++)
            {
                var outfit = new OutfitData { id = "t", top = "tee", bottom = "pants", shoes = "sneaker" };
                outfit.colors.top = "#" + i.ToString("X6");
                _slots[1].Dress(new Appearance(), outfit, "male", "high");
                dropped = i == 0 ? _slots[1].Image : dropped;
            }

            Assert.That(dropped == null, Is.True, "안 쓰는 그림은 지워요");
            Assert.That(kept != null && _slots[0].Image == kept, Is.True, "쓰는 그림은 그대로예요");
        }

        [Test]
        public void ChildrenAreSmallerThanAdultsAndHeadsAreBigger()
        {
            _view.Show("male_elementary", "male_worker");
            Assert.That(_slots[0].Look.Scale.x, Is.LessThan(_slots[1].Look.Scale.x));
            Assert.That(_slots[0].Look.Scale.z, Is.GreaterThan(_slots[1].Look.Scale.z));
        }

        [Test]
        public void SamePoseSharesOnePictureAndTurningLeftOnlyFlipsIt()
        {
            _view.Show("female_high");
            _slots[0].Pose(new CharacterPose { Yaw = 18f, Eyes = 1f });
            Texture right = _slots[0].Image;
            _slots[1].Dress(new Appearance(), _parts.Wardrobe.DefaultFor("female", "high", "science"), "female", "high");
            _slots[0].Pose(new CharacterPose { Yaw = -18f, Eyes = 1f });
            Assert.That(_slots[0].Image, Is.SameAs(right));
            Assert.That(_slots[0].Shown.Left, Is.True);
        }
    }
}
