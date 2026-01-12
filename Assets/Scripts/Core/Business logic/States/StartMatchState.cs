using UnityEngine;
using UnityEngine.Localization.Settings;

public class StartMatchState : BaseState
{
    private float timeToDecideTurn = 0f;
    private bool turnDecided = false;
    private bool handsInitialized = false;

    /// <summary>
    /// Called when a state start.
    /// </summary>
    public override void Enter()
    {
        GameController.Instance.UpdateRaycastPhysics(1 << LayerMask.NameToLayer("Nothing"));
        timeToDecideTurn = 0f;
        turnDecided = false;
        handsInitialized = false;
        turnController.UpdateTurnWindow(new CustomColorAttribute("#131313").HexadecimalToRGBColor(), LocalizationSettings.StringDatabase.GetLocalizedString("Game", "RollingDice"));
        turnController.UpdateTurnVisibility(1f);
        
        // Initialize both player's and AI's starting hands
        InitializeStartingHands();
    }

    /// <summary>
    /// Called when a state finish.
    /// </summary>
    public override void Exit()
    {
        turnController.UpdateTurnVisibility(0f);
    }

    /// <summary>
    /// Called by the state every frame.
    /// </summary>
    public override void UpdateLogic()
    {
        timeToDecideTurn += Time.deltaTime;

        if (timeToDecideTurn >= 1f && !turnDecided)
        {
            DecideTeamTurn();
        }

        if (timeToDecideTurn >= 2f && turnDecided)
        {
            turnController.TurnIndicator.color = new CustomColorAttribute("#000000F7").HexadecimalToRGBColor();

            if (turnController.TeamTurn == Team.BLUE)
            {
                turnController.ChangeState(new PlayerTurnState());
            }
            else
            {
                turnController.ChangeState(new EnemyTurnState());
            }
        }
    }

    /// <summary>
    /// Initialize starting hands for both player and AI.
    /// </summary>
    private void InitializeStartingHands()
    {
        if (handsInitialized) return;
        
        // Initialize AI's deck and draw starting hand
        if (AIController.Instance != null)
        {
            AIController.Instance.ResetForNewMatch();
            AIController.Instance.DrawStartingHand();
            Debug.Log($"StartMatchState: AI drew starting hand of {AIController.Instance.HandCount} cards.");
        }
        else
        {
            Debug.LogWarning("StartMatchState: AIController.Instance is null. AI will use fallback card selection.");
        }
        
        // Initialize player's starting hand (if using HandZone system)
        InitializePlayerHand();
        
        handsInitialized = true;
    }

    /// <summary>
    /// Initialize the player's starting hand.
    /// </summary>
    private void InitializePlayerHand()
    {
        HandZone handZone = Object.FindObjectOfType<HandZone>();
        if (handZone != null)
        {
            // Draw 3 starting cards for the player
            int startingCards = 3;
            for (int i = 0; i < startingCards; i++)
            {
                if (!handZone.IsHandFull())
                {
                    handZone.DrawCard();
                }
            }
            Debug.Log($"StartMatchState: Player drew starting hand of {handZone.GetHandSize()} cards.");
        }
    }

    /// <summary>
    /// Decide a turn randomly.
    /// </summary>
    public void DecideTeamTurn()
    {
        string teamTurnTextKey;
        turnController.TeamTurn = (Team)Random.Range(0, System.Enum.GetNames(typeof(Team)).Length);

        if (turnController.TeamTurn == Team.BLUE)
        {
            teamTurnTextKey = "BlueTurn";
        }
        else
        {
            teamTurnTextKey = "RedTurn";
        }

        turnController.UpdateTurnWindow(GenericAttribute.GetAttribute<CustomColorAttribute>(turnController.TeamTurn).HexadecimalToRGBColor(), LocalizationSettings.StringDatabase.GetLocalizedString("Game", teamTurnTextKey));
        turnDecided = true;
    }
}
