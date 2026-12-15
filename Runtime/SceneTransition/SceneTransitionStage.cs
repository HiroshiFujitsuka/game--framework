namespace GameBase.SceneTransition
{
    /// <summary>
    /// シーン遷移の段階。遷移の失敗時に、どこで失敗したかを表す。
    /// </summary>
    public enum SceneTransitionStage
    {
        /// <summary>
        /// フェードアウト。
        /// </summary>
        FadeOut,

        /// <summary>
        /// 現在のシーンの終了処理。
        /// </summary>
        SceneEnd,

        /// <summary>
        /// Unityシーンの読み込みと破棄。
        /// </summary>
        LoadScene,

        /// <summary>
        /// 遷移先のシーンの初期化。
        /// </summary>
        Initialize,

        /// <summary>
        /// フェードイン。
        /// </summary>
        FadeIn,

        /// <summary>
        /// 遷移先のシーンの開始処理。
        /// </summary>
        SceneStart,
    }
}
