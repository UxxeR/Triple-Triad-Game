using System.Linq;
using UnityEngine;

public class EnemyTurnState : BaseState
{
    private float timeToAction = 0f;
    private float timeToCalculateCardPosition = 0f;
    private float behaviourProbability = 1f;
    private float MAX_THINKING_TIME;
    private bool finished = false;
    private bool calculating = false;
    private bool cardDrawn = false;
    private bool cardPlayed = false; // Track if card has been played this turn

    /// <summary>
    /// Called when a state start.
    /// </summary>
    public override void Enter()
    {
        finished = false;
        calculating = false;
        cardDrawn = false;
        cardPlayed = false; // Reset the flag
        timeToAction = 0f;
        turnController.ResetEnergy();
        turnController.TeamTurn = Team.RED;
        turnController.TurnEnded = false; // Reset turn ended flag
        MAX_THINKING_TIME = UnityEngine.Random.Range(0.7f, 1.2f);
        turnController.TurnIndicator.transform.position = new Vector3(Mathf.Abs(turnController.TurnIndicator.transform.position.x) * -1,
                                                                    turnController.TurnIndicator.transform.position.y,
                                                                    turnController.TurnIndicator.transform.position.z);
        
        // Draw cards at the start of AI's turn
        if (AIController.Instance != null)
        {
            AIController.Instance.DrawTurnCards();
            cardDrawn = true;
        }
    }

    /// <summary>
    /// Called when a state finish.
    /// </summary>
    public override void Exit()
    {
        // Card removal now happens before placement in UpdateLogic()
        // No need to remove it again here
    }

    /// <summary>
    /// Called by the state every frame.
    /// </summary>
    public override void UpdateLogic()
    {
        timeToAction += Time.deltaTime;
        timeToCalculateCardPosition += Time.deltaTime;

        // Check if AI has any playable cards
        bool hasPlayableCards = AIController.Instance != null 
            ? AIController.Instance.HasPlayableCards(turnController.CurrentEnergy)
            : GameController.Instance.GameCards.Any(card => !card.Placed && card.Team == Team.RED);

        if (!hasPlayableCards && !cardPlayed)
        {
            // AI has no playable cards, skip turn
            Debug.Log("AI has no playable cards, ending turn.");
            turnController.TurnEnded = true;
        }

        if (timeToCalculateCardPosition > 0.3f && !calculating && hasPlayableCards && !cardPlayed)
        {
            if (UnityEngine.Random.Range(0f, 1f) < behaviourProbability)
            {
                calculating = true;
                AdvancedAI(Team.RED);
                finished = true;
            }
            else
            {
                calculating = true;
                BasicAI(Team.RED);
                finished = true;
            }
        }

        // Play the card once the thinking time is over and only if not already played
        if (timeToAction >= MAX_THINKING_TIME && finished && cardSelected != null && !cardPlayed)
        {
            cardPlayed = true; // Mark as played before placing
            
            // Consume energy before placing
            if (!turnController.ConsumeEnergy(cardDataSelected.EnergyCost))
            {
                Debug.LogWarning("AI tried to play a card without enough energy!");
                turnController.TurnEnded = true;
                return;
            }
            
            // IMPORTANT: Remove card from AI's hand BEFORE placing it
            // This prevents the card's own effects from targeting itself (e.g., Sunflower buffing itself)
            if (AIController.Instance != null && cardDataSelected != null)
            {
                AIController.Instance.RemoveCardFromHand(cardDataSelected);
            }
            
            // Use the unified PlaceCard method
            slotSelected.PlaceCard(cardSelected);
            
            // Turn end is now handled by ConsumeEnergy when energy < 1
        }
        
        // Check if turn ended after AI plays
        if (turnController.TurnEnded)
        {
            if (GameController.Instance.Board.Slots.Any(slot => !slot.Occupied))
            {
                turnController.ChangeState(new PlayerTurnState());
            }
            else
            {
                turnController.ChangeState(new EndMatchState());
            }
        }
    }
}
