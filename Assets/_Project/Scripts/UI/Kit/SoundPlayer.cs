using System;
using System.Collections.Generic;
using NthLife.DataModels;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 효과음 종류예요 (게시판 7). 이름이 Assets/_Project/Audio/Sfx의 소리 파일 이름이에요 (docs/소리_목록.md).
    /// </summary>
    public enum SfxId
    {
        /// <summary>누르기.</summary>
        Tap,
        /// <summary>창 닫기.</summary>
        Close,
        /// <summary>돈 들어옴.</summary>
        MoneyIn,
        /// <summary>돈 나감.</summary>
        MoneyOut,
        /// <summary>말풍선.</summary>
        Bubble,
        /// <summary>업무 끝.</summary>
        WorkDone,
        /// <summary>문제 맞음.</summary>
        Right,
        /// <summary>문제 틀림.</summary>
        Wrong,
        /// <summary>합격·승진.</summary>
        Success,
        /// <summary>아기.</summary>
        Baby,
        /// <summary>핸드폰.</summary>
        Phone,
        /// <summary>위험해서 시간이 멈춤.</summary>
        TimeStop,
    }

    /// <summary>
    /// 소리와 진동을 내는 한 곳이에요 (게시판 7). 어디서든 <see cref="Play"/>로 부탁하면 그 프레임 끝(<see cref="Flush"/>)에
    /// 종류마다 한 번만 나요. 설정을 꺼 두었거나 꺼 둔 동안을 따라잡는 중이거나 소리 파일이 없으면 조용히 넘어가요.
    /// </summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        private static SoundPlayer s_current;

        private readonly SortedSet<SfxId> _due = new SortedSet<SfxId>();
        private bool _buzzDue;
        private UiAssets _assets;
        private Func<SettingsData> _settings;
        private Func<bool> _catchingUp;

        /// <summary>소리를 내는 곳이에요. 테스트가 바꿔 끼워요.</summary>
        public Action<AudioClip> Output { get; set; }

        /// <summary>진동을 울리는 곳이에요. 테스트가 바꿔 끼워요.</summary>
        public Action Vibrator { get; set; }

        /// <summary>
        /// host에 달아요. 씬을 다시 만들지 않아도 되게 소리 내는 칸과 듣는 귀(씬 카메라에는 없어요)도 여기서 달아요.
        /// </summary>
        public static SoundPlayer Create(GameObject host, UiAssets assets, Func<SettingsData> settings,
            Func<bool> catchingUp)
        {
            var player = host.AddComponent<SoundPlayer>();
            player._assets = assets;
            player._settings = settings;
            player._catchingUp = catchingUp;
            var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            player.Output = source.PlayOneShot;
            player.Vibrator = VibrateDevice;
            if (FindAnyObjectByType<AudioListener>() == null)
            {
                host.AddComponent<AudioListener>();
            }

            s_current = player;
            return player;
        }

        /// <summary>이번 프레임에 이 소리를 부탁해요.</summary>
        public static void Play(SfxId id)
        {
            if (s_current != null && !s_current._catchingUp())
            {
                s_current._due.Add(id);
            }
        }

        /// <summary>
        /// 손해뿐인 줄인지예요 (결정 704). 돈 칩 글자의 색과 소리가 같이 써요. "+₩"가 섞이면 벌이로 보고, "가게 빚"은 늘면(+)
        /// 손해예요.
        /// </summary>
        public static bool IsLoss(string line) => line.StartsWith("가게 빚 ", StringComparison.Ordinal)
            ? line.Contains("+₩")
            : line.Contains("−₩") && !line.Contains("+₩");

        /// <summary>돈 칩 글자에 맞는 소리예요: 먼저 뜨는 돈 줄이 손해면 나감, 아니면 들어옴, 돈이 아니면 없어요.</summary>
        public static void PlayMoney(string text)
        {
            foreach (string line in text.Split('\n'))
            {
                if (line.Contains("+₩") || line.Contains("−₩"))
                {
                    Play(IsLoss(line) ? SfxId.MoneyOut : SfxId.MoneyIn);
                    return;
                }
            }
        }

        /// <summary>이번 프레임에 짧은 진동을 부탁해요. 합격·승진과 새 사건 말풍선에만 써요.</summary>
        public static void Buzz()
        {
            if (s_current != null && !s_current._catchingUp())
            {
                s_current._buzzDue = true;
            }
        }

        /// <summary>
        /// 부탁받은 것을 내고 비워요 (프레임 끝에 한 번). 설정은 지금 값을 봐서, 끄는 버튼부터 조용하고 켜는 버튼부터 들려요.
        /// </summary>
        public void Flush()
        {
            SettingsData settings = _settings();
            if (settings.sound_on && _due.Count > 0)
            {
                foreach (SfxId id in _due)
                {
                    PlayClip(id);
                }
            }

            if (_buzzDue && settings.vibration_on)
            {
                Vibrator();
            }

            _due.Clear();
            _buzzDue = false;
        }

        // 누르기·닫기는 같은 프레임에 더 뜻이 있는 소리(차례가 뒤인 소리)가 있으면 쉬어요.
        private void PlayClip(SfxId id)
        {
            AudioClip clip = id <= SfxId.Close && id != _due.Max ? null : _assets.Sfx(id);
            if (clip != null)
            {
                Output(clip);
            }
        }

        // 아이폰의 약한 진동은 네이티브 코드가 필요해서 기본 진동만 써요 (게시판 7).
        private static void VibrateDevice()
        {
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
