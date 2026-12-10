using System.IO;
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

        /// <summary>쓸 수 있는지. 앱보다 새로운 세이브면 false예요.</summary>
        public bool CanWrite => Status != SaveLoadStatus.NewerVersion;

        /// <summary>
        /// 세이브를 불러와요. 앱보다 새로운 세이브면 덮어쓰지 않도록 빈 세이브를 쥐고 있어요
        /// (화면이 null을 만나지 않게. 이때 <see cref="Commit"/>은 아무것도 쓰지 않아요).
        /// </summary>
        public void Load()
        {
            SaveLoadResult result = _system.Load();
            Status = result.Status;
            Data = result.Data ?? new SaveData();
        }

        /// <summary>
        /// 지금 세이브를 써요. 썼으면 true예요. 쓸 수 없거나(<see cref="CanWrite"/>가 false)
        /// 파일 쓰기가 실패하면 false이고, 앞 세이브는 그대로예요. 예외를 밖으로 던지지 않아요.
        /// </summary>
        public bool Commit()
        {
            if (!CanWrite || Data == null)
            {
                return false;
            }

            try
            {
                _system.Save(Data);
                return true;
            }
            catch (IOException)
            {
                return false;
            }
        }
    }
}
