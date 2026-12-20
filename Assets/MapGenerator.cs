using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Generates a classic Bomberman 2D grid scaled by playerCount (11x11, 13x13, or 15x15)
/// with indestructible outer borders, even-coordinate interior pillars, 75% destructible blocks,
/// and guaranteed empty corner spawn zones.
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class MapGenerator : MonoBehaviourPunCallbacks
{
    public static MapGenerator Instance { get; private set; }

    public const string MapSeedPropertyKey = "mapSeed";
    public const string MapPlayerCountPropertyKey = "mapPlayerCount";
    public const string MapGenerationIdPropertyKey = "mapGenId";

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

    [Header("Audio")]
    [SerializeField] private AudioClip breakBlockClip;
    [SerializeField] private float breakBlockVolume = 0.7f;

    [Header("Floor")]
    [SerializeField] private GameObject floorPrefab;
    [SerializeField] private Sprite floorLeftSprite;
    [SerializeField] private Sprite floorCenterSprite;
    [SerializeField] private Sprite floorRightSprite;

    private readonly Dictionary<Vector2Int, GameObject> destructibleBlocks = new Dictionary<Vector2Int, GameObject>();
    private readonly HashSet<Vector2Int> destroyedCellSet = new HashSet<Vector2Int>();
    private readonly List<int> destroyedBlockCoords = new List<int>();
    private int currentSeed;
    private int currentGenerationId;
    private bool hasGeneratedCurrentRound;

    private void Awake()
    {
        Instance = this;

        if (GameSession.IsOfflineBotsMode)
        {
            playerCount = Mathf.Clamp(1 + GameSession.OfflineBotCount, 2, 4);
        }
        else if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
        {
            if (PhotonNetwork.CurrentRoom.CustomProperties != null &&
                PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(MapPlayerCountPropertyKey, out object countValue) &&
                countValue is int syncedCount)
            {
                playerCount = Mathf.Clamp(syncedCount, 2, 4);
            }
            else
            {
                playerCount = GetOnlineTargetPlayerCount();
            }
        }
    }

    private static int GetOnlineTargetPlayerCount()
    {
        if (PhotonNetwork.CurrentRoom == null)
        {
            return 2;
        }

        int humans = PhotonNetwork.CurrentRoom.PlayerCount;
        bool fillWithBots = GameSession.OnlineFillWithBots;
        int botTarget = GameSession.OnlineBotTargetPlayers;

        Hashtable props = PhotonNetwork.CurrentRoom.CustomProperties;
        if (props != null)
        {
            if (props.TryGetValue(GameManager.FillWithBotsPropertyKey, out object fillObj) && fillObj is bool syncedFill)
            {
                fillWithBots = syncedFill;
            }

            if (props.TryGetValue(GameManager.BotTargetPlayersPropertyKey, out object targetObj) && targetObj is int syncedTarget)
            {
                botTarget = syncedTarget;
            }
        }

        int total = fillWithBots ? Mathf.Max(humans, botTarget) : humans;
        return Mathf.Clamp(total, 2, 4);
    }

    private void Start()
    {
        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
        {
            if (PhotonNetwork.IsMasterClient)
            {
                RegenerateMapForAll();
            }
            else
            {
                TryApplyMapFromRoomProperties();
            }
        }
        else
        {
            GenerateMap();
        }
    }

    public void RegenerateMapForAll(int? overridePlayerCount = null)
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null)
        {
            return;
        }

        int nextGenerationId = GetRoomGenerationId() + 1;
        int syncedPlayerCount = overridePlayerCount.HasValue
            ? Mathf.Clamp(overridePlayerCount.Value, 2, 4)
            : GetOnlineTargetPlayerCount();
        int seed = ComputeDeterministicSeed(PhotonNetwork.CurrentRoom.Name, nextGenerationId);

        Hashtable props = new Hashtable
        {
            { MapSeedPropertyKey, seed },
            { MapPlayerCountPropertyKey, syncedPlayerCount },
            { MapGenerationIdPropertyKey, nextGenerationId }
        };
        PhotonNetwork.CurrentRoom.SetCustomProperties(props);

        photonView.RPC(nameof(RpcGenerateMap), RpcTarget.All, seed, syncedPlayerCount, nextGenerationId);
    }

    [PunRPC]
    private void RpcGenerateMap(int seed, int syncedPlayerCount, int generationId)
    {
        if (hasGeneratedCurrentRound && currentGenerationId == generationId)
        {
            return;
        }

        currentSeed = seed;
        currentGenerationId = generationId;
        playerCount = Mathf.Clamp(syncedPlayerCount, 2, 4);
        hasGeneratedCurrentRound = true;

        Random.InitState(seed);
        GenerateMap();
    }

    [PunRPC]
    private void RpcSyncMapState(int seed, int syncedPlayerCount, int generationId, int[] destroyedCoords)
    {
        if (!hasGeneratedCurrentRound || currentGenerationId != generationId)
        {
            hasGeneratedCurrentRound = false;
            RpcGenerateMap(seed, syncedPlayerCount, generationId);
        }

        if (destroyedCoords == null)
        {
            return;
        }

        for (int i = 0; i + 1 < destroyedCoords.Length; i += 2)
        {
            DestroyBlockLocal(new Vector2Int(destroyedCoords[i], destroyedCoords[i + 1]));
        }
    }

    public void DestroyBlockAtWorldPosition(Vector3 worldPosition)
    {
        Vector2Int cell = WorldToGrid(worldPosition);
        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
        {
            photonView.RPC(nameof(RpcDestroyBlock), RpcTarget.All, cell.x, cell.y);
        }
        else
        {
            DestroyBlockLocal(cell);
        }
    }

    [PunRPC]
    private void RpcDestroyBlock(int x, int y)
    {
        DestroyBlockLocal(new Vector2Int(x, y));
    }

    private void DestroyBlockLocal(Vector2Int cell)
    {
        if (destroyedCellSet.Add(cell))
        {
            destroyedBlockCoords.Add(cell.x);
            destroyedBlockCoords.Add(cell.y);
        }

        if (destructibleBlocks.TryGetValue(cell, out GameObject block))
        {
            destructibleBlocks.Remove(cell);
            if (block != null)
            {
                PlayBreakBlockSound(block.transform.position);
                block.SetActive(false);
                Destroy(block);
            }

            return;
        }

        Vector3 cellCenter = GetCellCenterPosition(cell.x, cell.y);
        Collider2D[] hits = Physics2D.OverlapBoxAll(cellCenter, Vector2.one * (cellSize * 0.4f), 0f);
        foreach (Collider2D hit in hits)
        {
            if (hit != null && hit.CompareTag(BlockTag))
            {
                PlayBreakBlockSound(hit.transform.position);
                hit.gameObject.SetActive(false);
                Destroy(hit.gameObject);
            }
        }
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        if (PhotonNetwork.IsMasterClient && hasGeneratedCurrentRound && newPlayer != null)
        {
            photonView.RPC(
                nameof(RpcSyncMapState),
                newPlayer,
                currentSeed,
                playerCount,
                currentGenerationId,
                destroyedBlockCoords.ToArray());
        }
    }

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (propertiesThatChanged == null)
        {
            return;
        }

        if (propertiesThatChanged.ContainsKey(MapGenerationIdPropertyKey) ||
            propertiesThatChanged.ContainsKey(MapSeedPropertyKey))
        {
            TryApplyMapFromRoomProperties();
        }
    }

    private void TryApplyMapFromRoomProperties()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null || PhotonNetwork.CurrentRoom.CustomProperties == null)
        {
            return;
        }

        Hashtable props = PhotonNetwork.CurrentRoom.CustomProperties;
        if (props.TryGetValue(MapSeedPropertyKey, out object seedObj) && seedObj is int seed &&
            props.TryGetValue(MapPlayerCountPropertyKey, out object countObj) && countObj is int syncedCount &&
            props.TryGetValue(MapGenerationIdPropertyKey, out object genObj) && genObj is int genId)
        {
            RpcGenerateMap(seed, syncedCount, genId);
        }
    }

    private static int GetRoomGenerationId()
    {
        if (PhotonNetwork.CurrentRoom != null &&
            PhotonNetwork.CurrentRoom.CustomProperties != null &&
            PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(MapGenerationIdPropertyKey, out object genObj) &&
            genObj is int genId)
        {
            return genId;
        }

        return 0;
    }

    private static int ComputeDeterministicSeed(string roomName, int generationId)
    {
        unchecked
        {
            int hash = (int)2166136261;
            if (!string.IsNullOrEmpty(roomName))
            {
                for (int i = 0; i < roomName.Length; i++)
                {
                    hash ^= roomName[i];
                    hash *= 16777619;
                }
            }

            hash ^= generationId;
            hash *= 16777619;
            return hash;
        }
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

                SpawnFloor(cellCenter, x, max);

                if (IsBorder(x, y, max))
                {
                    SpawnTile(indestructibleWallPrefab, cellCenter, WallTag, new Vector2Int(x, y));
                }
                else if (safeSpawnCells.Contains(new Vector2Int(x, y)))
                {
                    // Keep the 4 corners and their orthogonally adjacent interior cells completely empty.
                    continue;
                }
                else if (x % 2 == 0 && y % 2 == 0)
                {
                    SpawnTile(indestructibleWallPrefab, cellCenter, WallTag, new Vector2Int(x, y));
                }
                else if (Random.value < DestructibleBlockProbability)
                {
                    SpawnTile(destructibleBlockPrefab, cellCenter, BlockTag, new Vector2Int(x, y));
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

    private void SpawnTile(GameObject prefab, Vector3 position, string tileTag, Vector2Int cell)
    {
        GameObject instance = Instantiate(prefab, position, Quaternion.identity, transform);
        instance.tag = tileTag;
        if (tileTag == BlockTag)
        {
            destructibleBlocks[cell] = instance;
        }
    }

    private void SpawnFloor(Vector3 position, int x, int max)
    {
        if (floorPrefab == null)
        {
            return;
        }

        GameObject floor = Instantiate(floorPrefab, position, Quaternion.identity, transform);
        SpriteRenderer sr = floor.GetComponentInChildren<SpriteRenderer>();
        if (sr == null)
        {
            return;
        }

        if (x == 0 && floorLeftSprite != null)
        {
            sr.sprite = floorLeftSprite;
        }
        else if (x == max && floorRightSprite != null)
        {
            sr.sprite = floorRightSprite;
        }
        else if (floorCenterSprite != null)
        {
            sr.sprite = floorCenterSprite;
        }
    }

    private void PlayBreakBlockSound(Vector3 position)
    {
        if (breakBlockClip != null)
        {
            Vector3 soundPos = Camera.main != null ? Camera.main.transform.position : position;
            AudioSource.PlayClipAtPoint(breakBlockClip, soundPos, breakBlockVolume);
        }
    }


    private Vector2Int WorldToGrid(Vector3 worldPosition)
    {
        int x = Mathf.FloorToInt(worldPosition.x / cellSize);
        int y = Mathf.FloorToInt(worldPosition.y / cellSize);
        return new Vector2Int(x, y);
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
        destructibleBlocks.Clear();
        destroyedCellSet.Clear();
        destroyedBlockCoords.Clear();

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }

    public void FitCameraToBoard()
    {
        FitCamera(GetBoardSize());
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
