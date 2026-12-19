using GameBase.SceneTransition;

namespace GameBase.Debug.SceneTransition
{
    /// <summary>
    /// 動作確認用シーンのView。
    /// </summary>
    public sealed class SceneTransitionTestView : SceneRootViewBase
    {
        /// <summary>
        /// 画面に表示する文字列。
        /// </summary>
        public string Message { get; set; }
    }
}
