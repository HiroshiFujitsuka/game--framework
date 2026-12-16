using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GameBase.CameraStack
{
    /// <summary>
    /// カメラスタックに積むOverlayカメラにアタッチし、描画順を指定するコンポーネント。
    /// 有効になると <see cref="CameraStackRoot"/> のスタックに登録され、無効になると外れる。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class StackedCamera : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private int _priority;

        private int _registeredPriority;

        /// <summary>
        /// 描画順。小さい順に描画し、大きいほど手前に表示する。同じ値では、後に有効になったカメラが手前になる。
        /// </summary>
        public int Priority
        {
            get => _priority;
            set
            {
                if (_priority == value)
                {
                    return;
                }

                _priority = value;
                Resort();
            }
        }

        /// <summary>
        /// スタックに積むカメラ。
        /// </summary>
        public Camera Camera => _camera;

        /// <summary>
        /// 登録した順番。同じpriorityのカメラの前後を決める。priorityを変えても変わらない。
        /// </summary>
        internal int RegistrationOrder { get; set; }

        private void Reset()
        {
            _camera = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            if (_camera == null)
            {
                UnityEngine.Debug.LogError($"{name} の StackedCamera にカメラが設定されていません。", this);
                return;
            }

            Camera.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Overlay;
            _registeredPriority = _priority;
            CameraStackRegistry.Add(this);
        }

        private void OnDisable()
        {
            CameraStackRegistry.Remove(this);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // 再生中にインスペクターでpriorityを変えた場合も反映する。OnValidateの中ではスタックを直接操作しない。
            if (Application.isPlaying)
            {
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (this != null)
                    {
                        Resort();
                    }
                };
            }
        }
#endif

        private void Resort()
        {
            if (_priority != _registeredPriority)
            {
                _registeredPriority = _priority;
                CameraStackRegistry.Sort();
            }
        }
    }
}
