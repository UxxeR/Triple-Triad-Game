using UnityEngine;

/// <summary>
/// Squirrel Effect: When played, add 3 Treants to your deck.
/// Treants are cards with the ID "card6".
/// </summary>
[CreateAssetMenu(fileName = "SquirrelEffect", menuName = "Card/Effects/Squirrel", order = 3)]
public class SquirrelEffect : CardEffect
{
    [Tooltip("The ID of the Treant card to add to the deck.")]
    [SerializeField] private CardData treantCard;

    [Tooltip("The number of Treants to add to the deck.")]
    [SerializeField] private int treantCount = 3;
    
    /// <summary>
    /// Execute the squirrel effect when the card is played.
    /// Adds Treants to the playing team's deck.
    /// </summary>
    public override void Execute(Card playedCard, Slot slot)
    {
        
        int cardsAdded = 0;
        
        if (playedCard.Team == Team.BLUE)
        {
            // Add Treants to player's deck
            DeckComponent playerDeck = DeckComponent.PlayerDeck;
            
            if (playerDeck != null && playerDeck.Deck != null)
            {
                for (int i = 0; i < treantCount; i++)
                {
                    // Create a copy of the treant data for the deck
                    CardData treantCopy = Object.Instantiate(treantCard);
                    playerDeck.Deck.AddCard(treantCopy);
                    cardsAdded++;
                }
                
                // Shuffle to mix the new cards in
                playerDeck.Deck.Shuffle();
                
                Debug.Log($"SquirrelEffect: Added {cardsAdded} Treants to player's deck. Deck now has {playerDeck.Deck.RemainingCardCount} cards remaining.");
            }
            else
            {
                Debug.LogWarning("SquirrelEffect: Player DeckComponent not found!");
            }
        }
        else if (playedCard.Team == Team.RED)
        {
            // Add Treants to AI's deck
            DeckComponent aiDeck = DeckComponent.AIDeck;
            
            if (aiDeck != null && aiDeck.Deck != null)
            {
                for (int i = 0; i < treantCount; i++)
                {
                    CardData treantCopy = Object.Instantiate(treantCard);
                    aiDeck.Deck.AddCard(treantCopy);
                    cardsAdded++;
                }
                
                aiDeck.Deck.Shuffle();
                
                Debug.Log($"SquirrelEffect: Added {cardsAdded} Treants to AI's deck. Deck now has {aiDeck.Deck.RemainingCardCount} cards remaining.");
            }
            else
            {
                Debug.LogWarning("SquirrelEffect: AI DeckComponent not found!");
            }
        }
    }
    
    /// <summary>
    /// Simulate the squirrel effect for AI calculation.
    /// </summary>
    public override int Simulate(Card playedCard, Slot slot)
    {
        // Adding cards to deck is a moderate benefit
        // It's a long-term advantage, so worth some points
        // Each Treant added is worth about 1 point
        return treantCount;
    }
}
