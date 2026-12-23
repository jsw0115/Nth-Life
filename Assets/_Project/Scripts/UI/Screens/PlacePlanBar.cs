using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 장소를 누르면 장면 아래에 뜨는 "다음에 할 일" 버튼 줄이에요 (게시판 1). 시간은 멈추지 않고, 안 골라도 돼요.
    /// 씬에 저장하지 않고 처음 쓸 때 만들어요.
    /// </summary>
    public sealed class PlacePlanBar : MonoBehaviour
    {
        /// <summary>한 번에 보이는 보기 수예요.</summary>
        public const int Max = 3;

        private const float Margin = 6f;
        private const float Height = 44f;
        private const float TextSize = 12f;

        private readonly ClayButton[] _buttons = new ClayButton[Max];

        /// <summary>장면 틀(frame) 아래 끝에 만들어요.</summary>
        public static PlacePlanBar Create(UiFactory ui, RectTransform frame)
        {
            RectTransform row = ui.RowNode(frame, "할 일", Margin);
            row.anchorMin = Vector2.zero;
            row.anchorMax = new Vector2(1f, 0f);
            row.pivot = new Vector2(0.5f, 0f);
            row.offsetMin = new Vector2(UiFactory.Px(Margin), UiFactory.Px(Margin));
            // 오른쪽 아래 핸드폰 버튼 자리는 비워요
            row.offsetMax = new Vector2(
                -UiFactory.Px(Margin * 2 + PhoneView.ButtonSize), UiFactory.Px(Margin + Height));
            var bar = row.gameObject.AddComponent<PlacePlanBar>();
            for (int i = 0; i < Max; i++)
            {
                bar._buttons[i] = ui.ActionButton(row, string.Empty, ButtonKind.Secondary);
                UiFactory.Size(bar._buttons[i], -1f, Height);
                UiFactory.Flex(bar._buttons[i], 1f, 0f);
                bar._buttons[i].GetComponentInChildren<TextMeshProUGUI>().fontSize = UiFactory.Px(TextSize);
            }

            bar.Hide();
            return bar;
        }

        /// <summary>버튼을 보여 줘요. Max보다 많으면 앞에서부터예요.</summary>
        public void Show(IReadOnlyList<CardButton> options)
        {
            gameObject.SetActive(options.Count > 0);
            for (int i = 0; i < Max; i++)
            {
                bool used = i < options.Count;
                _buttons[i].gameObject.SetActive(used);
                if (used)
                {
                    _buttons[i].SetLabel(options[i].Label);
                    _buttons[i].OnClick(options[i].Click);
                }
            }
        }

        /// <summary>감춰요.</summary>
        public void Hide() => gameObject.SetActive(false);
    }
}
