using System.Linq;
using UnityEngine;

public class PlayerTurnState : BaseState
{
    /// <summary>
    /// Called when a state start.
    /// </summary>
    public override void Enter()
    {
        turnController.ResetEnergy();
        turnController.TurnEnded = false;
        turnController.TeamTurn = Team.BLUE;
        turnController.TurnIndicator.transform.position = new Vector3(Mathf.Abs(turnController.TurnIndicator.transform.position.x),
                                                                    turnController.TurnIndicator.transform.position.y,
                                                                    turnController.TurnIndicator.transform.position.z);
        GameController.Instance.UpdateRaycastPhysics(1 << LayerMask.NameToLayer("PlayerCard"));
    }

    /// <summary>
    /// Called when a state finish.
    /// </summary>
    public override void Exit()
    {
        GameController.Instance.UpdateRaycastPhysics(1 << LayerMask.NameToLayer("Nothing"));
    }

    /// <summary>
    /// Called by the state every frame.
    /// </summary>
    public override void UpdateLogic()
    {
        // Player has unlimited time to take their turn
        // Turn ends when energy drops below 1 (handled by TurnController.ConsumeEnergy)
        
        if (turnController.TurnEnded)
        {
            if (GameController.Instance.Board.Slots.Any(slot => !slot.Occupied))
            {
                turnController.ChangeState(new EnemyTurnState());
            }
            else
            {
                turnController.ChangeState(new EndMatchState());
            }
        }
    }
}
