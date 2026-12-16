using UnityEngine;

namespace Rigging.Demo.Characters
{
    /// <summary>
    /// 腕のボーン情報
    /// </summary>
    public struct ArmBoneData
    {
        public readonly HumanBodyBones UpperArm;
        public readonly HumanBodyBones LowerArm;
        public readonly HumanBodyBones Hand;
        public float ArmLength;

        public ArmBoneData(HumanBodyBones upperArm, HumanBodyBones lowerArm, HumanBodyBones hand)
        {
            UpperArm = upperArm;
            LowerArm = lowerArm;
            Hand = hand;
            ArmLength = 0f;
        }
    }
}