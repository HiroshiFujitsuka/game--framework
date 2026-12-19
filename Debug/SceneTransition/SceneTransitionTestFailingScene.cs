using System;
using System.Collections;

namespace GameBase.Debug.SceneTransition
{
    /// <summary>
    /// 初期化で例外を起こす動作確認用シーン。遷移の失敗通知の確認に使う。
    /// </summary>
    public sealed class SceneTransitionTestFailingScene : SceneTransitionTestScene
    {
        /// <summary>
        /// シーンを生成する。
        /// </summary>
        /// <param name="sceneName">読み込むUnityシーンの名前。</param>
        /// <param name="arg">シーンに渡すパラメータ。</param>
        public SceneTransitionTestFailingScene(string sceneName, SceneTransitionTestArg arg)
            : base(sceneName, arg)
        {
        }

        /// <summary>
        /// 初期化の途中で例外を発生させる。
        /// </summary>
        public override IEnumerator Initialize()
        {
            yield return null;
            throw new InvalidOperationException("動作確認用に初期化を失敗させました。");
        }
    }
}
