# Card Effects Implementation

## Overview
Implemented three new card effects: Sunflower, Gardener, and Squirrel, with full support for both player and AI teams, including proper visual feedback.

## New Effects

### 1. SunflowerEffect
**Location**: `Assets\Scripts\Core\Business logic\Card\Effects\SunflowerEffect.cs`

**Behavior**: When played, boosts all cards in your hand by +1 power on all sides.

**Features**:
- Works for both player's HandZone and AI's hand (CardData list)
- Buffed cards show **green text** to indicate they've been powered up
- Green text persists when cards are played from hand to board
- Configurable buff amount via inspector

**Implementation Details**:
- Player cards: Iterates through `HandZone.Instance.Cards` and buffs each `DraggableCard`
- AI cards: Iterates through `AIController.Instance.Hand` and buffs each `CardData`
- Sets `CardData.IsBuffedInHand = true` flag to track buffed state
- Calls `RefreshPowerDisplayBuffed()` on player cards for immediate visual feedback

### 2. GardenerEffect
**Location**: `Assets\Scripts\Core\Business logic\Card\Effects\GardenerEffect.cs`

**Behavior**: After attacking, summons a 1/1/1/1 Seedling in a random adjacent empty slot.

**Features**:
- Executes **after** the card attacks (using new post-attack system)
- Finds adjacent empty slots using positional checking
- Creates a new card instance with proper team and layer assignment
- Can use a configured Seedling CardData or create a basic Earth-element 1/1/1/1 card
- Works for both teams

**Implementation Details**:
- Sets `HasPostAttackEffect = true` to trigger after attack
- Uses `GetAdjacentEmptySlots()` to find valid placement locations
- Creates card using `GameController.Instance.CardPrefab`
- Sets appropriate layer (`PlayerCard` or `EnemyCard`) based on team
- Calls `PlaceCard()` on the target slot to trigger full placement logic

### 3. SquirrelEffect
**Location**: `Assets\Scripts\Core\Business logic\Card\Effects\SquirrelEffect.cs`

**Behavior**: When played, adds 3 Treants (card6) to your deck.

**Features**:
- Adds cards directly to the deck's remaining cards
- Shuffles deck after adding cards
- Works for both player and AI decks
- Configurable Treant card ID and count via inspector

**Implementation Details**:
- Uses `DeckComponent.PlayerDeck` or `DeckComponent.AIDeck` based on team
- Looks up Treant by ID from `CardDatabase`
- Creates instances of CardData for each Treant added
- Automatically shuffles deck to mix in new cards

## Framework Enhancements

### Post-Attack Effect System
**Files Modified**:
- `CardEffect.cs` - Added `HasPostAttackEffect` property and `ExecuteAfterAttack()` method
- `ICardEffect.cs` - Updated interface to include post-attack members
- `Slot.cs` - Modified `PlaceCard()` to execute post-attack effects after `card.Attack()`

**Purpose**: Allows effects like Gardener to summon creatures after the card has attacked, ensuring proper timing and board state.

### Buffed Card Visual Feedback
**Files Modified**:
- `CardData.cs` - Added `IsBuffedInHand` flag to track buffed state
- `Card.cs` - Modified `Start()` to check `IsBuffedInHand` and display green text
- `DraggableCard.cs` - Added `RefreshPowerDisplayBuffed()` method for green text

**Purpose**: Provides visual feedback that cards have been buffed in hand, persisting when played to board.

### HandZone Singleton
**Files Modified**:
- `HandZone.cs` - Added `Instance` singleton pattern and `Cards` read-only property

**Purpose**: Allows effects to easily access and manipulate player's hand cards.

## Usage

### Creating Effect Assets
1. Right-click in Project window
2. Navigate to `Create > Card > Effects`
3. Choose `Sunflower`, `Gardener`, or `Squirrel`
4. Configure properties in Inspector:
   - **Sunflower**: `buffAmount` (default: 1)
   - **Gardener**: `seedlingCardData` (optional, creates basic 1/1/1/1 if null)
   - **Squirrel**: `treantCardId` (default: "card6"), `treantCount` (default: 3)

### Assigning to Cards
1. Select a CardData asset
2. In the Inspector, find the `OnPlayEffects` list
3. Add a new element and assign your effect asset

### Testing
- **Sunflower**: Play the card with other cards in hand. They should show green numbers.
- **Gardener**: Play in a position with adjacent empty slots. A seedling should appear after attack.
- **Squirrel**: Check the deck component after playing. It should have 3 more cards.

## Technical Notes

### AI Compatibility
All effects work correctly for AI opponents:
- Sunflower buffs AI's CardData hand, showing green text when played
- Gardener summons seedlings for AI team with correct layer
- Squirrel adds Treants to AI's deck

### Power Clamping
All power modifications are clamped between 1 and 10 to maintain game balance.

### Effect Simulation
Each effect includes a `Simulate()` method for AI decision-making:
- **Sunflower**: Worth (handSize × buffAmount) points
- **Gardener**: Worth 3 points if adjacent slots available
- **Squirrel**: Worth (treantCount) points

### Layer Management
Cards created by effects (Gardener) automatically receive correct layers:
- Player cards: `LayerMask.NameToLayer("PlayerCard")`
- AI cards: `LayerMask.NameToLayer("EnemyCard")`

This ensures proper raycast detection and visual ordering.
