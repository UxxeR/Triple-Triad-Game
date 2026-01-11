using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(Board))] // Ensures Board script is present
public class BoardGenerator : MonoBehaviour
{
    [Header("Tile Settings")]
    public GameObject tilePrefab;
    public int width = 4;
    public int height = 4;
    public float padding = 0.05f;

    [Header("Wall Settings")]
    public GameObject upWallPrefab;
    public GameObject rightWallPrefab;
    public GameObject downWallPrefab;
    public GameObject leftWallPrefab;
    [Tooltip("The thickness (depth) of the wall in world units.")]
    public float wallThickness = 1.0f;

    [ContextMenu("Generate Board")]
    public void GenerateBoard()
    {
        gameObject.GetComponent<Collider2D>().enabled = true;

        ClearBoard();

        BoxCollider2D col = GetComponent<BoxCollider2D>();
        Board board = GetComponent<Board>();

        if (col == null || board == null)
        {
            Debug.LogError("Missing BoxCollider2D or Board component!");
            return;
        }

        // --- 1. Create Containers ---
        Transform cardSlotsContainer = new GameObject("CardSlots").transform;
        cardSlotsContainer.SetParent(transform, false);

        Transform wallsContainer = new GameObject("Walls").transform;
        wallsContainer.SetParent(transform, false);

        // --- 2. Generate Content ---
        GenerateTiles(col, cardSlotsContainer, board);
        GenerateWalls(col, wallsContainer, board);

        gameObject.GetComponent<Collider2D>().enabled = false; // Disable collider after generation
    }

    private void GenerateTiles(BoxCollider2D col, Transform container, Board board)
    {
        if (tilePrefab == null) return;

        float totalPaddingX = padding * (width - 1);
        float totalPaddingY = padding * (height - 1);

        float usableWidth = col.size.x - totalPaddingX;
        float usableHeight = col.size.y - totalPaddingY;

        float targetScaleX = usableWidth / width;
        float targetScaleY = usableHeight / height;

        Vector2 startPos = col.offset - (col.size / 2f);
        startPos.x += targetScaleX / 2f;
        startPos.y += targetScaleY / 2f;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                GameObject tileObj = Instantiate(tilePrefab, container);
                tileObj.name = $"Tile_{x}_{y}";
                tileObj.transform.localScale = new Vector3(targetScaleX, targetScaleY, 1);

                float posX = startPos.x + (x * (targetScaleX + padding));
                float posY = startPos.y + (y * (targetScaleY + padding));

                tileObj.transform.localPosition = new Vector3(posX, posY, 0);

                // Add to Board.Slots
                Slot slotComponent = tileObj.GetComponent<Slot>();
                if (slotComponent != null)
                {
                    board.Slots.Add(slotComponent);
                }
                else
                {
                    Debug.LogWarning($"Generated tile {tileObj.name} is missing a 'Slot' component!");
                }
            }
        }
    }

    private void GenerateWalls(BoxCollider2D col, Transform container, Board board)
    {
        Vector2 center = col.offset;
        Vector2 boardSize = col.size;

        float verticalOffset = (boardSize.y / 2f) + (wallThickness / 2f);
        float horizontalOffset = (boardSize.x / 2f) + (wallThickness / 2f);

        // 1. Up Wall
        SpawnWall(upWallPrefab,
            center + new Vector2(0, verticalOffset),
            new Vector2(boardSize.x, wallThickness),
            "Wall_Up", container, board);

        // 2. Down Wall
        SpawnWall(downWallPrefab,
            center + new Vector2(0, -verticalOffset),
            new Vector2(boardSize.x, wallThickness),
            "Wall_Down", container, board);

        // 3. Right Wall
        SpawnWall(rightWallPrefab,
            center + new Vector2(horizontalOffset, 0),
            new Vector2(wallThickness, boardSize.y),
            "Wall_Right", container, board);

        // 4. Left Wall
        SpawnWall(leftWallPrefab,
            center + new Vector2(-horizontalOffset, 0),
            new Vector2(wallThickness, boardSize.y),
            "Wall_Left", container, board);
    }

    private void SpawnWall(GameObject prefab, Vector2 localPos, Vector2 scale, string name, Transform parent, Board board)
    {
        if (prefab == null) return;

        GameObject wallObj = Instantiate(prefab, parent);
        wallObj.name = name;
        wallObj.transform.localPosition = localPos;
        wallObj.transform.localScale = new Vector3(scale.x, scale.y, 1);

        // Add to Board.Walls
        Card wallCard = wallObj.GetComponent<Card>();
        if (wallCard != null)
        {
            board.Walls.Add(wallCard);
        }
        else
        {
            Debug.LogWarning($"Generated wall {name} is missing a 'Card' component!");
        }
    }

    [ContextMenu("Clear Board")]
    public void ClearBoard()
    {
        // 1. Clear the Board references
        Board board = GetComponent<Board>();
        if (board != null)
        {
            board.Slots.Clear();
            board.Walls.Clear();
        }

        // 2. Destroy all children (which includes "CardSlots" and "Walls" containers)
        while (transform.childCount > 0)
        {
            DestroyImmediate(transform.GetChild(0).gameObject);
        }
    }
}