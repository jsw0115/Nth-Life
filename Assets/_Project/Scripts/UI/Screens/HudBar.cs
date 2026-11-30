using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 화면 위쪽 칩 줄: 나이·학년·학기, 집안 형편, 돈 (화면 명세 4장, 시안 HUD).
    /// </summary>
    public sealed class HudBar : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _time;
        [SerializeField] private TextMeshProUGUI _tier;
        [SerializeField] private TextMeshProUGUI _money;

        /// <summary>
        /// parent 아래에 칩 줄을 만들어요.
        /// </summary>
        public static HudBar Create(UiFactory ui, Transform parent)
        {
            RectTransform row = ui.RowNode(parent, "HUD", 6);
            HudBar hud = row.gameObject.AddComponent<HudBar>();
            hud._time = ui.Chip(row, string.Empty, UiTheme.Surface);
            hud._tier = ui.Chip(row, string.Empty, UiTheme.Wealth);
            ui.Spacer(row);
            hud._money = ui.Chip(row, string.Empty, UiTheme.Money);
            return hud;
        }

        /// <summary>
        /// 값을 보여 줘요.
        /// </summary>
        public void Show(HudData data)
        {
            _time.text = data.Time;
            _tier.text = UiText.Tier(data.Tier);
            _money.text = UiText.Money(data.Money);
        }
    }
}
