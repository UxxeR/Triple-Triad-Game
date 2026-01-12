# Sunflower Effect Fixes

## Problems Fixed

### 1. Sunflower Card Buffing Itself
**Problem**: When a Sunflower card was played, it would buff its own power by +1 because it was still in the HandZone (for player) or AI hand (for AI) when the effect executed.

**Root Cause**: The card placement sequence was:
1. Create new Card on board
2. Execute effects (Sunflower buffs all cards in hand)
3. Remove card from hand
4. Destroy DraggableCard (player only)

The Sunflower card was still present in the hand when step 2 executed, so it buffed itself.

**Solution**: 
- **Player**: Moved `handZone.RemoveCard(this)` to execute **before** `slot.PlaceCard()` in `DraggableCard.PlayCard()`
- **AI**: Moved `AIController.Instance.RemoveCardFromHand()` to execute **before** `slot.PlaceCard()` in `EnemyTurnState.UpdateLogic()`

**New Sequence**:
1. Remove card from hand
2. Create new Card on board
3. Execute effects (Sunflower only buffs remaining cards)
4. Destroy DraggableCard (player only)

### 2. Enemy Cards Showing Wrong Power Values
**Problem**: When AI Sunflower buffed AI hand cards, the buffed cards would show incorrect power values on the battlefield. The inspector showed the correct (buffed) power, but the displayed values were 1 lower.

**Root Cause**: When a buffed card's `Card.Start()` method ran, it would execute:
```csharp
OriginalPower = CardData.Power;  // This saves the BUFFED power as "original"
```

Then when the card was placed and element modifiers (+1/-1) were applied, it would use these already-buffed values as the baseline, leading to confusion about what the "original" power actually was.

**Solution**: Added `OriginalBasePower` field to `CardData` that stores the unbuffed power values when the runtime copy is created. Modified `Card.Start()` to use this when the card was buffed in hand:

```csharp
if (CardData.IsBuffedInHand && CardData.OriginalBasePower != null)
{
    OriginalPower = CardData.OriginalBasePower;  // Use the true original, not buffed
}
else
{
    OriginalPower = CardData.Power;
}
```

## Files Modified

### 1. DraggableCard.cs - `PlayCard()` method
**Change**: Moved `handZone.RemoveCard(this)` before `slot.PlaceCard(newBoardCard)`

**Before**:
```csharp
private void PlayCard(Slot slot)
{
    // ... energy check ...
    
    // Create the board card instance
    GameObject newBoardCardObj = Instantiate(boardCardPrefab, ...);
    Card newBoardCard = newBoardCardObj.GetComponent<Card>();
    
    // ... setup card ...
    
    slot.PlaceCard(newBoardCard);  // Effects execute here!
    
    handZone.RemoveCard(this);  // TOO LATE - effect already ran
    Destroy(this.gameObject);
}
```

**After**:
```csharp
private void PlayCard(Slot slot)
{
    // ... energy check ...
    
    // IMPORTANT: Remove the card from hand BEFORE placing it
    // This prevents the card's own effects from targeting itself
    handZone.RemoveCard(this);
    
    // Create the board card instance
    GameObject newBoardCardObj = Instantiate(boardCardPrefab, ...);
    Card newBoardCard = newBoardCardObj.GetComponent<Card>();
    
    // ... setup card ...
    
    slot.PlaceCard(newBoardCard);  // Effects execute now, card already removed from hand
    
    Destroy(this.gameObject);
}
```

### 2. CardData.cs
**Changes**:
- Added `OriginalBasePower` field (NonSerialized)
- Modified `CreateRuntimeCopy()` to initialize `OriginalBasePower`

```csharp
/// <summary>
/// Stores the original base power values before any buffs were applied.
/// Used to correctly display buffed cards with green text.
/// </summary>
[System.NonSerialized]
public int[] OriginalBasePower;

public CardData CreateRuntimeCopy()
{
    // ... existing code ...
    
    // Store the original base power values (before any buffs)
    copy.OriginalBasePower = new int[this.Power.Length];
    System.Array.Copy(this.Power, copy.OriginalBasePower, this.Power.Length);
    
    return copy;
}
```

### 3. Card.cs - `Start()` method
**Change**: Use `OriginalBasePower` when card was buffed in hand

```csharp
private void Start()
{
    // CardData is already a runtime copy from the Deck, no need to instantiate again
    
    // Store original power (use OriginalBasePower if card was buffed in hand)
    if (CardData.IsBuffedInHand && CardData.OriginalBasePower != null)
    {
        OriginalPower = CardData.OriginalBasePower;
    }
    else
    {
        OriginalPower = CardData.Power;
    }
    
    // Check if card was buffed in hand and show green text if so
    if (CardData.IsBuffedInHand)
    {
        UpdatePowerText(Power.INCREASED);
    }
    else
    {
        UpdatePowerText(Power.NORMAL);
    }
    
    // ... rest of Start() ...
}
```

