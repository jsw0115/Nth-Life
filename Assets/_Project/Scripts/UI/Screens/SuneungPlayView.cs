using System;
using NthLife.Life;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 수능 영역 하나의 화면이에요 (게시판 14): 규칙 카드 → 놀이 → 채점 카드. 규칙은 <see cref="SuneungGame"/>이 세고 여기서는
    /// 그리고 누르기만 전해요. 시간은 <see cref="Time.unscaledDeltaTime"/>으로 흘리고, 한 프레임에
    /// <see cref="TownLoop.MaxStep"/>까지만 흘려요. 판이 바뀔 때만 다시 그려서, 두 손가락으로 빨리 눌러도 놓치지 않아요.
    /// </summary>
    public sealed partial class SuneungPlayView : ScreenView
    {
        /// <summary>채점·규칙 카드의 버튼이 눌리기까지의 시간(초). 급하게 누르던 손이 바로 넘기지 않게 해요 (초안).</summary>
        public const float OutcomeWait = 0.8f;

        private const float SceneHeight = 90f;

        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _status;
        [SerializeField] private RectTransform _body;
        [SerializeField] private TextMeshProUGUI _notice;

        private ExamAreaScreenData _data;
        private SuneungGame _game;
        private int _board; // 지금 그려 둔 판
        private Action _refresh; // 판은 그대로일 때 바뀐 모양만 고쳐요
        private ClayButton[] _held = new ClayButton[0]; // 잠깐 눌리지 않는 버튼
        private float _wait;

        /// <summary>영역의 규칙 카드를 보여 줘요. 하던 놀이는 버려요.</summary>
        public void Bind(ExamAreaScreenData data)
        {
            _data = data;
            _game = null;
            _hud.Show(data.Hud);
            _title.text = data.Title;
            _notice.text = data.Notice;
            _status.text = string.Empty;
            Clear(_body);
            ExamHall();
            RuleCard(data);
            RuleButtons();
        }

        private void RuleCard(ExamAreaScreenData data)
        {
            ClayBox card = Ui.Card(_body, "규칙", 6);
            Ui.Text(card.Rect, data.Rule, TextStyle.Strong(14, UiTheme.Ink));
            if (data.DoneText.Length > 0)
            {
                Ui.Text(card.Rect, data.DoneText, TextStyle.Body(12, UiTheme.SubInk));
            }

            if (data.LastChanceText.Length > 0)
            {
                Ui.Text(card.Rect, data.LastChanceText, TextStyle.Strong(12, UiTheme.Primary));
            }
        }

        private void RuleButtons()
        {
            ClayButton start = Ui.ActionButton(_body, "시작하기", ButtonKind.Primary);
            start.OnClick(() => Begin(false));
            ClayButton free = Ui.ActionButton(_body, "시간 제한 없이 풀기", ButtonKind.Secondary);
            free.OnClick(() => Begin(true));
            ClayButton hand = Ui.ActionButton(_body, "맡기기", ButtonKind.Secondary);
            hand.OnClick(() => _data.Delegate());
            Hold(start, free, hand);
        }

        // [다음 영역으로]와 [맡기기]는 같은 자리라, 카드가 바뀐 직후의 누르기는 받지 않아요.
        private void Hold(params ClayButton[] buttons)
        {
            _held = buttons;
            _wait = OutcomeWait;
            foreach (ClayButton button in buttons)
            {
                button.SetInteractable(false);
            }
        }

        /// <summary>놀이를 시작해요. free는 시간 제한 없는 방식이에요.</summary>
        public void Begin(bool free)
        {
            _wait = 0f; // 기다리던 버튼은 곧 지워져요
            _game = _data.NewGame(free);
            Draw();
        }

        /// <summary>끝낸 영역의 점수를 보여 줘요. 점수는 이미 저장한 뒤예요.</summary>
        public void ShowOutcome(ExamOutcomeData data)
        {
            _game = null;
            _status.text = string.Empty;
            Clear(_body);
            ExamHall();
            ClayBox card = Ui.Card(_body, "채점", 6);
            Ui.Text(card.Rect, data.Headline, TextStyle.Heading(24).Aligned(TextAlignmentOptions.Center));
            Ui.Text(card.Rect, data.Detail, TextStyle.Body(13, UiTheme.SubInk).Aligned(TextAlignmentOptions.Center));
            ClayButton next = Ui.ActionButton(_body, data.ButtonLabel, ButtonKind.Primary);
            next.OnClick(() => data.Next());
            Hold(next);
        }

        /// <summary>시간을 흘려요 (Update가 불러요).</summary>
        public void Step(float seconds)
        {
            if (_game != null)
            {
                _game.Tick(seconds);
                AfterChange();
            }
            else if (_wait > 0f)
            {
                _wait -= seconds;
                foreach (ClayButton button in _held)
                {
                    button.SetInteractable(_wait <= 0f);
                }
            }
        }

        private void Update() => Step(Mathf.Min(Time.unscaledDeltaTime, TownLoop.MaxStep));

        // 누르거나 시간이 흐른 뒤예요. 끝났으면 놀이를 비운 뒤 한 번만 알려서, 마지막 순간의 두 번째 누르기는 갈 곳이 없어요.
        private void AfterChange()
        {
            if (_game.Done)
            {
                SuneungGame done = _game;
                _game = null;
                _data.Finish(done);
            }
            else if (_game.Board != _board)
            {
                Draw();
            }
            else
            {
                _refresh();
                ShowStatus();
            }
        }

        // 놀이가 끝난 뒤에 온 누르기는 버려요.
        private void Tap(Action act)
        {
            if (_game != null)
            {
                act();
                AfterChange();
            }
        }

        private void Draw()
        {
            _board = _game.Board;
            _refresh = () => { };
            Clear(_body);
            switch (_game)
            {
                case SuneungQuizGame quiz when quiz.Falls:
                    DrawFalling(quiz);
                    break;
                case SuneungQuizGame quiz:
                    DrawQuiz(quiz);
                    break;
                case SuneungPairGame pairs:
                    DrawPairs(pairs);
                    break;
                case SuneungHuntGame hunt:
                    DrawHunt(hunt);
                    break;
            }

            ShowStatus();
        }

        private void ShowStatus()
        {
            bool free = _game is SuneungQuizGame quiz && quiz.Free;
            string left = free
                ? $"{_game.Board + 1} / {SuneungPlayRules.FreeQuestions}번"
                : $"{Mathf.CeilToInt(_game.Left)}초";
            _status.text = $"{left} · 맞힘 {_game.Right} · 틀림 {_game.Wrong}";
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            RectTransform top = ui.RowNode(column, "Top", 6);
            _title = UiFactory.NoWrap(ui.Text(top, string.Empty, TextStyle.Heading(20)));
            ui.Spacer(top);
            _status = UiFactory.NoWrap(ui.Text(top, string.Empty, TextStyle.Strong(13, UiTheme.Primary)));
            _body = ui.ColumnNode(column, "Body", 8);
            UiFactory.Flex(_body, 1f, 1f);
            _notice = ui.Text(column, string.Empty, TextStyle.Body(10, UiTheme.Muted));
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }

        // 시험장(교실) 그림이에요. 남는 높이를 채우고, 그림은 넘치는 위아래를 잘라요. 도트 그림은 저장되지 않아 띄울 때 끼워요.
        private void ExamHall()
        {
            ClayBox frame = Ui.Box(_body, "시험장", BoxStyle.Card(UiTheme.Surface));
            UiFactory.Size(frame, -1f, SceneHeight);
            UiFactory.Flex(frame, 1f, 1f);
            RectTransform inside = Ui.Node(frame.Rect, "Mask");
            UiFactory.Stretch(inside, 3f);
            inside.gameObject.AddComponent<RectMask2D>();
            Sprite room = PixelScenes.Find("school").back;
            Image picture = Ui.Picture(inside, "교실", room);
            UiFactory.Stretch(picture.rectTransform, 0f);
            var fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectRatio = room.rect.width / room.rect.height;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        }
    }
}
