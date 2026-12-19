using System;
using System.Collections.Generic;
using System.Linq;
using Rigging.Common;
using UnityEngine;
using Axis = Rigging.Common.Axis;

namespace Rigging.Demo.Characters
{
    /// <summary>
    /// 人型モデルの手首を IK により壁に設置させる。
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
            [NonSerialized] public Vector3 CurrentHandPosition;
            [NonSerialized] public Quaternion CurrentHandRotation;
            [NonSerialized] public float Weight;
            
            public bool CanIK => CanIKResources.Values.All(x => x);
            
            public AvatarIKGoal IKGoal;
            public int Priority;
            public ArmBoneData ArmBoneData;
            public Axis UpperArmFront;
            public Axis UpperArmUp;
            public RaycastHit HandHitInfo;
        }
        
        [SerializeField] private bool enableDebug;
        [SerializeField] private Animator animator;
        [SerializeField] private WallTouchDetector wallTouchDetector;
        [SerializeField] private LayerMask layerMask;
        [SerializeField] private Axis upperChestFront;
        [SerializeField] private Axis upperChestUp;
        [SerializeField, Min(0f)] private float placeTime;
        [SerializeField, Min(0f)] private float validRayDegrees;
        [SerializeField, Range(0f, 1f)] private float distanceHandToWall;
        [SerializeField, Min(0f)] private float handTowardSpeed;
        [SerializeField, Min(1f)] private float outOfRangeTowardScale;
        [SerializeField, Min(0f)] private float rotateSpeed;
        [SerializeField, Min(0f)] private float rotateOffset;
        [SerializeField] private List<IKOneHandData> hands;

        private Transform Chest => animator.GetBoneTransform(HumanBodyBones.UpperChest);
        
        private IKOneHandData _rightHandData;
        private MoveData _moveData;
        private float _currentPlaceTime;
        private float _currentHandSmoothTime;
        private Vector3 _lastMoveDirection = Vector3.forward;

        private void Awake()
        {
            #if !UNITY_EDITOR
            enableDebug = false;
            #endif
        }

        private void Start()
        {
            InitializeIKHandData();
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_moveData.IsMoving)
            {
                _lastMoveDirection = _moveData.MoveDirection;
                _currentPlaceTime = 0f;
                foreach (var hand in hands) hand.WasSuccessful = false;
            }
            else if (!wallTouchDetector.IsTouchWall)
            {
                _currentPlaceTime = 0f;
                foreach (var hand in hands) hand.WasSuccessful = false;
            }
            else if (_currentPlaceTime >= placeTime)
            {
                foreach (var hand in hands) hand.WasSuccessful = false;
            }
            else
            {
                HandIK();
                CountPlaceTime();
            }

            foreach (var hand in hands)
            {
                var targetWeight = hand.WasSuccessful ? 1f : 0f;
                var diffDegrees = Vector3.SignedAngle(transform.forward, (hand.HandHitInfo.point - Chest.position).normalized, transform.up);
                var scale = hand.IKGoal == AvatarIKGoal.LeftHand ? 
                        -diffDegrees <= validRayDegrees && -diffDegrees > 0f ? 1f : outOfRangeTowardScale : 
                        diffDegrees <= validRayDegrees && diffDegrees > 0f ? 1f : outOfRangeTowardScale;
                
                hand.Weight = Mathf.MoveTowards(hand.Weight, targetWeight, handTowardSpeed * scale * Time.deltaTime);
                
                if (enableDebug) Debug.Log($"IKGoal: {hand.IKGoal}, Weight: {hand.Weight}, Scale: {scale}, DiffDegrees: {diffDegrees}");

                animator.SetIKPositionWeight(hand.IKGoal, hand.Weight);
                animator.SetIKRotationWeight(hand.IKGoal, hand.Weight);
                
                if (hand.Weight > Mathf.Epsilon)
                {
                    animator.SetIKPosition(hand.IKGoal, hand.CurrentHandPosition);
                    animator.SetIKRotation(hand.IKGoal, hand.CurrentHandRotation);
                }
            }
        }

        private void OnDrawGizmos()
        {
            if (!enableDebug) return;

            foreach (var hand in hands)
            {
                if (hand.WasSuccessful)
                {
                    Gizmos.DrawWireSphere(hand.CurrentHandPosition, 0.1f);
                }
            }
        }

        public void Initialize(MoveData moveData)
        {
            _moveData = moveData;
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
        
        private void InitializeIKHandData()
        {
            foreach (var hand in hands)
            {
                hand.ArmBoneData.ArmLength = GetArmLength(hand.ArmBoneData);
            }
            
            hands.Sort((a, b) => b.Priority.CompareTo(a.Priority));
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
        /// HandIK を行う。
        /// </summary>
        private void HandIK()
        {
            foreach (var hand in hands)
            {
                if (!hand.CanIK)
                {
                    hand.WasSuccessful = false;
                    break;
                }
                
                var origin = animator.GetBoneTransform(hand.ArmBoneData.UpperArm).position;

                if (enableDebug)
                {
                    Debug.DrawRay(origin, _lastMoveDirection.normalized * hand.ArmBoneData.ArmLength, Color.red);
                    Debug.Log($"LastMoveDirection: {_lastMoveDirection}");
                }
                
                // 腕の回転に依存して設置位置を生成しないように、胸で角度制限を計算する
                if (Physics.Raycast(origin, _lastMoveDirection, out hand.HandHitInfo, hand.ArmBoneData.ArmLength, layerMask))
                {
                    var chestToHitPoint = (hand.HandHitInfo.point - Chest.position).normalized;
                    var isValidAngle = Mathf.Abs(Vector3.SignedAngle(transform.forward, chestToHitPoint, transform.up)) <= validRayDegrees;
                    var rotationDegrees = validRayDegrees - rotateOffset;

                    if (isValidAngle)
                    {
                        hand.WasSuccessful = true;
                        
                        if (enableDebug) Debug.DrawRay(origin, _lastMoveDirection.normalized * hand.ArmBoneData.ArmLength, Color.green);
                    }
                    else
                    {
                        var direction = Quaternion.AngleAxis(hand.IKGoal == AvatarIKGoal.LeftHand ? -rotationDegrees : rotationDegrees, transform.up) * transform.forward;
                        
                        if (enableDebug) Debug.DrawRay(Chest.position, direction * hand.ArmBoneData.ArmLength, Color.yellow);
                        
                        if (Physics.Raycast(Chest.position, direction, out var chestHitInfo, hand.ArmBoneData.ArmLength * 2f, layerMask))
                        {
                            var armPosition = animator.GetBoneTransform(hand.ArmBoneData.UpperArm).position;
                            hand.WasSuccessful = Physics.Raycast(origin, chestHitInfo.point - armPosition, out hand.HandHitInfo, hand.ArmBoneData.ArmLength, layerMask);
                            
                            if (enableDebug) Debug.DrawRay(origin, (chestHitInfo.point - armPosition).normalized * hand.ArmBoneData.ArmLength, Color.green);
                        }
                    }
                }
                else
                {
                    hand.WasSuccessful = false;
                }
                
                if (hand.WasSuccessful) break;
            }
            
            PlaceHand();
            RotateHand();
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
                    hand.CurrentHandPosition = hand.HandHitInfo.point + hand.HandHitInfo.normal * distanceHandToWall;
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

        private void CountPlaceTime()
        {
            foreach (var hand in hands)
            {
                if (hand.Weight >= 1f - Mathf.Epsilon)
                {
                    _currentPlaceTime += Time.deltaTime;
                    break;
                }
            }
        }
    }
}