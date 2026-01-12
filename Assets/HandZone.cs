using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class HandZone : MonoBehaviour
{
    // Singleton instance for easy access from effects
    public static HandZone Instance { get; private set; }

    [Header("Settings")]
    public float cardSpacing = 2.5f; // Distance between card centers
    public float moveSpeed = 15f;    // Lerp speed for smoothing
    public float yOffset = 0f;       // Vertical offset for the arc (optional)
    public int maxHandSize = 7;      // Maximum number of cards allowed in hand

    [Header("Shake Settings")]
    public float shakeDuration = 0.3f;   // Duration of the shake effect
    public float shakeMagnitude = 0.2f;  // Strength of the shake
    public float shakeUpdateInterval = 0.1f; // Time between shake updates (higher = slower shake)

    [Header("References")]
    public GameObject cardPrefab;
    
    [Tooltip("Optional: Reference to a specific DeckComponent. If null, uses DeckComponent.PlayerDeck")]
    public DeckComponent deckComponent;

    // The authoritative list of cards
    [SerializeField] private List<DraggableCard> cards = new List<DraggableCard>();

    // Shake state
    private bool isShaking = false;
    private Vector3 originalPosition;
    private float shakeTimeRemaining = 0f;
    private float shakeUpdateTimer = 0f;

    /// <summary>
    /// Gets the DeckComponent to use for drawing cards.
    /// </summary>
    private DeckComponent ActiveDeck => deckComponent != null ? deckComponent : DeckComponent.PlayerDeck;

    /// <summary>
    /// Gets a read-only list of cards currently in hand.
    /// </summary>
    public IReadOnlyList<DraggableCard> Cards => cards;

    private void Awake()
    {
        // Set up singleton
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Debug.LogWarning($"Multiple HandZone instances detected! Using first one.");
        }
    }

    void Start()
    {
        // Auto-populate list if cards already exist in scene as children
        if (cards.Count == 0)
        {
            cards.AddRange(GetComponentsInChildren<DraggableCard>());
        }
        
        // Store the original position for shake effect
        originalPosition = transform.position;
    }

    private void OnDestroy()
    {
        // Clean up singleton reference
        if (Instance == this)
        {
            Instance = null;
        }
    }

    void Update()
    {
        if (isShaking)
        {
            UpdateShake();
        }
        else
        {
            CalculatePositions();
        }
    }

    private void UpdateShake()
    {
        if (shakeTimeRemaining > 0)
        {
            shakeTimeRemaining -= Time.deltaTime;
            shakeUpdateTimer -= Time.deltaTime;
            
            // Only update shake position at intervals
            if (shakeUpdateTimer <= 0)
            {
                // Generate random offset for shake
                float offsetX = Random.Range(-shakeMagnitude, shakeMagnitude);
                float offsetY = Random.Range(-shakeMagnitude, shakeMagnitude);
                
                transform.position = originalPosition + new Vector3(offsetX, offsetY, 0f);
                
                // Reset the update timer
                shakeUpdateTimer = shakeUpdateInterval;
            }
        }
        else
        {
            // Shake finished, reset position
            isShaking = false;
            transform.position = originalPosition;
        }
    }

    private void CalculatePositions()
    {
        // Update original position if not shaking (in case hand zone moves)
        if (!isShaking)
        {
            originalPosition = transform.position;
        }

        float totalWidth = (cards.Count - 1) * cardSpacing;
        float startX = transform.position.y - (totalWidth / 2f);

        for (int i = 0; i < cards.Count; i++)
        {
            DraggableCard card = cards[i];

            // Change from SpriteRenderer to SortingGroup
            SortingGroup sg = card.GetComponent<SortingGroup>();

            if (sg != null)
            {
                // This moves the WHOLE card (children included) to order 100
                sg.sortingOrder = card.IsDragging ? 100 : i;
            }

            // 2. Z-Offset Logic (Physical depth)
            // If dragging, pull closer to camera (Z = -1). If idle, sit back (Z = 0).
            // (Assuming Camera is at Z = -10 looking at Z = 0)
            float targetZ = card.IsDragging ? -1f : 0f;

            // If dragging, we only control the Z-depth and Sorting, not X/Y
            if (card.IsDragging)
            {
                // Keep current X/Y, but snap Z to "above"
                card.transform.position = new Vector3(card.transform.position.x, card.transform.position.y, targetZ);
                continue;
            }

            // Standard Movement Logic for idle cards
            float targetX = startX + (i * cardSpacing);
            Vector3 targetPos = new Vector3(transform.position.x + yOffset, targetX, targetZ);

            card.transform.position = Vector3.Lerp(card.transform.position, targetPos, Time.deltaTime * moveSpeed);
            card.transform.rotation = Quaternion.Lerp(card.transform.rotation, Quaternion.Euler(0, 0, 90), Time.deltaTime * moveSpeed);
        }
    }

    private void TriggerShake()
    {
        if (!isShaking)
        {
            isShaking = true;
            shakeTimeRemaining = shakeDuration;
            shakeUpdateTimer = 0f; // Start with immediate shake
            originalPosition = transform.position;
        }
    }

    public void UpdateCardOrder(DraggableCard draggedCard)
    {
        int oldIndex = cards.IndexOf(draggedCard);

        // 1. Calculate where the hand starts (same math as in CalculatePositions)
        float totalWidth = (cards.Count - 1) * cardSpacing;
        float startX = transform.position.y - (totalWidth / 2f);

        int newIndex = oldIndex;

        // 2. Find which "slot" index the dragged card is closest to
        for (int i = 0; i < cards.Count; i++)
        {
            float slotPositionX = startX + (i * cardSpacing);

            // If the card is within half a card's width of this slot, it belongs here
            // We use a slight buffer (cardSpacing / 1.5f) to prevent flickering
            if (Mathf.Abs(draggedCard.transform.position.y - slotPositionX) < (cardSpacing / 1.5f))
            {
                newIndex = i;
                break; // We found the closest slot, stop looking
            }
        }

        // 3. Swap if the index changed
        if (newIndex != oldIndex)
        {
            cards.RemoveAt(oldIndex);
            cards.Insert(newIndex, draggedCard);
        }
    }

    public void OnCardDragStart(DraggableCard card)
    {
        // Bring to front so it doesn't clip behind others while dragging
        // If using 2D sprites, change SortingOrder. If 3D, move Z slightly closer to camera.
        card.transform.position += Vector3.back * 0.5f;
    }

    public void OnCardDragEnd()
    {
        // Z-position will be reset by the Lerp in Update()
    }

    public void RemoveCard(DraggableCard cardToRemove)
    {
        if (cards.Contains(cardToRemove))
        {
            cards.Remove(cardToRemove);
            // Recalculate positions immediately to fill the gap
            // (The Update loop will handle the smooth animation for the others)
        }
    }

    // Call this when drawing a new card
    public void AddCard(DraggableCard newCard)
    {
        // Check if hand is full
        if (cards.Count >= maxHandSize)
        {
            Debug.LogWarning($"Cannot add card: Hand is full ({maxHandSize} cards maximum)");
            TriggerShake();
            return;
        }

        newCard.transform.SetParent(this.transform);
        cards.Add(newCard);
    }

    public void DrawCard()
    {
        // Check if hand is full before attempting to draw
        if (cards.Count >= maxHandSize)
        {
            Debug.LogWarning($"Cannot draw card: Hand is full ({maxHandSize} cards maximum)");
            TriggerShake();
            return;
        }

        // Use the active deck component
        if (ActiveDeck == null)
        {
            Debug.LogWarning("HandZone: No DeckComponent available to draw from!");
            return;
        }

        // DrawCard returns a runtime copy of CardData from the Deck
        CardData cardData = ActiveDeck.DrawCard();
        if (cardData == null)
        {
            Debug.LogWarning("HandZone: Deck is empty, cannot draw card!");
            return;
        }
        
        GameObject cardObj = Instantiate(cardPrefab, this.transform);
        DraggableCard draggableCard = cardObj.GetComponent<DraggableCard>();
        // CardData is already a runtime copy, safe to modify
        draggableCard.CardData = cardData;
        AddCard(draggableCard);
    }

    /// <summary>
    /// Draw multiple cards at once.
    /// </summary>
    /// <param name="count">Number of cards to draw.</param>
    public void DrawCards(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (IsHandFull()) break;
            DrawCard();
        }
    }

    /// <summary>
    /// Clears all cards from the hand.
    /// </summary>
    public void ClearHand()
    {
        foreach (var card in cards)
        {
            if (card != null)
            {
                Destroy(card.gameObject);
            }
        }
        cards.Clear();
    }

    // Helper method to check if hand is full
    public bool IsHandFull()
    {
        return cards.Count >= maxHandSize;
    }

    // Helper method to get current hand size
    public int GetHandSize()
    {
        return cards.Count;
    }
}