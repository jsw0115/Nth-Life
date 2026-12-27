using System;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 전공과 대학 고르기: 전공 4개를 고르면 지원 가능한 대학이 나와요. 전문대, 진학 안 함, 재수도 여기서 골라요
    /// (화면 명세 SCR-13·30, 수능·대학 입학 설계 4-4).
    /// </summary>
    public sealed class PathPickView : ScreenView
    {
        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _grade;
        [SerializeField] private TextMeshProUGUI _notice;
        [SerializeField] private RectTransform _list;
        [SerializeField] private TextMeshProUGUI _juniorInfo;
        [SerializeField] private ClayButton _junior;
        [SerializeField] private ClayButton _skip;
        [SerializeField] private ClayButton _retake;
        private PathPickScreenData _data;

        /// <summary>[진학 안 함]을 눌렀을 때.</summary>
        public event Action SkipPressed;

        /// <summary>[재수]를 눌렀을 때.</summary>
        public event Action RetakePressed;

        /// <summary>
        /// 값을 보여 주고 전공 목록부터 시작해요.
        /// </summary>
        public void Bind(PathPickScreenData data)
        {
            _data = data;
            _hud.Show(data.Hud);
            _grade.text = data.GradeText;
            _juniorInfo.text = string.IsNullOrEmpty(data.RetakeText)
                ? data.JuniorText : data.JuniorText + "\n" + data.RetakeText;
            _junior.SetInteractable(data.JuniorOpen);
            _retake.gameObject.SetActive(data.CanRetake); // 두 번을 다 쓰면 보기가 사라져요 (화면 명세 11-3)
            ShowNotice(string.Empty);
            ShowMajors();
        }

        /// <summary>불합격 같은 안내를 보여 줘요. 빈 글자면 감춰요.</summary>
        public void ShowNotice(string text)
        {
            _notice.text = text;
            _notice.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        /// <summary>전공 4개를 보여 줘요.</summary>
        public void ShowMajors()
        {
            Clear(_list);
            for (int i = 0; i < _data.Majors.Count; i++)
            {
                MajorCard(i, _data.Majors[i]);
            }
        }

        /// <summary>그 전공으로 지원할 수 있는 대학을 보여 줘요.</summary>
        public void ShowUniversities(int majorIndex)
        {
            MajorCardData major = _data.Majors[majorIndex];
            Clear(_list);
            Ui.Text(_list, $"{major.Name} · {major.GradeText}에 지원할 대학", TextStyle.Heading(16));
            foreach (UniversityRowData row in major.Universities)
            {
                UniversityRow(row);
            }

            ClayButton back = Ui.ActionButton(_list, "전공 다시 고르기", ButtonKind.Secondary);
            back.OnClick(ShowMajors);
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            ScreenParts.Heading(ui, column, "어디로 갈까?", string.Empty);
            _grade = ui.Text(column, string.Empty, TextStyle.Strong(12, UiTheme.Primary));
            _notice = ui.Text(column, string.Empty, TextStyle.Strong(12, UiTheme.DangerInk));
            _list = ScreenParts.ScrollList(ui, column);
            _juniorInfo = ui.Text(column, string.Empty, TextStyle.Body(11, UiTheme.Muted));
            RectTransform buttons = ui.RowNode(column, "Buttons", 6);
            _junior = ui.ActionButton(buttons, "전문대", ButtonKind.Secondary);
            _skip = ui.ActionButton(buttons, "진학 안 함", ButtonKind.Secondary);
            _retake = ui.ActionButton(buttons, "재수", ButtonKind.Secondary);
            foreach (ClayButton button in new[] { _junior, _skip, _retake })
            {
                UiFactory.Flex(button, 1f, 0f);
            }
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _junior.OnClick(() => _data?.Junior());
            _skip.OnClick(() => SkipPressed?.Invoke());
            _retake.OnClick(() => RetakePressed?.Invoke());
        }

        private void MajorCard(int index, MajorCardData data)
        {
            ClayBox card = Ui.Box(_list, data.Name, BoxStyle.Card(UiTheme.Surface));
            Ui.Row(card, 10, 10, 12);
            RectTransform info = Ui.ColumnNode(card.Rect, "Info", 1);
            UiFactory.Flex(info, 1f, 0f);
            Ui.Text(info, data.Name, TextStyle.Heading(18));
            if (!string.IsNullOrEmpty(data.ScoreText))
            {
                Ui.Text(info, data.ScoreText, TextStyle.Body(11, UiTheme.SubInk));
            }

            if (!string.IsNullOrEmpty(data.BonusText))
            {
                Ui.Text(info, data.BonusText, TextStyle.Strong(11, UiTheme.Good));
            }

            Ui.Tag(card.Rect, data.GradeText, UiTheme.GoodSoft, UiTheme.Good);
            Ui.Pressable(card).onClick.AddListener(() => OpenMajor(index));
        }

        private void OpenMajor(int index)
        {
            SoundPlayer.Play(SfxId.Tap);
            ShowUniversities(index);
        }

        private void UniversityRow(UniversityRowData data)
        {
            ClayBox card = Ui.Box(_list, data.Name, BoxStyle.Card(UiTheme.Surface));
            Ui.Row(card, 8, 10, 12);
            RectTransform info = Ui.ColumnNode(card.Rect, "Info", 1);
            UiFactory.Flex(info, 1f, 0f);
            Ui.Text(info, data.Name, TextStyle.Heading(16));
            if (!string.IsNullOrEmpty(data.InterviewText))
            {
                Ui.Text(info, data.InterviewText, TextStyle.Body(11, UiTheme.SubInk));
            }

            Ui.Text(card.Rect, data.OddsText, TextStyle.Strong(13, UiTheme.SubInk));
            Action pick = data.Pick;
            Ui.Pressable(card).onClick.AddListener(() => pick());
        }
    }
}
