using System.Collections;

namespace GameBase.SceneTransition
{
    /// <summary>
    /// シーンコントローラーの基底クラス。コンストラクタでViewを受け取る。
    /// </summary>
    /// <typeparam name="TArg">シーンに渡すパラメータの型。</typeparam>
    /// <typeparam name="TView">シーン上のオブジェクトを参照するViewの型。</typeparam>
    public abstract class SceneControllerBase<TArg, TView> : ISceneController<TArg, TView>
        where TArg : ISceneArg
        where TView : SceneRootViewBase
    {
        /// <summary>
        /// コントローラーを生成する。
        /// </summary>
        /// <param name="view">操作対象のView。</param>
        protected SceneControllerBase(TView view)
        {
            View = view;
        }

        /// <summary>
        /// 操作対象のView。
        /// </summary>
        protected TView View { get; }

        /// <inheritdoc />
        public abstract IEnumerator Initialize(TArg arg);

        /// <inheritdoc />
        public virtual void SceneStart()
        {
        }

        /// <inheritdoc />
        public virtual void SceneEnd()
        {
        }
    }
}
