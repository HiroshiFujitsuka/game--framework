using GameBase.SceneTransition;

namespace GameBase.Debug.SceneTransition
{
    /// <summary>
    /// 動作確認用シーンに渡すパラメータ。
    /// </summary>
    public sealed class SceneTransitionTestArg : ISceneArg
    {
        /// <summary>
        /// パラメータを生成する。
        /// </summary>
        /// <param name="number">何回目の前進遷移かを表す番号。</param>
        public SceneTransitionTestArg(int number)
        {
            Number = number;
        }

        /// <summary>
        /// 何回目の前進遷移かを表す番号。
        /// </summary>
        public int Number { get; }
    }
}
