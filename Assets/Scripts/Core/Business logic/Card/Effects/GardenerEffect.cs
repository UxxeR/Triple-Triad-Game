using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Gardener Effect: When played, summon a 1/1/1/1 seedling in a random nearby space.
/// This effect executes after the card attacks.
/// </summary>
[CreateAssetMenu(fileName = "GardenerEffect", menuName = "Card/Effects/Gardener", order = 2)]
public class GardenerEffect : CardEffect
{
    [Tooltip("The CardData of the Seedling to summon. If null, will create a basic 1/1/1/1 card.")]
    [SerializeField] private CardData seedlingCardData;
    
    /// <summary>
    /// This effect needs to execute after the card attacks.
    /// </summary>
    public override bool HasPostAttackEffect => true;
    
    /// <summary>
    /// Pre-attack execution does nothing for this effect.
    /// </summary>
    public override void Execute(Card playedCard, Slot slot)
    {
        // This effect executes after attack, not before
        Debug.Log("GardenerEffect.Execute() called - this should do nothing (effect runs post-attack)");
    }
    
    /// <summary>
    /// Execute the gardener effect after the card has attacked.
    /// Summons a 1/1/1/1 seedling in a random adjacent empty slot.
    /// </summary>
    public override void ExecuteAfterAttack(Card playedCard, Slot slot)
    {
        Debug.Log($"=== GardenerEffect.ExecuteAfterAttack() CALLED ===");
        Debug.Log($"  Played Card: {playedCard?.CardData?.Id ?? "NULL"}");
        Debug.Log($"  Team: {playedCard?.Team}");
        Debug.Log($"  Slot Position: {slot?.transform.position}");
        
        // Find adjacent empty slots
        List<Slot> adjacentEmptySlots = GetAdjacentEmptySlots(slot);
        
        Debug.Log($"  Found {adjacentEmptySlots.Count} adjacent empty slots");
        
        if (adjacentEmptySlots.Count == 0)
        {
            Debug.LogWarning("GardenerEffect: No adjacent empty slots available for seedling.");
            return;
        }
        
        // Pick a random adjacent empty slot
        Slot targetSlot = adjacentEmptySlots[Random.Range(0, adjacentEmptySlots.Count)];
        Debug.Log($"  Selected target slot at position: {targetSlot.transform.position}");
        
        // Create the seedling card
        Debug.Log("  Creating seedling card...");
        Card seedlingCard = CreateSeedlingCard(playedCard.Team, targetSlot.transform.position);
        
        if (seedlingCard != null)
        {
            Debug.Log($"  Seedling card created successfully. Placing in slot...");
            // Place the seedling in the slot
            targetSlot.PlaceCard(seedlingCard);
            Debug.Log($"GardenerEffect: ? Successfully summoned seedling at slot position {targetSlot.transform.position}");
        }
        else
        {
            Debug.LogError("GardenerEffect: Failed to create seedling card!");
        }
        
        Debug.Log($"=== GardenerEffect.ExecuteAfterAttack() COMPLETE ===");
    }
    
    /// <summary>
    /// Gets all adjacent slots that are empty.
    /// </summary>
    private List<Slot> GetAdjacentEmptySlots(Slot centerSlot)
    {
        Debug.Log($"  GetAdjacentEmptySlots() - Center slot: {centerSlot.transform.position}");
        
        List<Slot> adjacentEmpty = new List<Slot>();
        Vector3 centerPos = centerSlot.transform.position;
        
        // Board spacing - vertical is ~1.8, horizontal is 2.5
        float verticalSpacing = 1.8f;
        float horizontalSpacing = 2.5f;
        
        // Check in 4 cardinal directions with correct spacing
        Vector3[] directions = new Vector3[]
        {
            new Vector3(0, verticalSpacing, 0),      // Up
            new Vector3(horizontalSpacing, 0, 0),    // Right
            new Vector3(0, -verticalSpacing, 0),     // Down
            new Vector3(-horizontalSpacing, 0, 0)    // Left
        };
        
        int totalSlots = GameController.Instance?.Board?.Slots?.Count ?? 0;
        Debug.Log($"    Total slots in board: {totalSlots}");
        
        if (totalSlots == 0)
        {
            Debug.LogError("    GameController.Instance.Board.Slots is empty or null!");
            return adjacentEmpty;
        }
        
        foreach (Slot slot in GameController.Instance.Board.Slots)
        {
            if (slot == centerSlot)
            {
                Debug.Log($"    Skipping center slot");
                continue;
            }
            
            if (slot.Occupied)
            {
                Debug.Log($"    Skipping occupied slot at {slot.transform.position}");
                continue;
            }
            
            Vector3 slotPos = slot.transform.position;
            
            // Check if this slot is adjacent (within reasonable distance)
            foreach (Vector3 dir in directions)
            {
                Vector3 expectedPos = centerPos + dir;
                float distance = Vector3.Distance(slotPos, expectedPos);
                
                // Use a tolerance of 0.5 units for matching
                if (distance < 0.5f)
                {
                    adjacentEmpty.Add(slot);
                    Debug.Log($"    ? Found adjacent empty slot at {slotPos} (direction: {dir}, distance: {distance})");
                    break;
                }
            }
        }
        
        Debug.Log($"    Total adjacent empty slots found: {adjacentEmpty.Count}");
        return adjacentEmpty;
    }
    
