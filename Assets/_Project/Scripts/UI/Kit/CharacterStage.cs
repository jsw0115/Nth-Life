using System.Collections.Generic;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 3D 캐릭터를 세워 두는 화면 밖 무대예요 (결정 302). 캐릭터마다 칸(빈 Transform)을 하나 받고,
    /// 칸마다 카메라가 따로 찍어 RenderTexture로 UI에 보여 줘요. 무대는 씬에 저장되지 않아요.
    /// </summary>
    public static class CharacterStage
    {
        private const string RootName = "3D 캐릭터 무대";
        private const float LaneGap = 4f;
        private const float Depth = -3000f; // 화면 카메라가 볼 수 없게 아주 아래

        private static readonly List<int> s_free = new List<int>();
        private static readonly Dictionary<Transform, int> s_lanes = new Dictionary<Transform, int>();
        private static Transform s_root;
        private static int s_next;

        /// <summary>쓰는 칸 수 (테스트용).</summary>
        public static int InUse => s_lanes.Count;

        /// <summary>빈 칸 하나를 받아요.</summary>
        public static Transform Take()
        {
            EnsureRoot();
            int index = s_free.Count > 0 ? s_free[s_free.Count - 1] : s_next++;
            if (s_free.Count > 0)
            {
                s_free.RemoveAt(s_free.Count - 1);
            }

            Transform lane = new GameObject("칸 " + index).transform;
            lane.SetParent(s_root, false);
            lane.localPosition = new Vector3(index * LaneGap, 0f, 0f);
            s_lanes[lane] = index;
            return lane;
        }

        /// <summary>칸과 그 안의 것을 없애고 자리를 돌려줘요.</summary>
        public static void Release(Transform lane)
        {
            if (lane == null)
            {
                return;
            }

            if (s_lanes.TryGetValue(lane, out int index))
            {
                s_lanes.Remove(lane);
                s_free.Add(index);
            }

            if (Application.isPlaying)
            {
                lane.gameObject.SetActive(false); // Destroy는 프레임 끝에 일어나서, 그동안 같은 칸의 새 모델과 겹치지 않게 꺼 둬요
                Object.Destroy(lane.gameObject);
            }
            else
            {
                Object.DestroyImmediate(lane.gameObject);
            }
        }

        // 무대가 없으면 만들어요. 도메인을 다시 불러온 뒤 남은 옛 무대(저장되지 않는 숨은 객체)는 지워요.
        private static void EnsureRoot()
        {
            if (s_root != null)
            {
                return;
            }

            foreach (Transform old in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (old != null && old.parent == null && old.name == RootName)
                {
                    Object.DestroyImmediate(old.gameObject);
                }
            }

            s_free.Clear();
            s_lanes.Clear();
            s_next = 0;
            var root = new GameObject(RootName) { hideFlags = HideFlags.HideAndDontSave };
            root.transform.position = new Vector3(0f, Depth, 0f);
            s_root = root.transform;
        }
    }
}
