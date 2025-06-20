using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using System.Linq;
using System;
using ArmySystem;

public class HexPathfindingController : MonoBehaviour, ITimeDependent
{
    [Header("Input Settings")]
    public bool respondToMouseInput = true; // Set to false for enemy armies

    // References to required components
    public HexGrid hexGrid;
    private Camera mainCamera;

    // Current cell where player is located
    private HexCell currentCell;

    // Movement properties
    [Header("Movement Settings")]
    [SerializeField] private float visualMovementDuration = 0.5f; // Time for visual movement in seconds
    [SerializeField] private int baseMovementMinutes = 60; // Base time in game minutes to move one hex

    private bool isMoving = false;
    public Queue<HexCell> movementPath = new Queue<HexCell>();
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
    public Tilemap fogOfWar;
    public int visionRange = 3;
    private HashSet<HexCell> revealedCells = new HashSet<HexCell>();

    // Pathfinding visualization
    [Header("Pathfinding Visualization")]
    public bool showPath = true;
    public Color pathColor = new Color(0.5f, 1f, 0.5f, 0.5f);
    private List<GameObject> pathMarkers = new List<GameObject>();

    // UI Feedback
    [Header("UI Feedback")]
    public bool showMovementTimer = true;
    private float remainingMovementTime = 0f;

    void Start()
    {
        mainCamera = Camera.main;

        if (hexGrid == null)
        {
            Debug.LogError("HexGrid reference missing!");
            return;
        }

        // Register with GameTimeManager
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.RegisterTimeDependent(this);
        }

