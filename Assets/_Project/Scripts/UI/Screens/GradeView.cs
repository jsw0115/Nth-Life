using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-02 학년: 지금 상태와 [선택하기]/[다음 해로] (화면 명세 4장, UI/UX 설계 5-2 순서).
    /// </summary>
    public sealed class GradeView : ScreenView
    {
        private const int DotCount = 3;

        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _warningHint;
        [SerializeField] private GaugeBar[] _survival;
        [SerializeField] private GameObject _talentTag;
        [SerializeField] private GaugeBar[] _abilities;
        [SerializeField] private GameObject _tendencyCard;
        [SerializeField] private TextMeshProUGUI _tendencyLabel;
        [SerializeField] private RectTransform _knob;
        [SerializeField] private Image[] _dots;
        [SerializeField] private TextMeshProUGUI _dotsText;
        [SerializeField] private ClayButton _action;

        /// <summary>행동 버튼을 눌렀을 때.</summary>
        public event Action ActionPressed;

        /// <summary>
        /// 값을 보여 줘요.
        /// </summary>
        public void Bind(GradeScreenData data)
        {
            _hud.Show(data.Hud);
            _warningHint.text = data.WarningHint;
            ShowGauges(_survival, data.Survival);
            ShowGauges(_abilities, data.Abilities);
            _talentTag.SetActive(data.Talent);
            _tendencyCard.SetActive(data.ShowTendency);
            _tendencyLabel.text = data.TendencyLabel;
            _knob.anchorMin = _knob.anchorMax = new Vector2(data.TendencyPosition, 0.5f);
            ShowDots(data.SlotsUsed, data.SlotsPerYear);
            _action.SetLabel(data.ActionLabel);
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            SceneArt.Build(ui, column, 96f);
            BuildSurvival(ui, column);
            BuildAbilities(ui, column);
            BuildTendency(ui, column);
            ui.Spacer(column);
            BuildDots(ui, column);
            _action = ui.ActionButton(column, "선택하기", ButtonKind.Primary);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _action.OnClick(() => ActionPressed?.Invoke());
        }

        private static void ShowGauges(GaugeBar[] bars, List<GaugeLine> lines)
        {
            for (int i = 0; i < bars.Length && i < lines.Count; i++)
            {
                GaugeLine line = lines[i];
                bars[i].Show(line.Name, line.Value, line.Color, line.Warning);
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

        private void BuildSurvival(UiFactory ui, Transform parent)
        {
            ClayBox card = ui.Card(parent, "생존 게이지", 6);
            RectTransform header = ScreenParts.CardHeader(ui, card.Rect, "생존");
            _warningHint = ui.Text(header, string.Empty, TextStyle.Body(10, UiTheme.Muted));
            _survival = Bars(ui, card.Rect, 3);
        }

        private void BuildAbilities(UiFactory ui, Transform parent)
        {
            ClayBox card = ui.Card(parent, "능력치 게이지", 5);
            RectTransform header = ScreenParts.CardHeader(ui, card.Rect, "능력치");
            TextMeshProUGUI talent = ui.Tag(header, "재능: 예체능", UiTheme.Money, UiTheme.Ink);
            _talentTag = talent.transform.parent.gameObject;
            _abilities = Bars(ui, card.Rect, 6);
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
            ClayBox card = ui.Card(parent, "성향 막대", 6);
            _tendencyCard = card.gameObject;
            RectTransform labels = ui.RowNode(card.Rect, "Labels", 6);
            ui.Text(labels, "모범생", TextStyle.Strong(11, UiTheme.Hex(0x2E6DA8)));
            ui.Spacer(labels);
            _tendencyLabel = ui.Tag(labels, string.Empty, UiTheme.Hex(0xDDEFFF), UiTheme.Hex(0x2E6DA8));
            ui.Spacer(labels);
            ui.Text(labels, "자유로운 영혼", TextStyle.Strong(11, UiTheme.Hex(0xC25B8A)));
            _knob = TendencyTrack(ui, card.Rect);
        }

        private static RectTransform TendencyTrack(UiFactory ui, Transform parent)
        {
            ClayBox track = ui.Box(parent, "Track", new BoxStyle(UiTheme.Track, UiTheme.Ink, 5, 1.5f, 0));
            UiFactory.Size(track, -1f, 10f);
            Half(ui, track.Rect, 0f, UiTheme.Hex(0x8EC9FF));
            Half(ui, track.Rect, 0.5f, UiTheme.Hex(0xFFB3C7));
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

        private void BuildDots(UiFactory ui, Transform parent)
        {
            RectTransform row = ui.Centered(parent, 6);
            ui.Text(row, "올해 선택", TextStyle.Body(11, UiTheme.SubInk));
            _dots = new Image[DotCount];
            for (int i = 0; i < DotCount; i++)
            {
                _dots[i] = ui.Dot(row, 10f, UiTheme.Surface);
            }

            _dotsText = ui.Text(row, string.Empty, TextStyle.Strong(11, UiTheme.Ink));
        }
    }
}
