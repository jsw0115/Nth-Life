using System;
using NthLife.Life;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 화면 위쪽 칩 줄: 나이·학년·학기, 집안 형편(직장 단계에서는 이동 수단), 돈 (화면 명세 4장, 시안 HUD).
    /// 월급날에는 돈 칩 바로 아래에서 "+₩"가 떠올라요 (구현계획_직장후속 F8). 직장 재직 중 마을 화면에서는 시간 칩을 눌러
    /// 회사 카드를 열고(결정 412, 칩 크기와 줄 수는 그대로예요), 돈 칩을 눌러 [돈] 메뉴를 열어요 (결정 370, SetMoneyButton).
    /// 돈 칩이 눌리는 동안에는 글자 끝에 작은 "›"가 붙어요 (결정 422: 폰트에 없는 "▸" 대신).
    /// 단 칭호는 시간 칩 글자 앞에 붙고(결정 381), 길어지면 시간 칩 글자가 줄어들어요 (글자를 자르지 않아요).
    /// </summary>
    public sealed class HudBar : MonoBehaviour
    {
        private const float FloatStartBelow = 4f; // 칩 아래 끝에서 글자 위쪽까지 처음 간격 (시안 단위)
        private const float FloatRise = 14f; // 떠오르는 높이 (시안 단위)
        private const int FloatSortingOrder = 1; // 뒤에 오는 상태 카드보다 위에 그려요
        private const float TimeMinSize = 9f; // 칭호가 붙은 시간 칩 글자의 가장 작은 크기 (시안 단위, 제안)
        private const string MoneyMark = " ›"; // 돈 칩이 눌리는 칩일 때 글자 끝에 붙어요 (결정 370, 결정 422: U+203A, 폰트에 있어요)

        [SerializeField] private TextMeshProUGUI _time;
        [SerializeField] private TextMeshProUGUI _tier;
        [SerializeField] private TextMeshProUGUI _money;
        [SerializeField] private TextMeshProUGUI _moneyFloat;
        private float _floatLeft;
        [SerializeField] private Button _timeButton;
        private bool _timeTappable;
        [SerializeField] private Button _moneyButton;
        private bool _moneyOn;
        private string _moneyValue;
        private string _title = "";
        private string _timeValue = "";

        /// <summary>시간 칩을 눌렀을 때. 직전 Show가 TimeTappable일 때만 불려요 (결정 412).</summary>
        public event Action TimeTapped;

        /// <summary>돈 칩을 눌렀을 때. 직전 SetMoneyButton이 true일 때만 불려요 (결정 370, Q1 A).</summary>
        public event Action MoneyPressed;

        /// <summary>돈 칩이 지금 눌리는 칩인지 ("›"가 붙어 있어요).</summary>
        public bool MoneyButtonOn => _moneyOn;

        /// <summary>떠오르는 월급 글자.</summary>
        public string MoneyFloatText => _moneyFloat.text;

        /// <summary>월급 글자가 지금 보이는지.</summary>
        public bool MoneyFloatShown => _floatLeft > 0f && _moneyFloat.transform.parent.gameObject.activeSelf;

        /// <summary>
        /// parent 아래에 칩 줄을 만들어요.
        /// </summary>
        public static HudBar Create(UiFactory ui, Transform parent)
        {
            RectTransform row = ui.RowNode(parent, "HUD", 6);
            HudBar hud = row.gameObject.AddComponent<HudBar>();
            hud._time = ui.Chip(row, string.Empty, UiTheme.Surface);
            hud._time.enableAutoSizing = true;
            hud._time.fontSizeMin = UiFactory.Px(TimeMinSize);
            hud._time.fontSizeMax = hud._time.fontSize;
            hud._timeButton = ui.Pressable(hud._time.transform.parent.GetComponent<ClayBox>());
            hud._timeButton.onClick.AddListener(hud.OnTimeTapped);
            hud._tier = ui.Chip(row, string.Empty, UiTheme.Wealth);
            ui.Spacer(row);
            hud._money = ui.Chip(row, string.Empty, UiTheme.Money);
            hud._moneyButton = ui.Pressable(hud._money.transform.parent.GetComponent<ClayBox>());
            hud._moneyButton.onClick.AddListener(hud.OnMoneyTapped);
            hud._moneyButton.interactable = false;
            hud._moneyFloat = BuildFloat(ui, hud._money.transform.parent);
            return hud;
        }

        /// <summary>
        /// 실행할 때 시간 칩 누르기를 다시 이어요. 만들 때 붙인 연결은 씬에 저장되지 않아요 (GradeView.Wire가 불러요).
        /// </summary>
        public void Wire()
        {
            _timeButton.onClick.RemoveAllListeners();
            _timeButton.onClick.AddListener(OnTimeTapped);
            _moneyButton.onClick.RemoveAllListeners();
            _moneyButton.onClick.AddListener(OnMoneyTapped);
        }

        /// <summary>
        /// 돈 칩을 눌러 [돈] 메뉴를 열 수 있는지 정해요. 켜면 칩 글자 끝에 "›"가 붙고 눌림 색도 나요 (직장 단계만, 결정 370).
        /// 칩 줄 크기와 칸 수는 그대로예요.
        /// </summary>
        public void SetMoneyButton(bool on)
        {
            _moneyOn = on;
            _moneyButton.interactable = on;
            ShowMoney();
        }

        /// <summary>
        /// 시간 칩 글자 앞에 붙일 칭호를 정해요. 빈 글자면 칭호 없이 시간만 보여요. 지금 글자도 바로 바뀌고
        /// 다음 Show부터도 써요 (결정 381).
        /// </summary>
        public void SetTitle(string title)
        {
            _title = title ?? "";
            ShowTime();
        }

        /// <summary>
        /// 값을 보여 줘요.
        /// </summary>
        public void Show(HudData data)
        {
            _timeValue = data.Time;
            ShowTime();
            _timeTappable = data.TimeTappable;
            _timeButton.interactable = data.TimeTappable; // 눌러도 소용없는 화면에서는 눌림 색도 안 나요
            _tier.text = string.IsNullOrEmpty(data.TierText) ? UiText.Tier(data.Tier) : data.TierText;
            _moneyValue = UiText.Money(data.Money);
            ShowMoney();
        }

        /// <summary>돈 칩 아래에서 글자가 떠올랐다 사라져요.</summary>
        public void FloatMoney(string text)
        {
            _moneyFloat.text = text;
            _floatLeft = TownMap.FloatSeconds;
            Apply();
        }

        /// <summary>떠오르는 글자를 바로 지워요. 화면이 바뀔 때 부르면 돌아와도 다시 떠오르지 않아요.</summary>
        public void ClearFloat()
        {
            _floatLeft = 0f;
            Apply();
        }

        /// <summary>시간을 흘려 떠오르는 글자를 움직여요.</summary>
        public void Step(float seconds)
        {
            _floatLeft = Mathf.Max(0f, _floatLeft - seconds);
            Apply();
        }

        private void ShowTime() => _time.text = UiText.TitledTime(_title, _timeValue);

        private void ShowMoney()
        {
            if (_moneyValue != null)
            {
                _money.text = _moneyOn ? _moneyValue + MoneyMark : _moneyValue;
            }
        }

        private void OnMoneyTapped()
        {
            if (_moneyOn)
            {
                MoneyPressed?.Invoke();
            }
        }

        private void OnTimeTapped()
        {
            if (_timeTappable)
            {
                TimeTapped?.Invoke();
            }
        }

        private void Update()
        {
            if (_floatLeft > 0f)
            {
                Step(Mathf.Min(Time.unscaledDeltaTime, TownLoop.MaxStep));
            }
        }

        // 칩 줄 배치를 밀지 않게 칩의 자식으로 두고 배치에서 빼요. 칩 아래에서 시작해 칩 쪽으로 올라가며 투명해져요.
        private static TextMeshProUGUI BuildFloat(UiFactory ui, Transform chip)
        {
            ClayBox pill = ui.Box(chip, "월급 글자", BoxStyle.Pill(UiTheme.Surface));
            pill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            pill.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            // 칩 줄은 상태 카드보다 먼저 그려져서, 칩 아래로 내려온 글자가 카드에 가려지지 않게 따로 위에 그려요.
            var canvas = pill.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = FloatSortingOrder;
            var fitter = pill.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ui.Row(pill, 0, 3, 8);
            pill.Rect.anchorMin = pill.Rect.anchorMax = new Vector2(1f, 0f);
            pill.Rect.pivot = new Vector2(1f, 1f);
            TextStyle style = TextStyle.Strong(11, UiTheme.Good);
            TextMeshProUGUI text = UiFactory.NoWrap(ui.Text(pill.Rect, string.Empty, style));
            pill.gameObject.SetActive(false);
            return text;
        }

        private void Apply()
        {
            GameObject box = _moneyFloat.transform.parent.gameObject;
            box.SetActive(_floatLeft > 0f && !string.IsNullOrEmpty(_moneyFloat.text));
            float rise = (1f - _floatLeft / TownMap.FloatSeconds) * FloatRise;
            ((RectTransform)box.transform).anchoredPosition = new Vector2(0f, UiFactory.Px(rise - FloatStartBelow));
            box.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(_floatLeft / (TownMap.FloatSeconds * 0.5f));
        }
    }
}
