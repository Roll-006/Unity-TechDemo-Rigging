using R3;
using Rigging.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace Rigging.Demo.Characters.Player
{
    public class PlayerStateDrivenCameraPriorityOperator : MonoBehaviour
    {
        [SerializeField] private Shooter shooter;
        [SerializeField] private CinemachineStateDrivenCamera baseStateDrivenCamera;
        [SerializeField] private CinemachineStateDrivenCamera aimStateDrivenCamera;

        private int _gunLayerIndex;

        private void Awake()
        {
            Debugger.ValidateSerializeField(shooter, this);
            Debugger.ValidateSerializeField(baseStateDrivenCamera, this);
            Debugger.ValidateSerializeField(aimStateDrivenCamera, this);
            
            CameraManager.I.PushCinemachineStateDrivenCamera(baseStateDrivenCamera);
        }

        private void Start()
        {
            shooter.IsAiming
                .Subscribe(OnOperatorPriorityAimStateDrivenCamera)
                .AddTo(this);
        }
        
        private void OnOperatorPriorityAimStateDrivenCamera(bool isAiming)
        {
            if (isAiming)
            {
                CameraManager.I.PushCinemachineStateDrivenCamera(aimStateDrivenCamera);
            }
            else
            {
                CameraManager.I.RemoveCinemachineStateDrivenCamera(aimStateDrivenCamera);
            }
        }
    }
}