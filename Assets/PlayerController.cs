using System.Collections;
using Photon.Pun;
using UnityEngine;

[RequireComponent(typeof(PhotonView))]
public class PlayerController : MonoBehaviourPun, IPunInstantiateMagicCallback
{
    private const float CellCenterOffset = 0.5f;

    public float baseMoveDuration = 0.143f;
    public int currentMaxBombs = 1;
    public int currentExplosionRange = 2;

    [SerializeField] private float gridSize = 1f;
    [SerializeField] private float moveDuration = 0.143f;
    [SerializeField] private LayerMask obstacleLayer = ~0;
    [SerializeField] private string wallTag = "Muro";
    [SerializeField] private string blockTag = "Block";
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private string bombPrefabName = "BombPrefab";
    [SerializeField] private int maxBombs = 1;
    [Header("Audio")]
    [SerializeField] private AudioClip deathClip;
    [SerializeField] private float deathVolume = 0.8f;

    private int activeBombs;
    private GameObject currentIgnoredBomb;
    private bool isInverted = false;
    private Coroutine invertCoroutine;

    private Vector2Int gridPosition;
    private Vector3 targetWorldPosition;
    private PlayerSpriteAnimator spriteAnimator;
    private bool isMoving;
    private bool isDead;

    public bool IsBot { get; private set; }
    public string DisplayName { get; private set; }
    public int RoundId { get; private set; }
    public bool IsMoving => isMoving;
    public FacingDirection Facing { get; private set; } = FacingDirection.Down;
    public Vector2Int GridPosition => gridPosition;
    public int ActiveBombs => activeBombs;
    public int CurrentMaxBombs => currentMaxBombs;
    public int CurrentExplosionRange => currentExplosionRange;
    public bool IsLocalHumanControl => !IsBot && (GameSession.IsOfflineBotsMode || !PhotonNetwork.InRoom || (photonView != null && photonView.IsMine));


    public void OnPhotonInstantiate(PhotonMessageInfo info)
    {
        object[] data = info.photonView != null ? info.photonView.InstantiationData : null;
        if (data != null && data.Length > 0 && data[0] is int skinIndex)
        {
            ApplySkin(skinIndex);
        }

        bool isBot = data != null && data.Length > 1 && data[1] is bool botFlag && botFlag;
        string syncedName = data != null && data.Length > 2 && data[2] is string nameStr
            ? nameStr
            : (info.Sender != null ? info.Sender.NickName : null);

        if (data != null && data.Length > 3 && data[3] is int syncedRoundId)
        {
            RoundId = syncedRoundId;
        }

        SetAsBot(isBot, syncedName);

        if (isBot && GetComponent<BotController>() == null)
        {
            gameObject.AddComponent<BotController>();
        }

        gridPosition = WorldToGrid(transform.position);
        targetWorldPosition = GridToWorld(gridPosition);
    }

    public void SetRoundId(int roundId)
    {
        RoundId = roundId;
    }

    public void SetAsBot(bool bot, string displayName = null)
    {
        IsBot = bot;
        if (!string.IsNullOrWhiteSpace(displayName))
        {
            DisplayName = displayName.Trim();
            gameObject.name = DisplayName;
        }
    }

    public void SetDisplayName(string displayName)
    {
        if (!string.IsNullOrWhiteSpace(displayName))
        {
            DisplayName = displayName.Trim();
            gameObject.name = DisplayName;
        }
    }

    public void ApplySkin(int skinIndex)
    {
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            sr.color = Color.white;
        }

        if (spriteAnimator == null)
        {
            spriteAnimator = GetComponent<PlayerSpriteAnimator>();
        }

