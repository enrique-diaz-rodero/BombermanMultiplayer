using System.Collections;
using Photon.Pun;
using UnityEngine;

[RequireComponent(typeof(PhotonView))]
public class PlayerController : MonoBehaviourPun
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

    private int activeBombs;
    private GameObject currentIgnoredBomb;
    private bool isInverted = false;
    private Coroutine invertCoroutine;

    private Vector2Int gridPosition;
    private Vector3 targetWorldPosition;
    private bool isMoving;
    private bool isDead;

    private void Start()
    {
        moveDuration = baseMoveDuration;
        currentMaxBombs = Mathf.Max(1, maxBombs);

        if (PhotonNetwork.InRoom && !photonView.IsMine)
        {
            return;
        }

        gridPosition = WorldToGrid(transform.position);
        targetWorldPosition = GridToWorld(gridPosition);
        transform.position = targetWorldPosition;
        isMoving = false;
    }

    private void Update()
    {
        if (photonView.IsMine)
        {
            HandleBombInput();

            if (isMoving)
            {
                if (moveDuration <= 0f)
                {
                    transform.position = targetWorldPosition;
                    isMoving = false;
                }
                else
                {
                    float moveSpeed = gridSize / moveDuration;
                    transform.position = Vector3.MoveTowards(transform.position, targetWorldPosition, moveSpeed * Time.deltaTime);

                    if ((transform.position - targetWorldPosition).sqrMagnitude <= 0.000001f)
                    {
                        transform.position = targetWorldPosition;
                        isMoving = false;
                    }
                    else
                    {
                        return;
                    }
                }
            }

            UpdateIgnoredBombState();

            Vector2Int direction = GetInputDirection();
            if (direction == Vector2Int.zero)
            {
                return;
            }

            Vector2Int nextCell = gridPosition + direction;
            Vector3 nextWorldPosition = GridToWorld(nextCell);

            if (CanMoveTo(nextWorldPosition))
            {
                gridPosition = nextCell;
                targetWorldPosition = nextWorldPosition;
                isMoving = true;
            }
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

        if (activeBombs >= currentMaxBombs)
        {
            return;
        }

        Vector2Int currentCell = WorldToGrid(transform.position);
        Vector3 bombPosition = GridToWorld(currentCell);
        if (HasBombAtCell(bombPosition))
        {
            return;
        }

        GameObject bombInstance;
        if (PhotonNetwork.InRoom)
        {
            string resourceName = !string.IsNullOrEmpty(bombPrefabName)
                ? bombPrefabName
                : (bombPrefab != null ? bombPrefab.name : string.Empty);

            if (string.IsNullOrEmpty(resourceName))
            {
                Debug.LogWarning("PlayerController: bombPrefabName is not configured for PhotonNetwork.Instantiate.");
                return;
            }

            bombInstance = PhotonNetwork.Instantiate(resourceName, bombPosition, Quaternion.identity);
        }
        else
        {
            if (bombPrefab == null)
            {
                return;
            }

            bombInstance = Instantiate(bombPrefab, bombPosition, Quaternion.identity);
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
    }

    public void OnBombExploded()
    {
        activeBombs = Mathf.Max(0, activeBombs - 1);
    }

    public void ApplyPowerUp(PowerUpType type)
    {
        if (PhotonNetwork.InRoom && !photonView.IsMine)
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
        if (isDead)
        {
            return;
        }

        if (PhotonNetwork.InRoom)
        {
            if (photonView.IsMine)
            {
                isDead = true;
                PhotonNetwork.Destroy(gameObject);
            }
        }
        else
        {
            isDead = true;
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

    private Vector2Int WorldToGrid(Vector3 worldPosition)
    {
        int x = Mathf.FloorToInt(worldPosition.x / gridSize);
        int y = Mathf.FloorToInt(worldPosition.y / gridSize);
        return new Vector2Int(x, y);
    }

    private Vector3 GridToWorld(Vector2Int cell)
    {
        return new Vector3((cell.x + CellCenterOffset) * gridSize, (cell.y + CellCenterOffset) * gridSize, transform.position.z);
    }
}
