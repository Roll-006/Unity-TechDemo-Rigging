using System;
using System.Collections.Generic;
using System.Linq;
using Rigging.Core;
using UnityEngine;
using Axis = Rigging.Common.Axis;

namespace Rigging.Demo.Characters
{
    /// <summary>
    /// 人型モデルの手首を IK により壁に設置させる。
    /// 両手首を設置することは想定しない。
    /// </summary>
    public class IKHumanoidHandPlacementWall : MonoBehaviour
    {
        /// <summary>
        /// IK の片手首情報
        /// </summary>
        [Serializable]
        private class IKOneHandData
        {
            public readonly Dictionary<object, bool> CanIKResources = new();
            
            [NonSerialized] public bool WasSuccessful;
            [NonSerialized] public bool HasHitPoint;
            [NonSerialized] public Vector3 CurrentHandPosition;
            [NonSerialized] public Quaternion CurrentHandRotation;
            [NonSerialized] public float Weight;
            
            public bool CanIK => CanIKResources.Values.All(x => x);
            
            public AvatarIKGoal IKGoal;
            public ArmBoneData ArmBoneData;
            public Axis UpperArmFront;
            public Axis UpperArmUp;
            public RaycastHit HandHitInfo;
        }
        
        [SerializeField] private bool enableDebug;
        [SerializeField] private Animator animator;
        [SerializeField] private new Rigidbody rigidbody;
        [SerializeField] private WallTouchDetector wallTouchDetector;
        [SerializeField] private LayerMask layerMask;
        [SerializeField] private Axis upperChestFront;
        [SerializeField] private Axis upperChestUp;
        [SerializeField, Min(0f)] private float placeTime;
        [SerializeField, Range(-180f, 180)] private float maxInwardPlaceDegrees;
        [SerializeField, Range(-180f, 180)] private float maxOutwardPlaceDegrees;
        [SerializeField, Range(-180f, 180)] private float maxInwardRayDegrees;
        [SerializeField, Range(-180f, 180)] private float maxOutwardRayDegrees;
        [SerializeField, Range(0f, 1f)] private float distanceHandToWall;
        [SerializeField, Min(0f)] private float reachOutExtraRayLength;
        [SerializeField, Min(0f)] private float weightTowardSpeed;
        [SerializeField, Min(1f)] private float outOfRangeWeightTowardScale;
        [SerializeField, Min(0f)] private float targetPlaceSpeed;
        [SerializeField, Min(0f)] private float rotateOffset;
        [SerializeField, Min(0f)] private float priorityCompareGrace;
        [SerializeField] private List<IKOneHandData> hands;

        private const float kChestRayScale = 2f;
        
        private Transform Chest => animator.GetBoneTransform(HumanBodyBones.UpperChest);
        
        private MoveData _moveData;
        private float _currentPlaceTime;
        private float _currentHandSmoothTime;
        private Vector3 _lastMoveDirection = Vector3.forward;

        private void Awake()
        {
            #if !UNITY_EDITOR
            enableDebug = false;
            #endif
            
            Debugger.ValidateRange(maxInwardPlaceDegrees, maxOutwardPlaceDegrees);
            Debugger.ValidateRange(maxInwardRayDegrees, maxOutwardRayDegrees);
        }

        private void Start()
        {
            foreach (var hand in hands) hand.ArmBoneData.ArmLength = GetArmLength(hand.ArmBoneData);
        }

        private void OnDrawGizmos()
        {
            if (!enableDebug) return;

            foreach (var hand in hands)
            {
                if (hand.Weight > Mathf.Epsilon) Gizmos.DrawWireSphere(hand.CurrentHandPosition, 0.1f);
            }
        }

        private void OnAnimatorIK(int layerIndex)
        {
            UpdatePlaceState();
            UpdateHandPose();
            UpdateWeight();
            CountPlaceTime();
            ApplyIK();
        }

        public void Initialize(MoveData moveData)
        {
            _moveData = moveData;
        }

        /// <summary>
        /// 手首の位置・回転を更新する。
        /// </summary>
        private void UpdateHandPose()
        {
            var isTouch = IsTouchWall();
            var willTouch = WillTouchWall();

            if (!isTouch && !willTouch) return;
            
            UpdatePlacement(willTouch ? reachOutExtraRayLength : 0f);
            SelectClosestHand();
            PlaceHand();
            RotateHand();
        }
        
        /// <summary>
        /// IK を許可するかを設定する。
        /// </summary>
        /// <param name="canIK">IK ができるかどうか</param>
        /// <param name="notifier">通知者</param>
        public void CanIK(bool canIK, object notifier)
        {
            foreach (var hand in hands) hand.CanIKResources[notifier] = canIK;
        }

