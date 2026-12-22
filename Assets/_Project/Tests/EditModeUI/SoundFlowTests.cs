using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
using NthLife.Life;
using NthLife.Save;
using NthLife.Tests;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>게임 흐름이 알맞은 때에 소리와 진동을 부르는지 봐요 (게시판 7). 한 프레임은 LateUpdate 한 번이에요.</summary>
    public sealed class SoundFlowTests
    {
        private readonly List<string> _played = new List<string>();
        private int _buzzes;

        // 지금까지 난 소리는 버리고 이 뒤의 소리만 모아요.
        private void Listen(TownRig rig)
        {
            var player = rig.Get<SoundPlayer>("_sound");
            player.Output = clip => _played.Add(clip.name);
            player.Vibrator = () => _buzzes++;
            Frame(rig);
            _played.Clear();
            _buzzes = 0;
        }

        private static void Frame(TownRig rig)
        {
            rig.Call("LateUpdate");
            rig.Set("_locked", false);
        }

        private string[] Heard(TownRig rig)
        {
            _played.Clear();
            Frame(rig);
            return _played.ToArray();
        }

        [Test]
        public void ClosingACardSoundsOnceAndRedrawingItDoesNot()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                Listen(rig);
                rig.Call("OpenMenu");
                Assert.That(Heard(rig), Is.Empty);
                rig.Call("OpenSettings");
                Assert.That(Heard(rig), Is.Empty, "카드가 다른 카드로 바뀌면 닫힌 게 아니에요");
                rig.Call("CloseWorkCard");
                Assert.That(Heard(rig), Is.EqualTo(new[] { "Close" }));
                Assert.That(Heard(rig), Is.Empty);
            }
        }

        [Test]
        public void SettingsButtonTurnsSoundOffAndOn()
        {
            using (TownRig rig = TownRig.AtAcademy(new MemorySaveStore()))
            {
                Listen(rig);
                rig.Call("OnSettingToggled", SettingKey.Sound);
                SoundPlayer.Play(SfxId.Tap);
                Assert.That(Heard(rig), Is.Empty);
                Assert.That(rig.Reload().Data.account.settings.sound_on, Is.False, "껐다 켜도 남아요");
                rig.Call("OnSettingToggled", SettingKey.Sound);
                SoundPlayer.Play(SfxId.Tap);
                Assert.That(Heard(rig), Is.EqualTo(new[] { "Tap" }), "켜면 바로 들려요");
            }
        }

        [Test]
        public void WorkEventBubbleSoundsAndVibratesOnlyWhenNew()
        {
            using (TownRig rig = TownRig.AtWork(WorkPlay.Begin()))
            {
                Listen(rig);
                WorkEvents events = rig.Get<WorkSession>("_work").Events;
                events.Schedule(WorkEventKind.ServerOutage, 0);
                events.PassDay(0, true);
                Assert.That(events.Active, Is.Not.Null);
                Assert.That(Heard(rig), Is.EqualTo(new[] { "Bubble" }));
                Assert.That(_buzzes, Is.EqualTo(1));
                rig.Call("OpenMenu");
                Frame(rig);
                rig.Call("CloseWorkCard");
                Assert.That(Heard(rig), Is.EqualTo(new[] { "Close" }), "카드에 가렸다 다시 보인 말풍선은 새것이 아니에요");
                Assert.That(_buzzes, Is.EqualTo(1));
            }
        }

        [Test]
        public void FinishingAClaimedEventSoundsDone()
        {
            using (TownRig rig = TownRig.AtWork(WorkPlay.Begin()))
            {
                Listen(rig);
                rig.Call("OpenWorkEvent", new WorkEvent(WorkEventKind.DeadlineOvertime), null);
                rig.Set("_claimedEvent", (int)WorkEventKind.DeadlineOvertime);
                Frame(rig);
                rig.Call("CloseWorkCard");
                Assert.That(Heard(rig), Is.EqualTo(new[] { "WorkDone" }));
            }
        }

        // 카드가 떠 있는 동안(시간이 멈춤) 돈이 움직이면 그 방향의 소리예요.
        [Test]
        public void MoneyMovedOnACardSoundsItsDirection()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                Listen(rig);
                rig.Session.AddMoney(10_000);
                Assert.That(Heard(rig), Is.Empty, "마을에서 바뀐 돈은 돈 칩 글자가 소리 내요");
                rig.Call("OpenMenu");
                Frame(rig);
                rig.Session.AddMoney(10_000);
                Assert.That(Heard(rig), Is.EqualTo(new[] { "MoneyIn" }));
                rig.Session.AddMoney(-10_000);
                Assert.That(Heard(rig), Is.EqualTo(new[] { "MoneyOut" }));
            }
        }

        [Test]
        public void NoSoundWhileOfflineCatchUpRuns()
        {
            using (TownRig rig = TownRig.AtWork(WorkPlay.Begin()))
            {
                Listen(rig);
                rig.Set("_offlineRunning", true);
                rig.Grade.Hud.FloatMoney("+₩10,000");
                rig.Set("_offlineRunning", false);
                Assert.That(Heard(rig), Is.Empty);
                rig.Grade.Hud.FloatMoney("+₩10,000");
                Assert.That(Heard(rig).Single(), Is.EqualTo("MoneyIn"));
            }
        }
    }
}
