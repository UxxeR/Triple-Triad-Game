using System;
using UnityEngine;

public class TurnController : MonoBehaviour
{
    public static TurnController Instance { get; private set; }
    private BaseState currentState;
    [field: SerializeField] public Team TeamTurn { get; set; }
    [field: SerializeField] public SpriteRenderer TurnIndicator { get; set; }
    [field: SerializeField] public int CurrentEnergy { get; set; }
    public const int STARTING_ENERGY = 1;
    [HideInInspector] public bool TurnEnded { get; set; } = false;
    
    // Events
    public Action<float, bool> OnVisibilityUpdated { get; set; }
    public Action<Color, string> OnTurnUpdated { get; set; }
    public Action<int> OnEnergyUpdated { get; set; }
    public Action<Card, Slot> OnCardPlayed { get; set; }

    // Turn lifecycle (for persistent effects)
    public Action<Team> OnTurnStarted { get; set; }
    public Action<Team> OnTurnEnded { get; set; }

    /// <summary>
    /// Update the visibility of the turn UI.
    /// </summary>
    /// <param name="alpha">The new alpha of the window, [0f,1f]</param>
    public void UpdateTurnVisibility(float alpha, bool end = false)
    {
        if (OnVisibilityUpdated != null)
        {
            OnVisibilityUpdated(alpha, end);
        }
    }

    /// <summary>
    /// Update the color and text of the turn UI.
    /// </summary>
    /// <param name="backgroundColor">New color.</param>
    /// <param name="text">New text.</param>
    public void UpdateTurnWindow(Color backgroundColor, string text)
    {
        if (OnTurnUpdated != null)
        {
            OnTurnUpdated(backgroundColor, text);
        }
    }

    /// <summary>
    /// Reset energy to starting value at the beginning of a turn.
    /// </summary>
    public void ResetEnergy()
    {
        CurrentEnergy = STARTING_ENERGY;
        UpdateEnergyUI();
    }

    /// <summary>
    /// Consume energy when a card is played.
    /// </summary>
    /// <param name="energyCost">The energy cost of the card.</param>
    /// <returns>True if the energy was successfully consumed, false otherwise.</returns>
    public bool ConsumeEnergy(int energyCost)
    {
        if (CurrentEnergy >= energyCost)
        {
            CurrentEnergy -= energyCost;
            UpdateEnergyUI();
            
            // Check if turn should end
            if (CurrentEnergy < 1)
            {
                TurnEnded = true;
            }
            
            return true;
        }
        return false;
    }

    /// <summary>
    /// Update the energy UI display.
    /// </summary>
    private void UpdateEnergyUI()
    {
        if (OnEnergyUpdated != null)
        {
            OnEnergyUpdated(CurrentEnergy);
        }
    }

    /// <summary>
    /// Trigger the card played event.
    /// </summary>
    /// <param name="card">The card that was played.</param>
    /// <param name="slot">The slot where the card was placed.</param>
    public void TriggerCardPlayed(Card card, Slot slot)
    {
        if (OnCardPlayed != null)
        {
            OnCardPlayed(card, slot);
        }
    }

    public void TriggerTurnStarted()
    {
        if (OnTurnStarted != null)
        {
            OnTurnStarted(TeamTurn);
        }
    }

    public void TriggerTurnEnded()
    {
        if (OnTurnEnded != null)
        {
            OnTurnEnded(TeamTurn);
        }
    }

    /// <summary>
    /// First method that will be called when a script is enabled. Only called once.
    /// </summary>
    private void Awake()
    {
        Instance = this;
    }

    /// <summary>
    /// Change the current state of the game.
    /// </summary>
    /// <param name="nextState">Next state.</param>
    public void ChangeState(BaseState nextState)
    {
        // Signal end of the current team's turn before switching.
        if (currentState != null)
        {
            TriggerTurnEnded();
        }

        currentState?.Exit();
        currentState = nextState;
        currentState?.Enter();

        // Signal start of the new team's turn after Enter() has updated TeamTurn.
        TriggerTurnStarted();
    }

    /// <summary>
    /// Called every frame.
    /// </summary>
    private void Update()
    {
        if (currentState != null)
        {
            currentState.UpdateLogic();
        }
    }
}
