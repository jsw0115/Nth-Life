using System;
using System.Collections.Generic;
using NthLife.Life;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-02 마을: 지금 상태와 장소를 누르는 마을 (마을 방치 화면 설계 5장).
    /// </summary>
    public sealed class GradeView : ScreenView
    {
        private const int DotCount = GameCalendar.SlotsPerYear; // 한 해 칸 수만큼 점 (결정 387)
        private const float StatusMinSize = 8f; // 아래 안내 글자의 가장 작은 크기 (시안 단위)

        [SerializeField] private HudBar _hud;
        [SerializeField] private TownMap _map;
        [SerializeField] private TextMeshProUGUI _warningHint;
        [SerializeField] private GaugeBar[] _survival;
        [SerializeField] private GameObject _talentTag;
        [SerializeField] private TextMeshProUGUI[] _abilities;
        [SerializeField] private TextMeshProUGUI _status;
        [SerializeField] private GameObject _tendencyCard;
        [SerializeField] private TextMeshProUGUI _tendencyLabel;
        [SerializeField] private RectTransform _knob;
        [SerializeField] private Image[] _dots;
        [SerializeField] private TextMeshProUGUI _dotsText;
        [SerializeField] private ClayButton _action;
        [SerializeField] private GameObject[] _stats;
        [SerializeField] private Button _menu;
        [SerializeField] private TextMeshProUGUI _coins;
        [SerializeField] private Button _speed;
        [SerializeField] private TextMeshProUGUI _speedLabel;
        [SerializeField] private ClayBox _speedBox;
        [SerializeField] private Image _speedIcon;
        private bool _speedOn;

        /// <summary>배속 버튼 오브젝트 이름 (테스트·씬 확인용).</summary>
        public const string SpeedName = "배속";

        /// <summary>메뉴 알약 오브젝트 이름 (테스트·씬 확인용).</summary>
        public const string MenuName = "메뉴";

        /// <summary>[처음으로]를 눌렀을 때 (고교 생활 보기).</summary>
        public event Action ActionPressed;

        /// <summary>[메뉴 · N코인] 알약을 눌렀을 때. 메뉴 카드가 떠요 (결정 299·377).</summary>
        public event Action MenuPressed;

        /// <summary>배속 버튼(1x·2x·4x)을 눌렀을 때 (하루 흐름 ★4).</summary>
        public event Action SpeedPressed;

        /// <summary>돈 칩을 눌렀을 때. 칩이 눌리는 칩일 때만 와요 (결정 370, <see cref="HudBar.SetMoneyButton"/>).</summary>
        public event Action MoneyPressed;

        /// <summary>마을.</summary>
        public TownMap Map => _map;

        /// <summary>상사의 얼굴과 한마디를 장면에 띄워요 (게시판 3-2-4).</summary>
        public void Remark(Texture2D face, string text) => _map.Say(Ui, face, text);

        /// <summary>위쪽 칩 줄 (월급 글자가 돈 칩에서 떠올라요).</summary>
        public HudBar Hud => _hud;

        /// <summary>
        /// 값을 보여 줘요.
        /// </summary>
        public void Bind(GradeScreenData data)
        {
            _hud.Show(data.Hud);
            _map.SetLook(data.Gender, data.Stage, data.Track);
            _map.SetStage(data.TownStage);
            _map.SetShopOwner(data.ShopOwner);
            _map.SetHome(data.Home);
            _warningHint.text = data.WarningHint;
            ShowGauges(_survival, data.Survival);
            ShowAbilities(data.Abilities);
            _talentTag.SetActive(data.Talent);
            _tendencyLabel.text = data.TendencyLabel;
            _knob.anchorMin = _knob.anchorMax = new Vector2(data.TendencyPosition, 0.5f);
            ShowDots(data.SlotsUsed, data.SlotsPerYear);
            _action.SetLabel(data.ActionLabel);
            _tendencyCard.SetActive(data.ShowTendency);
            ShowTour(!string.IsNullOrEmpty(data.ActionLabel));
        }

        // 구경 화면은 값이 바뀌지 않아서 게이지와 배속 버튼을 감추고 마을을 크게 보여 줘요.
        private void ShowTour(bool tour)
        {
            _action.gameObject.SetActive(tour);
            foreach (GameObject stat in _stats)
            {
                stat.SetActive(!tour);
            }

            _speedBox.gameObject.SetActive(!tour);

            _map.SetTour(tour);
        }

        /// <summary>아래 한 줄 안내 ("문제집 풀기 하는 중 · 37일 남음").</summary>
        public void SetStatus(string text)
        {
            _status.text = text;
        }

        /// <summary>지금 아래 한 줄 안내 글자.</summary>
        public string StatusText => _status.text;

        /// <summary>
        /// 배속 버튼을 그 배속(1·2·4)으로 보여요. 글자는 "2x", 1x보다 빠르면 강조색이에요 (2x 노랑, 4x 주색).
        /// </summary>
        public void SetSpeed(int speed)
        {
            _speedLabel.text = GameSpeed.Label(speed);
            _speedOn = speed > 1;
            Color fill = speed >= 4 ? UiTheme.Primary : _speedOn ? UiTheme.Money : UiTheme.Surface;
            Color ink = speed >= 4 ? Color.white : UiTheme.Ink;
            _speedBox.SetColors(fill, UiTheme.Outline);
            _speedLabel.color = ink;
            _speedIcon.color = ink;
        }

        /// <summary>지금 배속 버튼 글자.</summary>
        public string SpeedLabel => _speedLabel.text;

        /// <summary>배속 버튼이 강조색인지 (1x보다 빠를 때).</summary>
        public bool SpeedHighlighted => _speedOn;

        /// <summary>메뉴 알약의 코인 수. 글자는 "메뉴 · 12코인"이에요 (결정 377).</summary>
        public void SetCoins(int coins)
        {
            _coins.text = $"{MenuName} · {coins}코인";
        }

        /// <summary>지금 메뉴 알약 글자.</summary>
        public string CoinsText => _coins.text;

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            ClayBox stats = ui.Card(column, "상태", 3);
            BuildSurvival(ui, stats.Rect);
            BuildAbilities(ui, stats.Rect);
            BuildTendency(ui, stats.Rect);
            _map = TownMap.Create(ui, column);
            RectTransform dots = BuildDots(ui, column);
            _stats = new[] { stats.gameObject, dots.gameObject };
            BuildStatus(ui, column);
            _action = ui.ActionButton(column, "처음으로", ButtonKind.Secondary, "home");
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _map.Wire();
            _hud.Wire();
            _hud.MoneyPressed -= ForwardMoney; // 다시 이어도 한 번만 받아요
            _hud.MoneyPressed += ForwardMoney;
            _action.OnClick(() => ActionPressed?.Invoke());
            _speedIcon.sprite = PixelIcons.FastForward(); // 코드로 그린 그림은 씬에 저장되지 않아서 실행할 때 끼워요
            _speed.onClick.RemoveAllListeners();
            _speed.onClick.AddListener(() => SpeedPressed?.Invoke());

            _menu.onClick.RemoveAllListeners();
            _menu.onClick.AddListener(() => MenuPressed?.Invoke());
        }

        private void ForwardMoney() => MoneyPressed?.Invoke();

        private static void ShowGauges(GaugeBar[] bars, List<GaugeLine> lines)
        {
            for (int i = 0; i < bars.Length && i < lines.Count; i++)
            {
                GaugeLine line = lines[i];
                string name = line.Max > 0 ? $"{line.Name} 최대 {line.Max}" : line.Name;
                bars[i].Show(name, line.Value, line.Color, line.Warning);
            }
        }

        private void ShowAbilities(List<GaugeLine> lines)
        {
            for (int i = 0; i < _abilities.Length && i < lines.Count; i++)
            {
                _abilities[i].text = $"{lines[i].Name} {lines[i].Value}";
            }
        }

        private void ShowDots(int used, int perYear)
        {
            for (int i = 0; i < _dots.Length; i++)
            {
                _dots[i].color = i < used ? UiTheme.Primary : UiTheme.Surface;
            }

            _dotsText.text = $"{used} / {perYear}";
        }

        private void BuildSurvival(UiFactory ui, Transform card)
        {
            RectTransform header = ScreenParts.CardHeader(ui, card, "상태");
            _warningHint = ui.Text(header, string.Empty, TextStyle.Body(10, UiTheme.Muted));
            ui.Spacer(header);
            TextMeshProUGUI talent = ui.Tag(header, "재능: 예체능", UiTheme.Money, UiTheme.Ink);
            _talentTag = talent.transform.parent.gameObject;
            _survival = Bars(ui, card, 3);
        }

        private void BuildAbilities(UiFactory ui, Transform card)
        {
            _abilities = new TextMeshProUGUI[6];
            for (int row = 0; row < 2; row++)
            {
                RectTransform line = ui.RowNode(card, "Row", 6);
                for (int col = 0; col < 3; col++)
                {
                    TextMeshProUGUI text = ui.Text(line, string.Empty, TextStyle.Strong(11, UiTheme.SubInk));
                    UiFactory.EqualWidth(text);
                    _abilities[row * 3 + col] = text;
                }
            }
        }

        // 아래 안내 한 줄 오른쪽에 배속 버튼과 메뉴 알약을 둬요. 메뉴는 고교 생활 보기에서도 보여서 엔딩 코인을 바로 쓸 수
        // 있어요 (옷장은 메뉴 카드 안에 있어요, 결정 377). 배속 버튼은 시간이 흐르지 않는 고교 생활 보기에서는
        // 감춰요(ShowTour).
        private void BuildStatus(UiFactory ui, Transform column)
        {
            RectTransform row = ui.RowNode(column, "안내 줄", 6);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            BuildStatusText(ui, row);
            BuildSpeed(ui, row);
            ClayBox pill = ui.Box(row, MenuName, BoxStyle.Pill(UiTheme.Money));
            ui.Row(pill, 0, 8, 12);
            UiFactory.Size(pill, -1f, 44f);
            _coins = UiFactory.NoWrap(ui.Text(pill.Rect, MenuName, TextStyle.Strong(12, UiTheme.Ink)));
            _menu = ui.Pressable(pill);
        }

        // 안내는 버튼 옆 남는 폭만 써요. 길면(방학·다음 예약) 두 줄까지 글자를 줄여서 버튼을 밀어내지 않아요.
        private void BuildStatusText(UiFactory ui, Transform row)
        {
            TextStyle status = TextStyle.Strong(12, UiTheme.SubInk).Aligned(TextAlignmentOptions.Left);
            _status = ui.Text(row, string.Empty, status);
            UiFactory.EqualWidth(_status);
            _status.enableAutoSizing = true;
            _status.fontSizeMin = UiFactory.Px(StatusMinSize);
            _status.fontSizeMax = UiFactory.Px(12f) * ui.TextScale;
        }

        // 배속 버튼: "▶▶ 1x" 도트 그림과 글자. 메뉴 알약과 같은 높이 44로 눈에 띄게 둬요.
        private void BuildSpeed(UiFactory ui, Transform row)
        {
            ClayBox speed = ui.Box(row, SpeedName, BoxStyle.Pill(UiTheme.Surface));
            ui.Row(speed, 4, 8, 12).childAlignment = TextAnchor.MiddleCenter;
            UiFactory.Size(speed, -1f, 44f);
            _speedIcon = ui.Picture(speed.Rect, "그림", PixelIcons.FastForward());
            UiFactory.Size(_speedIcon, 18f, 14f);
            _speedLabel = UiFactory.NoWrap(ui.Text(speed.Rect, GameSpeed.Label(1), TextStyle.Strong(14, UiTheme.Ink)));
            _speed = ui.Pressable(speed);
            _speedBox = speed;
            SetSpeed(1);
        }

        private static GaugeBar[] Bars(UiFactory ui, Transform card, int count)
        {
            var bars = new GaugeBar[count];
            for (int i = 0; i < count; i++)
            {
                bars[i] = ui.Gauge(card);
            }

            return bars;
        }

        private void BuildTendency(UiFactory ui, Transform parent)
        {
            RectTransform card = ui.ColumnNode(parent, "성향 막대", 3);
            _tendencyCard = card.gameObject;
            RectTransform labels = ui.RowNode(card, "Labels", 6);
            ui.Text(labels, "모범생", TextStyle.Strong(10, UiTheme.SubInk));
            ui.Spacer(labels);
            _tendencyLabel = ui.Tag(labels, string.Empty, UiTheme.Wealth, UiTheme.Ink);
            ui.Spacer(labels);
            ui.Text(labels, "자유로운 영혼", TextStyle.Strong(10, UiTheme.SubInk));
            _knob = TendencyTrack(ui, card);
        }

        private static RectTransform TendencyTrack(UiFactory ui, Transform parent)
        {
            ClayBox track = ui.Box(parent, "Track", new BoxStyle(UiTheme.Track, UiTheme.Ink, 5, 1.5f, 0));
            UiFactory.Size(track, -1f, 10f);
            Half(ui, track.Rect, 0f, UiTheme.Hex(0xA9BFCE));
            Half(ui, track.Rect, 0.5f, UiTheme.Hex(0xD4A9AE));
            RectTransform knob = ui.Box(track.Rect, "Knob", new BoxStyle(Color.white, UiTheme.Ink, 8, 2, 0)).Rect;
            knob.anchorMin = knob.anchorMax = new Vector2(0.5f, 0.5f);
            knob.sizeDelta = Vector2.one * UiFactory.Px(16f);
            return knob;
        }

        private static void Half(UiFactory ui, RectTransform track, float start, Color color)
        {
            RectTransform half = ui.Node(track, "Half");
            float inset = UiFactory.Px(1.5f);
            half.anchorMin = new Vector2(start, 0f);
            half.anchorMax = new Vector2(start + 0.5f, 1f);
            half.offsetMin = new Vector2(start > 0f ? 0f : inset, inset);
            half.offsetMax = new Vector2(start > 0f ? -inset : 0f, -inset);
            ui.Rounded(half, new Color(color.r, color.g, color.b, 0.7f), 3.5f);
        }

        private RectTransform BuildDots(UiFactory ui, Transform parent)
        {
            RectTransform row = ui.Centered(parent, 6);
            ui.Text(row, "올해 선택", TextStyle.Body(11, UiTheme.SubInk));
            _dots = new Image[DotCount];
            for (int i = 0; i < DotCount; i++)
            {
                _dots[i] = ui.Dot(row, 10f, UiTheme.Surface);
            }

            _dotsText = ui.Text(row, string.Empty, TextStyle.Strong(11, UiTheme.Ink));
            return row;
        }
    }
}
