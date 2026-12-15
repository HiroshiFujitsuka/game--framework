using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameBase.SceneTransition
{
    /// <summary>
    /// シーン遷移と遷移履歴を管理するシングルトン。
    /// </summary>
    public class SceneTransitionManager : MonoBehaviour
    {
        private static SceneTransitionManager s_instance;

        private readonly SceneHistory _history = new SceneHistory();
        private ISceneFader _fader;
        private Scene _loadedScene;

        /// <summary>
        /// 唯一のインスタンス。存在しない場合は生成する。
        /// </summary>
        public static SceneTransitionManager Instance
        {
            get
            {
                if (s_instance == null)
                {
                    // AddComponentの中で呼ばれるAwakeがs_instanceを設定する。
                    new GameObject(nameof(SceneTransitionManager)).AddComponent<SceneTransitionManager>();
                }

                return s_instance;
            }
        }

        /// <summary>
        /// 現在のシーン。最初の遷移の前は <c>null</c>。
        /// </summary>
        public IScene CurrentScene { get; private set; }

        /// <summary>
        /// 古い順に並んだ遷移履歴。現在のシーンは含まない。
        /// </summary>
        public IReadOnlyList<IScene> History => _history.Scenes;

        /// <summary>
        /// 遷移の処理中かどうか。
        /// </summary>
        public bool IsTransitioning { get; private set; }

        /// <summary>
        /// 一つ前のシーンに戻れるかどうか。
        /// </summary>
        public bool CanGoBack => !IsTransitioning && _history.Previous != null;

        /// <summary>
        /// 指定したシーンへ遷移する。
        /// </summary>
        /// <param name="next">遷移先のシーン。</param>
        /// <returns>遷移を開始した場合は <c>true</c>。遷移中や、Unityシーンを読み込めない場合は <c>false</c>。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="next"/> が <c>null</c>。</exception>
        public bool ChangeScene(IScene next)
        {
            if (next == null)
            {
                throw new ArgumentNullException(nameof(next));
            }

            if (!CanTransitionTo(next))
            {
                return false;
            }

            _history.Record(CurrentScene, next);
            StartCoroutine(Transition(next));
            return true;
        }

        /// <summary>
        /// 一つ前のシーンへ戻る。履歴のシーンは、遷移時と同じパラメータで初期化し直される。
        /// </summary>
        /// <returns>遷移を開始した場合は <c>true</c>。</returns>
        public bool Back()
        {
            if (!CanGoBack || !CanTransitionTo(_history.Previous))
            {
                return false;
            }

            StartCoroutine(Transition(_history.Pop()));
            return true;
        }

        /// <summary>
        /// 遷移履歴をすべて削除する。
        /// </summary>
        public void ClearHistory()
        {
            _history.Clear();
        }

        /// <summary>
        /// フェード演出を設定する。設定しない場合は演出なしで遷移する。
        /// </summary>
        /// <param name="fader">使用するフェーダー。シーンをまたいで破棄されないものを指定する。</param>
        /// <exception cref="ArgumentNullException"><paramref name="fader"/> が <c>null</c>。</exception>
        /// <exception cref="InvalidOperationException">遷移中に呼び出した。</exception>
        public void SetFader(ISceneFader fader)
        {
            if (IsTransitioning)
            {
                throw new InvalidOperationException("遷移中はフェーダーを差し替えられません。");
            }

            _fader = fader ?? throw new ArgumentNullException(nameof(fader));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_instance = null;
        }

        private void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }

            s_instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (s_instance == this)
            {
                s_instance = null;
            }
        }

        private bool CanTransitionTo(IScene next)
        {
            if (IsTransitioning)
            {
                UnityEngine.Debug.LogWarning($"遷移中のため、'{next.SceneName}' への遷移を無視しました。");
                return false;
            }

            if (!Application.CanStreamedLevelBeLoaded(next.SceneName))
            {
                UnityEngine.Debug.LogError($"シーン '{next.SceneName}' を読み込めません。Build ProfilesのScene Listを確認してください。");
                return false;
            }

            return true;
        }

        private static Scene FindLoadedScene(string sceneName, Scene exclude)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.name == sceneName && scene != exclude)
                {
                    return scene;
                }
            }

            return default;
        }

        private IEnumerator Transition(IScene next)
        {
            IsTransitioning = true;

            if (_fader != null)
            {
                yield return _fader.FadeOut();
            }

            CurrentScene?.SceneEnd();
            CurrentScene = next;

            // 加算で読み込み、直前に読み込んだUnityシーンだけを破棄する。遷移を呼び出したシーンなどは常駐する。
            Scene previous = _loadedScene;
            yield return SceneManager.LoadSceneAsync(next.SceneName, LoadSceneMode.Additive);
            _loadedScene = FindLoadedScene(next.SceneName, previous);

            if (previous.IsValid())
            {
                yield return SceneManager.UnloadSceneAsync(previous);
            }

            yield return next.Initialize();

            if (_fader != null)
            {
                yield return _fader.FadeIn();
            }

            IsTransitioning = false;
            next.SceneStart();
        }
    }
}
