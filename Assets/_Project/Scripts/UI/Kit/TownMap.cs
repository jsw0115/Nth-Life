using System;
using System.Collections.Generic;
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
    public sealed partial class TownMap : MonoBehaviour
    {
        private const float RoleMinFontSize = 6f; // 버튼의 "유료"·값 범위 글자가 줄어드는 가장 작은 크기 (초안)
        private const float WalkSpeed = 0.3f; // 장면 비율/초 (점으로 48점쯤)
        private const float Stride = 20f / PixelScenes.Size; // 걸음 한 바퀴(두 걸음)에 나아가는 거리 (장면 비율)
        // 화면에 꼭 보여 줄 가운데 부분(점). 방·거리가 모두 이 안에 들어와서, 나머지 하늘은 잘려도 돼요.
        private const float CoreWidth = 128f;
        private const float CoreHeight = 112f;
        private const float CoreCenterY = 77f;
        private const float BlendSeconds = 0.3f;
        private const float TurnSpeed = 420f; // 돌아서는 속도 (도/초)
        private const float SceneFadeSeconds = 0.35f; // 거리 ↔ 실내가 바뀔 때 앞 장면이 사라지는 시간
        public const float FloatSeconds = 1.6f; // 떠오르는 글자가 보이는 시간 (돈 칩의 월급 글자도 같아요)
        private const float LabelMinFontSize = 8f; // 말풍선·효과 글자가 줄어드는 가장 작은 크기 (초안)
        private const float FloatLine = 24f; // 떠오르는 글자 한 줄 높이 (Label의 줄 높이와 같아요)
        private const int PeopleSlots = 5;
        private const float FigureWidth = 32f / PixelScenes.Size; // 사람 그림 칸의 장면 속 비율
        private const float FigureHeight = 44f / PixelScenes.Size;
        private const float WalkDownYaw = 45f; // 길을 따라 오른쪽 아래(앞오른쪽)로 갈 때
        private const float WalkUpYaw = -135f; // 왼쪽 위(뒤왼쪽)로 갈 때
        private const float TapAboveHead = 18f; // 말풍선 아래 끝이 머리보다 위인 높이 (시안 단위, "나" 표시 위)
        private const float TapMargin = 3f; // 말풍선과 장면 틀 사이 여백 (시안 단위)
        private const float DateBand = 34f; // 장면 위쪽 날짜 줄이 차지하는 높이 (여백 8 + 줄 26, 시안 단위)
        // 거리에서 가장 높이 서는 집 앞의 머리 끝과 가장 낮게 서는 놀이동산 앞의 발끝 아래 (장면 점, 위가 0, 게시판 28)
        private const float StreetHead = 19f;
        private const float StreetFeet = 118f;
        private const float NameTag = 16f; // 머리 위 "나" 표시 높이 (시안 단위)

        // Place 순서: 집 쉬기, 집 공부, 학교, 학원, 밖 놀기, 놀러가기 (결정 310). 이름은 UiText.TownName이에요.
        // 일하는 곳(Place.Work)은 맨 뒤라 버튼이 없어요 (취업 구현 계획 R5). 건물 앞 보도는 거리 그림에 있어요.
        private static readonly int s_placeCount = Places.ButtonCount;
        private static readonly string[] s_workTracks = { "developer", "office" };
        private static readonly string[] s_campusTracks = { "engineering", "humanities", "science", "arts" };

        [SerializeField] private CharacterParts _parts;
        [SerializeField] private Button[] _places;
        [SerializeField] private ClayBox[] _plates;
        [SerializeField] private TextMeshProUGUI[] _roles;
        [SerializeField] private TextMeshProUGUI[] _names;
        [SerializeField] private Image[] _pictures;
        [SerializeField] private TextMeshProUGUI _hint;
        [SerializeField] private ClayBox _hintBox;
        [SerializeField] private Image _back;
        [SerializeField] private RectTransform[] _people;
        [SerializeField] private CharacterRig[] _crowd;
        [SerializeField] private RectTransform _walker;
        [SerializeField] private RectTransform _content;
        [SerializeField] private RectTransform _frameFill;
        [SerializeField] private CharacterRig _rig;
        [SerializeField] private GameObject _placeholder;
        [SerializeField] private Image _fadeBack;
        [SerializeField] private Image _cover;
        [SerializeField] private RectTransform _me;
        [SerializeField] private TextMeshProUGUI _bubble;
        [SerializeField] private TextMeshProUGUI _float;
        [SerializeField] private TextMeshProUGUI _clock;
        [SerializeField] private TapBubble _tap;

        private PixelScenes.Scene _scene;
        private Season _season = Season.Spring;
        private bool _onBreak; // 방학이에요 (게시판 31)
        private SkyPhase _phase = SkyPhase.Day; // 지금 시각의 시간대. 창밖 하늘 그림을 고르는 데 써요
        private Color _frameColor = Color.clear; // 그림 밖 빈자리의 덮기 전 색 (그림 바탕색)
        private Image _frameImage; // 그림 밖 빈자리를 칠하는 틀 바탕 (프레임마다 칠해서 한 번만 찾아요)
        private Appearance _look = new Appearance();
        private Closet _closet;
        private Place _place = Place.Home;
        private Place _here = Place.Home; // 아래 버튼에 "지금 장소"로 칠하는 칸의 장소. 밤에 자러 집에 가도 그대로예요
        private bool _sleeping; // 밤이라 자요. 집에 있으면 누운 자세와 "쿨쿨"이에요 (결정 388)
        private string _said = string.Empty; // Bubble로 받은 말풍선 글자
        private Vector2 _target = Stand(Place.Home);
        private Vector2 _position = Stand(Place.Home);
        private bool _arrivalPending;
        private string _gender;
        private string _stage;
        private string _townStage; // 버튼 이름·"유료" 표시의 단계 (SetStage). _stage는 모습의 단계예요.
        private Func<Place, (int Min, int Max)?> _price; // 유료 버튼에 적을 값 범위 (게시판 20)
        private int _targetSlot = -1; // 버튼을 누르면 적용되는 칸의 한 해 안 번호 (SetTargetSlot). 모르면 -1
        private string _track;
        private string _action = "idle";
        private bool _studyRoom; // 학원 자리에서 마지막으로 한 것이 책상 공부인지
        private string _away; // 지금 장소 대신 보여 주는 장면
        private string _uniform; // 그동안 입는 옷 id (병역 군복). 있으면 장소를 누를 수 없어요.
        private IReadOnlyList<PixelScenes.Person> _companions;
        private Vector2? _mySeat;
        // 앉는 책상 앞면들. 저장된 씬에도 생기게 처음 필요할 때 만들어요.
        private readonly List<Image> _desks = new List<Image>();
        private Image _papers;
        private float _papersDepth;
        private readonly List<(float y, RectTransform rect)> _order = new List<(float, RectTransform)>(); // SortDepth용
        private float _time;
        private float _floatLeft;
        private const int MaxQueuedFloats = 4; // 초안 (게시판 61)
        private readonly Queue<string> _floats = new Queue<string>();
        private float _fadeLeft;
        private float _walkTime;
        private float _walkDistance;
        private string _motionKey = "idle";
        private CharacterPose _fromLimbs = CharacterPose.Still;
        private CharacterPose _limbs = CharacterPose.Still;
        private float _blend = 1f;
        private float _yaw = CharacterPose.StandYaw;
        private int _next = -1;
        private bool _tour;
        private bool _dim;
        private const float DimAlpha = 0.3f; // 멈춘 장면에 더 까는 검정 (초안, 게시판 17)
        private string _venue = "amusement";
        private HomeStage _home = HomeStage.Parents;
        private bool _boxes; // 막 이사해서 짐 상자가 있는 집인지 (집을 나서면 없어져요, 저장하지 않아요)
        private bool[] _can = { true, true, true, true, true, true };
        private bool[] _closed = new bool[6];
        private bool[] _vacation = new bool[6];
        private string _hobbyNote; // 직장 [취미] 버튼 설명 ("워라밸 3점"). 직장이 아니면 null

        /// <summary>장소를 눌렀을 때.</summary>
        public event Action<Place> Tapped;

        /// <summary>걸어서 도착했을 때 (한 번).</summary>
        public event Action Arrived;

        /// <summary>수업 중 말풍선 버튼을 눌렀을 때.</summary>
        public event Action BubbleTapped;

        /// <summary>말풍선 버튼 오브젝트 이름 (테스트·씬 확인용).</summary>
        public const string TapBubbleName = "말풍선 버튼";

        /// <summary>시간대 덮개 오브젝트 이름 (테스트·씬 확인용).</summary>
        public const string CoverName = "시간대 덮개";

        /// <summary>걷는 중이거나 도착을 아직 알리지 않았어요.</summary>
        public bool Walking => _arrivalPending;

        /// <summary>지금 보여 주는 동작.</summary>
        public string CurrentAction => _action;

        /// <summary>지금 보이는 장면 이름 (street, school, company 등). 집은 모두 home으로 시작해요.</summary>
        public string CurrentScene { get; private set; }

        /// <summary>지금 장소의 그림이에요. 그리로 걷는 중이어도 거리가 아니라 그 장소예요 (게시판 42).</summary>
        public Sprite PlacePicture => Picture(SceneFor(At(_here)))?.back;

        /// <summary>거리에서의 캐릭터 비율 위치. 도착하면 그 장소의 위치예요.</summary>
        public Vector2 Position => _position;

        /// <summary>지금 모습의 성별.</summary>
        public string Gender => _gender;

        /// <summary>지금 모습의 단계.</summary>
        public string Stage => _stage;

        /// <summary>지금 모습의 고교 계열 (없으면 null).</summary>
        public string Track => _track;

        /// <summary>지금 시간대 (SetClock).</summary>
        public SkyPhase Sky => _phase;

        /// <summary>장면 위에 덮은 시간대 색 (알파 0이면 덮지 않음).</summary>
        public Color CoverColor => _cover != null ? _cover.color : Color.clear;

        /// <summary>앞 장면이 아직 남아 보이는 정도 (1이면 막 바뀜, 0이면 다 사라짐).</summary>
        public float SceneFade => _fadeLeft / SceneFadeSeconds;

        /// <summary>주인공이 입은 착장 이름. 부품 에셋이 없으면 null이에요.</summary>
        public string OutfitId => _rig != null && _rig.Dressed ? _rig.OutfitId : null;

        /// <summary>지금 그려지는 동작 (걸으면 walk, 집에서 자면 rest, 아니면 <see cref="CurrentAction"/>).</summary>
        public string ShownAction => Shown;

        /// <summary>걸어가는(걸어간) 곳. 밤에는 칸의 장소가 아니라 집이에요.</summary>
        public Place Destination => _place;

        /// <summary>집에서 자고 있는지: 밤이고(SetSleeping), 집에 닿아 서 있어요.</summary>
        public bool Sleeping => _sleeping && !_arrivalPending && _place == Place.Home;

        /// <summary>머리 위 말풍선 글자. 감춰져 있으면 빈 글자예요.</summary>
        public string BubbleText => _bubble.transform.parent.parent.gameObject.activeSelf ? _bubble.text : string.Empty;

        /// <summary>떠오르는 글자 (사라졌으면 빈 글자).</summary>
        public string FloatText => _floatLeft > 0f ? _float.text : string.Empty;

        /// <summary>아래 버튼 위 안내 글자.</summary>
        public string HintText => _hint.text;

        /// <summary>아래 버튼에 "지금 장소"로 칠한 곳.</summary>
        public Place Here => _here;

        private string Shown => _arrivalPending && CurrentScene == "street" ? "walk" : Sleeping ? "rest" : _action;

        // 거리에서 걸을 때는 길을 따라 가는 쪽(오른쪽 아래 45° 또는 왼쪽 위 −135°), 서 있을 때는 보는 사람 쪽이에요.
        private float YawTarget =>
            Shown != "walk" ? (CharacterPose.Sitting(Shown) ? -CharacterPose.StandYaw : CharacterPose.StandYaw)
                : _target.x < _position.x ? WalkUpYaw : WalkDownYaw;

        /// <summary>지금 캐릭터가 보는 방향(도). 0은 보는 사람 쪽, 45는 앞오른쪽, −135는 뒤왼쪽이에요.</summary>
        public float Yaw => _yaw;

        /// <summary>지금 주인공의 자세.</summary>
        public CharacterPose CurrentPose => _limbs;

        /// <summary>주인공의 도트 모습 (없으면 null).</summary>
        public PixelLook Look => _rig != null ? _rig.Look : null;

        /// <summary>주인공이 지금 보여 주는 도트 자세.</summary>
        public PixelPose Shown2D => _rig != null ? _rig.Shown : default;

        /// <summary>장면이 보이는 틀이에요. 장면 위에 얹는 버튼 줄이 여기에 붙어요 (게시판 1).</summary>
        public RectTransform Frame => _frameFill;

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

        /// <summary>일하는 곳(Place.Work)에 들어가면 보이는 장면이에요. 직업마다 달라요 (게시판 13).</summary>
        public string WorkScene { get; set; } = "company";

        /// <summary>거리에서 그 장소 앞에 서는 위치.</summary>
        public static Vector2 Stand(Place place) => PixelScenes.StreetStand(Places.StopOf(place));

        // 그 장소에 들어가면 보이는 장면. 놀러가기는 뽑힌 곳(놀이공원·오락실·영화관·카페)이에요.
        private string SceneFor(Place place)
        {
            if (_away != null)
            {
                return _away;
            }

            if (place == Place.School && _townStage == "dropout")
            {
                return "library"; // 자퇴한 판의 학교 자리는 도서관이에요 (구현계획_고교자퇴 R2)
            }

            string scene = place == Place.Outing ? _venue
                : place == Place.Work ? WorkScene : Places.SceneOf(place, null);
            if (scene == "academy" && _studyRoom) // 앉아서 하는 공부는 체육관이 아니라 교실·도서관이에요 (게시판 3)
            {
                return _townStage == "university" ? "library" : "academy_class";
            }

            return scene == "home" ? PixelScenes.HomeName(_home, _boxes) : scene;
        }

        // 누른 버튼의 장소에서 실제로 서는 곳이에요 (게시판 8). 취준·직장의 학교 버튼은 회사이고, 직장의 [부업]은 집 책상이에요.
        // 부업은 버튼과 저장에서는 학원 자리 그대로예요.
        private Place At(Place place) => place == Place.Academy && _townStage == "work"
            ? Place.HomeStudy : Places.InStage(place, _townStage);

        // 취업 준비와 직장의 거리에는 학교 자리에 회사 건물이 있어요 (게시판 8).
        private string Street => _townStage == "work" || _townStage == "jobprep" ? "street_work" : "street";

        private PixelScenes.Scene Picture(string scene) =>
            PixelScenes.Find(scene == "street" ? Street : scene, _phase, _season);

        /// <summary>버튼을 연결해요 (실행 중 한 번).</summary>
        public void Wire()
        {
            PaintIcons();
            for (int i = 0; i < _places.Length; i++)
            {
                var place = (Place)i;
                _places[i].onClick.RemoveAllListeners();
                _places[i].onClick.AddListener(() => Tapped?.Invoke(place));
            }

            _tap.Wire(() => BubbleTapped?.Invoke());
        }

        // 건물 그림은 코드로 그린 것이라 씬에 저장되지 않아서 실행할 때 끼워요.
        private void PaintIcons()
        {
            for (int i = 0; i < _pictures.Length; i++)
            {
                _pictures[i].sprite = PixelScenes.StopIcon(Places.StopOf(At((Place)i)), Street);
            }
        }

        /// <summary>고교 생활 보기에서는 돈과 상관없이 어디든 갈 수 있고, 다음 항목 안내도 없어요.</summary>
        public void SetTour(bool tour)
        {
            _tour = tour;
            if (tour)
            {
                SetHint(string.Empty, false);
            }

            PaintPlates();
        }

        /// <summary>
        /// 놀러가기에서 지금 가는 곳(amusement, arcade, cinema, cafe). 이미 그곳 안이면 장면이 바뀌고,
        /// 거리에서 걸어오는 중이면 도착할 때 그 장면이 열려요. 대신 보여 주는 장면(SetAway)이 있으면 되돌릴 때 열려요.
        /// </summary>
        public void SetVenue(string venue)
        {
            _venue = venue;
            if (_away == null && _place == Place.Outing && CurrentScene != "street" && CurrentScene != venue)
            {
                Show(venue);
            }
        }

        /// <summary>가게 주인에게 늘 닫히는 더 일하기·부업·워라밸 버튼을 감춰요. 남은 버튼이 폭을 나눠 써요.</summary>
        public void SetShopOwner(bool owner)
        {
            foreach (Place place in new[] { Place.School, Place.Academy, Place.Playground })
            {
                _places[ButtonOf(place)].gameObject.SetActive(!owner);
            }
        }

        /// <summary>
        /// 지금 돈으로 할 수 있는 장소를 알려요. can이 null이면 모두 할 수 있어요.
        /// 할 수 없는 곳은 흐리게, 설명은 "돈 부족"으로 바뀌어요. closed로 알린 쉬는 곳은 이유에 따라 방학의 학교면
        /// "방학", stageClosed로 알린 이 단계에 할 일이 없는 곳(취준 놀이터)이면 "쉬어요"예요 (UiText.ClosedRole).
        /// </summary>
        public void SetAffordable(Predicate<Place> can, Predicate<Place> closed = null,
            Predicate<Place> stageClosed = null)
        {
            for (int i = 0; i < _can.Length; i++)
            {
                _can[i] = can == null || can((Place)i);
                _closed[i] = closed != null && closed((Place)i);
                _vacation[i] = _closed[i] && (stageClosed == null || !stageClosed((Place)i));
            }

            PaintPlates();
        }

        /// <summary>
        /// 마을 버튼을 그 판정(돈, 쉬는 곳)으로 칠해요. work가 있으면(직장) [취미]는 연 취미가 없어도 워라밸 카드를 여는
        /// 버튼이라 닫혀 보이지 않고, 설명 칸이 "워라밸 N점"이에요 (구현계획_직장말풍선 E4).
        /// </summary>
        public void SetAffordable(TownLoop loop, WorkSession work)
        {
            SetTargetSlot(loop.TargetSlotInYear); // "유료"·"무료"를 누르면 적용되는 칸 기준으로 (결정 405)
            _price = loop.PriceAt;
            if (work == null)
            {
                _hobbyNote = null;
                SetAffordable(loop.CanDo, loop.IsClosed, loop.ClosedForStage);
                return;
            }

            _hobbyNote = UiText.LifePointsNote(work.LifePoints);
            SetAffordable(p => p == Place.Playground || loop.CanDo(p), p => p != Place.Playground && loop.IsClosed(p),
                p => p != Place.Playground && loop.ClosedForStage(p));
        }

        /// <summary>
        /// 아래 버튼 위의 안내 글자예요. 비우면 감춰요. choosing이면 "골라 주세요"(노랑), 아니면 예약됨(초록)이에요.
        /// </summary>
        /// <remarks>danger면 빨간 띠에 흰 글자예요 (시간이 멈춤, 게시판 17).</remarks>
        public void SetHint(string text, bool choosing, bool danger = false)
        {
            bool shown = !string.IsNullOrEmpty(text) && !_tour;
            if (_hintBox.gameObject.activeSelf != shown)
            {
                _hintBox.gameObject.SetActive(shown);
            }

            if (!shown)
            {
                return;
            }

            // 색과 글자가 같으면 TMP·Image는 다시 그리지 않아요.
            _hint.text = text;
            _hint.color = danger ? Color.white : UiTheme.Ink;
            _hintBox.SetColors(danger ? UiTheme.Danger : choosing ? UiTheme.Money : UiTheme.Wealth, UiTheme.Ink);
        }

        /// <summary>시간이 멈춘 동안 장면을 살짝 어둡게 해요 (게시판 17). 다음 <see cref="SetClock"/>부터예요.</summary>
        public void SetDim(bool dim) => _dim = dim;
        /// <summary>대학 단계면 학교 버튼이 "대학", 학원 버튼이 "도서관"으로 나와요 (결정 325).</summary>
        public void SetCampus(bool campus) => SetStage(campus ? "university" : "high");

        /// <summary>
        /// 단계("high", "university", "jobprep", "work")에 맞는 버튼 이름으로 바꿔요. 취준은 학교 버튼이 "회사"예요 (R5).
        /// 직장은 [부업]·[공부]에 "유료"를 붙이지 않아요 (Places.Paid).
        /// </summary>
        public void SetStage(string stage)
        {
            for (int i = 0; _names != null && i < _names.Length; i++)
            {
                _names[i].text = UiText.TownName((Place)i, stage);
            }

            if (stage != _townStage && _plates != null)
            {
                _townStage = stage;
                PaintPlates();
                PaintIcons();
                ShowSky();
            }
        }

        /// <summary>
        /// 사는 집을 바꿔요 (게시판 56). 이사했으면 짐 상자가 있는 집이 한 번 보이고, 집을 나서거나 순간 이동하면 없어져요.
        /// </summary>
        public void SetHome(HomeStage home)
        {
            if (home == _home)
            {
                return;
            }

            _home = home;
            _boxes = true;
            if (PixelScenes.IsHome(CurrentScene))
            {
                Show(SceneFor(Place.Home));
            }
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
            Show(CurrentScene ?? SceneFor(_place));
        }

        /// <summary>주인공의 생김새와 옷장(입은 옷)을 바꿔요. 옷장이 null이면 늘 기본 착장이에요.</summary>
        public void SetPerson(Appearance look, Closet closet)
        {
            _look = look ?? new Appearance();
            _closet = closet;
            Dress();
        }

        /// <summary>다른 화면의 캐릭터를 지금 주인공 모습으로 입혀요 (게시판 16).</summary>
        public void DressLikeMe(CharacterRig rig) => rig.DressFor(_look, _gender, _stage, _track, _closet, Weather);

        /// <summary>옷장에서 옷을 바꾼 뒤 다시 입혀요.</summary>
        public void Dress()
        {
            OutfitData uniform = Uniform;
            if (uniform != null)
            {
                _rig.Dress(_look, uniform, _gender, _stage);
            }
            else
            {
                _rig.DressFor(_look, _gender, _stage, _track, _closet, Weather, _onBreak);
            }

            Apply();
        }

        /// <summary>계절을 바꿔요. 바깥 잔디 색과 사람들의 기본 옷이 바뀌어요 (게시판 31).</summary>
        public void SetSeason(Season season, bool onBreak = false)
        {
            if (season == _season && onBreak == _onBreak)
            {
                return;
            }

            (_season, _onBreak) = (season, onBreak);
            ShowSky();
            DressPeople(CurrentScene);
            Dress();
        }

        // 옷이 따르는 계절이에요. 겨울 외투는 바깥에서만 입고 실내에서는 봄·가을 옷이에요.
        private OutfitData Uniform => _uniform == null ? null : _parts?.Wardrobe?.Find(_uniform);

        private Season Weather
        {
            get
            {
                bool outdoor = CurrentScene == "street" || CurrentScene == "playground" || CurrentScene == "amusement";
                return _season == Season.Winter && !outdoor ? Season.Autumn : _season;
            }
        }

        /// <summary>새 인생을 시작할 때 그 장소 안에 세워요.</summary>
        public void Teleport(Place place)
        {
            _here = place;
            _place = At(place);
            _boxes = false;
            _sleeping = false;
            _phase = SkyPhase.Day; // 앞 인생의 시간대(밤 하늘)를 남기지 않아요. 시계는 다음 SetClock이 다시 맞춰요
            _position = _target = Stand(_place);
            _arrivalPending = false;
            _floatLeft = 0f;
            _floats.Clear();
            StepRemark(RemarkSeconds);
            SetPapers(null, default);
            _dim = false;
            Bubble(string.Empty);
            _action = "idle";
            Show(SceneFor(_place));
        }

        /// <summary>그 장소로 걸어가요. 이미 거기면 다음 Step에서 도착을 알려요.</summary>
        public void WalkTo(Place place)
        {
            _here = place;
            Walk(At(place));
        }

        /// <summary>
        /// 밤에 자러 집으로 걸어가요 (결정 388). 아래 버튼의 지금 장소 표시는 칸의 장소 그대로예요(밤에도 칸은 그대로).
        /// </summary>
        public void WalkHome()
        {
            Walk(Place.Home);
        }

        /// <summary>
        /// 밤에 빠른 배속(2x·4x)이면 걷지 않고 집에 바로 있어요 (결정 404). 지금 장소 표시는 칸의 장소 그대로예요.
        /// 도착(<see cref="Arrived"/>)은 알리지 않아요.
        /// </summary>
        public void JumpHome()
        {
            Jump(Place.Home);
        }

        /// <summary>아침에 빠른 배속이면 그 장소에 바로 있어요 (결정 404). 도착은 알리지 않아요.</summary>
        public void JumpTo(Place place)
        {
            _here = place;
            Jump(At(place));
        }

        private void Jump(Place place)
        {
            _place = place;
            _position = _target = Stand(place);
            _arrivalPending = false;
            ShowSaid();
            Show(SceneFor(place));
        }

        /// <summary>
        /// 밤이면 true예요. 집에 닿아 있으면 누운 자세(rest)에 말풍선 "쿨쿨"이고, 걷는 중이면 닿은 뒤에 그래요.
        /// </summary>
        public void SetSleeping(bool asleep)
        {
            _sleeping = asleep;
            ShowSaid();
            Apply();
        }

        private void Walk(Place place)
        {
            bool moving = Places.StopOf(place) != Places.StopOf(_place) || CurrentScene == "street";
            if (!_arrivalPending)
            {
                _walkTime = 0f;
            }

            _place = place;
            _target = Stand(place);
            _arrivalPending = true;
            ShowSaid();
            Show(moving ? "street" : SceneFor(place));
        }

        /// <summary>서 있을 때의 동작을 바꿔요.</summary>
        public void SetAction(string action)
        {
            _action = action;
            FollowStudyRoom();
            Apply();
        }

        // 학원 자리에서는 하는 일에 따라 체육관과 교실(대학은 도서관)을 바꿔요. 쉬거나 지치면 있던 방에 있어요.
        private void FollowStudyRoom()
        {
            if (_action != "write" && _action != "type" && _action != "sports" && _action != "draw")
            {
                return;
            }

            _studyRoom = CharacterPose.Sitting(_action);
            bool academy = CurrentScene == "academy" || CurrentScene == "academy_class"
                || (CurrentScene == "library" && _townStage != "dropout"); // 자퇴한 판의 도서관은 학교 자리예요
            if (academy && SceneFor(Place.Academy) != CurrentScene)
            {
                Show(SceneFor(Place.Academy));
            }
        }

        // 지금 장소 대신 그 장면을 보여 주고(휴학·병역 한 해), uniform이 있으면 그 옷을 입혀요 (게시판 4·71). 옷장에서 입은 옷은
        // 그대로라 null로 되돌리면 다시 입어요. 걷고 있으면 도착할 때 바뀌어요.
        public void SetAway(string scene, string uniform = null)
        {
            if (scene == _away && uniform == _uniform)
            {
                return;
            }

            _away = scene;
            _uniform = uniform;
            if (CurrentScene != null && CurrentScene != "street")
            {
                Show(SceneFor(_place));
                return;
            }

            Dress();
            PaintPlates();
        }

        // 대신 보여 주는 장면(SetAway)에서 붙박이 대신 세울 사람들과 내 자리예요 (게시판 3-2-1). null이면 붙박이예요.
        public void SetCompanions(IReadOnlyList<PixelScenes.Person> people, Vector2? seat = null)
        {
            _companions = people;
            _mySeat = seat;
            if (CurrentScene != null && CurrentScene == _away)
            {
                DressPeople(CurrentScene);
                Apply();
            }
        }

        private IReadOnlyList<PixelScenes.Person> Crowd => _standing;

        private Vector2? Seat => _mySeat.HasValue && CurrentScene == _away ? _mySeat : _scene?.seat;

        /// <summary>머리 위 말풍선. 빈 글자면 감춰요.</summary>
        public void Bubble(string text)
        {
            _said = text ?? string.Empty;
            ShowSaid();
        }

        // 자는 동안 할 말이 없으면 "쿨쿨"이에요.
        private void ShowSaid()
        {
            SetLabel(_bubble, Sleeping && _said.Length == 0 ? UiText.Snore : _said);
        }

        /// <summary>
        /// 머리 위로 떠올랐다 사라지는 글자. 앞 글자가 떠 있으면 줄을 서요 (게시판 61). 줄이 길면 오래된 것부터 버려요.
        /// </summary>
        public void Float(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return; // 빈 글자가 줄에 서면 다음 글자만 늦어져요
            }

            if (_floatLeft <= 0f)
            {
                ShowFloat(text);
            }
            else if (text != _float.text && !_floats.Contains(text))
            {
                _floats.Enqueue(text);
                if (_floats.Count > MaxQueuedFloats)
                {
                    _floats.Dequeue();
                }
            }
        }

        private void ShowFloat(string text)
        {
            GrowDown(_float);
            SetLabel(_float, text);
            _float.transform.parent.parent.SetAsLastSibling(); // 말풍선에 가리지 않게 맨 앞이에요
            _floatLeft = FloatSeconds;
        }

        /// <summary>상사의 한마디가 떠 있는 시간(초)이에요 (초안, 게시판 3-2-4).</summary>
        public const float RemarkSeconds = 3f;

        private RectTransform _remarkBox; // 씬에 저장하지 않고 처음 쓸 때 만들어요
        private RawImage _remarkFace;
        private TextMeshProUGUI _remarkText;
        private float _remarkLeft;

        /// <summary>일을 끝낸 뒤 상사의 얼굴(대표면 null)과 한마디를 장면 아래에 잠깐 띄워요 (게시판 3-2-4).</summary>
        public void Say(UiFactory ui, Texture2D face, string text)
        {
            if (_remarkBox == null)
            {
                BuildRemark(ui);
            }

            _remarkFace.texture = face;
            _remarkFace.transform.parent.gameObject.SetActive(face != null);
            _remarkText.text = text;
            _remarkBox.gameObject.SetActive(true);
            _remarkLeft = RemarkSeconds;
        }

        private void BuildRemark(UiFactory ui)
        {
            ClayBox box = ui.Box(_frameFill, "상사 말", BoxStyle.Pill(UiTheme.Surface));
            _remarkBox = box.Rect;
            _remarkBox.anchorMin = Vector2.zero;
            _remarkBox.anchorMax = new Vector2(1f, 0f);
            _remarkBox.pivot = new Vector2(0.5f, 0f);
            _remarkBox.offsetMin = new Vector2(UiFactory.Px(8f), UiFactory.Px(6f));
            _remarkBox.offsetMax = new Vector2(-UiFactory.Px(8f), UiFactory.Px(46f));
            ui.Row(box, 6, 3, 8).childAlignment = TextAnchor.MiddleLeft;
            RectTransform slot = ui.Node(box.Rect, "상사 얼굴");
            UiFactory.Size(slot, 36f, 34f);
            _remarkFace = ui.Node(slot, "상사 얼굴 그림").gameObject.AddComponent<RawImage>();
            UiFactory.Stretch(_remarkFace.rectTransform, 0f);
            _remarkFace.uvRect = new Rect(0.1f, 0.36f, 0.8f, 0.59f); // 얼굴 쪽만 (결정 657)
            _remarkFace.raycastTarget = false;
            _remarkText = ui.Text(box.Rect, string.Empty, TextStyle.Strong(12, UiTheme.Ink));
            UiFactory.ShrinkToFit(_remarkText, LabelMinFontSize);
            UiFactory.Flex(_remarkText, 1f, 0f);
        }

        private void StepRemark(float seconds)
        {
            _remarkLeft = Mathf.Max(0f, _remarkLeft - seconds);
            if (_remarkLeft <= 0f && _remarkBox != null)
            {
                _remarkBox.gameObject.SetActive(false);
            }
        }

        /// <summary>시간을 흘려 걷기·사람들·떠오르는 글자를 움직여요.</summary>
        public void Step(float seconds)
        {
            _time += seconds;
            StepRemark(seconds);
            _floatLeft = Mathf.Max(0f, _floatLeft - seconds);
            if (_floatLeft <= 0f && _floats.Count > 0)
            {
                ShowFloat(_floats.Dequeue());
            }

            _fadeLeft = Mathf.Max(0f, _fadeLeft - seconds);
            _blend = Mathf.Min(1f, _blend + seconds / BlendSeconds);
            _yaw = Mathf.MoveTowards(_yaw, YawTarget, TurnSpeed * seconds);
            _tap.Step(seconds);
            if (_arrivalPending)
            {
                StepWalk(seconds);
            }

            Apply();
        }

        private void StepWalk(float seconds)
        {
            _walkTime += seconds;
            Vector2 before = _position;
            _position = Vector2.MoveTowards(_position, _target, WalkPace() * seconds);
            _walkDistance += Vector2.Distance(before, _position);
            if (_position == _target)
            {
                _arrivalPending = false;
                Arrived?.Invoke(); // 받는 쪽이 놀러가기의 가는 곳을 정할 수 있게 장면은 그 뒤에 열어요.
                ShowSaid();
                Show(SceneFor(_place));
            }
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
            UiFactory.ShrinkToFit(label, LabelMinFontSize); // 큰 글자도 말풍선 폭에 들어가요 (결정 650)
            // 칸 높이도 글자 크기를 따라가요. 안 그러면 [크게] 글자가 높이에 맞춰 다시 줄어요 (결정 650).
            var row = (RectTransform)label.transform.parent.parent;
            float height = UiFactory.Px(FloatLine) * label.fontSizeMax / UiFactory.Px(11f);
            row.sizeDelta = new Vector2(row.sizeDelta.x, height);
            label.text = text;
            row.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        private void Show(string scene)
        {
            // 휴학·근무로 대신 보여 주는 장면에 다녀와도 이삿짐은 남아요.
            _boxes &= scene == _away || PixelScenes.IsHome(scene) || !PixelScenes.IsHome(CurrentScene);
            CurrentScene = scene;
            ShowPicture(Picture(scene));
            DressPeople(scene);
            PaintPlates();
            Dress();
        }

        private void DressPeople(string scene)
        {
            IReadOnlyList<PixelScenes.Person> crowd = _standing = Compose(scene);
            for (int i = 0; i < _people.Length; i++)
            {
                PixelScenes.Person person = crowd != null && i < crowd.Count ? crowd[i] : null;
                DressPasserby(i, person != null ? Resolve(person.who) : null, scene, person?.name);
                if (person?.look != null)
                {
                    _crowd[i].Wear(person.look);
                }
            }
        }

        // 장면 그림을 바꿔요. 앞 장면을 위에 그대로 두고 서서히 지워서 새 장면이 비쳐 나오게 해요 (뚝 바뀌지 않게).
        private void ShowPicture(PixelScenes.Scene next)
        {
            if (_back.sprite != null && next != null && next.back != _back.sprite)
            {
                SetPicture(_fadeBack, _back.sprite);
                _fadeLeft = SceneFadeSeconds;
            }

            _scene = next;
            SetPicture(_back, _scene?.back);
            TintFrame(_scene);
            float before = _content.anchoredPosition.y;
            FitContent(); // 거리는 그림을 내려서 보여 줘요. 사라지는 앞 장면은 보이던 자리에 그대로 둬요
            _fadeBack.rectTransform.anchoredPosition = new Vector2(0f, before - _content.anchoredPosition.y);
        }

        /// <summary>
        /// 시계(분)에 맞춰 장면을 물들여요 (결정 309·389). 덮개 색은 부를 때마다 바꾸고, 시간대가 바뀌면 창밖 하늘
        /// 그림으로 바로 바꿔요. 덮개는 그림 칸 안에만 있어 날짜 줄·버튼은 어두워지지 않아요. 덮개가 없는 옛 씬이면
        /// 창밖 하늘만 바꿔요.
        /// </summary>
        public void SetClock(int minutes)
        {
            Color tint = _dim ? Darken(TimeOfDay.Tint(minutes)) : TimeOfDay.Tint(minutes);
            if (_cover != null)
            {
                _cover.color = tint;
                _cover.enabled = tint.a > 0f;
            }

            SkyPhase phase = TimeOfDay.PhaseOf(minutes);
            if (phase != _phase)
            {
                _phase = phase;
                ShowSky();
            }

            PaintFrame();
        }

        // 지금 장면을 지금 시간대의 창밖 하늘 그림으로 바꿔요. 앞 장면 층은 사람·캐릭터 위라 그 층으로 페이드하면
        // 캐릭터가 깜빡여서, 페이드 없이 그림만 바꿔요(덮개 색이 부드럽게 이어 줌). 창밖 하늘이 없는 장면은 그대로예요.
        private void ShowSky()
        {
            PixelScenes.Scene next = Picture(CurrentScene);
            if (next != null)
            {
                _scene = next;
                SetPicture(_back, next.back);
                TintFrame(next);
            }
        }

        // 지금 장소는 초록 바탕에 주색 테두리, 예약한 다음 장소는 노란 바탕에 진한 테두리예요 (결정 308).
        // 돈이 모자라 못 가는 곳은 흐리게 하고 설명을 "돈 부족"으로 바꿔요 (결정 310).
        private void PaintPlates()
        {
            for (int i = 0; i < _plates.Length; i++)
            {
                bool here = i == ButtonOf(_here);
                bool next = i == _next;
                bool serving = _uniform != null; // 복무 중에는 누를 수 없어요 (게시판 71)
                bool blocked = !_tour && (serving || !_can[i]);
                _places[i].interactable = !serving;
                Color fill = blocked ? UiTheme.Disabled : here ? UiTheme.Wealth : next ? UiTheme.Money : UiTheme.Surface;
                Color line = blocked ? UiTheme.DisabledLine : here ? UiTheme.Primary : next ? UiTheme.Ink : UiTheme.Line;
                _plates[i].SetColors(fill, line);
                bool paid = Places.Paid((Place)i, _townStage, _targetSlot);
                UiFactory.ShrinkToFit(_roles[i], RoleMinFontSize); // 값 범위가 길면 줄여요 (게시판 20)
                _roles[i].text = blocked ? Blocked(i) : Role(i, paid);
                _roles[i].color = blocked ? UiTheme.DangerInk : paid ? UiTheme.Primary : UiTheme.Good;
            }
        }

        // 직장의 [취미]는 "워라밸 N점", 그 밖에는 "유료"·"무료"예요.
        private string Role(int i, bool paid)
        {
            if (i == (int)Place.Playground && _hobbyNote != null && !_tour)
            {
                return _hobbyNote;
            }

            return paid ? Price(i) : "무료";
        }

        // 값 범위를 알면 적어요. 둘러보기나 판정 없이 칠한 버튼은 "유료"예요 (게시판 20).
        private string Price(int i)
        {
            (int Min, int Max)? range = _tour ? null : _price?.Invoke((Place)i);
            return range.HasValue ? UiText.PriceRange(range.Value.Min, range.Value.Max) : "유료";
        }

        private string Blocked(int i) =>
            _uniform != null ? "복무 중" : _closed[i] ? UiText.ClosedRole(_vacation[i]) : "돈 부족";

        // 일하는 곳(Place.Work)은 버튼이 없고 학교 버튼 자리에 있어요 (취업 구현 계획 R5).
        private static int ButtonOf(Place place) => place == Place.Work ? (int)Place.School : (int)place;

        /// <summary>
        /// 버튼을 누르면 적용되는 칸(한 해 안 번호, TownLoop.TargetSlotInYear)을 알려요. "유료"·"무료"를 그 칸 기준으로
        /// 칠해요: 대학 겨울 칸의 캠퍼스는 계절학기라 "유료"예요 (Places.Paid, 결정 405). 모르면 -1이에요.
        /// </summary>
        public void SetTargetSlot(int slotInYear)
        {
            bool changed = slotInYear != _targetSlot;
            _targetSlot = slotInYear;
            if (changed && _plates != null)
            {
                PaintPlates();
            }
        }

        /// <summary>그 장소 버튼의 설명 글자 ("유료"·"무료"·"방학"·"돈 부족" 등).</summary>
        public string PlateRole(Place place) => _roles[ButtonOf(place)].text;

        /// <summary>다음 칸에 갈 예약 장소를 표시해요 (없으면 null).</summary>
        public void SetNext(Place? next)
        {
            _next = next.HasValue ? ButtonOf(next.Value) : -1;
            PaintPlates();
        }

        /// <summary>장면 왼쪽 위 날짜 줄 ("3월 12일 · 1학기 · 저녁", 결정 396). 비우면 감춰요 (하루 흐름 ★1).</summary>
        public void SetDate(string text)
        {
            bool shown = !string.IsNullOrEmpty(text);
            GameObject pill = _clock.transform.parent.parent.gameObject;
            if (pill.activeSelf != shown)
            {
                pill.SetActive(shown);
            }

            if (shown && _clock.text != text)
            {
                _clock.text = text;
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)pill.transform);
            }
        }

        /// <summary>지금 날짜 줄 글자.</summary>
        public string DateText => _clock.text;

        /// <summary>날짜 줄이 보이는지.</summary>
        public bool DateShown => _clock.transform.parent.parent.gameObject.activeSelf;

        /// <summary>
        /// 수업 중 말풍선을 머리 위에 보여요 (하루 흐름 ★3). label은 이름표 띠 글자("언어!"), remaining은 남은
        /// 수명(초, 1초 이하이면 깜빡여요)이에요. 비우면 감춰요(누른 뒤 사라지는 중이면 끝까지). 누르면
        /// <see cref="BubbleTapped"/>.
        /// </summary>
        public void SetTapBubble(string label, float remaining = float.MaxValue, Sprite picture = null)
        {
            _tap.Show(label, remaining, picture);
        }

        /// <summary>말풍선이 보이는지 (누른 뒤 사라지는 중도 보여요).</summary>
        public bool TapBubbleShown => _tap.Shown;

        /// <summary>말풍선 이름표 글자.</summary>
        public string TapBubbleLabel => _tap.Label;

        // 지나가는 사람은 장면과 자리마다 정해진 생김새라 장면을 다시 열어도 같은 사람이에요.
        private void DressPasserby(int index, string key, string scene, string name)
        {
            int cut = key != null ? key.IndexOf('_') : -1;
            Wardrobe wardrobe = _parts != null ? _parts.Wardrobe : null;
            bool shown = cut > 0 && wardrobe != null;
            _people[index].gameObject.SetActive(shown);
            if (shown)
            {
                DressPasserby(index, key.Substring(0, cut), key.Substring(cut + 1), scene, name);
                return;
            }

            _crowd[index].Dress(null, null, null, null);
        }

        private void DressPasserby(int index, string gender, string stage, string scene, string name)
        {
            Wardrobe wardrobe = _parts.Wardrobe;
            bool home = PixelScenes.IsHome(scene);
            // 집 사람은 이삿짐이 있는 그림에서도 같은 가족이에요 (게시판 56).
            // 이름이 있는 사람(팀원)은 자리가 바뀌어도 같은 얼굴이에요.
            var random = new SystemRandom(name != null ? Seed(name, 0) : Seed(home ? "home" : scene, index));
            Appearance look = Appearance.Roll(wardrobe.Table, gender, random);
            look.Skin = home ? _look.Skin : look.Skin;
            string[] tracks = stage == "worker" ? s_workTracks : stage == "university" ? s_campusTracks : null;
            string track = tracks != null ? tracks[random.Next(tracks.Length)] : null;
            OutfitData outfit = Uniform
                ?? Wardrobe.InSeason(wardrobe.DefaultFor(gender, stage, track, _onBreak), Weather);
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
                return _stage == "senior" ? who.Replace("_parent", "_senior") : who; // 내가 노년이면 부모님도 노년이에요
            }

            bool male = _gender == "male";
            return CharacterKeys.For(male == (who == "peer2") ? "male" : "female", _stage);
        }

        // 그림 밖 빈자리는 그림 바탕색으로 채워서 그림이 화면 가득 이어져 보이게 해요.
        private void TintFrame(PixelScenes.Scene scene)
        {
            if (scene != null && scene.back != null)
            {
                _frameColor = scene.back.texture.GetPixel(1, PixelScenes.Size - 2);
                PaintFrame();
            }
        }

        // 그림 밖 빈자리에도 덮개 색을 같은 만큼 섞어서 그림과 틀이 따로 놀지 않게 해요 (달력 개편 1-4).
        private void PaintFrame()
        {
            if (_frameImage == null && _frameFill != null)
            {
                _frameImage = _frameFill.GetComponent<Image>();
            }

            if (_frameImage == null || _frameColor.a <= 0f)
            {
                return;
            }

            _frameImage.color = Covered(_frameColor, _cover != null ? _cover.color : Color.clear);
        }

        /// <summary>
        /// 덮개 색을 알파만큼 덮은 색이에요. 화면이 섞는 것과 같게 선형 색으로 섞어요 (감마 색으로 섞으면 그림 안과 밖의
        /// 색이 달라 밤에 세로 띠가 보여요, 게시판 27).
        /// </summary>
        public static Color Covered(Color under, Color cover)
        {
            Color mixed = Color.Lerp(under.linear, cover.linear, cover.a).gamma;
            mixed.a = under.a;
            return mixed;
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
            bool seated = CharacterPose.Sitting(Shown) && Seat != null;
            Vector2 spot = street || _scene == null ? _position : seated ? Seat.Value : _scene.spot;
            PutFeet(_walker, Lying ? LyingSpot() : spot);
            UpdatePose();
            // 표시는 머리(머리카락) 바로 위예요. 단계마다 머리 높이가 달라요.
            float head = _rig.Look != null ? PixelFigure.TopFraction(_rig.Look) : 0.9f;
            _me.anchorMin = new Vector2(0f, head);
            _me.anchorMax = new Vector2(1f, head);
            AnimateMark();
            MovePeople();
            SortDepth();
            PlaceTapBubble();
            PlaceSpeech();
            FadeOldScene();
            float rise = (1f - _floatLeft / FloatSeconds) * 24f;
            var box = (RectTransform)_float.transform.parent.parent;
            box.anchoredPosition = new Vector2(0f, UiFactory.Px(20f + FloatLine + rise)); // 윗변 (GrowDown)
            box.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(_floatLeft / (FloatSeconds * 0.5f));
        }

        // 화면에서 더 아래(가까운) 사람이 앞에 보이게 겹치는 순서를 정해요. 배경 그림은 늘 맨 뒤예요.
        private void SortDepth()
        {
            List<(float y, RectTransform rect)> order = _order;
            order.Clear();
            foreach (RectTransform person in _people)
            {
                order.Add((person.anchorMin.y, person));
            }

            order.Add((_walker.anchorMin.y, _walker));
            AddDesks(order);
            AddPapers(order);
            AddThings(order);
            order.Sort((a, b) => b.y.CompareTo(a.y));
            for (int i = 0; i < order.Count; i++)
            {
                order[i].rect.SetSiblingIndex(1 + i);
            }
        }

        /// <summary>내 책상 위의 서류 그림이에요 (null이면 숨겨요). seat는 내 자리예요 (게시판 3-2-2).</summary>
        public void SetPapers(Sprite sprite, Vector2 seat)
        {
            if (sprite == null)
            {
                if (_papers != null)
                {
                    _papers.gameObject.SetActive(false);
                }

                return;
            }

            if (_papers == null)
            {
                _papers = NewDesk(); // 씬에 없어서 처음 쓸 때 만들어요
                _papers.name = "서류";
            }

            SetPicture(_papers, sprite);
            _papers.gameObject.SetActive(true);
            _papersDepth = seat.y - 0.6f / PixelScenes.Size; // 내 책상 바로 앞
        }

        private void AddPapers(List<(float y, RectTransform rect)> order)
        {
            if (_papers != null && _papers.gameObject.activeSelf)
            {
                order.Add((_papersDepth, _papers.rectTransform));
            }
        }

        // 책상 앞면은 앉은 사람 바로 앞, 더 가까운 사람 뒤예요 (게시판 3).
        private void AddDesks(List<(float y, RectTransform rect)> order)
        {
            int count = _scene?.desks?.Length ?? 0;
            while (_desks.Count < count)
            {
                _desks.Add(NewDesk());
            }

            for (int i = 0; i < _desks.Count; i++)
            {
                _desks[i].gameObject.SetActive(i < count);
                if (i < count)
                {
                    PixelScenes.Desk desk = _scene.desks[i];
                    SetPicture(_desks[i], desk.front);
                    order.Add((desk.seat.y - 0.5f / PixelScenes.Size, _desks[i].rectTransform));
                }
            }
        }

        private Image NewDesk()
        {
            var node = new GameObject("책상", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)node.transform;
            rect.SetParent(_walker.parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = node.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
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
            IReadOnlyList<PixelScenes.Person> crowd = Crowd;
            for (int i = 0; crowd != null && i < crowd.Count && i < _people.Length; i++)
            {
                MovePerson(i, crowd[i]);
            }
        }

        private void MovePerson(int i, PixelScenes.Person person)
        {
            bool walks = person.speed != 0f;
            Vector2 spot = person.spot;
            if (walks)
            {
                spot.x = Mathf.Repeat(spot.x + person.speed * _time + 0.15f, 1.3f) - 0.15f;
                spot.y = PixelScenes.RoadY(spot.x) + person.spot.y;
            }

            _people[i].gameObject.SetActive(_crowd[i].Dressed && !Sleeping); // 자는 동안 손님은 없어요 (게시판 28)
            PutFeet(_people[i], spot);
            float walked = Mathf.Abs(person.speed) * _time / Stride / CharacterPose.WalkCycles;
            string action = walks ? "walk" : person.action ?? "idle";
            CharacterPose pose = CharacterPose.For(action, (walks ? walked : _time) + i * 0.7f);
            float turned = CharacterPose.Sitting(action) || i % 2 != 0 ? -18f : 18f;
            pose.Yaw = walks ? (person.speed < 0f ? WalkUpYaw : WalkDownYaw) : turned;
            _crowd[i].Pose(pose);
        }

        // 자세를 정해요. 동작이 바뀌면 그때 자세에서 새 자세로 BlendSeconds 동안 부드럽게
        // 넘어가고(중간에 또 바뀌어도 튀지 않음), 보는 방향은 따로 천천히 돌아요. 도트 그림은 이 자세에서 칸을 골라요.
        private void UpdatePose()
        {
            string key = Variant(Shown);
            if (key != _motionKey)
            {
                _fromLimbs = _limbs;
                _motionKey = key;
                _blend = 0f;
            }

            float eased = _blend * _blend * (3f - 2f * _blend);
            _limbs = CharacterPose.Lerp(_fromLimbs, CharacterPose.For(key, PoseTime(key)), eased);
            _limbs.Yaw = _yaw;
            _limbs.Mood = Mood;
            _limbs.Lying = Lying ? PixelScenes.HeadSide(CurrentScene) : 0;
            _rig.Pose(_limbs);
        }

        // 필기하는 틈틈이 학교에서는 손을 들고, 어디서든 가끔 졸아요 (게시판 3). 보이는 자세만 바뀌어요.
        private string Variant(string shown)
        {
            if (shown != "write")
            {
                return shown;
            }

            float at = _time % 16f;
            if (at >= 13f)
            {
                return "doze";
            }

            return CurrentScene == "school" && at >= 9f && at < 11f ? "raise" : shown;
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
            UiFactory.Size(frame, -1f, 172f);
            UiFactory.Flex(frame, 1f, 1f);
            frame.Fill.gameObject.AddComponent<RectMask2D>();
            _frameFill = frame.Fill.rectTransform;
            RectTransform content = ui.Node(frame.Fill.transform, "그림");
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 0.5f);
            _content = content;
            _back = Layer(ui, content, "뒤");
            BuildPeople(ui, content);
            BuildWalker(ui, content);
            _fadeBack = Layer(ui, content, "앞 장면");
            _cover = Cover(ui, content);
            _bubble = Label(ui, content, "말풍선", UiTheme.Ink);
            _float = Label(ui, content, "효과 글자", UiTheme.Good);
            _tap = TapBubble.Create(ui, content);
            BuildClock(ui, frame.Fill.rectTransform);
            FitContent();
        }

        // 지나가는 사람 자리 (장면마다 옷을 입혀요).
        private void BuildPeople(UiFactory ui, RectTransform content)
        {
            _people = new RectTransform[PeopleSlots];
            _crowd = new CharacterRig[PeopleSlots];
            for (int i = 0; i < PeopleSlots; i++)
            {
                _people[i] = ui.Node(content, "사람");
                _people[i].pivot = new Vector2(0.5f, 0f);
                _crowd[i] = CharacterRig.Create(_parts, _people[i]);
            }
        }

        // 장면 왼쪽 위에 날짜 줄("3월 1일 · 1학기")을 둬요 (하루 흐름 ★1, 옛 하루 시계 자리).
        private void BuildClock(UiFactory ui, RectTransform fill)
        {
            RectTransform row = ui.RowNode(fill, "날짜", 0);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(0f, 1f);
            row.anchoredPosition = new Vector2(UiFactory.Px(8f), -UiFactory.Px(8f));
            row.sizeDelta = new Vector2(UiFactory.Px(150f), UiFactory.Px(26f));
            // 기간 이름("워킹홀리데이 중")까지 들어가게 너비는 글자에 맞춰요.
            row.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            ClayBox pill = ui.Box(row, "바탕", BoxStyle.Pill(UiTheme.Surface));
            ui.Row(pill, 0, 3, 10).childAlignment = TextAnchor.MiddleCenter;
            _clock = UiFactory.NoWrap(ui.Text(pill.Rect, "3월 1일 · 1학기", TextStyle.Strong(12, UiTheme.Ink)));
            LayoutRebuilder.ForceRebuildLayoutImmediate(row);
        }

        // 말풍선은 캐릭터 머리 위 "나" 표시 바로 위에 따라다니고, 장면 틀(보이는 곳) 밖으로 나가지 않아요.
        private void PlaceTapBubble()
        {
            if (!_tap.Shown)
            {
                return;
            }

            Rect seen = VisibleArea();
            var rect = (RectTransform)_tap.transform;
            Vector2 size = rect.sizeDelta;
            float margin = UiFactory.Px(TapMargin);
            Vector2 head = HeadTop();
            float x = TapBubble.KeepInside(head.x, size.x / 2f + margin, seen.xMin, seen.xMax);
            float top = seen.yMax - (DateShown ? UiFactory.Px(DateBand) : 0f); // 왼쪽 위 날짜 줄과 겹치지 않게
            float y = Mathf.Max(seen.yMin, Mathf.Min(head.y, top - size.y - margin));
            rect.anchoredPosition = new Vector2(x, y);
        }

        // "너무 힘들어..." 같은 말은 내 머리 위에 떠요 (게시판 54). 능력치 말풍선이 떠 있으면 그 위예요. 씬에 저장된
        // 자리는 장면 가운데라서 보일 때 옮겨요. 보이는 곳 밖으로는 나가지 않아요.
        private void PlaceSpeech()
        {
            var row = (RectTransform)_bubble.transform.parent.parent;
            if (!row.gameObject.activeSelf)
            {
                return;
            }

            row.anchorMin = row.anchorMax = new Vector2(0.5f, 0.5f);
            row.sizeDelta = new Vector2(_bubble.preferredWidth + UiFactory.Px(24f), row.sizeDelta.y);
            Rect seen = VisibleArea();
            float margin = UiFactory.Px(TapMargin);
            Vector2 head = HeadTop();
            float x = TapBubble.KeepInside(head.x, row.sizeDelta.x / 2f + margin, seen.xMin, seen.xMax);
            float y = _tap.Shown ? head.y + ((RectTransform)_tap.transform).sizeDelta.y : head.y;
            float top = seen.yMax - (DateShown ? UiFactory.Px(DateBand) : 0f) - row.sizeDelta.y - margin;
            row.anchoredPosition = new Vector2(x, Mathf.Max(seen.yMin, Mathf.Min(y, top)));
        }

        private static Color Darken(Color tint)
        {
            float alpha = DimAlpha + tint.a * (1f - DimAlpha);
            float keep = tint.a * (1f - DimAlpha) / alpha;
            return new Color(tint.r * keep, tint.g * keep, tint.b * keep, alpha);
        }

        // "나" 표시 위쪽 (그림 칸 가운데를 0으로 한 위치).
        private Vector2 HeadTop()
        {
            Vector2 area = _content.rect.size;
            float x = (_walker.anchorMin.x + _walker.anchorMax.x) / 2f - 0.5f;
            float head = Mathf.Lerp(_walker.anchorMin.y, _walker.anchorMax.y, _me.anchorMin.y) - 0.5f;
            return new Vector2(x * area.x, head * area.y + UiFactory.Px(TapAboveHead));
        }

        // 장면 틀 안에 실제로 보이는 곳 (그림 칸 좌표). 그림은 틀보다 커서 바깥은 잘려요.
        private Rect VisibleArea()
        {
            var corners = new Vector3[4];
            _frameFill.GetWorldCorners(corners);
            Vector3 low = _content.InverseTransformPoint(corners[0]);
            Vector3 high = _content.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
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
            float center = CurrentScene == "street" ? StreetCenter(box.height, k / scale) : CoreCenterY;
            _content.anchoredPosition = new Vector2(0f, (center - PixelScenes.Size / 2f) * k / scale);
        }

        // 거리에서는 위쪽 날짜 줄이 머리와 "나" 표시를 가리지 않게 그림을 내려요. 발이 틀 아래로 나가지 않는 만큼만이에요.
        // height는 틀 높이, dot은 장면 점 하나의 크기예요 (게시판 28).
        private static float StreetCenter(float height, float dot)
        {
            float half = height / dot / 2f;
            float top = StreetHead - UiFactory.Px(DateBand + NameTag) / dot;
            return Mathf.Min(CoreCenterY, Mathf.Max(top, StreetFeet - half * 2f) + half);
        }

        // 칸 끝 글자는 두 줄(윗줄 효과, 아랫줄 개발자 소식, 결정 410)까지 높이가 늘어요. 윗변을 한 줄일 때와 같은 자리에 두고
        // 아래로 늘어서, 다 떠올라도 장면 틀 위로 나가지 않아요. 한 줄이면 높이가 그대로(FloatLine)예요.
        // 긴 효과 줄(큰 돈)이 들어가게 이 줄만 말풍선(0.1~0.9)보다 넓게 잡아요 (결정 519).
        // 씬에 저장된 글자 줄에도 처음 띄울 때 한 번 붙여서 씬을 다시 만들지 않아도 돼요.
        private static void GrowDown(TextMeshProUGUI label)
        {
            var row = (RectTransform)label.transform.parent.parent;
            if (row.GetComponent<ContentSizeFitter>() != null)
            {
                return;
            }

            row.pivot = new Vector2(0.5f, 1f);
            row.anchorMin = new Vector2(0.05f, row.anchorMin.y);
            row.anchorMax = new Vector2(0.95f, row.anchorMax.y);
            row.gameObject.AddComponent<LayoutElement>().minHeight = UiFactory.Px(FloatLine);
            row.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private static Image Layer(UiFactory ui, RectTransform content, string name)
        {
            Image image = ui.Picture(content, name, null);
            UiFactory.Stretch(image.rectTransform, 0f);
            image.preserveAspect = false;
            image.enabled = false;
            return image;
        }

        // 시간대 덮개: 그림 칸 전체를 덮는 흰 그림(스프라이트 없음)에 시간대 색을 줘요. 누름은 막지 않아요.
        private static Image Cover(UiFactory ui, RectTransform content)
        {
            Image cover = ui.Picture(content, CoverName, null);
            UiFactory.Stretch(cover.rectTransform, 0f);
            cover.preserveAspect = false;
            cover.raycastTarget = false;
            cover.color = Color.clear;
            cover.enabled = false;
            return cover;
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

        // 장소 버튼은 건물 그림, 이름, 돈이 드는지예요. 지금 장소는 바탕과 테두리로 표시해요.
        private void BuildPlaces(UiFactory ui, RectTransform root)
        {
            _hintBox = BuildHint(ui, root);
            _places = new Button[s_placeCount];
            _plates = new ClayBox[s_placeCount];
            _roles = new TextMeshProUGUI[s_placeCount];
            _names = new TextMeshProUGUI[s_placeCount];
            _pictures = new Image[s_placeCount];
            RectTransform dock = ui.RowNode(root, "장소", 3);
            for (int i = 0; i < s_placeCount; i++)
            {
                string name = UiText.TownName((Place)i, false);
                ClayBox box = ui.Box(dock, "장소 " + name, BoxStyle.Outline(UiTheme.Surface, UiTheme.Line, 12));
                UiFactory.EqualWidth(box);
                UiFactory.Size(box, -1f, 76f);
                ui.Column(box, 0, 4, 1).childAlignment = TextAnchor.MiddleCenter;
                Image picture = ui.Picture(box.Rect, "그림", PixelScenes.StopIcon(Places.StopOf((Place)i)));
                UiFactory.Size(picture, -1f, 34f);
                _pictures[i] = picture;
                _names[i] = Centered(ui, box.Rect, name, TextStyle.Strong(11, UiTheme.Ink));
                _roles[i] = Centered(ui, box.Rect, "무료", TextStyle.Strong(9, UiTheme.Good));
                _places[i] = ui.Pressable(box);
                _plates[i] = box;
            }

            PaintPlates();
        }

        // 아래 버튼 바로 위에 "다음 항목을 골라 주세요" 같은 안내가 뜨는 줄이에요.
        private ClayBox BuildHint(UiFactory ui, RectTransform root)
        {
            RectTransform row = ui.RowNode(root, "안내", 0);
            UiFactory.Size(row, -1f, 26f);
            ClayBox pill = ui.Box(row, "바탕", BoxStyle.Outline(UiTheme.Money, UiTheme.Ink, 14));
            UiFactory.Flex(pill, 1f, 0f);
            ui.Row(pill, 0, 3, 10).childAlignment = TextAnchor.MiddleCenter;
            _hint = UiFactory.NoWrap(ui.Text(pill.Rect, string.Empty, TextStyle.Strong(12, UiTheme.Ink)));
            pill.gameObject.SetActive(false);
            return pill;
        }

        private static TextMeshProUGUI Centered(UiFactory ui, Transform parent, string text, TextStyle style)
        {
            return UiFactory.NoWrap(ui.Text(parent, text, style.Aligned(TextAlignmentOptions.Center)));
        }
    }
}
