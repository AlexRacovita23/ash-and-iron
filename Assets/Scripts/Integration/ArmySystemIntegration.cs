using UnityEngine;
using System.Linq;
using ArmySystem;

public class ArmySystemIntegration : MonoBehaviour
{
    [Header("Integration Settings")]
    public HexPathfindingController playerPathfinding;
    public ArmyManager armyManager;
    public EnemyArmySpawner enemySpawner;

    [Header("Setup")]
    public bool autoSetup = true;
    public bool spawnTestEnemies = true;
    public int testEnemyCount = 3;

    private HexCell lastPlayerCell;

    void Start()
    {
        if (autoSetup)
        {
            SetupIntegration();
        }
    }

    void SetupIntegration()
    {
        // Find components if not assigned
        if (playerPathfinding == null)
            playerPathfinding = FindFirstObjectByType<HexPathfindingController>();

        if (armyManager == null)
            armyManager = FindFirstObjectByType<ArmyManager>();

        if (enemySpawner == null)
            enemySpawner = FindFirstObjectByType<EnemyArmySpawner>();

        // Set up event connections
        if (playerPathfinding != null)
        {
            // Hook into existing movement system
            ConnectMovementEvents();
        }

        // Spawn test enemies if requested
        if (spawnTestEnemies && armyManager != null)
        {
            Invoke(nameof(SpawnTestEnemies), 2f); // Delay to ensure everything is initialized
        }

        Debug.Log("Army System Integration complete!");
    }

    void ConnectMovementEvents()
    {
        // Check movement in Update since we can't modify the existing pathfinding class easily
        InvokeRepeating(nameof(CheckPlayerMovement), 1f, 1f);
    }

    void CheckPlayerMovement()
    {
        if (playerPathfinding == null || armyManager == null) return;

        // Get current player cell
        HexCell currentCell = null;
        if (playerPathfinding.hexGrid != null)
        {
            currentCell = playerPathfinding.hexGrid.GetCellAtWorldPosition(playerPathfinding.transform.position);
        }

        // Check if player moved to a new cell
        if (currentCell != null && currentCell != lastPlayerCell)
        {
            lastPlayerCell = currentCell;
            armyManager.OnPlayerMoved(currentCell);

            // Add movement fatigue to player army
            AddMovementFatigue();
        }
    }

    void AddMovementFatigue()
    {
        Army playerArmy = armyManager?.GetPlayerArmy();
        if (playerArmy == null) return;

        // Add fatigue to all troops based on movement
        foreach (var unit in playerArmy.units)
        {
            foreach (var troop in unit.troops.Where(t => t.status == TroopStatus.Active))
            {
                float fatigueAmount = 5f; // Base fatigue per move

                // Terrain modifier (could be enhanced based on current cell type)
                if (lastPlayerCell != null)
                {
                    fatigueAmount *= lastPlayerCell.movementCost;
                }

                troop.AddFatigue(fatigueAmount);
            }
        }
    }

    void SpawnTestEnemies()
    {
        if (armyManager == null || playerPathfinding?.hexGrid == null) return;

        var playerArmy = armyManager.GetPlayerArmy();
        if (playerArmy?.currentLocation == null) return;

        // Find suitable spawn locations
        var possibleCells = playerPathfinding.hexGrid.allCells
            .Where(c => c.isWalkable && c != playerArmy.currentLocation)
            .OrderBy(c => Random.value)
            .Take(testEnemyCount * 3) // Get more than needed for variety
            .ToList();

        for (int i = 0; i < testEnemyCount && i < possibleCells.Count; i++)
        {
            float strengthModifier = Random.Range(0.5f, 1.5f); // Varying strength
            armyManager.SpawnEnemyArmy(possibleCells[i], null, strengthModifier);
        }

        Debug.Log($"Spawned {testEnemyCount} test enemy armies");
    }

    // Helper method to create a custom army for testing
    public void CreateCustomTestArmy()
    {
        if (armyManager == null) return;

        var playerArmy = armyManager.GetPlayerArmy();
        if (playerArmy == null) return;

        // Clear existing army
        playerArmy.units.Clear();
        playerArmy.totalHorses = 25;

        // Add custom composition
        playerArmy.AddUnit(TroopType.Knights, 5);
        playerArmy.AddUnit(TroopType.MenAtArms, 12);
        playerArmy.AddUnit(TroopType.LightCavalry, 8);
        playerArmy.AddUnit(TroopType.Archers, 20);
        playerArmy.AddUnit(TroopType.Crossbowmen, 15);
        playerArmy.AddUnit(TroopType.Spearmen, 25);
        playerArmy.AddUnit(TroopType.PeasantLevy, 30);

        Debug.Log("Created custom test army with mixed composition");
    }

    // Debug methods for testing
    [ContextMenu("Test Army Creation")]
    void TestArmyCreation()
    {
        CreateCustomTestArmy();
    }

    [ContextMenu("Spawn Enemy Army")]
    public void TestEnemySpawn()
    {
        if (armyManager != null && playerPathfinding?.hexGrid != null)
        {
            var randomCell = playerPathfinding.hexGrid.allCells
                .Where(c => c.isWalkable)
                .OrderBy(c => Random.value)
                .FirstOrDefault();

            if (randomCell != null)
            {
                armyManager.SpawnEnemyArmy(randomCell, null, 1.2f);
            }
        }
    }

    [ContextMenu("Print Army Report")]
    void TestArmyReport()
    {
        var playerArmy = armyManager?.GetPlayerArmy();
        if (playerArmy != null)
        {
            ArmyHelper.PrintArmyReport(playerArmy);
        }
    }

    [ContextMenu("Test Horse Reallocation")]
    void TestHorseReallocation()
    {
        var playerArmy = armyManager?.GetPlayerArmy();
        if (playerArmy != null)
        {
            ArmyHelper.TestHorseReallocation(playerArmy);
        }
    }
}