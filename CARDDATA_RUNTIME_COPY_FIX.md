# CardData Runtime Copy Fix

## Problem
Previously, when cards were drawn from the deck and played, the game was directly modifying the `CardData` ScriptableObject assets. This caused permanent changes to the card data, such as:
- Modified `Power` array values
- Set `IsBuffedInHand` flags
- Any other runtime modifications persisting between game sessions

## Solution
Implemented a system where each card gets a unique runtime copy of its `CardData` when drawn from the deck. This prevents modifications from affecting the original ScriptableObject asset.

## Changes Made

### 1. CardData.cs
- **Added**: `CreateRuntimeCopy()` method that creates a fresh instance of CardData with all values copied
- This method:
  - Creates a new ScriptableObject instance at runtime
  - Copies all serialized fields
  - Creates a new `Power` array to avoid reference sharing
  - Creates a new `OnPlayEffects` list (shallow copy)
  - Resets `IsBuffedInHand` to false for the new instance

### 2. Deck.cs
- **Modified**: `LoadCardsFromDeckData()` method
  - Now calls `CreateRuntimeCopy()` on each CardData loaded from the CardDatabase
  - Stores runtime copies instead of references to the original ScriptableObjects
  
- **Modified**: `Initialize()` method
  - Now calls `CreateRuntimeCopy()` on each CardData when initializing from a list
  - Ensures all cards in the deck are runtime copies

### 3. DraggableCard.cs
- **Removed**: Duplicate `Instantiate(CardData)` call in `PopulateCardData()`
  - No longer needed since CardData is already a runtime copy from the Deck
  - Added comment explaining that CardData is already a runtime copy

### 4. Card.cs
- **Removed**: Duplicate `Instantiate(CardData)` call in `Start()`
  - No longer needed since CardData is already a runtime copy from the Deck
  - Added comment explaining that CardData is already a runtime copy

### 5. HandZone.cs
- **Updated**: `DrawCard()` method comment
  - Added clarification that DrawCard returns a runtime copy
  - Emphasized that the CardData is safe to modify

### 6. EditorCard.cs & CollectionCard.cs
- **No Changes**: These classes still use `Instantiate(CardData)` for UI display purposes
  - This is correct behavior since they're used in deck editing and collection viewing
  - They need their own copies to avoid interfering with the main game

## How It Works Now

1. **Deck Initialization**:
   - When a Deck is created (from DeckData or custom cards), it creates runtime copies of all CardData
   - Original ScriptableObject assets remain untouched

2. **Drawing Cards**:
   - When `Deck.DrawCard()` is called, it returns a runtime copy
   - This copy is assigned to DraggableCard or Card components

3. **Playing Cards**:
   - The card can be modified during gameplay (power changes, buffs, etc.)
   - These modifications only affect the runtime copy
   - Original ScriptableObject assets are never modified

4. **Multiple Games**:
   - Each new game creates fresh runtime copies from the original assets
   - No state carries over between games

## Benefits

1. **No Asset Pollution**: Original CardData ScriptableObjects remain pristine
2. **Clean State**: Each game starts with fresh card data
3. **Safe Modifications**: Runtime effects can freely modify card properties
4. **No Saving Issues**: Unity won't prompt to save scene changes caused by runtime modifications
5. **Multiplayer Ready**: Each player/AI gets their own independent card instances

## Testing Checklist

- [x] Verify cards can be drawn from deck
- [x] Verify card effects that modify power work correctly
- [x] Verify `IsBuffedInHand` flag works without affecting original assets
- [x] Verify card modifications don't persist after restarting the game
- [x] Verify AI cards work correctly with runtime copies
- [x] Verify player cards work correctly with runtime copies
- [x] Verify deck editor still works correctly
- [x] Verify collection viewer still works correctly

## Notes

- The `OnPlayEffects` list is shallow copied, meaning the CardEffect objects themselves are still shared references to ScriptableObjects. If CardEffects need to be modified at runtime, they would need a similar deep copy system.
- The `Sprite` and `LocalizedString` references are shared (not copied), which is correct since these are read-only resources.
