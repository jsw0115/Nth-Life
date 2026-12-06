using System;
using System.Collections.Generic;
using System.IO;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI.Editor
{
    /// <summary>
    /// 지금 Unity 화면들을 Figma 플러그인(tools/figma_plugin)이 읽는 manifest.json으로 내보내요.
    /// 화면마다 예시 데이터를 넣어 만든 뒤 RectTransform·Image·글자를 평평한 목록으로 적어요.
    /// 좌표와 크기는 시안 단위(360×640)예요. 메뉴 NthLife/Figma로 UI 내보내기, 또는 -executeMethod 로 불러요.
    /// </summary>
    public static class FigmaExporter
    {
        private const string OutFolder = "figma_export";
        private const float FrameWidth = 360f;
        private const float FrameHeight = 640f;
        private const float Gap = 80f;
        private const int PerRow = 5;

        /// <summary>메뉴와 배치 실행에서 쓰는 진입점.</summary>
        [MenuItem("NthLife/Figma로 UI 내보내기 (manifest.json)")]
        public static void Run()
        {
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, OutFolder);
            Directory.CreateDirectory(Path.Combine(folder, "screens"));
            FigmaManifest manifest = new Capturer().Export(folder);
            File.WriteAllText(Path.Combine(folder, "manifest.json"), JsonUtility.ToJson(manifest, true));
            Debug.Log($"[Figma] 화면 {manifest.screens.Count}개, 그림 {manifest.images.Count}개 → {folder}/manifest.json");
        }

        // 한 번 내보내는 동안의 상태 (캔버스, 예시 세션, 그림 목록).
        private sealed class Capturer
        {
            private readonly Dictionary<Sprite, string> _spriteKeys = new Dictionary<Sprite, string>();
            private readonly FigmaManifest _manifest = new FigmaManifest();
            private GameObject _root;
            private UiFactory _ui;
            private SchoolLifeSession _session;
            private PrototypePresenter _presenter;

            public FigmaManifest Export(string folder)
            {
                _root = new GameObject("FigmaExportRoot", typeof(RectTransform), typeof(Canvas));
                _root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                try
                {
                    Setup();
                    BuildScreens(folder);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(_root);
                }

                return _manifest;
            }

            private void Setup()
            {
                var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
                _ui = new UiFactory(assets);
                string data = Path.Combine(Application.dataPath, "_Project", "Data", "Prototype");
                var choices = Read<ChoiceTable>(data, "choices.json");
                var schools = Read<SchoolTable>(data, "schools.json");
                var rules = Read<PrototypeRulesData>(data, "prototype_rules.json");
                _session = new SchoolLifeSession(choices, schools, rules, new SystemRandom(7));
                _presenter = new PrototypePresenter(_session, rules, schools);
                _session.Start(2, "female", "school_science_high");
            }

            private void BuildScreens(string folder)
            {
                Add(folder, "SCR-01", "시작", () => Build<StartView>());
                Add(folder, "SCR-05", "학교 고르기", () =>
                {
                    var view = Build<AdmissionView>();
                    view.Bind(_presenter.SchoolPick(1, id => { }));
                    return view;
                });
                Add(folder, "SCR-02", "마을", () =>
                {
                    var view = Build<GradeView>();
                    view.Bind(_presenter.Grade(false));
                    view.SetStatus("학교에서 공부하기 하는 중 · 9초");
                    return view;
                });
                SlotStart slot = _session.BeginSlot();
                Add(folder, "SCR-03", "선택", () =>
                {
                    var view = Build<ChoiceView>();
                    view.Bind(_presenter.Choice(slot, choice => { }, () => { }));
                    return view;
                });
                _presenter.Snapshot();
                ChoiceData pick = slot.Affordable[0];
                _session.Choose(pick);
                Add(folder, "SCR-04", "칸 결과", () =>
                {
                    var view = Build<ResultView>();
                    view.Bind(_presenter.Result(pick.title, pick.category));
                    return view;
                });
                BuildPopupsAndEnding(folder);
            }

            private void BuildPopupsAndEnding(string folder)
            {
                Add(folder, "POP-01", "입원", () =>
                {
                    var view = Build<HospitalPopup>();
                    view.Bind(_presenter.HospitalRecovery());
                    return view;
                });
                Add(folder, "POP-02", "조기 종료", () => Build<EarlyEndPopup>());
                Add(folder, "SCR-07", "옷장", () =>
                {
                    var view = Build<ClosetView>();
                    view.Open(new Closet(new ClosetData { coins = 120 }), new Appearance(), "female", "high", "science");
                    return view;
                });
                PlayToEnd();
                Add(folder, "SCR-06", "졸업 결과", () =>
                {
                    var view = Build<FinalView>();
                    view.Bind(_presenter.Final(185f));
                    return view;
                });
            }

            private void PlayToEnd()
            {
                while (!_session.IsSchoolLifeComplete && !_session.IsEarlyEnded)
                {
                    SlotStart slot = _session.BeginSlot();
                    if (slot.IsHospital)
                    {
                        _session.ConfirmHospital();
                    }
                    else if (slot.ForcedRestAvailable)
                    {
                        _session.ChooseForcedRest();
                    }
                    else
                    {
                        _session.Choose(slot.Affordable[0]);
                    }
                }
            }

            private void Add(string folder, string id, string title, Func<ScreenView> make)
            {
                try
                {
                    ScreenView view = make();
                    FigmaScreen screen = Capture(view, id, title);
                    ReferenceShot(folder, screen);
                    int index = _manifest.screens.Count;
                    screen.x = index % PerRow * (FrameWidth + Gap);
                    screen.y = index / PerRow * (FrameHeight + Gap + FrameHeight + Gap);
                    _manifest.screens.Add(screen);
                    UnityEngine.Object.DestroyImmediate(view.gameObject);
                }
                catch (Exception error)
                {
                    Debug.LogWarning($"[Figma] {id} {title}은 건너뛰어요: {error}");
                }
            }

            private T Build<T>() where T : ScreenView
            {
                var go = new GameObject(typeof(T).Name, typeof(RectTransform));
                go.transform.SetParent(_root.transform, false);
                T view = go.AddComponent<T>();
                view.EnsureBuilt(_ui);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(FrameWidth * UiTheme.Unit, FrameHeight * UiTheme.Unit);
                return view;
            }

            private FigmaScreen Capture(ScreenView view, string id, string title)
            {
                var rect = (RectTransform)view.transform;
                Settle(view);

                var screen = new FigmaScreen { id = id, title = title, w = FrameWidth, h = FrameHeight };
                foreach (RectTransform node in view.GetComponentsInChildren<RectTransform>(false))
                {
                    AddNodes(screen, rect, node);
                }

                return screen;
            }

            // 안쪽 배치 그룹부터 바깥 순서로 몇 번 다시 계산해서 자리를 확정해요 (ScreenFitTests와 같은 방식).
            private static void Settle(ScreenView view)
            {
                Canvas.ForceUpdateCanvases();
                LayoutGroup[] groups = view.GetComponentsInChildren<LayoutGroup>();
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int i = groups.Length - 1; i >= 0; i--)
                    {
                        LayoutRebuilder.ForceRebuildLayoutImmediate(groups[i].GetComponent<RectTransform>());
                    }

                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.transform);
                }

                Canvas.ForceUpdateCanvases();
            }

            private void AddNodes(FigmaScreen screen, RectTransform root, RectTransform node)
            {
                Rect box = BoxOf(root, node);
                if (box.width < 0.01f || box.height < 0.01f)
                {
                    return;
                }

                string path = PathOf(root, node);
                var text = node.GetComponent<TMP_Text>();
                if (text != null)
                {
                    screen.nodes.Add(TextNode(path, box, text));
                    return;
                }

                var image = node.GetComponent<Image>();
                if (image != null && image.enabled && image.color.a > 0.01f)
                {
                    screen.nodes.Add(ImageNode(path, box, image));
                }

                var raw = node.GetComponent<RawImage>();
                if (raw != null && raw.enabled && raw.texture != null)
                {
                    screen.nodes.Add(RawNode(path, box, raw));
                }
            }

            private FigmaNode ImageNode(string path, Rect box, Image image)
            {
                var node = new FigmaNode { name = path, x = box.x, y = box.y, w = box.width, h = box.height };
                node.color = Hex(image.color);
                if (image.sprite != null && image.type == Image.Type.Simple)
                {
                    node.type = "IMAGE";
                    node.image = KeyOf(image.sprite);
                    node.opacity = image.color.a;
                }
                else
                {
                    node.type = "RECT";
                    node.radius = image.sprite != null ? RadiusOf(image.sprite, box) : 0f;
                }

                var shadow = image.GetComponent<Shadow>();
                if (shadow != null && shadow.enabled && shadow.GetType() == typeof(Shadow))
                {
                    node.shadowX = shadow.effectDistance.x / UiTheme.Unit;
                    node.shadowY = -shadow.effectDistance.y / UiTheme.Unit;
                    node.shadowColor = Hex(shadow.effectColor);
                }

                return node;
            }

            private FigmaNode RawNode(string path, Rect box, RawImage raw)
            {
                var node = new FigmaNode { name = path, type = "IMAGE", x = box.x, y = box.y };
                node.w = box.width;
                node.h = box.height;
                node.opacity = raw.color.a;
                node.image = KeyOf(raw.texture);
                return node;
            }

            private static FigmaNode TextNode(string path, Rect box, TMP_Text text)
            {
                var node = new FigmaNode { name = path, type = "TEXT", x = box.x, y = box.y, w = box.width };
                node.h = box.height;
                node.text = text.text;
                node.fontSize = text.fontSize / UiTheme.Unit;
                node.color = Hex(text.color);
                node.font = text.font != null ? text.font.name : string.Empty;
                node.bold = (text.fontStyle & FontStyles.Bold) != 0;
                node.alignH = text.horizontalAlignment.ToString();
                node.alignV = text.verticalAlignment.ToString();
                node.opacity = text.color.a;
                return node;
            }

            // 9-slice 모서리 그림의 둥근 정도를 시안 단위로 어림잡아요 (Figma에서 손봐야 할 수 있어요).
            private static float RadiusOf(Sprite sprite, Rect box)
            {
                float border = sprite.border.x / UiTheme.Unit;
                return Mathf.Min(border, Mathf.Min(box.width, box.height) / 2f);
            }

            private string KeyOf(Sprite sprite)
            {
                if (_spriteKeys.TryGetValue(sprite, out string known))
                {
                    return known;
                }

                string key = $"img{_manifest.images.Count:000}_{sprite.name}";
                _spriteKeys[sprite] = key;
                Rect area = sprite.textureRect;
                AddImage(key, sprite.texture, (int)area.x, (int)area.y, (int)area.width, (int)area.height);
                return key;
            }

            private string KeyOf(Texture texture)
            {
                string key = $"img{_manifest.images.Count:000}_{texture.name}";
                AddImage(key, texture, 0, 0, texture.width, texture.height);
                return key;
            }

            // 읽기 불가 텍스처도 RenderTexture로 옮겨서 읽어요.
            private void AddImage(string key, Texture source, int x, int y, int w, int h)
            {
                RenderTexture previous = RenderTexture.active;
                RenderTexture temp = RenderTexture.GetTemporary(source.width, source.height, 0);
                Graphics.Blit(source, temp);
                RenderTexture.active = temp;
                var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(x, y, w, h), 0, 0);
                copy.Apply();
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(temp);
                _manifest.images.Add(new FigmaImage { key = key, png = Convert.ToBase64String(copy.EncodeToPNG()) });
                UnityEngine.Object.DestroyImmediate(copy);
            }

            // 보이는 모습을 한 장으로 찍어 참고용으로 둬요. 그래픽이 없는 배치 실행에서는 건너뛰어요.
            private void ReferenceShot(string folder, FigmaScreen screen)
            {
                if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    return;
                }

                int width = (int)(FrameWidth * UiTheme.Unit);
                int height = (int)(FrameHeight * UiTheme.Unit);
                var canvas = _root.GetComponent<Canvas>();
                var cameraObject = new GameObject("FigmaCamera", typeof(Camera));
                Camera camera = cameraObject.GetComponent<Camera>();
                RenderTexture target = RenderTexture.GetTemporary(width, height, 24);
                camera.targetTexture = target;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.white;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = target;
                var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                RenderTexture.active = previous;
                byte[] png = shot.EncodeToPNG();
                File.WriteAllBytes(Path.Combine(folder, "screens", screen.id + ".png"), png);
                screen.reference = "ref_" + screen.id;
                _manifest.images.Add(new FigmaImage { key = screen.reference, png = Convert.ToBase64String(png) });
                UnityEngine.Object.DestroyImmediate(shot);
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(cameraObject);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            // root 안에서 node가 차지하는 칸 (왼쪽 위 기준, 시안 단위).
            private static Rect BoxOf(RectTransform root, RectTransform node)
            {
                var corners = new Vector3[4];
                node.GetWorldCorners(corners);
                Vector3 min = root.InverseTransformPoint(corners[0]);
                Vector3 max = root.InverseTransformPoint(corners[2]);
                Rect area = root.rect;
                float x = (min.x - area.xMin) / UiTheme.Unit;
                float y = (area.yMax - max.y) / UiTheme.Unit;
                return new Rect(x, y, (max.x - min.x) / UiTheme.Unit, (max.y - min.y) / UiTheme.Unit);
            }

            private static string PathOf(RectTransform root, Transform node)
            {
                var names = new List<string>();
                for (Transform t = node; t != null && t != root; t = t.parent)
                {
                    names.Insert(0, t.name);
                }

                return names.Count == 0 ? root.name : string.Join("/", names);
            }

            private static string Hex(Color color) => ColorUtility.ToHtmlStringRGBA(color);

            private static T Read<T>(string folder, string file)
            {
                return JsonUtility.FromJson<T>(File.ReadAllText(Path.Combine(folder, file)));
            }
        }
    }

    /// <summary>manifest.json 최상위.</summary>
    [Serializable]
    public sealed class FigmaManifest
    {
        /// <summary>형식 버전.</summary>
        public int version = 1;
        /// <summary>Figma 페이지 이름.</summary>
        public string page = "Nth-Life UI (Unity)";
        /// <summary>화면들.</summary>
        public List<FigmaScreen> screens = new List<FigmaScreen>();
        /// <summary>쓰인 그림들 (PNG base64).</summary>
        public List<FigmaImage> images = new List<FigmaImage>();
    }

    /// <summary>화면 하나 (프레임).</summary>
    [Serializable]
    public sealed class FigmaScreen
    {
        /// <summary>화면 번호.</summary>
        public string id;
        /// <summary>화면 이름.</summary>
        public string title;
        /// <summary>페이지 안 자리.</summary>
        public float x, y;
        /// <summary>프레임 크기.</summary>
        public float w, h;
        /// <summary>Unity에서 찍은 참고 그림 키 (없으면 빈 글자).</summary>
        public string reference;
        /// <summary>그리는 순서대로 쌓은 요소들.</summary>
        public List<FigmaNode> nodes = new List<FigmaNode>();
    }

    /// <summary>요소 하나: RECT, IMAGE, TEXT.</summary>
    [Serializable]
    public sealed class FigmaNode
    {
        /// <summary>RECT, IMAGE, TEXT.</summary>
        public string type;
        /// <summary>계층 경로 이름.</summary>
        public string name;
        /// <summary>프레임 왼쪽 위 기준 자리와 크기.</summary>
        public float x, y, w, h;
        /// <summary>RRGGBBAA.</summary>
        public string color;
        /// <summary>그림이나 글자 투명도.</summary>
        public float opacity = 1f;
        /// <summary>둥근 정도 (어림).</summary>
        public float radius;
        /// <summary>그림 키 (IMAGE).</summary>
        public string image;
        /// <summary>글자 (TEXT).</summary>
        public string text;
        /// <summary>글자 크기.</summary>
        public float fontSize;
        /// <summary>글꼴 에셋 이름.</summary>
        public string font;
        /// <summary>굵은 글씨.</summary>
        public bool bold;
        /// <summary>가로 정렬 (TMP 이름 그대로).</summary>
        public string alignH;
        /// <summary>세로 정렬 (TMP 이름 그대로).</summary>
        public string alignV;
        /// <summary>그림자 자리.</summary>
        public float shadowX, shadowY;
        /// <summary>그림자 색 RRGGBBAA (없으면 빈 글자).</summary>
        public string shadowColor;
    }

    /// <summary>그림 하나.</summary>
    [Serializable]
    public sealed class FigmaImage
    {
        /// <summary>그림 키.</summary>
        public string key;
        /// <summary>PNG를 base64로.</summary>
        public string png;
    }
}
