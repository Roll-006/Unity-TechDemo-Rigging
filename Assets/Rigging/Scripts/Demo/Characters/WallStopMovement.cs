using System;
using UnityEngine;

namespace Rigging.Demo.Characters
{
    [Serializable]
    public struct WallStopMovementData
    {
        [Min(0f)] public float RayOffset;
        [Min(0f)] public float CastRadius;
        [Min(1f)] public float RayLength;
        [Min(0f)] public float ContactDistance;
        public LayerMask LayerMask;
        [Min(0f)] public float StopDegrees;
    }

    public static class WallStopMovement
    {
        private const int kMaxIterations = 3;

        public static void StopMovement(WallStopMovementData data, Vector3 position, ref Vector3 targetMoveDirection, bool enableDebug)
        {
            if (targetMoveDirection.sqrMagnitude <= Mathf.Epsilon) return;

            var target = targetMoveDirection;
            var origin = position + Vector3.up * data.RayOffset;
            var castLength = data.RayLength + data.CastRadius;
            
            for (int i = 0; i < kMaxIterations; i++)
            {
                var normalizedTarget = target.normalized;
                var castOrigin = origin - normalizedTarget * data.CastRadius;
                
                // 衝突していない場合はそのまま移動
                if (!Physics.SphereCast(castOrigin, data.CastRadius, normalizedTarget, out var hitInfo, castLength, data.LayerMask, QueryTriggerInteraction.Ignore))
                {
                    #if UNITY_EDITOR
                    if (enableDebug) Debug.DrawRay(origin, normalizedTarget * data.RayLength, Color.green);
                    #endif
                    
                    return;
                }

                var normal = hitInfo.normal;
                normal.y = 0f;
                if (normal.sqrMagnitude <= Mathf.Epsilon) return;
                normal.Normalize();

                // キャラ中心から壁面までの水平距離
                var toCenter = origin - hitInfo.point;
                toCenter.y = 0f;
                var wallDistance = Vector3.Dot(toCenter, normal);

                // まだ接触していない壁は無視
                if (wallDistance > data.ContactDistance)
                {
                    #if UNITY_EDITOR
                    if (enableDebug) Debug.DrawRay(origin, normalizedTarget * data.RayLength, Color.yellow);
                    #endif
                    
                    return;
                }

                #if UNITY_EDITOR
                if (enableDebug) Debug.DrawRay(origin, normalizedTarget * data.RayLength, Color.red);
                #endif
                
                // ほぼ正面なら停止させる
                var diffDegrees = 180f - Vector3.Angle(normalizedTarget, normal);
                if (diffDegrees < data.StopDegrees)
                {
                    targetMoveDirection = Vector3.zero;
                    return;
                }

                // 仮ベクトルを接触している壁に沿ってスライドさせ、再判定する
                target = Vector3.ProjectOnPlane(target, normal);
            }

            targetMoveDirection = Vector3.zero;
        }
    }
}