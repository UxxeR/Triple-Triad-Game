# Unified Card Placement System

## Problem
The game had **two separate code paths** for placing cards:
1. **Player cards**: `DraggableCard.PlayCard()` - Duplicated all placement logic
2. **AI cards**: `EnemyTurnState` ? `Slot.PlaceCard()` - Used centralized logic

This caused:
- ? Code duplication
- ? Inconsistent behavior between player and AI cards
- ? Bugs that only affected one path (player cards not attacking)
- ? Difficult maintenance - fixes needed in two places

## Solution: Unified Placement Through Slot.PlaceCard()

Both player and AI now use the **same centralized `Slot.PlaceCard()` method**.

### Architecture

```
Player Action Flow:
DraggableCard.PlayCard()
  ?
  1. Consume energy
  2. Instantiate card
  3. Set layer (PlayerCard)
  4. Set data & team
  5. Enable collider
  ?
Slot.PlaceCard(card)  ? UNIFIED METHOD
  ?
  - Set Occupied & Placed flags
  - SetParent & preserve layer
  - Apply elemental effects
  - Execute card effects
  - Attack adjacent cards
  - Update score
  - Trigger events

AI Action Flow:
EnemyTurnState
  ?
AIController.CreateCardForPlay()
  ?
  1. Instantiate card
  2. Set layer (EnemyCard)
  3. Set data & team
  ?
Slot.PlaceCard(card)  ? SAME UNIFIED METHOD
  ?
  (same logic as player)
```

## Responsibilities

### DraggableCard.PlayCard() - Setup Phase
**Responsibilities:**
- ? Check if player can play (turn check, energy check)
- ? Consume energy
- ? Instantiate the card GameObject
- ? Set the correct layer (PlayerCard)
- ? Set CardData and Team
- ? Enable collider for raycast detection
- ? Call `Slot.PlaceCard()` for unified placement logic
- ? Clean up the draggable card from hand

**What it does NOT do:**
- ? Set Occupied/Placed flags (Slot.PlaceCard does this)
- ? Parent to slot (Slot.PlaceCard does this)
- ? Apply elemental effects (Slot.PlaceCard does this)
- ? Execute card effects (Slot.PlaceCard does this)
- ? Call Attack() (Slot.PlaceCard does this)
- ? Update score (Slot.PlaceCard does this)
- ? Trigger events (Slot.PlaceCard does this)

### AIController.CreateCardForPlay() - Setup Phase
**Responsibilities:**
- ? Instantiate the card GameObject
- ? Set the correct layer (EnemyCard)
- ? Set CardData and Team
- ? Return the card for EnemyTurnState to place

**What it does NOT do:**
- ? Place the card (EnemyTurnState calls Slot.PlaceCard)
- ? Any game logic (all in Slot.PlaceCard)

### Slot.PlaceCard() - Unified Placement Logic
**Responsibilities** (centralized for both player and AI):
- ? Validate card can be placed (not already placed, slot not occupied)
- ? Set Occupied and Placed flags
- ? Parent card to slot & preserve layer through SetParent
- ? Apply elemental effects (+1/-1 power based on element matching)
- ? Execute OnPlayEffects (card-specific effects)
- ? Call Attack() to capture adjacent cards
- ? Update the game score
- ? Trigger CardPlayed event for listeners

## Key Implementation Details

### Layer Preservation Through SetParent

```csharp
public void PlaceCard(Card card)
{
    // ...validation...
    
    // Store the layer BEFORE parenting
    int originalLayer = card.gameObject.layer;
    
    // Parent the card (Unity may reset layer here!)
    card.transform.SetParent(transform);
    card.transform.position = this.transform.position;
    
    // Restore the layer AFTER parenting
    card.gameObject.layer = originalLayer;
    
    // Also restore layers for all children
    foreach (Transform child in card.transform)
    {
        child.gameObject.layer = originalLayer;
    }
    
    // ...game logic...
}
```

This ensures the card's layer is preserved through the `SetParent()` call, which can silently reset layers in Unity.

## Benefits of Unified Approach

### 1. Single Source of Truth
- ? All card placement logic in ONE place
- ? Bugs fixed once, apply to both player and AI
- ? New features added once, work for both

