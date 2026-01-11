# Effect Indicator Setup Guide

## Overview
Cards with On-Play Effects now display a visual indicator (e.g., "+1") in the center of the card to show they have special abilities.

---

## Unity Setup Instructions

### Step 1: Add Effect Indicator to Card Prefab

1. **Open your Card Prefab** in the Unity Editor
   - Navigate to your Card prefab (likely in `Assets/Prefabs/`)
   - Double-click to enter Prefab edit mode

2. **Create the Effect Indicator Text**
   - Right-click on the Card root object ? **UI** ? **Text - TextMeshPro**
   - Name it: `"EffectIndicatorText"`

3. **Configure the TextMeshPro Component**
   - **Text**: Leave empty (will be set by code)
   - **Font Size**: `24-32` (adjust to taste)
   - **Alignment**: Center both horizontally and vertically
   - **Color**: Gold `#FFD700` (will be set by code, but good default)
   - **Font Style**: Bold recommended

4. **Position the Text**
   - **RectTransform**:
     - Anchor: Center/Middle
     - Position: `(0, 0, 0)` - dead center of the card
     - Width/Height: `50-80` (enough to show "+1", "+2", etc.)
   - Adjust Z position if needed to appear above card sprite

5. **Configure Rendering**
   - **Sorting Layer**: Same as card elements
   - **Order in Layer**: Higher than card sprite, lower than power sides
   - **Canvas Renderer**: Auto-generated

6. **Link to Script**
   - Select the Card prefab root object
   - Find the **Card (Script)** component
   - Drag the `EffectIndicatorText` object into the **Effect Indicator Text** field

7. **Save the Prefab** (Ctrl+S)

---

### Step 2: Add to EditorCard Prefab

Repeat the same process for the **EditorCard** prefab (used in deck editor):

1. Open EditorCard prefab
2. Add TextMeshPro child named `"EffectIndicatorText"`
3. Configure same as above (UI-based, so use RectTransform anchoring)
4. Link to EditorCard script's **Effect Indicator Text** field
5. Save prefab

---

### Step 3: Add to CollectionCard Prefab

Repeat for the **CollectionCard** prefab (used in collection view):

1. Open CollectionCard prefab
2. Add TextMeshPro child named `"EffectIndicatorText"`
3. Configure same as above
4. Link to CollectionCard script's **Effect Indicator Text** field
5. Save prefab

---

## How It Works

### Automatic Display
- **Script automatically detects** if a CardData has effects
- **Shows "+N"** where N = number of effects
- **Gold color** `(1f, 0.84f, 0f)` by default
- **Hidden** when card has no effects

### What Gets Displayed
```
No effects:          [Hidden]
1 effect:            +1
2 effects:           +2
3 effects:           +3
```

### Code Behavior
The `UpdateEffectIndicator()` method:
- Counts non-null effects in `CardData.OnPlayEffects`
- Shows/hides the text GameObject
- Updates text content with effect count
- Sets gold color for visibility

---

## Customization Options

### Change the Indicator Text Format

In `Card.cs`, `EditorCard.cs`, or `CollectionCard.cs`, modify the `UpdateEffectIndicator()` method:

```csharp
// Current: Shows "+1", "+2", etc.
effectIndicatorText.text = $"+{effectCount}";

// Alternative: Show star icon (requires TextMeshPro icon font)
effectIndicatorText.text = $"<sprite name=\"star\"> {effectCount}";

// Alternative: Just show a marker
effectIndicatorText.text = "!";

// Alternative: Show effect name abbreviation
effectIndicatorText.text = "EFF";
```

### Change the Color

```csharp
// Current: Gold
effectIndicatorText.color = new Color(1f, 0.84f, 0f);

// Alternative: Green
effectIndicatorText.color = new Color(0f, 1f, 0f);

// Alternative: Purple (rare/epic feel)
effectIndicatorText.color = new Color(0.7f, 0f, 1f);

// Alternative: Use hex color
effectIndicatorText.color = GenericAttribute.HexToColor("#FF69B4");
```

