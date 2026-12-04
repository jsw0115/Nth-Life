using System;
using NthLife.Characters;
using NthLife.Life;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 마을이에요 (마을 방치 화면 설계 5·6장). 아래의 장소 버튼을 누르면 알려 주고, 걷는 동안은 사람들이 지나가는
    /// 거리를, 도착하면 그 장소의 안을 보여 줘요. 동작 그림이 있으면 번갈아 보여 주고, 없으면 한 장을 움직여요.
    /// </summary>
    public sealed class TownMap : MonoBehaviour
    {
        private const float WalkSpeed = 0.55f;
        private const float FrameSeconds = 0.35f;
        private const float StepRate = 2.6f; // 걸음 수/초
        private const float BlendSeconds = 0.3f;
        private const float TurnSeconds = 0.18f;
        private const float FloatSeconds = 1.6f;
        private const int PeopleSlots = 5;
        private const float StreetFeet = 56f / 360f;

        // Place 순서: 집, 학교, 놀이터, 학원, 회사. 거리 그림(scenes.json)에서 건물의 가운데예요.
        private static readonly float[] s_street = { 66f, 124f, 180f, 238f, 298f };
        private static readonly string[] s_scenes = { "home", "school", "playground", "academy", "company" };
        private static readonly string[] s_roles = { "휴식", "공부", "놀기", "예체능", "잠김" };

        [SerializeField] private CharacterSet _set;
        [SerializeField] private SceneSet _sceneSet;
        [SerializeField] private Button[] _places;
        [SerializeField] private ClayBox[] _plates;
        [SerializeField] private TextMeshProUGUI _companyRole;
        [SerializeField] private GameObject _lock;
        [SerializeField] private Image _back;
        [SerializeField] private Image[] _people;
        [SerializeField] private RectTransform _walker;
        [SerializeField] private Image _body;
        [SerializeField] private GameObject _placeholder;
        [SerializeField] private Image _front;
        [SerializeField] private RectTransform _me;
        [SerializeField] private TextMeshProUGUI _bubble;
        [SerializeField] private TextMeshProUGUI _float;

        private Sprite[] _frames = new Sprite[0];
        private SceneSet.Scene _scene;
        private Place _place = Place.Home;
        private Vector2 _target = Stand(Place.Home);
        private Vector2 _position = Stand(Place.Home);
        private bool _arrivalPending;
        private string _gender;
        private string _stage;
        private string _track;
        private string _action = "idle";
        private float _time;
        private float _floatLeft;
        private float _walkTime;
        private string _motionKey = "idle";
        private Vector3 _fromPose = new Vector3(0f, 0f, 1f);
        private Vector3 _pose = new Vector3(0f, 0f, 1f);
        private float _blend = 1f;
        private float _facing = 1f;

        /// <summary>장소를 눌렀을 때.</summary>
        public event Action<Place> Tapped;

        /// <summary>걸어서 도착했을 때 (한 번).</summary>
        public event Action Arrived;

        /// <summary>걷는 중이거나 도착을 아직 알리지 않았어요.</summary>
        public bool Walking => _arrivalPending;

        /// <summary>지금 보여 주는 동작.</summary>
        public string CurrentAction => _action;

        /// <summary>지금 보이는 장면 이름 (street, home, school, playground, academy, company).</summary>
        public string CurrentScene { get; private set; }

        /// <summary>거리에서의 캐릭터 비율 위치. 도착하면 그 장소의 위치예요.</summary>
        public Vector2 Position => _position;

        private string Shown => _arrivalPending && CurrentScene == "street" ? "walk" : _action;

        private float FacingTarget => CurrentScene == "street" && _target.x < _position.x ? -1f : 1f;

        /// <summary>parent 아래에 장면과 장소 버튼 줄을 만들어요.</summary>
        public static TownMap Create(UiFactory ui, Transform parent)
        {
            RectTransform root = ui.ColumnNode(parent, "마을", 6);
            UiFactory.Flex(root, 1f, 1f);
            TownMap map = root.gameObject.AddComponent<TownMap>();
            map._set = ui.Characters;
            map._sceneSet = ui.Scenes;
            map.BuildStage(ui, root);
            map.BuildPlaces(ui, root);
            return map;
        }

        /// <summary>거리에서 그 장소 앞에 서는 위치.</summary>
        public static Vector2 Stand(Place place) => new Vector2(s_street[(int)place] / 360f, StreetFeet);

        /// <summary>
        /// 시간과 동작에 따른 움직임: x=위로 뜨는 높이(디자인 단위), y=기울기(도, 보는 쪽 기준), z=세로 배율.
        /// </summary>
        public static Vector3 Motion(string action, float seconds)
        {
            switch (action)
            {
                case "walk":
                    // 걸음마다 둥글게 떴다가 발이 닿을 때 살짝 눌리고, 앞으로 조금 기울어 좌우로 흔들려요.
                    float lift = Mathf.Sin(Mathf.PI * Mathf.Repeat(seconds * StepRate, 1f));
                    float sway = Mathf.Sin(Mathf.PI * seconds * StepRate) * 1.5f;
                    return new Vector3(lift * 3f, sway - 2.5f, 0.97f + lift * 0.04f);
                case "study":
                    return new Vector3(0f, -6f + Mathf.Sin(seconds * 3f) * 4f, 0.94f);
                case "play":
                    return new Vector3(Mathf.Abs(Mathf.Sin(seconds * 6f)) * 16f, 0f, 1f);
                case "sports":
                    return new Vector3(0f, 0f, 1f - Mathf.Abs(Mathf.Sin(seconds * 5f)) * 0.18f);
                case "draw":
                    return new Vector3(0f, Mathf.Sin(seconds * 7f) * 9f, 1f);
                case "rest":
                    return new Vector3(0f, -14f, 0.9f + Mathf.Sin(seconds * 1.5f) * 0.02f);
                case "tired":
                    return new Vector3(0f, 10f + Mathf.Sin(seconds * 1.2f) * 2f, 0.88f);
                default:
                    return new Vector3(0f, 0f, CharacterView.BreathScale(seconds));
            }
        }

        /// <summary>버튼을 연결해요 (실행 중 한 번).</summary>
        public void Wire()
        {
            for (int i = 0; i < _places.Length; i++)
            {
                var place = (Place)i;
                _places[i].onClick.RemoveAllListeners();
                _places[i].onClick.AddListener(() => Tapped?.Invoke(place));
            }
        }

        /// <summary>고교 생활 보기에서는 회사를 미리 볼 수 있어 자물쇠를 풀어요.</summary>
        public void SetTour(bool tour)
        {
            _lock.SetActive(!tour);
            _companyRole.text = tour ? "미리 보기" : s_roles[(int)Place.Company];
        }

        /// <summary>성별·단계·고교 계열에 맞는 모습으로 바꿔요.</summary>
        public void SetLook(string gender, string stage, string track)
        {
            if (gender == _gender && stage == _stage && track == _track)
            {
                return;
            }

            _gender = gender;
            _stage = stage;
            _track = track;
            Show(CurrentScene ?? s_scenes[(int)_place]);
        }

        /// <summary>새 인생을 시작할 때 그 장소 안에 세워요.</summary>
        public void Teleport(Place place)
        {
            _place = place;
            _position = _target = Stand(place);
            _arrivalPending = false;
            _floatLeft = 0f;
            Bubble(string.Empty);
            _action = "idle";
            Show(s_scenes[(int)place]);
        }

        /// <summary>그 장소로 걸어가요. 이미 거기면 다음 Step에서 도착을 알려요.</summary>
        public void WalkTo(Place place)
        {
            bool moving = place != _place || CurrentScene == "street";
            if (!_arrivalPending)
            {
                _walkTime = 0f;
            }

            _place = place;
            _target = Stand(place);
            _arrivalPending = true;
            Show(moving ? "street" : s_scenes[(int)place]);
        }

        /// <summary>서 있을 때의 동작을 바꿔요.</summary>
        public void SetAction(string action)
        {
            _action = action;
            LoadFrames();
        }

        /// <summary>머리 위 말풍선. 빈 글자면 감춰요.</summary>
        public void Bubble(string text)
        {
            SetLabel(_bubble, text);
        }

        /// <summary>머리 위로 떠올랐다 사라지는 글자.</summary>
        public void Float(string text)
        {
            SetLabel(_float, text);
            _floatLeft = FloatSeconds;
        }

        /// <summary>시간을 흘려 걷기·사람들·떠오르는 글자를 움직여요.</summary>
        public void Step(float seconds)
        {
            _time += seconds;
            _floatLeft = Mathf.Max(0f, _floatLeft - seconds);
            _blend = Mathf.Min(1f, _blend + seconds / BlendSeconds);
            _facing = Mathf.MoveTowards(_facing, FacingTarget, seconds * 2f / TurnSeconds);
            if (_arrivalPending)
            {
                _walkTime += seconds;
                _position = Vector2.MoveTowards(_position, _target, WalkPace() * seconds);
                if (_position == _target)
                {
                    _arrivalPending = false;
                    Show(s_scenes[(int)_place]);
                    Arrived?.Invoke();
                }
            }

            Apply();
        }

        // 출발할 때는 천천히 빨라지고 도착할 때는 천천히 멈춰요. 최저 35%라 반드시 도착해요.
        private float WalkPace()
        {
            float start = Mathf.Min(1f, 0.35f + _walkTime / 0.3f);
            float stop = Mathf.Clamp(Vector2.Distance(_position, _target) / 0.06f, 0.35f, 1f);
            return WalkSpeed * Mathf.Min(start, stop);
        }

        private void Update()
        {
            Step(Mathf.Min(Time.unscaledDeltaTime, TownLoop.MaxStep));
        }

        private static void SetLabel(TextMeshProUGUI label, string text)
        {
            label.text = text;
            label.transform.parent.parent.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        private void Show(string scene)
        {
            CurrentScene = scene;
            if (scene != "street")
            {
                _facing = 1f; // 방 안에서는 늘 앞을 봐요 (거리에서만 돌아서는 모습을 보여 줌)
            }

            _scene = _sceneSet != null ? _sceneSet.Find(scene) : null;
            SetPicture(_back, _scene?.back);
            SetPicture(_front, _scene?.front);
            for (int i = 0; i < _people.Length; i++)
            {
                SceneSet.Person person = _scene != null && i < _scene.people.Length ? _scene.people[i] : null;
                SetPicture(_people[i], person != null ? Find(Resolve(person.who)) : null);
            }

            for (int i = 0; i < _plates.Length; i++)
            {
                _plates[i].SetColors(i == (int)_place ? UiTheme.Wealth : UiTheme.Surface,
                    i == (int)_place ? UiTheme.Primary : UiTheme.Line);
            }

            LoadFrames();
        }

        // "peer"는 같은 단계의 다른 성별, "peer2"는 같은 성별 친구예요. 그 밖에는 그림 이름 그대로예요.
        private string Resolve(string who)
        {
            if (who != "peer" && who != "peer2")
            {
                return who;
            }

            bool male = _gender == "male";
            return CharacterKeys.For(male == (who == "peer2") ? "male" : "female", _stage);
        }

        private static void SetPicture(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        private void LoadFrames()
        {
            _frames = new Sprite[0];
            foreach (string name in CharacterKeys.ActionBases(_gender, _stage, _track, Shown))
            {
                Sprite first = Find(name + "_1");
                if (first != null)
                {
                    Sprite second = Find(name + "_2");
                    _frames = second != null ? new[] { first, second } : new[] { first };
                    break;
                }
            }

            Apply();
        }

        private Sprite Find(string key) => _set != null ? _set.Find(key) : null;

        private void Apply()
        {
            bool framed = _frames.Length > 0;
            Sprite still = Find(CharacterKeys.For(_gender, _stage));
            // 걷기 그림은 걸음에 맞춰 바꿔요.
            float frameSeconds = Shown == "walk" ? 1f / StepRate : FrameSeconds;
            SetPicture(_body, framed ? _frames[(int)(_time / frameSeconds) % _frames.Length] : still);
            _placeholder.SetActive(_body.sprite == null);
            bool street = CurrentScene == "street";
            Vector2 spot = street || _scene == null ? _position : _scene.spot;
            PutFeet(_walker, spot, _scene != null ? _scene.height : 0.3f);
            UpdatePose(framed);
            // 그림 칸 안에서 어린 단계일수록 키가 작아요 (아트 가이드 3장). 표시는 머리 바로 위예요.
            float head = _stage == "elementary" ? 0.72f : _stage == "middle" ? 0.82f : _stage == "high" ? 0.88f : 0.97f;
            _me.anchorMin = new Vector2(0f, head);
            _me.anchorMax = new Vector2(1f, head);
            MovePeople();
            float rise = (1f - _floatLeft / FloatSeconds) * 24f;
            var box = (RectTransform)_float.transform.parent.parent;
            box.anchoredPosition = new Vector2(0f, UiFactory.Px(20f + rise));
            box.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(_floatLeft / (FloatSeconds * 0.5f));
        }

        private void MovePeople()
        {
            for (int i = 0; _scene != null && i < _scene.people.Length && i < _people.Length; i++)
            {
                SceneSet.Person person = _scene.people[i];
                bool walks = person.speed != 0f;
                Vector2 spot = person.spot;
                if (walks)
                {
                    spot.x = Mathf.Repeat(spot.x + person.speed * _time + 0.15f, 1.3f) - 0.15f;
                }

                var rect = (RectTransform)_people[i].transform;
                PutFeet(rect, spot, person.height);
                Vector3 motion = Motion(walks ? "walk" : "idle", _time + i * 0.7f);
                rect.anchoredPosition = new Vector2(0f, walks ? UiFactory.Px(motion.x * 0.5f) : 0f);
                rect.localScale = new Vector3(person.speed < 0f ? -1f : 1f, walks ? 1f : motion.z, 1f);
            }
        }

        // 동작 그림이 있으면 자세는 그림이 보여 주고(걷기는 몸이 위아래로 움직이는 것만 더함), 없으면 코드로 움직여요.
        // 동작이 바뀌면 그때 자세에서 새 움직임으로 BlendSeconds 동안 부드럽게 넘어가요 (중간에 또 바뀌어도 튀지 않음).
        private void UpdatePose(bool framed)
        {
            string key = framed && Shown != "walk" ? "idle" : Shown;
            if (key != _motionKey)
            {
                _fromPose = _pose;
                _motionKey = key;
                _blend = 0f;
            }

            float eased = _blend * _blend * (3f - 2f * _blend);
            _pose = Vector3.Lerp(_fromPose, Motion(key, _time), eased);
            Pose((RectTransform)_body.transform.parent, _pose, _facing);
        }

        private static void Pose(RectTransform body, Vector3 motion, float facing)
        {
            body.anchoredPosition = new Vector2(0f, UiFactory.Px(motion.x));
            body.localRotation = Quaternion.Euler(0f, 0f, motion.y * facing);
            body.localScale = new Vector3(facing, motion.z, 1f);
        }

        // 발끝 위치와 키(장면 비율)로 놓아요. 그림은 2:3이에요.
        private static void PutFeet(RectTransform rect, Vector2 feet, float height)
        {
            float half = height / 3f;
            rect.anchorMin = new Vector2(feet.x - half, feet.y);
            rect.anchorMax = new Vector2(feet.x + half, feet.y + height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void BuildStage(UiFactory ui, RectTransform root)
        {
            ClayBox frame = ui.Box(root, "장면", new BoxStyle(UiTheme.Track, UiTheme.Ink, 16, 2, 3));
            UiFactory.Size(frame, -1f, 200f);
            UiFactory.Flex(frame, 1f, 1f);
            frame.Fill.gameObject.AddComponent<RectMask2D>();
            RectTransform content = ui.Node(frame.Fill.transform, "그림");
            content.pivot = new Vector2(0.5f, 0f);
            var fitter = content.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectRatio = 1f;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            _back = Layer(ui, content, "뒤");
            _people = new Image[PeopleSlots];
            for (int i = 0; i < PeopleSlots; i++)
            {
                _people[i] = ui.Picture(content, "사람", null);
                ((RectTransform)_people[i].transform).pivot = new Vector2(0.5f, 0f);
            }

            BuildWalker(ui, content);
            _front = Layer(ui, content, "앞");
            _bubble = Label(ui, content, "말풍선", UiTheme.Ink);
            _float = Label(ui, content, "효과 글자", UiTheme.Good);
        }

        private static Image Layer(UiFactory ui, RectTransform content, string name)
        {
            Image image = ui.Picture(content, name, null);
            UiFactory.Stretch(image.rectTransform, 0f);
            image.preserveAspect = false;
            image.enabled = false;
            return image;
        }

        private void BuildWalker(UiFactory ui, RectTransform content)
        {
            _walker = ui.Node(content, "캐릭터");
            RectTransform body = ui.Node(_walker, "몸");
            UiFactory.Stretch(body, 0f);
            body.pivot = new Vector2(0.5f, 0f);
            RectTransform shape = ui.Box(body, "도형 자리", BoxStyle.Flat(UiTheme.Primary, 18)).Rect;
            UiFactory.Stretch(shape, 8f);
            _placeholder = shape.gameObject;
            _body = ui.Picture(body, "그림", null);
            UiFactory.Stretch(_body.rectTransform, 0f);
            _body.enabled = false;
            Me(ui);
        }

        // 지나가는 사람들 속에서 주인공을 알아보게 머리 위에 "나"를 달아요.
        private void Me(UiFactory ui)
        {
            RectTransform row = ui.RowNode(_walker, "나", 0);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            _me = row;
            row.pivot = new Vector2(0.5f, 0f);
            row.sizeDelta = new Vector2(0f, UiFactory.Px(16f));
            ui.Tag(row, "나", UiTheme.Primary, Color.white);
        }

        // 말풍선과 효과 글자는 장면 위쪽에 두어 배경과 겹쳐도 읽히게 흰 바탕을 깔아요.
        private static TextMeshProUGUI Label(UiFactory ui, RectTransform content, string name, Color color)
        {
            RectTransform row = ui.RowNode(content, name, 0);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            row.anchorMin = new Vector2(0.1f, 0.58f);
            row.anchorMax = new Vector2(0.9f, 0.58f);
            row.pivot = new Vector2(0.5f, 0f);
            row.sizeDelta = new Vector2(0f, UiFactory.Px(24f));
            row.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            ClayBox pill = ui.Box(row, "바탕", BoxStyle.Pill(UiTheme.Surface));
            ui.Row(pill, 0, 4, 10);
            TextMeshProUGUI text = UiFactory.NoWrap(
                ui.Text(pill.Rect, string.Empty, TextStyle.Strong(11, color)));
            row.gameObject.SetActive(false);
            return text;
        }

        // 장소 버튼은 건물 그림, 이름, 하는 일이에요. 지금 장소는 바탕과 테두리로 표시해요.
        private void BuildPlaces(UiFactory ui, RectTransform root)
        {
            string[] names = { "집", "학교", "놀이터", "학원·체육관", "회사" };
            _places = new Button[names.Length];
            _plates = new ClayBox[names.Length];
            RectTransform dock = ui.RowNode(root, "장소", 4);
            for (int i = 0; i < names.Length; i++)
            {
                ClayBox box = ui.Box(dock, "장소 " + names[i], BoxStyle.Outline(UiTheme.Surface, UiTheme.Line, 12));
                UiFactory.EqualWidth(box);
                UiFactory.Size(box, -1f, 68f);
                ui.Column(box, 0, 4, 1).childAlignment = TextAnchor.MiddleCenter;
                Image picture = ui.Picture(box.Rect, "그림", ui.Icon(s_scenes[i]));
                UiFactory.Size(picture, -1f, 30f);
                string label = i == (int)Place.Academy ? "학원" : names[i];
                Centered(ui, box.Rect, label, TextStyle.Strong(11, UiTheme.Ink));
                TextMeshProUGUI role = Centered(ui, box.Rect, s_roles[i], TextStyle.Body(9, UiTheme.SubInk));
                _places[i] = ui.Pressable(box);
                _plates[i] = box;
                if (i == (int)Place.Company)
                {
                    _companyRole = role;
                    _lock = Lock(ui, picture);
                }
            }
        }

        private static TextMeshProUGUI Centered(UiFactory ui, Transform parent, string text, TextStyle style)
        {
            return UiFactory.NoWrap(ui.Text(parent, text, style.Aligned(TextAlignmentOptions.Center)));
        }

        private static GameObject Lock(UiFactory ui, Image building)
        {
            Image mark = ui.Picture(building.transform, "자물쇠", ui.Icon("lock"));
            RectTransform rect = mark.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.75f, 0f);
            rect.sizeDelta = new Vector2(UiFactory.Px(20f), UiFactory.Px(18f));
            return mark.gameObject;
        }
    }
}
