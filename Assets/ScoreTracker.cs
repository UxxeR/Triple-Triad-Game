using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;

public class ScoreTracker : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text redScore;
    [SerializeField] private TMP_Text blueScore;
    [SerializeField] private TMP_Text whoWins;

    [Header("VP")]
    [SerializeField] private int blueEarnedVP;
    [SerializeField] private int redEarnedVP;

    private GameController gameController;
    private bool matchEnded;
    private Coroutine delayedRefreshRoutine;

    private void Awake()
    {
        // Allow wiring via inspector, but fall back to local TMP_Text if present.
        if (whoWins == null)
        {
            whoWins = GetComponent<TMP_Text>();
        }

        if (whoWins != null)
        {
            whoWins.enabled = false;
        }
    }

    private void OnEnable()
    {
        gameController = GameController.Instance;

        if (gameController != null)
        {
            gameController.OnSlotUpdated += OnBoardChanged;
        }

        RefreshScores();
    }

    private void OnDisable()
    {
        if (delayedRefreshRoutine != null)
        {
            StopCoroutine(delayedRefreshRoutine);
            delayedRefreshRoutine = null;
        }

        if (gameController != null)
        {
            gameController.OnSlotUpdated -= OnBoardChanged;
        }
    }

    private void OnBoardChanged(int _blueCardCount, int _redCardCount)
    {
        // We ignore the legacy card-count values here; we compute using card score values.
        // Some effects (e.g., Gardener spawning a Sapling) may place an additional card
        // after the first score update in the same call stack.
        RefreshScores();

        // Also refresh once on the next frame to capture any cards spawned/placed slightly later.
        if (delayedRefreshRoutine != null)
        {
            StopCoroutine(delayedRefreshRoutine);
        }
        delayedRefreshRoutine = StartCoroutine(RefreshScoresNextFrame());
    }

    private IEnumerator RefreshScoresNextFrame()
    {
        yield return null;
        delayedRefreshRoutine = null;
        RefreshScores();
    }

    /// <summary>
    /// Increase/decrease EarnedVP for a team.
    /// </summary>
    public void AddEarnedVP(Team team, int delta)
    {
        if (team == Team.BLUE)
        {
            blueEarnedVP += delta;
        }
        else
        {
            redEarnedVP += delta;
        }

        RefreshScores();
    }

    public int GetEarnedVP(Team team) => team == Team.BLUE ? blueEarnedVP : redEarnedVP;

    private void RefreshScores()
    {
        if (matchEnded)
        {
            return;
        }

        int blue = GetBoardScoreValue(Team.BLUE) + blueEarnedVP;
        int red = GetBoardScoreValue(Team.RED) + redEarnedVP;

        if (blueScore != null)
        {
            blueScore.text = blue.ToString();
        }

        if (redScore != null)
        {
            redScore.text = red.ToString();
        }

        // If the board is full, treat it as game end.
        if (gameController != null && gameController.Board != null && gameController.Board.Slots != null)
        {
            bool boardFull = gameController.Board.Slots.All(s => s != null && s.Occupied);
            if (boardFull)
            {
                EndMatch(blue, red);
            }
        }
    }

    private int GetBoardScoreValue(Team team)
    {
        if (gameController == null || gameController.Board == null || gameController.Board.Slots == null)
        {
            return 0;
        }

        int total = 0;

        foreach (var slot in gameController.Board.Slots)
        {
            if (slot == null || !slot.Occupied)
            {
                continue;
            }

            var card = slot.GetComponentInChildren<Card>();
            if (card == null || card.CardData == null)
            {
                continue;
            }

            if (card.Team != team)
            {
                continue;
            }

            total += GetCardScoreValue(card);
        }

        return total;
    }

    private static int GetCardScoreValue(Card card)
    {
        return card.Score;
    }

    private void EndMatch(int blueFinalScore, int redFinalScore)
    {
        matchEnded = true;

        if (whoWins == null)
        {
            return;
        }

        if (blueFinalScore > redFinalScore)
        {
            whoWins.text = "Blue Wins";
        }
        else if (redFinalScore > blueFinalScore)
        {
            whoWins.text = "Red Wins";
        }
        else
        {
            whoWins.text = "Draw";
        }

        whoWins.enabled = true;
    }
}
