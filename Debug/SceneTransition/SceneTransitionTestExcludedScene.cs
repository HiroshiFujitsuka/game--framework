using GameBase.SceneTransition;

namespace GameBase.Debug.SceneTransition
{
    /// <summary>
    /// 遷移履歴に追加されない動作確認用シーン。
    /// </summary>
    public sealed class SceneTransitionTestExcludedScene : SceneTransitionTestScene, IHistoryExcludedScene
    {
        /// <summary>
        /// シーンを生成する。
        /// </summary>
        /// <param name="sceneName">読み込むUnityシーンの名前。</param>
        /// <param name="arg">シーンに渡すパラメータ。</param>
        public SceneTransitionTestExcludedScene(string sceneName, SceneTransitionTestArg arg)
            : base(sceneName, arg)
        {
        }
    }
}
