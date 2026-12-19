using System;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GameBase.Audio
{
    /// <summary>
    /// BGMのIDとAddressablesのクリップ参照を対応付けるカタログ。
    /// </summary>
    [CreateAssetMenu(fileName = "BgmCatalog", menuName = "GameBase/Audio/Bgm Catalog")]
    public sealed class BgmCatalog : ScriptableObject
    {
        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        /// <summary>
        /// 指定したIDのエントリーを返す。
        /// </summary>
        /// <param name="id">BGMのID。</param>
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
        /// BGMカタログの1件分のエントリー。
        /// </summary>
        [Serializable]
        public sealed class Entry
        {
            [SerializeField] private string _id;
            [SerializeField] private AssetReferenceT<AudioClip> _clip;
            [SerializeField, Range(0f, 1f)] private float _volume = 1f;

            /// <summary>
            /// BGMのID。
            /// </summary>
            public string Id
            {
                get { return _id; }
            }

            /// <summary>
            /// BGMのAudioClipへのAddressables参照。
            /// </summary>
            public AssetReferenceT<AudioClip> Clip
            {
                get { return _clip; }
            }

            /// <summary>
            /// 曲ごとの音量（0〜1）。
            /// </summary>
            public float Volume
            {
                get { return _volume; }
            }
        }
    }
}