        /// <summary>
        /// IK を許可するかを設定する。
        /// </summary>
        /// <param name="canIK">IK ができるかどうか</param>
        /// <param name="handIKGoal">設定する手首</param>
        /// <param name="notifier">通知者</param>
        public void CanIK(bool canIK, AvatarIKGoal handIKGoal, object notifier)
        {
            foreach (var hand in hands)
            {
                if (hand.IKGoal == handIKGoal) hand.CanIKResources[notifier] = canIK;
            }
        }
        
        /// <summary>
        /// 腕の長さを取得する。
        /// </summary>
        /// <param name="armBoneData">腕のボーン情報</param>
        /// <returns>腕の長さ</returns>
        private float GetArmLength(ArmBoneData armBoneData)
        {
            var upperArmPosition = animator.GetBoneTransform(armBoneData.UpperArm).position;
            var lowerArmPosition = animator.GetBoneTransform(armBoneData.LowerArm).position;
            var handPosition = animator.GetBoneTransform(armBoneData.Hand).position;
            return Vector3.Distance(upperArmPosition, lowerArmPosition) + Vector3.Distance(lowerArmPosition, handPosition);
        }

        /// <summary>
        /// 設置状態を更新する。
        /// </summary>
        private void UpdatePlaceState()
        {
            if (_moveData.IsMoving) _lastMoveDirection = _moveData.MoveDirection;

            var shouldResetTime = _moveData.IsMoving || !wallTouchDetector.IsTouchWall;
            if (shouldResetTime) _currentPlaceTime = 0f;

            if (shouldResetTime || _currentPlaceTime >= placeTime)
            {
                foreach (var hand in hands) hand.WasSuccessful = false;
            }
        }
        
        /// <summary>
        /// 壁に接触しているかどうか。
        /// </summary>
        /// <returns>true: 接触している, false: 接触していない</returns>
        private bool IsTouchWall()
        {
            // 停止していて壁に接触している場合 (停止 && 壁と接触 && 設置時間が一定以下)
            if (_moveData.IsMoving) return false;
            if (!wallTouchDetector.IsTouchWall) return false;
            if (_currentPlaceTime >= placeTime) return false;

            return true;
        }

        /// <summary>
        /// 壁に接触することが予測されるかどうか。
        /// </summary>
        /// <returns>true: 接触するだろう, false: 接触しないだろう</returns>
        private bool WillTouchWall()
        {
            // 移動していて壁に接触することが予想される
            if (!_moveData.IsMoving) return false;
            if (!_moveData.WillStopMovement) return false;
            if (_currentPlaceTime >= placeTime) return false;
            
            return true;
        }

        /// <summary>
        /// 手首の設置位置を更新する。
        /// </summary>
        private void UpdatePlacement(float rayAddLength)
        {
            foreach (var hand in hands)
            {
                hand.HasHitPoint = false;
                if (!hand.CanIK) continue;
                
                var origin = animator.GetBoneTransform(hand.ArmBoneData.UpperArm).position;
                var rayLength = hand.ArmBoneData.ArmLength + rayAddLength;

                if (enableDebug) Debug.DrawRay(origin, _lastMoveDirection.normalized * rayLength, Color.red);
                
                // 腕の回転に依存して設置位置を生成しないように、胸で角度制限を計算する
                if (Physics.Raycast(origin, _lastMoveDirection, out hand.HandHitInfo, rayLength, layerMask))
                {
                    var chestToHitPoint = (hand.HandHitInfo.point - Chest.position).normalized;
                    var side = hand.IKGoal == AvatarIKGoal.LeftHand ? -1f : 1f;
                    var degrees = Vector3.SignedAngle(transform.forward, chestToHitPoint, transform.up) * side;
                    var isValidAngle = degrees >= maxInwardPlaceDegrees && degrees <= maxOutwardPlaceDegrees;

                    if (isValidAngle)
                    {
                        hand.HasHitPoint = true;
                        
                        if (enableDebug) Debug.DrawRay(origin, _lastMoveDirection.normalized * rayLength, Color.green);
                    }
                    else
                    {
                        if (degrees < maxInwardRayDegrees || degrees > maxOutwardRayDegrees)
                        {
                            hand.HasHitPoint = false;
                            continue;
                        }

                        var rotation = degrees > maxOutwardPlaceDegrees ? maxOutwardPlaceDegrees : maxInwardPlaceDegrees;
                        var direction = Quaternion.AngleAxis((rotation - rotateOffset) * side, transform.up) * transform.forward;
                        
                        if (enableDebug) Debug.DrawRay(Chest.position, direction * rayLength * kChestRayScale, Color.yellow);
                        
                        if (Physics.Raycast(Chest.position, direction, out var chestHitInfo, rayLength * kChestRayScale, layerMask))
                        {
                            var armPosition = animator.GetBoneTransform(hand.ArmBoneData.UpperArm).position;
                            hand.HasHitPoint = Physics.Raycast(origin, chestHitInfo.point - armPosition, out hand.HandHitInfo, rayLength, layerMask);
                            
                            if (enableDebug) Debug.DrawRay(origin, (chestHitInfo.point - armPosition).normalized * rayLength, Color.green);
                        }
                    }
                }
            }
        }
        
