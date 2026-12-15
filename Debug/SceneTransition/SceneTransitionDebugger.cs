using System.Linq;
using GameBase.SceneTransition;
using UnityEngine;

namespace GameBase.Debug.SceneTransition
{
    /// <summary>
    /// シーン遷移を画面上のボタンから操作するデバッガー。
    /// </summary>
    public class SceneTransitionDebugger : MonoBehaviour
    {
        private static readonly string[] s_sceneNames =
        {
            "SceneTransitionTestA",
            "SceneTransitionTestB",
            "SceneTransitionTestC",
        };

        private int _number;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            SceneTransitionManager.Instance.SetFader(gameObject.AddComponent<CanvasSceneFader>());
        }

        private void OnGUI()
        {
            SceneTransitionManager manager = SceneTransitionManager.Instance;

            GUILayout.BeginArea(new Rect(10f, 10f, 320f, Screen.height - 20f), GUI.skin.box);

            var view = FindFirstObjectByType<SceneTransitionTestView>();
            GUILayout.Label($"現在: {(view != null ? view.Message : "-")}");
            GUILayout.Label($"履歴: {string.Join(" > ", manager.History.Select(scene => scene.SceneName.Replace("SceneTransitionTest", string.Empty)))}");

            GUI.enabled = !manager.IsTransitioning;
            foreach (string sceneName in s_sceneNames)
            {
                if (GUILayout.Button($"{sceneName} へ遷移"))
                {
                    manager.ChangeScene(new SceneTransitionTestScene(sceneName, new SceneTransitionTestArg(++_number)));
                }
            }

            GUI.enabled = manager.CanGoBack;
            if (GUILayout.Button("戻る"))
            {
                manager.Back();
            }

            GUI.enabled = true;
            GUILayout.EndArea();
        }
    }
}
