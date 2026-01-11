using UnityEngine;

/// <summary>
/// Example script showing how to listen to card played events.
/// This can be used to trigger custom logic when cards are played, such as:
/// - Visual effects
/// - Sound effects
/// - Custom game mechanics
/// - Statistics tracking
/// </summary>
public class CardPlayedEventListener : MonoBehaviour
{
    private void OnEnable()
    {
        // Subscribe to the card played event when this script is enabled
        if (TurnController.Instance != null)
        {
            TurnController.Instance.OnCardPlayed += HandleCardPlayed;
        }
    }

    private void OnDisable()
    {
        // Unsubscribe from the card played event when this script is disabled
        if (TurnController.Instance != null)
        {
            TurnController.Instance.OnCardPlayed -= HandleCardPlayed;
        }
    }

    private void Start()
    {
        // Subscribe to the card played event at start if TurnController wasn't ready in OnEnable
        if (TurnController.Instance != null)
        {
            TurnController.Instance.OnCardPlayed += HandleCardPlayed;
        }
    }

    /// <summary>
    /// This method is called whenever a card is played.
    /// </summary>
    /// <param name="card">The card that was played</param>
    /// <param name="slot">The slot where the card was placed</param>
    private void HandleCardPlayed(Card card, Slot slot)
    {
        // Example: Log the card played
        Debug.Log($"Card played: {card.CardData.CardNameKey} by {card.Team} team in slot at position {slot.transform.position}");

        // Add your custom logic here
        // For example:
        // - Play a sound effect
        // - Trigger a visual effect
        // - Update UI
        // - Track statistics
        // - Custom game mechanics
    }
}
