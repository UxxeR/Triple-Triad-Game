using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GameController : MonoBehaviour
{
    public static GameController Instance { get; private set; }
    [field: SerializeField] public Board Board { get; set; }
    [field: SerializeField] public List<Card> GameCards { get; set; } = new List<Card>();
    [field: SerializeField] public List<DeckCardPosition> CardPositions { get; set; } = new List<DeckCardPosition>();
    
    [Header("Card Prefab")]
    [Tooltip("Prefab used to instantiate cards on the board")]
    [SerializeField] private GameObject cardPrefab;
    
    public Action<int, int> OnSlotUpdated { get; set; }
    public Action<LayerMask> OnRaycastUpdated { get; set; }

    /// <summary>
    /// Gets the card prefab for spawning new cards.
    /// </summary>
    public GameObject CardPrefab => cardPrefab;

    /// <summary>
    /// First method that will be called when a script is enabled. Only called once.
    /// </summary>
    private void Awake()
    {
        Instance = this;
    }

    /// <summary>
    /// Start is called on the frame when a script is enabled just before any of the Update methods are called the first time. Only called once.
    /// </summary>
    private void Start()
    {
        UpdateScore();
        Board.Slots.Shuffle();
        GameCards.Shuffle();

        if (DataController.Instance.SettingData.RandomRule)
        {
            GameCards.ForEach(card => card.CardData = CardDatabase.Instance.GetRandomElement());
        }
        else
        {
            List<Card> blueCards = GameCards.Where(card => card.Team == Team.BLUE).ToList();

            for (int i = 0; i < blueCards.Count; i++)
            {
                blueCards[i].CardData = CardDatabase.Instance.FindElementById(Player.Instance.CurrentDeck.CardIds[i]);
            }

            // Note: Red/AI cards are now managed by AIController, not initialized here
            // Only initialize RED cards from GameCards if AIController is not being used
            if (AIController.Instance == null)
            {
                GameCards.Except(blueCards).ToList().ForEach(card => card.CardData = CardDatabase.Instance.GetRandomElement());
            }
        }

        TurnController.Instance.ChangeState(new StartMatchState());
    }

    /// <summary>
    /// Update the score when a slot is updated.
    /// </summary>
    public void UpdateScore()
    {
        if (OnSlotUpdated != null)
        {
            int blueScore = CountTeamCards(Team.BLUE);
            int redScore = CountTeamCards(Team.RED);
            OnSlotUpdated(blueScore, redScore);
        }
    }

    /// <summary>
    /// Counts all cards belonging to a team, including cards on the board.
    /// </summary>
    /// <param name="team">The team to count cards for.</param>
    /// <returns>The number of cards belonging to the team.</returns>
    private int CountTeamCards(Team team)
    {
        int count = 0;
        
        // Count from GameCards list (legacy system)
        count += GameCards.Count(card => card.Team == team);
        
        // Also count any cards on slots that aren't in GameCards (AI-spawned cards)
        foreach (Slot slot in Board.Slots)
        {
            if (slot.Occupied)
            {
                Card card = slot.GetComponentInChildren<Card>();
                if (card != null && card.Team == team && !GameCards.Contains(card))
                {
                    count++;
                }
            }
        }
        
        return count;
    }

    /// <summary>
    /// Gets all cards currently on the board (from all sources).
    /// </summary>
    /// <returns>List of all cards on the board.</returns>
    public List<Card> GetAllCardsOnBoard()
    {
        List<Card> allCards = new List<Card>();
        
        foreach (Slot slot in Board.Slots)
        {
            if (slot.Occupied)
            {
                Card card = slot.GetComponentInChildren<Card>();
                if (card != null)
                {
                    allCards.Add(card);
                }
            }
        }
        
        return allCards;
    }

    /// <summary>
    /// Update the raycast physics when it is updated.
    /// </summary>
    /// <param name="layer">The layer which we will interact.</param>
    public void UpdateRaycastPhysics(LayerMask layer)
    {
        if (OnRaycastUpdated != null)
        {
            OnRaycastUpdated(layer);
        }
    }
}
