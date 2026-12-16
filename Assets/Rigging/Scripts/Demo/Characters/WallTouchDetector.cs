using System.Collections.Generic;
using Rigging.Common;
using UnityEngine;

namespace Rigging.Demo.Characters
{
    public class WallTouchDetector : MonoBehaviour
    {
        [SerializeField] private LayerMask layerMask;
        
        /// <summary>
        /// コライダーが壁に触れたかどうか。
        /// </summary>
        public bool IsTouchWall => _walls.Count > 0;
        
        private readonly List<Collider> _walls = new();
        
        private void OnCollisionEnter(Collision collision)
        {
            if (LayerUtility.ContainsLayer(collision.gameObject.layer, layerMask))
            {
                _walls.Add(collision.collider);
            }
        }

        private void OnCollisionExit(Collision collision)
        {
            if (LayerUtility.ContainsLayer(collision.gameObject.layer, layerMask))
            {
                _walls.Remove(collision.collider);
            }
        }
    }
}