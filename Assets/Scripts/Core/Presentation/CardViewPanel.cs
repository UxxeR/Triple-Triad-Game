using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Manages the card detail view panel that appears when right-clicking on cards.
/// Shows the card's visual representation along with its description.
/// </summary>
public class CardViewPanel : MonoBehaviour
{
    public static CardViewPanel Instance { get; private set; }

    [Header("References")]
    [Tooltip("The dark overlay SpriteRenderer behind the card view")]
    [SerializeField] private SpriteRenderer darkOverlay;
    
    [Tooltip("The HandCard prefab instance used to display card details")]
    [SerializeField] private GameObject handCardDisplay;
    
    [Tooltip("The TMP_Text component for showing the card description")]
    [SerializeField] private TMP_Text cardDescriptionText;
    
    [Tooltip("The TMP_Text component for showing the card name")]
    [SerializeField] private TMP_Text cardNameText;

    [Header("Card Display Components")]
    [SerializeField] private SpriteRenderer cardBackground;
    [SerializeField] private SpriteRenderer cardElementSprite;
    [SerializeField] private TMP_Text topPowerText;
    [SerializeField] private TMP_Text rightPowerText;
    [SerializeField] private TMP_Text bottomPowerText;
    [SerializeField] private TMP_Text leftPowerText;

    /// <summary>
    /// Whether the card view is currently visible.
    /// </summary>
    public bool IsVisible { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Debug.LogWarning("Multiple CardViewPanel instances detected! Using first one.");
            Destroy(gameObject);
            return;
        }

        // Start hidden
        Hide();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        // If visible, check for any click to dismiss
        if (IsVisible)
        {
            // Check for any mouse button click or touch
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {
                Hide();
            }
            
            // Also check for touch input
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                Hide();
            }
        }
    }

    /// <summary>
    /// Shows the card view panel with the specified card data.
    /// </summary>
    /// <param name="cardData">The CardData to display.</param>
    public void Show(CardData cardData)
    {
        if (cardData == null)
        {
            Debug.LogWarning("CardViewPanel.Show called with null CardData!");
            return;
        }

        // Enable the overlay and card display
        if (darkOverlay != null)
        {
            darkOverlay.enabled = true;
        }

        if (handCardDisplay != null)
        {
            handCardDisplay.SetActive(true);
        }

        // Populate card visuals
        PopulateCardDisplay(cardData);

        IsVisible = true;
    }

    /// <summary>
    /// Hides the card view panel.
    /// </summary>
    public void Hide()
    {
        if (darkOverlay != null)
        {
            darkOverlay.enabled = false;
        }

        if (handCardDisplay != null)
        {
            handCardDisplay.SetActive(false);
        }

        IsVisible = false;
    }

    /// <summary>
    /// Populates the card display with the given CardData.
    /// </summary>
    /// <param name="cardData">The CardData to display.</param>
    private void PopulateCardDisplay(CardData cardData)
    {
        // Set card background/sprite
        if (cardBackground != null && cardData.CardSprite != null)
        {
            cardBackground.sprite = cardData.CardSprite;
        }

        // Set element sprite
        if (cardElementSprite != null)
        {
            cardElementSprite.sprite = Resources.Load<Sprite>($"Sprites/Elements/{cardData.ElementType}");
        }

        // Set power values
        if (cardData.Power != null && cardData.Power.Length >= 4)
        {
            if (topPowerText != null)
            {
                topPowerText.text = cardData.Power[0].ToString();
            }

            if (rightPowerText != null)
            {
                rightPowerText.text = cardData.Power[1].ToString();
            }

            if (bottomPowerText != null)
            {
                bottomPowerText.text = cardData.Power[2].ToString();
            }

            if (leftPowerText != null)
            {
                leftPowerText.text = cardData.Power[3].ToString();
            }
        }

        // Set card name
        if (cardNameText != null && cardData.CardNameKey != null)
        {
            cardNameText.text = cardData.CardNameKey.GetLocalizedString();
        }

        // Set card description
        if (cardDescriptionText != null && cardData.CardDescriptionKey != null)
        {
            cardDescriptionText.text = cardData.CardDescriptionKey.GetLocalizedString();
        }
    }
}
