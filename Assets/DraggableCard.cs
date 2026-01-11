using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class DraggableCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Visual Components")]
    [SerializeField] private SpriteRenderer elementSprite;
    [SerializeField] private SpriteRenderer background;
    [SerializeField] private GameObject topPower;
    [SerializeField] private GameObject leftPower;
    [SerializeField] private GameObject bottomPower;
    [SerializeField] private GameObject rightPower;

    [Header("Card References")]
    [SerializeField] private GameObject boardCardPrefab;
    public CardData CardData;
    public Team Team;

    private HandZone handZone;
    private Camera mainCamera;
    private Vector3 dragOffset;
    public bool IsDragging;
    private Collider2D col;

    // Transition Settings
    [Header("Transition Settings")]
    [Range(0, 1)] public float ghostAlpha = 0.5f;
    public float moveSpeed = 15f;
    public float scaleSpeed = 15f;

    // State
    private Card currentGhost;
    private Slot currentTargetSlot;
    private Vector3 originalScale;

    void Awake()
    {
        handZone = GetComponentInParent<HandZone>();
        mainCamera = Camera.main;
        col = GetComponent<Collider2D>();

        // Capture the natural scale of the card
        originalScale = transform.localScale;
    }

    void Start()
    {
        // Populate card visual data
        if (CardData != null)
        {
            PopulateCardData();
        }
        else
        {
            Debug.LogWarning($"DraggableCard on '{gameObject.name}' has no CardData assigned!");
        }
    }

    /// <summary>
    /// Populates the visual components with data from CardData.
    /// </summary>
    public void PopulateCardData()
    {
        // Create instance to avoid modifying the original ScriptableObject
        CardData = Instantiate(CardData);

        // Set element sprite
        if (elementSprite != null)
        {
            elementSprite.sprite = Resources.Load<Sprite>($"Sprites/Elements/{CardData.ElementType}");
            background.sprite = CardData.CardSprite;
        }

        // Update power values on all sides
        UpdatePowerText();
    }

    /// <summary>
    /// Updates the power text on all four sides of the card.
    /// </summary>
    private void UpdatePowerText()
    {
        if (CardData == null || CardData.Power == null || CardData.Power.Length < 4)
        {
            Debug.LogWarning($"DraggableCard on '{gameObject.name}': CardData power array is invalid!");
            return;
        }

        // Top (index 0)
        if (topPower != null)
        {
            TMP_Text tmpText = topPower.GetComponent<TMP_Text>();
            if (tmpText != null)
            {
                tmpText.text = CardData.Power[0].ToString();
            }
        }

        // Right (index 1)
        if (rightPower != null)
        {
            TMP_Text tmpText = rightPower.GetComponent<TMP_Text>();
            if (tmpText != null)
            {
                tmpText.text = CardData.Power[1].ToString();
            }
        }

        // Bottom (index 2)
        if (bottomPower != null)
        {
            TMP_Text tmpText = bottomPower.GetComponent<TMP_Text>();
            if (tmpText != null)
            {
                tmpText.text = CardData.Power[2].ToString();
            }
        }

        // Left (index 3)
        if (leftPower != null)
        {
            TMP_Text tmpText = leftPower.GetComponent<TMP_Text>();
            if (tmpText != null)
            {
                tmpText.text = CardData.Power[3].ToString();
            }
        }
    }

    /// <summary>
    /// Public method to set card data (useful when spawning from deck).
    /// </summary>
    /// <param name="cardData">The CardData to assign.</param>
    /// <param name="team">The team for this card.</param>
    public void SetCardData(CardData cardData, Team team)
    {
        CardData = cardData;
        Team = team;
        
        if (Application.isPlaying)
        {
            PopulateCardData();
        }
    }

    private void Update()
    {
        HandleGhostMovement();
        HandleHandCardScaling();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        IsDragging = true;
        col.enabled = false;

        Vector3 worldPoint = GetMouseWorldPos(eventData);
        dragOffset = transform.position - worldPoint;

        handZone.OnCardDragStart(this);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!IsDragging) return;

        Vector3 newPos = GetMouseWorldPos(eventData) + dragOffset;
        transform.position = new Vector3(newPos.x, newPos.y, transform.position.z);

        GameObject hitObject = eventData.pointerCurrentRaycast.gameObject;
        Slot foundSlot = (hitObject != null) ? hitObject.GetComponent<Slot>() : null;

        if (foundSlot != null && !foundSlot.Occupied)
        {
            if (currentGhost == null)
            {
                CreateGhost(foundSlot, transform.position);
            }
            currentTargetSlot = foundSlot;
        }
        else
        {
            ClearGhost();
            currentTargetSlot = null;
            handZone.UpdateCardOrder(this);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        IsDragging = false;

        if (currentTargetSlot != null && !currentTargetSlot.Occupied)
        {
            PlayCard(currentTargetSlot);
        }
        else
        {
            // Reset state if drag fails
            col.enabled = true;
            transform.localScale = originalScale; // Snap back to full size immediately
            handZone.OnCardDragEnd();
        }

        ClearGhost();
    }

    // --- LOGIC ---

    private void HandleHandCardScaling()
    {
        // If ghost exists (valid hover), target size is 0. Otherwise, target is original size.
        Vector3 targetScale = (currentGhost != null) ? Vector3.zero : originalScale;

        // Use Lerp for smooth shrinking/growing
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.deltaTime * scaleSpeed
        );
    }

    private void HandleGhostMovement()
    {
        if (currentGhost != null && currentTargetSlot != null)
        {
            currentGhost.transform.position = Vector3.Lerp(
                currentGhost.transform.position,
                currentTargetSlot.transform.position,
                Time.deltaTime * moveSpeed
            );
        }
    }

    private void CreateGhost(Slot slot, Vector3 spawnPos)
    {
        GameObject ghostObj = Instantiate(boardCardPrefab, spawnPos, Quaternion.identity);
        currentGhost = ghostObj.GetComponent<Card>();

        currentGhost.CardData = this.CardData;
        currentGhost.Team = this.Team;
        currentGhost.Placed = false;

        SpriteRenderer[] renderers = ghostObj.GetComponentsInChildren<SpriteRenderer>();
        foreach (var sr in renderers)
        {
            Color c = sr.color;
            c.a = ghostAlpha;
            sr.color = c;
        }
    }

    private void ClearGhost()
    {
        if (currentGhost != null)
        {
            Destroy(currentGhost.gameObject);
            currentGhost = null;
        }
    }

    private void PlayCard(Slot slot)
    {
        GameObject newBoardCardObj = Instantiate(boardCardPrefab, slot.transform.position, Quaternion.identity);
        Card newBoardCard = newBoardCardObj.GetComponent<Card>();

        newBoardCard.CardData = this.CardData;
        newBoardCard.Team = this.Team;
        newBoardCard.Placed = true;
        newBoardCardObj.GetComponent<Collider2D>().enabled = true;
        newBoardCard.Attack();

        handZone.RemoveCard(this);
        Destroy(this.gameObject);
    }

    private Vector3 GetMouseWorldPos(PointerEventData eventData)
    {
        Vector3 screenPoint = new Vector3(eventData.position.x, eventData.position.y, -mainCamera.transform.position.z + transform.position.z);
        return mainCamera.ScreenToWorldPoint(screenPoint);
    }
}