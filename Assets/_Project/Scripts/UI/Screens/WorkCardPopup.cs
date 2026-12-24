using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 직장 사건 카드 팝업이에요. 제목·안내 글자·버튼 8개(남는 것은 숨김)·맨 아래 작은 줄이에요
    /// (구현계획_직장말풍선 Task 4, 결정 351). 야근 요청·야식·마감·장애·워라밸 카드가 이 팝업 하나를 써요.
    /// 새로 그린 뒤 잠깐은 버튼을 받지 않아요. 탭 연타나 [받기]를 빠르게 누르던 손가락이 다음 카드(야식)를 고르지 않게요.
    /// </summary>
    public sealed class WorkCardPopup : PopupView
    {
        // 버튼 글자 크기예요. 가장 긴 야식 버튼("컵라면 · 멘탈 +2 · 체력 +2 · 건강 −2")이 한 줄에 들어가게 기본(20)보다 작아요.
        private const float ButtonTextSize = 17f;
        private const float ButtonMinTextSize = 12f; // 긴 버튼 글자가 줄어드는 가장 작은 크기 (초안)
        private const float LargeSidePadding = 8f; // 큰 글자에서 버튼 글자 양옆 여백 (시안 단위, 초안, 결정 704)

        private const float FigureHeight = 96f; // 상품 카드의 옷 그림 (시안 단위, 초안, 게시판 29)

        private const float GapHeight = 12f; // 위험한 버튼 위 틈 (시안 단위, 초안, 게시판 35)

        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _message;
        [SerializeField] private RawImage _face;
        [SerializeField] private ClayButton[] _buttons;
        [SerializeField] private ClayButton _footer;

        private const float PictureWidth = 260f; // 장면 그림의 가장 큰 너비 (디자인 px)

        private RectTransform _gap; // 위험한 버튼 위의 틈 (실행할 때 만들어요)
        private RawImage _picture; // 장면 그림 (실행할 때 만들어요)

        /// <summary>
        /// 값을 보여 줘요. 버튼은 필요한 만큼만 보이고, 맨 아래 줄은 글자가 있을 때만 보여요.
        /// </summary>
        public void Bind(WorkCardData data)
        {
            LockInput();
            _title.text = data.Title;
            _message.text = data.Message;
            BindFace(_face, data.Face);
            BindMove(data.Move);
            BindFigure(data.Dress);
            BindPicture(data.Picture);
            for (int i = 0; i < _buttons.Length; i++)
            {
                BindButton(_buttons[i], i < data.Buttons.Count ? data.Buttons[i] : null);
            }

            PlaceGap(data);
            bool hasFooter = !string.IsNullOrEmpty(data.Footer);
            _footer.gameObject.SetActive(hasFooter);
            _footer.SetLabel(data.Footer);
            _footer.OnClick(Unlocked(data.FooterTap));
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform modal = ModalColumn(ui);
            _title = ui.Text(modal, string.Empty, TextStyle.Heading(26).Aligned(s_center));
            _face = BuildFace(ui, modal);
            _message = ui.Text(modal, string.Empty, TextStyle.Body(14, UiTheme.SubInk).Aligned(s_center));
            _buttons = new ClayButton[WorkCardData.MaxButtons];
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i] = ui.ActionButton(modal, "버튼", ButtonKind.Primary);
                _buttons[i].GetComponentInChildren<TextMeshProUGUI>().fontSize = UiFactory.Px(ButtonTextSize) * ui.TextScale;
            }

            _footer = ui.ActionButton(modal, string.Empty, ButtonKind.Secondary);
            UiFactory.Size(_footer, -1f, 40f);
        }

        private SeatMoveView _move; // 씬에 저장하지 않고 처음 쓸 때 만들어요

        // 승진 카드의 자리 옮기기 그림은 안내 글 위에 넣어요 (게시판 3-2-5).
        private void BindMove(SeatMoveData move)
        {
            if (move != null && _move == null)
            {
                _move = SeatMoveView.Create(Ui, _message.transform.parent);
                _move.transform.SetSiblingIndex(_message.transform.GetSiblingIndex());
            }

            if (_move != null)
            {
                _move.gameObject.SetActive(move != null);
            }

            if (move != null)
            {
                _move.Show(move);
            }
        }

        // 제목 바로 밑에 그림 전체를 두 배 안에서 보여요. 씬을 다시 만들지 않아도 보여요.
        private void BindPicture(Texture2D picture)
        {
            if (_picture == null && picture != null)
            {
                _picture = NewPicture();
            }

            if (_picture == null)
            {
                return;
            }

            _picture.transform.parent.gameObject.SetActive(picture != null);
            if (picture != null)
            {
                float scale = Mathf.Min(2f, PictureWidth / picture.width);
                _picture.texture = picture;
                _picture.rectTransform.sizeDelta = new Vector2(
                    UiFactory.Px(picture.width * scale), UiFactory.Px(picture.height * scale));
                UiFactory.Size(_picture.transform.parent, -1f, picture.height * scale);
            }
        }

        private RawImage NewPicture()
        {
            var frame = new GameObject("장면", typeof(RectTransform));
            frame.transform.SetParent(_title.transform.parent, false);
            frame.transform.SetSiblingIndex(_title.transform.GetSiblingIndex() + 1);
            var image = new GameObject("그림", typeof(RectTransform), typeof(RawImage));
            image.transform.SetParent(frame.transform, false);
            var picture = image.GetComponent<RawImage>();
            picture.raycastTarget = false;
            return picture;
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }

        private CharacterRig _figure; // 씬에 저장하지 않고 처음 쓸 때 만들어요

        // 상품 카드의 옷 그림도 안내 글 위에 넣어요 (게시판 29).
        private void BindFigure(Action<CharacterRig> dress)
        {
            if (dress != null && _figure == null)
            {
                _figure = SceneArt.Figure(Ui, _message.transform.parent, FigureHeight);
                _figure.transform.parent.parent.SetSiblingIndex(_message.transform.GetSiblingIndex());
            }

            if (_figure != null)
            {
                _figure.transform.parent.parent.gameObject.SetActive(dress != null);
            }

            dress?.Invoke(_figure);
        }

        // 위험한 버튼은 위 버튼과 떨어뜨려요 (게시판 35). 첫 칸이면 틈이 필요 없어요.
        private void PlaceGap(WorkCardData data)
        {
            int at = DangerIndex(data);
            if (at > 0 && _gap == null)
            {
                _gap = Ui.Node(_buttons[0].transform.parent, "틈");
                UiFactory.Size(_gap, -1f, GapHeight);
            }

            if (_gap == null)
            {
                return;
            }

            _gap.gameObject.SetActive(at > 0);
            if (at > 0)
            {
                _gap.SetAsLastSibling(); // 앞에 있던 틈이 번호를 밀지 않게
                _gap.SetSiblingIndex(_buttons[at].transform.GetSiblingIndex());
            }
        }

        // 첫 칸이 아닌 위험 버튼의 번호예요. 없으면 -1이에요.
        private int DangerIndex(WorkCardData data)
        {
            for (int i = 1; i < _buttons.Length && i < data.Buttons.Count; i++)
            {
                if (data.Buttons[i].Kind == ButtonKind.Danger)
                {
                    return i;
                }
            }

            return -1;
        }

        // 보일 때(Show)도 다시 잠가요.
        private void OnEnable() => LockInput();

        private void BindButton(ClayButton button, CardButton data)
        {
            button.gameObject.SetActive(data != null);
            if (data == null)
            {
                return;
            }

            // 큰 글자에서 긴 글자는 한 줄로 줄여요 (결정 650).
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            UiFactory.ShrinkToFit(UiFactory.NoWrap(label), ButtonMinTextSize);
            // 큰 글자는 긴 글자가 버튼 폭까지 줄어 양옆에 닿아서 그때만 여백을 둬요 (결정 704).
            int side = Ui.TextScale > 1f ? Mathf.RoundToInt(UiFactory.Px(LargeSidePadding)) : 0;
            button.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(side, side, 0, 0);
            button.SetLabel(data.Label);
            button.SetKind(data.Kind);
            button.SetInteractable(data.Enabled);
            button.OnClick(Unlocked(data.Click));
        }
    }
}
