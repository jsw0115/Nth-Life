using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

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
        public void WalkingSwingsLegsAndArmsAgainstEachOther()
        {
            _view.Show("female_middle");
            float before = Piece("arm_skin", 1).localEulerAngles.z;
            _slots[0].Pose(CharacterPose.For("walk", 0.1f));
            float after = Piece("arm_skin", 1).localEulerAngles.z;
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(before, after)), Is.GreaterThan(5f));
            CharacterPose walk = CharacterPose.For("walk", 0.1f);
            Assert.That(Mathf.Sign(walk.LegFront), Is.EqualTo(-Mathf.Sign(walk.ArmFront)));
        }

        [Test]
        public void EyesBlinkNowAndThen()
        {
            Assert.That(CharacterPose.For("idle", 0.07f).Eyes, Is.LessThan(0.3f));
            Assert.That(CharacterPose.For("idle", 1f).Eyes, Is.EqualTo(1f));
            Assert.That(CharacterPose.For("rest", 1f).Eyes, Is.LessThan(0.3f));
        }

        [Test]
        public void EveryOutfitAndHairHasAllItsParts()
        {
            OutfitTable table = _parts.Wardrobe.Table;
            foreach (OutfitData outfit in table.outfits)
            {
                foreach (HairStyleData hair in table.hairstyles)
                {
                    var look = new Appearance { Hair = hair.id, Glasses = true };
                    string stage = hair.senior ? "senior" : "high";
                    foreach (CharacterLayer layer in CharacterLayers.For(table, look, outfit, "female", stage))
                    {
                        Assert.That(_parts.Find(layer.Part)?.sprite, Is.Not.Null, outfit.id + " / " + layer.Part);
                    }
                }
            }
        }

        // 같은 이름의 부품 가운데 n번째 (0: 뒤 팔, 1: 앞 팔).
        private RectTransform Piece(string name, int nth)
        {
            return _slots[0].GetComponentsInChildren<Image>(true).Where(i => i.name == name)
                .Select(i => i.rectTransform).ElementAt(nth);
        }
    }
}
