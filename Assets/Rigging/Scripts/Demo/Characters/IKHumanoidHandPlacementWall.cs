using System;
using Rigging.Common;
using UnityEngine;
using UnityEngine.Animations;
using Axis = Rigging.Common.Axis;

namespace Rigging.Demo.Characters
{
    /// <summary>
    /// IK の片手首情報
    /// </summary>
    public struct IKOneHandData
    {
        public AvatarIKGoal IKGoal;
        public HumanBodyBones UpperArm;
        public HumanBodyBones LowerArm;
        public HumanBodyBones Hand;
        public Vector3 CurrentHandPosition;
        public Quaternion CurrentHandRotation;
        public Vector3 HandVelocity;
        public RaycastHit HandHitInfo;
        public float ArmLength;
    }
    
    public enum HandType
    {
        LeftHand,
        RightHand,
    }
    
    /// <summary>
    /// 人型モデルの手首を IK により壁に設置させる。
    /// </summary>
    public class IKHumanoidHandPlacementWall : MonoBehaviour
    {
        [SerializeField] private bool enableDebug;
        [SerializeField] private Animator animator;
        [SerializeField] private WallTouchDetector wallTouchDetector;
        [SerializeField] private HandType useHand;
        [SerializeField] private LayerMask layerMask;
        [SerializeField, Min(0f)] private float placeTime;
        [NotKeyable, SerializeField] private Axis upperChestFront;
        [NotKeyable, SerializeField] private Axis upperChestUp;
        [SerializeField, Min(0f)] private float validRayDegrees;
        [SerializeField, Min(0f)] private float handTowardSpeed;
        [SerializeField, Min(0f)] private float rotateSpeed;
        
        private IKOneHandData _handData;
        private MoveData _moveData;
        private float _currentPlaceTime;
        private float _currentHandSmoothTime;
        private Vector3 _lastMoveDirection = Vector3.forward;
        private bool _shouldHandIK;
        private float _weight;

        private void Awake()
        {
            #if !UNITY_EDITOR
            enableDebug = false;
            #endif
            
            switch (useHand)
            {
                case HandType.LeftHand:
                    _handData.IKGoal = AvatarIKGoal.LeftHand;
                    _handData.UpperArm = HumanBodyBones.LeftUpperArm;
                    _handData.LowerArm = HumanBodyBones.LeftLowerArm;
                    _handData.Hand = HumanBodyBones.LeftHand;
                    break;
                
                case HandType.RightHand:
                    _handData.IKGoal = AvatarIKGoal.RightHand;
                    _handData.UpperArm = HumanBodyBones.RightUpperArm;
                    _handData.LowerArm = HumanBodyBones.RightLowerArm;
                    _handData.Hand = HumanBodyBones.RightHand;
                    break;
            }
        }

        private void Start()
        {
            _handData.ArmLength = GetArmLength();
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_moveData.IsMoving)
            {
                _lastMoveDirection = _moveData.MoveDirection;
                _currentPlaceTime = 0f;
                _shouldHandIK = false;
            }
            else if (!wallTouchDetector.IsTouchWall)
            {
                _currentPlaceTime = 0f;
                _shouldHandIK = false;
            }
            else if (_currentPlaceTime >= placeTime)
            {
                _shouldHandIK = false;
            }
            else
            {
                HandIK();
                CountPlaceTime();
            }

            var targetWeight = _shouldHandIK ? 1f : 0f;
            _weight = Mathf.MoveTowards(_weight, targetWeight, handTowardSpeed * Time.deltaTime);

            animator.SetIKPositionWeight(_handData.IKGoal, _weight);
            animator.SetIKRotationWeight(_handData.IKGoal, _weight);

            if (_weight > Mathf.Epsilon)
            {
                animator.SetIKPosition(_handData.IKGoal, _handData.CurrentHandPosition);
                animator.SetIKRotation(_handData.IKGoal, _handData.CurrentHandRotation);
            }
        }

        private void OnDrawGizmos()
        {
            if (!enableDebug) return;
            
            Gizmos.DrawWireSphere(_handData.CurrentHandPosition, 0.1f);
        }

        public void Initialize(MoveData moveData)
        {
            _moveData = moveData;
        }
        
        /// <summary>
        /// 腕の長さを取得する。
        /// </summary>
        /// <returns>腕の長さ</returns>
        private float GetArmLength()
        {
            var upperArmPosition = animator.GetBoneTransform(_handData.UpperArm).position;
            var lowerArmPosition = animator.GetBoneTransform(_handData.LowerArm).position;
            var handPosition = animator.GetBoneTransform(_handData.Hand).position;
            return Vector3.Distance(upperArmPosition, lowerArmPosition) + Vector3.Distance(lowerArmPosition, handPosition);
        }

        /// <summary>
        /// HandIK を行う。
        /// </summary>
        private void HandIK()
        {
            var origin = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm).position;
            var chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            var chestFront = chest.TransformDirection(MathUtility.ConvertAxis(upperChestFront));
            var chestUp = chest.TransformDirection(MathUtility.ConvertAxis(upperChestUp));
            var diffDegrees = Mathf.Abs(Vector3.SignedAngle(_lastMoveDirection, chestFront, chestUp));
            var direction = diffDegrees <= validRayDegrees ? 
                _lastMoveDirection : 
                Quaternion.AngleAxis(useHand == HandType.LeftHand ? -validRayDegrees : validRayDegrees, chestUp) * chestFront;
            
            _shouldHandIK = Physics.Raycast(origin, direction, out _handData.HandHitInfo, _handData.ArmLength, layerMask);
            
            if (_shouldHandIK)
            {
                PlaceHand();
                RotateHand();
            }
            
            if (enableDebug)
            {
                Debug.Log($"diffDegrees: {diffDegrees}");
                Debug.DrawRay(origin, direction * _handData.ArmLength, Color.red);
            }
        }
        
        /// <summary>
        /// 手首を設置する。
        /// </summary>
        private void PlaceHand()
        {
            _handData.CurrentHandPosition = _handData.HandHitInfo.point;
        }

        /// <summary>
        /// 手首を回転させる。
        /// </summary>
        private void RotateHand()
        {
            _handData.CurrentHandRotation = Quaternion.LookRotation(animator.GetBoneTransform(_handData.Hand).eulerAngles, _handData.HandHitInfo.normal);
        }

        private void CountPlaceTime()
        {
            if (_weight >= 1f - Mathf.Epsilon) _currentPlaceTime += Time.deltaTime;
            
            if (enableDebug) Debug.Log($"currentPlaceTime: {_currentPlaceTime}");
        }
    }
}