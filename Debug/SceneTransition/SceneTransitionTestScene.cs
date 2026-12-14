using GameBase.SceneTransition;

namespace GameBase.Debug.SceneTransition
{
    /// <summary>
    /// 動作確認用シーン。
    /// </summary>
    public class SceneTransitionTestScene : SceneBase<SceneTransitionTestArg, SceneTransitionTestView>
    {
        /// <summary>
        /// シーンを生成する。
        /// </summary>
        /// <param name="sceneName">読み込むUnityシーンの名前。</param>
        /// <param name="arg">シーンに渡すパラメータ。</param>
        public SceneTransitionTestScene(string sceneName, SceneTransitionTestArg arg)
            : base(arg)
        {
            SceneName = sceneName;
        }

        /// <inheritdoc />
        public override string SceneName { get; }

        /// <inheritdoc />
        protected override ISceneController<SceneTransitionTestArg, SceneTransitionTestView> CreateController(SceneTransitionTestView view)
        {
            return new SceneTransitionTestController(view);
        }
    }
}