        FindInitialPlayerCell();
        RevealCellsAroundPosition(currentCell);
        UpdateFogOfWar();
    }

    void OnDestroy()
    {
        ClearPathVisualization();

        // Unregister from GameTimeManager
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.UnregisterTimeDependent(this);
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(1))
        {
            HandleMovementSelection();
        }

        // Handle visual movement
        if (isMoving && !isWaitingForMovementTime)
        {
            UpdateVisualMovement();
        }

        // Debug display
        if (showMovementTimer && isWaitingForMovementTime)
        {
            UpdateMovementTimerDisplay();
        }
    }

    void FindInitialPlayerCell()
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

    void HandleMovementSelection()
    {
        Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
        if (playerArmy == null)
        {
            Debug.LogError("Player army not found! Can't move");
            return;
        }
            // Check if army is in battle
            if (BattleManager.Instance != null && playerArmy != null)
        {
            var battles = BattleManager.Instance.GetAllBattles();
            bool inBattle = battles.Any(b => b.initiator.originalArmy == playerArmy ||
                                             b.defender.originalArmy == playerArmy);
            if (inBattle)
            {
                Debug.Log("Cannot move while in battle!");
                return;
            }
        }
        if (EventTileManager.Instance != null && EventTileManager.Instance.IsEventActive())
        {
            Debug.Log("Cannot move while event is active!");
            return;
        }


        // Check if army can move
        if (!CanArmyMove())
            return;

        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0;

        HexCell targetCell = hexGrid.GetCellAtWorldPosition(mouseWorldPos);

        if (targetCell != null && targetCell.isWalkable)
        {
            // Check if clicking on current cell
            if (targetCell == currentCell)
            {
                // Cancel all movement
                CancelAllMovement();
                Debug.Log("Movement cancelled - clicked on current position");
                return;
            }

            if (!revealedCells.Contains(targetCell))
            {
                Debug.Log("Target cell is not revealed yet!");
                // Cancel current movement if any
                CancelAllMovement();
                return;
            }

            List<HexCell> path = FindPath(currentCell, targetCell);

            if (path != null && path.Count > 0)
            {
                // Clear any existing movement only after confirming new path is valid
                CancelCurrentMovement();
                // Calculate total movement time with army condition modifiers
                float totalMovementMinutes = 0f;
                foreach (var cell in path)
                {
                    totalMovementMinutes += CalculateAdjustedMovementTime(cell);
                }

                Debug.Log($"Path found with {path.Count} steps. Estimated time: {totalMovementMinutes:F1} game minutes");

                // Setup movement path
                movementPath.Clear();
                foreach (var cell in path)
                {
                    movementPath.Enqueue(cell);
                }

                if (showPath)
                {
                    VisualizePath(path);
                }

                StartMovementTo(movementPath.Dequeue());
            }
            else
            {
                Debug.Log("No path found to target cell!");
                // Cancel current movement if path cannot be found
                CancelAllMovement();
            }
        }
        else if (targetCell != null && !targetCell.isWalkable)
        {
            Debug.Log("Target cell is not walkable!");
            // Cancel current movement
            CancelAllMovement();
        }
    }
    void CancelAllMovement()
    {
        // Clear movement queue
        movementPath.Clear();

        // Stop any ongoing movement
        isMoving = false;
        isWaitingForMovementTime = false;
        visualMovementTimer = 0f;

        // Clear path visualization
        ClearPathVisualization();

        // Set army to stationary
        OnMovementPathCompleted();

        Debug.Log("All movement cancelled");
    }

    // Add new method to cancel current movement but allow new path
    void CancelCurrentMovement()
    {
        // Clear movement queue
        movementPath.Clear();

        // Stop any ongoing movement
        isMoving = false;
        isWaitingForMovementTime = false;
        visualMovementTimer = 0f;

        // Clear path visualization
        ClearPathVisualization();
    }

    public void StopMovementForBattle()
    {
        if (!isMoving && !isWaitingForMovementTime && movementPath.Count == 0)
            return;

        Debug.Log("Stopping all movement due to battle");

        // Clear ALL future movement
        movementPath.Clear();

        // Stop any ongoing movement where we are
        isMoving = false;
        isWaitingForMovementTime = false;
        visualMovementTimer = 0f;
        currentTargetCell = null;

        // Clear visualization
        ClearPathVisualization();

        // Set army to stationary
        OnMovementPathCompleted();

        Debug.Log($"Army stopped at {currentCell?.coordinates}");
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
            ClearPathVisualization();
            OnMovementPathCompleted();
            Debug.Log("Movement path completed!");
        }
    }

    public bool CanArmyMove()
    {
        Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
        if (playerArmy == null)
            return true;

        var allTroops = playerArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);
        if (!allTroops.Any())
            return false;

        float avgFatigue = allTroops.Average(t => t.fatigue);

        // Army refuses to move if too exhausted or demoralized
        if (avgFatigue > 90f)
        {
            Debug.Log("Army is too exhausted to move! They need rest.");
            return false;
        }

        return true;
    }

    public void StartMovementTo(HexCell targetCell)
    {
        if (GameTimeManager.Instance == null)
        { 
            Debug.LogError("GameTimeManager not found!");
            return;
        }

        currentTargetCell = targetCell;

        // Set army to marching state when movement begins
        if (ArmyManager.Instance != null)
        {
            Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
            if (playerArmy != null)
            {
                playerArmy.SetMovementState(MovementState.Marching);
            }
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

        //Debug.Log($"Army marching to {targetCell.coordinates}. Duration: {movementMinutes} minutes. Will arrive at {movementEndTime:HH:mm}");
    }

    float CalculateAdjustedMovementTime(HexCell targetCell)
    {
        float baseTime = baseMovementMinutes * targetCell.movementCost;

        if (ArmyManager.Instance != null)
        {
            Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
            if (playerArmy != null)
            {
                // Adjust movement time based on army speed (fatigue, horses, etc.)
                float armySpeed = playerArmy.GetAverageMovementSpeed();
                baseTime = baseTime * armySpeed;
            }
        }

        return baseTime;
    }

    void OnMovementPathCompleted()
    {
        if (ArmyManager.Instance != null)
        {
            Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
            if (playerArmy != null)
            {
                playerArmy.SetMovementState(MovementState.Stationary);
            }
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
            UpdateFogOfWar();

            Debug.Log($"Arrived at {currentCell.coordinates}");
            MoveToNextCellInPath();
        }
        else
        {
            // Interpolate position
            transform.position = Vector3.Lerp(movementStartPos, movementEndPos, t);
        }
    }

    void UpdateMovementTimerDisplay()
    {
        if (GameTimeManager.Instance != null && isWaitingForMovementTime)
        {
            TimeSpan remaining = movementEndTime - GameTimeManager.Instance.CurrentGameTime;
            remainingMovementTime = (float)remaining.TotalMinutes;
        }
    }

    // ITimeDependent implementation
    public void OnHourUpdate(DateTime newTime){}
    public void OnDayUpdate(DateTime newTime){}
    public void OnTimeUpdate(DateTime newTime)
    {
        if (isWaitingForMovementTime && newTime >= movementEndTime)
        {
            // Movement time has elapsed - now start visual movement (Phase 2)
            isWaitingForMovementTime = false;
            isMoving = true;
            visualMovementTimer = 0f;

            Debug.Log($"Time elapsed at {newTime:HH:mm}. Starting visual movement.");
        }
    }

    public void OnPause(){}
    public void OnResume(){}

    public List<HexCell> FindPath(HexCell start, HexCell goal)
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

    void VisualizePath(List<HexCell> path)
    {
        foreach (var cell in path)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.transform.position = cell.GetTilemap().CellToWorld(cell.tilemapPosition);
            marker.transform.localScale = Vector3.one * 0.3f;

            Renderer renderer = marker.GetComponent<Renderer>();
            renderer.material.color = pathColor;

            pathMarkers.Add(marker);
        }
    }

    void ClearPathVisualization()
    {
        foreach (var marker in pathMarkers)
        {
            Destroy(marker);
        }
        pathMarkers.Clear();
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

    void UpdateFogOfWar()
    {
        if (fogOfWar == null) return;

        // Clear fog only for revealed cells
        foreach (HexCell cell in revealedCells)
        {
            // Get the tilemap position of the hex cell
            Vector3 cellWorldPos = cell.GetTilemap().CellToWorld(cell.tilemapPosition);

            // Convert to fog of war tilemap coordinates
            Vector3Int fogTilePos = fogOfWar.WorldToCell(cellWorldPos);

            // Clear the fog at this position
            fogOfWar.SetTile(fogTilePos, null);
        }
    }

    private void OnMovedToNewCell(HexCell newCell)
    {
        if (ArmyManager.Instance != null)
        {
            ArmyManager.Instance.OnPlayerMoved(newCell);

            // Notify BattleManager of location change
            var playerArmy = ArmyManager.Instance.GetPlayerArmy();
            if (playerArmy != null && BattleManager.Instance != null)
            {
                BattleManager.Instance.RegisterArmyLocation(playerArmy, newCell);
            }
        }
        AddMovementEffectsToArmy(newCell);
        // Check for event tiles
        if (EventTileManager.Instance != null)
        {
            EventTileManager.Instance.CheckForEventTile(newCell);
        }
    }

    void AddMovementEffectsToArmy(HexCell destination)
    {
        Army playerArmy = ArmyManager.Instance?.GetPlayerArmy();
        if (playerArmy == null) return;

        // Calculate fatigue based on terrain
        float baseFatigue = 5f;
        float terrainModifier = destination.movementCost - 1;

        float extraFatigue = baseFatigue * terrainModifier;

        // Apply to all troops
        foreach (var unit in playerArmy.units)
        {
            foreach (var troop in unit.troops.Where(t => t.status == TroopStatus.Active))
            {
                troop.AddFatigue(extraFatigue);
            }
        }
    }
}