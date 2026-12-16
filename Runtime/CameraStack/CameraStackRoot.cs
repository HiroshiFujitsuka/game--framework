using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GameBase.CameraStack
{
    /// <summary>
    /// Baseカメラにアタッチし、有効な <see cref="StackedCamera"/> をpriority順にカメラスタックへ積むコンポーネント。
    /// カメラが増減した場合は、描画の直前にまとめて1回だけ積み直す。スタックの内容はこのコンポーネントが管理する。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class CameraStackRoot : MonoBehaviour
    {
        [SerializeField] private Camera _camera;

        private UniversalAdditionalCameraData _cameraData;
        private bool _isDirty;

        /// <summary>
        /// 現在スタックに積まれているカメラ。先頭から順に描画する。
        /// </summary>
        public IReadOnlyList<Camera> Cameras
        {
            get
            {
                RebuildIfDirty();
                List<Camera> stack = _cameraData != null ? _cameraData.cameraStack : null;
                return stack != null ? stack : (IReadOnlyList<Camera>)Array.Empty<Camera>();
            }
        }

        /// <summary>
        /// カメラスタックを空にして、priority順に積み直す。通常は自動で呼ばれる。
        /// </summary>
        public void Rebuild()
        {
            if (_cameraData == null)
            {
                return;
            }

            // レンダラーがカメラスタックに対応していない場合は null になる（URPが警告を出力する）。
            List<Camera> stack = _cameraData.cameraStack;
            if (stack == null)
            {
                return;
            }

            _isDirty = false;
            stack.Clear();
            IReadOnlyList<StackedCamera> cameras = CameraStackRegistry.Cameras;
            for (int i = 0; i < cameras.Count; i++)
            {
                stack.Add(cameras[i].Camera);
            }

#if UNITY_EDITOR
            RefreshInspector();
#endif
        }

#if UNITY_EDITOR
        // URPのカメラのインスペクターは、スタックのカメラの数が変わらないと参照を更新しないため、
        // 入れ替え後も破棄されたカメラを参照してエラーを出し続ける。表示中の場合は作り直す。
        private void RefreshInspector()
        {
            UnityEditor.EditorApplication.delayCall -= RebuildInspector;
            UnityEditor.EditorApplication.delayCall += RebuildInspector;
        }

        private static void RebuildInspector()
        {
            UnityEditor.ActiveEditorTracker.sharedTracker.ForceRebuild();
        }
#endif

        private void MarkDirty()
        {
            _isDirty = true;
        }

        // 同じフレームで複数のカメラが増減しても1回で済むように、スタックが使われる直前に積み直す。
        private void OnBeginContextRendering(ScriptableRenderContext context, List<Camera> cameras)
        {
            RebuildIfDirty();
        }

        private void RebuildIfDirty()
        {
            if (_isDirty)
            {
                Rebuild();
            }
        }

        private void Reset()
        {
            _camera = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            if (_camera == null)
            {
                UnityEngine.Debug.LogError($"{name} の CameraStackRoot にカメラが設定されていません。", this);
                return;
            }

            _cameraData = _camera.GetUniversalAdditionalCameraData();
            _cameraData.renderType = CameraRenderType.Base;
            CameraStackRegistry.Changed += MarkDirty;
            RenderPipelineManager.beginContextRendering += OnBeginContextRendering;
            MarkDirty();
        }

        private void OnDisable()
        {
            CameraStackRegistry.Changed -= MarkDirty;
            RenderPipelineManager.beginContextRendering -= OnBeginContextRendering;
        }
    }
}
