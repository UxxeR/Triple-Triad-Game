using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// MonoBehaviour wrapper for the Deck class. Allows configuring a deck directly in the Unity Inspector
/// for testing purposes without relying on DeckData or the database.
/// </summary>
public class DeckComponent : MonoBehaviour
{
    [Header("Deck Configuration")]
    [Tooltip("The name/identifier for this deck")]
    [SerializeField] private string deckId = "TestDeck";

    [Tooltip("The team this deck belongs to")]
    [SerializeField] private Team team = Team.BLUE;

    [Tooltip("Configure cards directly in the inspector for testing")]
    [SerializeField] private List<CardData> customCards = new List<CardData>();

    [Header("Initialization Options")]
    [Tooltip("If true, uses custom cards. If false, loads from DeckData")]
    [SerializeField] private bool useCustomCards = true;

    [Tooltip("Only used if useCustomCards is false")]
    [SerializeField] private DeckData deckDataToLoad = null;

    [Tooltip("Shuffle deck on initialization")]
    [SerializeField] private bool shuffleOnStart = true;

    [Header("Runtime Info (Read-Only)")]
    [SerializeField] private int totalCards = 0;
    [SerializeField] private int remainingCards = 0;
    [SerializeField] private int drawnCards = 0;

    // Static references for player and AI decks (team-based access)
    public static DeckComponent PlayerDeck { get; private set; }
    public static DeckComponent AIDeck { get; private set; }
    
    // Legacy singleton for backward compatibility - returns PlayerDeck
    public static DeckComponent Instance => PlayerDeck;

    // The actual deck instance
    private Deck deck;

    /// <summary>
    /// Gets the underlying Deck instance.
    /// </summary>
    public Deck Deck => deck;

    /// <summary>
    /// Gets whether the deck is initialized.
    /// </summary>
    public bool IsInitialized => deck != null;

    /// <summary>
    /// Gets the team this deck belongs to.
    /// </summary>
    public Team Team => team;

    private void Awake()
    {
        // Register based on team for convenience access
        if (team == Team.BLUE)
        {
            if (PlayerDeck == null)
            {
                PlayerDeck = this;
            }
            else if (PlayerDeck != this)
            {
                Debug.LogWarning($"Multiple Player DeckComponents detected! Using first one.");
            }
        }
        else if (team == Team.RED)
        {
            if (AIDeck == null)
            {
                AIDeck = this;
            }
            else if (AIDeck != this)
            {
                Debug.LogWarning($"Multiple AI DeckComponents detected! Using first one.");
            }
        }

        InitializeDeck();
    }

    private void OnDestroy()
    {
        // Clean up static references
        if (PlayerDeck == this) PlayerDeck = null;
        if (AIDeck == this) AIDeck = null;
    }

    private void OnValidate()
    {
        // Update runtime info in the inspector when values change
        if (deck != null)
        {
            UpdateRuntimeInfo();
        }
    }

    /// <summary>
    /// Initializes the deck based on the configuration settings.
    /// </summary>
    public void InitializeDeck()
    {
        if (useCustomCards)
        {
            // Use custom cards configured in inspector
            deck = new Deck();
            deck.Initialize(deckId, customCards);
            Debug.Log($"DeckComponent '{gameObject.name}' ({team}): Initialized with {customCards.Count} custom cards.");
        }
        else
        {
            // Load from DeckData
            if (deckDataToLoad != null)
            {
                deck = new Deck(deckDataToLoad);
                Debug.Log($"DeckComponent '{gameObject.name}' ({team}): Loaded from DeckData '{deckDataToLoad.Id}'.");
            }
            else
            {
                Debug.LogWarning($"DeckComponent '{gameObject.name}' ({team}): No DeckData assigned! Creating empty deck.");
                deck = new Deck();
                deck.Initialize(deckId, new List<CardData>());
            }
        }

        if (shuffleOnStart && deck != null)
        {
            deck.Shuffle();
            Debug.Log($"DeckComponent '{gameObject.name}' ({team}): Deck shuffled.");
        }

        UpdateRuntimeInfo();
    }

    /// <summary>
    /// Reinitialize the deck (useful for testing in Play mode).
    /// </summary>
    [ContextMenu("Reinitialize Deck")]
    public void ReinitializeDeck()
    {
        InitializeDeck();
    }

