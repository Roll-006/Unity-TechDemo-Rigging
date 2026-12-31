using System;
using UnityEngine;

namespace Rigging.Demo.Characters
{
    [Serializable]
    public struct WallStopMovementData
    {
        [Min(0f)] public float RayOffset;
        [Min(0f)] public float CastRadius;
        //[Min(1f)] public float RayLength;
        [Min(0f)] public float ContactDistance;
        [Min(0f)] public float RayScale;
        public LayerMask LayerMask;
        [Min(0f)] public float StopDegrees;
    }
}