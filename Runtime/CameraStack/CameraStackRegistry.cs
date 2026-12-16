using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameBase.CameraStack
{
    /// <summary>
    /// 有効な <see cref="StackedCamera"/> をpriorityの昇順で保持する。
    /// </summary>
    internal static class CameraStackRegistry
    {
        private static readonly List<StackedCamera> s_cameras = new List<StackedCamera>();

        /// <summary>
        /// 登録内容が変わったときに通知される。
        /// </summary>
        public static event Action Changed;

        /// <summary>
        /// 描画する順に並んだカメラ。
        /// </summary>
        public static IReadOnlyList<StackedCamera> Cameras => s_cameras;

        /// <summary>
        /// カメラを登録する。同じpriorityのカメラがある場合は、その後ろに並べる。
        /// </summary>
        public static void Add(StackedCamera camera)
        {
            int index = s_cameras.Count;
            while (index > 0 && s_cameras[index - 1].Priority > camera.Priority)
            {
                index--;
            }

            s_cameras.Insert(index, camera);
            Changed?.Invoke();
        }

        /// <summary>
        /// カメラの登録を解除する。
        /// </summary>
        /// <param name="camera">解除するカメラ。</param>
        /// <param name="notify">解除を通知するかどうか。直後に登録し直す場合は <c>false</c>。</param>
        /// <returns>登録されていた場合は <c>true</c>。</returns>
        public static bool Remove(StackedCamera camera, bool notify = true)
        {
            bool removed = s_cameras.Remove(camera);
            if (removed && notify)
            {
                Changed?.Invoke();
            }

            return removed;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_cameras.Clear();
            Changed = null;
        }
    }
}
