using UnityEngine;

namespace Rigging.Demo.Characters
{
    public class MoveData
    {
        public Vector3 MoveDirection;
        public bool IsMoving => MoveDirection.sqrMagnitude > Mathf.Epsilon;
        public bool WillStopMovement;
    }
}