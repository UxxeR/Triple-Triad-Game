using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TurnManager : MonoBehaviour
{

    public bool playerTurn = true;
    public int playerMoves = 1;
    public int opponentMoves = 1;

    GameObject turnText;

    public static TurnManager Instance;

    public void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }


    public void Start()
    {
        turnText = GameObject.Find("TurnText");
    }

    public int TakeMove()
    {
        if (playerTurn)
        {
            playerMoves--;
            if (playerMoves <= 0)
            {
                ChangeTurn();
            }
            return playerMoves;
        }
        else
        {
            opponentMoves--;
            if (playerMoves <= 0)
            {
                ChangeTurn();
            }
            return opponentMoves;
        }
    }

    private void ChangeTurn()
    {
        playerTurn = !playerTurn;
        if (playerTurn)
        {
            playerMoves = 1;
        }
        else
        {
            opponentMoves = 1;
        }
        turnText.GetComponent<TMPro.TextMeshProUGUI>().text = playerTurn ? "Their turn" : "Your turn";
    }
}
