using System;
using System.Collections.Generic;
using NthLife.Characters;
using NthLife.DataModels;

namespace NthLife.UI
{
    /// <summary>
    /// 어른 마을 메뉴·상점·설정 카드에 보여 줄 값을 만들어요 (구현계획_어른메뉴 Task 3).
    /// 메뉴는 옷장·상점·업적·설정을 한 카드에서 고르고 (결정 377), 상점은 안내 카드 하나예요 (결정 378).
    /// 코인과 옷은 결정 299, 놓친 강제 야근의 기본 대답은 결정 352예요. 값은 읽기만 해요.
    /// </summary>
    public static class MenuPresenter
    {
        private static readonly SettingKey[] s_settingKeys =
        {
            SettingKey.Sound, SettingKey.Vibration, SettingKey.Notification, SettingKey.MissedOvertime,
        };

        /// <summary>
        /// 메뉴 카드: [옷장][상점][업적][설정][닫기]. achievements가 null이면 [업적]은 넣지 않아요
        /// (업적 화면은 WU-17이 채워요, 결정 377).
        /// </summary>
        /// <remarks>"…코인을 가지고 있어요" 문장은 제안 문구예요.</remarks>
        public static WorkCardData Menu(int coins, Action closet, Action shop, Action achievements, Action settings,
            Action close)
        {
            var buttons = new List<CardButton> { Button("옷장", closet), Button("상점", shop) };
            if (achievements != null)
            {
                buttons.Add(Button("업적", achievements));
            }

            buttons.Add(Button("설정", settings));
            buttons.Add(Button("닫기", close));
            return new WorkCardData { Title = "메뉴", Message = $"{coins}코인을 가지고 있어요", Buttons = buttons };
        }

        /// <summary>
        /// 상점 카드: 코인 옷은 옷장에서 사고, 결제·광고는 아직 없어요 (결정 378, 299). 버튼은 [옷장 열기][닫기]예요.
        /// </summary>
        public static WorkCardData Shop(Action closet, Action close)
        {
            return new WorkCardData
            {
                Title = "상점",
                Message = "코인 옷은 옷장에서 살 수 있어요\n결제와 광고는 준비 중이에요",
                Buttons = new List<CardButton> { Button("옷장 열기", closet), Button("닫기", close) },
            };
        }

        /// <summary>
        /// 저장 안내 카드: 앱을 켜고 첫 인생이 시작될 때 한 번 떠요 (결정 425·426). 제목 "저장 안내"와 버튼 [확인]은
        /// 제안 문구예요. 메시지는 컨트롤러가 정해 줘요.
        /// </summary>
        public static WorkCardData SaveNotice(string message, Action ok)
        {
            return new WorkCardData
            {
                Title = "저장 안내",
                Message = message,
                Buttons = new List<CardButton> { Button("확인", ok) },
            };
        }

        /// <summary>
        /// 설정 카드: 소리·진동·알림·놓친 강제 야근 버튼 넷과 [닫기]. 버튼을 누르면 그 키를 toggle로 넘겨요
        /// (값은 SettingsData 한 곳에만 있어요, 결정 352). 안내 문장은 제안 문구예요.
        /// </summary>
        public static WorkCardData Settings(SettingsData s, Action<SettingKey> toggle, Action close)
        {
            var buttons = new List<CardButton>();
            foreach (SettingKey key in s_settingKeys)
            {
                SettingKey picked = key;
                buttons.Add(Button(UiText.SettingLabel(key, s), () => toggle(picked)));
            }

            buttons.Add(Button("닫기", close));
            return new WorkCardData { Title = "설정", Message = "누르면 켜고 꺼요", Buttons = buttons };
        }

        private static CardButton Button(string label, Action click) => WorkEventPresenter.Button(label, click);
    }
}
