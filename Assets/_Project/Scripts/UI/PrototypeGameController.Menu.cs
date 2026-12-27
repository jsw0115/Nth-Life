using System;
using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 어른 마을 메뉴·상점·설정과 계정 저장을 마을에 이어요 (구현계획_어른메뉴 Task 4, 결정 299·300·352·359·377·378).
    /// 코인·옷·설정은 세이브(<see cref="SaveData.account"/>) 하나에 두고, 바꿀 때마다 저장해요. 메뉴 카드가 떠 있는
    /// 동안은 <c>_workCard</c>가 PopupOpen이라 시간이 멈춰요. 앱보다 새로운 세이브와 읽지 못한 세이브는 덮어쓰지 않고
    /// 안내 카드만 한 번 띄워요 (M9, 결정 425·426).
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        // 아직 보여 주지 않은 저장 안내예요 (M9, 결정 426). 앱을 켜고 첫 인생이 시작될 때 카드로 한 번 보여 주고 비워요.
        // 상태 줄에는 붙이지 않아요 (가장 긴 상태 줄이 네 줄이 되어 화면을 넘어요).
        private string _saveNotice = string.Empty;
        private GameSaveStore _saves;

        // 세이브를 불러와 옷장과 코인 알약을 채워요. 테스트는 _saves에 메모리 저장소를 미리 넣어 둬요 (결정 299).
        // 저장소를 열거나 읽다 어떤 예외가 나도 앱이 멈추지 않게, 쓰지 않는 창구로 바꿔 시작해요 (결정 425).
        private void OpenSaves()
        {
            try
            {
                _saves ??= new GameSaveStore(new SaveSystem(
                    new FileSaveStore(Application.persistentDataPath), new UnitySaveSerializer(), SaveKeys.App));
                _saves.Load();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Prototype] 세이브 저장소를 열지 못했어요. 이번에는 저장하지 않아요: " + e.Message);
                _saves = GameSaveStore.Unavailable();
            }

            BindAccount();
            AnnounceSaveStatus();
        }

        // 지금 세이브의 계정에 옷장·업적·코인 알약·글자 크기를 맞춰요 (앱을 켤 때와 계정을 지운 뒤).
        private void BindAccount()
        {
            _closet = new Closet(_saves.Data.account.closet);
            _book = new AchievementBook(_saves.Data.account);
            _grade.SetCoins(_closet.Coins);
            ApplyTextSize();
        }

        // 화면을 만드는 팩토리예요. 글자 배율을 들고 있어서 뒤에 만드는 글자도 커져요 (결정 650).
        private UiFactory _ui;

        // 글자 크기 설정을 화면의 글자에 맞춰요: 있던 글자는 비율만큼 바꿔요. 화면은 넓히지 않아요 (결정 650, 게시판 37).
        private void ApplyTextSize()
        {
            float scale = _saves.Data.account.settings.large_text ? UiTheme.LargeTextScale : 1f;
            if (Mathf.Approximately(scale, _ui.TextScale))
            {
                return;
            }

            float ratio = scale / _ui.TextScale;
            float gap = _ui.GapScale;
            _ui.TextScale = scale;
            ResizeScreens(ratio, _ui.GapScale / gap);
        }

        // 이미 만든 화면의 글자, 세로 사이, 글자에 맞춘 폭을 맞춰요.
        private void ResizeScreens(float text, float gap)
        {
            ScreenView[] views = Views();
            foreach (TMP_Text label in views.SelectMany(v => v.GetComponentsInChildren<TMP_Text>(true)).Distinct())
            {
                UiFactory.Rescale(label, text);
            }

            foreach (var column in views.SelectMany(v => v.GetComponentsInChildren<VerticalLayoutGroup>(true)).Distinct())
            {
                column.spacing *= gap;
            }

            RefitWidths(views);
        }

        // 위쪽 칩과 게이지 경고 꼬리표의 폭은 글자에서 재서 다시 맞춰요.
        private static void RefitWidths(ScreenView[] views)
        {
            foreach (HudBar hud in views.SelectMany(v => v.GetComponentsInChildren<HudBar>(true)))
            {
                hud.RefitChips();
            }

            foreach (GaugeBar bar in views.SelectMany(v => v.GetComponentsInChildren<GaugeBar>(true)))
            {
                bar.Refit();
            }
        }

        // 불러온 결과가 평소가 아니면 로그를 남기고 안내를 담아 둬요. 카드는 첫 인생이 시작될 때 떠요 (결정 426).
        private void AnnounceSaveStatus()
        {
            (string log, string notice) = SaveNoticeFor(_saves.Status);
            if (notice == null)
            {
                return;
            }

            Debug.LogWarning("[Prototype] " + log);
            _saveNotice = notice;
        }

        // 결과별 (로그, 안내 글자). 평소면 안내가 null이에요. 앞의 두 글자는 결정 426, 뒤의 둘은 제안이에요.
        private static (string, string) SaveNoticeFor(SaveLoadStatus status)
        {
            switch (status)
            {
                case SaveLoadStatus.NewerVersion:
                    return ("앱보다 새로운 세이브예요. 덮어쓰지 않아요 (저장 설계 7장)",
                        "저장되지 않아요 · 앱을 업데이트해 주세요");
                case SaveLoadStatus.Unreadable:
                    return ("세이브를 읽지 못했어요. 이번 실행에서는 저장하지 않아요 (결정 425)",
                        "저장되지 않아요 · 다시 켜 주세요");
                case SaveLoadStatus.RecoveredFromBackup:
                    return ("세이브가 깨져서 백업에서 불러왔어요", "저장 파일을 백업에서 불러왔어요");
                case SaveLoadStatus.Corrupt:
                    return ("세이브가 둘 다 깨져서 새로 시작해요", "저장 파일이 깨져서 새로 시작해요");
                default:
                    return (null, null);
            }
        }

        // 앱을 켜고 첫 인생이 시작될 때 저장 안내가 있으면 멈춤 카드로 한 번 보여 줘요. 보여 준 뒤에는 비워요 (결정 426).
        private void ShowSaveNoticeOnce()
        {
            if (_saveNotice.Length == 0)
            {
                return;
            }

            string notice = _saveNotice;
            _saveNotice = string.Empty;
            ShowCard(MenuPresenter.SaveNotice(notice, () => Guarded(CloseWorkCard)));
        }

        // 계정(코인·옷·설정)을 저장해요. 앱보다 새로운 세이브면 아무것도 쓰지 않아요 (결정 299, M3).
        private void SaveAccount()
        {
            if (_saves != null && _saves.CanWrite && !_saves.Commit())
            {
                Debug.LogWarning("[Prototype] 계정을 저장하지 못했어요. 앞 세이브는 그대로예요");
            }
        }

        // 앱이 백그라운드로 가면 간 때를 적고 저장해요 (저장 설계 2장, M3). 판을 저장할 수 있으면 판도 함께예요 (구현계획_저장
        // S3 ④·S4). 돌아오면 그날 도장을 한 번 찍어 보고, 지난 시간만큼 진행해요 (결정 358, 구현계획_오프라인 O9).
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _pausedAtUtc = UnixNow();
                SaveLifeOrAccount();
                return;
            }

            StampAttendance();
            RunOfflineAfterPause();
        }

        // 마을 위 [메뉴] 알약이에요. 카드(승진 시험 안내 등)가 떠 있으면 열지 않아요: 메뉴 카드가 그 카드를 덮고 [닫기]로 닫히면
        // 다음 칸이 시작되지 않아요 (결정 528). 노후 카드·은퇴 확인·포기 확인 카드 안에서 메뉴로 가는 길은 OpenMenu를 바로 불러요.
        private void OnMenuPressed()
        {
            if (!_workCard.gameObject.activeSelf)
            {
                OpenMenu();
            }
        }

        // [메뉴 · N코인] 알약: 옷장·상점·업적·설정 카드를 한 곳에서 골라요 (결정 377). 판이 진행 중이면 [이 판 포기하기]도
        // 있어요 (결정 433).
        private void OpenMenu()
        {
            Action abandon = LifeStarted ? () => Guarded(AskAbandonLife) : (Action)null;
            Action phone = LifeStarted && Retired ? () => Guarded(OpenPhoneFromOldAge) : (Action)null;
            ShowOpened(MenuPresenter.Menu(_closet.Coins, () => Guarded(OpenClosetFromCard), () => Guarded(OpenShop),
                () => Guarded(OpenAchievements), () => Guarded(OpenSettings), () => Guarded(CloseWorkCard), abandon,
                FamilyMenuAction(), RetireMenuButton() ?? DropoutMenuButton(), phone));
        }

        // 판 포기 확인 카드예요. [포기하기]는 판을 버리고, [취소]는 메뉴로 돌아가요 (결정 433).
        private void AskAbandonLife()
        {
            ShowOpened(MenuPresenter.AbandonLife(() => Guarded(AbandonLife), () => Guarded(OpenMenu)));
        }

        // 이어 한 판이 나중에 깨져도 빠져나갈 길이에요 (결정 433, 구현계획_저장 S9). 세이브의 판만 비워(in_progress = false)
        // 계정과 함께 쓰고, 코인·옷·업적은 그대로 둔 채 시작 화면으로 가요. 엔딩 코인은 주지 않아요.
        private void AbandonLife()
        {
            Debug.Log("[Prototype] 이 판을 포기해요 (결정 433)");
            DropLife();
        }

        // 옷장·업적 화면을 닫으면 연 곳(메뉴)으로 돌아가요 (게시판 36).
        private void CloseToMenu(ScreenView screen)
        {
            screen.Hide();
            OpenMenu();
        }

        // 카드를 닫고 옷장을 열어요.
        private void OpenClosetFromCard()
        {
            _workCard.Hide();
            OpenCloset();
        }

        private void OpenSettings()
        {
            ShowOpened(MenuPresenter.Settings(_saves.Data.account.settings,
                key => Guarded(() => OnSettingToggled(key)), () => Guarded(OpenAccount), () => Guarded(OpenAppInfo),
                () => Guarded(OpenMenu), Application.version));
        }

        // 설정을 뒤집고 저장한 뒤 카드를 다시 그려요.
        private void OnSettingToggled(SettingKey key)
        {
            SettingsRules.Toggle(_saves.Data.account.settings, key);
            ApplyTextSize();
            SaveAccount();
            OpenSettings();
        }
    }
}
