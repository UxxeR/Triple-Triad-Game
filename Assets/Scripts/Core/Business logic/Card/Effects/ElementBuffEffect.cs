using System.Linq;
using UnityEngine;

/// <summary>
/// Buffs all cards currently on the board that share the same element as this card.
/// </summary>
[CreateAssetMenu(fileName = "ElementBuffEffect", menuName = "Card/Effects/Element Buff", order = 0)]
public class ElementBuffEffect : CardEffect
{
    [SerializeField] private int buffAmount = 1;
    [Tooltip("Should this effect buff cards on both teams or only the playing team?")]
    [SerializeField] private bool buffAllTeams = true;
    
    /// <summary>
    /// Execute the element buff effect when the card is played.
    /// </summary>
    public override void Execute(Card playedCard, Slot slot)
    {
        ElementType targetElement = playedCard.CardData.ElementType;
        
        // No effect if card has no element
        if (targetElement == ElementType.NONE)
        {
            return;
        }
        
        // Find all placed cards with same element
        var cardsToBuff = GameController.Instance.GameCards
            .Where(card => card.Placed 
                        && card != playedCard 
                        && card.CardData.ElementType == targetElement
                        && (buffAllTeams || card.Team == playedCard.Team))
            .ToList();
        
        // Buff each card
        foreach (var card in cardsToBuff)
        {
            for (int i = 0; i < buffAmount; i++)
            {
                card.IncreasePower();
            }
        }
        
        // Log effect for debugging
        if (cardsToBuff.Count > 0)
        {
            Debug.Log($"ElementBuffEffect: Buffed {cardsToBuff.Count} {targetElement} cards by +{buffAmount}");
        }
    }
    
    /// <summary>
    /// Simulate the element buff effect for AI calculation.
    /// </summary>
    public override int Simulate(Card playedCard, Slot slot)
    {
        ElementType targetElement = playedCard.CardData.ElementType;
        
        // No effect if card has no element
        if (targetElement == ElementType.NONE)
        {
            return 0;
        }
        
        int simulationPoints = 0;
        
        // Count matching cards on the board
        var matchingCards = GameController.Instance.GameCards
            .Where(card => card.Placed 
                        && card.CardData.ElementType == targetElement
                        && (buffAllTeams || card.Team == playedCard.Team))
            .ToList();
        
        // Each matching card gets buffed
        // Friendly cards are worth more points than enemy cards
        foreach (var card in matchingCards)
        {
            if (card.Team == playedCard.Team)
            {
                // Buffing our own cards is very valuable
                simulationPoints += buffAmount * 2;
            }
            else
            {
                // Buffing enemy cards is detrimental if buffAllTeams is true
                simulationPoints -= buffAmount;
            }
        }
        
        return simulationPoints;
    }
}
