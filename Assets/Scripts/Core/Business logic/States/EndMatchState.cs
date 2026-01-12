using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

public class EndMatchState : BaseState
{
    private GameController gameController;
    private float timeToShow = 0f;
    private bool draw = false;

    /// <summary>
    /// Called when a state start.
    /// </summary>
    public override void Enter()
    {
        gameController = GameController.Instance;
        timeToShow = 0f;
        draw = false;
        gameController.UpdateRaycastPhysics(1 << LayerMask.NameToLayer("Nothing"));
        turnController.TurnIndicator.color = new CustomColorAttribute("#00000000").HexadecimalToRGBColor();

        // Count blue cards from both GameCards and any placed cards on the board
        int blueScore = GetBlueScore();
        int totalCards = GetTotalCardsInPlay();

        if (blueScore > totalCards / 2)
        {
            turnController.UpdateTurnWindow(GenericAttribute.GetAttribute<CustomColorAttribute>(Team.BLUE).HexadecimalToRGBColor(), LocalizationSettings.StringDatabase.GetLocalizedString("Game", "BlueWin"));
            string idCardUnlocked = UnlockEnemyCard();

            if (idCardUnlocked != string.Empty)
            {
                Player.Instance.UnlockedIdCards.Add(idCardUnlocked);
                DataController.Instance.SavePlayerData();
            }
        }
        else if (blueScore < totalCards / 2)
        {
            turnController.UpdateTurnWindow(GenericAttribute.GetAttribute<CustomColorAttribute>(Team.RED).HexadecimalToRGBColor(), LocalizationSettings.StringDatabase.GetLocalizedString("Game", "RedWin"));
        }
        else
        {
            draw = true;
            turnController.UpdateTurnWindow(new CustomColorAttribute("#131313").HexadecimalToRGBColor(), LocalizationSettings.StringDatabase.GetLocalizedString("Game", "Draw"));
        }
    }

    /// <summary>
    /// Gets the count of blue team cards on the board.
    /// </summary>
    private int GetBlueScore()
    {
        int score = gameController.GameCards.Count(card => card.Team == Team.BLUE);
        
        // Also count any cards placed on slots that might not be in GameCards (AI cards)
        foreach (Slot slot in gameController.Board.Slots)
        {
            if (slot.Occupied)
            {
                Card card = slot.GetComponentInChildren<Card>();
                if (card != null && card.Team == Team.BLUE && !gameController.GameCards.Contains(card))
                {
                    score++;
                }
            }
        }
        
        return score;
    }

    /// <summary>
    /// Gets the total count of cards in play.
    /// </summary>
    private int GetTotalCardsInPlay()
    {
        int total = gameController.GameCards.Count;
        
        // Count any additional cards on board not in GameCards (AI cards)
        foreach (Slot slot in gameController.Board.Slots)
        {
            if (slot.Occupied)
            {
                Card card = slot.GetComponentInChildren<Card>();
                if (card != null && !gameController.GameCards.Contains(card))
                {
                    total++;
                }
            }
        }
        
        return total;
    }

    /// <summary>
    /// Called when a state finish.
    /// </summary>
    public override void Exit()
    {
        // Clean up cards placed on slots
        foreach (Slot slot in gameController.Board.Slots)
        {
            if (slot.Occupied)
            {
                Card card = slot.GetComponentInChildren<Card>();
                if (card != null)
                {
                    // If it's from the old GameCards system, reset it
                    if (gameController.GameCards.Contains(card))
                    {
                        Transform cardPosition = gameController.CardPositions.Where(position =>
                                                                                    position.Team == card.Team
                                                                                    && position.transform.childCount == 0)
                                                                              .FirstOrDefault()?.transform;
                        if (cardPosition != null)
                        {
                            card.CardData.Power = card.OriginalPower;
                            card.UpdatePowerText(Power.NORMAL);
                            card.Placed = false;
                            card.startPosition = cardPosition.transform.position;
                            card.transform.SetParent(cardPosition);
                            card.transform.position = card.startPosition;
                        }
                    }
                    else
                    {
                        // Card was created by AI from hand system, destroy it
                        Object.Destroy(card.gameObject);
                    }
                }
            }
            slot.Occupied = false;
        }
    }

    /// <summary>
    /// Called by the state every frame.
    /// </summary>
    public override void UpdateLogic()
    {
        timeToShow += Time.deltaTime;

        if (timeToShow > 1.5f)
        {
            turnController.UpdateTurnVisibility(1f);
        }

        // Reload scene from scratch at match end after 3 seconds have passed.
        if (timeToShow > 3f)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }
    }

    /// <summary>
    /// Unlock a random card from the database that the player have not obtained.
    /// </summary>
    /// <returns>The id of the card unlocked.</returns>
    public string UnlockRandomCard()
    {
        string cardId = string.Empty;
        List<CardData> cards = CardDatabase.Instance.GetAllElement()
            .Where(c => !Player.Instance.UnlockedIdCards.Contains(c.Id)).ToList();

        if (cards.Count != 0)
        {
            cardId = cards[new System.Random().Next(cards.Count)].Id;
        }

        return cardId;
    }

    /// <summary>
    /// Unlock a random card from the enemy deck/hand that the player have not obtained.
    /// </summary>
    /// <returns>The id of the card unlocked.</returns>
    public string UnlockEnemyCard()
    {
        string cardId = string.Empty;
        List<CardData> eligibleCards = new List<CardData>();

        // Get cards from AI's hand and cards placed on board
        if (AIController.Instance != null)
        {
            eligibleCards.AddRange(AIController.Instance.Hand);
        }
        
        // Also check for any RED team cards currently on the board
        foreach (Slot slot in gameController.Board.Slots)
        {
            if (slot.Occupied)
            {
                Card card = slot.GetComponentInChildren<Card>();
                if (card != null && card.Team == Team.RED && card.CardData != null)
                {
                    if (!eligibleCards.Any(c => c.Id == card.CardData.Id))
                    {
                        eligibleCards.Add(card.CardData);
                    }
                }
            }
        }
        
        // Fallback to old system if no AI cards found
        if (eligibleCards.Count == 0)
        {
            eligibleCards = gameController.GameCards
                .Where(card => card.Team == Team.RED)
                .Select(c => c.CardData)
                .ToList();
        }

        // Filter to only cards player doesn't have
        eligibleCards = eligibleCards.Where(c => c != null && !Player.Instance.UnlockedIdCards.Contains(c.Id)).ToList();

        if (eligibleCards.Count != 0)
        {
            cardId = eligibleCards[new System.Random().Next(eligibleCards.Count)].Id;
        }

        return cardId;
    }
}
