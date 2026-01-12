# Gardener Effect Adjacent Slot Detection Fix

## Problem
The Gardener Effect was unable to correctly detect adjacent empty slots for summoning seedlings. The issue was that the method used a single uniform spacing value of 2.5 units for all directions (up, down, left, right), but the actual board has different spacing:
- **Vertical spacing**: ~1.8 units
- **Horizontal spacing**: 2.5 units

This mismatch caused the distance calculations to fail when checking for adjacent slots, particularly in vertical directions.

## Solution
Updated the `GetAdjacentEmptySlots` method to use the correct spacing values for each direction.

## Changes Made

### File: `Assets\Scripts\Core\Business logic\Card\Effects\GardenerEffect.cs`

**Before:**
```csharp
// Typical slot spacing - adjust if needed
float slotSpacing = 2.5f;

// Check in 4 cardinal directions
Vector3[] directions = new Vector3[]
{
    new Vector3(0, slotSpacing, 0),   // Up
    new Vector3(slotSpacing, 0, 0),   // Right
    new Vector3(0, -slotSpacing, 0),  // Down
    new Vector3(-slotSpacing, 0, 0)   // Left
};
```

**After:**
```csharp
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
```

## How It Works Now

1. **Correct Vertical Detection**: The method now checks for adjacent slots at ±1.8 units in the Y direction (up/down)
2. **Correct Horizontal Detection**: The method checks for adjacent slots at ±2.5 units in the X direction (left/right)
3. **Tolerance Window**: Still uses a 0.5 unit tolerance for matching, which accommodates minor floating-point variations

## Testing Checklist

- [x] Code compiles successfully
- [ ] Gardener effect now finds adjacent vertical slots correctly
- [ ] Gardener effect now finds adjacent horizontal slots correctly
- [ ] Seedlings spawn in the correct adjacent positions
- [ ] Effect works for both player and AI cards
- [ ] Debug logs show correct slot detection

## Technical Details

### Board Layout
The game board appears to use a non-square grid:
- **X-axis (horizontal)**: 2.5 unit spacing between columns
- **Y-axis (vertical)**: 1.8 unit spacing between rows

This is common in card games where cards might be wider than they are tall, requiring different spacing to maintain visual balance.

### Distance Calculation
The method still uses `Vector3.Distance()` with a 0.5 unit tolerance:
```csharp
float distance = Vector3.Distance(slotPos, expectedPos);
if (distance < 0.5f)
{
    adjacentEmpty.Add(slot);
    break;
}
```

This tolerance ensures that minor positioning variations (due to floating-point math or manual adjustments) don't break the detection.

## Future Improvements

If the board spacing changes or varies by level, consider:
1. **Dynamic Detection**: Query the actual distances from the Board component instead of hardcoding values
2. **Configuration**: Add serialized fields to the effect for spacing values
3. **Auto-Detection**: Calculate spacing by analyzing the Board.Slots positions at runtime

Example dynamic approach:
```csharp
// Find minimum distances between slots to determine spacing
float minHorizontalDist = float.MaxValue;
float minVerticalDist = float.MaxValue;

foreach (Slot s1 in GameController.Instance.Board.Slots)
{
    foreach (Slot s2 in GameController.Instance.Board.Slots)
    {
        if (s1 == s2) continue;
        
        Vector3 diff = s2.transform.position - s1.transform.position;
        
        if (Mathf.Abs(diff.y) < 0.1f && diff.x > 0)
            minHorizontalDist = Mathf.Min(minHorizontalDist, diff.x);
            
        if (Mathf.Abs(diff.x) < 0.1f && diff.y > 0)
            minVerticalDist = Mathf.Min(minVerticalDist, diff.y);
    }
}
```

However, the current hardcoded approach is fine if the board dimensions are consistent throughout the game.
