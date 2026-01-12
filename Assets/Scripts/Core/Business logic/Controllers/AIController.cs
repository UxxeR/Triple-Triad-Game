using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Controller for managing AI opponent's deck and hand during gameplay.
/// Mirrors the player's deck/hand system for symmetry.
/// </summary>
public class AIController : MonoBehaviour
{
    public static AIController Instance { get; private set; }

    [Header("Deck Configuration")]
    [Tooltip("Cards to use in the AI's deck. If empty, will use random cards.")]
    [SerializeField] private List<CardData> aiDeckCards = new List<CardData>();
    
    [Tooltip("Number of random cards to generate if no deck cards are specified")]
    [SerializeField] private int randomDeckSize = 10;

    [Header("Hand Configuration")]
    [Tooltip("Number of cards to draw at the start of the match")]
    [SerializeField] private int startingHandSize = 3;
    
    [Tooltip("Number of cards to draw at the start of each turn")]
    [SerializeField] private int cardsPerTurn = 1;
    
    [Tooltip("Maximum number of cards the AI can hold in hand")]
    [SerializeField] private int maxHandSize = 7;

    [Header("Card Prefab")]
    [Tooltip("The prefab to instantiate for AI cards on the board")]
    [SerializeField] private GameObject cardPrefab;

    [Header("Hand Positions (Optional)")]
    [Tooltip("Transform positions where AI hand cards will be visually placed")]
    [SerializeField] private List<Transform> handPositions = new List<Transform>();

    [Header("Runtime Info (Read-Only)")]
    [SerializeField] private int deckCardsRemaining = 0;
    [SerializeField] private int handCardCount = 0;

    // The AI's deck
    private Deck deck;

    // Cards currently in the AI's hand (CardData only - no physical cards until played)
    private List<CardData> hand = new List<CardData>();

    // Physical Card objects instantiated for the hand (optional visual representation)
    private List<Card> handCards = new List<Card>();

    /// <summary>
    /// Gets the AI's current hand as CardData.
    /// </summary>
    public List<CardData> Hand => new List<CardData>(hand);

    /// <summary>
    /// Gets the AI's current hand as Card objects (if visually instantiated).
    /// </summary>
    public List<Card> HandCards => new List<Card>(handCards);

    /// <summary>
    /// Gets the number of cards in the AI's hand.
    /// </summary>
    public int HandCount => hand.Count;

    /// <summary>
    /// Gets the number of cards remaining in the AI's deck.
    /// </summary>
    public int DeckCount => deck?.RemainingCardCount ?? 0;

    /// <summary>
    /// Gets whether the AI's deck is empty.
    /// </summary>
    public bool IsDeckEmpty => deck?.IsEmpty ?? true;

    /// <summary>
    /// Gets whether the AI's hand is full.
    /// </summary>
    public bool IsHandFull => hand.Count >= maxHandSize;

