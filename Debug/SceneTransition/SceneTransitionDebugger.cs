using System.Linq;
using GameBase.SceneTransition;
using UnityEngine;

namespace GameBase.Debug.SceneTransition
{
    /// <summary>
    /// シーン遷移を画面上のボタンから操作するデバッガー。
    /// </summary>
    public sealed class SceneTransitionDebugger : MonoBehaviour
    {
        private static readonly string[] s_sceneNames =
        {
            "SceneTransitionTestA",
            "SceneTransitionTestB",
            "SceneTransitionTestC",
        };

        private const string ErrorSceneName = "SceneTransitionTestA";

        private SceneTransitionManager _manager;
        private int _number;
        private bool _excludeFromHistory;
        private bool _failOnInitialize;
        private string _errorMessage = string.Empty;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            _manager = SceneTransitionManager.Instance;
            _manager.SetFader(gameObject.AddComponent<CanvasSceneFader>());
            _manager.TransitionFailed += OnTransitionFailed;
        }

        private void OnDestroy()
        {
            if (_manager != null)
            {
                _manager.TransitionFailed -= OnTransitionFailed;
            }
        }

        /// <summary>
        /// 遷移の失敗を受けて、メッセージを表示し、特定のシーンへ強制的に遷移して履歴を消す。ゲーム側での使い方の例。
        /// </summary>
        private void OnTransitionFailed(SceneTransitionError error)
        {
            _errorMessage = $"遷移に失敗しました [{error.Stage}] {error.Exception.Message}";
            // 失敗した遷移先が現在のシーンのまま残るので、ChangeScene が履歴へ記録した後に履歴を消す。
            if (_manager.ChangeScene(new SceneTransitionTestScene(ErrorSceneName, new SceneTransitionTestArg(++_number))))
            {
                _manager.ClearHistory();
            }
        }

        private void OnGUI()
        {
            SceneTransitionManager manager = SceneTransitionManager.Instance;

            GUILayout.BeginArea(new Rect(10f, 10f, 320f, Screen.height - 20f), GUI.skin.box);

            var view = FindFirstObjectByType<SceneTransitionTestView>();
            string excluded = manager.CurrentScene is IHistoryExcludedScene ? " [履歴に残さない]" : string.Empty;
            GUILayout.Label($"現在: {(view != null ? view.Message : "-")}{excluded}");
            GUILayout.Label($"履歴: {string.Join(" > ", manager.History.Select(scene => scene.SceneName.Replace("SceneTransitionTest", string.Empty)))}");

            GUI.enabled = !manager.IsTransitioning;
            _excludeFromHistory = GUILayout.Toggle(_excludeFromHistory, "遷移先を履歴に残さない");
            _failOnInitialize = GUILayout.Toggle(_failOnInitialize, "遷移先の初期化を失敗させる");
            foreach (string sceneName in s_sceneNames)
            {
                if (GUILayout.Button($"{sceneName} へ遷移"))
                {
                    manager.ChangeScene(CreateScene(sceneName));
                }
            }

            GUI.enabled = manager.CanGoBack;
            if (GUILayout.Button("戻る"))
            {
                manager.Back();
            }

            GUI.enabled = true;
            if (_errorMessage.Length > 0)
            {
                GUILayout.Label($"エラー: {_errorMessage}");
            }

            GUILayout.EndArea();
        }

        private IScene CreateScene(string sceneName)
        {
            var arg = new SceneTransitionTestArg(++_number);
            if (_failOnInitialize)
            {
                return new SceneTransitionTestFailingScene(sceneName, arg);
            }

            if (_excludeFromHistory)
            {
                return new SceneTransitionTestExcludedScene(sceneName, arg);
            }

            return new SceneTransitionTestScene(sceneName, arg);
        }
    }
}
