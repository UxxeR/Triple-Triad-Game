# GardenerEffect Debug Logging

## Purpose
Added comprehensive debug logging to diagnose why the Gardener effect isn't executing.

## What to Look For in Console

### 1. When a card with Gardener effect is played:

#### Expected Log Flow:
```
=== Slot.PlaceCard() CALLED ===
  Card: [CardName]
  Slot Position: [Position]
  Card Placed: False
  Slot Occupied: False
  
  Checking for pre-attack effects...
  Found [N] OnPlayEffects
    Executing effect: GardenerEffect
    
GardenerEffect.Execute() called - this should do nothing (effect runs post-attack)

  Calling card.Attack()...
  
  Checking for post-attack effects...
  Iterating through [N] effects for post-attack...
    Effect: GardenerEffect, HasPostAttackEffect: True
    ? Executing post-attack effect: GardenerEffect
    
=== GardenerEffect.ExecuteAfterAttack() CALLED ===
  Played Card: [CardName]
  Team: [BLUE/RED]
  Slot Position: [Position]
  
  GetAdjacentEmptySlots() - Center slot: [Position]
    Total slots in board: [N]
    ? Found adjacent empty slot at [Position] (direction: [X,Y,Z], distance: [N])
    Total adjacent empty slots found: [N]
  
  Found [N] adjacent empty slots
  Selected target slot at position: [Position]
  Creating seedling card...
  
    CreateSeedlingCard() - Team: [BLUE/RED], Position: [Position]
    Card prefab found: [PrefabName]
    Card GameObject instantiated: [Name]
    Card component found
    Using configured seedling CardData: [ID]
    Card team set to: [BLUE/RED]
    Setting layer to: [PlayerCard/EnemyCard] (layer index: [N])
    Collider enabled
    ? Seedling card created successfully
    
  Seedling card created successfully. Placing in slot...
  
GardenerEffect: ? Successfully summoned seedling at slot position [Position]

=== GardenerEffect.ExecuteAfterAttack() COMPLETE ===
=== Slot.PlaceCard() COMPLETE ===
```

### 2. Common Issues to Diagnose:

#### Issue: Effect not being called at all
**Look for**: 
- Missing "Checking for post-attack effects..." log
- "No post-attack effects found (OnPlayEffects is null or empty)"
- **Solution**: The card doesn't have the GardenerEffect assigned in its OnPlayEffects list

#### Issue: Effect called but HasPostAttackEffect is False
**Look for**:
- "Effect: GardenerEffect, HasPostAttackEffect: False"
- **Solution**: The effect isn't properly overriding HasPostAttackEffect property

#### Issue: No adjacent empty slots
**Look for**:
- "Found 0 adjacent empty slots"
- "No adjacent empty slots available for seedling"
- Check logs showing which slots are being skipped (occupied vs center)
- **Solution**: Play the card in a position with at least one empty adjacent slot

#### Issue: Wrong slot spacing
**Look for**:
- "Total adjacent empty slots found: 0" but you see empty adjacent slots
- Distance values in "Found adjacent empty slot" logs that seem too large
- **Solution**: Adjust `slotSpacing` value (currently 2.5f) in GardenerEffect.cs

#### Issue: Card prefab not found
**Look for**:
- "Card prefab not found in GameController!"
- **Solution**: Assign the card prefab to GameController.CardPrefab in the Inspector

#### Issue: Board.Slots is empty
**Look for**:
- "Total slots in board: 0"
- "GameController.Instance.Board.Slots is empty or null!"
- **Solution**: Ensure Board component is properly set up with Slots list populated

## How to Use

1. **Play the game** with a card that has the GardenerEffect assigned
2. **Open the Console window** (Window > General > Console in Unity)
3. **Play the card** on the board
4. **Look for the log flow** described above
5. **Identify where the flow breaks** to find the issue

## Removing Debug Logs

Once the issue is resolved, you can:
1. Remove the `Debug.Log()` statements
2. OR change them to `Debug.LogWarning()` for important ones
3. OR wrap them in `#if UNITY_EDITOR` to only log in editor mode:

```csharp
#if UNITY_EDITOR
Debug.Log("Debug message here");
#endif
```

## Key Debug Points

### In GardenerEffect.cs:
- ? ExecuteAfterAttack called
- ? Adjacent slot search
- ? Card creation process
- ? Layer assignment
- ? PlaceCard call

### In Slot.cs:
- ? PlaceCard entry
- ? Pre-attack effects execution
- ? Attack call
- ? Post-attack effects check
- ? HasPostAttackEffect flag check
- ? ExecuteAfterAttack call

## Test Checklist

- [ ] GardenerEffect is assigned to a card's OnPlayEffects list
- [ ] Card is played on a slot with at least one adjacent empty slot
- [ ] GameController has CardPrefab assigned
- [ ] Board has Slots list populated
- [ ] Console shows the full log flow without errors
- [ ] Seedling card appears on an adjacent slot after the Gardener card attacks
