using System;
using System.Collections.Generic;
using System.Linq;

public abstract class BaseState
{
    protected TurnController turnController;
    protected Card cardSelected;
    protected Slot slotSelected;
    protected CardData cardDataSelected;

    /// <summary>
    /// Called when a class is created.
    /// Set default values of the class.
    /// Values are inherited by the other states.
    /// </summary>
    public BaseState()
    {
        turnController = TurnController.Instance;
    }

    /// <summary>
    /// Basic artificial intelligence for the enemy.
    /// Will drop a random card from the AI's hand in a random slot.
    /// </summary>
    public void BasicAI(Team team)
    {
        // Pick a random empty slot
        var emptySlots = GameController.Instance.Board.Slots.Where(slot => !slot.Occupied).ToList();
        slotSelected = emptySlots.Count > 0
            ? emptySlots[UnityEngine.Random.Range(0, emptySlots.Count)]
            : null;

        // Get a random card from the AI's hand
        if (slotSelected != null && AIController.Instance != null && !AIController.Instance.IsHandEmpty)
        {
            List<CardData> playableCards = AIController.Instance.GetPlayableCards(turnController.CurrentEnergy);
            if (playableCards.Count > 0)
            {
                cardDataSelected = playableCards[UnityEngine.Random.Range(0, playableCards.Count)];
                // Create the physical card for placement
                cardSelected = AIController.Instance.CreateCardForPlay(cardDataSelected, slotSelected.transform.position);
            }
        }
        else
        {
            // Fallback to old system if AIController is not available
            cardSelected = GameController.Instance.GameCards.Where(card => !card.Placed && card.Team == team).FirstOrDefault();
            cardDataSelected = cardSelected?.CardData;
        }
    }

    /// <summary>
    /// Advanced artificial intelligence for the enemy.
    /// Will drop the best card from the AI's hand in the best slot possible. 
    /// This is decided by a point system that will add points if the card captures enemy cards.
    /// </summary>
    public void AdvancedAI(Team team)
    {
        // Score = captureScore + (exposedFacesScore * 0.01)
        // "Exposed" means the side is not facing a wall or another card (i.e., no adjacent card).
        const float ExposedFaceWeight = 0.01f;

        List<Tuple<CardData, Slot, float>> cardRanking = new List<Tuple<CardData, Slot, float>>();

        int GetExposedFaceSum(Card card)
        {
            if (card == null) return 0;

            int sum = 0;
            // Sides: 0..3, aligned with Card.GetAdjacentCard(sideIndex)
            for (int i = 0; i < 4; i++)
            {
                // If there is no adjacent card, this face is considered "exposed".
                // (Walls also result in no adjacent card via raycast, so they're excluded from scoring as well.)
                if (card.GetAdjacentCard(i) == null)
                {
                    int val = 0;
                    if (card.CardData != null && card.CardData.Power != null && card.CardData.Power.Length > i)
                    {
                        val = card.CardData.Power[i];
                    }
                    sum += val;
                }
            }
            return sum;
        }

        // Get playable cards from AI's hand
        List<CardData> handCards = null;
        if (AIController.Instance != null && !AIController.Instance.IsHandEmpty)
        {
            handCards = AIController.Instance.GetPlayableCards(turnController.CurrentEnergy);
        }

        if (handCards != null && handCards.Count > 0)
        {
            foreach (CardData cardData in handCards)
            {
                foreach (Slot slot in GameController.Instance.Board.Slots.Where(s => !s.Occupied))
                {
                    Card tempCard = AIController.Instance.CreateCardForPlay(cardData, slot.transform.position);
                    if (tempCard != null)
                    {
                        int captureScore = tempCard.AttackSimulation(slot);
                        int exposedSum = GetExposedFaceSum(tempCard);

                        float totalScore = captureScore + (exposedSum * ExposedFaceWeight);
                        cardRanking.Add(new Tuple<CardData, Slot, float>(cardData, slot, totalScore));

                        UnityEngine.Object.Destroy(tempCard.gameObject);
                    }
                }
            }

            cardRanking = cardRanking.OrderByDescending(tuple => tuple.Item3).ToList();

            if (cardRanking.Count > 0)
            {
                cardDataSelected = cardRanking.First().Item1;
                slotSelected = cardRanking.First().Item2;
                cardSelected = AIController.Instance.CreateCardForPlay(cardDataSelected, slotSelected.transform.position);
            }
        }
        else
        {
            // Fallback to old system if AIController is not available or hand is empty
            GameController.Instance.GameCards.Where(card => !card.Placed && card.Team == team).ToList().ForEach(card =>
            {
                GameController.Instance.Board.Slots.Where(slot => !slot.Occupied).ToList().ForEach(slot =>
                {
                    int captureScore = card.AttackSimulation(slot);

                    // Use CardData.Power for exposed faces; in this fallback we don't have a temp instance we can raycast,
                    // so approximate exposed faces as the sum of all faces.
                    int exposedSum = 0;
                    if (card.CardData != null && card.CardData.Power != null)
                    {
                        exposedSum = card.CardData.Power.Sum();
                    }

                    float totalScore = captureScore + (exposedSum * ExposedFaceWeight);
                    cardRanking.Add(new Tuple<CardData, Slot, float>(card.CardData, slot, totalScore));
                });
            });

            cardRanking = cardRanking.OrderByDescending(tuple => tuple.Item3).ToList();

            if (cardRanking.Count > 0)
            {
                cardDataSelected = cardRanking.First().Item1;
                slotSelected = cardRanking.First().Item2;
                cardSelected = GameController.Instance.GameCards
                    .FirstOrDefault(card => !card.Placed && card.Team == team && card.CardData == cardDataSelected);
            }
        }
    }

    /// <summary>
    /// Called when a state start.
    /// </summary>
    public abstract void Enter();

    /// <summary>
    /// Called when a state finish.
    /// </summary>
    public abstract void Exit();

    /// <summary>
    /// Called by the state every frame.
    /// </summary>
    public abstract void UpdateLogic();
}
