using System.Collections;

namespace GameBase.SceneTransition
{
    /// <summary>
    /// シーンのインターフェース。実装はゲーム側で行う。
    /// インスタンスは遷移履歴に保持され、戻る操作で再利用される。
    /// </summary>
    public interface IScene
    {
        /// <summary>
        /// シーンの識別子。読み込むUnityシーンの名前と一致させる。
        /// </summary>
        string SceneName { get; }

        /// <summary>
        /// このシーンに渡されたパラメータ。
        /// </summary>
        ISceneArg Arg { get; }

        /// <summary>
        /// シーンを開始するために必要なものを準備する。Unityシーンの読み込み後、フェードインの前に実行される。
        /// </summary>
        /// <returns>準備処理のコルーチン。</returns>
        IEnumerator Initialize();

        /// <summary>
        /// シーンを開始する。フェードインの終了後に実行される。
        /// </summary>
        void SceneStart();

        /// <summary>
        /// シーンを終了する。フェードアウトの終了後、Unityシーンが破棄される前に実行される。
        /// </summary>
        void SceneEnd();
    }
}
