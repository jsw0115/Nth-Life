using System;
using System.Collections.Generic;
using NthLife.DataModels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 효과음과 진동의 규칙: 설정을 끄면 안 나고, 한 프레임에 종류마다 한 번이고, 소리 파일이 없어도 멈추지 않아요
    /// (게시판 7, 결정 583).
    /// </summary>
    public sealed class SoundPlayerTests
    {
        private readonly List<string> _played = new List<string>();
        private readonly SettingsData _settings = new SettingsData();
        private GameObject _host;
        private UiAssets _empty;
        private bool _quiet;
        private int _buzzes;

        [SetUp]
        public void SetUp()
        {
            _played.Clear();
            _settings.sound_on = _settings.vibration_on = true;
            _quiet = false;
            _buzzes = 0;
            _host = new GameObject("소리 테스트");
            _empty = ScriptableObject.CreateInstance<UiAssets>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            Object.DestroyImmediate(_empty);
        }

        private static UiAssets Assets() =>
            AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");

        private SoundPlayer Player(UiAssets assets)
        {
            SoundPlayer player = SoundPlayer.Create(_host, assets, () => _settings, () => _quiet);
            player.Output = clip => _played.Add(clip.name);
            player.Vibrator = () => _buzzes++;
            return player;
        }

        [Test]
        public void EveryIdHasAShortClip()
        {
            foreach (SfxId id in Enum.GetValues(typeof(SfxId)))
            {
                AudioClip clip = Assets().Sfx(id);
                Assert.That(clip, Is.Not.Null, $"{id} 소리 파일이 있어요");
                Assert.That(clip.length, Is.LessThanOrEqualTo(id == SfxId.Tap ? 0.15f : 1.2f), id.ToString());
            }
        }

        [Test]
        public void PlaysOncePerIdInAFrame()
        {
            SoundPlayer player = Player(Assets());
            SoundPlayer.Play(SfxId.MoneyIn);
            SoundPlayer.Play(SfxId.MoneyIn);
            player.Flush();
            Assert.That(_played, Is.EqualTo(new[] { "MoneyIn" }));
            player.Flush();
            Assert.That(_played.Count, Is.EqualTo(1), "다음 프레임에 다시 나지 않아요");
            SoundPlayer.Play(SfxId.MoneyIn);
            player.Flush();
            Assert.That(_played.Count, Is.EqualTo(2));
        }

        // 버튼 하나가 카드를 닫고 돈을 넣으면 누르기·닫기 소리는 겹치지 않고 뜻이 있는 소리만 나요.
        [Test]
        public void TapAndCloseGiveWayToOtherSounds()
        {
            SoundPlayer player = Player(Assets());
            SoundPlayer.Play(SfxId.Tap);
            SoundPlayer.Play(SfxId.Close);
            player.Flush();
            Assert.That(_played, Is.EqualTo(new[] { "Close" }));
            _played.Clear();
            SoundPlayer.Play(SfxId.Tap);
            SoundPlayer.Play(SfxId.Close);
            SoundPlayer.Play(SfxId.WorkDone);
            player.Flush();
            Assert.That(_played, Is.EqualTo(new[] { "WorkDone" }));
        }

        [Test]
        public void SettingsOffMeansNoSoundAndNoVibration()
        {
            SoundPlayer player = Player(Assets());
            _settings.sound_on = false;
            SoundPlayer.Play(SfxId.Success);
            SoundPlayer.Buzz();
            player.Flush();
            Assert.That(_played, Is.Empty);
            Assert.That(_buzzes, Is.EqualTo(1), "진동은 소리와 따로예요");
            _settings.sound_on = true;
            _settings.vibration_on = false;
            SoundPlayer.Play(SfxId.Success);
            SoundPlayer.Buzz();
            player.Flush();
            Assert.That(_played, Is.EqualTo(new[] { "Success" }));
            Assert.That(_buzzes, Is.EqualTo(1));
        }

        [Test]
        public void NothingIsHeardWhileCatchingUp()
        {
            SoundPlayer player = Player(Assets());
            _quiet = true;
            SoundPlayer.Play(SfxId.MoneyIn);
            SoundPlayer.Buzz();
            _quiet = false;
            player.Flush();
            Assert.That(_played, Is.Empty, "꺼 둔 동안의 소리는 돌아온 뒤에도 안 나요");
            Assert.That(_buzzes, Is.EqualTo(0));
        }

        [Test]
        public void MissingClipOrPlayerIsSafe()
        {
            SoundPlayer player = Player(_empty);
            SoundPlayer.Play(SfxId.Tap);
            Assert.DoesNotThrow(player.Flush);
            Assert.That(_played, Is.Empty);
            Object.DestroyImmediate(player);
            Assert.DoesNotThrow(() => SoundPlayer.Play(SfxId.Tap));
            Assert.DoesNotThrow(SoundPlayer.Buzz);
        }

        // Main 씬의 카메라에는 듣는 귀(AudioListener)가 없어요. 없으면 실기기에서 아무 소리도 안 나요.
        [Test]
        public void BringsItsOwnListener()
        {
            Player(_empty);
            Assert.That(Object.FindObjectsByType<AudioListener>().Length, Is.EqualTo(1));
        }

        [TestCase("+₩3,000,000", "MoneyIn")]
        [TestCase("+₩3,000,000 · 생활비 대출 −₩200,000", "MoneyIn")]
        [TestCase("생활비 대출 −₩200,000", "MoneyOut")]
        [TestCase("복권 꽝", null)]
        [TestCase("부모님 잔소리… 멘탈 −2", null)]
        [TestCase("가게 빚 +₩354,395", "MoneyOut")] // 빚이 늘면 손해예요. 글자 색과 같아요 (결정 704)
        [TestCase("가게 빚 −₩354,395", "MoneyIn")]
        [TestCase("가게 −₩354,395\n+₩1,000", "MoneyOut")] // 소리는 먼저 뜨는 줄을 따라요
        public void MoneyFloatSoundFollowsItsSign(string text, string expected)
        {
            SoundPlayer player = Player(Assets());
            SoundPlayer.PlayMoney(text);
            player.Flush();
            Assert.That(_played, Is.EqualTo(expected == null ? Array.Empty<string>() : new[] { expected }));
        }
    }
}
