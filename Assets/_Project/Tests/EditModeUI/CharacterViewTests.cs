using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 그림이 있으면 캐릭터를, 없으면 기존 도형 자리를 보여 줘요.
    /// </summary>
    public sealed class CharacterViewTests
    {
        private CharacterSet _set;
        private Sprite _sprite;
        private GameObject _root;
        private GameObject _placeholder;
        private Image[] _slots;
        private CharacterView _view;

        [SetUp]
        public void SetUp()
        {
            _sprite = Sprite.Create(new Texture2D(4, 6), new Rect(0, 0, 4, 6), Vector2.zero);
            _set = ScriptableObject.CreateInstance<CharacterSet>();
            _set.Set(new[] { new CharacterSet.Entry("male_elementary", _sprite) });
            _root = new GameObject("scene", typeof(RectTransform));
            _placeholder = new GameObject("placeholder", typeof(RectTransform));
            _placeholder.transform.SetParent(_root.transform, false);
            _slots = new[] { Slot("a"), Slot("b") };
            _view = _root.AddComponent<CharacterView>();
            _view.Init(_set, _slots, _placeholder);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_set);
            Object.DestroyImmediate(_sprite);
        }

        private Image Slot(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_root.transform, false);
            return go.GetComponent<Image>();
        }

        [Test]
        public void SetFindsOnlyKnownKeys()
        {
            Assert.That(_set.Find("male_elementary"), Is.SameAs(_sprite));
            Assert.That(_set.Find("female_elementary"), Is.Null);
            Assert.That(_set.Find(null), Is.Null);
        }

        [Test]
        public void KnownKeyShowsSpriteAndHidesPlaceholder()
        {
            _view.Show("male_elementary");
            Assert.That(_slots[0].gameObject.activeSelf, Is.True);
            Assert.That(_slots[0].sprite, Is.SameAs(_sprite));
            Assert.That(_slots[1].gameObject.activeSelf, Is.False);
            Assert.That(_placeholder.activeSelf, Is.False);
        }

        [Test]
        public void UnknownKeyKeepsPlaceholder()
        {
            _view.Show("male_elementary");
            _view.Show("female_middle");
            Assert.That(_slots[0].gameObject.activeSelf, Is.False);
            Assert.That(_placeholder.activeSelf, Is.True);
        }

        [Test]
        public void MissingSetKeepsPlaceholder()
        {
            _view.Init(null, _slots, _placeholder);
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
    }
}