    /// <summary>
    /// Shuffle the deck.
    /// </summary>
    [ContextMenu("Shuffle Deck")]
    public void ShuffleDeck()
    {
        if (deck != null)
        {
            deck.Shuffle();
            UpdateRuntimeInfo();
            Debug.Log($"DeckComponent '{gameObject.name}' ({team}): Deck shuffled.");
        }
    }

    /// <summary>
    /// Draw a card from the deck.
    /// </summary>
    [ContextMenu("Draw Card")]
    public CardData DrawCard()
    {
        if (deck == null)
        {
            Debug.LogWarning($"DeckComponent '{gameObject.name}' ({team}): Deck not initialized!");
            return null;
        }

        CardData drawn = deck.DrawCard();
        UpdateRuntimeInfo();
        
        if (drawn != null)
        {
            Debug.Log($"DeckComponent '{gameObject.name}' ({team}): Drew card '{drawn.Id}'.");
        }
        
        return drawn;
    }

    /// <summary>
    /// Draw multiple cards from the deck.
    /// </summary>
    public List<CardData> DrawCards(int count)
    {
        if (deck == null)
        {
            Debug.LogWarning($"DeckComponent '{gameObject.name}' ({team}): Deck not initialized!");
            return new List<CardData>();
        }

        List<CardData> drawn = deck.DrawCards(count);
        UpdateRuntimeInfo();
        Debug.Log($"DeckComponent '{gameObject.name}' ({team}): Drew {drawn.Count} cards.");
        return drawn;
    }

    /// <summary>
    /// Reset the deck to initial state.
    /// </summary>
    [ContextMenu("Reset Deck")]
    public void ResetDeck()
    {
        if (deck != null)
        {
            deck.Reset();
            UpdateRuntimeInfo();
            Debug.Log($"DeckComponent '{gameObject.name}' ({team}): Deck reset.");
        }
    }

    /// <summary>
    /// Add a card to the custom cards list and reinitialize.
    /// </summary>
    public void AddCustomCard(CardData card)
    {
        if (card != null)
        {
            customCards.Add(card);
            if (useCustomCards && deck != null)
            {
                deck.AddCard(card);
                UpdateRuntimeInfo();
            }
        }
    }

    /// <summary>
    /// Remove a card from the custom cards list.
    /// </summary>
    public void RemoveCustomCard(CardData card)
    {
        customCards.Remove(card);
        Debug.Log($"Card removed from custom cards. Call ReinitializeDeck() to apply changes.");
    }

    /// <summary>
    /// Clear all custom cards.
    /// </summary>
    [ContextMenu("Clear Custom Cards")]
    public void ClearCustomCards()
    {
        customCards.Clear();
        Debug.Log($"DeckComponent '{gameObject.name}' ({team}): Custom cards cleared.");
    }

    /// <summary>
    /// Updates the runtime information displayed in the inspector.
    /// </summary>
    private void UpdateRuntimeInfo()
    {
        if (deck != null)
        {
            totalCards = deck.TotalCardCount;
            remainingCards = deck.RemainingCardCount;
            drawnCards = deck.DrawnCardCount;
        }
        else
        {
            totalCards = 0;
            remainingCards = 0;
            drawnCards = 0;
        }
    }

    /// <summary>
    /// Log deck status to console.
    /// </summary>
    [ContextMenu("Log Deck Status")]
    public void LogDeckStatus()
    {
        if (deck != null)
        {
            Debug.Log($"DeckComponent '{gameObject.name}' ({team}):\n{deck.ToString()}");
        }
        else
        {
            Debug.Log($"DeckComponent '{gameObject.name}' ({team}): Deck not initialized!");
        }
    }

    /// <summary>
    /// Get all cards in the deck (for external access).
    /// </summary>
    public List<CardData> GetAllCards()
    {
        return deck?.AllCards ?? new List<CardData>();
    }

    /// <summary>
    /// Get remaining cards in the deck (for external access).
    /// </summary>
    public List<CardData> GetRemainingCards()
    {
        return deck?.RemainingCards ?? new List<CardData>();
    }

    /// <summary>
    /// Get drawn cards (for external access).
    /// </summary>
    public List<CardData> GetDrawnCards()
    {
        return deck?.DrawnCards ?? new List<CardData>();
    }

    // Debug draw to show deck info in scene view
    private void OnDrawGizmosSelected()
    {
#if UNITY_EDITOR
        if (deck != null && Application.isPlaying)
        {
            UnityEditor.Handles.Label(
                transform.position + Vector3.up * 2f,
                $"{deckId} ({team})\n{remainingCards}/{totalCards} cards remaining"
            );
        }
#endif
    }
}
