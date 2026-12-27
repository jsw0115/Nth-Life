using System;
using NthLife.DataModels;

namespace NthLife.Save
{
    /// <summary>
    /// 게임이 들고 있는 세이브 한 개와 저장 창구예요 (결정 299). 코인·옷·설정이 껐다 켜도 남게
    /// <see cref="SaveSystem"/>에 이어 줘요. 앱보다 새로운 세이브는 덮어쓰지 않아요 (저장 설계 7장).
    /// </summary>
    public sealed class GameSaveStore
    {
        private readonly SaveSystem _system;

        /// <summary>세이브 시스템을 받아 만들어요. <see cref="Load"/>를 부르기 전에는 <see cref="Data"/>가 null이에요.</summary>
        public GameSaveStore(SaveSystem system)
        {
            _system = system;
        }

        /// <summary>불러온 세이브. 불러오기 전에는 null이에요.</summary>
        public SaveData Data { get; private set; }

        /// <summary>마지막으로 불러온 결과.</summary>
        public SaveLoadStatus Status { get; private set; }

        /// <summary>
        /// 쓸 수 있는지. 앱보다 새로운 세이브이거나 세이브를 읽지 못했으면 false예요 (결정 425).
        /// </summary>
        public bool CanWrite => Status != SaveLoadStatus.NewerVersion && Status != SaveLoadStatus.Unreadable;

        /// <summary>
        /// 저장소를 아예 열지 못했을 때 쓰는 창구예요. 빈 세이브를 쥐고 아무것도 쓰지 않아요 (결정 425).
        /// </summary>
        public static GameSaveStore Unavailable()
        {
            return new GameSaveStore(null) { Status = SaveLoadStatus.Unreadable, Data = new SaveData() };
        }

        /// <summary>
        /// 세이브를 불러와요. 앱보다 새로운 세이브이거나 읽지 못했으면 덮어쓰지 않도록 빈 세이브를 쥐고 있어요
        /// (화면이 null을 만나지 않게. 이때 <see cref="Commit"/>은 아무것도 쓰지 않아요). 불러오다 예외가
        /// 나도 밖으로 던지지 않고 읽지 못한 것으로 다뤄요.
        /// </summary>
        public void Load()
        {
            SaveLoadResult result = null;
            try
            {
                result = _system?.Load();
            }
            catch (Exception)
            {
                // 아래에서 읽지 못한 것으로 다뤄요
            }

            Status = result?.Status ?? SaveLoadStatus.Unreadable;
            Data = result?.Data ?? new SaveData();
        }

        /// <summary>
        /// 지금 세이브를 써요. 썼으면 true예요. 쓸 수 없거나(<see cref="CanWrite"/>가 false)
        /// 쓰기가 어떤 예외로든 실패하면 false이고, 앞 세이브는 그대로예요. 예외를 밖으로 던지지 않아요 (결정 426).
        /// </summary>
        public bool Commit()
        {
            if (!CanWrite || Data == null || _system == null)
            {
                return false;
            }

            try
            {
                _system.Save(Data);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 세이브를 모두 지우고 빈 세이브로 바꿔요 (계정 삭제, 결정 222). 쓸 수 없거나 지우지 못하면 false이고, 지금
        /// 세이브는 그대로예요. 예외를 밖으로 던지지 않아요.
        /// </summary>
        public bool Erase()
        {
            if (!CanWrite || _system == null)
            {
                return false;
            }

            try
            {
                _system.Erase();
            }
            catch (Exception)
            {
                return false;
            }

            Load();
            return true;
        }
    }
}