        if (spriteAnimator != null)
        {
            spriteAnimator.SetSkin(skinIndex);
        }
    }

    private void Awake()
    {
        spriteAnimator = GetComponent<PlayerSpriteAnimator>();
        gridPosition = WorldToGrid(transform.position);
        targetWorldPosition = GridToWorld(gridPosition);
    }

    private void Start()
    {
        moveDuration = baseMoveDuration;
        currentMaxBombs = Mathf.Max(1, maxBombs);

        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom && (photonView == null || !photonView.IsMine))
        {
            return;
        }

        gridPosition = WorldToGrid(transform.position);
        targetWorldPosition = GridToWorld(gridPosition);
        transform.position = targetWorldPosition;
        isMoving = false;

        if (spriteAnimator != null)
        {
            spriteAnimator.SetMoving(false);
        }
    }

    private void Update()
    {
        if (isDead)
        {
            return;
        }

        bool canSimulateLocally = GameSession.IsOfflineBotsMode || !PhotonNetwork.InRoom || (photonView != null && photonView.IsMine);
        if (!canSimulateLocally)
        {
            return;
        }

        if (IsLocalHumanControl)
        {
            HandleBombInput();
        }

        if (Time.timeScale == 0f)
        {
            return;
        }

        if (isMoving)
        {
            if (moveDuration <= 0f)
            {
                transform.position = targetWorldPosition;
                isMoving = false;

                if (spriteAnimator != null)
                {
                    spriteAnimator.SetMoving(false);
                }
            }
            else
            {
                float moveSpeed = gridSize / moveDuration;
                transform.position = Vector3.MoveTowards(transform.position, targetWorldPosition, moveSpeed * Time.deltaTime);

                if ((transform.position - targetWorldPosition).sqrMagnitude <= 0.000001f)
                {
                    transform.position = targetWorldPosition;
                    isMoving = false;

                    if (spriteAnimator != null)
                    {
                        spriteAnimator.SetMoving(false);
                    }
                }
                else
                {
                    return;
                }
            }
        }

        UpdateIgnoredBombState();

        if (IsBot || !IsLocalHumanControl)
        {
            return;
        }

        Vector2Int direction = GetInputDirection();
        if (direction == Vector2Int.zero)
        {
            return;
        }

        TryStepInDirection(direction);
    }

    public bool TryStepInDirection(Vector2Int direction)
    {
        if (isMoving || direction == Vector2Int.zero)
        {
            return false;
        }

        Vector2Int nextCell = gridPosition + direction;
        Vector3 nextWorldPosition = GridToWorld(nextCell);

        if (!CanMoveTo(nextWorldPosition))
        {
            return false;
        }

        gridPosition = nextCell;
        targetWorldPosition = nextWorldPosition;
        isMoving = true;

        SetFacingFromDirection(direction);

        if (spriteAnimator != null)
        {
            spriteAnimator.SetMoving(true);
        }

        return true;
    }
    private void SetFacingFromDirection(Vector2Int direction)
    {
        if (direction.x > 0)
        {
            Facing = FacingDirection.Right;
        }
        else if (direction.x < 0)
        {
            Facing = FacingDirection.Left;
        }
        else if (direction.y > 0)
        {
            Facing = FacingDirection.Up;
        }
        else if (direction.y < 0)
        {
            Facing = FacingDirection.Down;
        }

        if (spriteAnimator != null)
        {
            spriteAnimator.SetFacing(Facing);
        }
    }
    private void HandleBombInput()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }

        if (!Input.GetKeyDown(KeyCode.Space))
        {
            return;
        }

        TryPlaceBomb();
    }

    public bool TryPlaceBomb()
    {
        if (Time.timeScale == 0f || activeBombs >= currentMaxBombs)
        {
            return false;
        }

        Vector2Int currentCell = WorldToGrid(transform.position);
        Vector3 bombPosition = GridToWorld(currentCell);
        if (HasBombAtCell(bombPosition))
        {
            return false;
        }

        GameObject bombInstance;
        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
        {
            string resourceName = !string.IsNullOrEmpty(bombPrefabName)
                ? bombPrefabName
                : (bombPrefab != null ? bombPrefab.name : string.Empty);

            if (string.IsNullOrEmpty(resourceName))
            {
                Debug.LogWarning("PlayerController: bombPrefabName is not configured for PhotonNetwork.Instantiate.");
                return false;
            }

            object[] instantiationData = { currentExplosionRange };
            bombInstance = IsBot
                ? PhotonNetwork.InstantiateRoomObject(resourceName, bombPosition, Quaternion.identity, 0, instantiationData)
                : PhotonNetwork.Instantiate(resourceName, bombPosition, Quaternion.identity, 0, instantiationData);
        }
        else
        {
            GameObject prefabToUse = bombPrefab != null ? bombPrefab : Resources.Load<GameObject>(bombPrefabName);
            if (prefabToUse == null)
            {
                Debug.LogWarning("PlayerController: Could not find bombPrefab for offline instantiation.");
                return false;
            }

            bombInstance = Instantiate(prefabToUse, bombPosition, Quaternion.identity);
        }

        activeBombs++;
        currentIgnoredBomb = bombInstance;

        BombController bombController = bombInstance.GetComponent<BombController>();
        if (bombController != null)
        {
            bombController.SetOwner(this);
            bombController.Initialize(currentExplosionRange);
        }

        Physics2D.SyncTransforms();
        return true;
    }

    public void OnBombExploded()
    {
        activeBombs = Mathf.Max(0, activeBombs - 1);
    }

    public void ApplyPowerUp(PowerUpType type)
    {
        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom && !photonView.IsMine)
        {
            return;
        }

        switch (type)
        {
            case PowerUpType.Speed:
                moveDuration = Mathf.Max(0.03f, moveDuration * 0.5f);
                break;
            case PowerUpType.BombCapacity:
                currentMaxBombs++;
                break;
            case PowerUpType.ExplosionRange:
                currentExplosionRange++;
                break;
            case PowerUpType.InvertControls:
                if (invertCoroutine != null)
                {
                    StopCoroutine(invertCoroutine);
                }

                invertCoroutine = StartCoroutine(InvertControlsRoutine());
                break;
        }
    }

    private IEnumerator InvertControlsRoutine()
    {
        isInverted = true;
        yield return new WaitForSeconds(5f);
        isInverted = false;
        invertCoroutine = null;
    }

    public void Die()
    {
        if (isDead || Time.timeScale == 0f)
        {
            return;
        }

        isDead = true;

        if (deathClip != null)
        {
            AudioSource.PlayClipAtPoint(deathClip, transform.position, deathVolume);
        }

        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
        {
            if (photonView.IsMine)
            {
                PhotonNetwork.Destroy(gameObject);
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }



    private void UpdateIgnoredBombState()
    {
        if (currentIgnoredBomb == null)
        {
            return;
        }

        Vector2Int bombCell = WorldToGrid(currentIgnoredBomb.transform.position);
        if (!isMoving && gridPosition != bombCell)
        {
            currentIgnoredBomb = null;
        }
    }


    private bool HasBombAtCell(Vector3 cellWorldPosition)
    {
        Vector2 checkSize = Vector2.one * (gridSize * 0.5f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(cellWorldPosition, checkSize, 0f);
        foreach (Collider2D hit in hits)
        {
            if (hit.GetComponent<BombController>() != null)
            {
                return true;
            }
        }

        return false;
    }


    private Vector2Int GetInputDirection()
    {
        Vector2Int direction = Vector2Int.zero;

        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
        {
            direction = Vector2Int.up;
        }
        else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
        {
            direction = Vector2Int.down;
        }
        else if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
        {
            direction = Vector2Int.left;
        }
        else if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
        {
            direction = Vector2Int.right;
        }

        if (isInverted)
        {
            direction = -direction;
        }

        return direction;
    }

    public bool CanMoveToCell(Vector2Int cell)
    {
        return CanMoveTo(GridToWorld(cell));
    }

    public bool HasWallAtCell(Vector2Int cell)
    {
        return HasTagAtCell(cell, wallTag);
    }

    public bool HasBlockAtCell(Vector2Int cell)
    {
        return HasTagAtCell(cell, blockTag);
    }

    private bool HasTagAtCell(Vector2Int cell, string tagName)
    {
        if (string.IsNullOrEmpty(tagName))
        {
            return false;
        }

        Vector3 center = GridToWorld(cell);
        Vector2 checkSize = Vector2.one * (gridSize * 0.5f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, checkSize, 0f, obstacleLayer);
        foreach (Collider2D hit in hits)
        {
            if (hit != null && hit.CompareTag(tagName))
            {
                return true;
            }
        }

        return false;
    }

    private bool CanMoveTo(Vector3 targetPosition)
    {
        Vector2 checkSize = Vector2.one * (gridSize * 0.8f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(targetPosition, checkSize, 0f, obstacleLayer);

        foreach (Collider2D hit in hits)
        {
            if (hit.gameObject == gameObject)
            {
                continue;
            }

            if (hit.GetComponent<BombController>() != null)
            {
                if (hit.gameObject == currentIgnoredBomb)
                {
                    continue;
                }

                return false;
            }

            if (!hit.isTrigger && IsObstacleTag(hit))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsObstacleTag(Collider2D hit)
    {
        bool isWall = !string.IsNullOrEmpty(wallTag) && hit.CompareTag(wallTag);
        bool isBlock = !string.IsNullOrEmpty(blockTag) && hit.CompareTag(blockTag);
        return isWall || isBlock;
    }

    public Vector2Int WorldToGrid(Vector3 worldPosition)
    {
        int x = Mathf.FloorToInt(worldPosition.x / gridSize);
        int y = Mathf.FloorToInt(worldPosition.y / gridSize);
        return new Vector2Int(x, y);
    }

    public Vector3 GridToWorld(Vector2Int cell)
    {
        return new Vector3((cell.x + CellCenterOffset) * gridSize, (cell.y + CellCenterOffset) * gridSize, transform.position.z);
    }
}
