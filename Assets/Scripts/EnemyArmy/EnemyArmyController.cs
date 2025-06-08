using UnityEngine;
using ArmySystem;
using System.Collections.Generic;

public class EnemyArmyController : MonoBehaviour
{
    [Header("Enemy Army Data")]
    public Army enemyArmy;
    private HexCell currentLocation;

    [Header("Visual Settings")]
    public SpriteRenderer spriteRenderer;

    [Header("AI Settings")]
    public bool enableAI = false; // For future AI implementation
    public float aiDecisionInterval = 300f; // AI makes decisions every 5 game hours
    private float lastAIDecisionTime = 0f;

    private EnemyPathfindingController pathfindingController;

    void Awake()
    {
        pathfindingController = GetComponent<EnemyPathfindingController>();

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    public void Initialize(Army army, HexCell startingLocation)
    {
        enemyArmy = army;
        currentLocation = startingLocation;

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

        Debug.Log($"Enemy army '{enemyArmy.armyName}' initialized at {startingLocation.coordinates}");
    }

    void Update()
    {
        // Future AI decision making
        if (enableAI && GameTimeManager.Instance != null && !GameTimeManager.Instance.IsPaused)
        {
            float currentGameTime = (float)GameTimeManager.Instance.CurrentGameTime.TimeOfDay.TotalMinutes;

            if (currentGameTime - lastAIDecisionTime >= aiDecisionInterval)
            {
                //MakeAIDecision(); for when I implement AI
                lastAIDecisionTime = currentGameTime;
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

        Debug.Log($"Enemy army '{enemyArmy.armyName}' moved to {newCell.coordinates}");
    }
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