using UnityEngine;

namespace Rigging.Common
{
    public class CameraPivotShareAxis : MonoBehaviour
    {
        public Vector2 Axis { get; private set; }
        public Vector2 Input { get; private set; }
        public Vector2 Noise { get; private set; }
        
        public void SetNoise(Vector2 noise)
        {
            Noise = noise;
        }
        
        public void AddInput(Vector2 input)
        {
            Input = input;
            Axis += Input;
        }
        
        public void ApplyLimit(CameraPivotLimitData limitData)
        {
            var axis = Axis;
            
            axis.x = limitData.IsWrapYaw ? MathUtility.Wrap(Axis.x, limitData.MinYaw, limitData.MaxYaw) : 
                Mathf.Clamp(Axis.x, limitData.MinYaw, limitData.MaxYaw);
            
            axis.y = limitData.IsWrapPitch ? MathUtility.Wrap(Axis.y, limitData.MinPitch, limitData.MaxPitch) : 
                Mathf.Clamp(Axis.y, limitData.MinPitch, limitData.MaxPitch);
            
            Axis = axis;
        }
    }
}