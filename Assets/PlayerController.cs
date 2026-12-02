using UnityEngine;

public class PlayerController : MonoBehaviour
{
    private const float CellCenterOffset = 0.5f;

    [SerializeField] private float gridSize = 1f;
    [SerializeField] private float moveDuration = 0.143f;
    [SerializeField] private LayerMask obstacleLayer = ~0;
    [SerializeField] private string wallTag = "Muro";
    [SerializeField] private string blockTag = "Block";

    private Vector2Int gridPosition;
    private Vector3 targetWorldPosition;
    private bool isMoving;

    private void Start()
    {
        gridPosition = WorldToGrid(transform.position);
        targetWorldPosition = GridToWorld(gridPosition);
        transform.position = targetWorldPosition;
        isMoving = false;
    }

    private void Update()
    {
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

    private Vector2Int GetInputDirection()
    {
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
        {
            return Vector2Int.up;
        }

        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
        {
            return Vector2Int.down;
        }

        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
        {
            return Vector2Int.left;
        }

        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
        {
            return Vector2Int.right;
        }

        return Vector2Int.zero;
    }

    private bool CanMoveTo(Vector3 targetPosition)
    {
        Vector2 checkSize = Vector2.one * (gridSize * 0.8f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(targetPosition, checkSize, 0f, obstacleLayer);

        foreach (Collider2D hit in hits)
        {
            if (hit.gameObject != gameObject && !hit.isTrigger && IsObstacleTag(hit))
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
