using Rigging.Core;
using Rigging.Common;
using UnityEngine;

namespace Rigging.Demo.Characters.Player
{
    public class LowerBodyTurn : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private CameraPivotShareAxis shareAxis;
        [SerializeField] private PlayerFacing playerFacing;
        [SerializeField] private float turnSpeedMultiplier;
        [SerializeField] private float towardSpeed;

        private float CameraInputSizeX => Mathf.Abs(shareAxis.Input.x);
        private bool IsMovingCamera => CameraInputSizeX > Mathf.Epsilon;
        private float TurnSpeed => CameraInputSizeX * turnSpeedMultiplier;
        
        private MoveData _moveData;
        private int _lowerBodyTurnLayerIndex;

        void Awake()
        {
            Debugger.ValidateSerializeField(animator, this);
            Debugger.ValidateSerializeField(playerFacing, this);

            _lowerBodyTurnLayerIndex = animator.GetLayerIndex(AnimatorLayers.LowerBodyTurnLayer);
        }

        private void Update()
        {
            UpdateAnimatorParameters();
            LayerWeightUpdater.UpdateLayerWeight(animator, _lowerBodyTurnLayerIndex, IsActiveLayer(), towardSpeed);
        }
        
        public void Initialize(MoveData moveData)
        {
            _moveData = moveData;
        }

        private void UpdateAnimatorParameters()
        {
            animator.SetFloat(AnimatorParameters.TurnSpeed, TurnSpeed);
            animator.SetFloat(AnimatorParameters.CameraMoveDirectionX, shareAxis.Input.x);
        }
        
        private bool IsActiveLayer()
        {
            if (_moveData.IsMoving) return false;
            if (!playerFacing.IsSyncCameraForward) return false;
            if (!IsMovingCamera) return false;

            return true;
        }
    }
}