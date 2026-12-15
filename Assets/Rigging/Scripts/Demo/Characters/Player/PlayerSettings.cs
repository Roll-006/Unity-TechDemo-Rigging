using UnityEngine;

namespace Rigging.Demo.Characters.Player
{
    public class PlayerSettings : MonoBehaviour
    {
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerFacing playerFacing;
        [SerializeField] private LowerBodyTurn lowerBodyTurn;
        [SerializeField] private IKHumanoidHandPlacementWall handPlacementWall;

        private readonly MoveData _moveData = new();
        
        private void Awake()
        {
            playerMovement.MoveData = _moveData;
            playerFacing.Initialize(_moveData);
            lowerBodyTurn.Initialize(_moveData);
            handPlacementWall.Initialize(_moveData);
        }
    }
}