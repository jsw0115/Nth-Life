using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-06 결과: 진학한 학교와 보너스, 형편, 최종 게이지 9개, 선택 기록, 플레이 시간 (화면 명세 10장).
    /// </summary>
    public sealed class FinalView : ScreenView
    {
        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private TextMeshProUGUI _headline;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _bonus;
        [SerializeField] private TextMeshProUGUI _preferred;
        [SerializeField] private TextMeshProUGUI _enrollment;
        [SerializeField] private TextMeshProUGUI _record;
        [SerializeField] private TextMeshProUGUI _coins;
        [SerializeField] private TextMeshProUGUI _tier;
        [SerializeField] private TextMeshProUGUI _playTime;
        [SerializeField] private TextMeshProUGUI[] _gaugeNames;
        [SerializeField] private TextMeshProUGUI[] _gaugeValues;
        [SerializeField] private TextMeshProUGUI _historyCount;
        [SerializeField] private RectTransform _history;
        [SerializeField] private ClayButton _restart;
        [SerializeField] private ClayButton _album;
        [SerializeField] private ClayButton _tour;

        /// <summary>[다음 인생]을 눌렀을 때.</summary>
        public event Action RestartPressed;

        /// <summary>[앨범 보기]를 눌렀을 때.</summary>
        public event Action AlbumPressed;

        /// <summary>[고교 생활 보기]를 눌렀을 때.</summary>
        public event Action TourPressed;

        /// <summary>
        /// 값을 보여 줘요.
        /// </summary>
        public void Bind(FinalScreenData data)
        {
            _headline.text = data.Headline;
            _title.text = data.Title;
            _bonus.text = data.Bonus;
            ShowLine(_preferred, data.Preferred);
            ShowLine(_enrollment, data.Enrollment);
            ShowLine(_record, data.Record);
            _tier.text = UiText.Tier(data.Tier);
            _playTime.text = data.PlayTime;
            for (int i = 0; i < _gaugeNames.Length && i < data.Gauges.Count; i++)
            {
                _gaugeNames[i].text = data.Gauges[i].Name;
                _gaugeValues[i].text = data.Gauges[i].Value.ToString();
            }

            ShowHistory(data.History);
            _tour.gameObject.SetActive(data.CanTour);
        }

        // 빈 줄은 감추고, 보이는 줄은 글자 높이를 지켜요.
        private void ShowLine(TextMeshProUGUI label, string text)
        {
            label.text = text;
            label.gameObject.SetActive(!string.IsNullOrEmpty(text));
            KeepHeight(label, text);
        }

        // 입학·졸업·입사·직장 줄(과 정산 줄)이 여러 줄이면 칸이 모자랄 때 글자끼리 겹치지 않게, 글자 높이는 지켜요.
        // 모자란 만큼은 게이지 칸과 선택 기록 칸이 줄어들어요 (직장 뼈대 설계 3-7).
        private void KeepHeight(TextMeshProUGUI label, string text)
        {
            float width = ((RectTransform)transform).rect.width;
            if (width < 1f)
            {
                width = 360f * UiTheme.Unit;
            }

            var keep = label.GetComponent<LayoutElement>();
            if (keep == null)
            {
                keep = label.gameObject.AddComponent<LayoutElement>();
            }

            // 화면 양옆 16, 카드 안쪽 16 (ScreenColumn·BuildTop)
            float inner = width - 2f * (16f + 16f) * UiTheme.Unit;
            keep.minHeight = string.IsNullOrEmpty(text) ? -1f : label.GetPreferredValues(text, inner, 0f).y;
        }

        /// <summary>이번 인생에서 받은 코인 ("엔딩 코인 +50 · 모은 코인 120"). 빈 글자면 감춰요.</summary>
        public void ShowCoins(string text)
        {
            _coins.text = text;
            _coins.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            BuildTop(ui, column);
            BuildGrid(ui, column);
            BuildHistory(ui, column);
            _tour = ui.ActionButton(column, "고교 생활 보기", ButtonKind.Primary, "school");
            RectTransform row = ui.RowNode(column, "Next", 8);
            _album = ui.ActionButton(row, "앨범 보기", ButtonKind.Secondary);
            _restart = ui.ActionButton(row, "다음 인생", ButtonKind.Secondary, "replay");
            UiFactory.EqualWidth(_album);
            UiFactory.EqualWidth(_restart);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _restart.OnClick(() => RestartPressed?.Invoke());
            _tour.OnClick(() => TourPressed?.Invoke());
            _album.OnClick(() => AlbumPressed?.Invoke());
        }

        private void ShowHistory(List<KeyValuePair<string, string>> history)
        {
            _historyCount.text = $"{history.Count}칸";
            Clear(_history);
            foreach (KeyValuePair<string, string> item in history)
            {
                RectTransform row = Ui.RowNode(_history, item.Key, 8);
                Ui.Text(row, item.Key, TextStyle.Body(12, UiTheme.Muted));
                Ui.Spacer(row);
                Ui.Text(row, item.Value, TextStyle.Body(12, UiTheme.Ink));
            }
        }

        private void BuildTop(UiFactory ui, Transform parent)
        {
            ClayBox card = ui.Box(parent, "진학 카드", new BoxStyle(UiTheme.Surface, UiTheme.Ink, 20, 2, 4));
            ui.Column(card, 6, 16, 16).childAlignment = TextAnchor.UpperCenter;
            _headline = ui.Text(card.Rect, string.Empty, TextStyle.Strong(12, UiTheme.Primary).Aligned(s_center));
            _title = ui.Text(card.Rect, string.Empty, TextStyle.Heading(30).Aligned(s_center));
            _bonus = ui.Text(card.Rect, string.Empty, TextStyle.Body(12, UiTheme.SubInk).Aligned(s_center));
            _preferred = ui.Text(card.Rect, string.Empty, TextStyle.Strong(12, UiTheme.Good).Aligned(s_center));
            _enrollment = ui.Text(card.Rect, string.Empty, TextStyle.Strong(13, UiTheme.Ink).Aligned(s_center));
            _record = ui.Text(card.Rect, string.Empty, TextStyle.Strong(12, UiTheme.Ink).Aligned(s_center));
            _coins = ui.Text(card.Rect, string.Empty, TextStyle.Strong(12, UiTheme.Primary).Aligned(s_center));
            RectTransform chips = ui.Centered(card.Rect, 6);
            _tier = ui.Chip(chips, string.Empty, UiTheme.Wealth);
            _playTime = ui.Chip(chips, string.Empty, UiTheme.Surface);
        }

        private void BuildGrid(UiFactory ui, Transform parent)
        {
            ClayBox card = ui.Card(parent, "최종 게이지", 8);
            ScreenParts.CardHeader(ui, card.Rect, "최종 게이지");
            _gaugeNames = new TextMeshProUGUI[9];
            _gaugeValues = new TextMeshProUGUI[9];
            for (int row = 0; row < 3; row++)
            {
                RectTransform line = ui.RowNode(card.Rect, "Row", 6);
                for (int col = 0; col < 3; col++)
                {
                    Tile(ui, line, row * 3 + col, row == 0 ? UiTheme.Hex(0xFFF2E8) : UiTheme.Hex(0xF3F8FF));
                }
            }
        }

        private void Tile(UiFactory ui, Transform line, int index, Color fill)
        {
            ClayBox tile = ui.Box(line, "Tile", BoxStyle.Flat(fill, 10));
            UiFactory.EqualWidth(tile);
            ui.Column(tile, 0, 6, 8);
            _gaugeNames[index] = ui.Text(tile.Rect, string.Empty, TextStyle.Body(10, UiTheme.SubInk));
            _gaugeValues[index] = ui.Text(tile.Rect, string.Empty, TextStyle.Strong(16, UiTheme.Ink));
        }

        private void BuildHistory(UiFactory ui, Transform parent)
        {
            ClayBox card = ui.Card(parent, "선택 기록", 6);
            UiFactory.Flex(card, 1f, 1f);
            RectTransform header = ScreenParts.CardHeader(ui, card.Rect, "선택 기록");
            ui.Spacer(header);
            _historyCount = ui.Text(header, string.Empty, TextStyle.Strong(12, UiTheme.Muted));
            _history = ScreenParts.ScrollList(ui, card.Rect);
        }
    }
}
