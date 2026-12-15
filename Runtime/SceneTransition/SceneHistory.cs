using System.Collections.Generic;

namespace GameBase.SceneTransition
{
    /// <summary>
    /// シーンの遷移履歴。現在のシーンは含まず、末尾が一つ前のシーンになる。
    /// </summary>
    public class SceneHistory
    {
        private readonly List<IScene> _scenes = new List<IScene>();

        /// <summary>
        /// 古い順に並んだ履歴。
        /// </summary>
        public IReadOnlyList<IScene> Scenes => _scenes;

        /// <summary>
        /// 一つ前のシーン。履歴がない場合は <c>null</c>。
        /// </summary>
        public IScene Previous => _scenes.Count > 0 ? _scenes[_scenes.Count - 1] : null;

        /// <summary>
        /// 前進の遷移を記録する。遷移先と同じ名前のシーンが履歴や現在のシーンにある場合は、そこから現在のシーンまでを削除する。
        /// 遷移元が <see cref="IHistoryExcludedScene"/> の場合は、履歴に追加しない。
        /// </summary>
        /// <param name="current">遷移元のシーン。最初の遷移では <c>null</c>。</param>
        /// <param name="next">遷移先のシーン。</param>
        public void Record(IScene current, IScene next)
        {
            if (current != null && !(current is IHistoryExcludedScene))
            {
                _scenes.Add(current);
            }

            int index = _scenes.FindIndex(scene => scene.SceneName == next.SceneName);
            if (index >= 0)
            {
                _scenes.RemoveRange(index, _scenes.Count - index);
            }
        }

        /// <summary>
        /// 一つ前のシーンを履歴から取り出す。
        /// </summary>
        /// <returns>一つ前のシーン。履歴がない場合は <c>null</c>。</returns>
        public IScene Pop()
        {
            IScene previous = Previous;
            if (previous != null)
            {
                _scenes.RemoveAt(_scenes.Count - 1);
            }

            return previous;
        }

        /// <summary>
        /// 履歴をすべて削除する。
        /// </summary>
        public void Clear()
        {
            _scenes.Clear();
        }
    }
}
