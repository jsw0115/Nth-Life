using System;
using System.Collections.Generic;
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
        private const int DotCount = 3;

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
        [SerializeField] private Button _closet;
        [SerializeField] private TextMeshProUGUI _coins;
        [SerializeField] private Button _skip;
        [SerializeField] private GameObject _skipBox;

        /// <summary>[처음으로]를 눌렀을 때 (고교 생활 보기).</summary>
        public event Action ActionPressed;

        /// <summary>[옷장]을 눌렀을 때 (결정 299).</summary>
        public event Action ClosetPressed;

        /// <summary>[잠 건너뛰기]를 눌렀을 때 (결정 309).</summary>
        public event Action SkipPressed;

        /// <summary>마을.</summary>
        public TownMap Map => _map;

        /// <summary>
        /// 값을 보여 줘요.
        /// </summary>
        public void Bind(GradeScreenData data)
        {
            _hud.Show(data.Hud);
            _map.SetLook(data.Gender, data.Stage, data.Track);
            _map.SetCampus(data.Campus);
            _warningHint.text = data.WarningHint;
            ShowGauges(_survival, data.Survival);
            ShowAbilities(data.Abilities);
            _talentTag.SetActive(data.Talent);
            _tendencyLabel.text = data.TendencyLabel;
            _knob.anchorMin = _knob.anchorMax = new Vector2(data.TendencyPosition, 0.5f);
            ShowDots(data.SlotsUsed, data.SlotsPerYear);
            _action.SetLabel(data.ActionLabel);
            bool tour = !string.IsNullOrEmpty(data.ActionLabel);
            _action.gameObject.SetActive(tour);
            // 구경 화면은 값이 바뀌지 않아서 게이지를 감추고 마을을 크게 보여 줘요.
            foreach (GameObject stat in _stats)
            {
                stat.SetActive(!tour);
            }

            _tendencyCard.SetActive(data.ShowTendency);
            _map.SetTour(tour);
        }

        /// <summary>아래 한 줄 안내 ("문제집 하는 중 · 5초").</summary>
        public void SetStatus(string text)
        {
            _status.text = text;
        }

        /// <summary>취침 시간 건너뛰기 버튼을 보이거나 감춰요.</summary>
        public void SetSkip(bool visible)
        {
            _skipBox.SetActive(visible);
        }

        /// <summary>옷장 버튼의 코인 수.</summary>
        public void SetCoins(int coins)
        {
            _coins.text = $"옷장 · {coins}코인";
        }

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
            _action.OnClick(() => ActionPressed?.Invoke());
            _skip.onClick.RemoveAllListeners();
            _skip.onClick.AddListener(() => SkipPressed?.Invoke());
            _closet.onClick.RemoveAllListeners();
            _closet.onClick.AddListener(() => ClosetPressed?.Invoke());
        }

        private static void ShowGauges(GaugeBar[] bars, List<GaugeLine> lines)
        {
            for (int i = 0; i < bars.Length && i < lines.Count; i++)
            {
                GaugeLine line = lines[i];
                bars[i].Show(line.Name, line.Value, line.Color, line.Warning);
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

        // 아래 안내 한 줄 오른쪽에 옷장 버튼을 둬요. 고교 생활 보기에서도 보여서 엔딩 코인을 바로 쓸 수 있어요.
        private void BuildStatus(UiFactory ui, Transform column)
        {
            RectTransform row = ui.RowNode(column, "안내 줄", 6);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            TextStyle status = TextStyle.Strong(12, UiTheme.SubInk).Aligned(TextAlignmentOptions.Left);
            _status = ui.Text(row, string.Empty, status);
            UiFactory.Flex(_status, 1f, 0f);
            ClayBox skip = ui.Box(row, "잠 건너뛰기", BoxStyle.Pill(UiTheme.Surface));
            ui.Row(skip, 0, 8, 12);
            UiFactory.Size(skip, -1f, 44f);
            UiFactory.NoWrap(ui.Text(skip.Rect, "잠 건너뛰기", TextStyle.Strong(12, UiTheme.Ink)));
            _skip = ui.Pressable(skip);
            _skipBox = skip.gameObject;
            _skipBox.SetActive(false);
            ClayBox pill = ui.Box(row, "옷장", BoxStyle.Pill(UiTheme.Money));
            ui.Row(pill, 0, 8, 12);
            UiFactory.Size(pill, -1f, 44f);
            _coins = UiFactory.NoWrap(ui.Text(pill.Rect, "옷장", TextStyle.Strong(12, UiTheme.Ink)));
            _closet = ui.Pressable(pill);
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
