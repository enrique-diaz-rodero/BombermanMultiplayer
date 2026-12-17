using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Simple grid-based AI for offline warmup bots: moves cell by cell avoiding active bombs
/// and explosions, escapes blast lines, and drops bombs next to destructible blocks.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class BotController : MonoBehaviour
{
    private static readonly Vector2Int[] CardinalDirections =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };

    [SerializeField] private float decisionCooldown = 0.08f;
    [SerializeField] private int escapeSearchDepth = 6;

    private PlayerController playerController;
    private Vector2Int lastGridPosition;
    private bool hasLastGridPosition;
    private float nextDecisionTime;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
    }

    private void Start()
    {
        if (playerController != null)
        {
            lastGridPosition = playerController.GridPosition;
            hasLastGridPosition = true;
        }
    }

    private void Update()
    {
        if (playerController == null || !playerController.IsBot || Time.timeScale == 0f)
        {
            return;
        }

        if (!GameSession.IsOfflineBotsMode &&
            Photon.Pun.PhotonNetwork.InRoom &&
            (playerController.photonView == null || !playerController.photonView.IsMine))
        {
            return;
        }

        if (playerController.IsMoving || Time.time < nextDecisionTime)
        {
            return;
        }

        nextDecisionTime = Time.time + decisionCooldown;

        Vector2Int currentCell = playerController.GridPosition;
        HashSet<Vector2Int> activeDangerCells = new HashSet<Vector2Int>();
        HashSet<Vector2Int> blastThreatCells = new HashSet<Vector2Int>();
        CollectHazardCells(activeDangerCells, blastThreatCells);

        bool inBlastThreat = activeDangerCells.Contains(currentCell) || blastThreatCells.Contains(currentCell);

        // If currently standing in a dangerous or threatened cell, prioritize escaping to safety.
        if (inBlastThreat)
        {
            Vector2Int escapeDir = FindEscapeDirection(currentCell, activeDangerCells, blastThreatCells);
            if (escapeDir != Vector2Int.zero && TryMove(currentCell, escapeDir))
            {
                return;
            }
        }

        // Place a bomb when adjacent to a destructible block or enemy in range and an escape route exists.
        if (!inBlastThreat &&
            playerController.ActiveBombs < playerController.CurrentMaxBombs &&
            !activeDangerCells.Contains(currentCell) &&
            IsTargetInBombRange(currentCell) &&
            CanEscapeAfterPlacingBomb(currentCell, playerController.CurrentExplosionRange, activeDangerCells, blastThreatCells))
        {
            if (playerController.TryPlaceBomb())
            {
                // Immediately refresh hazards so the bot starts moving out of its own blast line.
                activeDangerCells.Clear();
                blastThreatCells.Clear();
                CollectHazardCells(activeDangerCells, blastThreatCells);
                Vector2Int escapeDir = FindEscapeDirection(currentCell, activeDangerCells, blastThreatCells);
                if (escapeDir != Vector2Int.zero)
                {
                    TryMove(currentCell, escapeDir);
                }
                return;
            }
        }

        // Otherwise move randomly through free, safe adjacent cells.
        Vector2Int randomDir = ChooseRandomSafeDirection(currentCell, activeDangerCells, blastThreatCells);
        if (randomDir != Vector2Int.zero)
        {
            TryMove(currentCell, randomDir);
        }
    }

    private bool TryMove(Vector2Int currentCell, Vector2Int direction)
    {
        if (!playerController.TryStepInDirection(direction))
        {
            return false;
        }

        lastGridPosition = currentCell;
        hasLastGridPosition = true;
        return true;
    }

    private Vector2Int ChooseRandomSafeDirection(
        Vector2Int currentCell,
        HashSet<Vector2Int> activeDangerCells,
        HashSet<Vector2Int> blastThreatCells)
    {
        List<Vector2Int> preferredSafeDirs = new List<Vector2Int>();
        List<Vector2Int> backtrackSafeDirs = new List<Vector2Int>();
        List<Vector2Int> fallbackFreeDirs = new List<Vector2Int>();

        foreach (Vector2Int dir in CardinalDirections)
        {
            Vector2Int neighbor = currentCell + dir;
            if (!playerController.CanMoveToCell(neighbor) || activeDangerCells.Contains(neighbor))
            {
                continue;
            }

            if (blastThreatCells.Contains(neighbor))
            {
                fallbackFreeDirs.Add(dir);
                continue;
            }

            if (hasLastGridPosition && neighbor == lastGridPosition)
            {
                backtrackSafeDirs.Add(dir);
            }
            else
            {
                preferredSafeDirs.Add(dir);
            }
        }

        if (preferredSafeDirs.Count > 0)
        {
            return preferredSafeDirs[Random.Range(0, preferredSafeDirs.Count)];
        }

        if (backtrackSafeDirs.Count > 0)
        {
            return backtrackSafeDirs[Random.Range(0, backtrackSafeDirs.Count)];
        }

        // Only enter a blast-threatened cell if we are already threatened and need to pass through.
        if ((activeDangerCells.Contains(currentCell) || blastThreatCells.Contains(currentCell)) && fallbackFreeDirs.Count > 0)
        {
            return fallbackFreeDirs[Random.Range(0, fallbackFreeDirs.Count)];
        }

        return Vector2Int.zero;
    }

    private Vector2Int FindEscapeDirection(
        Vector2Int startCell,
        HashSet<Vector2Int> activeDangerCells,
        HashSet<Vector2Int> blastThreatCells)
    {
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> firstStepMap = new Dictionary<Vector2Int, Vector2Int>();
        Dictionary<Vector2Int, int> depthMap = new Dictionary<Vector2Int, int>();

        queue.Enqueue(startCell);
        depthMap[startCell] = 0;

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            int depth = depthMap[current];

            if (current != startCell && !activeDangerCells.Contains(current) && !blastThreatCells.Contains(current))
            {
                return firstStepMap[current];
            }

            if (depth >= escapeSearchDepth)
            {
                continue;
            }

            List<Vector2Int> dirs = new List<Vector2Int>(CardinalDirections);
            ShuffleDirections(dirs);

            foreach (Vector2Int dir in dirs)
            {
                Vector2Int next = current + dir;
                if (depthMap.ContainsKey(next))
                {
                    continue;
                }

                if (!playerController.CanMoveToCell(next) || activeDangerCells.Contains(next))
                {
                    continue;
                }

                depthMap[next] = depth + 1;
                firstStepMap[next] = current == startCell ? dir : firstStepMap[current];
                queue.Enqueue(next);
            }
        }

        return Vector2Int.zero;
    }

    private bool CanEscapeAfterPlacingBomb(
        Vector2Int bombCell,
        int bombRange,
        HashSet<Vector2Int> activeDangerCells,
        HashSet<Vector2Int> existingThreats)
    {
        HashSet<Vector2Int> simulatedThreats = new HashSet<Vector2Int>(existingThreats);
        AddBombBlastCells(bombCell, bombRange, simulatedThreats);

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        Dictionary<Vector2Int, int> depthMap = new Dictionary<Vector2Int, int>();

        queue.Enqueue(bombCell);
        depthMap[bombCell] = 0;

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            int depth = depthMap[current];

            if (current != bombCell && !activeDangerCells.Contains(current) && !simulatedThreats.Contains(current))
            {
                return true;
            }

            if (depth >= escapeSearchDepth)
            {
                continue;
            }

            foreach (Vector2Int dir in CardinalDirections)
            {
                Vector2Int next = current + dir;
                if (depthMap.ContainsKey(next))
                {
                    continue;
                }

                if (!playerController.CanMoveToCell(next) || activeDangerCells.Contains(next))
                {
                    continue;
                }

                depthMap[next] = depth + 1;
                queue.Enqueue(next);
            }
        }

        return false;
    }

    private bool IsTargetInBombRange(Vector2Int cell)
    {
        if (IsAdjacentToBlock(cell))
        {
            return true;
        }

        int range = Mathf.Max(1, playerController.CurrentExplosionRange);
        foreach (PlayerController other in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
        {
            if (other == null || other == playerController || !other.CompareTag("Player"))
            {
                continue;
            }

            Vector2Int otherCell = playerController.WorldToGrid(other.transform.position);
            if (otherCell.x == cell.x && Mathf.Abs(otherCell.y - cell.y) <= range)
            {
                int stepY = otherCell.y > cell.y ? 1 : -1;
                if (!IsLineBlocked(cell, otherCell, new Vector2Int(0, stepY)))
                {
                    return true;
                }
            }
            else if (otherCell.y == cell.y && Mathf.Abs(otherCell.x - cell.x) <= range)
            {
                int stepX = otherCell.x > cell.x ? 1 : -1;
                if (!IsLineBlocked(cell, otherCell, new Vector2Int(stepX, 0)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsLineBlocked(Vector2Int fromCell, Vector2Int toCell, Vector2Int stepDir)
    {
        Vector2Int cursor = fromCell + stepDir;
        while (cursor != toCell)
        {
            if (playerController.HasWallAtCell(cursor) || playerController.HasBlockAtCell(cursor))
            {
                return true;
            }

            cursor += stepDir;
        }

        return false;
    }

    private bool IsAdjacentToBlock(Vector2Int cell)
    {
        foreach (Vector2Int dir in CardinalDirections)
        {
            if (playerController.HasBlockAtCell(cell + dir))
            {
                return true;
            }
        }

        return false;
    }

    private void CollectHazardCells(HashSet<Vector2Int> activeDangerCells, HashSet<Vector2Int> blastThreatCells)
    {
        foreach (ExplosionController explosion in FindObjectsByType<ExplosionController>(FindObjectsSortMode.None))
        {
            if (explosion == null)
            {
                continue;
            }

            Vector2Int cell = playerController.WorldToGrid(explosion.transform.position);
            activeDangerCells.Add(cell);
        }

        foreach (BombController bomb in FindObjectsByType<BombController>(FindObjectsSortMode.None))
        {
            if (bomb == null)
            {
                continue;
            }

            Vector2Int bombCell = playerController.WorldToGrid(bomb.transform.position);
            activeDangerCells.Add(bombCell);
            AddBombBlastCells(bombCell, Mathf.Max(1, bomb.range), blastThreatCells);
        }
    }

    private void AddBombBlastCells(Vector2Int bombCell, int bombRange, HashSet<Vector2Int> threatCells)
    {
        threatCells.Add(bombCell);

        foreach (Vector2Int dir in CardinalDirections)
        {
            for (int step = 1; step <= bombRange; step++)
            {
                Vector2Int cell = bombCell + dir * step;
                if (playerController.HasWallAtCell(cell))
                {
                    break;
                }

                threatCells.Add(cell);

                if (playerController.HasBlockAtCell(cell))
                {
                    break;
                }
            }
        }
    }

    private static void ShuffleDirections(List<Vector2Int> dirs)
    {
        for (int i = dirs.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Vector2Int temp = dirs[i];
            dirs[i] = dirs[j];
            dirs[j] = temp;
        }
    }
}
