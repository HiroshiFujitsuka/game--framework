using UnityEngine;

namespace GameBase.SceneTransition
{
    /// <summary>
    /// 各ゲーム画面に継承クラスを1つ配置し、シーン上のオブジェクトへの参照を持たせるための基底クラス。
    /// 継承クラスはシーンのルートオブジェクトに配置する。子オブジェクトは検索されない。
    /// </summary>
    public abstract class SceneRootViewBase : MonoBehaviour
    {
    }
}
