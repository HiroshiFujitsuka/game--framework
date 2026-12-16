using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameBase.CameraStack
{
    /// <summary>
    /// 有効な <see cref="StackedCamera"/> をpriorityの昇順で保持する。同じpriorityでは、登録した順に並べる。
    /// </summary>
    internal static class CameraStackRegistry
    {
        private static readonly List<StackedCamera> s_cameras = new List<StackedCamera>();
        private static int s_nextOrder;

        /// <summary>
        /// 登録内容や並び順が変わったときに通知される。
        /// </summary>
        public static event Action Changed;

        /// <summary>
        /// 描画する順に並んだカメラ。
        /// </summary>
        public static IReadOnlyList<StackedCamera> Cameras => s_cameras;

        /// <summary>
        /// カメラを登録する。
        /// </summary>
        public static void Add(StackedCamera camera)
        {
            camera.RegistrationOrder = s_nextOrder++;
            s_cameras.Add(camera);
            Sort();
        }

        /// <summary>
        /// カメラの登録を解除する。
        /// </summary>
        public static void Remove(StackedCamera camera)
        {
            if (s_cameras.Remove(camera))
            {
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// 現在のpriorityで全体を並べ直す。複数のカメラのpriorityが同時に変わっても、正しい順になる。
        /// </summary>
        public static void Sort()
        {
            s_cameras.Sort(Compare);
            Changed?.Invoke();
        }

        private static int Compare(StackedCamera x, StackedCamera y)
        {
            int result = x.Priority.CompareTo(y.Priority);
            return result != 0 ? result : x.RegistrationOrder.CompareTo(y.RegistrationOrder);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_cameras.Clear();
            s_nextOrder = 0;
            Changed = null;
        }
    }
}
