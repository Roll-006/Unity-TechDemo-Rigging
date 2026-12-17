using System;
using UnityEngine;

namespace Rigging.Demo.Characters
{
    /// <summary>
    /// 腕のボーン情報
    /// </summary>
    [Serializable]
    public struct ArmBoneData
    {
        public HumanBodyBones UpperArm;
        public HumanBodyBones LowerArm;
        public HumanBodyBones Hand;
        [NonSerialized] public float ArmLength;
    }
}