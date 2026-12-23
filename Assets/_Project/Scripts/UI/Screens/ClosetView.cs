using System;
using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-07 옷장: 기본 착장과 코인 가게 옷을 골라 미리 보고, 코인으로 사거나 입어요 (결정 299).
    /// 결제 상품은 상점에서 사고, 여기에는 산 것만 보여요 (게시판 29).
    /// </summary>
    public sealed class ClosetView : ScreenView
    {
        private const string DefaultId = "";
        private const int Columns = 4;

        // 옷 단계를 나이 순서로 (outfits.json의 stages)
        private static readonly string[] s_stages =
            { "elementary", "middle", "high", "university", "worker", "senior" };
        private static readonly string[] s_stageNames = { "초등학교", "중학교", "고등학교", "대학", "직장", "노년" };

        [SerializeField] private TextMeshProUGUI _coins;
        [SerializeField] private CharacterRig _preview;
        [SerializeField] private TextMeshProUGUI _picked;
        [SerializeField] private RectTransform _grid;
        [SerializeField] private ClayButton _action;
        [SerializeField] private Button _close;

        private Closet _closet;
        private Wardrobe _wardrobe;
        private Appearance _look;
        private string _gender;
        private string _stage;
        private string _track;
        private string _selected = DefaultId;
        private string _asking; // "살까요?"를 물은 옷이에요

        /// <summary>[닫기]를 눌렀을 때.</summary>
        public event Action Closed;

        /// <summary>옷을 사거나 갈아입었을 때.</summary>
        public event Action Changed;

        /// <summary>지금 고른 칸 (빈 글자는 기본 착장).</summary>
        public string Selected => _selected;

        /// <summary>그 사람의 모습과 옷장으로 열어요. 입은 옷이 처음 골라져 있어요.</summary>
        public void Open(Closet closet, Appearance look, string gender, string stage, string track)
        {
            _closet = closet;
            _wardrobe = Ui?.Parts?.Wardrobe;
            _look = look;
            _gender = gender;
            _stage = stage;
            _track = track;
            _selected = closet.Equipped ?? DefaultId;
            _asking = null;
            Refresh();
        }

        /// <summary>칸을 골라요 (빈 글자는 기본 착장).</summary>
        public void Select(string id)
        {
            _selected = id ?? DefaultId;
            _asking = null;
            Refresh();
        }

        /// <summary>
        /// 고른 옷(null은 기본 착장)에 맞는 아래 버튼 글자와 누를 수 있는지예요.
        /// </summary>
        public static (string label, bool enabled) ActionFor(
            OutfitData outfit, Closet closet, string gender, string stage)
        {
            if (outfit == null)
            {
                bool wearing = string.IsNullOrEmpty(closet.Equipped);
                return wearing ? ("기본 착장을 입는 중", false) : ("기본 착장으로 갈아입기", true);
            }

            if (Wardrobe.IsPaid(outfit) && !closet.Owns(outfit.id))
            {
                return ("결제 준비 중", false);
            }

            if (closet.Owns(outfit.id))
            {
                return !Wardrobe.Fits(outfit, gender, stage) ? ("지금 단계에서는 못 입어요", false)
                    : closet.Equipped == outfit.id ? ("입는 중", false) : ("입기", true);
            }

            return BuyAction(outfit, closet, gender, stage);
        }

        private static (string label, bool enabled) BuyAction(
            OutfitData outfit, Closet closet, string gender, string stage)
        {
            if (!Wardrobe.Fits(outfit, gender, stage)) // 지금 못 입는 옷은 팔지 않아요 (게시판 65)
            {
                return (FromWhen(outfit, gender, stage), false);
            }

            return closet.Coins >= outfit.price
                ? ($"{outfit.price}코인으로 사기", true)
                : ($"코인이 모자라요 ({closet.Coins}/{outfit.price})", false);
        }

        // 입을 수 있는 단계 이름을 이어 적어요 (상품 카드).
        internal static string StagesOf(OutfitData outfit) => outfit.stages.Length == 0 ? "언제든"
            : string.Join("·", outfit.stages.Select(stage => s_stageNames[Array.IndexOf(s_stages, stage)]));

        // 나중에 입게 되는 옷은 "대학부터 입어요", 지나간 옷은 "지금 단계에서는 못 입어요"예요.
        internal static string FromWhen(OutfitData outfit, string gender, string stage)
        {
            for (int i = Array.IndexOf(s_stages, stage) + 1; i < s_stages.Length; i++)
            {
                if (Wardrobe.Fits(outfit, gender, s_stages[i]))
                {
                    return s_stageNames[i] + "부터 입어요";
                }
            }

            return "지금 단계에서는 못 입어요";
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            BuildHeader(ui, column);
            ClayBox stage = ui.Box(column, "미리 보기", new BoxStyle(UiTheme.Hex(0xEFE6D6), UiTheme.Ink, 16, 2, 3));
            UiFactory.Size(stage, -1f, 136f);
            ui.Column(stage, 0, 6, 0).childAlignment = TextAnchor.LowerCenter;
            _preview = SceneArt.Figure(ui, stage.Rect, 124f);
            TextStyle picked = TextStyle.Strong(13, UiTheme.Ink).Aligned(TextAlignmentOptions.Center);
            _picked = ui.Text(column, string.Empty, picked);
            _grid = ui.Node(column, "옷 목록");
            var grid = _grid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(UiFactory.Px(78f), UiFactory.Px(88f));
            grid.spacing = Vector2.one * UiFactory.Px(6f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Columns;
            grid.childAlignment = TextAnchor.UpperCenter;
            UiFactory.Flex(_grid, 1f, 1f);
            _action = ui.ActionButton(column, "입기", ButtonKind.Primary, "check");
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _action.OnClick(Act);
            _close.onClick.RemoveAllListeners();
            _close.onClick.AddListener(() => Closed?.Invoke());
        }

        private void BuildHeader(UiFactory ui, Transform column)
        {
            RectTransform header = ui.RowNode(column, "머리", 8);
            header.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            ui.Text(header, "옷장", TextStyle.Heading(26));
            ui.Spacer(header);
            _coins = ui.Tag(header, "코인 0", UiTheme.Money, UiTheme.Ink);
            ClayBox close = ui.Box(header, "닫기", BoxStyle.Pill(UiTheme.Surface));
            ui.Row(close, 0, 6, 14);
            ui.Text(close.Rect, "닫기", TextStyle.Strong(13, UiTheme.Ink));
            _close = ui.Pressable(close);
        }

        // 미리 보기 캐릭터가 천천히 좌우로 돌아서 앞·옆모습을 모두 보여 줘요 (3D, 결정 302).
        private void Update()
        {
            if (_preview != null && _preview.Dressed)
            {
                CharacterPose pose = CharacterPose.For("idle", Time.unscaledTime);
                pose.Yaw = 40f * Mathf.Sin(Time.unscaledTime * 0.9f);
                _preview.Pose(pose);
            }
        }

        private void Refresh()
        {
            if (_wardrobe == null || _closet == null)
            {
                return;
            }

            OutfitData picked = _wardrobe.Find(_selected);
            OutfitData shown = picked ?? _wardrobe.DefaultFor(_gender, _stage, _track);
            _coins.text = $"코인 {_closet.Coins}";
            _preview.Dress(_look, shown, _gender, _stage);
            _picked.text = picked != null ? picked.name : $"기본 착장 · {shown?.name}";
            (string label, bool enabled) = ActionFor(picked, _closet, _gender, _stage);
            _action.SetLabel(label);
            _action.SetInteractable(enabled);
            ShowCheck(enabled);
            if (picked != null && !_closet.Owns(picked.id) && !Wardrobe.IsPaid(picked))
            {
                _picked.text += "\n" + UiText.CoinWays; // 코인 버는 법 (게시판 30)
            }
            BuildTiles(_wardrobe.DefaultFor(_gender, _stage, _track)); // 고른 옷을 미리 봐도 첫 칸은 기본 착장이에요
        }

        // 누를 수 없을 때는 체크 표시를 감춰요 (게시판 30).
        private void ShowCheck(bool shown)
        {
            foreach (Image image in _action.GetComponentsInChildren<Image>(true))
            {
                if (image.name == "아이콘")
                {
                    image.gameObject.SetActive(shown);
                }
            }
        }

        private void BuildTiles(OutfitData basic)
        {
            Clear(_grid);
            Tile(DefaultId, basic, "기본 착장", "무료");
            foreach (OutfitData outfit in _wardrobe.Shop)
            {
                if (!Wardrobe.IsPaid(outfit) || _closet.Owns(outfit.id)) // 안 산 결제 옷은 상점에만 있어요
                {
                    Tile(outfit.id, outfit, outfit.name, Note(outfit));
                }
            }
        }

        private string Note(OutfitData outfit)
        {
            if (_closet.Equipped == outfit.id && Wardrobe.Fits(outfit, _gender, _stage))
            {
                return "입는 중";
            }

            return _closet.Owns(outfit.id) ? "가진 옷" : $"{outfit.price}코인";
        }

        private void Tile(string id, OutfitData outfit, string name, string note)
        {
            bool picked = id == _selected;
            var style = new BoxStyle(picked ? UiTheme.Wealth : UiTheme.Surface,
                picked ? UiTheme.Primary : UiTheme.Line, 12, picked ? 2.5f : 1.5f, 0);
            ClayBox box = Ui.Box(_grid, "옷 " + name, style);
            Ui.Column(box, 0, 3, 2).childAlignment = TextAnchor.UpperCenter;
            CharacterRig figure = SceneArt.Figure(Ui, box.Rect, 50f);
            figure.Dress(_look, outfit, _gender, _stage);
            Small(box.Rect, name, TextStyle.Strong(10, UiTheme.Ink));
            Small(box.Rect, note, TextStyle.Body(9, UiTheme.SubInk));
            Ui.Pressable(box).onClick.AddListener(() =>
            {
                SoundPlayer.Play(SfxId.Tap);
                Select(id);
            });
        }

        private void Small(Transform parent, string text, TextStyle style)
        {
            UiFactory.NoWrap(Ui.Text(parent, text, style.Aligned(TextAlignmentOptions.Center)));
        }

        // 코인은 되돌릴 수 없으니 한 번 더 눌러야 사요 (게시판 66).
        private void Ask(OutfitData picked)
        {
            _asking = picked.id;
            _action.SetLabel($"{picked.price}코인으로 살까요?");
        }

        // 가진 옷은 갈아입고, 새 옷은 사요(사면 바로 입어요). 새로 산 옷이 지금 모습에 보이면 true예요.
        private bool Wear(OutfitData picked)
        {
            if (picked == null || _closet.Owns(picked.id))
            {
                _closet.Equip(picked?.id);
                return false;
            }

            return _closet.Buy(picked) == BuyResult.Bought && Wardrobe.Fits(picked, _gender, _stage);
        }

        private void Act()
        {
            OutfitData picked = _wardrobe.Find(_selected);
            if (picked != null && !_closet.Owns(picked.id) && _asking != picked.id)
            {
                Ask(picked);
                return;
            }

            bool cheer = Wear(picked);
            _asking = null; // 산 뒤나 갈아입은 뒤에는 다시 물어요
            Changed?.Invoke();
            Refresh();
            if (cheer)
            {
                _picked.text = $"{picked.name}\n{UiText.ClosetCheer}";
            }
        }
    }
}
