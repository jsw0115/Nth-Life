using System;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 마을이에요 (마을 방치 화면 설계 5·6장). 아래의 장소 버튼을 누르면 알려 주고, 걷는 동안은 사람들이 지나가는
    /// 거리를, 도착하면 그 장소의 안을 보여 줘요. 사람은 부품 캐릭터라 동작마다 팔·다리가 움직여요 (결정 297).
    /// </summary>
    public sealed class TownMap : MonoBehaviour
    {
        private const float WalkSpeed = 0.3f; // 장면 비율/초 (점으로 48점쯤)
        private const float Stride = 20f / PixelScenes.Size; // 걸음 한 바퀴(두 걸음)에 나아가는 거리 (장면 비율)
        // 화면에 꼭 보여 줄 가운데 부분(점). 방·거리가 모두 이 안에 들어와서, 나머지 하늘은 잘려도 돼요.
        private const float CoreWidth = 128f;
        private const float CoreHeight = 112f;
        private const float CoreCenterY = 77f;
        private const float BlendSeconds = 0.3f;
        private const float TurnSpeed = 420f; // 돌아서는 속도 (도/초)
        private const float SceneFadeSeconds = 0.35f; // 거리 ↔ 실내가 바뀔 때 앞 장면이 사라지는 시간
        private const float FloatSeconds = 1.6f;
        private const int PeopleSlots = 5;
        private const float FigureWidth = 32f / PixelScenes.Size; // 사람 그림 칸의 장면 속 비율
        private const float FigureHeight = 44f / PixelScenes.Size;
        private const float WalkDownYaw = 45f; // 길을 따라 오른쪽 아래(앞오른쪽)로 갈 때
        private const float WalkUpYaw = -135f; // 왼쪽 위(뒤왼쪽)로 갈 때

        // Place 순서: 집, 학교, 놀이터, 학원, 회사. 거리 그림(PixelScenes.Street)에서 건물 앞 보도예요.
        private static readonly string[] s_scenes = { "home", "school", "playground", "academy", "company" };
        private static readonly string[] s_roles = { "휴식", "공부", "놀기", "예체능", "잠김" };
        private static readonly string[] s_workTracks = { "developer", "office" };
        private static readonly string[] s_campusTracks = { "engineering", "humanities", "science", "arts" };

        [SerializeField] private CharacterParts _parts;
        [SerializeField] private Button[] _places;
        [SerializeField] private ClayBox[] _plates;
        [SerializeField] private TextMeshProUGUI _companyRole;
        [SerializeField] private GameObject _lock;
        [SerializeField] private Image _back;
        [SerializeField] private RectTransform[] _people;
        [SerializeField] private CharacterRig[] _crowd;
        [SerializeField] private RectTransform _walker;
        [SerializeField] private RectTransform _content;
        [SerializeField] private RectTransform _frameFill;
        [SerializeField] private CharacterRig _rig;
        [SerializeField] private GameObject _placeholder;
        [SerializeField] private Image _fadeBack;
        [SerializeField] private RectTransform _me;
        [SerializeField] private TextMeshProUGUI _bubble;
        [SerializeField] private TextMeshProUGUI _float;
        [SerializeField] private TextMeshProUGUI _clock;
        [SerializeField] private Image _night;

        private PixelScenes.Scene _scene;
        private Appearance _look = new Appearance();
        private Closet _closet;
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
        private float _fadeLeft;
        private float _walkTime;
        private float _walkDistance;
        private string _motionKey = "idle";
        private CharacterPose _fromLimbs = CharacterPose.Still;
        private CharacterPose _limbs = CharacterPose.Still;
        private float _blend = 1f;
        private float _yaw = CharacterPose.StandYaw;
        private int _next = -1;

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

        /// <summary>지금 모습의 성별.</summary>
        public string Gender => _gender;

        /// <summary>지금 모습의 단계.</summary>
        public string Stage => _stage;

        /// <summary>지금 모습의 고교 계열 (없으면 null).</summary>
        public string Track => _track;

        /// <summary>앞 장면이 아직 남아 보이는 정도 (1이면 막 바뀜, 0이면 다 사라짐).</summary>
        public float SceneFade => _fadeLeft / SceneFadeSeconds;

        /// <summary>주인공이 입은 착장 이름. 부품 에셋이 없으면 null이에요.</summary>
        public string OutfitId => _rig != null && _rig.Dressed ? _rig.OutfitId : null;

        private string Shown => _arrivalPending && CurrentScene == "street" ? "walk" : _action;

        // 거리에서 걸을 때는 길을 따라 가는 쪽(오른쪽 아래 45° 또는 왼쪽 위 −135°), 서 있을 때는 보는 사람 쪽이에요.
        private float YawTarget =>
            Shown != "walk" ? CharacterPose.StandYaw : _target.x < _position.x ? WalkUpYaw : WalkDownYaw;

        /// <summary>지금 캐릭터가 보는 방향(도). 0은 보는 사람 쪽, 45는 앞오른쪽, −135는 뒤왼쪽이에요.</summary>
        public float Yaw => _yaw;

        /// <summary>지금 주인공의 자세.</summary>
        public CharacterPose CurrentPose => _limbs;

        /// <summary>주인공의 도트 모습 (없으면 null).</summary>
        public PixelLook Look => _rig != null ? _rig.Look : null;

        /// <summary>주인공이 지금 보여 주는 도트 자세.</summary>
        public PixelPose Shown2D => _rig != null ? _rig.Shown : default;

        /// <summary>parent 아래에 장면과 장소 버튼 줄을 만들어요.</summary>
        public static TownMap Create(UiFactory ui, Transform parent)
        {
            RectTransform root = ui.ColumnNode(parent, "마을", 6);
            UiFactory.Flex(root, 1f, 1f);
            TownMap map = root.gameObject.AddComponent<TownMap>();
            map._parts = ui.Parts;
            map.BuildStage(ui, root);
            map.BuildPlaces(ui, root);
            return map;
        }

        /// <summary>거리에서 그 장소 앞에 서는 위치.</summary>
        public static Vector2 Stand(Place place) => PixelScenes.StreetStand((int)place);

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

        /// <summary>주인공의 생김새와 옷장(입은 옷)을 바꿔요. 옷장이 null이면 늘 기본 착장이에요.</summary>
        public void SetPerson(Appearance look, Closet closet)
        {
            _look = look ?? new Appearance();
            _closet = closet;
            Dress();
        }

        /// <summary>옷장에서 옷을 바꾼 뒤 다시 입혀요.</summary>
        public void Dress()
        {
            _rig.DressFor(_look, _gender, _stage, _track, _closet);
            Apply();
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
            Apply();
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
            _fadeLeft = Mathf.Max(0f, _fadeLeft - seconds);
            _blend = Mathf.Min(1f, _blend + seconds / BlendSeconds);
            _yaw = Mathf.MoveTowards(_yaw, YawTarget, TurnSpeed * seconds);
            if (_arrivalPending)
            {
                _walkTime += seconds;
                Vector2 before = _position;
                _position = Vector2.MoveTowards(_position, _target, WalkPace() * seconds);
                _walkDistance += Vector2.Distance(before, _position);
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
            float stop = Mathf.Clamp(Vector2.Distance(_position, _target) / 0.09f, 0.3f, 1f);
            return WalkSpeed * Mathf.Min(start, stop);
        }

        private void Update()
        {
            FitContent();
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
            PixelScenes.Scene next = PixelScenes.Find(scene);
            if (_back.sprite != null && next != null && next.back != _back.sprite)
            {
                // 앞 장면을 위에 그대로 두고 서서히 지워서 새 장면이 비쳐 나오게 해요 (뚝 바뀌지 않게).
                SetPicture(_fadeBack, _back.sprite);
                _fadeLeft = SceneFadeSeconds;
            }

            _scene = next;
            SetPicture(_back, _scene?.back);
            TintFrame(_scene);
            for (int i = 0; i < _people.Length; i++)
            {
                PixelScenes.Person person = _scene != null && i < _scene.people.Length ? _scene.people[i] : null;
                DressPasserby(i, person != null ? Resolve(person.who) : null, scene);
            }

            PaintPlates();
            _rig.DressFor(_look, _gender, _stage, _track, _closet);
            Apply();
        }

        // 지금 장소는 초록 바탕에 주색 테두리, 예약한 다음 장소는 노란 바탕에 진한 테두리예요 (결정 308).
        private void PaintPlates()
        {
            for (int i = 0; i < _plates.Length; i++)
            {
                bool here = i == (int)_place;
                bool next = i == _next;
                Color fill = here ? UiTheme.Wealth : next ? UiTheme.Money : UiTheme.Surface;
                _plates[i].SetColors(fill, here ? UiTheme.Primary : next ? UiTheme.Ink : UiTheme.Line);
            }
        }

        /// <summary>다음 칸에 갈 예약 장소를 표시해요 (없으면 null).</summary>
        public void SetNext(Place? next)
        {
            _next = next.HasValue ? (int)next.Value : -1;
            PaintPlates();
        }

        /// <summary>하루 시계 글자와 밤 어둡기를 바꿔요. 숨기려면 minutes를 음수로 줘요.</summary>
        public void SetClock(int minutes)
        {
            bool shown = minutes >= 0;
            _clock.transform.parent.parent.gameObject.SetActive(shown);
            _night.gameObject.SetActive(shown);
            if (!shown)
            {
                return;
            }

            _clock.text = GameClock.PhaseName(minutes) + " " + GameClock.Text(minutes);
            _night.color = TimeOfDay.Tint(minutes);
        }

        // 지나가는 사람은 장면과 자리마다 정해진 생김새라 장면을 다시 열어도 같은 사람이에요.
        private void DressPasserby(int index, string key, string scene)
        {
            int cut = key != null ? key.IndexOf('_') : -1;
            Wardrobe wardrobe = _parts != null ? _parts.Wardrobe : null;
            _people[index].gameObject.SetActive(cut > 0 && wardrobe != null);
            if (cut <= 0 || wardrobe == null)
            {
                return;
            }

            string gender = key.Substring(0, cut);
            string stage = key.Substring(cut + 1);
            var random = new SystemRandom(Seed(scene, index));
            Appearance look = Appearance.Roll(wardrobe.Table, gender, random);
            string[] tracks = stage == "worker" ? s_workTracks : stage == "university" ? s_campusTracks : null;
            string track = tracks != null ? tracks[random.Next(tracks.Length)] : null;
            OutfitData outfit = wardrobe.DefaultFor(gender, stage, track);
            _crowd[index].Dress(look, outfit, gender, stage);
        }

        private static int Seed(string scene, int index)
        {
            int seed = 17 + index * 7919;
            foreach (char c in scene)
            {
                seed = seed * 31 + c;
            }

            return seed;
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

        // 그림 밖 빈자리는 그림 바탕색으로 채워서 그림이 화면 가득 이어져 보이게 해요.
        private void TintFrame(PixelScenes.Scene scene)
        {
            Image fill = _frameFill != null ? _frameFill.GetComponent<Image>() : null;
            if (fill != null && scene != null && scene.back != null)
            {
                fill.color = scene.back.texture.GetPixel(1, PixelScenes.Size - 2);
            }
        }

        private static void SetPicture(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        private void Apply()
        {
            _placeholder.SetActive(!_rig.Dressed);
            bool street = CurrentScene == "street";
            Vector2 spot = street || _scene == null ? _position : _scene.spot;
            PutFeet(_walker, spot);
            UpdatePose();
            // 표시는 머리(머리카락) 바로 위예요. 단계마다 머리 높이가 달라요.
            float head = _rig.Look != null ? PixelFigure.TopFraction(_rig.Look) : 0.9f;
            _me.anchorMin = new Vector2(0f, head);
            _me.anchorMax = new Vector2(1f, head);
            MovePeople();
            SortDepth();
            FadeOldScene();
            float rise = (1f - _floatLeft / FloatSeconds) * 24f;
            var box = (RectTransform)_float.transform.parent.parent;
            box.anchoredPosition = new Vector2(0f, UiFactory.Px(20f + rise));
            box.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(_floatLeft / (FloatSeconds * 0.5f));
        }

        // 화면에서 더 아래(가까운) 사람이 앞에 보이게 겹치는 순서를 정해요. 배경 그림은 늘 맨 뒤예요.
        private void SortDepth()
        {
            var order = new System.Collections.Generic.List<RectTransform>(_people);
            order.Add(_walker);
            order.Sort((a, b) => b.anchorMin.y.CompareTo(a.anchorMin.y));
            for (int i = 0; i < order.Count; i++)
            {
                order[i].SetSiblingIndex(1 + i);
            }
        }

        private void FadeOldScene()
        {
            float t = SceneFade;
            var color = new Color(1f, 1f, 1f, t * t * (3f - 2f * t));
            _fadeBack.color = color;
            _fadeBack.gameObject.SetActive(t > 0f && _fadeBack.sprite != null);
        }

        private void MovePeople()
        {
            for (int i = 0; _scene != null && i < _scene.people.Length && i < _people.Length; i++)
            {
                PixelScenes.Person person = _scene.people[i];
                bool walks = person.speed != 0f;
                Vector2 spot = person.spot;
                if (walks)
                {
                    spot.x = Mathf.Repeat(spot.x + person.speed * _time + 0.15f, 1.3f) - 0.15f;
                    spot.y = PixelScenes.RoadY(spot.x) + person.spot.y;
                }

                PutFeet(_people[i], spot);
                float walked = Mathf.Abs(person.speed) * _time / Stride / CharacterPose.WalkCycles;
                CharacterPose pose = CharacterPose.For(walks ? "walk" : "idle", (walks ? walked : _time) + i * 0.7f);
                pose.Yaw = walks ? (person.speed < 0f ? WalkUpYaw : WalkDownYaw) : (i % 2 == 0 ? 18f : -18f);
                _crowd[i].Pose(pose);
            }
        }

        // 자세를 정해요. 동작이 바뀌면 그때 자세에서 새 자세로 BlendSeconds 동안 부드럽게
        // 넘어가고(중간에 또 바뀌어도 튀지 않음), 보는 방향은 따로 천천히 돌아요. 도트 그림은 이 자세에서 칸을 골라요.
        private void UpdatePose()
        {
            string key = Shown;
            if (key != _motionKey)
            {
                _fromLimbs = _limbs;
                _motionKey = key;
                _blend = 0f;
            }

            float eased = _blend * _blend * (3f - 2f * _blend);
            _limbs = CharacterPose.Lerp(_fromLimbs, CharacterPose.For(key, PoseTime(key)), eased);
            _limbs.Yaw = _yaw;
            _rig.Pose(_limbs);
        }

        // 걸을 때는 간 거리만큼 발이 바뀌어서 발이 미끄러지지 않고, 멈추면 걸음도 멈춰요.
        private float PoseTime(string key)
        {
            return key == "walk" ? _walkDistance / Stride / CharacterPose.WalkCycles : _time;
        }

        // 발끝 위치(장면 비율)로 놓아요. 사람 그림 칸은 장면 점으로 32×44라서 어느 자리에서나 같은 크기예요.
        private static void PutFeet(RectTransform rect, Vector2 feet)
        {
            // 점 한 칸 단위로 붙여서 움직일 때 도트가 일그러지지 않아요.
            feet = new Vector2(Mathf.Round(feet.x * PixelScenes.Size), Mathf.Round(feet.y * PixelScenes.Size));
            feet /= PixelScenes.Size;
            rect.anchorMin = new Vector2(feet.x - FigureWidth / 2f, feet.y);
            rect.anchorMax = new Vector2(feet.x + FigureWidth / 2f, feet.y + FigureHeight);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void BuildStage(UiFactory ui, RectTransform root)
        {
            ClayBox frame = ui.Box(root, "장면", new BoxStyle(UiTheme.Track, UiTheme.Ink, 16, 2, 3));
            UiFactory.Size(frame, -1f, 200f);
            UiFactory.Flex(frame, 1f, 1f);
            frame.Fill.gameObject.AddComponent<RectMask2D>();
            _frameFill = frame.Fill.rectTransform;
            RectTransform content = ui.Node(frame.Fill.transform, "그림");
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 0.5f);
            _content = content;
            _back = Layer(ui, content, "뒤");
            _people = new RectTransform[PeopleSlots];
            _crowd = new CharacterRig[PeopleSlots];
            for (int i = 0; i < PeopleSlots; i++)
            {
                _people[i] = ui.Node(content, "사람");
                _people[i].pivot = new Vector2(0.5f, 0f);
                _crowd[i] = CharacterRig.Create(_parts, _people[i]);
            }

            BuildWalker(ui, content);
            _fadeBack = Layer(ui, content, "앞 장면");
            _bubble = Label(ui, content, "말풍선", UiTheme.Ink);
            _float = Label(ui, content, "효과 글자", UiTheme.Good);
            BuildClock(ui, frame.Fill.rectTransform);
            FitContent();
        }

        // 장면 왼쪽 위에 시계를, 그 아래 전체에 밤 그림자를 깔아요. 그림자는 눌림을 막지 않아요.
        private void BuildClock(UiFactory ui, RectTransform fill)
        {
            _night = ui.Picture(fill, "밤", null);
            UiFactory.Stretch(_night.rectTransform, 0f);
            _night.color = Color.clear;
            RectTransform row = ui.RowNode(fill, "시계", 0);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(0f, 1f);
            row.anchoredPosition = new Vector2(UiFactory.Px(8f), -UiFactory.Px(8f));
            row.sizeDelta = new Vector2(UiFactory.Px(108f), UiFactory.Px(26f));
            ClayBox pill = ui.Box(row, "바탕", BoxStyle.Pill(UiTheme.Surface));
            ui.Row(pill, 0, 3, 10).childAlignment = TextAnchor.MiddleCenter;
            _clock = UiFactory.NoWrap(ui.Text(pill.Rect, "낮 07:00", TextStyle.Strong(12, UiTheme.Ink)));
        }

        // 장면 그림은 점 하나가 화면 픽셀 정수 칸이 되는 크기로만 키워요 (그래야 도트가 고르게 또렷해요).
        private void FitContent()
        {
            Rect box = _frameFill.rect;
            Canvas canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            float fit = Mathf.Min(box.width / CoreWidth, box.height / CoreHeight) * scale;
            int k = Mathf.Max(1, Mathf.FloorToInt(fit + 0.01f));
            _content.sizeDelta = Vector2.one * (PixelScenes.Size * k / scale);
            _content.anchoredPosition = new Vector2(0f, (CoreCenterY - PixelScenes.Size / 2f) * -k / scale);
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
            _rig = CharacterRig.Create(_parts, body);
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
