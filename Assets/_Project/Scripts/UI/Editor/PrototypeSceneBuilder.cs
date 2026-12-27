using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace NthLife.UI.Editor
{
    /// <summary>
    /// 메뉴 "NthLife/프로토타입 화면 만들기"로 Main 씬과 화면 8개를 만들어요 (기술 설계 9장 순서 8).
    /// 다시 실행하면 Main 씬을 새로 만들어 덮어써요. 글꼴 에셋·스프라이트는 있으면 그대로 써요.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        private const string ArtFolder = "Assets/_Project/Art/UI";
        private const string SpritePath = ArtFolder + "/PixelPanel.png";
        private const string AssetsPath = ArtFolder + "/UiAssets.asset";
        private const string FontFolder = "Assets/_Project/Fonts";
        private const string SceneFolder = "Assets/_Project/Scenes";
        private const string ScenePath = SceneFolder + "/Main.unity";
        private const string DataFolder = "Assets/_Project/Data/Prototype";
        private const string QuizFolder = "Assets/_Project/Data/QuizBank/v1";

        /// <summary>
        /// Main 씬을 만들어 저장하고 빌드 설정 맨 앞에 넣어요.
        /// </summary>
        [MenuItem("NthLife/프로토타입 화면 만들기 (Main 씬)")]
        public static void BuildMainScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            UiAssets assets = BuildAssets();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateEventSystem();
            PrototypeGameController controller = CreateCanvas(assets);
            controller.BuildViews();
            controller.ShowOnlyStart();
            EnsureFolder(SceneFolder);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Prototype] {ScenePath}를 만들었어요. Play를 누르면 SCR-01부터 시작해요.");
        }

        private static UiAssets BuildAssets()
        {
            EnsureFolder(ArtFolder);
            TMP_FontAsset body = BodyFont();
            TMP_FontAsset title = FontAsset($"{FontFolder}/Jua/Jua-Regular.ttf", "Jua SDF");
            title.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
            if (!title.fallbackFontAssetTable.Contains(body))
            {
                title.fallbackFontAssetTable.Add(body);
                EditorUtility.SetDirty(title);
            }

            UiAssets assets = AssetDatabase.LoadAssetAtPath<UiAssets>(AssetsPath);
            if (assets == null)
            {
                assets = ScriptableObject.CreateInstance<UiAssets>();
                AssetDatabase.CreateAsset(assets, AssetsPath);
            }

            assets.Set(title, body, RoundedSprite());
            assets.SetCharacters(CharacterAssets.BuildSet());
            assets.SetIcons(IconAssets.BuildSet());
            assets.SetScenes(SceneAssets.BuildSet());
            assets.SetParts(CharacterPartAssets.BuildSet());
            EditorUtility.SetDirty(assets);
            return assets;
        }

        // 굵게(FontStyles.Bold)는 가짜 굵기 대신 Bold 글꼴을 쓰도록 무게 700 칸에 넣어요.
        private static TMP_FontAsset BodyFont()
        {
            TMP_FontAsset regular = FontAsset($"{FontFolder}/NotoSansKR/NotoSansKR-Regular.otf", "NotoSansKR SDF");
            TMP_FontAsset bold = FontAsset($"{FontFolder}/NotoSansKR/NotoSansKR-Bold.otf", "NotoSansKR Bold SDF");
            const int boldIndex = 7;
            if (regular.fontWeightTable[boldIndex].regularTypeface != bold)
            {
                regular.fontWeightTable[boldIndex].regularTypeface = bold;
                EditorUtility.SetDirty(regular);
            }

            return regular;
        }

        // Jua에는 가운뎃점(·)이 없어서 Noto Sans KR을 대체 글꼴로 둬요 (Figma 시안과 같은 처리).
        private static TMP_FontAsset FontAsset(string fontPath, string assetName)
        {
            string assetPath = $"{Path.GetDirectoryName(fontPath)}/{assetName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            asset.name = assetName;
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.atlasTexture.name = assetName + " Atlas";
            asset.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            return asset;
        }

        // 도트 모서리 9-slice 스프라이트 (결정 305). 옛 RoundedRect64.png는 지우지 않고 그대로 둬요.
        private static Sprite RoundedSprite()
        {
            if (!File.Exists(SpritePath))
            {
                Texture2D texture = PixelPanel.Draw().ToTexture("도트 상자");
                File.WriteAllBytes(SpritePath, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(SpritePath);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = Vector4.one * PixelPanel.Border;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }

        private static void CreateCamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera));
            go.tag = "MainCamera";
            var camera = go.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UiTheme.Background;
            camera.orthographic = true;
        }

        // 이 프로젝트는 새 Input System만 써요 (ProjectSettings activeInputHandler 1).
        private static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            Type module = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (module != null)
            {
                go.AddComponent(module);
                return;
            }

            go.AddComponent<StandaloneInputModule>();
        }

        private static PrototypeGameController CreateCanvas(UiAssets assets)
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasGo.layer = LayerMask.NameToLayer("UI");
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            ConfigureScaler(canvasGo.GetComponent<CanvasScaler>());
            Child(canvasGo.transform, "Background").gameObject.AddComponent<Image>().color = UiTheme.Background;
            RectTransform safeArea = Child(canvasGo.transform, "SafeArea");
            safeArea.gameObject.AddComponent<SafeAreaFitter>();
            var controller = new GameObject("PrototypeGameController").AddComponent<PrototypeGameController>();
            Wire(controller, assets, safeArea);
            return controller;
        }

        // 기준 해상도 1080×1920 (결정 96). Expand: 캔버스가 360×640(디자인)보다 작아지지 않아 짧은 화면에서도
        // 세로가 넘치지 않아요. 긴 화면은 남는 높이를 마을·여백이 쓰고, 넓은 화면은 가로로 늘어나요.
        private static void ConfigureScaler(CanvasScaler scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        private static RectTransform Child(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            UiFactory.Stretch(rect, 0f);
            return rect;
        }

        private static void Wire(PrototypeGameController controller, UiAssets assets, RectTransform safeArea)
        {
            var so = new SerializedObject(controller);
            so.FindProperty("_assets").objectReferenceValue = assets;
            WireData(so);
            WireMajorBanks(so);
            WireSchoolViews(so, safeArea);
            WireJobViews(so, safeArea);
            WireWorkViews(so, safeArea);
            so.FindProperty("_familyEvent").objectReferenceValue = View<FamilyEventPopup>(safeArea, "POP-19 연애 이별");
            so.FindProperty("_graduation").objectReferenceValue = View<GraduationView>(safeArea, "SCR-34 대학 졸업");
            so.FindProperty("_final").objectReferenceValue = View<FinalView>(safeArea, "SCR-06 결과");
            so.FindProperty("_hospital").objectReferenceValue = View<HospitalPopup>(safeArea, "POP-01 입원 안내");
            so.FindProperty("_earlyEnd").objectReferenceValue = View<EarlyEndPopup>(safeArea, "POP-02 조기 종료");
            so.FindProperty("_closetView").objectReferenceValue = View<ClosetView>(safeArea, "SCR-07 옷장");
            so.FindProperty("_achievements").objectReferenceValue = View<AchievementView>(safeArea, "업적·출석");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireData(SerializedObject so)
        {
            so.FindProperty("_choicesJson").objectReferenceValue = Data("choices.json");
            so.FindProperty("_schoolsJson").objectReferenceValue = Data("schools.json");
            so.FindProperty("_rulesJson").objectReferenceValue = Data("prototype_rules.json");
            so.FindProperty("_universitiesJson").objectReferenceValue = Data("universities.json");
            so.FindProperty("_examDeveloperJson").objectReferenceValue = Quiz("exam_developer.json");
            so.FindProperty("_examOfficeJson").objectReferenceValue = Quiz("exam_office.json");
            so.FindProperty("_jobDeveloperJson").objectReferenceValue = Quiz("job_developer.json");
            so.FindProperty("_jobOfficeJson").objectReferenceValue = Quiz("job_office.json");
            so.FindProperty("_companyInterviewJson").objectReferenceValue = Quiz("company_interview.json");
            so.FindProperty("_styleInterviewJson").objectReferenceValue = Quiz("style_interview.json");
            so.FindProperty("_examResearcherJson").objectReferenceValue = Quiz("exam_researcher.json");
            so.FindProperty("_jobResearcherJson").objectReferenceValue = Quiz("job_researcher.json");
            so.FindProperty("_examCivilJson").objectReferenceValue = Quiz("exam_civil.json");
            so.FindProperty("_jobCivilJson").objectReferenceValue = Quiz("job_civil.json");
            so.FindProperty("_suneungKoreanJson").objectReferenceValue = Quiz("suneung_korean.json");
            so.FindProperty("_suneungMathJson").objectReferenceValue = Quiz("suneung_math.json");
            so.FindProperty("_suneungEnglishJson").objectReferenceValue = Quiz("suneung_english.json");
            so.FindProperty("_suneungInquiryJson").objectReferenceValue = Quiz("suneung_inquiry.json");
        }

        private static void WireMajorBanks(SerializedObject so)
        {
            so.FindProperty("_majorEngineeringJson").objectReferenceValue = Quiz("major_engineering.json");
            so.FindProperty("_majorNaturalScienceJson").objectReferenceValue = Quiz("major_science.json");
            so.FindProperty("_majorHumanitiesJson").objectReferenceValue = Quiz("major_humanities.json");
            so.FindProperty("_majorArtsJson").objectReferenceValue = Quiz("major_arts.json");
        }

        private static void WireSchoolViews(SerializedObject so, RectTransform safeArea)
        {
            so.FindProperty("_start").objectReferenceValue = View<StartView>(safeArea, "SCR-01 시작");
            so.FindProperty("_grade").objectReferenceValue = View<GradeView>(safeArea, "SCR-02 학년");
            so.FindProperty("_choice").objectReferenceValue = View<ChoiceView>(safeArea, "SCR-03 선택");
            so.FindProperty("_result").objectReferenceValue = View<ResultView>(safeArea, "SCR-04 선택 결과");
            so.FindProperty("_admission").objectReferenceValue = View<AdmissionView>(safeArea, "SCR-05 고교 입시");
            so.FindProperty("_trackPick").objectReferenceValue = View<TrackPickView>(safeArea, "SCR-13 진로 성향");
            so.FindProperty("_suneungPlay").objectReferenceValue = View<SuneungPlayView>(safeArea, "SCR-12 수능 영역");
            so.FindProperty("_examResult").objectReferenceValue = View<ExamResultView>(safeArea, "SCR-12 수능 결과");
            so.FindProperty("_pathPick").objectReferenceValue = View<PathPickView>(safeArea, "SCR-30 대학 지원");
            so.FindProperty("_enrollResult").objectReferenceValue = View<EnrollResultView>(safeArea, "SCR-13 입학 결과");
            so.FindProperty("_leavePick").objectReferenceValue = View<LeavePickView>(safeArea, "SCR-32 휴학 제안");
            so.FindProperty("_termBill").objectReferenceValue = View<TermBillView>(safeArea, "SCR-33 등록금");
        }

        // 취업 화면 5개 (취업 구현 계획 Task 9). POP-20은 POP-19 팝업을 다시 써요.
        private static void WireJobViews(SerializedObject so, RectTransform safeArea)
        {
            so.FindProperty("_careerPick").objectReferenceValue = View<CareerPickView>(safeArea, "SCR-35 진로 고르기");
            so.FindProperty("_companyPick").objectReferenceValue = View<CompanyPickView>(safeArea, "SCR-36 회사 지원");
            so.FindProperty("_quiz").objectReferenceValue = View<QuizView>(safeArea, "SCR-15·14 문항");
            so.FindProperty("_applyResult").objectReferenceValue = View<ApplyResultView>(safeArea, "지원 결과");
            so.FindProperty("_hire").objectReferenceValue = View<HireView>(safeArea, "SCR-37 입사");
        }

        // 직장 화면 (직장 뼈대 구현 계획 Task 5·6). 연말 결산 카드를 _yearEnd, 사건 카드·탭 연타 팝업을 _workCard·_tapRush 칸에 이어요.
        private static void WireWorkViews(SerializedObject so, RectTransform safeArea)
        {
            so.FindProperty("_yearEnd").objectReferenceValue = View<YearEndView>(safeArea, "직장 연말 결산");
            so.FindProperty("_workCard").objectReferenceValue = View<WorkCardPopup>(safeArea, "직장 사건 카드");
            so.FindProperty("_tapRush").objectReferenceValue = View<TapRushPopup>(safeArea, "마감 탭 연타");
            so.FindProperty("_moneyMenu").objectReferenceValue = View<MoneyMenuView>(safeArea, "돈 메뉴");
        }

        private static T View<T>(RectTransform parent, string name) where T : ScreenView
        {
            return Child(parent, name).gameObject.AddComponent<T>();
        }

        private static TextAsset Data(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<TextAsset>($"{DataFolder}/{fileName}");
        }

        private static TextAsset Quiz(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<TextAsset>($"{QuizFolder}/{fileName}");
        }

        private static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(scene => scene.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
