using UnityEngine;

namespace GameBase.Audio
{
    /// <summary>
    /// サウンド機能の入口となる、配置型のシングルトン。
    /// 破棄されない常駐シーンに1つだけ置く。
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class Sound : MonoBehaviour
    {
        [SerializeField] private BgmPlayer _bgmPlayer;
        [SerializeField] private SePlayer _sePlayer;

        private readonly BgmLibrary _bgmCatalogs = new BgmLibrary();
        private readonly SeLibrary _seCatalogs = new SeLibrary();

        /// <summary>
        /// 現在のインスタンス。存在しない場合は null。
        /// </summary>
        public static Sound Instance { get; private set; }

        /// <summary>
        /// 全体のBGM音量（0〜1）。
        /// </summary>
        public static float BgmVolume
        {
            get { return Instance != null ? Instance._bgmPlayer.Volume : 0f; }
            set
            {
                if (HasInstance("BgmVolume"))
                {
                    Instance._bgmPlayer.Volume = value;
                }
            }
        }

        /// <summary>
        /// 全体のSE音量（0〜1）。
        /// </summary>
        public static float SeVolume
        {
            get { return Instance != null ? Instance._sePlayer.Volume : 0f; }
            set
            {
                if (HasInstance("SeVolume"))
                {
                    Instance._sePlayer.Volume = value;
                }
            }
        }

        internal BgmLibrary BgmCatalogs
        {
            get { return _bgmCatalogs; }
        }

        internal SeLibrary SeCatalogs
        {
            get { return _seCatalogs; }
        }

        /// <summary>
        /// カタログのIDでBGMを再生する。
        /// </summary>
        /// <param name="id">BGMのID。</param>
        /// <param name="fadeTime">クロスフェードの秒数。</param>
        public static void PlayBgm(string id, float fadeTime = 1f)
        {
            if (!HasInstance("PlayBgm"))
            {
                return;
            }

            BgmCatalog.Entry entry = Instance._bgmCatalogs.Find(id);
            if (entry == null)
            {
                UnityEngine.Debug.LogWarning($"Sound: BGM '{id}' がカタログに見つかりません。");
                return;
            }

            Instance._bgmPlayer.Play(entry.Clip, fadeTime, entry.Volume);
        }

        /// <summary>
        /// BGMをフェードアウトして停止する。
        /// </summary>
        /// <param name="fadeTime">フェードアウトの秒数。</param>
        public static void StopBgm(float fadeTime = 1f)
        {
            if (HasInstance("StopBgm"))
            {
                Instance._bgmPlayer.Stop(fadeTime);
            }
        }

        /// <summary>
        /// カタログのIDでSEを2D再生する。
        /// </summary>
        /// <param name="id">SEのID。</param>
        /// <param name="pitch">ピッチ。</param>
        /// <param name="priority">優先度。大きいほど優先される。</param>
        /// <returns>再生したSEのハンドル。再生しなかった場合は default。</returns>
        public static SeHandle PlaySe(string id, float pitch = 1f, int priority = 0)
        {
            SeCatalog.Entry entry = FindSe("PlaySe", id);
            return entry == null ? default : Instance._sePlayer.Play(entry.Clip, entry.Volume, pitch, priority);
        }

        /// <summary>
        /// カタログのIDでSEを指定位置から3D再生する。
        /// </summary>
        /// <param name="id">SEのID。</param>
        /// <param name="position">再生位置（ワールド座標）。</param>
        /// <param name="pitch">ピッチ。</param>
        /// <param name="priority">優先度。大きいほど優先される。</param>
        /// <returns>再生したSEのハンドル。再生しなかった場合は default。</returns>
        public static SeHandle PlaySeAt(string id, Vector3 position, float pitch = 1f, int priority = 0)
        {
            SeCatalog.Entry entry = FindSe("PlaySeAt", id);
            return entry == null ? default : Instance._sePlayer.PlayAt(entry.Clip, position, entry.Volume, pitch, priority);
        }

        /// <summary>
        /// カタログのIDでSEを2Dでループ再生する。止めるには <see cref="StopSe"/> を呼ぶ。
        /// </summary>
        /// <param name="id">SEのID。</param>
        /// <param name="priority">優先度。大きいほど優先される。</param>
        /// <returns>再生したSEのハンドル。再生しなかった場合は default。</returns>
        public static SeHandle PlaySeLoop(string id, int priority = 0)
        {
            SeCatalog.Entry entry = FindSe("PlaySeLoop", id);
            return entry == null ? default : Instance._sePlayer.PlayLoop(entry.Clip, entry.Volume, priority);
        }

        /// <summary>
        /// ハンドルが指すSEを止める。
        /// </summary>
        /// <param name="handle">止めるSEのハンドル。</param>
        public static void StopSe(SeHandle handle)
        {
            if (HasInstance("StopSe"))
            {
                Instance._sePlayer.Stop(handle);
            }
        }

        /// <summary>
        /// 再生中のSEをすべて止める。
        /// </summary>
        public static void StopAllSe()
        {
            if (HasInstance("StopAllSe"))
            {
                Instance._sePlayer.StopAll();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private static bool HasInstance(string caller)
        {
            if (Instance != null)
            {
                return true;
            }

            UnityEngine.Debug.LogWarning($"Sound: Sound が存在しないため {caller} を無視しました。");
            return false;
        }

        private static SeCatalog.Entry FindSe(string caller, string id)
        {
            if (!HasInstance(caller))
            {
                return null;
            }

            SeCatalog.Entry entry = Instance._seCatalogs.Find(id);
            if (entry == null)
            {
                UnityEngine.Debug.LogWarning($"Sound: SE '{id}' がカタログに見つかりません。");
            }

            return entry;
        }

        private void Awake()
        {
            if (Instance != null)
            {
                UnityEngine.Debug.LogError("Sound: すでにインスタンスが存在するため、重複したオブジェクトを破棄します。", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
