using System.Collections;
using GameBase.SceneTransition;

namespace GameBase.Debug.SceneTransition
{
    /// <summary>
    /// 動作確認用シーンのコントローラー。各処理の実行をログに出力する。
    /// </summary>
    public sealed class SceneTransitionTestController : SceneControllerBase<SceneTransitionTestArg, SceneTransitionTestView>
    {
        /// <summary>
        /// コントローラーを生成する。
        /// </summary>
        /// <param name="view">操作対象のView。</param>
        public SceneTransitionTestController(SceneTransitionTestView view)
            : base(view)
        {
        }

        /// <summary>
        /// 表示するメッセージを設定する。
        /// </summary>
        public override IEnumerator Initialize(SceneTransitionTestArg arg)
        {
            View.Message = $"{View.gameObject.scene.name} (No.{arg.Number})";
            UnityEngine.Debug.Log($"Initialize: {View.Message}");
            yield break;
        }

        /// <summary>
        /// シーンの開始をログに出力する。
        /// </summary>
        public override void SceneStart()
        {
            UnityEngine.Debug.Log($"SceneStart: {View.Message}");
        }

        /// <summary>
        /// シーンの終了をログに出力する。
        /// </summary>
        public override void SceneEnd()
        {
            UnityEngine.Debug.Log($"SceneEnd: {View.Message}");
        }
    }
}
