using UnityEngine;

namespace Rigging.Demo.Characters
{
    public static class WallStopMovementCalculator
    {
        private const int kMaxIterations = 3;
        
        public static Vector3 StopMovement(WallStopMovementData data, Vector3 position, Vector3 moveDirection, float rayLength, float offset, bool enableDebug)
        {
            if (moveDirection.sqrMagnitude <= Mathf.Epsilon) return Vector3.zero;

            var targetDirection = moveDirection;
            var origin = position + Vector3.up * data.RayOffset;
            var castLength = rayLength + data.CastRadius;
            
            for (int i = 0; i < kMaxIterations; i++)
            {
                var normalizedTargetDirection = targetDirection.normalized;
                var castOrigin = origin - normalizedTargetDirection * data.CastRadius;
                
                // 衝突していない場合はそのまま移動
                if (!Physics.SphereCast(castOrigin, data.CastRadius, normalizedTargetDirection, out var hitInfo, castLength, data.LayerMask, QueryTriggerInteraction.Ignore))
                {
                    if (enableDebug) Debug.DrawRay(origin, normalizedTargetDirection * rayLength, Color.green);
                    
                    return moveDirection;
                }

                var normal = hitInfo.normal;
                normal.y = 0f;
                if (normal.sqrMagnitude <= Mathf.Epsilon) return moveDirection;
                normal.Normalize();

                // キャラ中心から壁面までの水平距離
                var toCenter = origin - hitInfo.point;
                toCenter.y = 0f;
                var wallDistance = Vector3.Dot(toCenter, normal);

                // まだ接触していない壁は無視
                if (wallDistance > data.ContactDistance + offset)
                {
                    if (enableDebug) Debug.DrawRay(origin, normalizedTargetDirection * rayLength, Color.yellow);
                    
                    return moveDirection;
                }

                if (enableDebug) Debug.DrawRay(origin, normalizedTargetDirection * rayLength, Color.red);
                
                // ほぼ正面なら停止させる
                var diffDegrees = 180f - Vector3.Angle(normalizedTargetDirection, normal);
                if (diffDegrees < data.StopDegrees) return Vector3.zero;

                // 仮ベクトルを接触している壁に沿ってスライドさせ、再判定する
                targetDirection = Vector3.ProjectOnPlane(targetDirection, normal);
            }

            return Vector3.zero;
        }
    }
}