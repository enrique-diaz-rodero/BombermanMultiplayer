using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

/// <summary>
/// Generates a classic Bomberman 2D grid scaled by playerCount (11x11, 13x13, or 15x15)
/// with indestructible outer borders, even-coordinate interior pillars, 75% destructible blocks,
/// and guaranteed empty corner spawn zones.
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class MapGenerator : MonoBehaviourPun
{
    private const string WallTag = "Muro";
    private const string BlockTag = "Block";
    private const float DestructibleBlockProbability = 0.75f;

    [Header("Players & Board")]
    [Range(2, 4)]
    public int playerCount = 2;

    [SerializeField] private float cellSize = 1f;
    [SerializeField] private bool fitCameraToBoard = true;

    [Header("Prefabs")]
    [SerializeField] private GameObject indestructibleWallPrefab;
    [SerializeField] private GameObject destructibleBlockPrefab;

    private void Awake()
    {
        if (PhotonNetwork.InRoom)
        {
            playerCount = Mathf.Clamp(PhotonNetwork.CurrentRoom.PlayerCount, 2, 4);
        }
    }

    private void Start()
    {
        if (PhotonNetwork.InRoom)
        {
            if (PhotonNetwork.IsMasterClient)
            {
                int seed = Random.Range(int.MinValue, int.MaxValue);
                photonView.RPC(nameof(RpcGenerateMap), RpcTarget.AllBuffered, seed, playerCount);
            }
        }
        else
        {
            GenerateMap();
        }
    }

    [PunRPC]
    private void RpcGenerateMap(int seed, int syncedPlayerCount)
    {
        playerCount = syncedPlayerCount;
        Random.InitState(seed);
        GenerateMap();
    }

    public Vector3 GetSpawnPosition(int playerIndex)
    {
        int max = GetBoardSize() - 1;
        Vector2Int[] spawnCells =
        {
            new Vector2Int(1, 1),
            new Vector2Int(max - 1, max - 1),
            new Vector2Int(1, max - 1),
            new Vector2Int(max - 1, 1)
        };

        int clampedIndex = Mathf.Abs(playerIndex) % spawnCells.Length;
        Vector2Int cell = spawnCells[clampedIndex];
        return GetCellCenterPosition(cell.x, cell.y);
    }

    /// <summary>
    /// Clears any previously generated children and builds the board based on playerCount.
    /// </summary>
    public void GenerateMap()
    {
        if (indestructibleWallPrefab == null || destructibleBlockPrefab == null)
        {
            Debug.LogError("MapGenerator: Assign both indestructibleWallPrefab and destructibleBlockPrefab in the Inspector.");
            return;
        }

        ClearExistingChildren();

        int boardSize = GetBoardSize();
        int max = boardSize - 1;
        HashSet<Vector2Int> safeSpawnCells = BuildSafeSpawnCells(max);

        for (int x = 0; x < boardSize; x++)
        {
            for (int y = 0; y < boardSize; y++)
            {
                Vector3 cellCenter = GetCellCenterPosition(x, y);

                if (IsBorder(x, y, max))
                {
                    SpawnTile(indestructibleWallPrefab, cellCenter, WallTag);
                }
                else if (safeSpawnCells.Contains(new Vector2Int(x, y)))
                {
                    // Keep the 4 corners and their orthogonally adjacent interior cells completely empty.
                    continue;
                }
                else if (x % 2 == 0 && y % 2 == 0)
                {
                    SpawnTile(indestructibleWallPrefab, cellCenter, WallTag);
                }
                else if (Random.value < DestructibleBlockProbability)
                {
                    SpawnTile(destructibleBlockPrefab, cellCenter, BlockTag);
                }
            }
        }

        if (fitCameraToBoard)
        {
            FitCamera(boardSize);
        }
    }

    private int GetBoardSize()
    {
        switch (playerCount)
        {
            case 2: return 11;
            case 3: return 13;
            case 4: return 15;
            default:
                int clamped = Mathf.Clamp(playerCount, 2, 4);
                Debug.LogWarning($"MapGenerator: playerCount ({playerCount}) must be 2, 3, or 4. Clamping to {clamped}.");
                return 7 + clamped * 2;
        }
    }

    private static HashSet<Vector2Int> BuildSafeSpawnCells(int max)
    {
        Vector2Int[] corners =
        {
            new Vector2Int(1, 1),
            new Vector2Int(1, max - 1),
            new Vector2Int(max - 1, 1),
            new Vector2Int(max - 1, max - 1)
        };

        Vector2Int[] offsets =
        {
            Vector2Int.zero,
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        HashSet<Vector2Int> safeCells = new HashSet<Vector2Int>();
        foreach (Vector2Int corner in corners)
        {
            foreach (Vector2Int offset in offsets)
            {
                Vector2Int cell = corner + offset;
                if (cell.x > 0 && cell.x < max && cell.y > 0 && cell.y < max)
                {
                    safeCells.Add(cell);
                }
            }
        }

        return safeCells;
    }

    private void SpawnTile(GameObject prefab, Vector3 position, string tileTag)
    {
        GameObject instance = Instantiate(prefab, position, Quaternion.identity, transform);
        instance.tag = tileTag;
    }

    private Vector3 GetCellCenterPosition(int x, int y)
    {
        return new Vector3((x + 0.5f) * cellSize, (y + 0.5f) * cellSize, 0f);
    }

    private static bool IsBorder(int x, int y, int max)
    {
        return x == 0 || x == max || y == 0 || y == max;
    }

    private void ClearExistingChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
    }

    private void FitCamera(int boardSize)
    {
        Camera mainCam = Camera.main;
        if (mainCam == null) return;

        float halfExtent = boardSize * cellSize * 0.5f;
        Vector3 camPos = mainCam.transform.position;
        mainCam.transform.position = new Vector3(halfExtent, halfExtent, camPos.z);
        if (mainCam.orthographic)
        {
            mainCam.orthographicSize = halfExtent + 1f;
        }
    }
}
