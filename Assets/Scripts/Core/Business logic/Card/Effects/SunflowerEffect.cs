using UnityEngine;

/// <summary>
/// Sunflower Effect: When played, boost (+1 power to) all cards in your hand.
/// </summary>
[CreateAssetMenu(fileName = "SunflowerEffect", menuName = "Card/Effects/Sunflower", order = 1)]
public class SunflowerEffect : CardEffect
{
    [SerializeField] private int buffAmount = 1;
    
    /// <summary>
    /// Execute the sunflower effect when the card is played.
    /// Buffs all cards in the playing team's hand.
    /// </summary>
    public override void Execute(Card playedCard, Slot slot)
    {
        int cardsBoosted = 0;
        
        if (playedCard.Team == Team.BLUE)
        {
            // Player's team - buff the HandZone
            if (HandZone.Instance != null)
            {
                // Buff visual cards in hand
                foreach (DraggableCard draggableCard in HandZone.Instance.Cards)
                {
                    if (draggableCard != null && draggableCard.CardData != null && draggableCard.CardData.Power != null)
                    {
                        // Increase power on all sides, clamping between 1 and 10
                        for (int i = 0; i < draggableCard.CardData.Power.Length; i++)
                        {
                            draggableCard.CardData.Power[i] = Mathf.Clamp(draggableCard.CardData.Power[i] + buffAmount, 1, 10);
                        }
                        
                        // Mark as buffed and refresh display with green text
                        draggableCard.CardData.IsBuffedInHand = true;
                        draggableCard.RefreshPowerDisplayBuffed();
                        cardsBoosted++;
                    }
                }
                
                Debug.Log($"SunflowerEffect: Buffed {cardsBoosted} player hand cards by +{buffAmount}");
            }
            else
            {
                Debug.LogWarning("SunflowerEffect: HandZone.Instance is null, cannot buff player's hand.");
            }
        }
        else if (playedCard.Team == Team.RED)
        {
            // AI's team - buff the AI's hand (CardData only)
            if (AIController.Instance != null && !AIController.Instance.IsHandEmpty)
            {
                foreach (CardData cardData in AIController.Instance.Hand)
                {
                    if (cardData != null && cardData.Power != null)
                    {
                        for (int i = 0; i < cardData.Power.Length; i++)
                        {
                            cardData.Power[i] = Mathf.Clamp(cardData.Power[i] + buffAmount, 1, 10);
                        }
                        // Mark as buffed so it shows green text when played
                        cardData.IsBuffedInHand = true;
                        cardsBoosted++;
                    }
                }
                Debug.Log($"SunflowerEffect: Buffed {cardsBoosted} AI hand cards by +{buffAmount}");
            }
            else
            {
                Debug.LogWarning("SunflowerEffect: AIController.Instance is null or hand is empty.");
            }
        }
        
        if (cardsBoosted > 0)
        {
            Debug.Log($"SunflowerEffect: Boosted {cardsBoosted} cards in {playedCard.Team}'s hand by +{buffAmount}");
        }
    }
    
    /// <summary>
    /// Simulate the sunflower effect for AI calculation.
    /// </summary>
    public override int Simulate(Card playedCard, Slot slot)
    {
        int handSize = 0;
        
        if (playedCard.Team == Team.BLUE)
        {
            // Player's team
            if (HandZone.Instance != null)
            {
                handSize = HandZone.Instance.GetHandSize();
            }
        }
        else if (playedCard.Team == Team.RED)
        {
            // AI's team
            if (AIController.Instance != null)
            {
                handSize = AIController.Instance.HandCount;
            }
        }
        
        // Each card buffed is worth 1 point per buff amount
        // Buffing your own hand is valuable
        return handSize * buffAmount;
    }
}
