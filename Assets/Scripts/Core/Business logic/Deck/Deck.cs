using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Represents a deck of cards during gameplay. Contains the actual CardData objects
/// and provides operations like drawing, shuffling, and managing the deck state.
/// </summary>
[System.Serializable]
public class Deck
{
    // The deck name/identifier
    public string DeckId { get; private set; }

    // All cards in the deck (including drawn cards)
    private List<CardData> allCards = new List<CardData>();

    // Cards remaining in the deck (not yet drawn)
    private List<CardData> remainingCards = new List<CardData>();

    // Cards that have been drawn from the deck
    private List<CardData> drawnCards = new List<CardData>();

    /// <summary>
    /// Gets the total number of cards in the deck (including drawn cards).
    /// </summary>
    public int TotalCardCount => allCards.Count;

    /// <summary>
    /// Gets the number of cards remaining in the deck (not yet drawn).
    /// </summary>
    public int RemainingCardCount => remainingCards.Count;

    /// <summary>
    /// Gets the number of cards that have been drawn.
    /// </summary>
    public int DrawnCardCount => drawnCards.Count;

    /// <summary>
    /// Checks if the deck is empty (no cards remaining to draw).
    /// </summary>
    public bool IsEmpty => remainingCards.Count == 0;

    /// <summary>
    /// Gets a read-only copy of all cards in the deck.
    /// </summary>
    public List<CardData> AllCards => new List<CardData>(allCards);

    /// <summary>
    /// Gets a read-only copy of remaining cards in the deck.
    /// </summary>
    public List<CardData> RemainingCards => new List<CardData>(remainingCards);

    /// <summary>
    /// Gets a read-only copy of drawn cards.
    /// </summary>
    public List<CardData> DrawnCards => new List<CardData>(drawnCards);

    /// <summary>
    /// Default constructor - creates an empty deck.
    /// </summary>
    public Deck()
    {
        DeckId = string.Empty;
    }

    /// <summary>
    /// Creates a deck from a DeckData object by loading card data from the database.
    /// </summary>
    /// <param name="deckData">The deck data containing card IDs.</param>
    public Deck(DeckData deckData)
    {
        if (deckData == null)
        {
            Debug.LogError("Cannot create Deck from null DeckData.");
            return;
        }

        DeckId = deckData.Id;
        LoadCardsFromDeckData(deckData);
    }

    /// <summary>
    /// Creates a deck directly from a list of CardData objects.
    /// </summary>
    /// <param name="deckId">The deck identifier.</param>
    /// <param name="cards">The list of CardData objects.</param>
    public Deck(string deckId, List<CardData> cards)
    {
        DeckId = deckId;
        if (cards != null)
        {
            allCards = new List<CardData>(cards);
            remainingCards = new List<CardData>(cards);
        }
    }

    /// <summary>
    /// Loads cards from DeckData by retrieving CardData objects from the CardDatabase.
    /// </summary>
    /// <param name="deckData">The deck data containing card IDs.</param>
    private void LoadCardsFromDeckData(DeckData deckData)
    {
        allCards.Clear();
        remainingCards.Clear();
        drawnCards.Clear();

        if (deckData.CardIds == null || deckData.CardIds.Count == 0)
        {
            Debug.LogWarning($"DeckData '{deckData.Id}' has no card IDs.");
            return;
        }

        foreach (string cardId in deckData.CardIds)
        {
            CardData originalCardData = CardDatabase.Instance?.FindElementById(cardId);
            
            if (originalCardData != null)
            {
                // Create a runtime copy to avoid modifying the ScriptableObject
                CardData runtimeCopy = originalCardData.CreateRuntimeCopy();
                allCards.Add(runtimeCopy);
                remainingCards.Add(runtimeCopy);
            }
            else
            {
                Debug.LogWarning($"Card with ID '{cardId}' not found in CardDatabase.");
            }
        }
    }

    /// <summary>
    /// Initializes the deck directly from a list of CardData (for editor-based configuration).
    /// </summary>
    /// <param name="deckId">The deck identifier.</param>
    /// <param name="cards">The list of CardData objects.</param>
    public void Initialize(string deckId, List<CardData> cards)
    {
        DeckId = deckId;
        allCards.Clear();
        remainingCards.Clear();
        drawnCards.Clear();

        if (cards != null && cards.Count > 0)
        {
            // Filter out null cards
            var validCards = cards.Where(card => card != null).ToList();
            
            if (validCards.Count < cards.Count)
            {
                Debug.LogWarning($"Deck '{deckId}' had {cards.Count - validCards.Count} null card references that were removed.");
            }

            // Create runtime copies of all cards to avoid modifying ScriptableObject assets
            foreach (var originalCard in validCards)
            {
                CardData runtimeCopy = originalCard.CreateRuntimeCopy();
                allCards.Add(runtimeCopy);
                remainingCards.Add(runtimeCopy);
            }
        }
        else
        {
            Debug.LogWarning($"Deck '{deckId}' was initialized with no cards.");
        }
    }

    /// <summary>
    /// Shuffles the remaining cards in the deck using Fisher-Yates algorithm.
    /// </summary>
    public void Shuffle()
    {
        for (int i = remainingCards.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            CardData temp = remainingCards[i];
            remainingCards[i] = remainingCards[randomIndex];
            remainingCards[randomIndex] = temp;
        }
    }

    /// <summary>
    /// Draws a card from the top of the deck.
    /// </summary>
    /// <returns>The drawn CardData, or null if the deck is empty.</returns>
    public CardData DrawCard()
    {
        if (IsEmpty)
        {
            Debug.LogWarning($"Cannot draw card from empty deck '{DeckId}'.");
            return null;
        }

        CardData drawnCard = remainingCards[0];
        remainingCards.RemoveAt(0);
        drawnCards.Add(drawnCard);

        return drawnCard;
    }

