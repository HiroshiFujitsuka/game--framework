using System;
using UnityEngine;

namespace GameBase.Audio
{
    /// <summary>
    /// AudioSourceのプールでSEを再生するプレイヤー。
    /// 鳴り終えたチャンネルのクリップ参照は、終了予定時刻に達したときだけ走査して外す。
    /// </summary>
    public sealed class SePlayer : MonoBehaviour
    {
        private const float RecheckDelay = 0.1f;
        private const float MinPitch = 0.01f;
        private const int RecentCapacity = 64;

        [SerializeField] private AudioSource _channelPrefab;
        [SerializeField, Min(1)] private int _channelCount = 16;
        [SerializeField, Min(1)] private int _maxPerClip = 3;
        [SerializeField, Min(0f)] private float _minInterval = 0.05f;

        private AudioSource[] _sources;
        private AudioClip[] _clips;
        private float[] _volumes;
        private float[] _startTimes;
        private float[] _endTimes;
        private int[] _priorities;
        private int[] _versions;
        private bool[] _loops;
        private bool[] _inUse;

        private int[] _recentIds;
        private float[] _recentTimes;

        private float _nextCheckTime = float.MaxValue;
        private float _volume = 1f;

        /// <summary>
        /// 全体のSE音量（0〜1）。再生中のSEにも反映される。
        /// </summary>
        public float Volume
        {
            get { return _volume; }
            set
            {
                _volume = Mathf.Clamp01(value);
                if (_sources == null)
                {
                    return;
                }

                for (var i = 0; i < _sources.Length; i++)
                {
                    if (_inUse[i])
                    {
                        _sources[i].volume = _volumes[i] * _volume;
                    }
                }
            }
        }

        /// <summary>
        /// SEを2Dで再生する。
        /// </summary>
        /// <param name="clip">再生するクリップ。</param>
        /// <param name="volume">このSEの音量（0〜1）。</param>
        /// <param name="pitch">ピッチ。</param>
        /// <param name="priority">優先度。大きいほど優先される。</param>
        /// <returns>再生したSEのハンドル。再生しなかった場合は default。</returns>
        public SeHandle Play(AudioClip clip, float volume = 1f, float pitch = 1f, int priority = 0)
        {
            return PlayInternal(clip, volume, pitch, priority, false, 0f, Vector3.zero, false);
        }

        /// <summary>
        /// SEを3Dで再生する。
        /// </summary>
        /// <param name="clip">再生するクリップ。</param>
        /// <param name="position">再生位置（ワールド座標）。</param>
        /// <param name="volume">このSEの音量（0〜1）。</param>
        /// <param name="pitch">ピッチ。</param>
        /// <param name="priority">優先度。大きいほど優先される。</param>
        /// <returns>再生したSEのハンドル。再生しなかった場合は default。</returns>
        public SeHandle PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f, int priority = 0)
        {
            return PlayInternal(clip, volume, pitch, priority, false, 1f, position, true);
        }

        /// <summary>
        /// SEを2Dでループ再生する。止めるには <see cref="Stop"/> か <see cref="StopAll"/> を呼ぶ。
        /// </summary>
        /// <param name="clip">再生するクリップ。</param>
        /// <param name="volume">このSEの音量（0〜1）。</param>
        /// <param name="priority">優先度。大きいほど優先される。</param>
        /// <returns>再生したSEのハンドル。再生しなかった場合は default。</returns>
        public SeHandle PlayLoop(AudioClip clip, float volume = 1f, int priority = 0)
        {
            return PlayInternal(clip, volume, 1f, priority, true, 0f, Vector3.zero, false);
        }

        /// <summary>
        /// ハンドルが指すSEを止める。すでに別のSEに使い回されている場合は何もしない。
        /// </summary>
        /// <param name="handle">止めるSEのハンドル。</param>
        public void Stop(SeHandle handle)
        {
            int channel = handle.Channel;
            if (_sources == null || channel < 0 || channel >= _sources.Length)
            {
                return;
            }

            if (_inUse[channel] && _versions[channel] == handle.Version)
            {
                ClearChannel(channel);
            }
        }

        /// <summary>
        /// 再生中のSEをすべて止める。
        /// </summary>
        public void StopAll()
        {
            if (_sources == null)
            {
                return;
            }

            for (var i = 0; i < _sources.Length; i++)
            {
                if (_inUse[i])
                {
                    ClearChannel(i);
                }
            }
        }

        private void Awake()
        {
            if (_channelPrefab == null)
            {
                enabled = false;
                throw new UnassignedReferenceException("SePlayer: Channel Prefab が設定されていません。");
            }

            int count = Mathf.Max(1, _channelCount);
            _sources = new AudioSource[count];
            _clips = new AudioClip[count];
            _volumes = new float[count];
            _startTimes = new float[count];
            _endTimes = new float[count];
            _priorities = new int[count];
            _versions = new int[count];
            _loops = new bool[count];
            _inUse = new bool[count];
            _recentIds = new int[RecentCapacity];
            _recentTimes = new float[RecentCapacity];
            for (var i = 0; i < RecentCapacity; i++)
            {
                _recentTimes[i] = float.NegativeInfinity;
            }


            for (var i = 0; i < count; i++)
            {
                _sources[i] = Instantiate(_channelPrefab, transform);
                _sources[i].name = $"SeChannel{i}";
            }

            enabled = false;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (now < _nextCheckTime)
            {
                return;
            }

            float next = float.MaxValue;
            for (var i = 0; i < _sources.Length; i++)
            {
                if (!_inUse[i] || _loops[i])
                {
                    continue;
                }

                if (now >= _endTimes[i])
                {
                    if (_sources[i].isPlaying)
                    {
                        _endTimes[i] = now + RecheckDelay;
                    }
                    else
                    {
                        ClearChannel(i);
                        continue;
                    }
                }

                if (_endTimes[i] < next)
                {
                    next = _endTimes[i];
                }
            }

            _nextCheckTime = next;
            if (next == float.MaxValue)
            {
                enabled = false;
            }
        }

