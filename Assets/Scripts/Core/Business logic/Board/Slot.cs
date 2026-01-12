using UnityEngine;

public class Slot : MonoBehaviour
{
    [Range(0f, 1f)] [SerializeField] private float elementalProbability = 0.3f;
    [SerializeField] private SpriteRenderer elementSprite;
    [field: SerializeField] public ElementType ElementType { get; set; } = 0;
    [field: SerializeField] public bool Occupied { get; set; } = false;

    /// <summary>
    /// First method that will be called when a script is enabled. Only called once.
    /// </summary>
    private void Awake()
    {
        // Disable elemental tiles - all slots are NONE type
        ElementType = ElementType.NONE;

        elementSprite.sprite = Resources.Load<Sprite>($"Sprites/Elements/{ElementType.ToString()}");
    }

    /// <summary>
    /// Place a card in a slot and adjust its power depending if the element of the slot matches the card element.
    /// The card will attack the adjacent cards and update the score after that.
    /// This method is used by the AI to place cards - energy is already consumed by the AI logic.
    /// </summary>
    /// <param name="card">The card that will be placed in the slot.</param>
    public void PlaceCard(Card card)
    {
        Debug.Log($"=== Slot.PlaceCard() CALLED ===");
        Debug.Log($"  Card: {card?.CardData?.Id ?? "NULL"}");
        Debug.Log($"  Slot Position: {transform.position}");
        Debug.Log($"  Card Placed: {card?.Placed}");
        Debug.Log($"  Slot Occupied: {Occupied}");

        if (card.Placed || Occupied)
        {
            Debug.LogWarning($"  Cannot place card - Card already placed: {card.Placed}, Slot occupied: {Occupied}");
            return;

            // if spell
            // -> execute spell effect
        }

        Occupied = true;
        card.Placed = true;
        
        card.transform.SetParent(transform);
        card.transform.position = this.transform.position;

        // Enable card's collider
        card.GetComponent<Collider2D>().enabled = true;

        // Elemental effects disabled - all slots are ElementType.NONE
        // No power modifications based on element matching

        // Execute card effects before attack
        Debug.Log($"  Checking for pre-attack effects...");
        if (card.CardData.OnPlayEffects != null && card.CardData.OnPlayEffects.Count > 0)
        {
            Debug.Log($"  Found {card.CardData.OnPlayEffects.Count} OnPlayEffects");
            foreach (var effect in card.CardData.OnPlayEffects)
            {
                if (effect != null)
                {
                    Debug.Log($"    Executing effect: {effect.GetType().Name}");
                    card.FlashEffect();
                    effect.Execute(card, this);
                }
            }
        }
        else
        {
            Debug.Log($"  No pre-attack effects found");
        }

        Debug.Log($"  Calling card.Attack()...");
        card.Attack();
        
        // Execute post-attack effects
        Debug.Log($"  Checking for post-attack effects...");
        if (card.CardData.OnPlayEffects != null && card.CardData.OnPlayEffects.Count > 0)
        {
            Debug.Log($"  Iterating through {card.CardData.OnPlayEffects.Count} effects for post-attack...");
            int postAttackCount = 0;
            foreach (var effect in card.CardData.OnPlayEffects)
            {
                if (effect != null)
                {
                    Debug.Log($"    Effect: {effect.GetType().Name}, HasPostAttackEffect: {effect.HasPostAttackEffect}");
                    if (effect.HasPostAttackEffect)
                    {
                        postAttackCount++;
                        Debug.Log($"    ? Executing post-attack effect: {effect.GetType().Name}");
                        card.FlashEffect();
                        effect.ExecuteAfterAttack(card, this);
                    }
                }
                else
                {
                    Debug.LogWarning($"    Found NULL effect in OnPlayEffects list");
                }
            }
            Debug.Log($"  Total post-attack effects executed: {postAttackCount}");
        }
        else
        {
            Debug.Log($"  No post-attack effects found (OnPlayEffects is null or empty)");
        }
        
        // Register persistent (triggered) effects
        Debug.Log($"  Registering persistent effects...");
        card.RegisterPersistentEffects(this);
        
        GameController.Instance.UpdateScore();
        
        // Trigger the card played event
        TurnController.Instance.TriggerCardPlayed(card, this);
        
        Debug.Log($"=== Slot.PlaceCard() COMPLETE ===");
    }
}