        /// <summary>
        /// 設置位置に最も近い手首を選択し、有効にする。
        /// </summary>
        private void SelectClosestHand()
        {
            IKOneHandData closest = null;
            var min = float.MaxValue;

            foreach (var hand in hands)
            {
                hand.WasSuccessful = false;
                if (!hand.HasHitPoint || !hand.CanIK) continue;

                var origin = animator.GetBoneTransform(hand.ArmBoneData.UpperArm).position;
                var sqrMagnitude = (hand.HandHitInfo.point - origin).sqrMagnitude;

                if (sqrMagnitude + priorityCompareGrace < min)
                {
                    min = sqrMagnitude;
                    closest = hand;
                }
            }

            if (closest != null) closest.WasSuccessful = true;
        }
        
        /// <summary>
        /// 手首を設置する。
        /// </summary>
        private void PlaceHand()
        {
            foreach (var hand in hands)
            {
                if (hand.WasSuccessful)
                {
                    var target = hand.HandHitInfo.point + hand.HandHitInfo.normal * distanceHandToWall;
                    hand.CurrentHandPosition = hand.Weight <= Mathf.Epsilon ? target : Vector3.Lerp(hand.CurrentHandPosition, target, targetPlaceSpeed * Time.deltaTime);
                }
            }
        }

        /// <summary>
        /// 手首を回転させる。
        /// </summary>
        private void RotateHand()
        {
            foreach (var hand in hands)
            {
                if (hand.WasSuccessful)
                {
                    hand.CurrentHandRotation = Quaternion.FromToRotation(transform.up, hand.HandHitInfo.normal) * transform.rotation;
                }
            }
        }

        /// <summary>
        /// 設置している時間を計測する。
        /// </summary>
        private void CountPlaceTime()
        {
            foreach (var hand in hands)
            {
                if (hand.Weight >= 1f - Mathf.Epsilon)
                {
                    _currentPlaceTime += Time.deltaTime;
                    return;
                }
            }
        }
        
        /// <summary>
        /// 手首が届くかどうか。
        /// </summary>
        /// <param name="hand">IK の片手首情報</param>
        /// <returns>true: 届く, false: 届かない</returns>
        private bool IsInReach(IKOneHandData hand)
        {
            var upperArmPosition = animator.GetBoneTransform(hand.ArmBoneData.UpperArm).position;
            var toTarget = hand.CurrentHandPosition - upperArmPosition;

            var local = transform.InverseTransformDirection(toTarget);
            var side = hand.IKGoal == AvatarIKGoal.LeftHand ? -1f : 1f;
            var yaw = Mathf.Atan2(local.x * side, local.z) * Mathf.Rad2Deg;

            return yaw >= maxInwardRayDegrees && yaw <= maxOutwardRayDegrees;
        }

        /// <summary>
        /// 重みを更新する。
        /// </summary>
        private void UpdateWeight()
        {
            foreach (var hand in hands)
            {
                var targetWeight = hand.WasSuccessful ? 1f : 0f;
                var scale = IsInReach(hand) ? 1f : outOfRangeWeightTowardScale;
                
                hand.Weight = Mathf.MoveTowards(hand.Weight, targetWeight, weightTowardSpeed * scale * Time.deltaTime);

                animator.SetIKPositionWeight(hand.IKGoal, hand.Weight);
                animator.SetIKRotationWeight(hand.IKGoal, hand.Weight);
            }
        }
        
        /// <summary>
        /// IK をモデルに適用する。
        /// </summary>
        private void ApplyIK()
        {
            foreach (var hand in hands)
            {
                if (hand.Weight <= Mathf.Epsilon) continue;
                
                animator.SetIKPosition(hand.IKGoal, hand.CurrentHandPosition);
                animator.SetIKRotation(hand.IKGoal, hand.CurrentHandRotation);
            }
        }
    }
}