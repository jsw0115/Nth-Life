using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-01 시작: 성별을 고르고 새 인생을 시작해요 (화면 명세 3장).
    /// </summary>
    public sealed class StartView : ScreenView
    {
        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private CharacterView _scene;
        [SerializeField] private Button _male;
        [SerializeField] private Button _female;

        /// <summary>성별 버튼을 눌렀을 때 ("male", "female").</summary>
        public event Action<string> GenderChosen;

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            column.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            ui.Spacer(column);
            BuildLogo(ui, column);
            _scene = SceneArt.Build(ui, column, 120f, -44f, 44f);
            ui.Text(column, "성별을 골라 주세요", TextStyle.Heading(22).Aligned(s_center));
            ui.Text(column, "성별에 따른 능력치 차이는 없어요", TextStyle.Body(13, UiTheme.SubInk).Aligned(s_center));
            RectTransform row = ui.RowNode(column, "Gender", 12);
            _male = GenderTile(ui, row, "남", "남자 아이", UiTheme.Hex(0x8EC9FF));
            _female = GenderTile(ui, row, "여", "여자 아이", UiTheme.Hex(0xFFB3C7));
            BuildTip(ui, column);
            ui.Spacer(column);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            if (_scene != null)
            {
                _scene.Show("male_elementary", "female_elementary");
            }

            _male.onClick.RemoveAllListeners();
            _male.onClick.AddListener(() => GenderChosen?.Invoke("male"));
            _female.onClick.RemoveAllListeners();
            _female.onClick.AddListener(() => GenderChosen?.Invoke("female"));
        }

        private static void BuildLogo(UiFactory ui, Transform parent)
        {
            RectTransform logo = ui.ColumnNode(parent, "Logo", 2);
            ui.Text(logo, "N회차", TextStyle.Heading(22).Colored(UiTheme.Primary).Aligned(s_center));
            ui.Text(logo, "인생", TextStyle.Heading(56).Aligned(s_center));
            ui.Text(logo, "이번 인생은 어떻게 살아 볼까요?", TextStyle.Body(12, UiTheme.Muted).Aligned(s_center));
        }

        private static Button GenderTile(UiFactory ui, Transform row, string letter, string caption, Color fill)
        {
            ClayBox box = ui.Box(row, "Btn " + letter, new BoxStyle(fill, UiTheme.Ink, 20, 2, 4));
            UiFactory.Size(box, -1f, 112f);
            UiFactory.EqualWidth(box);
            ui.Column(box, 2, 0, 0).childAlignment = TextAnchor.MiddleCenter;
            // 버튼 이름에 맞게 그 성별의 아이를 보여 줘요. 부품이 없으면 글자예요.
            string gender = letter == "남" ? "male" : "female";
            CharacterRig child = SceneArt.Figure(ui, box.Rect, 76f);
            child.DressFor(CharacterView.StartLook(gender, gender == "male" ? 0 : 1), gender, "elementary", null, null);
            if (!child.Dressed)
            {
                UnityEngine.Object.DestroyImmediate(child.transform.parent.parent.gameObject);
                ui.Text(box.Rect, letter, TextStyle.Heading(40).Aligned(s_center));
            }

            ui.Text(box.Rect, caption, TextStyle.Strong(12, UiTheme.Ink).Aligned(s_center));
            return ui.Pressable(box);
        }

        private static void BuildTip(UiFactory ui, Transform parent)
        {
            ClayBox tip = ui.Box(parent, "Tip", BoxStyle.Outline(UiTheme.Surface, UiTheme.SoftLine, 12));
            ui.Row(tip, 0, 8, 12);
            TextMeshProUGUI text = ui.Text(tip.Rect, "집안 형편(1~5단계)은 시작할 때 무작위로 정해져요",
                TextStyle.Body(12, UiTheme.SubInk).Aligned(s_center));
            UiFactory.Flex(text, 1f, 0f);
        }
    }
}
