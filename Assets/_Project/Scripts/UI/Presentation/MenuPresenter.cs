using System;
using System.Collections.Generic;
using NthLife.Characters;
using NthLife.DataModels;

namespace NthLife.UI
{
    /// <summary>
    /// 어른 마을 메뉴·상점·설정 카드에 보여 줄 값을 만들어요 (구현계획_어른메뉴 Task 3).
    /// 메뉴는 옷장·상점·업적·설정을 한 카드에서 고르고 (결정 377), 상점은 안내 카드 하나예요 (결정 378).
    /// 코인과 옷은 결정 299예요. 값은 읽기만 해요.
    /// </summary>
    public static class MenuPresenter
    {
        private const string AbandonLabel = "이 판 포기하기"; // 제안 문구 (결정 433)

        private static readonly SettingKey[] s_settingKeys =
        {
            // 알림은 아직 보내지 않아서 버튼을 숨겨요 (임시. 값과 코드는 남겨요).
            SettingKey.Sound, SettingKey.Vibration, SettingKey.TextSize,
        };

        /// <summary>
        /// 메뉴 카드: [옷장][상점][가족][업적][설정][닫기][이 판 포기하기]. family가 null이면 [가족]은 넣지 않아요
        /// (직장 시기 돈 세션이 있을 때만 떠요, 구현계획_가족 Task 3). achievements가 null이면 [업적]은 넣지 않아요
        /// (업적 화면은 WU-17이 채워요, 결정 377). abandon이 null이면(판이 진행 중이 아니면) [이 판 포기하기]도 넣지 않아요
        /// (결정 433). retire는 [은퇴하기]·[은퇴 취소]예요 (없으면 null, 결정 161·439).
        /// phone은 노후에만 줘요: 늘 떠 있는 노후 카드가 핸드폰 버튼을 가려요 (설계 12장). retire와 함께 주지 않아요.
        /// </summary>
        /// <remarks>"…코인을 가지고 있어요" 문장과 "이 판 포기하기"는 제안 문구예요.</remarks>
        public static WorkCardData Menu(int coins, Action closet, Action shop, Action achievements, Action settings,
            Action close, Action abandon = null, Action family = null, CardButton retire = null, Action phone = null)
        {
            var buttons = new List<CardButton> { Button("옷장", closet), Button("상점", shop) };
            AddIf(buttons, "가족", family);
            AddIf(buttons, "업적", achievements);
            AddIf(buttons, "핸드폰", phone);
            buttons.Add(Button("설정", settings));
            if (retire != null)
            {
                buttons.Add(retire);
            }

            // [닫기]만 주요 색이고 나머지는 보통이에요. 판 포기는 맨 아래에 위험 색으로 둬요 (게시판 35).
            buttons.ForEach(button => button.Kind = ButtonKind.Secondary);
            buttons.Add(Button("닫기", close));
            AddIf(buttons, AbandonLabel, abandon, ButtonKind.Danger);
            return new WorkCardData { Title = "메뉴", Message = $"{coins}코인을 가지고 있어요", Buttons = buttons };
        }

        // 누를 일이 있을 때만 버튼을 넣어요.
        private static void AddIf(List<CardButton> buttons, string label, Action click,
            ButtonKind kind = ButtonKind.Primary)
        {
            if (click != null)
            {
                buttons.Add(Button(label, click, kind));
            }
        }

        /// <summary>
        /// 판 포기 확인 카드: [포기하기]는 지금 판만 버리고 계정(코인·옷·업적)은 남겨요. [취소]는 메뉴로 돌아가요 (결정 433).
        /// 제목·문장·버튼 글자는 제안 문구예요.
        /// </summary>
        public static WorkCardData AbandonLife(Action confirm, Action cancel)
        {
            return new WorkCardData
            {
                Title = AbandonLabel,
                Message = "이 판을 포기할까요?\n코인과 업적은 남아요\n이 판에 쓴 환생석은 돌아오지 않아요",
                Buttons = new List<CardButton>
                {
                    Button("포기하기", confirm, ButtonKind.Danger), Button("취소", cancel),
                },
            };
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
        /// 설정 카드: 소리·진동·글자 크기 버튼 셋과 [닫기]. 꺼진 것은 보통 색이에요 (게시판 37). 버튼을 누르면 그 키를 toggle로 넘겨요
        /// (값은 SettingsData 한 곳에만 있어요, 결정 352). 안내 문장은 제안 문구예요.
        /// </summary>
        public static WorkCardData Settings(SettingsData s, Action<SettingKey> toggle, Action close,
            string version = "")
        {
            var buttons = new List<CardButton>();
            foreach (SettingKey key in s_settingKeys)
            {
                SettingKey picked = key;
                ButtonKind kind = SettingsRules.IsOn(s, key) ? ButtonKind.Primary : ButtonKind.Secondary;
                buttons.Add(Button(UiText.SettingLabel(key, s), () => toggle(picked), kind));
            }

            buttons.Add(Button("닫기", close));
            return new WorkCardData
            {
                Title = "설정",
                Message = $"누르면 켜고 꺼요\n버전 {version}",
                Buttons = buttons,
            };
        }

        private static CardButton Button(string label, Action click, ButtonKind kind = ButtonKind.Primary)
        {
            CardButton button = WorkEventPresenter.Button(label, click);
            button.Kind = kind;
            return button;
        }
    }
}
