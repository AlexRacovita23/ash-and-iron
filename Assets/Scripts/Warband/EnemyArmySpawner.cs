using UnityEngine;
using System;
using System.Linq;
using ArmySystem;

public class EnemyArmySpawner : MonoBehaviour
{
    [Header("Spawning Settings")]
    public float spawnInterval = 120f; // Spawn every 2 hours of game time
    public int maxEnemyArmies = 5;
    public float spawnRadius = 10f; // In hex cells from player

    [Header("Difficulty Settings")]
    public float baseStrengthModifier = 0.8f; // Start weaker than player
    public float strengthIncreaseRate = 0.1f; // Increase over time
    public AnimationCurve difficultyOverTime = AnimationCurve.Linear(0, 0.5f, 1, 2f);

    private float lastSpawnTime = 0f;

    void Start()
    {
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.OnTimeChanged += OnTimeChanged;
        }
    }

    void OnTimeChanged(DateTime newTime)
    {
        float gameHours = GameTimeManager.Instance.GetGameHoursPassed(DateTime.Now.AddHours(-lastSpawnTime));

        if (gameHours >= spawnInterval && ShouldSpawnEnemy())
        {
            TrySpawnEnemyArmy();
            lastSpawnTime = 0f;
        }
    }

    bool ShouldSpawnEnemy()
    {
        if (ArmyManager.Instance == null) return false;

        int currentEnemies = ArmyManager.Instance.enemyArmies.Count;
        return currentEnemies < maxEnemyArmies;
    }

    void TrySpawnEnemyArmy()
    {
        Army playerArmy = ArmyManager.Instance?.GetPlayerArmy();
        if (playerArmy?.currentLocation == null) return;

        // Find a suitable spawn location
        HexCell spawnLocation = FindSpawnLocation(playerArmy.currentLocation);
        if (spawnLocation == null) return;

        // Calculate difficulty based on game time
        float gameProgress = GameTimeManager.Instance != null ?
            GameTimeManager.Instance.GetGameDaysPassed(new DateTime(1066, 1, 1)) / 365f : 0f;

        float difficultyMultiplier = difficultyOverTime.Evaluate(gameProgress);
        float strengthModifier = baseStrengthModifier * difficultyMultiplier;

        // Spawn the enemy army
        EnemyArmyController enemy = ArmyManager.Instance.SpawnEnemyArmy(spawnLocation, null, strengthModifier);

        if (enemy != null)
        {
            Debug.Log($"Spawned enemy army at {spawnLocation.coordinates} with strength modifier {strengthModifier:F2}");
        }
    }

    HexCell FindSpawnLocation(HexCell playerLocation)
    {
        if (playerLocation == null) return null;

        var hexGrid = FindFirstObjectByType<HexGrid>();
        if (hexGrid == null) return null;

        // Get all cells within spawn radius that are walkable
        var possibleCells = hexGrid.allCells
            .Where(cell => cell.isWalkable && CalculateHexDistance(playerLocation, cell) >= 3f && CalculateHexDistance(playerLocation, cell) <= spawnRadius)
            .ToList();

        return possibleCells.Count > 0 ? possibleCells[UnityEngine.Random.Range(0, possibleCells.Count)] : null;
    }

    float CalculateHexDistance(HexCell a, HexCell b)
    {
        return (Mathf.Abs(a.coordinates.Q - b.coordinates.Q) +
                Mathf.Abs(a.coordinates.Q + a.coordinates.R - b.coordinates.Q - b.coordinates.R) +
                Mathf.Abs(a.coordinates.R - b.coordinates.R)) / 2f;
    }

    void OnDestroy()
    {
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.OnTimeChanged -= OnTimeChanged;
        }
    }
}