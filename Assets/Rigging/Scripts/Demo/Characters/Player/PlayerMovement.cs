using System.Collections.Generic;
using Rigging.Core;
using Rigging.Common;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rigging.Demo.Characters.Player
{
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private bool enableDebug;
        [SerializeField] private PlayerInput playerInput;
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference sprintAction;
        [SerializeField] private InputActionReference crouchAction;
        [SerializeField] private Animator animator;
        [SerializeField] private new Rigidbody rigidbody;
        [SerializeField] private float towardSpeed;
        [SerializeField] private WallStopMovementData wallStopMovementData;

        public MoveData MoveData;
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }

        private bool CanStopMovement => _walls.Count > 0;
        
        private Vector2 _inputAxis;
        private Vector3 _localMoveDirection;
        private readonly List<Collider> _walls = new();

        private void Awake()
        {
            #if !UNITY_EDITOR
            enableDebug = false;
            #endif
            
            Debugger.ValidateSerializeField(playerInput, this);
            Debugger.ValidateSerializeField(moveAction, this);
            Debugger.ValidateSerializeField(sprintAction, this);
            Debugger.ValidateSerializeField(crouchAction, this);
            Debugger.ValidateSerializeField(animator, this);
            Debugger.ValidateSerializeField(rigidbody, this);
        }

        private void OnEnable()
        {
            playerInput.onActionTriggered += OnActionTriggered;
        }

        private void OnDisable()
        {
            playerInput.onActionTriggered -= OnActionTriggered;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if ((wallStopMovementData.LayerMask.value & (1 << collision.gameObject.layer)) != 0)
            {
                _walls.Add(collision.collider);
            }
        }

        private void OnCollisionExit(Collision collision)
        {
            if ((wallStopMovementData.LayerMask.value & (1 << collision.gameObject.layer)) != 0)
            {
                _walls.Remove(collision.collider);
            }
        }

        private void Update()
        {
            rigidbody.angularVelocity = Vector3.zero;
            UpdateMoveDirection();
            UpdateAnimatorParameters();
        }

        private void OnActionTriggered(InputAction.CallbackContext context)
        {
            if (OnMove(context)) return;
            if (OnSprint(context)) return;
            if (OnCrouch(context)) return;
        }

        private bool OnMove(InputAction.CallbackContext context)
        {
            if (context.action != moveAction.action) return false;

            switch (context.phase)
            {
                case InputActionPhase.Performed:
                    _inputAxis = context.ReadValue<Vector2>();
                    break;

                case InputActionPhase.Canceled:
                    _inputAxis = Vector2.zero;
                    break;
            }

            return true;
        }

        private bool OnSprint(InputAction.CallbackContext context)
        {
            if (context.action != sprintAction.action) return false;

            switch (context.phase)
            {
                case InputActionPhase.Started:
                    IsSprinting = !IsSprinting;
                    IsCrouching = false;
                    break;
            }

            return true;
        }

        private bool OnCrouch(InputAction.CallbackContext context)
        {
            if (context.action != crouchAction.action) return false;

            switch (context.phase)
            {
                case InputActionPhase.Started:
                    IsCrouching = !IsCrouching;
                    IsSprinting = false;
                    break;
            }

            return true;
        }

        public void StopSprint()
        {
            IsSprinting = false;
        }

        private void UpdateMoveDirection()
        {
            // 入力をカメラ基準のベクトルに変換
            var cameraManager = CameraManager.I;
            var targetMoveDirection = cameraManager.ProjectedRight * _inputAxis.x + cameraManager.ProjectedForward * _inputAxis.y;
            targetMoveDirection = Vector3.ClampMagnitude(targetMoveDirection, 1f);
            
            if (CanStopMovement)
            {
                WallStopMovementCalculator.StopMovement(wallStopMovementData, transform.position, ref targetMoveDirection, enableDebug);
            }
            
            MoveData.MoveDirection = Vector3.MoveTowards(MoveData.MoveDirection, targetMoveDirection, towardSpeed * Time.deltaTime);
            
            _localMoveDirection = transform.InverseTransformDirection(MoveData.MoveDirection);
        }

        private void UpdateAnimatorParameters()
        {
            animator.SetBool(AnimatorParameters.IsMoving, MoveData.IsMoving);
            animator.SetBool(AnimatorParameters.IsSprinting, IsSprinting);
            animator.SetBool(AnimatorParameters.IsCrouching, IsCrouching);
            animator.SetFloat(AnimatorParameters.PlayerMoveDirectionX, _localMoveDirection.x);
            animator.SetFloat(AnimatorParameters.PlayerMoveDirectionZ, _localMoveDirection.z);
        }
    }
}