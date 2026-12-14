using System.Collections;

namespace GameBase.SceneTransition
{
    /// <summary>
    /// シーン遷移時の画面の隠蔽演出のインターフェース。
    /// </summary>
    public interface ISceneFader
    {
        /// <summary>
        /// フェードアウトして画面を隠す。
        /// </summary>
        /// <returns>演出のコルーチン。</returns>
        IEnumerator FadeOut();

        /// <summary>
        /// フェードインして画面を表示する。
        /// </summary>
        /// <returns>演出のコルーチン。</returns>
        IEnumerator FadeIn();
    }
}
