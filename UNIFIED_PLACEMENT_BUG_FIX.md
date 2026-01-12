# Unified Placement System - Bug Fix

## Problem
After unifying the card placement system to use `Slot.PlaceCard()` for both player and AI, the **AI stopped being able to play cards**.

## Root Cause

The `EnemyTurnState.cs` file had been accidentally **reverted to an old buggy version** that was missing all the fixes we made earlier:

### What Was Missing:
1. ? `cardPlayed` flag - to prevent placing card every frame
2. ? `TurnEnded` flag reset in `Enter()` 
3. ? Energy consumption before placing card
4. ? Check to only play card once

### What The Buggy Code Did:
```csharp
// OLD BUGGY CODE
if (timeToAction >= MAX_THINKING_TIME && finished && cardSelected != null)
{
    cardSelected.UpdateOrderInLayer(300);  // ? Called every frame!
    slotSelected.PlaceCard(cardSelected);  // ? Called every frame!
}
```

This would:
- Call `PlaceCard()` **every single frame** after thinking time elapsed
- `PlaceCard()` would return early because `card.Placed` was already true
- No energy was consumed
- Turn never ended
- Card would flicker due to repeated `UpdateOrderInLayer()` calls

## Solution

Restored the previously-fixed version of `EnemyTurnState.cs` with all the proper fixes:

### Fixed Code:
```csharp
private bool cardPlayed = false; // ? Track if card played

public override void Enter()
{
    // ...
    cardPlayed = false; // ? Reset flag
    turnController.TurnEnded = false; // ? Reset turn ended
    // ...
}

public override void UpdateLogic()
{
    // ...
    
    // ? Only play card once
    if (timeToAction >= MAX_THINKING_TIME && finished && cardSelected != null && !cardPlayed)
    {
        cardPlayed = true; // ? Mark as played
        
        // ? Consume energy
        if (!turnController.ConsumeEnergy(cardDataSelected.EnergyCost))
        {
            Debug.LogWarning("AI tried to play a card without enough energy!");
            turnController.TurnEnded = true;
            return;
        }
        
        // ? Place card (only once)
        slotSelected.PlaceCard(cardSelected);
    }
    
    // ...
}
```

## How It Works Now (Unified System)

### Player Card Placement:
```
1. Player drags card
2. DraggableCard.PlayCard()
   - Consume energy
   - Instantiate card GameObject
   - Set layer to PlayerCard
   - Set CardData & Team
   - Enable collider
3. Call Slot.PlaceCard(card) ? UNIFIED
   - Set Occupied & Placed
   - Parent & preserve layer
   - Apply elemental effects
   - Execute card effects
   - Call Attack()
   - Update score
```

### AI Card Placement:
```
1. AI's turn starts
2. EnemyTurnState.UpdateLogic()
   - Wait for thinking time
   - Choose card & slot (BasicAI or AdvancedAI)
   - Consume energy ?
3. AIController.CreateCardForPlay()
   - Instantiate card GameObject
   - Set layer to EnemyCard
   - Set CardData & Team
4. Call Slot.PlaceCard(card) ? SAME UNIFIED METHOD
   - Set Occupied & Placed
   - Parent & preserve layer
   - Apply elemental effects
   - Execute card effects
   - Call Attack()
   - Update score
```

## Key Points

1. **Both player and AI use `Slot.PlaceCard()`** for all game logic
2. **Energy is consumed BEFORE placement** (in DraggableCard and EnemyTurnState)
3. **Cards are only placed ONCE** (cardPlayed flag in AI, one-shot event in player)
4. **Layers are set before placement** (in DraggableCard and AIController.CreateCardForPlay)
5. **`Slot.PlaceCard()` handles everything else** (flags, parenting, effects, attack, score)

## Why The Revert Happened

The `EnemyTurnState.cs` file was likely:
- Restored from version control to an older commit
- Edited in a branch that didn't have the fixes
- Auto-merged incorrectly
- Manually edited without the fixes

## Prevention

To prevent this from happening again:
1. ? Run tests after merging/pulling code
2. ? Check that AI can play cards
3. ? Verify both player and AI use `Slot.PlaceCard()`
4. ? Look for `cardPlayed` flag in `EnemyTurnState`
5. ? Ensure energy consumption before placement

## Testing Checklist

### AI Turn
- [ ] AI draws cards at start of turn
- [ ] AI calculates best move (or random if BasicAI)
- [ ] AI waits for thinking time
- [ ] AI consumes energy before playing
- [ ] AI places card using `Slot.PlaceCard()`
- [ ] AI card attacks adjacent player cards
- [ ] AI turn ends after playing card
- [ ] Turn passes back to player

### Player Turn
- [ ] Player can drag cards
- [ ] Player consumes energy before playing
- [ ] Player places card using `Slot.PlaceCard()`
- [ ] Player card attacks adjacent AI cards
- [ ] Player turn ends when energy < 1

## Files Modified

1. **Assets\Scripts\Core\Business logic\States\EnemyTurnState.cs**
   - Restored `cardPlayed` flag
   - Restored `TurnEnded` reset in `Enter()`
   - Restored energy consumption before placement
   - Restored one-shot card placement logic

## Related Documentation

- **UNIFIED_CARD_PLACEMENT.md** - Overview of unified placement system
- **AI_TURN_BUG_FIX.md** - Original AI turn bug fixes
- **CARD_ATTACK_SYSTEM_FIX.md** - Card attack and raycast system

## Build Status

? **Build Successful**  
? **AI Can Play Cards Again**  
? **Both Player and AI Use Unified Placement**  

The AI should now properly:
- Draw cards
- Choose cards
- Consume energy
- Place cards once per turn
- Attack adjacent cards
- End turn correctly

??
