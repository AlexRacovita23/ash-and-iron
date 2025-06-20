using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using System.Linq;
using System;
using ArmySystem;

public class EnemyPathfindingController : MonoBehaviour, ITimeDependent
{
    // References to required components
    public HexGrid hexGrid;

    // Current cell where army is located
    private HexCell currentCell;

    // Movement properties
    [Header("Movement Settings")]
    [SerializeField] private float visualMovementDuration = 0.5f; // Time for visual movement in seconds
    [SerializeField] private int baseMovementMinutes = 60; // Base time in game minutes to move one hex

    private bool isMoving = false;
    private Queue<HexCell> movementPath = new Queue<HexCell>();
    private HexCell currentTargetCell;

    // Time-based movement tracking
    private DateTime movementStartTime;
    private DateTime movementEndTime;
    private bool isWaitingForMovementTime = false;
    private float visualMovementTimer = 0f;
    private Vector3 movementStartPos;
    private Vector3 movementEndPos;

    // Fog of War properties
    [Header("Fog of War")]
    public int visionRange = 3;
    private HashSet<HexCell> revealedCells = new HashSet<HexCell>();

    // Reference to army for movement calculations
    private Army controlledArmy;

    void Start()
    {
        if (hexGrid == null)
        {
            Debug.LogError("HexGrid reference missing on EnemyPathfindingController!");
            return;
        }

        // Register with GameTimeManager
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.RegisterTimeDependent(this);
        }

