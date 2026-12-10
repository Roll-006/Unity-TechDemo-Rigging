using System;
using UnityEngine;

namespace Rigging.Demo.Characters
{
    [Serializable]
    public struct WallStopMovementData
    {
        [Min(0f)] public float RayOffset;
        [Min(1f)] public float RayLength;
        public LayerMask LayerMask;
        [Min(0f)] public float stopDegrees;
    }
    
    public static class WallStopMovement
    {
        public static Vector3 StopMovement(WallStopMovementData wallStopMovementData, Transform transform, Vector3 targetMoveDirection)
        {
            var origin = transform.position + new Vector3(0f, wallStopMovementData.RayOffset);
            var moveDirection = targetMoveDirection.normalized;
            if (moveDirection.sqrMagnitude <= Mathf.Epsilon) return Vector3.zero;
            
            var ray = new Ray(origin, moveDirection * wallStopMovementData.RayLength);
            if (Physics.Raycast(ray, out var hitInfo, wallStopMovementData.RayLength, wallStopMovementData.LayerMask, QueryTriggerInteraction.Ignore))
            {
                var diffDegrees = 180f - Vector3.Angle(ray.direction, hitInfo.normal);
                Debug.Log($"diffDegrees: {diffDegrees}");
                if (diffDegrees < wallStopMovementData.stopDegrees) return Vector3.zero;
            }
            
            Debug.DrawRay(ray.origin, ray.direction, Color.red, 0.1f);
            return targetMoveDirection;
        }
    }
}