    /// <summary>
    /// Gets whether the AI's hand is empty.
    /// </summary>
    public bool IsHandEmpty => hand.Count == 0;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Debug.LogWarning($"Multiple AIControllers detected! Destroying duplicate on '{gameObject.name}'.");
            Destroy(this);
            return;
        }
    }

    private void Start()
    {
        InitializeDeck();
    }

    /// <summary>
    /// Initializes the AI's deck with either configured cards or random cards.
    /// </summary>
    public void InitializeDeck()
    {
        deck = new Deck();

        if (aiDeckCards != null && aiDeckCards.Count > 0)
        {
            // Use configured cards
            var validCards = aiDeckCards.Where(c => c != null).ToList();
            deck.Initialize("AI_Deck", validCards);
            Debug.Log($"AIController: Initialized deck with {validCards.Count} configured cards.");
        }
        else
        {
            // Generate random deck from CardDatabase
            List<CardData> randomCards = new List<CardData>();
            for (int i = 0; i < randomDeckSize; i++)
            {
                CardData randomCard = CardDatabase.Instance?.GetRandomElement();
                if (randomCard != null)
                {
                    randomCards.Add(randomCard);
                }
            }
            deck.Initialize("AI_Deck", randomCards);
            Debug.Log($"AIController: Initialized deck with {randomCards.Count} random cards.");
        }

        deck.Shuffle();
        UpdateRuntimeInfo();
    }

    /// <summary>
    /// Draws the initial hand at the start of a match.
    /// </summary>
    public void DrawStartingHand()
    {
        hand.Clear();
        ClearHandCards();

        int cardsToDraw = Mathf.Min(startingHandSize, deck.RemainingCardCount);
        for (int i = 0; i < cardsToDraw; i++)
        {
            DrawCardToHand();
        }

        Debug.Log($"AIController: Drew starting hand of {hand.Count} cards.");
        UpdateRuntimeInfo();
    }

    /// <summary>
    /// Draws cards at the start of the AI's turn.
    /// </summary>
    public void DrawTurnCards()
    {
        int cardsToDraw = Mathf.Min(cardsPerTurn, maxHandSize - hand.Count);
        
        for (int i = 0; i < cardsToDraw; i++)
        {
            if (!DrawCardToHand())
            {
                break; // Deck is empty
            }
        }

        Debug.Log($"AIController: Drew {cardsToDraw} card(s) for turn. Hand size: {hand.Count}");
        UpdateRuntimeInfo();
    }

    /// <summary>
    /// Draws a single card from the deck to the hand.
    /// </summary>
    /// <returns>True if a card was drawn, false if deck is empty or hand is full.</returns>
    private bool DrawCardToHand()
    {
        if (IsHandFull)
        {
            Debug.LogWarning("AIController: Cannot draw card, hand is full.");
            return false;
        }

        if (IsDeckEmpty)
        {
            Debug.LogWarning("AIController: Cannot draw card, deck is empty.");
            return false;
        }

        CardData drawnCard = deck.DrawCard();
        if (drawnCard != null)
        {
            hand.Add(drawnCard);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Gets playable cards from the AI's hand (cards the AI can afford to play).
    /// </summary>
    /// <param name="currentEnergy">The AI's current energy.</param>
    /// <returns>List of CardData that can be played.</returns>
    public List<CardData> GetPlayableCards(int currentEnergy)
    {
        return hand.Where(card => card.EnergyCost <= currentEnergy).ToList();
    }

    /// <summary>
    /// Removes a card from the AI's hand (when played).
    /// </summary>
    /// <param name="cardData">The CardData to remove from hand.</param>
    /// <returns>True if the card was found and removed.</returns>
    public bool RemoveCardFromHand(CardData cardData)
    {
        bool removed = hand.Remove(cardData);
        
        // Also remove any associated physical card
        Card physicalCard = handCards.FirstOrDefault(c => c.CardData == cardData);
        if (physicalCard != null)
        {
            handCards.Remove(physicalCard);
            Destroy(physicalCard.gameObject);
        }

        UpdateRuntimeInfo();
        return removed;
    }

    /// <summary>
    /// Creates a physical Card object for the AI to play on the board.
    /// </summary>
    /// <param name="cardData">The CardData to create a card from.</param>
    /// <param name="position">The position to spawn the card.</param>
    /// <returns>The instantiated Card component.</returns>
    public Card CreateCardForPlay(CardData cardData, Vector3 position)
    {
        if (cardPrefab == null)
        {
            Debug.LogError("AIController: Card prefab is not assigned!");
            return null;
        }

        GameObject cardObj = Instantiate(cardPrefab, position, Quaternion.identity);
        Card card = cardObj.GetComponent<Card>();
        
        if (card != null)
        {
            card.CardData = cardData;
            card.Team = Team.RED;
            
            // Set the card to the EnemyCard layer so it can be detected by raycasts
            cardObj.layer = LayerMask.NameToLayer("EnemyCard");
            
            // Also set all child objects to the same layer (for proper collision detection)
            foreach (Transform child in cardObj.transform)
            {
                child.gameObject.layer = LayerMask.NameToLayer("EnemyCard");
            }
        }

        return card;
    }

    /// <summary>
    /// Clears all physical hand card objects.
    /// </summary>
    private void ClearHandCards()
    {
        foreach (Card card in handCards)
        {
            if (card != null)
            {
                Destroy(card.gameObject);
            }
        }
        handCards.Clear();
    }

    /// <summary>
    /// Resets the AI's deck and hand for a new match.
    /// </summary>
    public void ResetForNewMatch()
    {
        hand.Clear();
        ClearHandCards();
        
        if (deck != null)
        {
            deck.Reset();
            deck.Shuffle();
        }
        else
        {
            InitializeDeck();
        }

        UpdateRuntimeInfo();
        Debug.Log("AIController: Reset for new match.");
    }

    /// <summary>
    /// Updates the runtime info displayed in the inspector.
    /// </summary>
    private void UpdateRuntimeInfo()
    {
        deckCardsRemaining = deck?.RemainingCardCount ?? 0;
        handCardCount = hand.Count;
    }

    /// <summary>
    /// Gets a random card from the AI's hand.
    /// </summary>
    /// <returns>A random CardData from the hand, or null if hand is empty.</returns>
    public CardData GetRandomCardFromHand()
    {
        if (hand.Count == 0) return null;
        return hand[Random.Range(0, hand.Count)];
    }

    /// <summary>
    /// Checks if the AI has any cards it can play.
    /// </summary>
    /// <param name="currentEnergy">The AI's current energy.</param>
    /// <returns>True if the AI has at least one playable card.</returns>
    public bool HasPlayableCards(int currentEnergy)
    {
        return hand.Any(card => card.EnergyCost <= currentEnergy);
    }

    /// <summary>
    /// Log AI status to console for debugging.
    /// </summary>
    [ContextMenu("Log AI Status")]
    public void LogStatus()
    {
        Debug.Log($"AIController Status:\n" +
                  $"  Deck: {deck?.RemainingCardCount ?? 0}/{deck?.TotalCardCount ?? 0} cards\n" +
                  $"  Hand: {hand.Count}/{maxHandSize} cards\n" +
                  $"  Hand Contents: {string.Join(", ", hand.Select(c => c.Id))}");
    }
}
