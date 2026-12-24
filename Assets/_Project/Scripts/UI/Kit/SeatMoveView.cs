using System;
using NthLife.Characters;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>승진 카드에서 새 자리로 옮기는 장면에 필요한 값이에요 (게시판 3-2-5).</summary>
    public sealed class SeatMoveData
    {
        /// <summary>사무실 장면 이름이에요 ("company" 또는 "company_ceo").</summary>
        public string Scene { get; set; }

        /// <summary>앞 자리예요 (장면 속 비율, 아래가 0).</summary>
        public Vector2 From { get; set; }

        /// <summary>새 자리예요.</summary>
        public Vector2 To { get; set; }

        /// <summary>걷는 사람을 내 모습으로 입혀요. 없으면 빈 사람이에요.</summary>
        public Action<CharacterRig> Dress { get; set; }
    }

    /// <summary>
    /// 사무실 그림 위에서 내가 앞 자리에서 새 자리로 걸어가 앉아요. 씬에는 없어서 카드가 처음 쓸 때 만들어요. 크기와 시간은 초안이에요.
    /// </summary>
    public sealed class SeatMoveView : MonoBehaviour
    {
        /// <summary>걷는 시간(초)이에요.</summary>
        public const float Seconds = 1.5f;

        private const float Side = 150f; // 그림 한 변 (시안 단위)
        private const float FigureWidth = 32f / PixelScenes.Size;
        private const float FigureHeight = 44f / PixelScenes.Size;

        private Image _back;
        private RectTransform _me;
        private CharacterRig _rig;
        private readonly System.Collections.Generic.List<Image> _desks = new System.Collections.Generic.List<Image>();
        private PixelScenes.Desk[] _scene;
        private SeatMoveData _data;
        private float _time;

        /// <summary>지금 서 있는 발 자리예요.</summary>
        public Vector2 Feet { get; private set; }

        /// <summary>parent 아래에 빈 장면을 만들어요.</summary>
        public static SeatMoveView Create(UiFactory ui, Transform parent)
        {
            RectTransform row = ui.Node(parent, "새 자리");
            UiFactory.Size(row, -1f, Side);
            var view = row.gameObject.AddComponent<SeatMoveView>();
            RectTransform picture = ui.Node(row, "그림");
            picture.sizeDelta = new Vector2(UiFactory.Px(Side), UiFactory.Px(Side));
            view._back = view.Layer(picture, "배경");
            view._me = ui.Node(picture, "나");
            view._rig = CharacterRig.Create(ui.Parts, view._me);
            return view;
        }

        /// <summary>그 자리 옮기기를 처음부터 보여 줘요.</summary>
        public void Show(SeatMoveData data)
        {
            PixelScenes.Scene scene = PixelScenes.Find(data.Scene);
            _data = data;
            _scene = scene.desks ?? Array.Empty<PixelScenes.Desk>();
            _back.sprite = scene.back;
            while (_desks.Count < _scene.Length)
            {
                _desks.Add(Layer((RectTransform)_back.transform.parent, "책상"));
            }

            for (int i = 0; i < _desks.Count; i++)
            {
                _desks[i].gameObject.SetActive(i < _scene.Length);
                _desks[i].sprite = i < _scene.Length ? _scene[i].front : null;
            }

            data.Dress?.Invoke(_rig);
            _time = 0f;
            Step(0f);
        }

        /// <summary>시간을 흘려 걸음과 자세를 바꿔요.</summary>
        public void Step(float seconds)
        {
            if (_data == null)
            {
                return;
            }

            _time += seconds;
            float t = Mathf.Clamp01(_time / Seconds);
            Feet = Vector2.Lerp(_data.From, _data.To, t);
            _me.anchorMin = new Vector2(Feet.x - FigureWidth / 2f, Feet.y);
            _me.anchorMax = new Vector2(Feet.x + FigureWidth / 2f, Feet.y + FigureHeight);
            _me.offsetMin = _me.offsetMax = Vector2.zero;
            _rig.Pose(PoseAt(t));
            SortDesks();
        }

        private void Update() => Step(Time.unscaledDeltaTime);

        // 가는 동안은 걷는 방향을 보고, 도착하면 앉아서 일해요.
        private CharacterPose PoseAt(float t)
        {
            if (t >= 1f)
            {
                return CharacterPose.For("type", _time);
            }

            CharacterPose pose = CharacterPose.For("walk", _time);
            Vector2 way = _data.To - _data.From;
            pose.Yaw = (way.x >= 0f ? 1f : -1f) * (way.y <= 0f ? 45f : 135f);
            return pose;
        }

        // 내 발보다 아래(앞)에 있는 책상은 나를 가려요. 발 가까운 책상이 위에 오게 차례를 맞춰요.
        private void SortDesks()
        {
            int behind = 1; // 0은 배경
            for (int i = 0; i < _scene.Length; i++)
            {
                if (_scene[i].seat.y - 0.5f / PixelScenes.Size >= Feet.y)
                {
                    _desks[i].transform.SetSiblingIndex(behind++);
                }
            }

            _me.SetSiblingIndex(behind);
        }

        private Image Layer(RectTransform parent, string name)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)node.transform;
            rect.SetParent(parent, false);
            UiFactory.Stretch(rect, 0f);
            var image = node.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }
    }
}