    /// <summary>
    /// Draws multiple cards from the deck.
    /// </summary>
    /// <param name="count">The number of cards to draw.</param>
    /// <returns>A list of drawn CardData objects. May contain fewer cards if the deck doesn't have enough.</returns>
    public List<CardData> DrawCards(int count)
    {
        List<CardData> drawn = new List<CardData>();
        
        for (int i = 0; i < count && !IsEmpty; i++)
        {
            CardData card = DrawCard();
            if (card != null)
            {
                drawn.Add(card);
            }
        }

        return drawn;
    }

    /// <summary>
    /// Draws a random card from the deck (removes it from remaining cards).
    /// </summary>
    /// <returns>The drawn CardData, or null if the deck is empty.</returns>
    public CardData DrawRandomCard()
    {
        if (IsEmpty)
        {
            Debug.LogWarning($"Cannot draw card from empty deck '{DeckId}'.");
            return null;
        }

        int randomIndex = Random.Range(0, remainingCards.Count);
        CardData drawnCard = remainingCards[randomIndex];
        remainingCards.RemoveAt(randomIndex);
        drawnCards.Add(drawnCard);

        return drawnCard;
    }

    /// <summary>
    /// Peeks at the top card without removing it from the deck.
    /// </summary>
    /// <returns>The top CardData, or null if the deck is empty.</returns>
    public CardData PeekTopCard()
    {
        if (IsEmpty)
        {
            return null;
        }

        return remainingCards[0];
    }

    /// <summary>
    /// Peeks at multiple cards from the top of the deck without removing them.
    /// </summary>
    /// <param name="count">The number of cards to peek at.</param>
    /// <returns>A list of CardData objects from the top of the deck.</returns>
    public List<CardData> PeekCards(int count)
    {
        int actualCount = Mathf.Min(count, remainingCards.Count);
        return remainingCards.GetRange(0, actualCount);
    }

    /// <summary>
    /// Adds a card to the deck.
    /// </summary>
    /// <param name="card">The CardData to add.</param>
    public void AddCard(CardData card)
    {
        if (card == null)
        {
            Debug.LogWarning("Cannot add null card to deck.");
            return;
        }

        allCards.Add(card);
        remainingCards.Add(card);
    }

    /// <summary>
    /// Removes a specific card from the remaining cards in the deck.
    /// </summary>
    /// <param name="card">The CardData to remove.</param>
    /// <returns>True if the card was found and removed, false otherwise.</returns>
    public bool RemoveCard(CardData card)
    {
        return remainingCards.Remove(card);
    }

    /// <summary>
    /// Resets the deck to its initial state (all cards back in the deck, no cards drawn).
    /// </summary>
    public void Reset()
    {
        remainingCards.Clear();
        remainingCards.AddRange(allCards);
        drawnCards.Clear();
    }

    /// <summary>
    /// Shuffles all drawn cards back into the remaining deck.
    /// </summary>
    public void ShuffleDrawnCardsBack()
    {
        remainingCards.AddRange(drawnCards);
        drawnCards.Clear();
        Shuffle();
    }

    /// <summary>
    /// Returns a specific drawn card back to the deck.
    /// </summary>
    /// <param name="card">The CardData to return.</param>
    /// <returns>True if the card was in drawn cards and returned, false otherwise.</returns>
    public bool ReturnCardToDeck(CardData card)
    {
        if (drawnCards.Remove(card))
        {
            remainingCards.Add(card);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Checks if the deck contains a specific card (in any state).
    /// </summary>
    /// <param name="card">The CardData to check for.</param>
    /// <returns>True if the card is in the deck, false otherwise.</returns>
    public bool Contains(CardData card)
    {
        return allCards.Contains(card);
    }

    /// <summary>
    /// Checks if the deck contains a card with the specified ID (in any state).
    /// </summary>
    /// <param name="cardId">The card ID to check for.</param>
    /// <returns>True if a card with the ID is in the deck, false otherwise.</returns>
    public bool ContainsCardId(string cardId)
    {
        return allCards.Any(card => card.Id == cardId);
    }

    /// <summary>
    /// Gets all cards of a specific element type from the remaining cards.
    /// </summary>
    /// <param name="elementType">The element type to filter by.</param>
    /// <returns>A list of CardData with the specified element type.</returns>
    public List<CardData> GetCardsByElement(ElementType elementType)
    {
        return remainingCards.Where(card => card.ElementType == elementType).ToList();
    }

    /// <summary>
    /// Gets all cards with a minimum power value on any side from the remaining cards.
    /// </summary>
    /// <param name="minPower">The minimum power value.</param>
    /// <returns>A list of CardData that have at least one side with the minimum power.</returns>
    public List<CardData> GetCardsByMinPower(int minPower)
    {
        return remainingCards.Where(card => card.Power.Any(power => power >= minPower)).ToList();
    }

    /// <summary>
    /// Creates a DeckData object from this Deck's current state (using all cards).
    /// </summary>
    /// <returns>A DeckData object representing this deck.</returns>
    public DeckData ToDeckData()
    {
        List<string> cardIds = allCards.Select(card => card.Id).ToList();
        return new DeckData(DeckId, cardIds, false);
    }

    /// <summary>
    /// Returns a string representation of the deck for debugging.
    /// </summary>
    public override string ToString()
    {
        return $"Deck '{DeckId}': {TotalCardCount} total cards, {RemainingCardCount} remaining, {DrawnCardCount} drawn";
    }
}
