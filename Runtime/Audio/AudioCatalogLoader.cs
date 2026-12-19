using System;
using UnityEngine;

namespace GameBase.Audio
{
    /// <summary>
    /// シーンが有効な間だけ、BGM・SEのカタログを <see cref="Sound"/> に登録するコンポーネント。
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class AudioCatalogLoader : MonoBehaviour
    {
        [SerializeField] private BgmCatalog[] _bgmCatalogs = Array.Empty<BgmCatalog>();
        [SerializeField] private SeCatalog[] _seCatalogs = Array.Empty<SeCatalog>();

        private Sound _registeredTo;

        private void OnEnable()
        {
            Sound sound = Sound.Instance;
            if (sound == null)
            {
                UnityEngine.Debug.LogWarning("AudioCatalogLoader: Sound が存在しないため、カタログを登録できません。", this);
                return;
            }

            for (var i = 0; i < _bgmCatalogs.Length; i++)
            {
                sound.BgmCatalogs.Add(_bgmCatalogs[i]);
            }

            for (var i = 0; i < _seCatalogs.Length; i++)
            {
                sound.SeCatalogs.Add(_seCatalogs[i]);
            }

            _registeredTo = sound;
        }

        private void OnDisable()
        {
            if (_registeredTo == null)
            {
                _registeredTo = null;
                return;
            }

            for (var i = 0; i < _bgmCatalogs.Length; i++)
            {
                _registeredTo.BgmCatalogs.Remove(_bgmCatalogs[i]);
            }

            for (var i = 0; i < _seCatalogs.Length; i++)
            {
                _registeredTo.SeCatalogs.Remove(_seCatalogs[i]);
            }

            _registeredTo = null;
        }
    }
}
