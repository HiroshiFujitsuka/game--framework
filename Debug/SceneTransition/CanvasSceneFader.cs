using System.Collections;
using GameBase.SceneTransition;
using UnityEngine;
using UnityEngine.UI;

namespace GameBase.Debug.SceneTransition
{
    /// <summary>
    /// 単色の全画面オーバーレイでフェードする動作確認用のフェーダー。フェード中と画面を隠している間はUI入力を遮断する。
    /// </summary>
    public sealed class CanvasSceneFader : MonoBehaviour, ISceneFader
    {
        [SerializeField] private Color _color = Color.black;
        [SerializeField] private float _duration = 0.3f;
        [SerializeField] private int _sortingOrder = short.MaxValue;

        private CanvasGroup _canvasGroup;

        /// <summary>
        /// 全画面オーバーレイを不透明にして画面を隠す。
        /// </summary>
        public IEnumerator FadeOut()
        {
            return Fade(1f);
        }

        /// <summary>
        /// 全画面オーバーレイを透明にして画面を表示する。
        /// </summary>
        public IEnumerator FadeIn()
        {
            return Fade(0f);
        }

        private void Awake()
        {
            var overlay = new GameObject("FadeOverlay", typeof(Canvas), typeof(CanvasGroup), typeof(GraphicRaycaster));
            overlay.transform.SetParent(transform, false);

            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = _sortingOrder;

            var image = new GameObject("Image", typeof(Image));
            image.transform.SetParent(overlay.transform, false);
            image.GetComponent<Image>().color = _color;

            var rect = (RectTransform)image.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _canvasGroup = overlay.GetComponent<CanvasGroup>();
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
        }

        private IEnumerator Fade(float target)
        {
            _canvasGroup.blocksRaycasts = true;
            float start = _canvasGroup.alpha;

            // シーン読み込み直後のフレームは経過時間が大きいため、1フレーム待ってから加算する。
            for (float time = 0f; time < _duration; time += Time.unscaledDeltaTime)
            {
                _canvasGroup.alpha = Mathf.Lerp(start, target, time / _duration);
                yield return null;
            }

            _canvasGroup.alpha = target;
            _canvasGroup.blocksRaycasts = target > 0f;
        }
    }
}
