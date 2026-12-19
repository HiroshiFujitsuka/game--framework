using System;
using UnityEngine;

namespace GameBase.Audio
{
    /// <summary>
    /// SEのIDとAudioClipを対応付けるカタログ。
    /// </summary>
    [CreateAssetMenu(fileName = "SeCatalog", menuName = "GameBase/Audio/Se Catalog")]
    public sealed class SeCatalog : ScriptableObject
    {
        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        /// <summary>
        /// 指定したIDのエントリーを返す。
        /// </summary>
        /// <param name="id">SEのID。</param>
        /// <returns>見つかったエントリー。見つからない場合は null。</returns>
        public Entry Find(string id)
        {
            for (var i = 0; i < _entries.Length; i++)
            {
                if (string.Equals(_entries[i].Id, id, StringComparison.Ordinal))
                {
                    return _entries[i];
                }
            }

            return null;
        }

        /// <summary>
        /// SEカタログの1件分のエントリー。
        /// </summary>
        [Serializable]
        public sealed class Entry
        {
            [SerializeField] private string _id;
            [SerializeField] private AudioClip _clip;
            [SerializeField, Range(0f, 1f)] private float _volume = 1f;

            /// <summary>
            /// SEのID。
            /// </summary>
            public string Id
            {
                get { return _id; }
            }

            /// <summary>
            /// SEのAudioClip。
            /// </summary>
            public AudioClip Clip
            {
                get { return _clip; }
            }

            /// <summary>
            /// SEごとの音量（0〜1）。
            /// </summary>
            public float Volume
            {
                get { return _volume; }
            }
        }
    }
}
