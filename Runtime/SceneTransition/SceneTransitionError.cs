using System;

namespace GameBase.SceneTransition
{
    /// <summary>
    /// シーン遷移の失敗の内容。<see cref="SceneTransitionManager.TransitionFailed"/> で通知される。
    /// </summary>
    public sealed class SceneTransitionError
    {
        /// <summary>
        /// 失敗の内容を生成する。
        /// </summary>
        /// <param name="exception">発生した例外。</param>
        /// <param name="stage">失敗した段階。</param>
        /// <param name="fromScene">遷移元のシーン。最初の遷移では <c>null</c>。</param>
        /// <param name="toScene">遷移先のシーン。</param>
        public SceneTransitionError(Exception exception, SceneTransitionStage stage, IScene fromScene, IScene toScene)
        {
            Exception = exception;
            Stage = stage;
            FromScene = fromScene;
            ToScene = toScene;
        }

        /// <summary>
        /// 発生した例外。
        /// </summary>
        public Exception Exception { get; }

        /// <summary>
        /// 失敗した段階。
        /// </summary>
        public SceneTransitionStage Stage { get; }

        /// <summary>
        /// 遷移元のシーン。最初の遷移では <c>null</c>。
        /// </summary>
        public IScene FromScene { get; }

        /// <summary>
        /// 遷移先のシーン。
        /// </summary>
        public IScene ToScene { get; }
    }
}
