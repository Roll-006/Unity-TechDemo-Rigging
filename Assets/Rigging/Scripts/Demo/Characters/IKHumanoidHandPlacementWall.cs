using UnityEngine;

namespace Rigging.Demo.Characters
{
    /// <summary>
    /// IK の片手首情報
    /// </summary>
    public struct IKOneHandData
    {
        public AvatarIKGoal IKGoal;
        public Vector3 CurrentHandPosition;
        public Quaternion CurrentHandRotation;
        public Vector3 HandVelocity;
        public RaycastHit HandHitInfo;
        public float ArmLength;
        public float DistanceHandToUpperArm;
        public float Weight;
    }
    
    /// <summary>
    /// 人型モデルの手首を IK により壁に設置させる。
    /// </summary>
    public class IKHumanoidHandPlacementWall : MonoBehaviour
    {
        [SerializeField] private bool enableDebug;
        [SerializeField] private Animator animator;
        [SerializeField] private LayerMask layerMask;

        private void Awake()
        {
            #if !UNITY_EDITOR
            enableDebug = false;
            #endif
        }

        private void Start()
        {
            
        }

        private void OnAnimatorIK(int layerIndex)
        {
            
        }
    }
}