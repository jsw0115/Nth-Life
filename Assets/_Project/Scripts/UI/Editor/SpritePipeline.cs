using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI.Editor
{
    /// <summary>
    /// 검수를 통과한 프레임(art_source/character_pipeline/approved)으로 AnimationClip·Controller·Prefab을 만들어요.
    /// 이미 있는 결과물은 건너뛰어요. -spriteOverwrite를 주면 backup 폴더에 복사한 뒤 GUID를 지키며 고쳐요.
    /// 배치: Unity -batchmode -quit -projectPath . -executeMethod NthLife.UI.Editor.SpritePipeline.GenerateAll
    /// </summary>
    public static class SpritePipeline
    {
        private const string TargetRoot = "Assets/_Project/Art/CharacterAnim";

        private static readonly EditorCurveBinding SpriteBinding =
            EditorCurveBinding.PPtrCurve("", typeof(Image), "m_Sprite");

        private static bool overwrite;
        private static string backupDir;

        private static string PipelineRoot =>
            Path.Combine(Application.dataPath, "..", "art_source", "character_pipeline");

        [MenuItem("NthLife/캐릭터 애니메이션 만들기")]
        public static void GenerateAll() => Run(Environment.GetCommandLineArgs().Contains("-spriteOverwrite"));

        // 열린 에디터에서는 명령줄 인자를 줄 수 없어서 덮어쓰기(백업 뒤 GUID 유지) 메뉴를 따로 둬요.
        [MenuItem("NthLife/캐릭터 애니메이션 다시 만들기 (덮어쓰기)")]
        public static void RegenerateAll() => Run(true);

        private static void Run(bool replace)
        {
            overwrite = replace;
            backupDir = Path.Combine(PipelineRoot, "backup", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            string approved = Path.Combine(PipelineRoot, "approved");
            if (!Directory.Exists(approved))
            {
                throw new DirectoryNotFoundException("[SpritePipeline] 승인 폴더가 없어요: " + approved);
            }

            int made = 0;
            foreach (string dir in Directory.GetDirectories(approved).OrderBy(d => d, StringComparer.Ordinal))
            {
                made += GenerateCharacter(dir);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[SpritePipeline] 끝: 캐릭터 {made}명, 덮어쓰기 {overwrite}");
        }

        private static int GenerateCharacter(string characterDir)
        {
            string character = Path.GetFileName(characterDir);
            var clips = new List<AnimationClip>();
            foreach (string animDir in AnimationDirs(characterDir))
            {
                Sprite[] sprites = ImportFrames(character, animDir);
                if (sprites.Length > 0)
                {
                    clips.Add(BuildClip(character, Path.GetFileName(animDir), sprites));
                }
            }

            if (clips.Count == 0)
            {
                Debug.LogWarning($"[SpritePipeline] 프레임이 없어요: {character}");
                return 0;
            }

            BuildPrefab(character, BuildController(character, clips), clips[0]);
            return 1;
        }

        // idle을 맨 앞에 둬서 Controller의 기본 상태가 되게 해요.
        private static IEnumerable<string> AnimationDirs(string characterDir) =>
            Directory.GetDirectories(characterDir)
                .OrderBy(d => Path.GetFileName(d) == "idle" ? 0 : 1)
                .ThenBy(d => d, StringComparer.Ordinal);

        private static Sprite[] ImportFrames(string character, string animDir)
        {
            string folder = $"{TargetRoot}/{character}/{Path.GetFileName(animDir)}";
            Directory.CreateDirectory(folder);
            string[] targets = Directory.GetFiles(animDir, "frame_*.png")
                .OrderBy(f => f, StringComparer.Ordinal)
                .Select(source => CopyFrame(source, $"{folder}/{Path.GetFileName(source)}"))
                .ToArray();
            AssetDatabase.Refresh();
            foreach (string target in targets)
            {
                CharacterAssets.Import(target);
            }

            return targets.Select(AssetDatabase.LoadAssetAtPath<Sprite>).Where(s => s != null).ToArray();
        }

        private static string CopyFrame(string source, string target)
        {
            bool exists = File.Exists(target);
            if (exists && File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(target)))
            {
                return target;
            }

            if (exists && !MayWrite(target))
            {
                return target;
            }

            File.Copy(source, target, true);
            return target;
        }

        private static AnimationClip BuildClip(string character, string anim, Sprite[] sprites)
        {
            string path = $"{TargetRoot}/{character}/{character}_{anim}.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing != null && !MayWrite(path))
            {
                return existing;
            }

            SheetMeta meta = ReadMeta(character, anim);
            var clip = new AnimationClip { name = $"{character}_{anim}", frameRate = meta.fps };
            AnimationUtility.SetObjectReferenceCurve(clip, SpriteBinding, Keys(sprites, meta.fps));
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = meta.loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(clip, path);
                return clip;
            }

            EditorUtility.CopySerialized(clip, existing);
            return existing;
        }

        // 마지막 프레임도 한 칸 동안 보이도록 끝에 같은 그림을 한 번 더 둬요.
        private static ObjectReferenceKeyframe[] Keys(Sprite[] sprites, int fps) =>
            sprites.Append(sprites[sprites.Length - 1])
                .Select((s, i) => new ObjectReferenceKeyframe { time = i / (float)fps, value = s })
                .ToArray();

        private static AnimatorController BuildController(string character, List<AnimationClip> clips)
        {
            string path = $"{TargetRoot}/{character}/{character}.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller != null && !MayWrite(path))
            {
                return controller;
            }

            controller ??= AnimatorController.CreateAnimatorControllerAtPath(path);
            ReplaceStates(controller.layers[0].stateMachine, clips);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void ReplaceStates(AnimatorStateMachine machine, List<AnimationClip> clips)
        {
            foreach (ChildAnimatorState child in machine.states)
            {
                machine.RemoveState(child.state);
            }

            AnimatorState first = null;
            foreach (AnimationClip clip in clips)
            {
                AnimatorState state = machine.AddState(clip.name);
                state.motion = clip;
                first ??= state;
            }

            machine.defaultState = first;
        }

        private static void BuildPrefab(string character, AnimatorController controller, AnimationClip first)
        {
            string path = $"{TargetRoot}/{character}/{character}.prefab";
            if (File.Exists(path) && !MayWrite(path))
            {
                return;
            }

            var go = new GameObject(character, typeof(RectTransform), typeof(Image), typeof(Animator));
            try
            {
                var sprite = (Sprite)AnimationUtility.GetObjectReferenceCurve(first, SpriteBinding)[0].value;
                Configure(go, sprite, controller);
                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void Configure(GameObject go, Sprite sprite, AnimatorController controller)
        {
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            var rect = (RectTransform)go.transform;
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = sprite.rect.size / 4f; // 512x768 → 128x192 (제안. 화면에서 CharacterView가 다시 정함)
            go.GetComponent<Animator>().runtimeAnimatorController = controller;
        }

        // 없는 파일이면 써도 돼요. 있으면 -spriteOverwrite일 때만 백업하고 써요.
        private static bool MayWrite(string assetPath)
        {
            if (!File.Exists(assetPath))
            {
                return true;
            }

            if (!overwrite)
            {
                Debug.LogWarning($"[SpritePipeline] 이미 있어 건너뜀 (-spriteOverwrite로 교체): {assetPath}");
                return false;
            }

            string dest = Path.Combine(backupDir, assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            File.Copy(assetPath, dest, true);
            Debug.Log($"[SpritePipeline] 백업: {dest}");
            return true;
        }

        private static SheetMeta ReadMeta(string character, string anim)
        {
            string path = Path.Combine(PipelineRoot, "sheets", character, $"{anim}_sheet.json");
            SheetMeta meta = File.Exists(path)
                ? JsonUtility.FromJson<SheetMeta>(File.ReadAllText(path))
                : new SheetMeta();
            meta.fps = Math.Max(1, meta.fps);
            return meta;
        }

        [Serializable]
        private class SheetMeta
        {
            public int fps = 8;
            public bool loop = true;
        }
    }
}
