using System;
using System.Collections;
using UnityEngine.SceneManagement;

namespace GameBase.SceneTransition
{
    /// <summary>
    /// <see cref="IScene"/> の基底クラス。Viewの取得と、コントローラーの生成・破棄を行う。
    /// </summary>
    /// <typeparam name="TArg">シーンに渡すパラメータの型。</typeparam>
    /// <typeparam name="TView">シーン上のオブジェクトを参照するViewの型。</typeparam>
    public abstract class SceneBase<TArg, TView> : IScene
        where TArg : ISceneArg
        where TView : SceneRootViewBase
    {
        private readonly TArg _arg;
        private ISceneController<TArg, TView> _controller;

        /// <summary>
        /// シーンを生成する。
        /// </summary>
        /// <param name="arg">シーンに渡すパラメータ。</param>
        protected SceneBase(TArg arg)
        {
            _arg = arg;
        }

        /// <summary>
        /// 読み込むUnityシーンの名前。遷移履歴での識別にも使う。
        /// </summary>
        public abstract string SceneName { get; }

        /// <summary>
        /// このシーンに渡されたパラメータ。
        /// </summary>
        public ISceneArg Arg => _arg;

        /// <summary>
        /// Viewを取得してコントローラーを生成し、コントローラーの初期化を実行する。
        /// </summary>
        public virtual IEnumerator Initialize()
        {
            _controller = CreateController(FindView());
            yield return _controller.Initialize(_arg);
        }

        /// <summary>
        /// コントローラーのシーン開始処理を実行する。
        /// </summary>
        public virtual void SceneStart()
        {
            _controller?.SceneStart();
        }

        /// <summary>
        /// コントローラーのシーン終了処理を実行し、コントローラーを破棄する。
        /// </summary>
        public virtual void SceneEnd()
        {
            _controller?.SceneEnd();
            _controller = null;
        }

        /// <summary>
        /// このシーンのコントローラーを生成する。
        /// </summary>
        /// <param name="view">読み込んだUnityシーン上のView。</param>
        /// <returns>生成したコントローラー。</returns>
        protected abstract ISceneController<TArg, TView> CreateController(TView view);

        private TView FindView()
        {
            Scene scene = SceneManager.GetSceneByName(SceneName);
            if (!scene.isLoaded)
            {
                throw new InvalidOperationException($"Unityシーン '{SceneName}' が読み込まれていません。");
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.TryGetComponent(out TView view))
                {
                    return view;
                }
            }

            throw new InvalidOperationException($"シーン '{SceneName}' のルートオブジェクトに {typeof(TView).Name} が配置されていません。");
        }
    }
}
