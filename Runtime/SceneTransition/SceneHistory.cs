using System.Collections.Generic;

namespace GameBase.SceneTransition
{
    /// <summary>
    /// シーンの遷移履歴。現在のシーンは含まず、末尾が一つ前のシーンになる。
    /// </summary>
    public sealed class SceneHistory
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
        /// 現在の履歴を古い順の配列として複製する。
        /// </summary>
        /// <returns>履歴の複製。</returns>
        public IScene[] ToArray()
        {
            return _scenes.ToArray();
        }

        /// <summary>
        /// 履歴を指定した内容に置き換える。遷移の失敗時に、遷移前の履歴へ戻すために使う。
        /// </summary>
        /// <param name="scenes">古い順に並んだ履歴。</param>
        public void Restore(IEnumerable<IScene> scenes)
        {
            // 引数が現在の履歴そのものや、その遅延評価のクエリでも空にならないよう、先に複製する。
            var copy = new List<IScene>(scenes);
            _scenes.Clear();
            _scenes.AddRange(copy);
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
