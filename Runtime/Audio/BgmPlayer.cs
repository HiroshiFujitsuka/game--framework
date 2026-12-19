using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace GameBase.Audio
{
    /// <summary>
    /// 2つのAudioSourceでBGMをクロスフェード再生するプレイヤー。
    /// 曲はAddressablesから再生のたびに読み込み、鳴り終えたら解放する。
    /// </summary>
    public sealed class BgmPlayer : MonoBehaviour
    {
        private const float MaxDeltaTime = 0.05f;

        private readonly Slot[] _slots = new Slot[2];

        private Slot _active;
        private Slot _fadingOut;
        private bool _fading;
        private float _fadeTime;
        private float _fadeElapsed;
        private float _volume = 1f;

        private Coroutine _loadCoroutine;
        private AsyncOperationHandle<AudioClip> _loadingHandle;
        private bool _hasLoadingHandle;
        private object _loadingKey;

        /// <summary>
        /// 全体のBGM音量（0〜1）。フェード中も即座に反映される。
        /// </summary>
        public float Volume
        {
            get { return _volume; }
            set
            {
                _volume = Mathf.Clamp01(value);
                ApplyVolumes();
            }
        }

        /// <summary>
        /// BGMを再生する。読み込みが終わるまで前の曲は鳴り続け、終わってからクロスフェードする。
        /// 同じ曲が再生中または読み込み中の場合は無視する。
        /// </summary>
        /// <param name="clipRef">曲のAddressables参照。</param>
        /// <param name="fadeTime">クロスフェードの秒数。</param>
        /// <param name="volume">曲ごとの音量（0〜1）。</param>
        public void Play(AssetReferenceT<AudioClip> clipRef, float fadeTime = 1f, float volume = 1f)
        {
            if (clipRef == null || !clipRef.RuntimeKeyIsValid())
            {
                throw new ArgumentException("BgmPlayer: 再生するクリップの参照が設定されていません。", nameof(clipRef));
            }

            ValidateFadeTime(fadeTime);

            object key = clipRef.RuntimeKey;
            if (_hasLoadingHandle && key.Equals(_loadingKey))
            {
                return;
            }

            if (_active != null && key.Equals(_active.Key))
            {
                return;
            }

            CancelLoading();

            _loadCoroutine = StartCoroutine(LoadAndPlay(clipRef, key, fadeTime, Mathf.Clamp01(volume)));
        }

        /// <summary>
        /// BGMをフェードアウトして停止する。読み込み中の曲があれば取り消す。
        /// </summary>
        /// <param name="fadeTime">フェードアウトの秒数。</param>
        public void Stop(float fadeTime = 1f)
        {
            ValidateFadeTime(fadeTime);
            CancelLoading();

            if (_active == null)
            {
                if (_fadingOut != null && fadeTime <= 0f)
                {
                    ReleaseSlot(_fadingOut);
                    _fadingOut = null;
                    _fading = false;
                }

                return;
            }

            BeginFade(null, fadeTime);
        }

        private void Awake()
        {
            for (var i = 0; i < _slots.Length; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.loop = true;
                source.spatialBlend = 0f;
                source.playOnAwake = false;
                _slots[i] = new Slot(source);
            }
        }

        private void Update()
        {
            if (_fading)
            {
                UpdateFade(Mathf.Min(Time.unscaledDeltaTime, MaxDeltaTime));
            }
        }

        private void OnDisable()
        {
            // 非アクティブになるとコルーチンが止まるため、読み込み中の曲も取り消す
            CancelLoading();
        }

        private void OnDestroy()
        {
            CancelLoading();

            for (var i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null)
                {
                    ReleaseSlot(_slots[i]);
                    Destroy(_slots[i].Source);
                }
            }
        }

        private static void ValidateFadeTime(float fadeTime)
        {
            if (float.IsNaN(fadeTime) || float.IsInfinity(fadeTime))
            {
                throw new ArgumentException("BgmPlayer: フェード時間が有限の値ではありません。", nameof(fadeTime));
            }
        }

        private IEnumerator LoadAndPlay(AssetReferenceT<AudioClip> clipRef, object key, float fadeTime, float volume)
        {
            _loadingKey = key;
            _loadingHandle = Addressables.LoadAssetAsync<AudioClip>(clipRef);
            _hasLoadingHandle = true;
            AsyncOperationHandle<AudioClip> handle = _loadingHandle;

            yield return handle;

            AudioClip clip = handle.Status == AsyncOperationStatus.Succeeded ? handle.Result : null;
            if (clip == null)
            {
                UnityEngine.Debug.LogError($"BgmPlayer: BGMの読み込みに失敗しました。key={key}", this);
                FinishLoadingWithoutPlay();
                yield break;
            }

            if (clip.loadState == AudioDataLoadState.Unloaded)
            {
                clip.LoadAudioData();
            }

            while (clip.loadState == AudioDataLoadState.Loading)
            {
                yield return null;
            }

            if (clip.loadState == AudioDataLoadState.Failed)
            {
                UnityEngine.Debug.LogError($"BgmPlayer: BGMの音声データの読み込みに失敗しました。key={key}", this);
                FinishLoadingWithoutPlay();
                yield break;
            }

            Slot slot = TakeFreeSlot();
            slot.Handle = handle;
            slot.HasHandle = true;
            slot.Key = key;
            slot.EntryVolume = volume;
            slot.Weight = 0f;
            slot.Source.clip = clip;
            slot.Source.loop = true;
            slot.Source.volume = 0f;
            slot.Source.Play();

            _hasLoadingHandle = false;
            _loadingKey = null;
            _loadCoroutine = null;

            BeginFade(slot, fadeTime);
        }

        /// <summary>
        /// 読み込み中の曲だけを取り消して解放する。再生中の曲には触れない。
        /// </summary>
        private void CancelLoading()
        {
            if (_loadCoroutine != null)
            {
                StopCoroutine(_loadCoroutine);
                _loadCoroutine = null;
            }

            FinishLoadingWithoutPlay();
        }

        private void FinishLoadingWithoutPlay()
        {
            if (_hasLoadingHandle)
            {
                Addressables.Release(_loadingHandle);
                _hasLoadingHandle = false;
            }

            _loadingKey = null;
            _loadCoroutine = null;
        }

        /// <summary>
        /// 新しい曲を載せるスロットを返す。クロスフェード中なら、打ち切るフェードアウト側のスロットを使う。
        /// </summary>
        private Slot TakeFreeSlot()
        {
            if (_fadingOut != null)
            {
                Slot cut = _fadingOut;
                _fadingOut = null;
                ReleaseSlot(cut);
                return cut;
            }

            return _slots[0] == _active ? _slots[1] : _slots[0];
        }

        private void BeginFade(Slot incoming, float fadeTime)
        {
            if (_fadingOut != null)
            {
                ReleaseSlot(_fadingOut);
                _fadingOut = null;
            }

            if (_active != null)
            {
                _active.FadeStartWeight = _active.Weight;
                _fadingOut = _active;
            }

            _active = incoming;
            _fadeTime = fadeTime;
            _fadeElapsed = 0f;
            _fading = true;

            UpdateFade(0f);
        }

        private void UpdateFade(float deltaTime)
        {
            _fadeElapsed += deltaTime;
            float t = _fadeTime <= 0f ? 1f : Mathf.Clamp01(_fadeElapsed / _fadeTime);
            float angle = t * Mathf.PI * 0.5f;

            if (_active != null)
            {
                _active.Weight = Mathf.Sin(angle);
            }

            if (_fadingOut != null)
            {
                _fadingOut.Weight = _fadingOut.FadeStartWeight * Mathf.Cos(angle);
            }

            if (t >= 1f)
            {
                if (_active != null)
                {
                    _active.Weight = 1f;
                }

                if (_fadingOut != null)
                {
                    ReleaseSlot(_fadingOut);
                    _fadingOut = null;
                }

                _fading = false;
            }

            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            ApplyVolume(_active);
            ApplyVolume(_fadingOut);
        }

        private void ApplyVolume(Slot slot)
        {
            if (slot != null)
            {
                slot.Source.volume = slot.Weight * slot.EntryVolume * _volume;
            }
        }

        private static void ReleaseSlot(Slot slot)
        {
            slot.Source.Stop();
            slot.Source.clip = null;

            if (slot.HasHandle)
            {
                Addressables.Release(slot.Handle);
                slot.HasHandle = false;
            }

            slot.Key = null;
            slot.Weight = 0f;
            slot.FadeStartWeight = 0f;
        }

        /// <summary>
        /// AudioSource1つ分の再生状態とAddressablesのハンドル。
        /// </summary>
        private sealed class Slot
        {
            public Slot(AudioSource source)
            {
                Source = source;
            }

            public AudioSource Source { get; }

            public AsyncOperationHandle<AudioClip> Handle { get; set; }

            public bool HasHandle { get; set; }

            public object Key { get; set; }

            public float EntryVolume { get; set; }

            public float Weight { get; set; }

            public float FadeStartWeight { get; set; }
        }
    }
}
