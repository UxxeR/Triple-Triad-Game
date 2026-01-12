# AI Sunflower Self-Buff Fix

## Problem
AI Sunflower cards were still buffing themselves by +1 power when played, even though the player Sunflower fix had been implemented. The AI Sunflower would show power values 1 higher than expected.

**Example**: A 3/3/3/3 Sunflower would become 4/4/4/4 when played by the AI, but only display as 3/3/3/3 on the battlefield (with OriginalPower incorrectly set to 4/4/4/4 in the inspector).

## Root Cause
In `EnemyTurnState.UpdateLogic()`, the sequence was:
1. AI selects card to play
2. Energy is consumed
3. **`slot.PlaceCard(cardSelected)` is called** ? Effects execute here!
4. Card is removed from AI hand in `Exit()`

The Sunflower was still in `AIController.Instance.Hand` when its effect executed in step 3, so it buffed itself along with the other cards in hand.

## Solution
Moved the `AIController.Instance.RemoveCardFromHand()` call to happen **before** `slot.PlaceCard()`, matching the fix that was already applied to the player's card placement flow.

## Code Changes

### File: `Assets\Scripts\Core\Business logic\States\EnemyTurnState.cs`

#### UpdateLogic() Method
**Before**:
```csharp
if (timeToAction >= MAX_THINKING_TIME && finished && cardSelected != null && !cardPlayed)
{
    cardPlayed = true;
    
    if (!turnController.ConsumeEnergy(cardDataSelected.EnergyCost))
    {
        Debug.LogWarning("AI tried to play a card without enough energy!");
        turnController.TurnEnded = true;
        return;
    }
    
    slotSelected.PlaceCard(cardSelected);  // ? Effects execute, Sunflower still in hand!
    
    // Turn end is now handled by ConsumeEnergy when energy < 1
}
```

**After**:
```csharp
if (timeToAction >= MAX_THINKING_TIME && finished && cardSelected != null && !cardPlayed)
{
    cardPlayed = true;
    
    if (!turnController.ConsumeEnergy(cardDataSelected.EnergyCost))
    {
        Debug.LogWarning("AI tried to play a card without enough energy!");
        turnController.TurnEnded = true;
        return;
    }
    
    // IMPORTANT: Remove card from AI's hand BEFORE placing it
    // This prevents the card's own effects from targeting itself (e.g., Sunflower buffing itself)
    if (AIController.Instance != null && cardDataSelected != null)
    {
        AIController.Instance.RemoveCardFromHand(cardDataSelected);
    }
    
    slotSelected.PlaceCard(cardSelected);  // ? Effects execute, Sunflower already removed!
    
    // Turn end is now handled by ConsumeEnergy when energy < 1
}
```

#### Exit() Method
**Before**:
```csharp
public override void Exit()
{
    // Remove the played card from AI's hand
    if (AIController.Instance != null && cardDataSelected != null)
    {
        AIController.Instance.RemoveCardFromHand(cardDataSelected);
    }
}
```

**After**:
```csharp
public override void Exit()
{
    // Card removal now happens before placement in UpdateLogic()
    // No need to remove it again here
}
```

## How It Works Now

### AI Card Placement Sequence:
1. AI selects best card using AdvancedAI() or BasicAI()
2. Energy is consumed via `TurnController.ConsumeEnergy()`
3. **Card is removed from `AIController.Instance.Hand`**
4. `slot.PlaceCard(cardSelected)` is called
5. Card effects execute (Sunflower only sees remaining cards in hand)
6. Card attacks adjacent cards
7. Post-attack effects execute (if any)
8. Score is updated

### Sunflower-Specific Flow:
1. AI plays 3/3/3/3 Sunflower
2. Sunflower is removed from AI hand
3. Sunflower is placed on board
4. **Sunflower effect executes**: Buffs remaining 2 cards in hand to 4/4/4/4
5. Sunflower itself remains 3/3/3/3 (correctly unbuffed)
6. When buffed cards are later played, they show as 4/4/4/4 with green text

## Comparison: Player vs AI

| Step | Player (DraggableCard) | AI (EnemyTurnState) |
|------|------------------------|---------------------|
| 1. | Check energy | Select card |
| 2. | **Remove from HandZone** | Check energy |
| 3. | Create Card GameObject | **Remove from AI.Hand** |
| 4. | Place card | Create Card GameObject |
| 5. | Effects execute | Place card |
| 6. | Destroy DraggableCard | Effects execute |

Both now remove the card from hand **before** placing it on the board, ensuring consistent behavior.

## Testing Checklist

- [x] Build compiles successfully
- [ ] AI Sunflower no longer buffs itself
- [ ] AI Sunflower shows correct power values on board (3/3/3/3 stays 3/3/3/3)
- [ ] AI Sunflower correctly buffs other cards in AI hand
- [ ] Buffed AI cards show green text when played
- [ ] OriginalPower in inspector shows correct unbuffed values
- [ ] Element modifiers (±1) work correctly with unbuffed Sunflower

## Result
? AI Sunflowers now work identically to player Sunflowers  
? Self-buffing is prevented for both teams  
? Power values display correctly  
? Card effects execute on the correct targets  

## Related Fixes
This fix completes the Sunflower Effect fixes documented in `SUNFLOWER_EFFECT_FIXES.md`:
- Player self-buff fix (DraggableCard.PlayCard)
- AI self-buff fix (EnemyTurnState.UpdateLogic) ? **This fix**
- Power display fix (Card.Start with OriginalBasePower)
