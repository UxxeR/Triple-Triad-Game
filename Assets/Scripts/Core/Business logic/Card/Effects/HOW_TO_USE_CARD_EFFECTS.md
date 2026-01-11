# Card Effects System - Usage Guide

## Overview
The card effects system allows you to add unique on-play abilities to cards in your Triple Triad game. Effects are modular, reusable, and work seamlessly with the AI system.

---

## How to Add an Effect to a Card

### Step 1: Create an Effect Asset (First Time Only)

1. **In Unity Project Window**, navigate to a folder where you want to store effects (e.g., `Assets/ScriptableObjects/CardEffects/`)

2. **Right-click** in the Project window ? **Create** ? **Card** ? **Effects** ? **Element Buff**

3. **Name the asset** something descriptive like `"FireElementBuff"` or `"ElementBuffEffect_+1"`

4. **Configure the effect** in the Inspector:
   - **Effect Name**: Display name (e.g., "Element Synergy")
   - **Effect Description Key**: Localized description for the UI (optional)
   - **Buff Amount**: How much to increase power (default: 1)
   - **Buff All Teams**: 
     - ? Checked = Buffs all cards with the same element (friend and foe)
     - ? Unchecked = Only buffs your own team's cards

### Step 2: Assign the Effect to a Card

1. **Open a CardData asset** in the Unity Inspector (found in `Assets/ScriptableObjects/Cards/`)

2. **Scroll down** to the **On Play Effects** list

3. **Expand the list** and click the **+** button to add a new effect slot

4. **Drag and drop** your effect asset (e.g., `FireElementBuff`) into the slot
   - OR click the circle icon and select your effect from the popup

5. **Save** the CardData asset (Ctrl+S)

### Step 3: Test Your Card

1. **Enter Play Mode** in Unity
2. **Play the card** with the effect assigned
3. **Watch** as all cards on the board with matching elements get buffed!

---

## Effect Behavior

### Element Buff Effect Example

**When a card with this effect is played:**
- ? Finds all cards currently on the board
- ? Filters for cards with the same element type
- ? Increases their power on all sides by `Buff Amount`
- ? Updates card visuals (green power text)
- ? AI evaluates this effect when deciding moves

**Example Scenario:**
```
Board before playing Fire card with Element Buff:
- Fire Card A: [3, 4, 2, 5]
- Fire Card B: [2, 3, 4, 1]
- Ice Card C: [5, 5, 5, 5]

Play Fire Card D (has Element Buff effect)

Board after:
- Fire Card A: [4, 5, 3, 6]  ? Buffed!
- Fire Card B: [3, 4, 5, 2]  ? Buffed!
- Ice Card C: [5, 5, 5, 5]   ? Not buffed (different element)
- Fire Card D: [normal stats] ? Doesn't buff itself
```

---

## Creating Custom Effects

### Template for a New Effect

```csharp
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "MyCustomEffect", menuName = "Card/Effects/My Custom Effect", order = 1)]
public class MyCustomEffect : CardEffect
{
    [SerializeField] private int effectPower = 1;
    
    public override void Execute(Card playedCard, Slot slot)
    {
        // Your effect logic here
        // Example: Weaken adjacent enemy cards
        
        Debug.Log($"MyCustomEffect executed for {playedCard.CardData.Id}");
    }
    
    public override int Simulate(Card playedCard, Slot slot)
    {
        // Return point value for AI to evaluate this effect
        // Positive = good for the AI, Negative = bad for the AI
        
        int simulationPoints = 0;
        
        // Your simulation logic here
        // This should mirror Execute() but only calculate value
        
        return simulationPoints;
    }
}
```

### Effect Ideas to Implement

1. **Weaken Adjacent Effect**: Reduces power of adjacent enemy cards
2. **Shield Effect**: Prevents this card from being captured once
3. **Draw Effect**: Forces opponent to play random card next turn
4. **Mirror Effect**: Copies adjacent card's highest power value
5. **Swap Effect**: Swaps positions of two random cards
6. **Revive Effect**: Returns a captured friendly card to hand
7. **Area Buff Effect**: Buffs cards in a specific area (e.g., all corners)
8. **Counter Effect**: When captured, reduces capturer's power
9. **Elemental Chain**: Buffs cards in a sequence of same element
10. **Sacrifice Effect**: Destroys a friendly card to massively buff another

---

## Tips & Best Practices

### Multiple Effects
- Cards can have **multiple effects** - just add more to the On Play Effects list
- Effects execute in **list order** (top to bottom)
- All effects trigger **before** the card attacks

### Performance
- Effects are optimized with LINQ queries
- AI simulation is lightweight (no actual card modifications)
- Effects only run when cards are played (not every frame)

### Balancing
- High-power effects should be on weaker cards
- Consider element synergy when designing decks
- Test effects against AI (both Basic and Advanced)

### Debugging
- Check the Console for effect messages (e.g., "ElementBuffEffect: Buffed 2 FIRE cards by +1")
- Use `Debug.Log()` in your custom effects
- Verify effects work in simulation by watching AI decisions

---

## Troubleshooting

**Q: Effect doesn't trigger?**
- Ensure the effect asset is assigned in CardData's On Play Effects list
- Check that the effect isn't null in the Inspector
- Verify the card is actually being played (not just dragged)

**Q: AI ignores my effect?**
- Make sure `Simulate()` returns appropriate point values
- Positive values = AI likes the move
- Negative values = AI avoids the move
- Zero values = AI ignores effect in decision-making

**Q: Effect buffs/affects wrong cards?**
- Check your LINQ `.Where()` conditions in `Execute()`
- Test with `buffAllTeams` setting toggled
- Verify element types match exactly

---

## System Architecture

```
CardData
  ?? List<CardEffect> OnPlayEffects
       ?? ElementBuffEffect (ScriptableObject)
       ?? CustomEffect (ScriptableObject)
       ?? ...

When card is played:
  Slot.PlaceCard()
    ?? foreach effect in card.OnPlayEffects
         ?? effect.Execute(card, slot)
    ?? card.Attack()
    ?? UpdateScore()

When AI evaluates move:
  Card.AttackSimulation(slot)
    ?? foreach effect in card.OnPlayEffects
         ?? simulationPoints += effect.Simulate(card, slot)
    ?? return total points
```

---

## Files Created

- `ICardEffect.cs` - Interface for all effects
- `CardEffect.cs` - Base class for effect ScriptableObjects  
- `ElementBuffEffect.cs` - Example effect implementation
- Updated `CardData.cs` - Added OnPlayEffects list
- Updated `Slot.cs` - Calls effect execution
- Updated `Card.cs` - Integrates effects into AI simulation

---

**Happy effect designing! ???**