### Position Differently

You can adjust the position in the Unity Inspector or via code:

```csharp
// Add to UpdateEffectIndicator() if you want dynamic positioning
effectIndicatorText.transform.localPosition = new Vector3(0, 0.2f, 0); // Slightly up
```

---

## Visual Design Tips

### For Best Results
1. **Font**: Use a bold font for readability
2. **Outline**: Add TextMeshPro outline for contrast against card art
3. **Shadow**: Add drop shadow for depth
4. **Size**: Large enough to read, small enough not to obscure card art
5. **Glow**: Consider adding TextMeshPro Glow effect for "magical" feel

### TextMeshPro Effects (Optional)
In the TextMeshPro component:
- **Outline**: Width: 0.2, Color: Black (for contrast)
- **Shadow**: Offset: (2, -2), Color: Black 50% alpha
- **Glow**: Outer glow with gold color for premium feel

---

## Troubleshooting

**Q: Indicator doesn't show up?**
- Check that `effectIndicatorText` field is assigned in Inspector
- Verify the TextMeshPro GameObject is active
- Check sorting order - might be behind other sprites
- Ensure CardData has effects assigned

**Q: Text is cut off?**
- Increase RectTransform Width/Height
- Check text alignment (should be center)
- Verify font size isn't too large

**Q: Indicator shows on cards without effects?**
- Shouldn't happen - check CardData's OnPlayEffects list is actually empty
- Verify no null entries in the list (code counts non-null effects)

**Q: Can I use an icon instead of text?**
- Yes! Use a SpriteRenderer instead of TextMeshPro
- Modify code to use `effectIndicatorSprite.sprite = myIcon;`
- Toggle sprite active/inactive instead of text

---

## Example Visual Hierarchy

```
Card (GameObject)
??? Background (SpriteRenderer)
??? CardSprite (SpriteRenderer)
??? ElementSprite (SpriteRenderer)
??? FrameSprite (SpriteRenderer)
??? EffectIndicatorText (TextMeshPro) ? NEW!
?   ??? (Centered, gold "+1" text)
??? Side_Up (GameObject)
??? Side_Right (GameObject)
??? Side_Down (GameObject)
??? Side_Left (GameObject)
```

---

## Advanced: Multiple Effect Types

If you want different indicators for different effect types:

```csharp
private void UpdateEffectIndicator()
{
    if (effectIndicatorText == null) return;

    if (CardData.OnPlayEffects != null && CardData.OnPlayEffects.Count > 0)
    {
        int effectCount = CardData.OnPlayEffects.Count(effect => effect != null);
        
        if (effectCount > 0)
        {
            effectIndicatorText.gameObject.SetActive(true);
            
            // Customize by effect type
            if (CardData.OnPlayEffects.Any(e => e is ElementBuffEffect))
            {
                effectIndicatorText.text = "?"; // Buff indicator
                effectIndicatorText.color = Color.green;
            }
            else if (CardData.OnPlayEffects.Any(e => e is ShieldEffect))
            {
                effectIndicatorText.text = "??"; // Shield icon
                effectIndicatorText.color = Color.cyan;
            }
            else
            {
                effectIndicatorText.text = $"+{effectCount}";
                effectIndicatorText.color = new Color(1f, 0.84f, 0f);
            }
        }
        else
        {
            effectIndicatorText.gameObject.SetActive(false);
        }
    }
    else
    {
        effectIndicatorText.gameObject.SetActive(false);
    }
}
```

---

## Files Modified

- `Card.cs` - Added effectIndicatorText field and UpdateEffectIndicator() method
- `EditorCard.cs` - Added effect indicator support for deck editor
- `CollectionCard.cs` - Added effect indicator support for collection view

---

**Visual polish complete! ???**
