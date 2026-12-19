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
    public sealed class SceneTransitionManager : MonoBehaviour
    {
        private static SceneTransitionManager s_instance;

        private readonly SceneHistory _history = new SceneHistory();
        private ISceneFader _fader;
        private Scene _loadedScene;
        private SceneTransitionStage _stage;
        private IScene _endedScene;
        private bool _isNotifying;
        private Stack<IEnumerator> _runningStack;

        /// <summary>
        /// シーン遷移の途中で例外が発生したときに通知される。
        /// 通知の時点で画面は元に戻り、遷移中の状態も解除されているので、ハンドラーの中で <see cref="ChangeScene"/> を呼んで別のシーンへ遷移できる。
        /// 遷移先を現在のシーンに切り替えた後の失敗では、失敗した遷移先が <see cref="CurrentScene"/> のままになっている。
        /// </summary>
        public event Action<SceneTransitionError> TransitionFailed;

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
        /// <returns>遷移を開始した場合は <c>true</c>。遷移中の場合は <c>false</c>。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="next"/> が <c>null</c>。</exception>
        /// <exception cref="ArgumentException">遷移先のUnityシーンを読み込めない（Build ProfilesのScene Listに無い）。</exception>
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

            IScene[] snapshot = _history.ToArray();
            _history.Record(CurrentScene, next);
            StartCoroutine(RunTransition(next, snapshot));
            return true;
        }

        /// <summary>
        /// 一つ前のシーンへ戻る。履歴のシーンは、遷移時と同じパラメータで初期化し直される。
        /// </summary>
        /// <returns>遷移を開始した場合は <c>true</c>。</returns>
        /// <exception cref="ArgumentException">戻り先のUnityシーンを読み込めない（Build ProfilesのScene Listに無い）。</exception>
        public bool Back()
        {
            if (!CanGoBack || !CanTransitionTo(_history.Previous))
            {
                return false;
            }

            IScene[] snapshot = _history.ToArray();
            StartCoroutine(RunTransition(_history.Pop(), snapshot));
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
            // 遷移の途中で破棄された場合、Unityは入れ子のコルーチンを破棄しないので、ここで後始末（finally）を実行する。
            if (_runningStack != null)
            {
                DisposeAll(_runningStack);
                _runningStack = null;
            }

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
                throw new ArgumentException($"シーン '{next.SceneName}' を読み込めません。Build ProfilesのScene Listを確認してください。", nameof(next));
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

        /// <summary>
        /// 遷移を実行する。途中で例外が発生した場合は、遷移中の状態を解除して次の遷移を受け付けられるようにする。
        /// 入れ子のコルーチンも自前で進めることで、どの段階の例外も捕捉する。
        /// </summary>
        /// <param name="next">遷移先のシーン。</param>
        /// <param name="historySnapshot">遷移を始める前の履歴。</param>
        private IEnumerator RunTransition(IScene next, IScene[] historySnapshot)
        {
            IScene before = CurrentScene;

            // 失敗の通知のハンドラーの中で始めた遷移かどうか。その遷移が失敗しても通知しない（通知の繰り返しを防ぐ）。
            bool startedByFailureHandler = _isNotifying;
            var stack = new Stack<IEnumerator>();
            stack.Push(TransitionSteps(next));
            _runningStack = stack;

            while (stack.Count > 0)
            {
                IEnumerator top = stack.Peek();
                bool moved = false;
                bool failed = false;
                SceneTransitionError error = null;

                try
                {
                    moved = top.MoveNext();
                }
                catch (Exception exception)
                {
                    UnityEngine.Debug.LogException(exception);
                    error = new SceneTransitionError(exception, _stage, before, next);
                    failed = true;
                }

                if (failed)
                {
                    // 現在のシーンが切り替わる前の失敗なら、履歴も遷移前に戻す。
                    if (ReferenceEquals(CurrentScene, before))
                    {
                        _history.Restore(historySnapshot);
                    }

                    // 途中で止めたコルーチンの後始末（finally）を実行する。
                    DisposeAll(stack);

                    // 画面を隠したままにしないため、フェードインを試みてから遷移中の状態を解除する。
                    // FadeIn() の呼び出し自体が例外を投げても、遷移中の状態の解除と通知は必ず行う。
                    // 復帰用のフェードインも、完了時と、実行中にマネージャーが破棄された場合に破棄できるよう、スタックで管理する。
                    IEnumerator fadeIn = CreateRecoveryFadeIn();
                    if (fadeIn != null)
                    {
                        stack.Push(fadeIn);
                        while (MoveNextSafely(fadeIn))
                        {
                            yield return fadeIn.Current;
                        }

                        DisposeAll(stack);
                    }

                    _runningStack = null;

                    IsTransitioning = false;
                    if (startedByFailureHandler)
                    {
                        UnityEngine.Debug.LogError("失敗の通知の中で始めた遷移も失敗したため、通知を省略しました。");
                    }
                    else
                    {
                        NotifyFailure(error);
                    }

                    yield break;
                }

                if (!moved)
                {
                    // 最後まで進めたコルーチンも破棄する。IDisposable を実装した独自のコルーチンは、MoveNext が false でも破棄されるとは限らない。
                    DisposeSafely(stack.Pop());
                }
                else if (top.Current is IEnumerator nested)
                {
                    stack.Push(nested);
                }
                else
                {
                    yield return top.Current;
                }
            }

            // SceneStartの中で次の遷移を始められるため、その前に参照を外す（次の遷移が自分の参照を設定する）。
            _runningStack = null;

            // 遷移は完了している。SceneStartの例外は遷移の失敗として扱わず、ログに出すだけにする。
            // SceneStartの中で次の遷移を始められるため、ここで遷移中の状態や通知には触れない。
            try
            {
                next.SceneStart();
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
            }
        }

        private void NotifyFailure(SceneTransitionError error)
        {
            Action<SceneTransitionError> handlers = TransitionFailed;
            if (handlers == null)
            {
                return;
            }

            // 購読者の例外で他の購読者への通知や、マネージャーの状態を壊さない。
            _isNotifying = true;
            try
            {
                foreach (Action<SceneTransitionError> handler in handlers.GetInvocationList())
                {
                    try
                    {
                        handler(error);
                    }
                    catch (Exception exception)
                    {
                        UnityEngine.Debug.LogException(exception);
                    }
                }
            }
            finally
            {
                _isNotifying = false;
            }
        }

        private IEnumerator CreateRecoveryFadeIn()
        {
            if (_fader == null)
            {
                return null;
            }

            try
            {
                return _fader.FadeIn();
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
                return null;
            }
        }

        private static void DisposeAll(Stack<IEnumerator> stack)
        {
            while (stack.Count > 0)
            {
                DisposeSafely(stack.Pop());
            }
        }

        private static void DisposeSafely(IEnumerator routine)
        {
            try
            {
                (routine as IDisposable)?.Dispose();
            }
            catch (Exception exception)
            {
                // 1つの後始末の失敗で、残りの後始末を止めない。
                UnityEngine.Debug.LogException(exception);
            }
        }

        private static bool MoveNextSafely(IEnumerator routine)
        {
            try
            {
                return routine.MoveNext();
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
                return false;
            }
        }

        private IEnumerator TransitionSteps(IScene next)
        {
            IsTransitioning = true;
            _stage = SceneTransitionStage.FadeOut;

            if (_fader != null)
            {
                yield return _fader.FadeOut();
            }

            // SceneEndは1つのシーンにつき1回だけ呼ぶ。失敗した場合も、再試行や強制遷移で同じ処理を繰り返さない。
            _stage = SceneTransitionStage.SceneEnd;
            IScene current = CurrentScene;
            if (current != null && !ReferenceEquals(_endedScene, current))
            {
                _endedScene = current;
                current.SceneEnd();
            }

            CurrentScene = next;
            _endedScene = null;

            // 直前に読み込んだUnityシーンだけを先に破棄し、未使用になったリソースを解放してから、遷移先を加算で読み込む。
            // 遷移を呼び出したシーンなどは常駐する。
            _stage = SceneTransitionStage.LoadScene;
            Scene previous = _loadedScene;
            _loadedScene = default;
            if (previous.IsValid())
            {
                yield return SceneManager.UnloadSceneAsync(previous);
            }

            yield return Resources.UnloadUnusedAssets();

            yield return SceneManager.LoadSceneAsync(next.SceneName, LoadSceneMode.Additive);
            _loadedScene = FindLoadedScene(next.SceneName, default);

            _stage = SceneTransitionStage.Initialize;
            yield return next.Initialize();

            _stage = SceneTransitionStage.FadeIn;
            if (_fader != null)
            {
                yield return _fader.FadeIn();
            }

            IsTransitioning = false;
        }
    }
}
