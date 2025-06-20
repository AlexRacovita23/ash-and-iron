using UnityEngine;
using ArmySystem;
using System.Collections.Generic;
using System.Linq;

public class EnemyArmyController : MonoBehaviour
{
    [Header("Enemy Army Data")]
    public Army enemyArmy;
    private HexCell currentLocation;

    [Header("Visual Settings")]
    public SpriteRenderer spriteRenderer;

    [Header("Basic AI Settings")]
    public bool enableAI = true; // Enable simple movement AI
    public float aiDecisionIntervalMinutes = 180f; // Make decisions every 3 game hours
    public int maxDistanceFromSpawn = 3; // Maximum distance from spawn point
    public float movementChance = 0.8f; // 60% chance to move when making decision
    public float restChance = 0.2f; // 30% chance to rest (do nothing)

    private HexCell spawnLocation; // Remember where this army spawned
    private float lastAIDecisionTimeMinutes = 0f;


    private EnemyPathfindingController pathfindingController;

    //void Awake()
    //{
    //    pathfindingController = GetComponent<EnemyPathfindingController>();

    //    if (spriteRenderer == null)
    //    {
    //        spriteRenderer = GetComponent<SpriteRenderer>();
    //    }
    //}

    public void Initialize(Army army, HexCell startingLocation)
    {
        pathfindingController = GetComponent<EnemyPathfindingController>();

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
        enemyArmy = army;
        currentLocation = startingLocation;
        spawnLocation = startingLocation;

        // Initialize pathfinding controller with hex grid reference
        if (pathfindingController != null && EnemyArmyManager.Instance != null)
        {
            pathfindingController.hexGrid = EnemyArmyManager.Instance.hexGrid;
        }

        // Register with time manager
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.RegisterTimeDependent(enemyArmy);
        }
        enableAI = true;

