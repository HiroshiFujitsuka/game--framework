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

        /// <inheritdoc />
        public abstract string SceneName { get; }

        /// <inheritdoc />
        public ISceneArg Arg => _arg;

        /// <inheritdoc />
        public virtual IEnumerator Initialize()
        {
            _controller = CreateController(FindView());
            yield return _controller.Initialize(_arg);
        }

        /// <inheritdoc />
        public virtual void SceneStart()
        {
            _controller?.SceneStart();
        }

        /// <inheritdoc />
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
