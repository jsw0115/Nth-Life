using System;
using System.Collections.Generic;

namespace NthLife.DataModels
{
    /// <summary>
    /// 세이브 한 개예요. 로드맵 2단계에서 읽고 쓰는 필드만 있어요 (기술 설계 2단계 6장, 저장 설계 4장).
    /// 나머지 필드는 해당 단계에서 더해요. JSON 키와 이름이 같아야 해서 snake_case 필드를 써요 (결정 85, 137).
    /// 시간은 모두 서버 시간 UTC 밀리초 정수예요.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        /// <summary>머리 (저장 설계 4-1).</summary>
        public SaveHeader header = new SaveHeader();
        /// <summary>계정 (저장 설계 4-2).</summary>
        public AccountData account = new AccountData();
        /// <summary>현재 인생 (저장 설계 4-3).</summary>
        public LifeData life = new LifeData();
    }

    /// <summary>세이브 머리 (저장 설계 4-1).</summary>
    [Serializable]
    public sealed class SaveHeader
    {
        /// <summary>세이브 형식 번호 (1부터).</summary>
        public int save_version;
        /// <summary>저장한 앱 버전.</summary>
        public string app_version = "";
        /// <summary>마지막으로 받은 서버 시간.</summary>
        public long last_server_time;
        /// <summary>진행과 방치 수입을 이미 계산한 마지막 시각.</summary>
        public long settled_until;
        /// <summary>오프라인 보상을 보류 중인지.</summary>
        public bool offline_pending;
        /// <summary>저장할 때마다 1씩 늘어요.</summary>
        public long saved_count;
    }

    /// <summary>계정: 인생이 바뀌어도 남는 것.</summary>
    [Serializable]
    public sealed class AccountData
    {
        /// <summary>설정.</summary>
        public SettingsData settings = new SettingsData();
        /// <summary>옷장: 코인, 가진 옷, 입은 옷 (결정 299).</summary>
        public ClosetData closet = new ClosetData();
        /// <summary>환생석: 출석·업적으로 받아요 (결정 6, 358). 예전 세이브에 없으면 0이에요.</summary>
        public int rebirth_stones;
        /// <summary>출석 기록 (결정 6, 358). 예전 세이브에 없으면 처음이에요.</summary>
        public AttendanceData attendance = new AttendanceData();
        /// <summary>달성한 업적 이름. 예전 세이브에 없으면 빈 목록이에요.</summary>
        public List<string> achievements = new List<string>();
        /// <summary>얻은 칭호 이름. 예전 세이브에 없으면 빈 목록이에요.</summary>
        public List<string> titles = new List<string>();
        /// <summary>지금 단 칭호 (결정 381). 예전 세이브에 없으면 빈 글자(안 담)예요.</summary>
        public string equipped_title = "";
    }

    /// <summary>출석 기록 (결정 6, 358). 예전 세이브에 없으면 처음이에요 (형식 번호는 그대로).</summary>
    [Serializable]
    public sealed class AttendanceData
    {
        /// <summary>마지막으로 도장을 찍은 기기 날짜 ("yyyy-MM-dd"). 처음은 빈 글자예요.</summary>
        public string last_date = "";
        /// <summary>이어서 출석한 날 수.</summary>
        public int streak;
    }

    /// <summary>옷장 (결정 299). 예전 세이브에 없으면 빈 옷장이에요 (형식 번호는 그대로).</summary>
    [Serializable]
    public sealed class ClosetData
    {
        /// <summary>코인 (게임 안에서만 벌어요, 결정 300).</summary>
        public int coins;
        /// <summary>가진 옷 이름. 기본 착장은 넣지 않아요.</summary>
        public List<string> owned = new List<string>();
        /// <summary>입은 옷 이름. 비면 기본 착장이에요.</summary>
        public string equipped = "";
    }

    /// <summary>설정 (저장 설계 4-2).</summary>
    [Serializable]
    public sealed class SettingsData
    {
        /// <summary>소리를 켰는지.</summary>
        public bool sound_on = true;
        /// <summary>진동을 켰는지.</summary>
        public bool vibration_on = true;
        /// <summary>알림을 켰는지.</summary>
        public bool notification_on = true;
        /// <summary>
        /// 놓친 야근을 받아들이는지 (구현계획_어른메뉴 Task 1, 결정 352). 기본 false = 거절이에요.
        /// 예전 세이브에 없으면 기본값이에요 (형식 번호는 그대로).
        /// </summary>
        public bool missed_overtime_accept;
    }

    /// <summary>현재 인생 (2단계 확인에 필요한 필드만).</summary>
    [Serializable]
    public sealed class LifeData
    {
        /// <summary>나이.</summary>
        public int age;
        /// <summary>1년 진행 게이지가 찬 시간(밀리초). AgeClock.Progress와 같은 값이에요.</summary>
        public long year_progress_ms;
        /// <summary>생존 게이지.</summary>
        public SurvivalData survival = new SurvivalData();
        /// <summary>돈.</summary>
        public WalletData wallet = new WalletData();
        /// <summary>진로 (2단계에서는 실적만).</summary>
        public CareerData career = new CareerData();
    }

    /// <summary>생존 게이지 (체력·건강·멘탈).</summary>
    [Serializable]
    public sealed class SurvivalData
    {
        /// <summary>체력.</summary>
        public int stamina;
        /// <summary>건강.</summary>
        public int health;
        /// <summary>멘탈.</summary>
        public int mental;
    }

    /// <summary>돈. 번 돈과 유료로 산 돈을 나눠요 (명세서 8-4).</summary>
    [Serializable]
    public sealed class WalletData
    {
        /// <summary>게임 속 소득으로 번 원.</summary>
        public long money_earned;
        /// <summary>유료로 산 원.</summary>
        public long money_purchased;
    }

    /// <summary>진로 (실적만).</summary>
    [Serializable]
    public sealed class CareerData
    {
        /// <summary>실적.</summary>
        public long performance;
    }
}
