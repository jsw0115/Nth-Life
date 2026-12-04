using UnityEngine;
using UnityEngine.SceneManagement;

namespace NthLife.UI
{
    /// <summary>
    /// 프로젝트를 만들 때 생긴 빈 SampleScene에서 Play를 눌러도 게임(Main 씬)이 뜨게 해요.
    /// SampleScene에는 카메라만 있어서 Play하면 빈 화면이 나와요. 그 한 가지 경우에만 Main으로 넘어가고,
    /// 다른 씬에서는 아무것도 하지 않아요.
    /// </summary>
    public static class GameBootstrap
    {
        private const string TemplateSceneName = "SampleScene";
        private const string MainScenePath = "Assets/_Project/Scenes/Main.unity";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OpenMainFromTemplate()
        {
            if (SceneManager.GetActiveScene().name != TemplateSceneName
                || Object.FindFirstObjectByType<PrototypeGameController>() != null)
            {
                return;
            }

            if (SceneUtility.GetBuildIndexByScenePath(MainScenePath) < 0)
            {
                Debug.LogWarning("[Prototype] Main 씬이 빌드 설정에 없어요. File > Build Profiles에서 "
                    + MainScenePath + "를 추가해 주세요.");
                return;
            }

            Debug.Log("[Prototype] SampleScene은 비어 있어요. Main 씬으로 넘어가요.");
            SceneManager.LoadScene(MainScenePath);
        }
    }
}
