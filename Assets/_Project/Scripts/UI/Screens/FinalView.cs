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
        private const float PhotoHeight = 80f; // 마무리 화면 사진 높이 (초안)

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

        private RectTransform _photos; // 씬에 저장한 화면에도 붙게 처음 쓸 때 만들어요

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
            ShowPhotos(data.Photos);
            _tier.text = UiText.Tier(data.Tier);
            _playTime.text = data.PlayTime;
            for (int i = 0; i < _gaugeNames.Length && i < data.Gauges.Count; i++)
            {
                _gaugeNames[i].text = data.Gauges[i].Name;
                _gaugeValues[i].text = data.Gauges[i].Value.ToString();
            }
            ShowHistory(data.History);
            _tour.gameObject.SetActive(data.CanTour);
            ScrollToTop();
        }

        // 빈 줄은 감춰요.
        private static void ShowLine(TextMeshProUGUI label, string text)
        {
            label.text = text;
            label.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        // 사진첩의 사진을 정산 줄 아래에 나란히 보여요. 그림은 장면을 다시 써요 (게시판 3-5-5).
        private void ShowPhotos(IReadOnlyList<PhonePicture> photos)
        {
            if (_photos == null)
            {
                _photos = Ui.RowNode(_record.transform.parent, "사진첩", 6);
                _photos.SetSiblingIndex(_record.transform.GetSiblingIndex() + 1);
            }

            Clear(_photos);
            _photos.gameObject.SetActive(photos.Count > 0);
            foreach (PhonePicture photo in photos)
            {
                AddPhoto(photo);
            }
        }

        private void AddPhoto(PhonePicture photo)
        {
            RectTransform column = Ui.ColumnNode(_photos, "사진", 2);
            UiFactory.EqualWidth(column);
            Sprite sprite = PixelScenes.Find(photo.Scene)?.back;
            if (sprite != null)
            {
                UiFactory.Size(Ui.Picture(column, photo.Caption, sprite), -1f, PhotoHeight);
            }

            Ui.Text(column, photo.Caption, TextStyle.Body(11, UiTheme.Ink).Aligned(s_center));
        }

        // 화면을 다음 판에서 다시 써서, 밀어 둔 자리를 맨 위로 돌려요.
        private void ScrollToTop()
        {
            var scroll = _headline.GetComponentInParent<ScrollRect>(true);
            if (scroll != null)
            {
                scroll.content.anchoredPosition = Vector2.zero;
            }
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
            // 줄이 많은 판은 카드가 눌리지 않고 통째로 밀어 봐요. 버튼은 늘 아래에 있어요 (게시판 67).
            RectTransform cards = ScreenParts.ScrollList(ui, column);
            cards.GetComponent<VerticalLayoutGroup>().spacing = UiFactory.Px(10) * ui.GapScale;
            BuildTop(ui, cards);
            BuildGrid(ui, cards);
            BuildHistory(ui, cards);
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
            RectTransform header = ScreenParts.CardHeader(ui, card.Rect, "선택 기록");
            ui.Spacer(header);
            _historyCount = ui.Text(header, string.Empty, TextStyle.Strong(12, UiTheme.Muted));
            _history = ui.ColumnNode(card.Rect, "Rows", 4);
        }
    }
}
