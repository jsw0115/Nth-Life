using System;
using NthLife.Life;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 화면 위쪽 칩 줄: 나이·학년·학기, 집안 형편(직장 단계에서는 이동 수단), 돈 (화면 명세 4장, 시안 HUD).
    /// 월급날에는 돈 칩 위 여백에서 "+₩"가 떠올라요 (구현계획_직장후속 F8, 게시판 61). 직장 재직 중 마을 화면에서는 시간 칩을 눌러
    /// 회사 카드를 열고(결정 412, 칩 크기와 줄 수는 그대로예요), 돈 칩을 눌러 [돈] 메뉴를 열어요 (결정 370, SetMoneyButton).
    /// 돈 칩이 눌리는 동안에는 글자 끝에 작은 "›"가 붙어요 (결정 422: 폰트에 없는 "▸" 대신).
    /// 단 칭호는 칩 줄 바로 아래 작은 칭호 줄에 보여요. 칭호를 달았을 때만 보이고 칩 줄은 그대로예요 (결정 427).
    /// </summary>
    public sealed class HudBar : MonoBehaviour
    {
        private const float FloatRise = 1.5f; // 떠오르는 높이 (시안 단위, 초안, 게시판 61). 칩 줄 위 여백(18)이 좁아요
        private const float FloatOverlap = 4f; // 칩 위쪽 안여백만큼만 겹쳐서 글자는 안 가려요 (초안, 게시판 61)
        private const float FloatFontSize = 11f;
        private const int FloatSortingOrder = 1; // 뒤에 오는 상태 카드보다 위에 그려요
        private const float TimeMinFontSize = 7f; // 시간 칩 글자가 줄어드는 가장 작은 크기 (시안 단위, 초안, 게시판 25)
        private const string MoneyMark = " ›"; // 돈 칩이 눌리는 칩일 때 글자 끝에 붙어요 (결정 370, 결정 422: U+203A, 폰트에 있어요)

        [SerializeField] private TextMeshProUGUI _time;
        [SerializeField] private TextMeshProUGUI _tier;
        [SerializeField] private TextMeshProUGUI _money;
        [SerializeField] private TextMeshProUGUI _moneyFloat;
        [SerializeField] private TextMeshProUGUI _titleLine;
        private float _floatLeft;
        private string _nextFloat; // 두 줄 글자의 아랫줄이에요. 윗줄이 사라지면 이어 떠요 (결정 651)
        [SerializeField] private Button _timeButton;
        private bool _timeTappable;
        [SerializeField] private Button _moneyButton;
        private bool _moneyOn;
        private string _moneyValue;
        private (string, float) _moneyFitted; // 돈 칩 최소 폭을 맞춘 글자와 크기 (바뀔 때만 다시 재요)
        private (string, float) _tierFitted;

        /// <summary>시간 칩을 눌렀을 때. 직전 Show가 TimeTappable일 때만 불려요 (결정 412).</summary>
        public event Action TimeTapped;

        /// <summary>돈 칩을 눌렀을 때. 직전 SetMoneyButton이 true일 때만 불려요 (결정 370, Q1 A).</summary>
        public event Action MoneyPressed;

        /// <summary>돈 칩이 지금 눌리는 칩인지 ("›"가 붙어 있어요).</summary>
        public bool MoneyButtonOn => _moneyOn;

        /// <summary>지금 시간 칩 글자.</summary>
        public string TimeText => _time.text;

        /// <summary>떠오르는 월급 글자.</summary>
        public string MoneyFloatText => _moneyFloat.text;

        /// <summary>월급 글자가 지금 보이는지.</summary>
        public bool MoneyFloatShown => _floatLeft > 0f && _moneyFloat.transform.parent.gameObject.activeSelf;

        /// <summary>월급 글자가 떠 있거나 아랫줄이 기다리는지. 다른 글자는 그 뒤에 띄워요 (결정 651).</summary>
        public bool MoneyFloatBusy => MoneyFloatShown || _nextFloat != null;

        /// <summary>단 칭호 줄 이름.</summary>
        public const string TitleLineName = "칭호 줄";

        /// <summary>지금 보이는 칭호 줄 글자. 칭호를 안 달았으면 빈 글자예요.</summary>
        public string TitleLineText => _titleLine.gameObject.activeSelf ? _titleLine.text : string.Empty;

        /// <summary>
        /// parent 아래에 칩 줄(과 그 아래 칭호 줄)을 만들어요.
        /// </summary>
        public static HudBar Create(UiFactory ui, Transform parent)
        {
            RectTransform stack = ui.ColumnNode(parent, "HUD 묶음", 0);
            HudBar hud = stack.gameObject.AddComponent<HudBar>();
            RectTransform row = ui.RowNode(stack, "HUD", 6);
            hud._time = ui.Chip(row, string.Empty, UiTheme.Surface);
            hud._timeButton = ui.Pressable(hud._time.transform.parent.GetComponent<ClayBox>());
            hud._timeButton.onClick.AddListener(hud.OnTimeTapped);
            hud._tier = ui.Chip(row, string.Empty, UiTheme.Wealth);
            ui.Spacer(row);
            hud._money = ui.Chip(row, string.Empty, UiTheme.Money);
            hud._moneyButton = ui.Pressable(hud._money.transform.parent.GetComponent<ClayBox>());
            hud._moneyButton.onClick.AddListener(hud.OnMoneyTapped);
            hud._moneyButton.interactable = false;
            hud._moneyFloat = BuildFloat(ui, hud._money.transform.parent);
            hud._titleLine = BuildTitleLine(ui, stack);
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
        /// 칩 줄 아래 칭호 줄에 단 칭호를 보여 줘요. 빈 글자면 줄이 사라져요 (결정 427).
        /// </summary>
        public void SetTitle(string title)
        {
            _titleLine.text = UiText.TitleLine(title);
            _titleLine.gameObject.SetActive(!string.IsNullOrEmpty(title));
        }

        /// <summary>
        /// 값을 보여 줘요.
        /// </summary>
        public void Show(HudData data)
        {
            // 저장된 씬의 칩은 자동 크기가 꺼져 있어서 보여 줄 때마다 켜요. 이미 켜졌으면 그대로예요 (결정 576, 게시판 25).
            UiFactory.ShrinkToFit(_time, TimeMinFontSize);
            _time.text = data.Time;
            _timeTappable = data.TimeTappable;
            _timeButton.interactable = data.TimeTappable; // 눌러도 소용없는 화면에서는 눌림 색도 안 나요
            _tier.text = string.IsNullOrEmpty(data.TierText) ? UiText.Tier(data.Tier) : data.TierText;
            FitChip(_tier, ref _tierFitted); // "지하철 출근"이 잘리지 않아요 (게시판 60)
            _moneyValue = UiText.Money(data.Money);
            ShowMoney();
        }

        /// <summary>
        /// 돈 칩 위에서 글자가 떠올랐다 사라져요. 두 줄이면 한 줄씩 차례로 떠요 (결정 651).
        /// quiet면 돈 소리를 이미 낸 글자라 조용해요.
        /// </summary>
        public void FloatMoney(string text, bool quiet = false)
        {
            Rise(text);
            if (!quiet)
            {
                SoundPlayer.PlayMoney(text);
            }
        }

        /// <summary>글자 크기를 바꾼 뒤 칩 폭을 다시 맞춰요 (결정 650).</summary>
        public void RefitChips()
        {
            FitChip(_tier, ref _tierFitted);
            ShowMoney();
        }

        /// <summary>
        /// 떠 있는 글자를 바로 지워요. 화면이 바뀔 때 부르면 돌아와도 다시 떠오르지 않아요. 아직 안 뜬 아랫줄은 남아서
        /// 돈 칩이 다시 보일 때 떠요 (결정 651).
        /// </summary>
        public void ClearFloat()
        {
            _floatLeft = 0f;
            Apply();
        }

        /// <summary>기다리는 아랫줄까지 버려요. 새 판에 앞 판의 글자가 뜨지 않게 해요.</summary>
        public void DropFloat()
        {
            _nextFloat = null;
            ClearFloat();
        }

        /// <summary>시간을 흘려 떠오르는 글자를 움직여요.</summary>
        public void Step(float seconds)
        {
            _floatLeft = Mathf.Max(0f, _floatLeft - seconds);
            if (_floatLeft <= 0f && _nextFloat != null)
            {
                Rise(_nextFloat);
                return;
            }

            Apply();
        }

        private void Rise(string text)
        {
            int split = text.IndexOf('\n');
            _nextFloat = split < 0 ? null : text.Substring(split + 1);
            FitFloat();
            string line = split < 0 ? text : text.Substring(0, split);
            _moneyFloat.text = line;
            // 손해뿐인 줄은 빨간색이에요 (결정 704). "+₩"가 섞이면 벌이로 보고, "가게 빚"은 늘면(+) 손해예요.
            bool loss = line.StartsWith("가게 빚 ", StringComparison.Ordinal)
                ? line.Contains("+₩")
                : line.Contains("−₩") && !line.Contains("+₩");
            _moneyFloat.color = loss ? UiTheme.DangerInk : UiTheme.Good;
            _floatLeft = TownMap.FloatSeconds;
            Apply();
        }

        private void ShowMoney()
        {
            if (_moneyValue != null)
            {
                _money.text = _moneyOn ? _moneyValue + MoneyMark : _moneyValue;
                FitChip(_money, ref _moneyFitted);
            }
        }

        // 줄이 모자라도 돈·형편 칩은 안 줄고 시간 칩이 줄어요 (결정 576). 씬에 저장되지 않아서 없으면 그때 달아요.
        private static void FitChip(TextMeshProUGUI label, ref (string, float) fitted)
        {
            if (fitted == (label.text, label.fontSize))
            {
                return;
            }

            fitted = (label.text, label.fontSize);
            GameObject chip = label.transform.parent.gameObject;
            LayoutElement element = chip.GetComponent<LayoutElement>();
            element = element != null ? element : chip.AddComponent<LayoutElement>();
            // 칩 배치는 다음 배치 때야 갱신돼서, 글자 폭에 칩 안쪽 여백을 더해 구해요.
            element.minWidth = label.preferredWidth + chip.GetComponent<LayoutGroup>().padding.horizontal;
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
            if (_floatLeft > 0f || _nextFloat != null)
            {
                Step(Mathf.Min(Time.unscaledDeltaTime, TownLoop.MaxStep));
            }
        }

        // 칭호 줄은 칩 줄 아래에 따로 한 줄이에요. 칭호가 없으면 꺼 둬서 칩 줄 아래 자리를 안 차지해요.
        private static TextMeshProUGUI BuildTitleLine(UiFactory ui, Transform stack)
        {
            TextStyle style = TextStyle.Strong(11, UiTheme.SubInk).Aligned(TextAlignmentOptions.Left);
            TextMeshProUGUI line = UiFactory.NoWrap(ui.Text(stack, string.Empty, style));
            line.gameObject.name = TitleLineName;
            line.gameObject.SetActive(false);
            return line;
        }

        // 칩 줄 배치를 밀지 않게 칩의 자식으로 두고 배치에서 빼요. 자리와 크기는 보일 때 정해요 (FitFloat, Apply).
        private static TextMeshProUGUI BuildFloat(UiFactory ui, Transform chip)
        {
            ClayBox pill = ui.Box(chip, "월급 글자", BoxStyle.Pill(UiTheme.Surface));
            pill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            pill.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            // 왼쪽 칩들 위까지 뻗는 긴 글자가 다른 칸에 가려지지 않게 따로 위에 그려요.
            var canvas = pill.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = FloatSortingOrder;
            var fitter = pill.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ui.Row(pill, 0, 3, 8);
            pill.Rect.anchorMin = pill.Rect.anchorMax = new Vector2(1f, 0f);
            pill.Rect.pivot = new Vector2(1f, 1f);
            TextStyle style = TextStyle.Strong(FloatFontSize, UiTheme.Good);
            TextMeshProUGUI text = UiFactory.NoWrap(ui.Text(pill.Rect, string.Empty, style));
            pill.gameObject.SetActive(false);
            return text;
        }

        // 칩 줄 위 여백에 들어가게 위아래 안여백을 없애요. 씬에 저장된 값이 달라서 띄울 때 맞춰요.
        private void FitFloat()
        {
            LayoutGroup row = _moneyFloat.transform.parent.GetComponent<LayoutGroup>();
            row.padding = new RectOffset(row.padding.left, row.padding.right, 0, 0);
        }

        // 칩 글자도 아래 상태 칸도 가리지 않게 칩 줄 위 여백에서만 떠올라요 (게시판 61). 씬에 저장된 자리가 달라서 보일 때 옮겨요.
        private void Apply()
        {
            GameObject box = _moneyFloat.transform.parent.gameObject;
            var rect = (RectTransform)box.transform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(1f, 0f);
            box.SetActive(_floatLeft > 0f && !string.IsNullOrEmpty(_moneyFloat.text));
            float rise = (1f - _floatLeft / TownMap.FloatSeconds) * FloatRise;
            rect.anchoredPosition = new Vector2(0f, UiFactory.Px(rise - FloatOverlap));
            box.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(_floatLeft / (TownMap.FloatSeconds * 0.5f));
        }
    }
}