### 4. EnemyTurnState.cs - `UpdateLogic()` method
**Change**: Moved `AIController.Instance.RemoveCardFromHand(cardsToPlay[i])` before `slot.PlaceCard(newBoardCard)`

**Before**:
```csharp
public void UpdateLogic()
{
    // ... existing code ...

    for (int i = 0; i < cardsToPlay.Count; i++)
    {
        CardData cardData = cardsToPlay[i];
        Slot slot = GetAvailableSlotForCard(cardData);
        
        // Create the board card instance
        GameObject newBoardCardObj = Instantiate(boardCardPrefab, ...);
        Card newBoardCard = newBoardCardObj.GetComponent<Card>();
        
        // ... setup card ...
        
        slot.PlaceCard(newBoardCard);  // Effects execute here!
        
        // REMOVE CARD FROM HAND AFTER PLACING ON BOARD
        AIController.Instance.RemoveCardFromHand(cardsToPlay[i]);
    }

    // ... existing code ...
}
```

**After**:
```csharp
public void UpdateLogic()
{
    // ... existing code ...

    for (int i = 0; i < cardsToPlay.Count; i++)
    {
        CardData cardData = cardsToPlay[i];
        Slot slot = GetAvailableSlotForCard(cardData);
        
        // Create the board card instance
        GameObject newBoardCardObj = Instantiate(boardCardPrefab, ...);
        Card newBoardCard = newBoardCardObj.GetComponent<Card>();
        
        // ... setup card ...
        
        // IMPORTANT: REMOVE CARD FROM HAND BEFORE PLACING ON BOARD
        // This prevents the card's own effects from targeting itself
        AIController.Instance.RemoveCardFromHand(cardsToPlay[i]);
        
        slot.PlaceCard(newBoardCard);  // Effects execute now, card already removed from hand
    }

    // ... existing code ...
}
```

## How It Works Now

### Player Sunflower Flow:
1. Player drags Sunflower to board
2. `PlayCard()` removes Sunflower from HandZone **immediately**
3. Sunflower Card is created and placed on board
4. Sunflower effect executes, buffing remaining cards in hand (not itself)
5. Buffed cards show green text
6. When buffed cards are played, they display correct green power values

### AI Sunflower Flow:
1. AI plays Sunflower
2. Sunflower effect buffs AI's hand (CardData list)
3. Each buffed CardData has:
   - `Power[]` - the buffed values (e.g., [6,6,6,6] instead of [5,5,5,5])
   - `OriginalBasePower[]` - the original values (e.g., [5,5,5,5])
   - `IsBuffedInHand = true`
4. When buffed card is played:
   - `Card.Start()` checks `IsBuffedInHand` and uses `OriginalBasePower`
   - Power is displayed with green text
   - Element modifiers (+1/-1) work correctly from the buffed baseline

## Testing Checklist

- [x] Code compiles successfully
- [ ] Player Sunflower no longer buffs itself
- [ ] Player Sunflower correctly buffs other cards in hand
- [ ] Buffed player cards show green text in hand
- [ ] Buffed player cards show green text when played
- [ ] AI Sunflower buffs AI hand correctly
- [ ] Buffed AI cards display correct power values on board
- [ ] Buffed AI cards show green text when played
- [ ] Element modifiers (±1) work correctly with buffed cards

## Technical Notes

### Why NonSerialized?
The `OriginalBasePower` field uses `[System.NonSerialized]` instead of `[field: SerializeField]` because:
1. It's only needed at runtime
2. It should never be saved to the ScriptableObject asset
3. It's recalculated for each runtime copy via `CreateRuntimeCopy()`

### Power Tracking Flow
For a card that starts at 5/5/5/5 and gets buffed to 6/6/6/6:

**In Hand (After Sunflower)**:
- `CardData.Power` = [6,6,6,6]
- `CardData.OriginalBasePower` = [5,5,5/5,5]
- `CardData.IsBuffedInHand` = true

**When Played**:
- `Card.OriginalPower` = [5,5,5,5] (from `OriginalBasePower`)
- `CardData.Power` = [6,6,6,6] (current buffed power)
- Display shows 6/6/6/6 in green text

**After Element Modifier (+1)**:
- `CardData.Power` = [7,7,7,7]
- `Card.OriginalPower` = [5,5,5,5] (unchanged - still the true original)
- Can calculate difference: 7 - 5 = +2 (buff +1, element +1)

### Future Enhancements
If more complex buff tracking is needed:
- Add `TotalBuffAmount` field to track cumulative buffs
- Add `BuffSources` list to track what buffed the card
- Add buff duration/expiry system
- Add buff visual indicators (icons, particles, etc.)
