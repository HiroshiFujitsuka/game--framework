namespace GameBase.SceneTransition
{
    /// <summary>
    /// 遷移履歴に追加しないシーンのインターフェース。ロード画面や演出など、戻り先にしないシーンに実装する。
    /// </summary>
    public interface IHistoryExcludedScene : IScene
    {
    }
}
