using System.Collections;
using GameBase.SceneTransition;

namespace GameBase.Debug.SceneTransition
{
    /// <summary>
    /// 動作確認用シーンのコントローラー。各処理の実行をログに出力する。
    /// </summary>
    public class SceneTransitionTestController : SceneControllerBase<SceneTransitionTestArg, SceneTransitionTestView>
    {
        /// <summary>
        /// コントローラーを生成する。
        /// </summary>
        /// <param name="view">操作対象のView。</param>
        public SceneTransitionTestController(SceneTransitionTestView view)
            : base(view)
        {
        }

        /// <inheritdoc />
        public override IEnumerator Initialize(SceneTransitionTestArg arg)
        {
            View.Message = $"{View.gameObject.scene.name} (No.{arg.Number})";
            UnityEngine.Debug.Log($"Initialize: {View.Message}");
            yield break;
        }

        /// <inheritdoc />
        public override void SceneStart()
        {
            UnityEngine.Debug.Log($"SceneStart: {View.Message}");
        }

        /// <inheritdoc />
        public override void SceneEnd()
        {
            UnityEngine.Debug.Log($"SceneEnd: {View.Message}");
        }
    }
}
