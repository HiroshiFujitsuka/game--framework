using System.Collections;

namespace GameBase.SceneTransition
{
    /// <summary>
    /// シーンの進行を担当するコントローラーのインターフェース。
    /// </summary>
    /// <typeparam name="TArg">シーンに渡すパラメータの型。</typeparam>
    /// <typeparam name="TView">シーン上のオブジェクトを参照するViewの型。</typeparam>
    public interface ISceneController<TArg, TView>
        where TArg : ISceneArg
        where TView : SceneRootViewBase
    {
        /// <summary>
        /// シーンの表示に必要な処理を行う。
        /// </summary>
        /// <param name="arg">遷移元から渡されたパラメータ。</param>
        /// <returns>初期化処理のコルーチン。</returns>
        IEnumerator Initialize(TArg arg);

        /// <summary>
        /// フェードが明けた後に実行する処理を行う。
        /// </summary>
        void SceneStart();

        /// <summary>
        /// 破棄などの終了処理を行う。
        /// </summary>
        void SceneEnd();
    }
}