        Debug.Log($"Enemy army '{enemyArmy.armyName}' initialized at {startingLocation.coordinates}");
    }

    void Update()
    {
        // Future AI decision making
        if (enableAI && GameTimeManager.Instance != null && !GameTimeManager.Instance.IsPaused)
        {
            float currentGameTime = (float)GameTimeManager.Instance.CurrentGameTime.TimeOfDay.TotalMinutes;
            float timeDifference = currentGameTime - lastAIDecisionTimeMinutes;
            if (timeDifference < 0)
            {
                // Day rolled over, add 24 hours worth of minutes
                timeDifference += 1440f; // 24 * 60 = 1440 minutes
            }
            if (timeDifference >= aiDecisionIntervalMinutes)
            {
                //Basic AI decision making, just moving around a point
                MakeBasicAIDecision();
                lastAIDecisionTimeMinutes = currentGameTime;
            }
        }
    }
    void OnDestroy()
    {
        {
            // Unregister from time manager
            if (GameTimeManager.Instance != null && enemyArmy != null)
            {
                GameTimeManager.Instance.UnregisterTimeDependent(enemyArmy);
            }
        }
    }


    // Method to update army location when moved (called by HexPathfindingController)
    public void OnMovedToNewCell(HexCell newCell)
    {
        if (enemyArmy != null)
        {
            enemyArmy.currentLocation = newCell;
            currentLocation = newCell;

            //Debug.Log($"Enemy army '{enemyArmy.armyName}' moved to {newCell.coordinates}");
        }
    }

    private void MakeBasicAIDecision()
    {
        // Don't make decisions if currently moving
        if (pathfindingController.IsMoving())
        {
            Debug.Log($"{enemyArmy?.armyName}: Still moving, skipping AI decision");
            return;
        }

        // Don't move if army is too exhausted
        if (!CanArmyMove())
        {
            Debug.Log($"{enemyArmy?.armyName}: Too exhausted to move, resting");
            return;
        }

        // Get current position from pathfinding controller
        HexCell currentPos = pathfindingController?.GetCurrentCell();
        if (currentPos == null)
        {
            Debug.LogWarning($"{enemyArmy?.armyName}: No current position found");
            return;
        }

        // Calculate distance from spawn
        int distanceFromSpawn = CalculateDistance(currentPos, spawnLocation);

        // Make a random decision
        float decision = Random.value;

        if (decision < movementChance)
        {
            // Try to move
            AttemptMovement(currentPos, distanceFromSpawn);
            Debug.Log($"{enemyArmy?.armyName}: Attempted Movement");
        }
        else if (decision < movementChance + restChance)
        {
            // Rest/do nothing
            Debug.Log($"{enemyArmy?.armyName}: Decided to rest at {currentPos.coordinates}");
        }
        else
        {
            // Future: other behaviors like raiding, retreating, etc.
            Debug.Log($"{enemyArmy?.armyName}: Contemplating other actions...");
        }
    }

    private void AttemptMovement(HexCell currentPos, int distanceFromSpawn)
    {
        // Get possible moves
        List<HexCell> possibleMoves = pathfindingController.GetWalkableNeighborsFromCurrentPosition();

        if (possibleMoves.Count == 0)
        {
            Debug.Log($"{enemyArmy?.armyName}: No possible moves from {currentPos.coordinates}");
            return;
        }

        // Filter moves based on distance from spawn
        List<HexCell> validMoves = new List<HexCell>();
        List<HexCell> movesTowardSpawn = new List<HexCell>();

        foreach (HexCell move in possibleMoves)
        {
            int newDistance = CalculateDistance(move, spawnLocation);

            if (newDistance <= maxDistanceFromSpawn)
            {
                validMoves.Add(move);

                // If we're at max distance, prefer moves toward spawn
                if (distanceFromSpawn >= maxDistanceFromSpawn && newDistance < distanceFromSpawn)
                {
                    movesTowardSpawn.Add(move);
                }
            }
        }

        // Choose target based on situation
        HexCell targetCell = null;

        if (distanceFromSpawn >= maxDistanceFromSpawn && movesTowardSpawn.Count > 0)
        {
            // We're too far, move toward spawn
            targetCell = movesTowardSpawn[Random.Range(0, movesTowardSpawn.Count)];
            Debug.Log($"{enemyArmy?.armyName}: Too far from spawn, moving toward home to {targetCell.coordinates}");
        }
        else if (validMoves.Count > 0)
        {
            // Random movement within allowed area
            targetCell = validMoves[Random.Range(0, validMoves.Count)];
            //Debug.Log($"{enemyArmy?.armyName}: Moving randomly to {targetCell.coordinates}");
        }

        // Execute movement
        if (targetCell != null)
        {
            bool success = pathfindingController.MoveToCell(targetCell);
            if (!success)
            {
                //Debug.Log($"{enemyArmy?.armyName}: Failed to move to {targetCell.coordinates}");
            }
        }
        else
        {
            Debug.Log($"{enemyArmy?.armyName}: No valid moves available");
        }
    }

    private bool CanArmyMove()
    {
        if (enemyArmy == null) return true;

        var allTroops = enemyArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);
        if (!allTroops.Any()) return false;

        float avgFatigue = allTroops.Average(t => t.fatigue);
        float avgMorale = allTroops.Average(t => t.morale);

        // Don't move if too exhausted or demoralized
        if (avgFatigue > 60f)
        {
            Debug.Log($"{enemyArmy?.armyName}: Army too exhausted (fatigue: {avgFatigue:F1})");
            return false;
        }

        if (avgMorale < 20f)
        {
            Debug.Log($"{enemyArmy?.armyName}: Army morale too low (morale: {avgMorale:F1})");
            return false;
        }

        return true;
    }

    private int CalculateDistance(HexCell from, HexCell to)
    {
        if (from == null || to == null) return 999;

        // Hex distance calculation
        return (Mathf.Abs(from.coordinates.Q - to.coordinates.Q) +
                Mathf.Abs(from.coordinates.Q + from.coordinates.R - to.coordinates.Q - to.coordinates.R) +
                Mathf.Abs(from.coordinates.R - to.coordinates.R)) / 2;
    }


    // Get army information for UI display
    public string GetArmyInfoText()
{
    if (enemyArmy == null)
        return "No army data available";

    string info = $"<b>{enemyArmy.armyName}</b>\n\n";
    info += $"Total Troops: {enemyArmy.GetTotalTroopCount()}\n";
    info += $"Location: {currentLocation?.coordinates}\n";
    info += $"Supply Level: {enemyArmy.currentSupplyLevel}\n";
    info += $"Movement State: {enemyArmy.movementState}\n";
    info += $"Food: {enemyArmy.totalFood:F1}\n";
    info += $"Horses: {enemyArmy.excessHorses}\n\n";

    info += "<b>Unit Composition:</b>\n";
    foreach (var unit in enemyArmy.units)
    {
        if (unit.GetAliveCount() > 0)
        {
            info += $"• {unit.unitName}: {unit.GetAliveCount()}\n";

            // Show unit condition
            float avgMorale = unit.GetAverageMorale();
            float avgFatigue = unit.GetAverageFatigue();
            float avgHunger = unit.GetAverageHunger();
            int wounded = unit.GetWoundedCount();

            if (wounded > 0 || avgMorale < 30 || avgFatigue > 70 || avgHunger > 40)
            {
                info += "  ";
                if (wounded > 0) info += $"({wounded} wounded) ";
                if (avgMorale < 30) info += "(low morale) ";
                if (avgFatigue > 70) info += "(exhausted) ";
                if (avgHunger > 40) info += "(hungry) ";
                info += "\n";
            }
        }
    }

    return info;
}

// Public method to get the army component
public Army GetArmy()
{
    return enemyArmy;
}

// Public method to get current location
public HexCell GetCurrentLocation()
{
    return currentLocation;
}
}