    /// <summary>
    /// Creates a seedling card with 1/1/1/1 power values.
    /// </summary>
    private Card CreateSeedlingCard(Team team, Vector3 position)
    {
        Debug.Log($"    CreateSeedlingCard() - Team: {team}, Position: {position}");
        
        GameObject cardPrefab = GameController.Instance.CardPrefab;
        
        if (cardPrefab == null)
        {
            Debug.LogError("    GardenerEffect: Card prefab not found in GameController!");
            return null;
        }
        
        Debug.Log($"    Card prefab found: {cardPrefab.name}");
        
        GameObject cardObj = Object.Instantiate(cardPrefab, position, Quaternion.identity);
        Debug.Log($"    Card GameObject instantiated: {cardObj.name}");
        
        Card card = cardObj.GetComponent<Card>();
        
        if (card == null)
        {
            Debug.LogError("    GardenerEffect: Card component not found on instantiated prefab!");
            Object.Destroy(cardObj);
            return null;
        }
        
        Debug.Log($"    Card component found");
        
        // Set up the card data
        if (seedlingCardData != null)
        {
            // Use the configured seedling card data (create a copy)
            Debug.Log($"    Using configured seedling CardData: {seedlingCardData.Id}");
            card.CardData = Object.Instantiate(seedlingCardData);
        }
        else
        {
            // Create a basic 1/1/1/1 seedling card
            Debug.Log($"    Creating basic 1/1/1/1 seedling CardData");
            CardData basicSeedling = ScriptableObject.CreateInstance<CardData>();
            basicSeedling.Id = "seedling_summoned";
            basicSeedling.Power = new int[] { 1, 1, 1, 1 };
            basicSeedling.ElementType = ElementType.EARTH;
            basicSeedling.EnergyCost = 0;
            card.CardData = basicSeedling;
        }
        
        card.Team = team;
        Debug.Log($"    Card team set to: {team}");
        
        // Set the appropriate layer based on team
        string layerName = team == Team.BLUE ? "PlayerCard" : "EnemyCard";
        int layer = LayerMask.NameToLayer(layerName);
        Debug.Log($"    Setting layer to: {layerName} (layer index: {layer})");
        
        cardObj.layer = layer;
        
        foreach (Transform child in cardObj.transform)
        {
            child.gameObject.layer = layer;
        }
        
        // Enable collider
        Collider2D collider = cardObj.GetComponent<Collider2D>();
        if (collider != null)
        {
            collider.enabled = true;
            Debug.Log($"    Collider enabled");
        }
        else
        {
            Debug.LogWarning($"    No Collider2D found on card!");
        }
        
        Debug.Log($"    ? Seedling card created successfully");
        return card;
    }
    
    /// <summary>
    /// Simulate the gardener effect for AI calculation.
    /// </summary>
    public override int Simulate(Card playedCard, Slot slot)
    {
        // Summoning a seedling is worth points
        List<Slot> adjacentEmpty = GetAdjacentEmptySlots(slot);
        
        if (adjacentEmpty.Count > 0)
        {
            return 3;
        }
        
        return 0;
    }
}
