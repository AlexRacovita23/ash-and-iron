using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using System.Linq;
using System;
using ArmySystem;

public class HexPathfindingController : MonoBehaviour, ITimeDependent
{

    [Header("Army Integration")]
    public bool enableArmyIntegration = true;
    private HexCell lastArmyCell;

    [Header("Army Movement Integration")]
    public bool enableArmyMovementStates = true;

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
    public Tilemap fogOfWar;
    public int visionRange = 1;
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
        if (Input.GetMouseButtonDown(1) && !isMoving && !isWaitingForMovementTime)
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
        // Check if army can move
        if (!CanArmyMove())
            return;

        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0;

        HexCell targetCell = hexGrid.GetCellAtWorldPosition(mouseWorldPos);

        if (targetCell != null && targetCell.isWalkable)
        {
            if (!revealedCells.Contains(targetCell))
            {
                Debug.Log("Target cell is not revealed yet!");
                return;
            }

            if (targetCell == currentCell)
            {
                Debug.Log("Already at target cell!");
                return;
            }

            ClearPathVisualization();

            List<HexCell> path = FindPath(currentCell, targetCell);

            if (path != null && path.Count > 0)
            {
                // Calculate total movement time with army condition modifiers
                float totalMovementMinutes = 0f;
                foreach (var cell in path)
                {
                    totalMovementMinutes += CalculateAdjustedMovementTime(cell);
                }

                Debug.Log($"Path found with {path.Count} steps. Estimated time: {totalMovementMinutes:F1} game minutes");

                // Show warning if movement will be slow due to army condition
                if (enableArmyMovementStates && ArmyManager.Instance != null)
                {
                    Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
                    if (playerArmy != null)
                    {
                        var allTroops = playerArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);
                        if (allTroops.Any())
                        {
                            float avgFatigue = allTroops.Average(t => t.fatigue);

                            if (avgFatigue > 70f)
                            {
                                Debug.Log("⚠ WARNING: Army condition is poor - movement will be slower than normal!");
                            }
                        }
                    }
                }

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
            }
        }
        else if (targetCell != null && !targetCell.isWalkable)
        {
            Debug.Log("Target cell is not walkable!");
        }
    }

    // NEW: Public method to get current army movement state
    public MovementState GetArmyMovementState()
    {
        if (!enableArmyMovementStates || ArmyManager.Instance == null)
            return MovementState.Stationary;

        Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
        return playerArmy?.movementState ?? MovementState.Stationary;
    }

    // NEW: Public method to get army condition summary
    public string GetArmyConditionSummary()
    {
        if (!enableArmyMovementStates || ArmyManager.Instance == null)
            return "Army integration disabled";

        Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
        if (playerArmy == null)
            return "No army found";

        var allTroops = playerArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);
        if (!allTroops.Any())
            return "No active troops";

        float avgFatigue = allTroops.Average(t => t.fatigue);
        float avgHunger = allTroops.Average(t => t.hunger);
        float avgMorale = allTroops.Average(t => t.morale);

        string condition = "Good";
        if (avgFatigue > 70f || avgHunger > 60f || avgMorale < 30f)
            condition = "Poor";
        else if (avgFatigue > 40f || avgHunger > 30f || avgMorale < 50f)
            condition = "Fair";

        return $"Army Condition: {condition} (F:{avgFatigue:F0} H:{avgHunger:F0} M:{avgMorale:F0})";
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
            OnMovementPathCompleted(); // NEW: Set army to stationary
            Debug.Log("Movement path completed!");
        }
    }

    public bool CanArmyMove()
    {
        if (!enableArmyMovementStates || ArmyManager.Instance == null)
            return true;

        Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
        if (playerArmy == null)
            return true;

        var allTroops = playerArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);
        if (!allTroops.Any())
            return false;

        float avgFatigue = allTroops.Average(t => t.fatigue);

        // Army refuses to move if too exhausted or demoralized
        if (avgFatigue > 95f)
        {
            Debug.Log("Army is too exhausted to move! They need rest.");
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

        // NEW: Set army to marching state when movement begins
        if (enableArmyMovementStates && ArmyManager.Instance != null)
        {
            Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
            if (playerArmy != null)
            {
                playerArmy.SetMovementState(MovementState.Marching);
            }
        }

        // Calculate movement time based on target cell's movement cost and army condition
        float baseMovementMinutes = CalculateAdjustedMovementTime(targetCell);

        // Set up time tracking
        movementStartTime = GameTimeManager.Instance.CurrentGameTime;
        movementEndTime = movementStartTime.AddMinutes(baseMovementMinutes);

        // Set up visual movement
        movementStartPos = transform.position;
        movementEndPos = targetCell.GetTilemap().CellToWorld(targetCell.tilemapPosition);
        movementEndPos.z = transform.position.z;

        visualMovementTimer = 0f;

        // Start waiting for movement time (Phase 1)
        isWaitingForMovementTime = true;
        isMoving = false;

        Debug.Log($"Army marching to {targetCell.coordinates}. Duration: {baseMovementMinutes} minutes. Will arrive at {movementEndTime:HH:mm}");
    }

    float CalculateAdjustedMovementTime(HexCell targetCell)
    {
        float baseTime = baseMovementMinutes * targetCell.movementCost;

        if (enableArmyMovementStates && ArmyManager.Instance != null)
        {
            Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
            if (playerArmy != null)
            {
                // Adjust movement time based on army speed (fatigue, horses, etc.)
                float armySpeed = playerArmy.GetAverageMovementSpeed();
                baseTime = baseTime / armySpeed;

                // Additional penalties for poor condition
                var allTroops = playerArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);
                if (allTroops.Any())
                {
                    float avgFatigue = allTroops.Average(t => t.fatigue);
                    // High fatigue slows movement
                    if (avgFatigue > 70f)
                        baseTime *= 1.5f;
                    else if (avgFatigue > 40f)
                        baseTime *= 1.2f;
                }
            }
        }

        return baseTime;
    }

    void OnMovementPathCompleted()
    {
        if (enableArmyMovementStates && ArmyManager.Instance != null)
        {
            Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
            if (playerArmy != null)
            {
                playerArmy.SetMovementState(MovementState.Stationary);
                Debug.Log("Army has stopped marching and is now stationary");
            }
        }
    }

    public void SetArmyToRest()
    {
        if (enableArmyMovementStates && ArmyManager.Instance != null)
        {
            Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
            if (playerArmy != null)
            {
                playerArmy.SetMovementState(MovementState.Stationary);

                // Cancel any ongoing movement
                if (isMoving || isWaitingForMovementTime)
                {
                    isMoving = false;
                    isWaitingForMovementTime = false;
                    movementPath.Clear();
                    ClearPathVisualization();
                    Debug.Log("Movement cancelled - army is now resting");
                }
                else
                {
                    Debug.Log("Army is now resting");
                }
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

            // Check if we need to continue the path
            if (movementPath.Count > 0)
            {
                MoveToNextCellInPath();
            }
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

            // You can display this somewhere in your UI
            // For now, just log it periodically
            if (Time.frameCount % 30 == 0) // Every half second at 60 FPS
            {
                Debug.Log($"Movement time remaining: {remaining.TotalMinutes:F1} game minutes");
            }
        }
    }

    // ITimeDependent implementation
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

    public void OnPause()
    {
        // Could show a pause indicator or stop animations
    }

    public void OnResume()
    {
        // Resume any paused animations
    }

    // Pathfinding methods remain the same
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
        if (enableArmyIntegration && newCell != lastArmyCell)
        {
            lastArmyCell = newCell;

            if (ArmyManager.Instance != null)
            {
                ArmyManager.Instance.OnPlayerMoved(newCell);
            }

            AddMovementEffectsToArmy(newCell);
        }
    }

    void AddMovementEffectsToArmy(HexCell destination)
    {
        if (!enableArmyIntegration) return;

        Army playerArmy = ArmyManager.Instance?.GetPlayerArmy();
        if (playerArmy == null) return;

        // Calculate fatigue based on terrain and army composition
        float baseFatigue = 3f;
        float terrainModifier = destination.movementCost;

        // Army size modifier (larger armies move slower and get more tired)
        float sizeModifier = 1f + (playerArmy.GetTotalTroopCount() / 100f) * 0.2f;

        float totalFatigue = baseFatigue * terrainModifier * sizeModifier;

        // Apply to all troops
        foreach (var unit in playerArmy.units)
        {
            foreach (var troop in unit.troops.Where(t => t.status == TroopStatus.Active))
            {
                troop.AddFatigue(totalFatigue);
            }
        }

        // Chance for random events during movement
        CheckForMovementEvents(destination);
    }

    void CheckForMovementEvents(HexCell destination)
    {
        float eventChance = 0.05f; // 5% chance per move

        if (UnityEngine.Random.value < eventChance)
        {
            TriggerRandomMovementEvent(destination);
        }
    }

    void TriggerRandomMovementEvent(HexCell location)
    {
        string[] events = {
        "Your army found fresh water springs - morale improved!",
        "Scouts report enemy movement in the area.",
        "Some troops are falling behind due to fatigue.",
        "Local villagers offer to sell supplies.",
        "Your horses found good grazing - they recover stamina."
    };

        string eventText = events[UnityEngine.Random.Range(0, events.Length)];
        Debug.Log($"Movement Event: {eventText}");

        // Apply event effects
        Army playerArmy = ArmyManager.Instance?.GetPlayerArmy();
        if (playerArmy != null)
        {
            ApplyEventEffects(eventText, playerArmy);
        }
    }

    void ApplyEventEffects(string eventText, Army army)
    {
        if (eventText.Contains("water springs"))
        {
            // Boost morale
            foreach (var unit in army.units)
            {
                foreach (var troop in unit.troops.Where(t => t.status == TroopStatus.Active))
                {
                    troop.morale = Mathf.Min(troop.maxMorale, troop.morale + 10f);
                }
            }
        }
        else if (eventText.Contains("good grazing"))
        {
            // Reduce fatigue for mounted troops
            foreach (var unit in army.units)
            {
                foreach (var troop in unit.troops.Where(t => t.status == TroopStatus.Active && t.hasHorse))
                {
                    troop.fatigue = Mathf.Max(0, troop.fatigue - 15f);
                }
            }
        }
        // Add more event effects as needed
    }

    // Public methods for checking movement status
    public bool IsMoving => isMoving || isWaitingForMovementTime;
    public float GetRemainingMovementTime() => remainingMovementTime;
    public DateTime GetEstimatedArrivalTime() => isWaitingForMovementTime ? movementEndTime : DateTime.MinValue;
}