        FindInitialArmyCell();
        RevealCellsAroundPosition(currentCell);
        // Update army location and notify the army controller
        EnemyArmyController armyController = GetComponent<EnemyArmyController>();
        if (armyController != null)
        {
            controlledArmy = armyController?.enemyArmy;
            armyController.OnMovedToNewCell(currentCell);
        }
        if (controlledArmy != null)
        {
            controlledArmy.currentLocation = currentCell;

            // Notify BattleManager of location change
            if (BattleManager.Instance != null)
            {
                BattleManager.Instance.RegisterArmyLocation(controlledArmy, currentCell);
            }
        }
    }

    void OnDestroy()
    {
        // Unregister from GameTimeManager
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.UnregisterTimeDependent(this);
        }
    }

    void Update()
    {
        // Handle visual movement
        if (isMoving && !isWaitingForMovementTime)
        {
            UpdateVisualMovement();
        }
    }

    void FindInitialArmyCell()
    {
        currentCell = hexGrid.GetCellAtWorldPosition(transform.position);

        if (currentCell == null)
        {
            float closestDistance = float.MaxValue;

            foreach (HexCell cell in hexGrid.allCells)
            {
                Vector3 cellWorldPos = cell.GetTilemap().CellToWorld(cell.tilemapPosition);
                cellWorldPos.z = 0f;

                float distance = Vector3.Distance(transform.position, cellWorldPos);

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    currentCell = cell;
                }
            }

            if (currentCell != null)
            {
                SnapToCell(currentCell);
            }
        }
    }

    void SnapToCell(HexCell cell)
    {
        Vector3 cellWorldPos = cell.GetTilemap().CellToWorld(cell.tilemapPosition);
        cellWorldPos.z = transform.position.z;
        transform.position = cellWorldPos;
    }

    // Public method for AI to move to a specific cell
    public bool MoveToCell(HexCell targetCell)
    {
        if (targetCell == null || !targetCell.isWalkable)
        {
            Debug.Log($"Invalid target cell for {gameObject.name}");
            return false;
        }

        // Check if army is in battle
        if (BattleManager.Instance != null && controlledArmy != null)
        {
            var battles = BattleManager.Instance.GetAllBattles();
            bool inBattle = battles.Any(b => b.initiator.originalArmy == controlledArmy ||
                                             b.defender.originalArmy == controlledArmy);
            if (inBattle)
            {
                Debug.Log($"Army {gameObject.name} cannot move while in battle!");
                return false;
            }
        }

        if (!CanArmyMove())
        {
            Debug.Log($"Army {gameObject.name} cannot move right now");
            return false;
        }

        if (isMoving || isWaitingForMovementTime)
        {
            Debug.Log($"Army {gameObject.name} is already moving");
            return false;
        }

        if (targetCell == currentCell)
        {
            Debug.Log($"Army {gameObject.name} is already at target cell");
            return false;
        }

        // Check if army can see the target
        if (!revealedCells.Contains(targetCell))
        {
            Debug.Log($"Army {gameObject.name} cannot see target cell {targetCell.coordinates}");
            return false;
        }

        List<HexCell> path = FindPath(currentCell, targetCell);

        if (path != null && path.Count > 0)
        {
            // Calculate total movement time
            float totalMovementMinutes = 0f;
            foreach (var cell in path)
            {
                totalMovementMinutes += CalculateAdjustedMovementTime(cell);
            }

            Debug.Log($"Army {gameObject.name} moving to {targetCell.coordinates}. Path: {path.Count} steps, Time: {totalMovementMinutes:F1} minutes");

            // Setup movement path
            movementPath.Clear();
            foreach (var cell in path)
            {
                movementPath.Enqueue(cell);
            }

            StartMovementTo(movementPath.Dequeue());
            return true;
        }
        else
        {
            Debug.Log($"No path found for {gameObject.name} to {targetCell.coordinates}");
            return false;
        }
    }

    public void StopMovementForBattle()
    {
        if (!isMoving && !isWaitingForMovementTime && movementPath.Count == 0)
            return;

        Debug.Log($"Army {gameObject.name} stopping all movement due to battle");

        // Clear ALL future movement
        movementPath.Clear();

        // Stop any ongoing movement where we are
        isMoving = false;
        isWaitingForMovementTime = false;
        visualMovementTimer = 0f;
        currentTargetCell = null;

        // Set army to stationary
        OnMovementPathCompleted();

        Debug.Log($"Army {gameObject.name} stopped at {currentCell?.coordinates}");
    }

    // Add cancel movement method for enemy armies
    public void CancelAllMovement()
    {
        // Clear movement queue
        movementPath.Clear();

        // Stop any ongoing movement
        isMoving = false;
        isWaitingForMovementTime = false;
        visualMovementTimer = 0f;

        // Set army to stationary
        OnMovementPathCompleted();

        Debug.Log($"Army {gameObject.name} movement cancelled");
    }

    void MoveToNextCellInPath()
    {
        if (movementPath.Count > 0)
        {
            HexCell nextCell = movementPath.Dequeue();
            StartMovementTo(nextCell);
        }
        else
        {
            // Path completed
            OnMovementPathCompleted();
            Debug.Log($"Army {gameObject.name} movement path completed!");
        }
    }

    public bool CanArmyMove()
    {
        if (controlledArmy == null)
            return true;

        var allTroops = controlledArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);
        if (!allTroops.Any())
            return false;

        float avgFatigue = allTroops.Average(t => t.fatigue);

        // Army refuses to move if too exhausted
        if (avgFatigue > 90f)
        {
            Debug.Log($"Army {gameObject.name} is too exhausted to move! They need rest.");
            return false;
        }

        return true;
    }

    void StartMovementTo(HexCell targetCell)
    {
        if (GameTimeManager.Instance == null)
        {
            Debug.LogError("GameTimeManager not found!");
            return;
        }

        currentTargetCell = targetCell;

        // Set army to marching state when movement begins
        if (controlledArmy != null)
        {
            controlledArmy.SetMovementState(MovementState.Marching);
        }

        // Calculate movement time based on target cell's movement cost and army condition
        float movementMinutes = CalculateAdjustedMovementTime(targetCell);

        // Set up time tracking
        movementStartTime = GameTimeManager.Instance.CurrentGameTime;
        movementEndTime = movementStartTime.AddMinutes(movementMinutes);

        // Set up visual movement
        movementStartPos = transform.position;
        movementEndPos = targetCell.GetTilemap().CellToWorld(targetCell.tilemapPosition);
        movementEndPos.z = transform.position.z;

        visualMovementTimer = 0f;

        // Start waiting for movement time
        isWaitingForMovementTime = true;
        isMoving = false;

        //Debug.Log($"Army {gameObject.name} marching to {targetCell.coordinates}. Duration: {movementMinutes} minutes. Will arrive at {movementEndTime:HH:mm}");
    }

    float CalculateAdjustedMovementTime(HexCell targetCell)
    {
        float baseTime = baseMovementMinutes * targetCell.movementCost;

        if (controlledArmy != null)
        {
            // Adjust movement time based on army speed (fatigue, horses, etc.)
            float armySpeed = controlledArmy.GetAverageMovementSpeed();
            baseTime = baseTime * armySpeed;
        }

        return baseTime;
    }

    void OnMovementPathCompleted()
    {
        if (controlledArmy != null)
        {
            controlledArmy.SetMovementState(MovementState.Stationary);
            Debug.Log($"Army {gameObject.name} has stopped marching and is now stationary");
        }
    }

    void UpdateVisualMovement()
    {
        visualMovementTimer += Time.deltaTime;
        float t = visualMovementTimer / visualMovementDuration;

        if (t >= 1f)
        {
            // Visual movement complete
            transform.position = movementEndPos;
            isMoving = false;
            visualMovementTimer = 0f;

            // Update current cell
            currentCell = currentTargetCell;
            OnMovedToNewCell(currentCell);

            // Reveal fog of war at new position
            RevealCellsAroundPosition(currentCell);

            Debug.Log($"Army {gameObject.name} arrived at {currentCell.coordinates}");
            MoveToNextCellInPath();
        }
        else
        {
            // Interpolate position
            transform.position = Vector3.Lerp(movementStartPos, movementEndPos, t);
        }
    }

    // ITimeDependent implementation
    public void OnHourUpdate(DateTime newTime) { }
    public void OnDayUpdate(DateTime newTime) { }
    public void OnTimeUpdate(DateTime newTime)
    {
        if (isWaitingForMovementTime && newTime >= movementEndTime)
        {
            // Movement time has elapsed - now start visual movement
            isWaitingForMovementTime = false;
            isMoving = true;
            visualMovementTimer = 0f;

            Debug.Log($"Army {gameObject.name} time elapsed at {newTime:HH:mm}. Starting visual movement.");
        }
    }

    public void OnPause() { }
    public void OnResume() { }

    List<HexCell> FindPath(HexCell start, HexCell goal)
    {
        // A* pathfinding implementation
        Dictionary<HexCell, float> gScore = new Dictionary<HexCell, float>();
        Dictionary<HexCell, float> fScore = new Dictionary<HexCell, float>();
        Dictionary<HexCell, HexCell> cameFrom = new Dictionary<HexCell, HexCell>();

        HashSet<HexCell> openSet = new HashSet<HexCell>();
        HashSet<HexCell> closedSet = new HashSet<HexCell>();

        openSet.Add(start);
        gScore[start] = 0;
        fScore[start] = HeuristicDistance(start, goal);

        while (openSet.Count > 0)
        {
            // Find cell with lowest fScore
            HexCell current = null;
            float lowestFScore = float.MaxValue;

            foreach (var cell in openSet)
            {
                if (fScore.ContainsKey(cell) && fScore[cell] < lowestFScore)
                {
                    lowestFScore = fScore[cell];
                    current = cell;
                }
            }

            if (current == goal)
            {
                // Reconstruct path
                return ReconstructPath(cameFrom, current);
            }

            openSet.Remove(current);
            closedSet.Add(current);

            // Check all walkable neighbors
            foreach (var neighbor in current.GetWalkableNeighbors())
            {
                // Only consider revealed cells
                if (!revealedCells.Contains(neighbor))
                    continue;

                if (closedSet.Contains(neighbor))
                    continue;

                float tentativeGScore = gScore[current] + neighbor.movementCost;

                if (!openSet.Contains(neighbor))
                {
                    openSet.Add(neighbor);
                }
                else if (gScore.ContainsKey(neighbor) && tentativeGScore >= gScore[neighbor])
                {
                    continue;
                }

                cameFrom[neighbor] = current;
                gScore[neighbor] = tentativeGScore;
                fScore[neighbor] = gScore[neighbor] + HeuristicDistance(neighbor, goal);
            }
        }

        return null; // No path found
    }

    float HeuristicDistance(HexCell a, HexCell b)
    {
        // Manhattan distance in hex coordinates
        return (Mathf.Abs(a.coordinates.Q - b.coordinates.Q) +
                Mathf.Abs(a.coordinates.Q + a.coordinates.R - b.coordinates.Q - b.coordinates.R) +
                Mathf.Abs(a.coordinates.R - b.coordinates.R)) / 2f;
    }

    List<HexCell> ReconstructPath(Dictionary<HexCell, HexCell> cameFrom, HexCell current)
    {
        List<HexCell> path = new List<HexCell>();

        while (cameFrom.ContainsKey(current))
        {
            path.Add(current);
            current = cameFrom[current];
        }

        path.Reverse();
        return path;
    }

    void RevealCellsAroundPosition(HexCell centerCell)
    {
        if (centerCell == null) return;

        // Add the center cell
        revealedCells.Add(centerCell);

        // Use BFS to find all cells within vision range
        Queue<(HexCell cell, int distance)> toCheck = new Queue<(HexCell, int)>();
        HashSet<HexCell> visited = new HashSet<HexCell>();

        toCheck.Enqueue((centerCell, 0));
        visited.Add(centerCell);

        while (toCheck.Count > 0)
        {
            var (currentCell, distance) = toCheck.Dequeue();

            if (distance < visionRange)
            {
                foreach (var neighbor in currentCell.GetAllNeighbors())
                {
                    if (neighbor != null && !visited.Contains(neighbor))
                    {
                        visited.Add(neighbor);
                        revealedCells.Add(neighbor);
                        toCheck.Enqueue((neighbor, distance + 1));
                    }
                }
            }
        }
    }

    private void OnMovedToNewCell(HexCell newCell)
    {
        // Update army location and notify the army controller
        EnemyArmyController armyController = GetComponent<EnemyArmyController>();
        if (armyController != null)
        {
            controlledArmy = armyController?.enemyArmy;
            armyController.OnMovedToNewCell(newCell);
        }
        if (controlledArmy != null)
        {
            controlledArmy.currentLocation = newCell;

            // Notify BattleManager of location change
            if (BattleManager.Instance != null)
            {
                BattleManager.Instance.RegisterArmyLocation(controlledArmy, newCell);
            }
        }

        AddMovementEffectsToArmy(newCell);
    }

    void AddMovementEffectsToArmy(HexCell destination)
    {
        if (controlledArmy == null) return;

        // Calculate fatigue based on terrain
        float baseFatigue = 5f;
        float terrainModifier = destination.movementCost - 1;

        float extraFatigue = baseFatigue * terrainModifier;

        // Apply to all troops
        foreach (var unit in controlledArmy.units)
        {
            foreach (var troop in unit.troops.Where(t => t.status == TroopStatus.Active))
            {
                troop.AddFatigue(extraFatigue);
            }
        }
    }

    // Public query methods for AI
    public HexCell GetCurrentCell()
    {
        return currentCell;
    }

    public bool IsMoving()
    {
        return isMoving || isWaitingForMovementTime;
    }

    public float GetMovementProgress()
    {
        if (!isWaitingForMovementTime || GameTimeManager.Instance == null)
            return 0f;

        TimeSpan totalTime = movementEndTime - movementStartTime;
        TimeSpan elapsedTime = GameTimeManager.Instance.CurrentGameTime - movementStartTime;

        if (totalTime.TotalMinutes <= 0)
            return 1f;

        return Mathf.Clamp01((float)(elapsedTime.TotalMinutes / totalTime.TotalMinutes));
    }

    public float GetRemainingMovementTime()
    {
        if (!isWaitingForMovementTime || GameTimeManager.Instance == null)
            return 0f;

        TimeSpan remaining = movementEndTime - GameTimeManager.Instance.CurrentGameTime;
        return Mathf.Max(0f, (float)remaining.TotalMinutes);
    }

    public HashSet<HexCell> GetRevealedCells()
    {
        return new HashSet<HexCell>(revealedCells);
    }

    public bool CanSeeCell(HexCell cell)
    {
        return revealedCells.Contains(cell);
    }

    public List<HexCell> GetWalkableNeighborsFromCurrentPosition()
    {
        if (currentCell == null)
            return new List<HexCell>();

        return currentCell.GetWalkableNeighbors().Where(cell => revealedCells.Contains(cell)).ToList();
    }

    public bool CanReachCell(HexCell targetCell)
    {
        if (targetCell == null || !targetCell.isWalkable || !revealedCells.Contains(targetCell))
            return false;

        List<HexCell> path = FindPath(currentCell, targetCell);
        return path != null && path.Count > 0;
    }

    public List<HexCell> GetPathToCell(HexCell targetCell)
    {
        if (targetCell == null || !targetCell.isWalkable)
            return null;

        return FindPath(currentCell, targetCell);
    }

    public float EstimateMovementTimeToCell(HexCell targetCell)
    {
        List<HexCell> path = GetPathToCell(targetCell);
        if (path == null || path.Count == 0)
            return -1f; // Unreachable

        float totalTime = 0f;
        foreach (var cell in path)
        {
            totalTime += CalculateAdjustedMovementTime(cell);
        }

        return totalTime;
    }
}