### 2. Consistent Behavior
- ? Player and AI cards behave identically
- ? Same element bonuses
- ? Same effect execution
- ? Same attack logic
- ? Same score updates

### 3. Easier Maintenance
- ? Changes made in one place
- ? Less code duplication
- ? Clearer separation of concerns
- ? Easier to test

### 4. Easier to Extend
- ? Want to add a new placement rule? Add it to Slot.PlaceCard once
- ? Want to add a new card effect? It works for both player and AI
- ? Want to change attack logic? Change it once

## Testing Checklist

### Player Card Placement
- [ ] Player can drag and place cards on empty slots
- [ ] Player cards attack adjacent AI cards
- [ ] Player cards apply elemental bonuses correctly
- [ ] Player card effects execute before attack
- [ ] Score updates after player places card
- [ ] Player cards maintain PlayerCard layer
- [ ] Player cards have colliders enabled for raycasts

### AI Card Placement
- [ ] AI can place cards on empty slots
- [ ] AI cards attack adjacent player cards
- [ ] AI cards apply elemental bonuses correctly
- [ ] AI card effects execute before attack
- [ ] Score updates after AI places card
- [ ] AI cards maintain EnemyCard layer
- [ ] AI cards have colliders enabled for raycasts

### Both Player and AI
- [ ] Combo attacks work (captured cards trigger attacks)
- [ ] Same Rule works (2+ matching power sides)
- [ ] Plus Rule works (2+ matching power sums)
- [ ] Cards change team color when captured
- [ ] Game ends when board is full
- [ ] Turn advances properly after placement

## Migration Notes

### Before (Duplicated Logic)
```csharp
// DraggableCard.PlayCard() - 50+ lines of duplicated logic
private void PlayCard(Slot slot)
{
    // Instantiate
    // Set properties
    // Set layer
    // Enable collider
    // Parent to slot
    // Apply elemental effects ? DUPLICATED
    // Execute card effects     ? DUPLICATED
    // Call Attack()            ? DUPLICATED
    // Update score             ? DUPLICATED
    // Trigger events           ? DUPLICATED
}
```

### After (Unified Logic)
```csharp
// DraggableCard.PlayCard() - ~20 lines, focused on setup
private void PlayCard(Slot slot)
{
    // Consume energy
    // Instantiate
    // Set layer
    // Set properties
    // Enable collider
    slot.PlaceCard(card); ? UNIFIED
}

// Slot.PlaceCard() - ~40 lines, all game logic centralized
public void PlaceCard(Card card)
{
    // Validation
    // Flags & parenting
    // Layer preservation
    // Elemental effects
    // Card effects
    // Attack
    // Score
    // Events
}
```

## Future Improvements

With this unified system, we can easily add:

1. **Placement animations**: Add to `Slot.PlaceCard()` once
2. **Sound effects**: Play placement sound in `Slot.PlaceCard()`
3. **Placement restrictions**: Add validation in `Slot.PlaceCard()`
4. **Multiplayer**: Both players use same placement logic
5. **Replays**: Record calls to `Slot.PlaceCard()`
6. **Tutorials**: Show placement logic in one place
7. **Modding**: Mod authors only need to understand one method

## Files Modified

1. **Assets\DraggableCard.cs**
   - Simplified `PlayCard()` to use `Slot.PlaceCard()`
   - Removed duplicated game logic
   - Focused on card instantiation and setup only

2. **Assets\Scripts\Core\Business logic\Board\Slot.cs**
   - Already had unified placement logic
   - Added layer preservation through SetParent
   - Now used by both player and AI

3. **Assets\Scripts\Core\Business logic\States\EnemyTurnState.cs**
   - Already used `Slot.PlaceCard()`
   - No changes needed (benefited from unified approach)

## Related Documentation

- **SETPARENT_LAYER_RESET_FIX.md**: Details on layer preservation
- **CARD_ATTACK_SYSTEM_FIX.md**: Attack system and raycast detection
- **AI_TURN_BUG_FIX.md**: AI-specific turn management

## Conclusion

By unifying card placement through `Slot.PlaceCard()`, we've:
- ? Eliminated code duplication
- ? Fixed player card attack issues
- ? Made the codebase more maintainable
- ? Ensured consistent behavior between player and AI
- ? Made future features easier to implement

**The principle**: When player and AI do the same thing, they should use the same code! ??