        private SeHandle PlayInternal(
            AudioClip clip,
            float volume,
            float pitch,
            int priority,
            bool loop,
            float spatialBlend,
            Vector3 position,
            bool usePosition)
        {
            if (_sources == null)
            {
                throw new InvalidOperationException("SePlayer: 初期化されていないため再生できません。");
            }

            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip), "SePlayer: 再生するクリップが設定されていません。");
            }

            float now = Time.unscaledTime;
            if (IsInCooldown(clip, now))
            {
                return default;
            }

            var sameCount = 0;
            var oldestSame = -1;
            for (var i = 0; i < _sources.Length; i++)
            {
                if (!IsBusy(i) || _clips[i] != clip)
                {
                    continue;
                }

                sameCount++;
                if (!_loops[i] && _priorities[i] <= priority && (oldestSame < 0
                    || _priorities[i] < _priorities[oldestSame]
                    || (_priorities[i] == _priorities[oldestSame] && _startTimes[i] < _startTimes[oldestSame])))
                {
                    oldestSame = i;
                }
            }

            int channel;
            if (sameCount >= _maxPerClip)
            {
                channel = oldestSame;
            }
            else
            {
                channel = FindFreeChannel();
                if (channel < 0)
                {
                    channel = FindVictim(priority);
                }
            }

            if (channel < 0)
            {
                return default;
            }

            return StartChannel(channel, clip, volume, pitch, priority, loop, spatialBlend, position, usePosition, now);
        }

        private SeHandle StartChannel(
            int channel,
            AudioClip clip,
            float volume,
            float pitch,
            int priority,
            bool loop,
            float spatialBlend,
            Vector3 position,
            bool usePosition,
            float now)
        {
            AudioSource source = _sources[channel];
            source.Stop();
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume) * _volume;
            source.pitch = pitch;
            source.loop = loop;
            source.spatialBlend = spatialBlend;
            if (usePosition)
            {
                source.transform.position = position;
            }

            source.Play();

            RecordStart(clip, now);

            _clips[channel] = clip;
            _volumes[channel] = Mathf.Clamp01(volume);
            _priorities[channel] = priority;
            _loops[channel] = loop;
            _startTimes[channel] = now;
            _inUse[channel] = true;
            _versions[channel]++;

            if (loop)
            {
                _endTimes[channel] = float.MaxValue;
            }
            else
            {
                float end = now + clip.length / Mathf.Max(Mathf.Abs(pitch), MinPitch);
                _endTimes[channel] = end;
                if (end < _nextCheckTime)
                {
                    _nextCheckTime = end;
                }

                enabled = true;
            }

            return new SeHandle(channel, _versions[channel]);
        }

        /// <summary>
        /// 再生中として扱うチャンネルか。終了済みでまだ参照を外していないチャンネルは含めない。
        /// </summary>
        private bool IsBusy(int channel)
        {
            return _inUse[channel] && _sources[channel].isPlaying;
        }

        /// <summary>
        /// 同じクリップを minInterval 以内に開始していないかを返す。再生が終わっていても記録は残る。
        /// </summary>
        private bool IsInCooldown(AudioClip clip, float now)
        {
            int id = clip.GetInstanceID();
            for (var i = 0; i < _recentIds.Length; i++)
            {
                if (_recentIds[i] == id && now - _recentTimes[i] < _minInterval)
                {
                    return true;
                }
            }

            return false;
        }

        private void RecordStart(AudioClip clip, float now)
        {
            int id = clip.GetInstanceID();
            var slot = -1;
            for (var i = 0; i < _recentIds.Length; i++)
            {
                if (_recentIds[i] == id)
                {
                    slot = i;
                    break;
                }

                if (slot < 0 && now - _recentTimes[i] >= _minInterval)
                {
                    slot = i;
                }
            }

            if (slot < 0)
            {
                // 有効期間内の履歴が容量を超えたときだけ広げる（通常は発生しない）
                slot = _recentIds.Length;
                int capacity = _recentIds.Length * 2;
                Array.Resize(ref _recentIds, capacity);
                Array.Resize(ref _recentTimes, capacity);
                for (var i = slot; i < capacity; i++)
                {
                    _recentTimes[i] = float.NegativeInfinity;
                }
            }

            _recentIds[slot] = id;
            _recentTimes[slot] = now;
        }

        private int FindFreeChannel()
        {
            for (var i = 0; i < _sources.Length; i++)
            {
                if (!IsBusy(i))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// 優先度が同じか低いチャンネルのうち、最も優先度が低く古いもの（ループ以外）を返す。
        /// </summary>
        private int FindVictim(int priority)
        {
            var victim = -1;
            for (var i = 0; i < _sources.Length; i++)
            {
                if (_loops[i] || _priorities[i] > priority)
                {
                    continue;
                }

                if (victim < 0
                    || _priorities[i] < _priorities[victim]
                    || (_priorities[i] == _priorities[victim] && _startTimes[i] < _startTimes[victim]))
                {
                    victim = i;
                }
            }

            return victim;
        }

        private void ClearChannel(int channel)
        {
            _sources[channel].Stop();
            _sources[channel].clip = null;
            _clips[channel] = null;
            _inUse[channel] = false;
            _loops[channel] = false;
        }
    }
}
