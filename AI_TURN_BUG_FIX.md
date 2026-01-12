# AI Turn Bug Fix

## Problem Description
The AI turn system had two critical bugs:
1. **Visual flickering**: Cards would constantly appear and disappear in slots with random rendering order
2. **Turn lockup**: The turn would never advance back to the player after the AI played a card

## Root Causes

### 1. Infinite Card Placement Loop
In `EnemyTurnState.UpdateLogic()`, the condition:
```csharp
if (timeToAction >= MAX_THINKING_TIME && finished && cardSelected != null)
{
    cardSelected.UpdateOrderInLayer(300);
    slotSelected.PlaceCard(cardSelected);
}
```

This condition remained true every frame after the thinking time elapsed, causing:
- `UpdateOrderInLayer(300)` to add 300 to the sorting order **every frame**
- `PlaceCard()` to be called repeatedly, even though the card was already placed

### 2. Missing Energy Consumption
The AI wasn't consuming energy when playing cards, so:
- `TurnEnded` was never set to `true` (this happens in `TurnController.ConsumeEnergy()` when energy < 1)
- The turn transition logic never triggered
- The game remained stuck in the enemy turn state

### 3. Missing Occupied Check
`Slot.PlaceCard()` only checked if `card.Placed` was true, but didn't check if the slot itself was already occupied, allowing duplicate placement attempts.

## Solutions Implemented

### 1. Added `cardPlayed` Flag in EnemyTurnState
```csharp
private bool cardPlayed = false; // Track if card has been played this turn
```

This flag ensures:
- Card is only placed once per turn
- The placement logic only executes once
- No repeated visual updates

### 2. Added Energy Consumption Before Placement
```csharp
if (!turnController.ConsumeEnergy(cardDataSelected.EnergyCost))
{
    Debug.LogWarning("AI tried to play a card without enough energy!");
    turnController.TurnEnded = true;
    return;
}
```

This ensures:
- Energy is properly consumed
- `TurnEnded` is set to `true` when energy < 1
- Turn transition logic is triggered correctly

### 3. Enhanced Slot Occupied Check
```csharp
if (card.Placed || Occupied)
{
    return;
}
```

This prevents:
- Duplicate card placement in the same slot
- Redundant processing when the method is accidentally called multiple times

### 4. Reset TurnEnded Flag
```csharp
turnController.TurnEnded = false; // Reset turn ended flag
```

Added in `Enter()` to ensure the flag is properly reset at the start of each turn.

## Files Modified

1. **Assets\Scripts\Core\Business logic\Board\Slot.cs**
   - Added `Occupied` check to prevent duplicate placement
   - Updated documentation to clarify AI usage

2. **Assets\Scripts\Core\Business logic\States\EnemyTurnState.cs**
   - Added `cardPlayed` flag
   - Reset `TurnEnded` flag in `Enter()`
   - Added energy consumption before card placement
   - Added checks to prevent card placement when already played
   - Removed redundant `UpdateOrderInLayer()` call

## Testing Checklist
- [ ] AI plays one card per turn without flickering
- [ ] Turn advances back to player after AI plays
- [ ] AI properly skips turn when out of energy
- [ ] Game ends properly when board is full
- [ ] Cards don't get stuck in placement loop
- [ ] Rendering order stays consistent

## Related Systems
- **Energy System**: Now properly integrated with AI turns
- **Turn Controller**: Turn transitions now work correctly
- **DraggableCard**: Player card system already working correctly (this was AI-specific)
