using GameBase.Audio;
using UnityEngine;

namespace GameBase.Debug.Audio
{
    /// <summary>
    /// カタログに登録したBGM・SEをIDで再生して確認するデバッガー。
    /// Sound・BgmPlayer・SePlayer・AudioCatalogLoader（確認用のカタログを設定）と同じシーンに配置する。
    /// </summary>
    public sealed class AudioDebugger : MonoBehaviour
    {
        [SerializeField] private string _bgmId = "bgm1";
        [SerializeField] private string _bgmId2 = "bgm2";
        [SerializeField] private string _seId = "se1";
        [SerializeField] private float _fadeTime = 1f;

        private SeHandle _loopHandle;
        private float _bgmVolume = 1f;
        private float _seVolume = 1f;

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10f, 10f, 360f, Screen.height - 20f), GUI.skin.box);

            GUILayout.Label($"フェード秒数: {_fadeTime:F1}");
            _fadeTime = GUILayout.HorizontalSlider(_fadeTime, 0f, 5f);

            GUILayout.Label("BGM");
            _bgmId = GUILayout.TextField(_bgmId);
            if (GUILayout.Button("BGMを再生"))
            {
                Sound.PlayBgm(_bgmId, _fadeTime);
            }

            _bgmId2 = GUILayout.TextField(_bgmId2);
            if (GUILayout.Button("BGM2を再生（クロスフェード）"))
            {
                Sound.PlayBgm(_bgmId2, _fadeTime);
            }

            if (GUILayout.Button("BGMを停止"))
            {
                Sound.StopBgm(_fadeTime);
            }

            GUILayout.Label($"BGM音量: {_bgmVolume:F2}");
            float bgmVolume = GUILayout.HorizontalSlider(_bgmVolume, 0f, 1f);
            if (!Mathf.Approximately(bgmVolume, _bgmVolume))
            {
                _bgmVolume = bgmVolume;
                Sound.BgmVolume = bgmVolume;
            }

            GUILayout.Space(10f);
            GUILayout.Label("SE");
            _seId = GUILayout.TextField(_seId);
            if (GUILayout.Button("SEを再生"))
            {
                Sound.PlaySe(_seId);
            }

            if (GUILayout.Button("SEを再生（ピッチ1.5）"))
            {
                Sound.PlaySe(_seId, 1.5f);
            }

            if (GUILayout.Button("SEを再生（原点・3D）"))
            {
                Sound.PlaySeAt(_seId, Vector3.zero);
            }

            if (GUILayout.Button("SEをループ再生"))
            {
                Sound.StopSe(_loopHandle);
                _loopHandle = Sound.PlaySeLoop(_seId);
            }

            if (GUILayout.Button("ループSEを停止"))
            {
                Sound.StopSe(_loopHandle);
            }

            if (GUILayout.Button("SEをすべて停止"))
            {
                Sound.StopAllSe();
            }

            GUILayout.Label($"SE音量: {_seVolume:F2}");
            float seVolume = GUILayout.HorizontalSlider(_seVolume, 0f, 1f);
            if (!Mathf.Approximately(seVolume, _seVolume))
            {
                _seVolume = seVolume;
                Sound.SeVolume = seVolume;
            }

            GUILayout.EndArea();
        }
    }
}
