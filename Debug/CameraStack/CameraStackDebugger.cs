using System.Collections;
using GameBase.CameraStack;
using GameBase.Debug.SceneTransition;
using GameBase.SceneTransition;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameBase.Debug.CameraStack
{
    /// <summary>
    /// Baseシーンに配置し、Overlayシーンの常駐とゲームシーンの遷移、カメラスタックの表示を行うデバッガー。
    /// </summary>
    public sealed class CameraStackDebugger : MonoBehaviour
    {
        private const string OverlaySceneName = "CameraStackTestOverlay";

        [SerializeField] private CameraStackRoot _stackRoot;

        private int _number;

        private IEnumerator Start()
        {
            yield return SceneManager.LoadSceneAsync(OverlaySceneName, LoadSceneMode.Additive);
            ChangeScene("CameraStackTestA");
        }

        private void OnGUI()
        {
            SceneTransitionManager manager = SceneTransitionManager.Instance;

            GUILayout.BeginArea(new Rect(10f, 10f, 320f, Screen.height - 20f), GUI.skin.box);

            GUILayout.Label("カメラスタック（下の行ほど手前）");
            foreach (Camera stacked in _stackRoot.Cameras)
            {
                var layer = stacked.GetComponent<StackedCamera>();
                GUILayout.Label($"{layer.Priority}: {stacked.name} ({stacked.gameObject.scene.name})");
            }

            GUI.enabled = !manager.IsTransitioning;
            if (GUILayout.Button("ゲームシーンAへ遷移"))
            {
                ChangeScene("CameraStackTestA");
            }

            if (GUILayout.Button("ゲームシーンBへ遷移"))
            {
                ChangeScene("CameraStackTestB");
            }

            GUI.enabled = true;
            GUILayout.EndArea();
        }

        private void ChangeScene(string sceneName)
        {
            SceneTransitionManager.Instance.ChangeScene(
                new SceneTransitionTestScene(sceneName, new SceneTransitionTestArg(++_number)));
        }
    }
}
