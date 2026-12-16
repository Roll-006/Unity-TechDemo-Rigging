using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;

namespace Rigging.Core
{
    public class CameraManager : Singleton<CameraManager>
    {
        /// <summary>
        /// null チェック推奨
        /// </summary>
        public CinemachineBrain ActiveBrain => CinemachineBrain.ActiveBrainCount > 0 ? CinemachineBrain.GetActiveBrain(CinemachineBrain.ActiveBrainCount - 1) : null;
        
        /// <summary>
        /// null チェック推奨
        /// </summary>
        public Camera OutputCamera => ActiveBrain?.OutputCamera;

        public Vector3 ProjectedForward
        {
            get
            {
                if (OutputCamera == null) return Vector3.forward;
            
                var forward = OutputCamera.transform.forward;
                forward.y = 0f;
                return forward.normalized;
            }
        }
        
        public Vector3 ProjectedRight
        {
            get
            {
                if (OutputCamera == null) return Vector3.right;
            
                var right = OutputCamera.transform.right;
                right.y = 0f;
                return right.normalized;
            }
        }

        /// <summary>
        /// null チェック推奨
        /// </summary>
        public CinemachineCamera ActiveCinemachine => ActiveBrain?.ActiveVirtualCamera as CinemachineCamera;
        
        private readonly List<CinemachineCamera> _cinemachines = new();
        private readonly List<CinemachineStateDrivenCamera> _stateDrivenCameras = new();
        
        public void PushCinemachine(CinemachineCamera cinemachine)
        {
            if (cinemachine == null) return;
            _cinemachines.Remove(cinemachine);
            _cinemachines.Add(cinemachine);
            ApplyPriorityCinemachine();
        }

        public void RemoveCinemachine(CinemachineCamera cinemachine)
        {
            if (cinemachine == null) return;
            if (!_cinemachines.Remove(cinemachine)) return;
            cinemachine.Priority = 0;
            ApplyPriorityCinemachine();
        }

        private void ApplyPriorityCinemachine()
        {
            for (var i = 0; i < _cinemachines.Count; i++)
            {
                _cinemachines[i].Priority = i + 1;
            }
        }
        
        public void PushCinemachineStateDrivenCamera(CinemachineStateDrivenCamera stateDrivenCamera)
        {
            if (stateDrivenCamera == null) return;
            _stateDrivenCameras.Remove(stateDrivenCamera);
            _stateDrivenCameras.Add(stateDrivenCamera);
            ApplyPriorityCinemachineStateDrivenCamera();
        }

        public void RemoveCinemachineStateDrivenCamera(CinemachineStateDrivenCamera stateDrivenCamera)
        {
            if (stateDrivenCamera == null) return;
            if (!_stateDrivenCameras.Remove(stateDrivenCamera)) return;
            stateDrivenCamera.Priority = 0;
            ApplyPriorityCinemachineStateDrivenCamera();
        }

        private void ApplyPriorityCinemachineStateDrivenCamera()
        {
            for (var i = 0; i < _stateDrivenCameras.Count; i++)
            {
                _stateDrivenCameras[i].Priority = i + 1;
            }
        }
        
        protected override void OnDispose()
        {

        }
    }
}