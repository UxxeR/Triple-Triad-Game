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

    // Singleton instance for easy access
    public static DeckComponent Instance { get; private set; }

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

    private void Awake()
    {
        // Singleton pattern - corrected logic
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Debug.LogWarning($"Multiple DeckComponents detected! Destroying duplicate on '{gameObject.name}'.");            
            Destroy(this);
            return;
        }

        InitializeDeck();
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
            Debug.Log($"DeckComponent '{gameObject.name}': Initialized with {customCards.Count} custom cards.");
        }
        else
        {
            // Load from DeckData
            if (deckDataToLoad != null)
            {
                deck = new Deck(deckDataToLoad);
                Debug.Log($"DeckComponent '{gameObject.name}': Loaded from DeckData '{deckDataToLoad.Id}'.");
            }
            else
            {
                Debug.LogWarning($"DeckComponent '{gameObject.name}': No DeckData assigned! Creating empty deck.");
                deck = new Deck();
                deck.Initialize(deckId, new List<CardData>());
            }
        }

        if (shuffleOnStart && deck != null)
        {
            deck.Shuffle();
            Debug.Log($"DeckComponent '{gameObject.name}': Deck shuffled.");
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
            Debug.Log($"DeckComponent '{gameObject.name}': Deck shuffled.");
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
            Debug.LogWarning($"DeckComponent '{gameObject.name}': Deck not initialized!");
            return null;
        }

        CardData drawn = deck.DrawCard();
        UpdateRuntimeInfo();
        
        if (drawn != null)
        {
            Debug.Log($"DeckComponent '{gameObject.name}': Drew card '{drawn.Id}'.");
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
            Debug.LogWarning($"DeckComponent '{gameObject.name}': Deck not initialized!");
            return new List<CardData>();
        }

        List<CardData> drawn = deck.DrawCards(count);
        UpdateRuntimeInfo();
        Debug.Log($"DeckComponent '{gameObject.name}': Drew {drawn.Count} cards.");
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
            Debug.Log($"DeckComponent '{gameObject.name}': Deck reset.");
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
        // Note: This doesn't remove from the initialized deck, only from the template
        Debug.Log($"Card removed from custom cards. Call ReinitializeDeck() to apply changes.");
    }

    /// <summary>
    /// Clear all custom cards.
    /// </summary>
    [ContextMenu("Clear Custom Cards")]
    public void ClearCustomCards()
    {
        customCards.Clear();
        Debug.Log($"DeckComponent '{gameObject.name}': Custom cards cleared.");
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
            Debug.Log($"DeckComponent '{gameObject.name}':\n{deck.ToString()}");
        }
        else
        {
            Debug.Log($"DeckComponent '{gameObject.name}': Deck not initialized!");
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
                $"{deckId}\n{remainingCards}/{totalCards} cards remaining"
            );
        }
#endif
    }
}
