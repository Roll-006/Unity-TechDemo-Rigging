using System.Collections.Generic;
using Rigging.Common;
using UnityEngine;
using UnityEngine.Animations;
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
        private class IKOneHandData
        {
            public readonly AvatarIKGoal IKGoal;
            public readonly int Priority;
            public readonly ArmBoneData ArmBoneData;
            public bool wasSuccessful;
            public Vector3 CurrentHandPosition;
            public Quaternion CurrentHandRotation;
            public RaycastHit HandHitInfo;
            public float Weight;

            public IKOneHandData(AvatarIKGoal ikGoal, int priority, ArmBoneData armBoneData)
            {
                IKGoal = ikGoal;
                Priority = priority;
                ArmBoneData = armBoneData;
            }
        }
        
        [SerializeField] private bool enableDebug;
        [SerializeField] private Animator animator;
        [SerializeField] private WallTouchDetector wallTouchDetector;
        [SerializeField] private int leftHandPriority;
        [SerializeField] private int rightHandPriority;
        [SerializeField] private LayerMask layerMask;
        [SerializeField, Min(0f)] private float placeTime;
        [NotKeyable, SerializeField] private Axis upperChestFront;
        [NotKeyable, SerializeField] private Axis upperChestUp;
        [SerializeField, Min(0f)] private float validRayDegrees;
        [SerializeField, Range(0f, 1f)] private float distanceHandToWall;
        [SerializeField, Min(0f)] private float handTowardSpeed;
        [SerializeField, Min(0f)] private float rotateSpeed;
        
        private readonly List<IKOneHandData> _hands = new();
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
                foreach (var hand in _hands) hand.wasSuccessful = false;
            }
            else if (!wallTouchDetector.IsTouchWall)
            {
                _currentPlaceTime = 0f;
                foreach (var hand in _hands) hand.wasSuccessful = false;
            }
            else if (_currentPlaceTime >= placeTime)
            {
                foreach (var hand in _hands) hand.wasSuccessful = false;
            }
            else
            {
                HandIK();
                CountPlaceTime();
            }

            foreach (var hand in _hands)
            {
                var targetWeight = hand.wasSuccessful ? 1f : 0f;
                hand.Weight = Mathf.MoveTowards(hand.Weight, targetWeight, handTowardSpeed * Time.deltaTime);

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

            foreach (var hand in _hands)
            {
                if (hand.wasSuccessful)
                {
                    Gizmos.DrawWireSphere(hand.CurrentHandPosition, 0.1f);
                }
            }
        }

        public void Initialize(MoveData moveData)
        {
            _moveData = moveData;
        }
        
        private void InitializeIKHandData()
        {
            if (animator.GetBoneTransform(HumanBodyBones.LeftHand) != null)
            {
                var armBoneData = new ArmBoneData(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
                armBoneData.ArmLength = GetArmLength(armBoneData);
                _hands.Add(new(AvatarIKGoal.LeftHand, leftHandPriority, armBoneData));
            }
            
            if (animator.GetBoneTransform(HumanBodyBones.RightHand) != null)
            {
                var armBoneData = new ArmBoneData(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
                armBoneData.ArmLength = GetArmLength(armBoneData);
                _hands.Add(new(AvatarIKGoal.RightHand, rightHandPriority, armBoneData));
            }
            
            _hands.Sort((a, b) => b.Priority.CompareTo(a.Priority));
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
            foreach (var hand in _hands)
            {
                var origin = animator.GetBoneTransform(hand.ArmBoneData.UpperArm).position;
                var chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
                var chestFront = chest.TransformDirection(MathUtility.ConvertAxis(upperChestFront));
                var chestUp = chest.TransformDirection(MathUtility.ConvertAxis(upperChestUp));
                var diffDegrees = Mathf.Abs(Vector3.SignedAngle(_lastMoveDirection, chestFront, chestUp));
                var direction = diffDegrees <= validRayDegrees ? 
                    _lastMoveDirection : 
                    Quaternion.AngleAxis(hand.IKGoal == AvatarIKGoal.LeftHand ? -validRayDegrees : validRayDegrees, chestUp) * chestFront;
                
                hand.wasSuccessful = Physics.Raycast(origin, direction, out hand.HandHitInfo, hand.ArmBoneData.ArmLength, layerMask);

                if (enableDebug)
                {
                    Debug.Log($"IKGoal: {hand.IKGoal}, 成功したかどうか: {hand.wasSuccessful}");
                }
                
                if (hand.wasSuccessful) break;
            }
            
            PlaceHand();
            RotateHand();
        }

        /// <summary>
        /// 手首を設置する。
        /// </summary>
        private void PlaceHand()
        {
            foreach (var hand in _hands)
            {
                if (hand.wasSuccessful)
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
            foreach (var hand in _hands)
            {
                if (hand.wasSuccessful)
                {
                    hand.CurrentHandRotation = Quaternion.FromToRotation(transform.up, hand.HandHitInfo.normal) * transform.rotation;
                }
            }
        }

        private void CountPlaceTime()
        {
            foreach (var hand in _hands)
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