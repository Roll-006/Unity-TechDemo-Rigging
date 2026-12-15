using UnityEngine;

namespace Rigging.Common
{
    public static class LayerUtility
    {
        /// <summary>
        /// レイヤーがレイヤーマスクに含まれているかを判定する。
        /// </summary>
        /// <param name="layer">レイヤー</param>
        /// <param name="layerMask">レイヤーマスク</param>
        /// <returns>true: 含まれている, false: 含まれていない</returns>
        public static bool ContainsLayer(int layer, LayerMask layerMask)
        {
            return (layerMask.value & (1 << layer)) != 0;
        }
    }
}