using System;
using System.Collections.Generic;
using NthLife.Life;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    // 놀이 네 가지를 그려요 (결정 241). 누르기에는 그 판의 번호를 함께 넘겨요.
    public sealed partial class SuneungPlayView
    {
        private const float WordHeight = 52f;
        private const float CellHeight = 72f;
        private const float PictureSize = 60f;
        private const int HuntColumns = 3;

        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;
        // 낱말마다 다른 높이에서 떨어지기 시작해요 (땅에는 함께 닿아요).
        private static readonly float[] s_stagger = { 0f, 0.16f, 0.06f, 0.22f };

        // 국어: 네 줄로 낱말이 떨어져요.
        private void DrawFalling(SuneungQuizGame quiz)
        {
            Prompt(quiz.Current, 18);
            RectTransform field = Ui.Node(_body, "Field");
            UiFactory.Flex(field, 1f, 1f);
            var words = new List<RectTransform>();
            int board = _board;
            for (int i = 0; i < quiz.Current.Options.Count; i++)
            {
                int option = i;
                words.Add(FallingWord(field, i, quiz.Current.Options[i], () => quiz.Answer(board, option)));
            }

            _refresh = () => PlaceWords(quiz, words);
            _refresh();
        }

        private RectTransform FallingWord(RectTransform field, int lane, string word, Action act)
        {
            ClayBox box = Ui.Box(field, "Word " + (lane + 1), BoxStyle.Card(UiTheme.Money));
            box.Rect.anchorMin = new Vector2(lane / (float)SuneungBank.Options, 1f);
            box.Rect.anchorMax = new Vector2((lane + 1f) / SuneungBank.Options, 1f);
            box.Rect.pivot = new Vector2(0.5f, 1f);
            box.Rect.sizeDelta = new Vector2(-UiFactory.Px(4f), UiFactory.Px(WordHeight));
            Ui.Row(box, 0, 2, 3).childAlignment = TextAnchor.MiddleCenter;
            UiFactory.Flex(Ui.Text(box.Rect, word, TextStyle.Strong(12, UiTheme.Ink).Aligned(s_center)), 1f, 0f);
            Ui.Pressable(box).onClick.AddListener(() => Tap(act));
            return box.Rect;
        }

        private static void PlaceWords(SuneungQuizGame quiz, List<RectTransform> words)
        {
            float room = ((RectTransform)words[0].parent).rect.height - UiFactory.Px(WordHeight);
            for (int i = 0; i < words.Count; i++)
            {
                float down = Mathf.Lerp(s_stagger[i], 1f, quiz.Fallen);
                words[i].anchoredPosition = new Vector2(0f, -down * Mathf.Max(0f, room));
            }
        }

        // 수학 빠른 계산과 시간 제한 없는 방식: 문제 하나와 보기 넷이에요.
        private void DrawQuiz(SuneungQuizGame quiz)
        {
            ClayBox card = Prompt(quiz.Current, 22);
            card.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            UiFactory.Flex(card, 1f, 2f); // 남는 높이는 문제와 보기가 2:1:1로 나눠 가져요
            int board = _board;
            for (int row = 0; row < quiz.Current.Options.Count; row += 2)
            {
                RectTransform line = Ui.RowNode(_body, "Options", 8);
                for (int i = row; i < row + 2; i++)
                {
                    int option = i;
                    Option(line, quiz.Current, i, () => quiz.Answer(board, option));
                }
            }
        }

        private void Option(RectTransform line, SuneungItem item, int index, Action act)
        {
            ClayBox cell = item.OptionsArePictures
                ? PictureCell(line, item.Options[index], act)
                : WordCell(line, item.Options[index], act);
            cell.name = "Option " + (index + 1);
        }

        private ClayBox Prompt(SuneungItem item, float size)
        {
            ClayBox card = Ui.Card(_body, "문제", 6);
            if (item.Picture.Length > 0)
            {
                UiFactory.Size(Ui.Picture(card.Rect, "그림", PixelExamIcons.Find(item.Picture)), -1f, PictureSize);
            }

            Ui.Text(card.Rect, item.Prompt, TextStyle.Heading(size).Aligned(s_center));
            return card;
        }

        // 영어: 왼쪽 그림 넷, 오른쪽 낱말 넷이에요. 눌러 둔 칸은 노랗고, 맞춘 짝은 흐려져요.
        private void DrawPairs(SuneungPairGame pairs)
        {
            var refresh = new List<Action>();
            int board = _board;
            for (int i = 0; i < pairs.Pictures.Count; i++)
            {
                string picture = pairs.Pictures[i];
                string word = pairs.Words[i];
                RectTransform row = Ui.RowNode(_body, "Row", 8);
                ClayBox left = PictureCell(row, picture, () => pairs.PickPicture(board, picture));
                ClayBox right = WordCell(row, word, () => pairs.PickWord(board, word));
                left.name = "Picture " + picture;
                right.name = "Word " + word;
                refresh.Add(() => Mark(left, pairs.Picture == picture, pairs.Matched(picture)));
                refresh.Add(() => Mark(right, pairs.Word == word, pairs.Matched(word)));
            }

            _refresh = () => refresh.ForEach(act => act());
        }

        // 탐구: 위에 찾을 그림, 아래에 열두 칸이에요. 누른 칸은 흐려져요.
        private void DrawHunt(SuneungHuntGame hunt)
        {
            ClayBox card = Ui.Box(_body, "찾을 것", BoxStyle.Card(UiTheme.Money));
            Ui.Row(card, 8, 4, 12).childAlignment = TextAnchor.MiddleCenter;
            UiFactory.Size(Ui.Picture(card.Rect, "그림", PixelExamIcons.Find(hunt.Target)), 40f, 40f);
            Ui.Text(card.Rect, "찾을 것: " + hunt.Target, TextStyle.Heading(18));
            var refresh = new List<Action>();
            int board = _board;
            RectTransform line = null;
            for (int i = 0; i < hunt.Cells.Count; i++)
            {
                int cell = i;
                line = i % HuntColumns == 0 ? Ui.RowNode(_body, "Row", 8) : line;
                ClayBox box = PictureCell(line, hunt.Cells[i], () => hunt.Tap(board, cell));
                box.name = "Cell " + (i + 1);
                refresh.Add(() => Mark(box, false, hunt.Taken(cell)));
            }

            _refresh = () => refresh.ForEach(act => act());
        }

        private ClayBox PictureCell(RectTransform line, string picture, Action act)
        {
            ClayBox cell = Cell(line, act);
            UiFactory.Size(Ui.Picture(cell.Rect, "그림", PixelExamIcons.Find(picture)), PictureSize, PictureSize);
            return cell;
        }

        private ClayBox WordCell(RectTransform line, string word, Action act)
        {
            ClayBox cell = Cell(line, act);
            UiFactory.Flex(Ui.Text(cell.Rect, word, TextStyle.Strong(16, UiTheme.Ink).Aligned(s_center)), 1f, 0f);
            return cell;
        }

        private ClayBox Cell(RectTransform line, Action act)
        {
            ClayBox cell = Ui.Box(line, "Cell", BoxStyle.Card(UiTheme.Surface));
            UiFactory.Size(cell, -1f, CellHeight);
            UiFactory.EqualWidth(cell);
            UiFactory.Flex(cell, 1f, 1f); // 긴 화면에서는 칸이 함께 커져요
            Ui.Row(cell, 0, 4, 6).childAlignment = TextAnchor.MiddleCenter;
            cell.gameObject.AddComponent<CanvasGroup>();
            Ui.Pressable(cell).onClick.AddListener(() => Tap(act));
            return cell;
        }

        private static void Mark(ClayBox cell, bool picked, bool gone)
        {
            cell.SetColors(picked ? UiTheme.Money : UiTheme.Surface, UiTheme.Outline);
            cell.GetComponent<CanvasGroup>().alpha = gone ? 0.25f : 1f;
        }
    }
}
