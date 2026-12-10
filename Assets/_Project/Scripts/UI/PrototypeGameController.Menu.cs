using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Save;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 어른 마을 메뉴·상점·설정과 계정 저장을 마을에 이어요 (구현계획_어른메뉴 Task 4, 결정 299·300·352·359·377·378).
    /// 코인·옷·설정은 세이브(<see cref="SaveData.account"/>) 하나에 두고, 바꿀 때마다 저장해요. 메뉴 카드가 떠 있는
    /// 동안은 <c>_workCard</c>가 PopupOpen이라 시간이 멈춰요. 앱보다 새로운 세이브는 덮어쓰지 않고 안내만 해요 (M9).
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        // 상태 줄 앞에 붙이는 저장 안내예요 (M9, 제안 문구). 앱보다 새로운 세이브면 계속 붙이고, 백업·새로 시작 안내는
        // 첫 칸이 끝날 때까지만 붙여요 (시작 화면에 낸 글자는 곧 다른 안내가 덮어써서 플레이어가 못 봐요).
        private string _saveNotice = string.Empty;
        private bool _saveNoticeStays;
        private GameSaveStore _saves;

        // 놓친 강제 야근의 기본 대답이에요. 값은 설정 한 곳에만 있고 설정 카드·야근 카드가 같이 봐요 (결정 352).
        private OvertimeAnswer MissedOvertime => SettingsRules.MissedOvertime(_saves.Data.account.settings);

        // 세이브를 불러와 옷장과 코인 알약을 채워요. 테스트는 _saves에 메모리 저장소를 미리 넣어 둬요 (결정 299).
        private void OpenSaves()
        {
            _saves ??= new GameSaveStore(new SaveSystem(
                new FileSaveStore(Application.persistentDataPath), new UnitySaveSerializer(), SaveKeys.App));
            _saves.Load();
            _closet = new Closet(_saves.Data.account.closet);
            _grade.SetCoins(_closet.Coins);
            AnnounceSaveStatus();
        }

        // 불러온 결과가 평소가 아니면 로그와 상태 줄로 알려요. 문구는 모두 제안이에요 (구현계획_어른메뉴 M9).
        private void AnnounceSaveStatus()
        {
            switch (_saves.Status)
            {
                case SaveLoadStatus.NewerVersion:
                    Debug.LogWarning("[Prototype] 앱보다 새로운 세이브예요. 덮어쓰지 않아요 (저장 설계 7장)");
                    _saveNotice = "앱을 업데이트해 주세요";
                    _saveNoticeStays = true;
                    _grade.SetStatus(_saveNotice);
                    break;
                case SaveLoadStatus.RecoveredFromBackup:
                    Debug.LogWarning("[Prototype] 세이브가 깨져서 백업에서 불러왔어요");
                    _saveNotice = "저장 파일을 백업에서 불러왔어요";
                    break;
                case SaveLoadStatus.Corrupt:
                    Debug.LogWarning("[Prototype] 세이브가 둘 다 깨져서 새로 시작해요");
                    _saveNotice = "저장 파일이 깨져서 새로 시작해요";
                    break;
            }
        }

        // 상태 줄 글자에 저장 안내를 붙여요 (안내가 없으면 그대로예요).
        private string WithSaveNotice(string status) =>
            _saveNotice.Length == 0 ? status : _saveNotice + " · " + status;

        // 첫 칸이 끝나면 한 번만 보이던 저장 안내를 거둬요. 업데이트 안내는 계속 남아요.
        private void ClearOneShotSaveNotice()
        {
            if (!_saveNoticeStays)
            {
                _saveNotice = string.Empty;
            }
        }

        // 계정(코인·옷·설정)을 저장해요. 앱보다 새로운 세이브면 아무것도 쓰지 않아요 (결정 299, M3).
        private void SaveAccount()
        {
            if (_saves != null && _saves.CanWrite && !_saves.Commit())
            {
                Debug.LogWarning("[Prototype] 계정을 저장하지 못했어요. 앞 세이브는 그대로예요");
            }
        }

        // 앱이 백그라운드로 가면 저장해요 (저장 설계 2장, M3).
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                SaveAccount();
            }
        }

        // [메뉴 · N코인] 알약: 옷장·상점·설정 카드를 한 곳에서 골라요. 업적은 WU-17이 채워요 (결정 377).
        private void OpenMenu()
        {
            ShowCard(MenuPresenter.Menu(_closet.Coins, () => Guarded(OpenClosetFromCard), () => Guarded(OpenShop),
                null, () => Guarded(OpenSettings), () => Guarded(CloseWorkCard)));
        }

        // 카드를 닫고 옷장을 열어요. 옷장을 닫으면 마을로 돌아가요.
        private void OpenClosetFromCard()
        {
            _workCard.Hide();
            OpenCloset();
        }

        // 상점은 안내 카드 하나예요. 코인 옷은 옷장에서 사요 (결정 378).
        private void OpenShop()
        {
            ShowCard(MenuPresenter.Shop(() => Guarded(OpenClosetFromCard), () => Guarded(CloseWorkCard)));
        }

        private void OpenSettings()
        {
            ShowCard(MenuPresenter.Settings(_saves.Data.account.settings,
                key => Guarded(() => OnSettingToggled(key)), () => Guarded(CloseWorkCard)));
        }

        // 설정을 뒤집고 저장한 뒤 카드를 다시 그려요. 놓친 강제 야근은 직장 세션에도 바로 알려요 (결정 352).
        private void OnSettingToggled(SettingKey key)
        {
            SettingsRules.Toggle(_saves.Data.account.settings, key);
            if (key == SettingKey.MissedOvertime && _work != null)
            {
                _work.MissedOvertime = MissedOvertime;
            }

            SaveAccount();
            OpenSettings();
        }
    }
}
